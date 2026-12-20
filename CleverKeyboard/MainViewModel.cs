using System.IO;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Security;

namespace CleverKeyboard;

internal sealed class MainViewModel : INotifyPropertyChanged
{
	private readonly SettingsStore _store;
	private readonly StartupRegistration _startup;
	private readonly KeyboardTracker _tracker;

	public MainViewModel(SettingsStore store, StartupRegistration startup, ILayoutSwitcher switcher)
	{
		_store = store;
		_startup = startup;

		KeepLayout = new LayoutOption(null, "Keep current layout");
		Layouts = NativeMethods.GetKeyboardLayouts()
			.Select(handle => new LayoutOption(handle, LayoutNames.Describe(handle)))
			.Prepend(KeepLayout)
			.ToList();

		var settings = store.Load();
		FirstRun = settings is null;
		Keyboards = settings is null
			? []
			: new ObservableCollection<KeyboardEntry>(KeyboardSettingsMapper.ToEntries(settings, Layouts, KeepLayout));

		_tracker = new KeyboardTracker(Keyboards, KeepLayout, NativeMethods.GetRawInputDeviceName, switcher, Save);
	}

	public LayoutOption KeepLayout { get; }

	public bool FirstRun { get; }

	/// <summary>Layouts that can be chosen for a keyboard.</summary>
	public IReadOnlyList<LayoutOption> Layouts { get; }

	/// <summary>Keyboards that have been used.</summary>
	public ObservableCollection<KeyboardEntry> Keyboards { get; }

	/// <summary>Whether the app starts with Windows.</summary>
	public bool AutoStart
	{
		get => ReadAutoStart();
		set
		{
			try
			{
				if (value) _startup.Enable();
				else _startup.Disable();
			}
			catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
			{
				// Blocked (for example by policy). The checkbox is reset to the real state below.
			}

			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AutoStart)));
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	public void OnInput(nint deviceHandle) => _tracker.OnInput(deviceHandle);

	private bool ReadAutoStart()
	{
		try
		{
			return _startup.IsEnabled;
		}
		catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
		{
			return false;
		}
	}

	private void Save() => _store.Save(KeyboardSettingsMapper.ToData(Keyboards));
}
