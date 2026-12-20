using Microsoft.Win32;

namespace CleverKeyboard;

/// <summary>Start with Windows, via the current user's Run key. Needs no administrator rights.</summary>
internal sealed class StartupRegistration(string runKeyPath, string valueName, string exePath)
{
	public const string DefaultRunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
	public const string DefaultValueName = "CleverKeyboard";

	/// <summary>The command line stored in the Run value. Quoted so a path with spaces is not misread.</summary>
	public static string Quote(string path) => $"\"{path}\"";

	public bool IsEnabled
	{
		get
		{
			using var key = Registry.CurrentUser.OpenSubKey(runKeyPath);
			return key?.GetValue(valueName) as string == Quote(exePath);
		}
	}

	public void Enable()
	{
		using var key = Registry.CurrentUser.CreateSubKey(runKeyPath, writable: true);
		key.SetValue(valueName, Quote(exePath), RegistryValueKind.String);
	}

	public void Disable()
	{
		using var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true);
		key?.DeleteValue(valueName, throwOnMissingValue: false);
	}
}
