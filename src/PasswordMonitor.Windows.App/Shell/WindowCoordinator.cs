using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.App.Services;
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

    public WindowCoordinator(ThemeService themeService)
    {
        _themeService = themeService;
    }

    public IEnumerable<Window> OpenWindows => _openWindows.Values;

    public Window ShowOrActivate(AppWindowKind kind, Func<Window> factory)
    {
        if (_openWindows.TryGetValue(kind, out Window? existing))
        {
            BringToForeground(existing);
            return existing;
        }

        Window created = factory();
        _openWindows[kind] = created;
        created.Closed += (_, _) => _openWindows.Remove(kind);
        _themeService.ApplyTheme(_themeService.CurrentMode, [created]);
        BringToForeground(created);
        return created;
    }

    public void CloseAll()
    {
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
            _ = ShowWindow(hwnd, SwRestore);
            _ = SetForegroundWindow(hwnd);
        }
    }

    private const int SwRestore = 9;

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool ShowWindow(nint hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetForegroundWindow(nint hWnd);
}
