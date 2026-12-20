namespace CleverKeyboard.Tests;

public sealed class SettingsStoreTests : IDisposable
{
	private readonly string _directory = Path.Combine(Path.GetTempPath(), "CleverKeyboardTests-" + Guid.NewGuid());

	private string FilePath => Path.Combine(_directory, "nested", "settings.json");

	public void Dispose()
	{
		if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
	}

	[Fact]
	public void Missing_file_is_a_first_run()
	{
		Assert.Null(new SettingsStore(FilePath).Load());
	}

	[Fact]
	public void Saved_settings_load_back_unchanged()
	{
		var store = new SettingsStore(FilePath);
		var data = new SettingsData(1, [new KeyboardSetting(@"\\?\HID#A", 0x04090409), new KeyboardSetting(@"\\?\HID#B", null)]);

		Assert.True(store.Save(data));
		var loaded = store.Load();

		Assert.NotNull(loaded);
		Assert.Equal(data.Keyboards, loaded.Keyboards);
	}

	[Fact]
	public void Save_replaces_an_existing_file_and_leaves_no_temporary_file()
	{
		var store = new SettingsStore(FilePath);
		Assert.True(store.Save(new SettingsData(1, [new KeyboardSetting("A", null)])));
		Assert.True(store.Save(new SettingsData(1, [new KeyboardSetting("B", 5)])));

		Assert.Equal("B", Assert.Single(store.Load()!.Keyboards).Name);
		Assert.Equal([FilePath], Directory.GetFiles(Path.GetDirectoryName(FilePath)!));
	}

	[Theory]
	[InlineData("")]
	[InlineData("not json")]
	[InlineData("{")]
	[InlineData("null")]
	[InlineData("[]")]
	[InlineData("{\"Version\":99,\"Keyboards\":[]}")]
	[InlineData("{\"Version\":1,\"Keyboards\":null}")]
	[InlineData("{\"Version\":1,\"Keyboards\":[{\"Name\":\"\",\"Layout\":null}]}")]
	[InlineData("{\"Version\":1,\"Keyboards\":[{\"Name\":\"A\",\"Layout\":null},{\"Name\":\"A\",\"Layout\":1}]}")]
	[InlineData("{\"Version\":1,\"Keyboards\":[{\"Name\":\"A\",\"Layout\":\"text\"}]}")]
	public void Corrupt_file_is_a_first_run(string content)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
		File.WriteAllText(FilePath, content);

		Assert.Null(new SettingsStore(FilePath).Load());
	}

	[Fact]
	public void Save_failure_is_reported_not_thrown()
	{
		// A file where the directory should be makes the save impossible.
		Directory.CreateDirectory(_directory);
		var blocker = Path.Combine(_directory, "blocker");
		File.WriteAllText(blocker, "x");

		var store = new SettingsStore(Path.Combine(blocker, "settings.json"));

		Assert.False(store.Save(new SettingsData(1, [])));
	}
}
