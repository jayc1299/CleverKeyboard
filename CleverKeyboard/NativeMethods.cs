using System.Runtime.InteropServices;

namespace CleverKeyboard;

/// <summary>
/// The Win32 calls this app makes, and nothing else.
///
/// Privacy: raw input is only ever read as a *header* (<see cref="RidHeader"/>), which says which device the
/// input came from. The key codes themselves are never requested, read or logged.
/// </summary>
internal static unsafe partial class NativeMethods
{
	public const int WmInput = 0x00FF;

	private const uint BsfPostMessage = 0x00000010;
	private const uint BsmApplications = 0x00000008;
	private const uint RidHeader = 0x10000005;
	private const uint RidevInputSink = 0x00000100;
	private const uint RidiDeviceName = 0x20000007;
	private const uint SpiSetDefaultInputLang = 90;
	private const uint SpifSendChange = 2;
	private const uint WmInputLangChangeRequest = 0x0050;
	private const uint Error = uint.MaxValue;

	/// <summary>Upper bound for a device name (paths are a few hundred characters).</summary>
	private const uint MaxDeviceNameLength = 2048;

	/// <summary>Registers to receive keyboard raw input for all windows, even when not focused.</summary>
	public static bool RegisterInputSink(nint window)
	{
		var device = new RawInputDevice { UsagePage = 1, Usage = 6, Flags = RidevInputSink, Target = window };
		return RegisterRawInputDevices(&device, 1, (uint) sizeof(RawInputDevice));
	}

	/// <summary>Returns the handle of the device an input came from, or 0 if it has none (or on failure).</summary>
	public static nint GetRawInputDevice(nint rawInput)
	{
		RawInputHeader header;
		var size = (uint) sizeof(RawInputHeader);
		var result = GetRawInputData(rawInput, RidHeader, &header, ref size, (uint) sizeof(RawInputHeader));
		return result == Error ? 0 : header.Device;
	}

	/// <summary>Returns the device path of a raw input device, or null if it can't be read.</summary>
	public static string? GetRawInputDeviceName(nint device)
	{
		if (device == 0) return null;

		// For names the size is counted in characters, including the terminating NUL.
		uint length = 0;
		if (GetRawInputDeviceInfo(device, RidiDeviceName, null, ref length) != 0) return null;
		if (length == 0 || length > MaxDeviceNameLength) return null;

		var buffer = new char[length];
		fixed (char* data = buffer)
		{
			var copied = GetRawInputDeviceInfo(device, RidiDeviceName, data, ref length);
			if (copied == Error || copied == 0) return null;
		}

		var end = Array.IndexOf(buffer, '\0');
		return new string(buffer, 0, end < 0 ? buffer.Length : end);
	}

	/// <summary>Returns the keyboard layouts installed for the current user.</summary>
	public static nint[] GetKeyboardLayouts()
	{
		var count = GetKeyboardLayoutList(0, null);
		if (count <= 0) return [];

		var layouts = new nint[count];
		fixed (nint* data = layouts)
		{
			count = GetKeyboardLayoutList(layouts.Length, data);
		}

		return count <= 0 ? [] : layouts[..count];
	}

	/// <summary>Returns the layout of the window being typed into, or 0 if there is none.</summary>
	public static nint GetForegroundLayout()
	{
		var window = GetForegroundWindow();
		if (window == 0) return 0;

		var thread = GetWindowThreadProcessId(window, null);
		return thread == 0 ? 0 : GetKeyboardLayout(thread);
	}

	/// <summary>Asks all applications to switch to the layout, and makes it the default for new windows.</summary>
	public static void ActivateLayout(nint layout)
	{
		var recipients = BsmApplications;
		_ = BroadcastSystemMessage(BsfPostMessage, &recipients, WmInputLangChangeRequest, 0, layout);

		var defaultLayout = layout;
		_ = SystemParametersInfo(SpiSetDefaultInputLang, 0, &defaultLayout, SpifSendChange);
	}

	[LibraryImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool RegisterRawInputDevices(RawInputDevice* devices, uint count, uint size);

	[LibraryImport("user32.dll", SetLastError = true)]
	private static partial uint GetRawInputData(nint rawInput, uint command, void* data, ref uint size, uint headerSize);

	[LibraryImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW", SetLastError = true)]
	private static partial uint GetRawInputDeviceInfo(nint device, uint command, char* data, ref uint size);

	[LibraryImport("user32.dll", EntryPoint = "BroadcastSystemMessageW", SetLastError = true)]
	private static partial int BroadcastSystemMessage(uint flags, uint* recipients, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", SetLastError = true)]
	private static partial int GetKeyboardLayoutList(int count, nint* list);

	[LibraryImport("user32.dll")]
	private static partial nint GetForegroundWindow();

	[LibraryImport("user32.dll")]
	private static partial uint GetWindowThreadProcessId(nint window, uint* processId);

	[LibraryImport("user32.dll")]
	private static partial nint GetKeyboardLayout(uint thread);

	[LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool SystemParametersInfo(uint action, uint param, nint* value, uint flags);

	[StructLayout(LayoutKind.Sequential)]
	private struct RawInputDevice
	{
		public ushort UsagePage;
		public ushort Usage;
		public uint Flags;
		public nint Target;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct RawInputHeader
	{
		public uint Size;
		public uint Type;
		public nint Device;
		public nint WParam;
	}
}
