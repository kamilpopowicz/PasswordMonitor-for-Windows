using System.Reflection;
using System.Security;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppNotifications;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.App.Shell;
using PasswordMonitor.Windows.App.Views;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Directory;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Help;
using PasswordMonitor.Windows.Core.Notifications;
using PasswordMonitor.Windows.Core.PasswordChange;
using PasswordMonitor.Windows.Core.Settings;
using PasswordMonitor.Windows.Core.State;
using PasswordMonitor.Windows.Core.Updates;
using PasswordMonitor.Windows.Platform.Diagnostics;
using PasswordMonitor.Windows.Platform.Directory;
using PasswordMonitor.Windows.Platform.Maintenance;
using PasswordMonitor.Windows.Platform.PasswordChange;
using PasswordMonitor.Windows.Platform.Power;
using PasswordMonitor.Windows.Platform.Settings;
using PasswordMonitor.Windows.Platform.Startup;
using PasswordMonitor.Windows.Platform.Storage;
using PasswordMonitor.Windows.Platform.Updates;

namespace PasswordMonitor.Windows.App;

public partial class App : Application
{
    private SingleInstanceManager? _singleInstance;
    private PerUserFileLogger? _logger;
    private PerUserSettingsStore? _settingsStore;
    private PerUserStartupRegistration? _startupRegistration;
    private LocalDataCleanupService? _cleanupService;
    private GitHubReleaseUpdateClient? _updateClient;
    private WindowsSelfUpdateInstaller? _updateInstaller;
    private SessionAndPowerMonitor? _powerMonitor;
    private DirectoryReadCoordinator? _directoryCoordinator;
    private IPasswordChangeService? _passwordChangeService;
    private LocalizationService? _localization;
    private ThemeService? _themeService;
    private HelpRouter? _helpRouter;
    private WindowCoordinator? _windowCoordinator;
    private TrayIconController? _trayController;
    private MainStatusWindow? _mainWindow;
    private AboutWindow? _aboutWindow;
    private DispatcherQueue? _uiDispatcher;
    private bool _appNotificationsRegistered;

    private AppSettings _settings = AppSettings.Defaults;
    private NotificationPersistedState _notificationState = new();
    private UpdatePersistedState _updateState = new();
    private UpdateCheckOutcome? _latestUpdateOutcome;
    private UpdateBannerState _lastUpdateBanner = UpdateBannerState.UpToDate;
    private string? _lastUpdateVersion;
    private string? _lastUpdateErrorCode;
    private string? _lastUpdateReleaseNotesUrl;
    private AppSemanticState? _currentState;
    private CoordinatedStatusResult? _lastStatusResult;
    private DateTimeOffset? _lastPasswordSetUtc;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _singleInstance = new SingleInstanceManager();
        if (!_singleInstance.IsPrimaryInstance)
        {
            _singleInstance.SignalPrimaryInstance();
            _singleInstance.Dispose();
            Exit();
            return;
        }

        _uiDispatcher = DispatcherQueue.GetForCurrentThread();
        _singleInstance.StartActivationListener(() => _uiDispatcher?.TryEnqueue(OpenMainStatusWindow));

        var sanitizer = new PrivacyLogSanitizer();
        _settingsStore = new PerUserSettingsStore();
        _settings = _settingsStore.Load();

        _logger = new PerUserFileLogger(sanitizer: sanitizer)
        {
            MinimalLoggingEnabled = _settings.MinimalLogging
        };

        _startupRegistration = new PerUserStartupRegistration();
        _cleanupService = new LocalDataCleanupService(startupRegistration: _startupRegistration);
        _updateClient = new GitHubReleaseUpdateClient();
        _updateInstaller = new WindowsSelfUpdateInstaller();
        _updateState = _updateInstaller.LoadState();
        var cache = new PerUserFilePasswordStatusCache(logger: _logger);
        var adProvider = new WindowsActiveDirectoryProvider(sanitizer: sanitizer);
        _directoryCoordinator = new DirectoryReadCoordinator(adProvider, cache, _logger);
        _passwordChangeService = new WindowsDomainPasswordChangeService(_logger);

        _localization = new LocalizationService();
        _localization.SetLanguage(_settings.AppLanguage);
        _themeService = new ThemeService();
        _themeService.ApplyTheme(ParseThemeMode(_settings.ThemeMode), []);
        _windowCoordinator = new WindowCoordinator(_themeService);
        _helpRouter = new HelpRouter();
        _helpRouter.NavigationRequested += (_, destination) => OpenHelpWindow(destination);

        _logger.Log(
            LogSeverity.Info,
            "Settings",
            $"Settings loaded at launch: threshold={_settings.WarningThresholdDays}d, workdayShift={_settings.WorkdayShiftEnabled}, holidayRegion={_settings.WorkdayHolidayRegion}, workdayBuffer={_settings.WorkdayExtraBuffer}, notify={_settings.NotificationTime}, quiet={_settings.QuietHoursStart}-{_settings.QuietHoursEnd}, autoUpdate={_settings.AutomaticUpdateChecks}, advancedMode={_settings.AdvancedModeEnabled}.");

        bool launchedInBackground = Environment.GetCommandLineArgs()
            .Any(a => string.Equals(a, "--background", StringComparison.OrdinalIgnoreCase));
        if (!launchedInBackground)
        {
            OpenMainStatusWindow();
        }

        _trayController = new TrayIconController(
            _localization,
            new TrayMenuCallbacks(
                ToggleMainWindow: ToggleMainStatusWindow,
                OpenMainWindow: OpenMainStatusWindow,
                CheckNow: () => _ = RefreshPasswordStatusAsync(NotificationCheckReason.CheckNow),
                OpenPasswordChange: OpenPasswordChangeWindow,
                OpenSettings: OpenSettingsWindow,
                OpenLogs: OpenLogsWindow,
                OpenHelp: () => _helpRouter?.OpenGeneralFaq(),
                OpenAbout: OpenAboutWindow,
                QuitApp: () => _uiDispatcher?.TryEnqueue(QuitApplication)))
        {
            AdvancedModeEnabled = _settings.AdvancedModeEnabled
        };
        _trayController.Initialize(_localization.GetString("AppTitle"));
        RegisterWindowsAppNotifications();

        _powerMonitor = new SessionAndPowerMonitor(() => _ = RefreshPasswordStatusAsync(NotificationCheckReason.Automatic));
        _powerMonitor.Start();

        _ = RefreshPasswordStatusAsync(NotificationCheckReason.Automatic);
        _ = RunAutomaticUpdateCheckIfDueAsync();
    }

    private void ToggleMainStatusWindow()
    {
        if (_windowCoordinator is null || _localization is null)
        {
            return;
        }

        Window? win = _windowCoordinator.ToggleMainFlyout(CreateMainStatusWindow);
        if (win is MainStatusWindow main)
        {
            main.SetAdvancedMode(_settings.AdvancedModeEnabled);
            if (_currentState is not null)
            {
                main.RenderState(_currentState);
            }
        }
    }

    private void OpenMainStatusWindow()
    {
        if (_windowCoordinator is null || _localization is null)
        {
            return;
        }

        Window win = _windowCoordinator.ShowOrActivate(
            AppWindowKind.MainStatus,
            CreateMainStatusWindow);

        if (win is MainStatusWindow main)
        {
            main.SetAdvancedMode(_settings.AdvancedModeEnabled);
            if (_currentState is not null)
            {
                main.RenderState(_currentState);
            }
        }
    }

    private MainStatusWindow CreateMainStatusWindow()
    {
        _mainWindow = new MainStatusWindow(
            _localization!,
            () => RefreshPasswordStatusAsync(NotificationCheckReason.CheckNow),
            OpenPasswordChangeWindow,
            OpenSettingsWindow,
            OpenLogsWindow,
            dest => _helpRouter?.Open(dest),
            OpenAboutWindow,
            QuitApplication);
        return _mainWindow;
    }

    private void OpenSettingsWindow()
    {
        if (_windowCoordinator is null || _localization is null)
        {
            return;
        }

        string domainSummary = _currentState?.StatusKind switch
        {
            AppStatusKind.NoDomain => _localization.GetString("StatusNoDomain"),
            AppStatusKind.UnsupportedIdentity => _localization.GetString("StatusUnsupportedIdentity"),
            _ => _localization.GetString("StatusHealthy")
        };

        _ = _windowCoordinator.ShowOrActivate(
            AppWindowKind.Settings,
            () => new SettingsWindow(
                _settings,
                domainSummary,
                _localization,
                ApplySavedSettings,
                OpenTestExpirationAlert,
                OpenAboutWindow,
                DeleteAllLocalData,
                dest => _helpRouter?.Open(dest)));
    }

    private void OpenLogsWindow()
    {
        if (_windowCoordinator is null || _logger is null || _localization is null)
        {
            return;
        }

        _ = _windowCoordinator.ShowOrActivate(
            AppWindowKind.Logs,
            () => new LogsWindow(_logger, _localization));
    }

    private void OpenPasswordChangeWindow()
    {
        if (_windowCoordinator is null || _passwordChangeService is null || _localization is null)
        {
            return;
        }

        _ = _windowCoordinator.ShowOrActivate(
            AppWindowKind.PasswordChange,
            () => new PasswordChangeWindow(
                _passwordChangeService,
                _localization,
                () => _lastPasswordSetUtc,
                () => RefreshPasswordStatusAsync(NotificationCheckReason.Automatic),
                topic => _helpRouter?.Open(topic)));
    }

    private void OpenAboutWindow()
    {
        if (_windowCoordinator is null || _localization is null)
        {
            return;
        }

        Window win = _windowCoordinator.ShowOrActivate(
            AppWindowKind.About,
            () =>
            {
                _aboutWindow = new AboutWindow(
                    _localization,
                    () => CheckForUpdatesAsync(manual: true),
                    InstallVerifiedUpdateAsync,
                    OpenLogsWindow,
                    dest => _helpRouter?.Open(dest));
                _aboutWindow.Closed += (_, _) => _aboutWindow = null;
                return _aboutWindow;
            });

        if (win is AboutWindow about)
        {
            about.SetAdvancedMode(_settings.AdvancedModeEnabled);
            about.RenderUpdateState(_lastUpdateBanner, _lastUpdateVersion, _lastUpdateErrorCode, _lastUpdateReleaseNotesUrl);
        }
    }

    private void OpenHelpWindow(TroubleshootingDestination destination)
    {
        if (_windowCoordinator is null || _localization is null || _helpRouter is null)
        {
            return;
        }

        Window win = _windowCoordinator.ShowOrActivate(
            AppWindowKind.HelpCenter,
            () => new HelpCenterWindow(
                _localization,
                _helpRouter,
                new HelpQuickActionHandlers(
                    OpenAppSettings: OpenSettingsWindow,
                    OpenLogs: OpenLogsWindow,
                    CheckPasswordNow: () => _ = RefreshPasswordStatusAsync(NotificationCheckReason.CheckNow))));

        if (win is HelpCenterWindow help)
        {
            help.NavigateTo(destination);
        }
    }

    private void OpenTestExpirationAlert()
    {
        if (_windowCoordinator is null || _localization is null)
        {
            return;
        }

        DateTimeOffset testExpiry = DateTimeOffset.UtcNow.AddDays(2).AddHours(4);
        SendWindowsSystemNotification(
            _localization.GetString("ToastTestTitle"),
            _localization.GetString("ToastTestBody"),
            isWarning: true);

        _ = _windowCoordinator.ShowOrActivate(
            AppWindowKind.ExpirationAlert,
            () => new ExpirationAlertWindow(
                testExpiry,
                isDomainAvailable: _directoryCoordinator?.DomainReachabilityConfirmed == true,
                isTestMode: true,
                _localization,
                OpenPasswordChangeWindow,
                () => { }));
    }

    private void ApplySavedSettings(AppSettings updated)
    {
        IReadOnlyList<string> changed = SettingsValidator.ComputeChangedKeys(_settings, updated);
        _settings = updated;
        _settingsStore?.Save(updated);
        _startupRegistration?.SetEnabled(updated.LaunchAtLogin);

        if (_logger is not null)
        {
            _logger.MinimalLoggingEnabled = updated.MinimalLogging;
            if (changed.Count > 0)
            {
                _logger.Log(LogSeverity.Info, "Settings", $"Settings saved: {string.Join(", ", changed)}.");
            }
        }

        _localization?.SetLanguage(updated.AppLanguage);
        _mainWindow?.SetAdvancedMode(updated.AdvancedModeEnabled);
        _aboutWindow?.SetAdvancedMode(updated.AdvancedModeEnabled);
        if (_trayController is not null)
        {
            _trayController.AdvancedModeEnabled = updated.AdvancedModeEnabled;
        }

        if (_themeService is not null && _windowCoordinator is not null)
        {
            _themeService.ApplyTheme(ParseThemeMode(updated.ThemeMode), _windowCoordinator.OpenWindows);
        }

        if (_lastStatusResult is not null)
        {
            UpdateAndRender(new AppStateInput(
                IdentityMode: _lastStatusResult.IdentityMode,
                IsChecking: false,
                DomainReachabilityConfirmed: _lastStatusResult.DomainReachabilityConfirmed,
                Snapshot: _lastStatusResult.Snapshot,
                WarningThresholdDays: _settings.WarningThresholdDays,
                UpdateBanner: UpdateBannerState.None,
                AvailableUpdateVersion: null,
                DiagnosticCode: _lastStatusResult.DiagnosticCode,
                IsFatalError: false,
                ReferenceUtc: DateTimeOffset.UtcNow,
                WorkdayConfig: _settings.ToWorkdayAlertConfig()));
        }
    }

    private void DeleteAllLocalData()
    {
        _logger?.Log(LogSeverity.Info, "Maintenance", "Full per-user uninstall requested from Settings.");
        _logger?.Dispose();
        _logger = null;

        _cleanupService?.DeleteAppAndData(Environment.ProcessPath);
        QuitApplication();
    }

    private async Task RefreshPasswordStatusAsync(NotificationCheckReason reason)
    {
        if (_directoryCoordinator is null || _localization is null)
        {
            return;
        }

        UpdateAndRender(new AppStateInput(
            IdentityMode: IdentityEnvironmentMode.ClassicAdDomain,
            IsChecking: true,
            DomainReachabilityConfirmed: _directoryCoordinator.DomainReachabilityConfirmed,
            Snapshot: null,
            WarningThresholdDays: _settings.WarningThresholdDays,
            UpdateBanner: UpdateBannerState.None,
            AvailableUpdateVersion: null,
            DiagnosticCode: null,
            IsFatalError: false,
            ReferenceUtc: DateTimeOffset.UtcNow,
            WorkdayConfig: _settings.ToWorkdayAlertConfig()));

        CoordinatedStatusResult result = await _directoryCoordinator
            .RefreshAsync(_settings.MaxPasswordAgeDays)
            .ConfigureAwait(true);

        _lastStatusResult = result;
        _lastPasswordSetUtc = result.Snapshot?.LastSetUtc;

        UpdateAndRender(new AppStateInput(
            IdentityMode: result.IdentityMode,
            IsChecking: false,
            DomainReachabilityConfirmed: result.DomainReachabilityConfirmed,
            Snapshot: result.Snapshot,
            WarningThresholdDays: _settings.WarningThresholdDays,
            UpdateBanner: UpdateBannerState.None,
            AvailableUpdateVersion: null,
            DiagnosticCode: result.DiagnosticCode,
            IsFatalError: false,
            ReferenceUtc: DateTimeOffset.UtcNow,
            WorkdayConfig: _settings.ToWorkdayAlertConfig()));

        NotificationDecisionResult decision = NotificationDecisionEngine.Evaluate(new NotificationDecisionInput(
            Reason: reason,
            ExpirationUtc: result.Snapshot?.ExpirationUtc,
            Settings: _settings,
            State: _notificationState,
            NowUtc: DateTimeOffset.UtcNow,
            IsAppWindowFocused: false,
            IsCriticalUpdateBlocking: false));

        _notificationState = decision.UpdatedState;
        if (decision.ShouldNotify && result.Snapshot?.ExpirationUtc is DateTimeOffset expiryUtc && _windowCoordinator is not null)
        {
            RemainingDisplayUnit unit = _currentState?.RemainingUnit
                ?? PasswordExpirationMath.RemainingUnit(expiryUtc, DateTimeOffset.UtcNow);
            string remainingText = _localization.FormatRemainingUnit(unit);
            string toastTitle = _currentState?.StatusKind == AppStatusKind.Expired
                ? _localization.GetString("StatusExpired")
                : _localization.GetString("ToastExpiryTitle");
            SendWindowsSystemNotification(
                toastTitle,
                _localization.Format("ToastExpiryBodyFormat", remainingText),
                isWarning: true);

            _ = _windowCoordinator.ShowOrActivate(
                AppWindowKind.ExpirationAlert,
                () => new ExpirationAlertWindow(
                    expiryUtc,
                    isDomainAvailable: result.DomainReachabilityConfirmed,
                    isTestMode: false,
                    _localization,
                    OpenPasswordChangeWindow,
                    () => _notificationState = NotificationDecisionEngine.ApplySnooze(_notificationState, DateTimeOffset.UtcNow)));
        }
    }

    private void UpdateAndRender(AppStateInput input)
    {
        _currentState = AppStateReducer.Reduce(input);
        _mainWindow?.RenderState(_currentState);

        if (_trayController is not null && _localization is not null)
        {
            string tip = _currentState.RemainingUnit.HasValue
                ? $"{_localization.GetString("AppTitle")} — {_localization.FormatRemainingUnit(_currentState.RemainingUnit.Value)}"
                : _localization.GetString("AppTitle");
            _trayController.UpdateTooltip(tip);
        }
    }

    private void RegisterWindowsAppNotifications()
    {
        try
        {
            AppNotificationManager manager = AppNotificationManager.Default;
            manager.NotificationInvoked += (_, _) => _uiDispatcher?.TryEnqueue(OpenMainStatusWindow);
            manager.Register();
            _appNotificationsRegistered = true;
        }
        catch (Exception ex)
        {
            _appNotificationsRegistered = false;
            _logger?.Log(LogSeverity.Warning, "Notifications", $"Windows AppNotification registration unavailable ({ex.GetType().Name}); using tray notification fallback.");
        }
    }

    private void SendWindowsSystemNotification(string title, string body, bool isWarning)
    {
        if (_appNotificationsRegistered)
        {
            try
            {
                string escapedTitle = SecurityElement.Escape(title) ?? string.Empty;
                string escapedBody = SecurityElement.Escape(body) ?? string.Empty;
                string xml = $"<toast><visual><binding template=\"ToastGeneric\"><text>{escapedTitle}</text><text>{escapedBody}</text></binding></visual></toast>";
                AppNotificationManager.Default.Show(new AppNotification(xml));
                return;
            }
            catch (Exception ex)
            {
                _logger?.Log(LogSeverity.Warning, "Notifications", $"Windows AppNotification display failed ({ex.GetType().Name}); falling back to tray notification.");
            }
        }

        bool traySent = _trayController?.ShowSystemNotification(title, body, isWarning) == true;
        if (!traySent)
        {
            _logger?.Log(LogSeverity.Warning, "Notifications", "System tray notification fallback did not succeed.");
        }
    }

    private async Task RunAutomaticUpdateCheckIfDueAsync()
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(true);
            DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
            if (!UpdateMonitorPolicy.ShouldRunAutomaticCheck(_settings.AutomaticUpdateChecks, _updateState, nowUtc))
            {
                return;
            }

            await CheckForUpdatesAsync(manual: false).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _logger?.Log(LogSeverity.Warning, "Updates", $"Automatic update check skipped ({ex.GetType().Name}).");
        }
    }

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updateClient is null || _updateInstaller is null || _localization is null)
        {
            return;
        }

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
        _updateState = _updateState with { InFlightClaimedAtUtc = nowUtc };
        _updateInstaller.SaveState(_updateState);

        string installedVersion = GetInstalledVersion();
        ManifestVerificationContext context = UpdateSigningKeys.CreateVerificationContext(installedVersion);

        UpdateCheckOutcome outcome = await _updateClient
            .CheckLatestReleaseAsync(UpdateSigningKeys.DefaultRepositorySlug, context)
            .ConfigureAwait(true);

        _latestUpdateOutcome = outcome;
        if (!outcome.Succeeded)
        {
            _lastUpdateBanner = UpdateBannerState.BackgroundError;
            _lastUpdateVersion = null;
            _lastUpdateErrorCode = outcome.DiagnosticCode ?? DiagnosticCode.UpdateCheckFailed;
            _updateState = _updateState with
            {
                InFlightClaimedAtUtc = null,
                LastBackgroundErrorAtUtc = nowUtc,
                LastBackgroundErrorCode = _lastUpdateErrorCode
            };
            _updateInstaller.SaveState(_updateState);
            _logger?.Log(LogSeverity.Warning, "Updates", $"Update check failed ({_lastUpdateErrorCode}).");
        }
        else if (outcome.UpdateAvailable && outcome.VerifiedEnvelope is not null)
        {
            string version = outcome.VerifiedEnvelope.Manifest.Version;
            UpdateUrgency urgency = outcome.Urgency ?? UpdateUrgency.Normal;
            _lastUpdateBanner = urgency == UpdateUrgency.Critical
                ? UpdateBannerState.CriticalRequired
                : UpdateBannerState.NormalAvailable;
            _lastUpdateVersion = version;
            _lastUpdateErrorCode = null;
            _lastUpdateReleaseNotesUrl = outcome.VerifiedEnvelope.Manifest.ReleaseNotesUrl;

            _updateState = _updateState with
            {
                InFlightClaimedAtUtc = null,
                LastAutomaticCheckAtUtc = nowUtc,
                LastBackgroundErrorCode = null,
                CachedCandidateVersion = version,
                CachedCandidateFetchedAtUtc = nowUtc,
                CachedCandidateUrgency = urgency
            };
            _updateInstaller.SaveState(_updateState);
            _logger?.Log(LogSeverity.Info, "Updates", $"Verified update available: v{version} (urgency={urgency}).");

            if (!manual && !UpdateMonitorPolicy.ShouldSuppressPromptForRemindLater(urgency, _updateState, nowUtc))
            {
                SendWindowsSystemNotification(
                    _localization.GetString("ToastUpdateAvailableTitle"),
                    _localization.Format("ToastUpdateAvailableBodyFormat", version),
                    isWarning: urgency == UpdateUrgency.Critical);
            }
        }
        else
        {
            _lastUpdateBanner = UpdateBannerState.UpToDate;
            _lastUpdateVersion = null;
            _lastUpdateErrorCode = null;
            _updateState = _updateState with
            {
                InFlightClaimedAtUtc = null,
                LastAutomaticCheckAtUtc = nowUtc,
                LastBackgroundErrorCode = null
            };
            _updateInstaller.SaveState(_updateState);
            _logger?.Log(LogSeverity.Info, "Updates", $"Application is up to date (v{installedVersion}).");
        }

        _aboutWindow?.RenderUpdateState(_lastUpdateBanner, _lastUpdateVersion, _lastUpdateErrorCode, _lastUpdateReleaseNotesUrl);
    }

    private async Task InstallVerifiedUpdateAsync()
    {
        if (_updateClient is null || _updateInstaller is null || _latestUpdateOutcome is null)
        {
            return;
        }

        SelfUpdateInstallResult installResult = await _updateInstaller
            .DownloadVerifyAndStageUpdateAsync(_updateClient, _latestUpdateOutcome)
            .ConfigureAwait(true);

        if (!installResult.Succeeded)
        {
            _lastUpdateBanner = UpdateBannerState.BackgroundError;
            _lastUpdateErrorCode = installResult.DiagnosticCode ?? DiagnosticCode.UpdateInstallFailed;
            _logger?.Log(LogSeverity.Error, "Updates", $"Verified update staging failed ({_lastUpdateErrorCode}).");
            _aboutWindow?.RenderUpdateState(_lastUpdateBanner, _lastUpdateVersion, _lastUpdateErrorCode, _lastUpdateReleaseNotesUrl);
            return;
        }

        _logger?.Log(LogSeverity.Info, "Updates", $"Verified update v{_lastUpdateVersion} staged; restarting to apply.");
        QuitApplication();
    }

    private static string GetInstalledVersion()
    {
        string raw = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.9.2-rc.1";
        int plusIdx = raw.IndexOf('+', StringComparison.Ordinal);
        return plusIdx > 0 ? raw[..plusIdx] : raw;
    }

    private void QuitApplication()
    {
        _logger?.Log(LogSeverity.Info, "App", "PasswordMonitor shutting down cleanly.");
        if (_appNotificationsRegistered)
        {
            try
            {
                AppNotificationManager.Default.Unregister();
            }
            catch (Exception)
            {
                // Ignore shutdown unregister failures.
            }

            _appNotificationsRegistered = false;
        }

        _powerMonitor?.Dispose();
        _updateClient?.Dispose();
        _windowCoordinator?.CloseAll();
        _trayController?.Dispose();
        _logger?.Dispose();
        _singleInstance?.Dispose();
        Exit();
    }

    private static AppThemeMode ParseThemeMode(string raw) => raw.ToLowerInvariant() switch
    {
        "light" => AppThemeMode.Light,
        "dark" => AppThemeMode.Dark,
        _ => AppThemeMode.Auto
    };
}
