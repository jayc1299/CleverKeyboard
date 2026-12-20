using System.Drawing;
using System.Windows;
using WinForms = System.Windows.Forms;

namespace CleverKeyboard;

// The tray icon and mutex are disposed in OnExit, which is the end of the app's life.
#pragma warning disable CA1001
public partial class App : Application
#pragma warning restore CA1001
{
	private Mutex? _singleInstance;
	private WinForms.NotifyIcon? _trayIcon;
	private MainWindow? _window;

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);

		// A second copy just exits.
		_singleInstance = new Mutex(initiallyOwned: true, @"Local\CleverKeyboard.SingleInstance", out var isFirst);
		if (!isFirst)
		{
			Shutdown();
			return;
		}

		var exePath = Environment.ProcessPath!;
		var viewModel = new MainViewModel(
			new SettingsStore(SettingsStore.DefaultPath),
			new StartupRegistration(StartupRegistration.DefaultRunKeyPath, StartupRegistration.DefaultValueName, exePath),
			new WindowsLayoutSwitcher());

		_window = new MainWindow(viewModel);
		MainWindow = _window;
		if (!_window.RegisterInputSink())
		{
			MessageBox.Show("Clever Keyboard could not start listening to keyboards.", "Clever Keyboard",
				MessageBoxButton.OK, MessageBoxImage.Error);
			Shutdown(1);
			return;
		}

		CreateTrayIcon(exePath);
		if (viewModel.FirstRun) _window.Show();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		_trayIcon?.Dispose();
		if (_singleInstance is not null)
		{
			try
			{
				_singleInstance.ReleaseMutex();
			}
			catch (ApplicationException)
			{
				// Not owned: this was a second copy.
			}

			_singleInstance.Dispose();
		}

		base.OnExit(e);
	}

	private void CreateTrayIcon(string exePath)
	{
		var menu = new WinForms.ContextMenuStrip();
		menu.Items.Add("Open", null, (_, _) => ShowWindow());
		menu.Items.Add("Close", null, (_, _) => ExitApp());

		_trayIcon = new WinForms.NotifyIcon
		{
			Icon = Icon.ExtractAssociatedIcon(exePath),
			Text = "Clever Keyboard",
			ContextMenuStrip = menu,
			Visible = true,
		};
		_trayIcon.DoubleClick += (_, _) => ShowWindow();
	}

	private void ShowWindow()
	{
		if (_window is null) return;
		_window.Show();
		_window.WindowState = WindowState.Normal;
		_window.Activate();
	}

	private void ExitApp()
	{
		_window?.PrepareToExit();
		Shutdown();
	}
}
