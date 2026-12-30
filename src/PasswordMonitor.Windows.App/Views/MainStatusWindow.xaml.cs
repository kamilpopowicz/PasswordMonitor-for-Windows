using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Help;
using PasswordMonitor.Windows.Core.State;
using Windows.System;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class MainStatusWindow : Window
{
    private readonly LocalizationService _localization;
    private readonly Func<Task> _checkNowAction;
    private readonly Action _openPasswordChangeAction;
    private readonly Action _openSettingsAction;
    private readonly Action _openLogsAction;
    private readonly Action<TroubleshootingDestination> _openHelpAction;
    private readonly Action _openAboutAction;
    private readonly Action _quitAction;
    private AppSemanticState? _lastState;

    public MainStatusWindow(
        LocalizationService localization,
        Func<Task> checkNowAction,
        Action openPasswordChangeAction,
        Action openSettingsAction,
        Action openLogsAction,
        Action<TroubleshootingDestination> openHelpAction,
        Action openAboutAction,
        Action quitAction)
    {
        _localization = localization;
        _checkNowAction = checkNowAction;
        _openPasswordChangeAction = openPasswordChangeAction;
        _openSettingsAction = openSettingsAction;
        _openLogsAction = openLogsAction;
        _openHelpAction = openHelpAction;
        _openAboutAction = openAboutAction;
        _quitAction = quitAction;

        InitializeComponent();
        ApplyLocalizedLabels();
        SetAdvancedMode(false);
        WireKeyboardShortcuts();

        EventHandler langHandler = (_, _) =>
        {
            ApplyLocalizedLabels();
            if (_lastState is not null)
            {
                RenderState(_lastState);
            }
        };
        _localization.LanguageChanged += langHandler;
        Closed += (_, _) => _localization.LanguageChanged -= langHandler;

        if (Content is FrameworkElement root)
        {
            root.ActualThemeChanged += (_, _) =>
            {
                if (_lastState is not null)
                {
                    ApplySeverityBrushes(_lastState);
                }
            };
        }
    }

    public void SetAdvancedMode(bool enabled)
    {
        LogsColumn.Width = enabled ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        LogsButton.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
    }

    public void RenderState(AppSemanticState state)
    {
        _lastState = state;
        StatusHeadlineText.Text = ResolveStatusHeadline(state.StatusKind);
        HeroCountdownText.Text = state.RemainingUnit.HasValue
            ? _localization.FormatRemainingUnit(state.RemainingUnit.Value)
            : "—";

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

        ApplySeverityBrushes(state);

        CheckNowButton.IsEnabled = !state.IsCheckingInBackground;
        ChangePasswordButton.IsEnabled = state.PasswordChangeGate == PasswordChangeGateState.Available;
    }

    private void ApplySeverityBrushes(AppSemanticState state)
    {
        string brushKey = state.StatusKind switch
        {
            AppStatusKind.Healthy or AppStatusKind.PasswordNeverExpires => "PMSuccessBrush",
            AppStatusKind.OfflineCache when state.StatusKind == AppStatusKind.OfflineCache && state.RemainingUnit is { Value: <= 0 } => "PMDangerBrush",
            AppStatusKind.Warning or AppStatusKind.OfflineCache or AppStatusKind.VpnRequiredOrDcUnavailable => "PMWarningBrush",
            AppStatusKind.Critical or AppStatusKind.Expired or AppStatusKind.MustChangeAtNextLogon or AppStatusKind.ErrorFatal or AppStatusKind.ErrorRecoverable or AppStatusKind.CriticalUpdateRequired => "PMDangerBrush",
            _ => "PMAccentBrush"
        };

        Brush? brush = ThemeService.ResolveThemeBrush(Content as FrameworkElement, brushKey);
        if (brush is not null)
        {
            HeroCountdownText.Foreground = brush;
            LifetimeProgressBar.Foreground = brush;
        }
    }

    private void ApplyLocalizedLabels()
    {
        Title = _localization.GetString("AppTitle");
        CheckNowButton.Content = _localization.GetString("ActionCheckNow");
        ChangePasswordButton.Content = _localization.GetString("ActionChangePassword");
        SettingsButton.Content = _localization.GetString("ActionSettings");
        LogsButton.Content = _localization.GetString("ActionLogs");
        HelpButton.Content = _localization.GetString("SettingsTabHelp");
        AboutButton.Content = _localization.GetString("ActionAbout");
        QuitButton.Content = _localization.GetString("ActionQuit");

        string rawVersion = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.9.0-rc.1";
        int plusIdx = rawVersion.IndexOf('+', StringComparison.Ordinal);
        string cleanVersion = plusIdx > 0 ? rawVersion[..plusIdx] : rawVersion;
        VersionFooterText.Text = $"{AppMetadata.ProductName} v{cleanVersion}";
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

            var openHelpShortcut = new KeyboardAccelerator
            {
                Key = VirtualKey.F1
            };
            openHelpShortcut.Invoked += (_, args) =>
            {
                args.Handled = true;
                OpenContextualHelp();
            };
            root.KeyboardAccelerators.Add(openHelpShortcut);

            var escapeShortcut = new KeyboardAccelerator
            {
                Key = VirtualKey.Escape
            };
            escapeShortcut.Invoked += (_, args) =>
            {
                args.Handled = true;
                AppWindow?.Hide();
            };
            root.KeyboardAccelerators.Add(escapeShortcut);
        }
    }

    private void OpenContextualHelp()
    {
        TroubleshootingDestination destination = _lastState is not null
            ? TroubleshootingClassifier.AssessAppState(_lastState).Destination ?? TroubleshootingDestination.GeneralFaq
            : TroubleshootingDestination.GeneralFaq;
        _openHelpAction(destination);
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

    private async void OnCheckNowClicked(object sender, RoutedEventArgs e) => await _checkNowAction();
    private void OnChangePasswordClicked(object sender, RoutedEventArgs e) => _openPasswordChangeAction();
    private void OnOpenSettingsClicked(object sender, RoutedEventArgs e) => _openSettingsAction();
    private void OnOpenLogsClicked(object sender, RoutedEventArgs e) => _openLogsAction();
    private void OnOpenHelpClicked(object sender, RoutedEventArgs e) => OpenContextualHelp();
    private void OnOpenAboutClicked(object sender, RoutedEventArgs e) => _openAboutAction();
    private void OnQuitClicked(object sender, RoutedEventArgs e) => _quitAction();
}
