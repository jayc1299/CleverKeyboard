using System.IO;
using System.Text.Json;

namespace CleverKeyboard;

/// <summary>One keyboard and the layout chosen for it. A null layout means "keep the current layout".</summary>
internal sealed record KeyboardSetting(string Name, long? Layout);

internal sealed record SettingsData(int Version, IReadOnlyList<KeyboardSetting> Keyboards)
{
	public const int CurrentVersion = 1;

	/// <summary>True for settings this version understands. Anything else is treated as a first run.</summary>
	public bool IsValid() =>
		Version == CurrentVersion &&
		Keyboards is not null &&
		Keyboards.All(k => k is not null && !string.IsNullOrEmpty(k.Name)) &&
		Keyboards.Select(k => k.Name).Distinct(StringComparer.Ordinal).Count() == Keyboards.Count;
}

/// <summary>Reads and writes the settings file. Never throws for I/O or format problems.</summary>
internal sealed class SettingsStore(string filePath)
{
	private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

	/// <summary>%LOCALAPPDATA%\CleverKeyboard\settings.json</summary>
	public static string DefaultPath { get; } = Path.Combine(
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		"CleverKeyboard",
		"settings.json");

	/// <summary>Returns the saved settings, or null if the file is missing, unreadable or corrupt.</summary>
	public SettingsData? Load()
	{
		try
		{
			using var stream = File.OpenRead(filePath);
			var data = JsonSerializer.Deserialize<SettingsData>(stream, Options);
			return data is not null && data.IsValid() ? data : null;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
		{
			return null;
		}
	}

	/// <summary>Writes to a temporary file and moves it into place, so a crash never leaves a half-written file.</summary>
	public bool Save(SettingsData data)
	{
		var temporary = filePath + ".tmp";
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
			using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
			{
				JsonSerializer.Serialize(stream, data, Options);
				stream.Flush(true);
			}

			File.Move(temporary, filePath, overwrite: true);
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			TryDelete(temporary);
			return false;
		}
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			// Nothing more can be done; the temporary file is overwritten by the next save.
		}
	}
}
