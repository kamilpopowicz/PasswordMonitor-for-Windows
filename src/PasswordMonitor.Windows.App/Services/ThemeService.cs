using Microsoft.UI.Xaml;

namespace PasswordMonitor.Windows.App.Services;

public enum AppThemeMode
{
    Auto,
    Light,
    Dark
}

public sealed class ThemeService
{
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
            }
        }
    }
}
