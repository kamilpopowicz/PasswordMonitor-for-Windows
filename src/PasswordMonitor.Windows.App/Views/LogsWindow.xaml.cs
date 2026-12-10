using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core.Diagnostics;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class LogsWindow : Window
{
    private readonly ILogService _logService;
    private readonly LocalizationService _localization;
    private readonly DispatcherTimer _refreshTimer = new();
    private bool _isInitialized;

    public LogsWindow(ILogService logService, LocalizationService localization)
    {
        _logService = logService;
        _localization = localization;

        InitializeComponent();
        ConfigureControls();
        _refreshTimer.Tick += (_, _) => ReloadLogs();
        Closed += (_, _) => _refreshTimer.Stop();
        _isInitialized = true;
        ApplyAutoRefreshSelection();
        ReloadLogs();
    }

    private void ConfigureControls()
    {
        Title = _localization.GetString("LogsTitle");
        PrivacyBannerText.Text = _localization.GetString("LogsPrivacyNotice");
        SearchBox.PlaceholderText = _localization.GetString("LogsSearchPlaceholder");
        FollowLatestCheckBox.Content = _localization.GetString("LogsFollowLatest");
        RefreshButton.Content = _localization.GetString("LogsActionRefresh");
        ExplorerButton.Content = _localization.GetString("LogsActionShowInExplorer");
        ExportButton.Content = _localization.GetString("LogsActionExport");
        ClearButton.Content = _localization.GetString("LogsActionClear");

        SeverityFilterBox.Items.Add(_localization.GetString("LogsFilterAll"));
        SeverityFilterBox.Items.Add(_localization.GetString("LogsFilterInfo"));
        SeverityFilterBox.Items.Add(_localization.GetString("LogsFilterWarning"));
        SeverityFilterBox.Items.Add(_localization.GetString("LogsFilterError"));
        SeverityFilterBox.Items.Add(_localization.GetString("LogsFilterDebug"));
        SeverityFilterBox.SelectedIndex = 0;

        AutoRefreshBox.Items.Add(_localization.GetString("LogsAutoRefreshImmediate"));
        AutoRefreshBox.Items.Add(_localization.GetString("LogsAutoRefresh1Min"));
        AutoRefreshBox.Items.Add(_localization.GetString("LogsAutoRefresh5Min"));
        AutoRefreshBox.SelectedIndex = 0;
    }

    public void ReloadLogs()
    {
        IReadOnlyList<LogEntry> entries = _logService.ReadEntries(2000);
        LogSeverity? selectedSeverity = SeverityFilterBox.SelectedIndex switch
        {
            1 => LogSeverity.Info,
            2 => LogSeverity.Warning,
            3 => LogSeverity.Error,
            4 => LogSeverity.Debug,
            _ => null
        };
        string search = SearchBox.Text?.Trim() ?? string.Empty;

        var sb = new StringBuilder();
        int visibleCount = 0;
        foreach (LogEntry entry in entries)
        {
            if (selectedSeverity.HasValue && entry.Severity != selectedSeverity.Value)
            {
                continue;
            }

            string code = string.IsNullOrWhiteSpace(entry.DiagnosticCode) ? string.Empty : $" [{entry.DiagnosticCode}]";
            string formatted = string.Format(
                CultureInfo.InvariantCulture,
                "{0:yyyy-MM-dd HH:mm:ss} | {1,-7} | {2} | {3}{4}",
                entry.TimestampUtc.ToLocalTime(),
                entry.Severity.ToString().ToUpperInvariant(),
                entry.Category,
                entry.Message,
                code);

            if (search.Length > 0 && !formatted.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            sb.AppendLine(formatted);
            visibleCount++;
        }

        LogsOutputTextBox.Text = sb.ToString();
        StatusFooterText.Text = $"{visibleCount} / {entries.Count}";

        if (FollowLatestCheckBox.IsChecked == true)
        {
            LogsScrollViewer.ChangeView(null, LogsScrollViewer.ScrollableHeight, null, disableAnimation: true);
        }
    }

    private void ApplyAutoRefreshSelection()
    {
        _refreshTimer.Stop();
        _refreshTimer.Interval = AutoRefreshBox.SelectedIndex switch
        {
            1 => TimeSpan.FromMinutes(1),
            2 => TimeSpan.FromMinutes(5),
            _ => TimeSpan.FromSeconds(3)
        };
        _refreshTimer.Start();
    }

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized)
        {
            ReloadLogs();
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitialized)
        {
            ReloadLogs();
        }
    }

    private void OnAutoRefreshChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized)
        {
            ApplyAutoRefreshSelection();
        }
    }

    private void OnRefreshClicked(object sender, RoutedEventArgs e)
    {
        ReloadLogs();
    }

    private void OnShowInExplorerClicked(object sender, RoutedEventArgs e)
    {
        string target = File.Exists(_logService.ActiveLogFilePath)
            ? _logService.ActiveLogFilePath
            : _logService.LogDirectoryPath;

        if (File.Exists(target))
        {
            _ = Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{target}\"") { UseShellExecute = true });
        }
        else if (Directory.Exists(target))
        {
            _ = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{target}\"") { UseShellExecute = true });
        }
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        string exportName = $"PasswordMonitor-logs-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.log";
        string exportPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            exportName);
        _logService.ExportSanitizedLogs(exportPath);
        StatusFooterText.Text = exportPath;
    }

    private void OnClearClicked(object sender, RoutedEventArgs e)
    {
        _logService.ClearLogs();
        ReloadLogs();
    }
}
