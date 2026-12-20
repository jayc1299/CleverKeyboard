using System.Collections.ObjectModel;
using System.ComponentModel;

namespace CleverKeyboard;

/// <summary>A layout that can be chosen for a keyboard. A null handle means "keep the current layout".</summary>
internal sealed record LayoutOption(nint? Handle, string Text)
{
	public override string ToString() => Text;
}

/// <summary>A physical keyboard that has been used, and the layout chosen for it.</summary>
internal sealed class KeyboardEntry(string name, LayoutOption preferredLayout) : INotifyPropertyChanged
{
	private LayoutOption _preferredLayout = preferredLayout;

	/// <summary>Windows device path. Identifies the keyboard between runs.</summary>
	public string Name { get; } = name;

	/// <summary>Windows device handle. Only valid until the keyboard is unplugged or the machine restarts.</summary>
	public nint Handle { get; set; }

	public LayoutOption PreferredLayout
	{
		get => _preferredLayout;
		set
		{
			if (_preferredLayout == value) return;
			_preferredLayout = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PreferredLayout)));
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>Tells the UI the keyboard was just used (it plays a short animation). Not a settings change.</summary>
	public void NotifyUsed() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
}

/// <summary>Switches the layout of the window being typed into.</summary>
internal interface ILayoutSwitcher
{
	/// <summary>The layout in use, or 0 if unknown.</summary>
	nint CurrentLayout { get; }

	void Activate(nint layout);
}

internal sealed class WindowsLayoutSwitcher : ILayoutSwitcher
{
	public nint CurrentLayout => NativeMethods.GetForegroundLayout();

	public void Activate(nint layout) => NativeMethods.ActivateLayout(layout);
}

/// <summary>
/// Decides what to do each time a keyboard is used: remember new keyboards, and switch to the chosen layout.
/// Settings are saved only when a keyboard is added or its layout changes, never for a repeat keypress.
/// </summary>
internal sealed class KeyboardTracker
{
	private readonly ObservableCollection<KeyboardEntry> _keyboards;
	private readonly LayoutOption _keepLayout;
	private readonly Func<nint, string?> _getDeviceName;
	private readonly ILayoutSwitcher _switcher;
	private readonly Action _save;

	public KeyboardTracker(
		ObservableCollection<KeyboardEntry> keyboards,
		LayoutOption keepLayout,
		Func<nint, string?> getDeviceName,
		ILayoutSwitcher switcher,
		Action save)
	{
		_keyboards = keyboards;
		_keepLayout = keepLayout;
		_getDeviceName = getDeviceName;
		_switcher = switcher;
		_save = save;

		foreach (var keyboard in keyboards) keyboard.PropertyChanged += OnKeyboardChanged;
	}

	/// <summary>Call with the device handle of every keyboard input.</summary>
	public void OnInput(nint deviceHandle)
	{
		// Software-generated input has no device. There is nothing to identify, so leave the layout alone.
		if (deviceHandle == 0) return;

		var keyboard = _keyboards.FirstOrDefault(k => k.Handle == deviceHandle);
		if (keyboard is null)
		{
			var name = _getDeviceName(deviceHandle);
			if (string.IsNullOrEmpty(name)) return;

			keyboard = _keyboards.FirstOrDefault(k => k.Name == name);
			if (keyboard is null)
			{
				keyboard = new KeyboardEntry(name, _keepLayout);
				keyboard.PropertyChanged += OnKeyboardChanged;
				keyboard.Handle = deviceHandle;
				_keyboards.Add(keyboard);
				_save();
			}
			else
			{
				keyboard.Handle = deviceHandle;
			}
		}

		keyboard.NotifyUsed();

		if (keyboard.PreferredLayout.Handle is not { } layout) return;
		if (layout == _switcher.CurrentLayout) return;

		_switcher.Activate(layout);
	}

	private void OnKeyboardChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(KeyboardEntry.PreferredLayout)) _save();
	}
}

/// <summary>Converts between the settings file and the keyboards shown in the window.</summary>
internal static class KeyboardSettingsMapper
{
	public static IEnumerable<KeyboardEntry> ToEntries(
		SettingsData settings,
		IReadOnlyList<LayoutOption> layouts,
		LayoutOption keepLayout) =>
		settings.Keyboards.Select(setting =>
		{
			// A layout that is no longer installed falls back to keeping the current layout.
			var layout = layouts.FirstOrDefault(l => l.Handle is { } h && setting.Layout == h) ?? keepLayout;
			return new KeyboardEntry(setting.Name, layout);
		});

	public static SettingsData ToData(IEnumerable<KeyboardEntry> keyboards) =>
		new(SettingsData.CurrentVersion, keyboards
			.Select(k => new KeyboardSetting(k.Name, k.PreferredLayout.Handle is { } h ? h : null))
			.ToList());
}
