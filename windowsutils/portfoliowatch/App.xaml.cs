using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace PortfolioWatch;

public partial class App : Application
{
    private const int SwRestore = 9;
    private Mutex? _mutex;
    private bool _ownsMutex;

    public App()
    {
        InitializeComponent();
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                args.Exception.Message,
                "Portfolio Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(false, @"Local\PortfolioWatch.SingleInstance");
        try
        {
            _ownsMutex = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            _ownsMutex = true;
        }

        if (!_ownsMutex)
        {
            ActivateExisting();
            Shutdown();
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_ownsMutex)
        {
            try
            {
                _mutex?.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // The mutex was already released.
            }
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }

    private static void ActivateExisting()
    {
        var current = Process.GetCurrentProcess();
        foreach (var process in Process.GetProcessesByName(current.ProcessName))
        {
            if (process.Id == current.Id)
                continue;

            var handle = process.MainWindowHandle;
            if (handle == IntPtr.Zero)
                continue;

            ShowWindow(handle, SwRestore);
            SetForegroundWindow(handle);
            break;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
