using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.App.Services;
using Windows.Graphics;
using WinRT.Interop;

namespace PasswordMonitor.Windows.App.Shell;

public enum AppWindowKind
{
    MainStatus,
    Logs,
    Settings,
    About,
    PasswordChange,
    ExpirationAlert,
    HelpCenter
}

public sealed class WindowCoordinator
{
    private readonly Dictionary<AppWindowKind, Window> _openWindows = new();
    private readonly ThemeService _themeService;
    private bool _isQuitting;

    public WindowCoordinator(ThemeService themeService)
    {
        _themeService = themeService;
    }

    public IEnumerable<Window> OpenWindows => _openWindows.Values;

    public Window ShowOrActivate(AppWindowKind kind, Func<Window> factory)
    {
        if (_openWindows.TryGetValue(kind, out Window? existing))
        {
            existing.AppWindow?.Show();
            BringToForeground(existing);
            _themeService.ApplyNativeTitleBar(existing);
            return existing;
        }

        Window created = factory();
        _openWindows[kind] = created;
        created.Closed += (_, _) => _openWindows.Remove(kind);
        if (kind == AppWindowKind.MainStatus && created.AppWindow is AppWindow mainAppWindow)
        {
            mainAppWindow.Closing += (_, args) =>
            {
                if (!_isQuitting)
                {
                    args.Cancel = true;
                    mainAppWindow.Hide();
                }
            };
        }

        ConfigureWindowGeometry(kind, created);
        _themeService.ApplyTheme(_themeService.CurrentMode, [created]);
        BringToForeground(created);
        _themeService.ApplyNativeTitleBar(created);
        return created;
    }

    public void CloseAll()
    {
        _isQuitting = true;
        foreach (Window window in _openWindows.Values.ToArray())
        {
            window.Close();
        }

        _openWindows.Clear();
    }

    public static void BringToForeground(Window window)
    {
        window.Activate();
        nint hwnd = WindowNative.GetWindowHandle(window);
        if (hwnd != nint.Zero)
        {
            if (IsIconic(hwnd))
            {
                _ = ShowWindow(hwnd, SwRestore);
            }

            _ = SetForegroundWindow(hwnd);
        }
    }

    private static void ConfigureWindowGeometry(AppWindowKind kind, Window window)
    {
        AppWindow? appWindow = window.AppWindow;
        if (appWindow is null)
        {
            return;
        }

        (int dipWidth, int dipHeight, bool isResizable, bool isMaximizable, bool isAlwaysOnTop) = kind switch
        {
            AppWindowKind.MainStatus => (390, 520, false, false, false),
            AppWindowKind.Settings => (720, 580, true, false, false),
            AppWindowKind.PasswordChange => (500, 580, false, false, false),
            AppWindowKind.ExpirationAlert => (500, 520, false, false, true),
            AppWindowKind.About => (560, 300, false, false, false),
            AppWindowKind.HelpCenter => (760, 640, true, true, false),
            AppWindowKind.Logs => (860, 560, true, true, false),
            _ => (600, 480, true, true, false)
        };

        nint hwnd = WindowNative.GetWindowHandle(window);
        uint dpi = hwnd != nint.Zero ? GetDpiForWindow(hwnd) : 96u;
        double scale = dpi > 0 ? dpi / 96.0 : 1.0;

        int physWidth = (int)Math.Round(dipWidth * scale);
        int physHeight = (int)Math.Round(dipHeight * scale);

        DisplayArea? displayArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary);
        if (displayArea is not null)
        {
            RectInt32 workArea = displayArea.WorkArea;
            physWidth = Math.Min(physWidth, Math.Max(320, workArea.Width - 40));
            physHeight = Math.Min(physHeight, Math.Max(260, workArea.Height - 40));

            int x = workArea.X + (workArea.Width - physWidth) / 2;
            int y = workArea.Y + (workArea.Height - physHeight) / 2;
            appWindow.MoveAndResize(new RectInt32(x, y, physWidth, physHeight));
        }
        else
        {
            appWindow.Resize(new SizeInt32(physWidth, physHeight));
        }

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = isResizable;
            presenter.IsMaximizable = isMaximizable;
            presenter.IsAlwaysOnTop = isAlwaysOnTop;
        }
    }

    private const int SwRestore = 9;

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool IsIconic(nint hWnd);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool ShowWindow(nint hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetDpiForWindow(nint hWnd);
}
