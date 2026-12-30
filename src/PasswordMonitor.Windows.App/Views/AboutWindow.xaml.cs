using System.Diagnostics;
using System.Reflection;
using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core;
using PasswordMonitor.Windows.Core.Help;
using PasswordMonitor.Windows.Core.State;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class AboutWindow : Window
{
    private const string DefaultReleaseNotesUrl = "https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/releases";

    private readonly LocalizationService _localization;
    private readonly Func<Task> _onCheckUpdates;
    private readonly Func<Task> _onInstallUpdate;
    private readonly Action _onOpenLogs;
    private readonly Action<TroubleshootingDestination> _onOpenHelp;
    private string _releaseNotesUrl = DefaultReleaseNotesUrl;
    private string? _lastErrorCode;
    private UpdateBannerState _lastBannerState = UpdateBannerState.UpToDate;
    private string? _lastAvailableVersion;
    private bool _isInstalling;
    private bool _isClosed;

    public AboutWindow(
        LocalizationService localization,
        Func<Task> onCheckUpdates,
        Func<Task> onInstallUpdate,
        Action onOpenLogs,
        Action<TroubleshootingDestination> onOpenHelp)
    {
        _localization = localization;
        _onCheckUpdates = onCheckUpdates;
        _onInstallUpdate = onInstallUpdate;
        _onOpenLogs = onOpenLogs;
        _onOpenHelp = onOpenHelp;

        InitializeComponent();
        ApplyLocalizedLabels();
        RenderUpdateState(UpdateBannerState.UpToDate, null, null);

        EventHandler langHandler = (_, _) =>
        {
            if (!_isClosed)
            {
                ApplyLocalizedLabels();
                RenderUpdateState(_lastBannerState, _lastAvailableVersion, _lastErrorCode);
            }
        };
        _localization.LanguageChanged += langHandler;
        Closed += (_, _) =>
        {
            _isClosed = true;
            _localization.LanguageChanged -= langHandler;
        };
    }

    public void SetAdvancedMode(bool enabled)
    {
        if (_isClosed)
        {
            return;
        }

        OpenLogsButton.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
    }

    public void RenderUpdateState(UpdateBannerState bannerState, string? version, string? errorCode, string? releaseNotesUrl = null)
    {
        _lastBannerState = bannerState;
        _lastAvailableVersion = version;
        _lastErrorCode = bannerState == UpdateBannerState.BackgroundError ? errorCode : null;
        if (!string.IsNullOrWhiteSpace(releaseNotesUrl))
        {
            _releaseNotesUrl = releaseNotesUrl;
        }

        UpdateStatusText.Text = bannerState switch
        {
            UpdateBannerState.Checking => _localization.GetString("AboutUpdateChecking"),
            UpdateBannerState.NormalAvailable => _localization.Format("AboutUpdateAvailableFormat", version ?? string.Empty),
            UpdateBannerState.CriticalRequired => _localization.Format("AboutUpdateCriticalFormat", version ?? string.Empty),
            UpdateBannerState.BackgroundError => _localization.Format("AboutUpdateErrorFormat", errorCode ?? "PM-UPD-001"),
            _ => _localization.GetString("AboutUpdateUpToDate")
        };

        CheckForUpdatesButton.IsEnabled = bannerState != UpdateBannerState.Checking && !_isInstalling;
        bool canInstall = bannerState is UpdateBannerState.NormalAvailable or UpdateBannerState.CriticalRequired;
        InstallUpdateButton.Visibility = canInstall ? Visibility.Visible : Visibility.Collapsed;
        InstallUpdateButton.IsEnabled = canInstall && !_isInstalling;
    }

    private void ApplyLocalizedLabels()
    {
        Title = _localization.GetString("AboutTitle");
        ProductTitleText.Text = AppMetadata.ProductName;

        string rawVersion = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.9.0-rc.1";
        int plusIdx = rawVersion.IndexOf('+', StringComparison.Ordinal);
        string version = plusIdx > 0 ? rawVersion[..plusIdx] : rawVersion;
        ReleaseChannel channel = AppMetadata.DetermineChannel(version);
        string channelText = channel == ReleaseChannel.Stable
            ? _localization.GetString("AboutChannelStable")
            : _localization.GetString("AboutChannelPreProd");

        VersionText.Text = _localization.Format("AboutVersionFormat", version, channelText);
        InstallUpdateButton.Content = _localization.GetString("AboutInstallUpdate");
        CheckForUpdatesButton.Content = _localization.GetString("SettingsCheckForUpdates");
        OpenLogsButton.Content = _localization.GetString("ActionLogs");
        OpenHelpButton.Content = _localization.GetString("ActionHelp");
        ReleaseNotesButton.Content = _localization.GetString("AboutOpenReleaseNotes");
    }

    private async void OnCheckForUpdatesClicked(object sender, RoutedEventArgs e)
    {
        if (_isInstalling)
        {
            return;
        }

        RenderUpdateState(UpdateBannerState.Checking, null, null);
        await _onCheckUpdates().ConfigureAwait(true);
    }

    private async void OnInstallUpdateClicked(object sender, RoutedEventArgs e)
    {
        if (_isInstalling)
        {
            return;
        }

        _isInstalling = true;
        InstallUpdateButton.IsEnabled = false;
        CheckForUpdatesButton.IsEnabled = false;
        UpdateStatusText.Text = _localization.GetString("AboutInstallingUpdate");
        try
        {
            await _onInstallUpdate().ConfigureAwait(true);
        }
        finally
        {
            _isInstalling = false;
            if (!_isClosed)
            {
                InstallUpdateButton.IsEnabled = true;
                CheckForUpdatesButton.IsEnabled = true;
            }
        }
    }

    private void OnOpenLogsClicked(object sender, RoutedEventArgs e) => _onOpenLogs();

    private void OnOpenHelpClicked(object sender, RoutedEventArgs e)
    {
        TroubleshootingDestination dest = !string.IsNullOrWhiteSpace(_lastErrorCode)
            ? TroubleshootingClassifier.DestinationForUpdateError(_lastErrorCode)
            : TroubleshootingDestination.GeneralFaq;
        _onOpenHelp(dest);
    }

    private void OnOpenReleaseNotesClicked(object sender, RoutedEventArgs e)
    {
        _ = Process.Start(new ProcessStartInfo(_releaseNotesUrl) { UseShellExecute = true });
    }
}
