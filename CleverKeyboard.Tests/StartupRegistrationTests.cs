using Microsoft.Win32;

namespace CleverKeyboard.Tests;

public sealed class StartupRegistrationTests : IDisposable
{
	private const string ExePath = @"C:\Program Files\Clever Keyboard\CleverKeyboard.exe";

	private readonly string _runKey = @"Software\CleverKeyboardTests\" + Guid.NewGuid();

	public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_runKey, throwOnMissingSubKey: false);

	[Fact]
	public void The_path_is_quoted()
	{
		Assert.Equal("\"" + ExePath + "\"", StartupRegistration.Quote(ExePath));
	}

	[Fact]
	public void Enable_stores_the_quoted_path()
	{
		var startup = new StartupRegistration(_runKey, "CleverKeyboard", ExePath);

		startup.Enable();

		using var key = Registry.CurrentUser.OpenSubKey(_runKey);
		Assert.Equal(StartupRegistration.Quote(ExePath), key!.GetValue("CleverKeyboard"));
		Assert.True(startup.IsEnabled);
	}

	[Fact]
	public void Disable_removes_the_value()
	{
		var startup = new StartupRegistration(_runKey, "CleverKeyboard", ExePath);
		startup.Enable();

		startup.Disable();

		Assert.False(startup.IsEnabled);
	}

	[Fact]
	public void Disable_when_never_enabled_does_not_throw()
	{
		var startup = new StartupRegistration(_runKey, "CleverKeyboard", ExePath);

		startup.Disable();
		Registry.CurrentUser.CreateSubKey(_runKey).Dispose();
		startup.Disable();

		Assert.False(startup.IsEnabled);
	}

	[Fact]
	public void A_value_for_a_different_path_is_not_enabled()
	{
		var startup = new StartupRegistration(_runKey, "CleverKeyboard", ExePath);
		using (var key = Registry.CurrentUser.CreateSubKey(_runKey)) key.SetValue("CleverKeyboard", @"C:\Other\App.exe");

		Assert.False(startup.IsEnabled);
	}
}
