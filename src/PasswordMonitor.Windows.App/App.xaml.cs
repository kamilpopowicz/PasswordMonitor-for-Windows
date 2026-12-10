using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.App.Shell;
using PasswordMonitor.Windows.App.Views;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.Directory;
using PasswordMonitor.Windows.Core.State;
using PasswordMonitor.Windows.Platform.Diagnostics;
using PasswordMonitor.Windows.Platform.Directory;
using PasswordMonitor.Windows.Platform.Storage;

namespace PasswordMonitor.Windows.App;

public partial class App : Application
{
    private const int DefaultMaxPasswordAgeDays = 30;
    private const int DefaultWarningThresholdDays = 7;

    private SingleInstanceManager? _singleInstance;
    private PerUserFileLogger? _logger;
    private DirectoryReadCoordinator? _directoryCoordinator;
    private LocalizationService? _localization;
    private ThemeService? _themeService;
    private WindowCoordinator? _windowCoordinator;
    private TrayIconController? _trayController;
    private MainStatusWindow? _mainWindow;
    private AppSemanticState? _currentState;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _singleInstance = new SingleInstanceManager();
        if (!_singleInstance.IsPrimaryInstance)
        {
            Exit();
            return;
        }

        var sanitizer = new PrivacyLogSanitizer();
        _logger = new PerUserFileLogger(sanitizer: sanitizer);
        var cache = new PerUserFilePasswordStatusCache(logger: _logger);
        var adProvider = new WindowsActiveDirectoryProvider(sanitizer: sanitizer);
        _directoryCoordinator = new DirectoryReadCoordinator(adProvider, cache, _logger);

        _localization = new LocalizationService();
        _themeService = new ThemeService();
        _windowCoordinator = new WindowCoordinator(_themeService);

        _logger.Log(LogSeverity.Info, "App", "PasswordMonitor for Windows launched.");

        OpenMainStatusWindow();

        _trayController = new TrayIconController(
            _localization,
            new TrayMenuCallbacks(
                OpenMainWindow: OpenMainStatusWindow,
                CheckNow: () => _ = RefreshPasswordStatusAsync(),
                OpenLogs: OpenLogsWindow,
                QuitApp: QuitApplication));
        _trayController.Initialize(_localization.GetString("AppTitle"));

        _ = RefreshPasswordStatusAsync();
    }

    private void OpenMainStatusWindow()
    {
        if (_windowCoordinator is null || _localization is null)
        {
            return;
        }

        Window win = _windowCoordinator.ShowOrActivate(
            AppWindowKind.MainStatus,
            () =>
            {
                _mainWindow = new MainStatusWindow(
                    _localization,
                    RefreshPasswordStatusAsync,
                    OpenLogsWindow,
                    QuitApplication);
                if (_currentState is not null)
                {
                    _mainWindow.RenderState(_currentState);
                }

                return _mainWindow;
            });

        if (win is MainStatusWindow main && _currentState is not null)
        {
            main.RenderState(_currentState);
        }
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

    private async Task RefreshPasswordStatusAsync()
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
            WarningThresholdDays: DefaultWarningThresholdDays,
            UpdateBanner: UpdateBannerState.None,
            AvailableUpdateVersion: null,
            DiagnosticCode: null,
            IsFatalError: false,
            ReferenceUtc: DateTimeOffset.UtcNow));

        CoordinatedStatusResult result = await _directoryCoordinator
            .RefreshAsync(DefaultMaxPasswordAgeDays)
            .ConfigureAwait(true);

        UpdateAndRender(new AppStateInput(
            IdentityMode: result.IdentityMode,
            IsChecking: false,
            DomainReachabilityConfirmed: result.DomainReachabilityConfirmed,
            Snapshot: result.Snapshot,
            WarningThresholdDays: DefaultWarningThresholdDays,
            UpdateBanner: UpdateBannerState.None,
            AvailableUpdateVersion: null,
            DiagnosticCode: result.DiagnosticCode,
            IsFatalError: false,
            ReferenceUtc: DateTimeOffset.UtcNow));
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

    private void QuitApplication()
    {
        _logger?.Log(LogSeverity.Info, "App", "PasswordMonitor shutting down cleanly.");
        _trayController?.Dispose();
        _windowCoordinator?.CloseAll();
        _logger?.Dispose();
        _singleInstance?.Dispose();
        Exit();
    }
}
