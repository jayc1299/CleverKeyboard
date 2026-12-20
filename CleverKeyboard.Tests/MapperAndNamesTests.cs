namespace CleverKeyboard.Tests;

public sealed class MapperAndNamesTests
{
	private static readonly LayoutOption Keep = new(null, "Keep current layout");
	private static readonly LayoutOption Uk = new(0x08090809, "United Kingdom");
	private static readonly LayoutOption Us = new(0x04090409, "US");

	[Fact]
	public void Settings_round_trip_through_entries()
	{
		var data = new SettingsData(1, [new KeyboardSetting("A", 0x04090409), new KeyboardSetting("B", null)]);

		var entries = KeyboardSettingsMapper.ToEntries(data, [Keep, Uk, Us], Keep).ToList();

		Assert.Equal(Us, entries[0].PreferredLayout);
		Assert.Equal(Keep, entries[1].PreferredLayout);
		Assert.Equal(data.Keyboards, KeyboardSettingsMapper.ToData(entries).Keyboards);
	}

	[Fact]
	public void A_layout_that_is_no_longer_installed_falls_back_to_keep()
	{
		var data = new SettingsData(1, [new KeyboardSetting("A", 0x04090409)]);

		var entry = KeyboardSettingsMapper.ToEntries(data, [Keep, Uk], Keep).Single();

		Assert.Equal(Keep, entry.PreferredLayout);
	}

	[Theory]
	[InlineData(0x08090809, "00000809")] // United Kingdom, the language's default layout
	[InlineData(0x04090409, "00000409")] // US
	[InlineData(0x00020409, "00020409")] // a non-default layout carries its own id
	public void Klid_is_worked_out_from_the_layout_handle(int handle, string expected)
	{
		Assert.Equal(expected, LayoutNames.KlidFor(handle));
	}

	[Fact]
	public void Special_layouts_need_a_registry_lookup()
	{
		Assert.Null(LayoutNames.KlidFor(unchecked((nint) 0xF0010409)));
	}
}
