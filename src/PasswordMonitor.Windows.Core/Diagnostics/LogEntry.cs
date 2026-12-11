namespace PasswordMonitor.Windows.Core.Diagnostics;

public enum LogSeverity
{
    Debug,
    Info,
    Warning,
    Error
}

public sealed record LogEntry(
    DateTimeOffset TimestampUtc,
    LogSeverity Severity,
    string Category,
    string Message,
    string? DiagnosticCode = null);

public interface ILogService
{
    bool MinimalLoggingEnabled { get; set; }
    string LogDirectoryPath { get; }
    string ActiveLogFilePath { get; }

    void Log(LogSeverity severity, string category, string message, string? diagnosticCode = null);
    IReadOnlyList<LogEntry> ReadEntries(int maxEntries = 2000);
    void ClearLogs();
    void ExportSanitizedLogs(string destinationFilePath);
}
