using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;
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
    private readonly ConditionalWeakTable<FrameworkElement, object> _wiredThemeRoots = new();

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
            if (window.Content is FrameworkElement root)
            {
                root.RequestedTheme = elementTheme;
                WireActualThemeListener(window, root);
            }

            ApplyNativeTitleBar(window);
        }
    }

    public void ApplyNativeTitleBar(Window window)
    {
        bool useDark = CurrentMode switch
        {
            AppThemeMode.Dark => true,
            AppThemeMode.Light => false,
            _ => window.Content is FrameworkElement root && root.ActualTheme == ElementTheme.Dark
        };

        ApplyNativeTitleBarTheme(window, useDark);
    }

    public static Brush? ResolveThemeBrush(FrameworkElement? root, string key)
    {
        string themeKey = ResolveActiveThemeDictionaryKey(root);
        if (Application.Current.Resources.MergedDictionaries is { Count: > 0 } merged)
        {
            foreach (ResourceDictionary dict in merged)
            {
                if (dict.ThemeDictionaries.TryGetValue(themeKey, out object? tdObj)
                    && tdObj is ResourceDictionary td
                    && td.TryGetValue(key, out object? brushObj)
                    && brushObj is Brush themedBrush)
                {
                    return themedBrush;
                }
            }
        }

        return Application.Current.Resources.TryGetValue(key, out object? fallback) && fallback is Brush b ? b : null;
    }

    private static string ResolveActiveThemeDictionaryKey(FrameworkElement? root)
    {
        try
        {
            var accessibility = new AccessibilitySettings();
            if (accessibility.HighContrast)
            {
                return "HighContrast";
            }
        }
        catch (COMException)
        {
            // Fallback to Light/Dark when WinRT accessibility settings are unavailable.
        }

        return root?.ActualTheme == ElementTheme.Light ? "Light" : "Dark";
    }

    private void WireActualThemeListener(Window window, FrameworkElement root)
    {
        if (_wiredThemeRoots.TryGetValue(root, out _))
        {
            return;
        }

        _wiredThemeRoots.Add(root, new object());
        root.ActualThemeChanged += (_, _) => ApplyNativeTitleBar(window);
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
