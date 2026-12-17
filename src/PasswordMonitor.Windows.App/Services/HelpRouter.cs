using System.Diagnostics;
using PasswordMonitor.Windows.Core.Help;

namespace PasswordMonitor.Windows.App.Services;

public sealed record HelpQuickActionHandlers(
    Action OpenAppSettings,
    Action OpenLogs,
    Action CheckPasswordNow);

public sealed class HelpRouter
{
    public TroubleshootingTopicId? SelectedTopic { get; private set; }
    public TroubleshootingCategory? SelectedCategory { get; set; }

    public event EventHandler<TroubleshootingDestination>? NavigationRequested;

    public void Open(TroubleshootingDestination destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        SelectedTopic = destination.Topic;
        SelectedCategory = null;
        NavigationRequested?.Invoke(this, destination);
    }

    public void Open(TroubleshootingTopicId? topic)
    {
        Open(topic.HasValue
            ? TroubleshootingDestination.ForTopic(topic.Value)
            : TroubleshootingDestination.GeneralFaq);
    }

    public void OpenGeneralFaq() => Open(TroubleshootingDestination.GeneralFaq);

    public static void ExecuteQuickAction(FaqQuickActionKind action, HelpQuickActionHandlers handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);

        switch (action)
        {
            case FaqQuickActionKind.OpenWindowsNotificationSettings:
                LaunchSettingsUri("ms-settings:notifications");
                break;
            case FaqQuickActionKind.OpenWindowsSignInSettings:
                LaunchSettingsUri("ms-settings:signinoptions");
                break;
            case FaqQuickActionKind.OpenWindowsStartupSettings:
                LaunchSettingsUri("ms-settings:startupapps");
                break;
            case FaqQuickActionKind.OpenAppSettings:
                handlers.OpenAppSettings();
                break;
            case FaqQuickActionKind.OpenLogs:
                handlers.OpenLogs();
                break;
            case FaqQuickActionKind.CheckPasswordNow:
                handlers.CheckPasswordNow();
                break;
        }
    }

    private static void LaunchSettingsUri(string uri)
    {
        _ = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
    }
}
