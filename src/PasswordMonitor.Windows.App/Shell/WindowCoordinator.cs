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
    private const double FlyoutToggleDebounceMs = 250.0;

    private readonly Dictionary<AppWindowKind, Window> _openWindows = new();
    private readonly ThemeService _themeService;
    private bool _isQuitting;
    private DateTimeOffset _lastMainFlyoutHideUtc = DateTimeOffset.MinValue;

    public WindowCoordinator(ThemeService themeService)
    {
        _themeService = themeService;
    }

    public IEnumerable<Window> OpenWindows => _openWindows.Values;

    /// <summary>
    /// Toggles the tray-anchored MainStatus flyout on tray left-click, debouncing the
    /// immediate Deactivated->Hide event that Windows fires just before WM_LBUTTONUP.
    /// </summary>
    public Window? ToggleMainFlyout(Func<Window> factory)
    {
        if (_openWindows.TryGetValue(AppWindowKind.MainStatus, out Window? existing)
            && existing.AppWindow is AppWindow existingAppWindow)
        {
            if (existingAppWindow.IsVisible)
            {
                existingAppWindow.Hide();
                _lastMainFlyoutHideUtc = DateTimeOffset.UtcNow;
                return existing;
            }

            if ((DateTimeOffset.UtcNow - _lastMainFlyoutHideUtc).TotalMilliseconds < FlyoutToggleDebounceMs)
            {
                return existing;
            }
        }

        return ShowOrActivate(AppWindowKind.MainStatus, factory);
    }

    public Window ShowOrActivate(AppWindowKind kind, Func<Window> factory)
    {
        if (_openWindows.TryGetValue(kind, out Window? existing))
        {
            if (kind == AppWindowKind.MainStatus)
            {
                ConfigureWindowGeometry(kind, existing);
            }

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
                    _lastMainFlyoutHideUtc = DateTimeOffset.UtcNow;
                }
            };

            created.Activated += (_, args) =>
            {
                if (args.WindowActivationState == WindowActivationState.Deactivated
                    && !_isQuitting
                    && mainAppWindow.IsVisible)
                {
                    mainAppWindow.Hide();
                    _lastMainFlyoutHideUtc = DateTimeOffset.UtcNow;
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

        ApplyAppIcon(appWindow);

        bool isTrayFlyout = kind == AppWindowKind.MainStatus;
        (int dipWidth, int dipHeight, bool isResizable, bool isMaximizable, bool isAlwaysOnTop) = kind switch
        {
            AppWindowKind.MainStatus => (380, 485, false, false, true),
            AppWindowKind.Settings => (720, 580, true, false, false),
            AppWindowKind.PasswordChange => (500, 580, false, false, false),
            AppWindowKind.ExpirationAlert => (500, 520, false, false, true),
            AppWindowKind.About => (560, 300, false, false, false),
            AppWindowKind.HelpCenter => (760, 640, true, true, false),
            AppWindowKind.Logs => (860, 560, true, true, false),
            _ => (600, 480, true, true, false)
        };

        appWindow.IsShownInSwitchers = !isTrayFlyout;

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

            int x;
            int y;
            if (isTrayFlyout)
            {
                int margin = (int)Math.Round(12 * scale);
                x = workArea.X + workArea.Width - physWidth - margin;
                y = workArea.Y + workArea.Height - physHeight - margin;
            }
            else
            {
                x = workArea.X + (workArea.Width - physWidth) / 2;
                y = workArea.Y + (workArea.Height - physHeight) / 2;
            }

            appWindow.MoveAndResize(new RectInt32(x, y, physWidth, physHeight));
        }
        else
        {
            appWindow.Resize(new SizeInt32(physWidth, physHeight));
        }

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            if (isTrayFlyout)
            {
                presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
                presenter.IsMinimizable = false;
            }

            presenter.IsResizable = isResizable;
            presenter.IsMaximizable = isMaximizable;
            presenter.IsAlwaysOnTop = isAlwaysOnTop;
        }
    }

    private static void ApplyAppIcon(AppWindow appWindow)
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            appWindow.SetIcon(iconPath);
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
