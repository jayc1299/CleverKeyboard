using System.Collections.ObjectModel;

namespace CleverKeyboard.Tests;

public sealed class KeyboardTrackerTests
{
	private static readonly LayoutOption Keep = new(null, "Keep current layout");
	private static readonly LayoutOption Uk = new(0x08090809, "United Kingdom");
	private static readonly LayoutOption Us = new(0x04090409, "US");

	private readonly ObservableCollection<KeyboardEntry> _keyboards = [];
	private readonly Dictionary<nint, string?> _names = new() { [1] = "joro", [2] = "laptop" };
	private readonly FakeSwitcher _switcher = new();
	private readonly KeyboardTracker _tracker;
	private int _saves;

	public KeyboardTrackerTests()
	{
		_tracker = new KeyboardTracker(_keyboards, Keep, h => _names.GetValueOrDefault(h), _switcher, () => _saves++);
	}

	[Fact]
	public void A_new_keyboard_is_added_and_saved_once()
	{
		_tracker.OnInput(1);

		var keyboard = Assert.Single(_keyboards);
		Assert.Equal("joro", keyboard.Name);
		Assert.Equal(Keep, keyboard.PreferredLayout);
		Assert.Equal(1, _saves);
	}

	[Fact]
	public void Repeat_keypresses_do_not_save()
	{
		_tracker.OnInput(1);
		_saves = 0;

		for (var i = 0; i < 50; i++) _tracker.OnInput(1);

		Assert.Equal(0, _saves);
		Assert.Single(_keyboards);
	}

	[Fact]
	public void Using_a_keyboard_raises_a_used_notification_without_a_settings_change()
	{
		_tracker.OnInput(1);
		var changed = new List<string?>();
		_keyboards[0].PropertyChanged += (_, e) => changed.Add(e.PropertyName);

		_tracker.OnInput(1);

		Assert.Equal([nameof(KeyboardEntry.Name)], changed);
	}

	[Fact]
	public void Changing_the_layout_saves()
	{
		_tracker.OnInput(1);
		_saves = 0;

		_keyboards[0].PreferredLayout = Us;
		Assert.Equal(1, _saves);

		_keyboards[0].PreferredLayout = Us;
		Assert.Equal(1, _saves);
	}

	[Fact]
	public void Input_with_no_device_is_ignored()
	{
		_tracker.OnInput(0);

		Assert.Empty(_keyboards);
		Assert.Equal(0, _saves);
		Assert.Empty(_switcher.Activated);
	}

	[Fact]
	public void A_device_whose_name_cannot_be_read_is_ignored()
	{
		_tracker.OnInput(99);

		Assert.Empty(_keyboards);
		Assert.Equal(0, _saves);
	}

	[Fact]
	public void Each_keyboard_switches_to_its_own_layout()
	{
		_tracker.OnInput(1);
		_tracker.OnInput(2);
		_keyboards[0].PreferredLayout = Us;
		_keyboards[1].PreferredLayout = Uk;

		_switcher.Current = Uk.Handle!.Value;
		_tracker.OnInput(1);
		Assert.Equal([Us.Handle!.Value], _switcher.Activated);

		_switcher.Current = Us.Handle!.Value;
		_tracker.OnInput(2);
		Assert.Equal([Us.Handle!.Value, Uk.Handle!.Value], _switcher.Activated);
	}

	[Fact]
	public void No_switch_when_the_layout_is_already_right_or_set_to_keep()
	{
		_tracker.OnInput(1);
		_tracker.OnInput(1);
		Assert.Empty(_switcher.Activated);

		_keyboards[0].PreferredLayout = Us;
		_switcher.Current = Us.Handle!.Value;
		_tracker.OnInput(1);
		Assert.Empty(_switcher.Activated);
	}

	[Fact]
	public void A_known_keyboard_with_a_new_handle_is_matched_by_name()
	{
		_tracker.OnInput(1);
		_keyboards[0].PreferredLayout = Us;
		_saves = 0;

		_names[7] = "joro"; // same keyboard, reconnected
		_switcher.Current = Uk.Handle!.Value;
		_tracker.OnInput(7);

		Assert.Single(_keyboards);
		Assert.Equal(7, _keyboards[0].Handle);
		Assert.Equal(0, _saves);
		Assert.Equal([Us.Handle!.Value], _switcher.Activated);
	}

	[Fact]
	public void Keyboards_loaded_from_settings_are_tracked_too()
	{
		var loaded = new KeyboardEntry("joro", Us);
		var keyboards = new ObservableCollection<KeyboardEntry> { loaded };
		var saves = 0;
		_ = new KeyboardTracker(keyboards, Keep, h => _names.GetValueOrDefault(h), _switcher, () => saves++);

		loaded.PreferredLayout = Uk;

		Assert.Equal(1, saves);
	}

	private sealed class FakeSwitcher : ILayoutSwitcher
	{
		public nint Current { get; set; }

		public List<nint> Activated { get; } = [];

		nint ILayoutSwitcher.CurrentLayout => Current;

		public void Activate(nint layout) => Activated.Add(layout);
	}
}
