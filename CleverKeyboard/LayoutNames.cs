using System.IO;
using System.Globalization;
using System.Security;
using Microsoft.Win32;

namespace CleverKeyboard;

/// <summary>Turns keyboard layout handles (HKL) into names a person can recognise.</summary>
internal static class LayoutNames
{
	private const string LayoutsKey = @"SYSTEM\CurrentControlSet\Control\Keyboard Layouts";

	/// <summary>
	/// The KLID (registry key name) of a layout handle, or null when it can't be worked out without the registry.
	/// The low word of a handle is the language. The high word is the language again for a language's default
	/// layout, 0xFxxx for special layouts (looked up by "Layout Id"), and otherwise the layout's own id.
	/// </summary>
	public static string? KlidFor(nint layout)
	{
		var value = unchecked((uint) layout);
		var high = value >> 16;
		var low = value & 0xFFFF;

		if (high == low) return $"0000{low:X4}";
		if ((high & 0xF000) == 0xF000) return null;
		return $"{value:X8}";
	}

	/// <summary>The text shown for a layout, e.g. "United Kingdom".</summary>
	public static string Describe(nint layout)
	{
		var value = unchecked((uint) layout);
		var text = LookUp(layout);
		if (!string.IsNullOrEmpty(text)) return text;

		try
		{
			return CultureInfo.GetCultureInfo((int) (value & 0xFFFF)).DisplayName;
		}
		catch (CultureNotFoundException)
		{
			return $"Layout {value:X8}";
		}
	}

	private static string? LookUp(nint layout)
	{
		try
		{
			using var layouts = Registry.LocalMachine.OpenSubKey(LayoutsKey);
			if (layouts is null) return null;

			var klid = KlidFor(layout);
			if (klid is null)
			{
				var layoutId = $"{(unchecked((uint) layout) >> 16) & 0x0FFF:X4}";
				klid = layouts.GetSubKeyNames().FirstOrDefault(name =>
				{
					using var key = layouts.OpenSubKey(name);
					return string.Equals(key?.GetValue("Layout Id") as string, layoutId, StringComparison.OrdinalIgnoreCase);
				});
				if (klid is null) return null;
			}

			using var layoutKey = layouts.OpenSubKey(klid);
			return layoutKey?.GetValue("Layout Text") as string;
		}
		catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
		{
			return null;
		}
	}
}
