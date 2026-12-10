using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Notifications;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class ExpirationAlertWindow : Window
{
    private readonly DateTimeOffset _expirationUtc;
    private readonly bool _isTestMode;
    private readonly LocalizationService _localization;
    private readonly Action _onChangePassword;
    private readonly Action _onSnooze;
    private readonly DispatcherTimer _tickTimer = new();

    public ExpirationAlertWindow(
        DateTimeOffset expirationUtc,
        bool isDomainAvailable,
        bool isTestMode,
        LocalizationService localization,
        Action onChangePassword,
        Action onSnooze)
    {
        _expirationUtc = expirationUtc;
        _isTestMode = isTestMode;
        _localization = localization;
        _onChangePassword = onChangePassword;
        _onSnooze = onSnooze;

        InitializeComponent();
        ConfigureLabels(isDomainAvailable);
        UpdateCountdown();

        _tickTimer.Interval = TimeSpan.FromSeconds(1);
        _tickTimer.Tick += (_, _) => UpdateCountdown();
        _tickTimer.Start();
        Closed += (_, _) => _tickTimer.Stop();
    }

    private void ConfigureLabels(bool isDomainAvailable)
    {
        Title = _localization.GetString("AlertTitle");
        ChangePasswordButton.Content = _localization.GetString("ActionChangePassword");
        ChangePasswordButton.IsEnabled = isDomainAvailable;
        OfflineNoticeText.Text = _localization.GetString("AlertOfflineNotice");
        OfflineNoticeText.Visibility = isDomainAvailable ? Visibility.Collapsed : Visibility.Visible;

        SnoozeButton.Content = _localization.GetString("AlertSnooze3Hours");
        SnoozeButton.Visibility = _isTestMode ? Visibility.Collapsed : Visibility.Visible;
        CloseOrEndTestButton.Content = _isTestMode
            ? _localization.GetString("AlertEndTest")
            : _localization.GetString("ActionClose");

        PostChangeGuidanceExpander.Header = _localization.GetString("PostChangeGuidanceTitle");
        PostChangeGuidanceBodyText.Text = _localization.GetString("PostChangeGuidanceBody");

        PasswordExpirationDisplay display = PasswordExpirationMath.ExpirationDisplay(
            _expirationUtc,
            _localization.CurrentCulture);
        ExactExpiryText.Text = _localization.Format("ExpirationDateFormat", display.WeekdayText, display.DateTimeText);
        WeekendGuardAlertBanner.Visibility = display.IsWeekendWindow ? Visibility.Visible : Visibility.Collapsed;
        WeekendGuardAlertText.Text = _localization.GetString("WeekendGuardNotice");
    }

    private void UpdateCountdown()
    {
        TwoLineCountdown lines = AlertCountdownFormatter.Format(
            _expirationUtc,
            DateTimeOffset.UtcNow,
            _localization.IsPolish,
            _localization.GetString("UnitDayOne"),
            _localization.GetString("UnitDayFew"),
            _localization.GetString("UnitDayMany"),
            _localization.GetString("StatusExpired"));

        CountdownDaysLine.Text = lines.DaysLine;
        CountdownClockLine.Text = lines.ClockLine;
    }

    private void OnChangePasswordClicked(object sender, RoutedEventArgs e)
    {
        _onChangePassword();
    }

    private void OnSnoozeClicked(object sender, RoutedEventArgs e)
    {
        if (!_isTestMode)
        {
            _onSnooze();
        }

        Close();
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
