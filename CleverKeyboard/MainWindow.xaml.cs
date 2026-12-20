using System.Windows;
using System.Windows.Interop;

namespace CleverKeyboard;

internal sealed partial class MainWindow : Window
{
	private readonly MainViewModel _viewModel;
	private bool _exiting;

	public MainWindow(MainViewModel viewModel)
	{
		_viewModel = viewModel;
		DataContext = viewModel;
		InitializeComponent();

		Closing += (_, args) =>
		{
			if (_exiting) return;
			Hide();
			args.Cancel = true;
		};
	}

	/// <summary>Registers to hear about every keyboard input. Returns false if Windows refuses.</summary>
	public bool RegisterInputSink()
	{
		var handle = new WindowInteropHelper(this).EnsureHandle();
		if (!NativeMethods.RegisterInputSink(handle)) return false;

		HwndSource.FromHwnd(handle)?.AddHook(WndProc);
		return true;
	}

	/// <summary>Lets the window close for real instead of hiding.</summary>
	public void PrepareToExit() => _exiting = true;

	private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
	{
		if (message != NativeMethods.WmInput) return 0;

		try
		{
			_viewModel.OnInput(NativeMethods.GetRawInputDevice(lParam));
		}
#pragma warning disable CA1031 // A failure while handling one keypress must never take the app down.
		catch (Exception)
#pragma warning restore CA1031
		{
		}

		// Not handled, so the default window procedure still cleans up the input as Windows requires.
		return 0;
	}
}
