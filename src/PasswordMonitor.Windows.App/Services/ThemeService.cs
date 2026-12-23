using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace PasswordMonitor.Windows.App.Services;

public enum AppThemeMode
{
    Auto,
    Light,
    Dark
}

public sealed class ThemeService
{
    private const int DwmwaUseImmersiveDarkMode = 20;

    public AppThemeMode CurrentMode { get; private set; } = AppThemeMode.Auto;

    public static ElementTheme ToElementTheme(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Light => ElementTheme.Light,
        AppThemeMode.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default
    };

    public void ApplyTheme(AppThemeMode mode, IEnumerable<Window> openWindows)
    {
        CurrentMode = mode;
        ElementTheme elementTheme = ToElementTheme(mode);

        foreach (Window window in openWindows)
        {
            bool useDarkTitleBar = mode == AppThemeMode.Dark;
            if (window.Content is FrameworkElement root)
            {
                root.RequestedTheme = elementTheme;
                if (mode == AppThemeMode.Auto)
                {
                    useDarkTitleBar = root.ActualTheme == ElementTheme.Dark;
                }
            }

            ApplyNativeTitleBarTheme(window, useDarkTitleBar);
        }
    }

    private static void ApplyNativeTitleBarTheme(Window window, bool useDark)
    {
        nint hwnd = WindowNative.GetWindowHandle(window);
        if (hwnd == nint.Zero)
        {
            return;
        }

        int value = useDark ? 1 : 0;
        _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref value, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int attrValue, int attrSize);
}
