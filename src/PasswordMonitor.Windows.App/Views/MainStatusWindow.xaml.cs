using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.State;
using Windows.System;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class MainStatusWindow : Window
{
    private readonly LocalizationService _localization;
    private readonly Func<Task> _checkNowAction;
    private readonly Action _openLogsAction;
    private readonly Action _quitAction;

    public MainStatusWindow(
        LocalizationService localization,
        Func<Task> checkNowAction,
        Action openLogsAction,
        Action quitAction)
    {
        _localization = localization;
        _checkNowAction = checkNowAction;
        _openLogsAction = openLogsAction;
        _quitAction = quitAction;

        InitializeComponent();
        ApplyLocalizedLabels();
        WireKeyboardShortcuts();
    }

    public void RenderState(AppSemanticState state)
    {
        StatusHeadlineText.Text = ResolveStatusHeadline(state.StatusKind);

        if (state.RemainingUnit.HasValue)
        {
            HeroCountdownText.Text = _localization.FormatRemainingUnit(state.RemainingUnit.Value);
        }
        else
        {
            HeroCountdownText.Text = "—";
        }

        if (state.ExpirationUtc.HasValue)
        {
            PasswordExpirationDisplay display = PasswordExpirationMath.ExpirationDisplay(
                state.ExpirationUtc.Value,
                _localization.CurrentCulture);
            ExpirationDateText.Text = _localization.Format("ExpirationDateFormat", display.WeekdayText, display.DateTimeText);
            ExpirationDateText.Visibility = Visibility.Visible;
        }
        else
        {
            ExpirationDateText.Visibility = Visibility.Collapsed;
        }

        WeekendGuardBanner.Visibility = state.IsWeekendGuardActive ? Visibility.Visible : Visibility.Collapsed;
        WeekendGuardText.Text = _localization.GetString("WeekendGuardNotice");

        if (state.RemainingProgress.HasValue)
        {
            LifetimeProgressBar.Value = state.RemainingProgress.Value * 100.0;
            LifetimeProgressBar.Visibility = Visibility.Visible;
        }
        else
        {
            LifetimeProgressBar.Visibility = Visibility.Collapsed;
        }

        if (state.LastFetchedUtc.HasValue)
        {
            string localTime = state.LastFetchedUtc.Value.ToLocalTime().ToString("g", _localization.CurrentCulture);
            LastCheckedText.Text = _localization.Format("LastCheckedFormat", localTime);
        }
        else
        {
            LastCheckedText.Text = string.Empty;
        }

        CheckNowButton.IsEnabled = !state.IsCheckingInBackground;
    }

    private void ApplyLocalizedLabels()
    {
        Title = _localization.GetString("AppTitle");
        CheckNowButton.Content = _localization.GetString("ActionCheckNow");
        LogsButton.Content = _localization.GetString("ActionLogs");
        QuitButton.Content = _localization.GetString("ActionQuit");

        string version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.2.0";
        VersionFooterText.Text = $"{AppMetadata.ProductName} v{version}";
    }

    private void WireKeyboardShortcuts()
    {
        if (Content is UIElement root)
        {
            var openLogsShortcut = new KeyboardAccelerator
            {
                Key = VirtualKey.L,
                Modifiers = VirtualKeyModifiers.Control
            };
            openLogsShortcut.Invoked += (_, args) =>
            {
                args.Handled = true;
                _openLogsAction();
            };
            root.KeyboardAccelerators.Add(openLogsShortcut);
        }
    }

    private string ResolveStatusHeadline(AppStatusKind kind) => kind switch
    {
        AppStatusKind.Checking => _localization.GetString("StatusChecking"),
        AppStatusKind.Healthy => _localization.GetString("StatusHealthy"),
        AppStatusKind.Warning => _localization.GetString("StatusWarning"),
        AppStatusKind.Critical => _localization.GetString("StatusCritical"),
        AppStatusKind.Expired => _localization.GetString("StatusExpired"),
        AppStatusKind.PasswordNeverExpires => _localization.GetString("StatusPasswordNeverExpires"),
        AppStatusKind.MustChangeAtNextLogon => _localization.GetString("StatusMustChangeAtNextLogon"),
        AppStatusKind.OfflineCache => _localization.GetString("StatusOfflineCache"),
        AppStatusKind.NoDomain => _localization.GetString("StatusNoDomain"),
        AppStatusKind.UnsupportedIdentity => _localization.GetString("StatusUnsupportedIdentity"),
        AppStatusKind.VpnRequiredOrDcUnavailable => _localization.GetString("StatusVpnRequired"),
        AppStatusKind.CriticalUpdateRequired => _localization.GetString("StatusCriticalUpdate"),
        AppStatusKind.ErrorFatal => _localization.GetString("StatusErrorFatal"),
        _ => _localization.GetString("StatusErrorRecoverable")
    };

    private async void OnCheckNowClicked(object sender, RoutedEventArgs e)
    {
        await _checkNowAction();
    }

    private void OnOpenLogsClicked(object sender, RoutedEventArgs e)
    {
        _openLogsAction();
    }

    private void OnQuitClicked(object sender, RoutedEventArgs e)
    {
        _quitAction();
    }
}
