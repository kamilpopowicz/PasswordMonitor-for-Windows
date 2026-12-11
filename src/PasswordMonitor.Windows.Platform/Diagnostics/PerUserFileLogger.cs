using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Platform.Security;

namespace PasswordMonitor.Windows.Platform.Diagnostics;

[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class PerUserFileLogger : ILogService, IDisposable
{
    public const long DefaultMaxFileBytes = 1024 * 1024;
    public const int DefaultMaxRotatedFiles = 3;

    private readonly ILogSanitizer _sanitizer;
    private readonly TimeProvider _timeProvider;
    private readonly long _maxFileBytes;
    private readonly int _maxRotatedFiles;
    private readonly Mutex _crossProcessMutex;

    public PerUserFileLogger(
        string? logDirectory = null,
        ILogSanitizer? sanitizer = null,
        TimeProvider? timeProvider = null,
        long maxFileBytes = DefaultMaxFileBytes,
        int maxRotatedFiles = DefaultMaxRotatedFiles)
    {
        LogDirectoryPath = string.IsNullOrWhiteSpace(logDirectory)
            ? Path.Combine(UserAclHelper.GetPerUserAppDataRoot(), "Logs")
            : logDirectory;
        ActiveLogFilePath = Path.Combine(LogDirectoryPath, "passwordmonitor.log");
        _sanitizer = sanitizer ?? new PrivacyLogSanitizer();
        _timeProvider = timeProvider ?? TimeProvider.System;
        _maxFileBytes = Math.Max(4096, maxFileBytes);
        _maxRotatedFiles = Math.Clamp(maxRotatedFiles, 1, 10);
        _crossProcessMutex = new Mutex(false, BuildMutexName(LogDirectoryPath));
    }

    public bool MinimalLoggingEnabled { get; set; } = true;
    public string LogDirectoryPath { get; }
    public string ActiveLogFilePath { get; }

    public void Log(LogSeverity severity, string category, string message, string? diagnosticCode = null)
    {
        if (MinimalLoggingEnabled && severity == LogSeverity.Debug)
        {
            return;
        }

        DateTimeOffset nowUtc = _timeProvider.GetUtcNow();
        string safeCategory = _sanitizer.SanitizeMessage(string.IsNullOrWhiteSpace(category) ? "App" : category);
        string safeMessage = _sanitizer.SanitizeMessage(message);
        string codeSegment = string.IsNullOrWhiteSpace(diagnosticCode)
            ? string.Empty
            : $" [{_sanitizer.SanitizeMessage(diagnosticCode)}]";

        string line = string.Format(
            CultureInfo.InvariantCulture,
            "{0:O} | {1} | {2} | {3}{4}{5}",
            nowUtc,
            severity.ToString().ToUpperInvariant(),
            safeCategory,
            safeMessage,
            codeSegment,
            Environment.NewLine);

        WithFileLock(() =>
        {
            UserAclHelper.EnsureOwnerOnlyDirectory(LogDirectoryPath);
            RotateIfNeeded();
            File.AppendAllText(ActiveLogFilePath, line, Encoding.UTF8);
            UserAclHelper.ApplyOwnerOnlyFileAcl(ActiveLogFilePath);
        });
    }

    public IReadOnlyList<LogEntry> ReadEntries(int maxEntries = 2000)
    {
        int limit = Math.Clamp(maxEntries, 1, 10000);
        var entries = new List<LogEntry>();

        WithFileLock(() =>
        {
            if (!File.Exists(ActiveLogFilePath))
            {
                return;
            }

            UserAclHelper.RejectReparsePoint(ActiveLogFilePath);
            string[] lines = File.ReadAllLines(ActiveLogFilePath, Encoding.UTF8);
            int start = Math.Max(0, lines.Length - limit);
            for (int i = start; i < lines.Length; i++)
            {
                if (TryParseLine(lines[i], out LogEntry? parsed) && parsed is not null)
                {
                    entries.Add(parsed);
                }
            }
        });

        return entries;
    }

    public void ClearLogs()
    {
        WithFileLock(() =>
        {
            if (File.Exists(ActiveLogFilePath))
            {
                UserAclHelper.RejectReparsePoint(ActiveLogFilePath);
                File.WriteAllText(ActiveLogFilePath, string.Empty, Encoding.UTF8);
                UserAclHelper.ApplyOwnerOnlyFileAcl(ActiveLogFilePath);
            }
        });
    }

    public void DeleteAllLogFiles()
    {
        WithFileLock(() =>
        {
            if (!System.IO.Directory.Exists(LogDirectoryPath))
            {
                return;
            }

            UserAclHelper.RejectReparsePoint(LogDirectoryPath);
            foreach (string file in System.IO.Directory.EnumerateFiles(LogDirectoryPath, "passwordmonitor.log*"))
            {
                UserAclHelper.RejectReparsePoint(file);
                File.Delete(file);
            }
        });
    }

    public void ExportSanitizedLogs(string destinationFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilePath);

        WithFileLock(() =>
        {
            string? dir = Path.GetDirectoryName(destinationFilePath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            var sb = new StringBuilder();
            if (File.Exists(ActiveLogFilePath))
            {
                UserAclHelper.RejectReparsePoint(ActiveLogFilePath);
                foreach (string line in File.ReadLines(ActiveLogFilePath, Encoding.UTF8))
                {
                    sb.AppendLine(_sanitizer.SanitizeMessage(line));
                }
            }

            File.WriteAllText(destinationFilePath, sb.ToString(), Encoding.UTF8);
            UserAclHelper.ApplyOwnerOnlyFileAcl(destinationFilePath);
        });
    }

    public void Dispose()
    {
        _crossProcessMutex.Dispose();
    }

    private void RotateIfNeeded()
    {
        if (!File.Exists(ActiveLogFilePath))
        {
            return;
        }

        UserAclHelper.RejectReparsePoint(ActiveLogFilePath);
        var info = new FileInfo(ActiveLogFilePath);
        if (info.Length < _maxFileBytes)
        {
            return;
        }

        for (int i = _maxRotatedFiles; i >= 1; i--)
        {
            string target = $"{ActiveLogFilePath}.{i}";
            string source = i == 1 ? ActiveLogFilePath : $"{ActiveLogFilePath}.{i - 1}";
            if (File.Exists(source))
            {
                UserAclHelper.RejectReparsePoint(source);
                File.Move(source, target, overwrite: true);
                UserAclHelper.ApplyOwnerOnlyFileAcl(target);
            }
        }
    }

    private void WithFileLock(Action action)
    {
        bool acquired = false;
        try
        {
            try
            {
                acquired = _crossProcessMutex.WaitOne(TimeSpan.FromSeconds(5));
            }
            catch (AbandonedMutexException)
            {
                acquired = true;
            }

            if (acquired)
            {
                action();
            }
        }
        finally
        {
            if (acquired)
            {
                _crossProcessMutex.ReleaseMutex();
            }
        }
    }

    private static string BuildMutexName(string directoryPath)
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string seed = $"{identity.User?.Value ?? "local"}|{directoryPath.ToUpperInvariant()}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        return $"Local\\PasswordMonitor.LogLock.{Convert.ToHexString(hash.AsSpan(0, 8))}";
    }

    private static bool TryParseLine(string line, out LogEntry? entry)
    {
        entry = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        string[] parts = line.Split(" | ", 4, StringSplitOptions.None);
        if (parts.Length < 4)
        {
            return false;
        }

        if (!DateTimeOffset.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset ts))
        {
            return false;
        }

        if (!Enum.TryParse(parts[1], ignoreCase: true, out LogSeverity severity))
        {
            severity = LogSeverity.Info;
        }

        string messagePart = parts[3];
        string? diagCode = null;
        int bracketStart = messagePart.LastIndexOf(" [PM-", StringComparison.Ordinal);
        if (bracketStart >= 0 && messagePart.EndsWith(']'))
        {
            diagCode = messagePart[(bracketStart + 2)..^1];
            messagePart = messagePart[..bracketStart];
        }

        entry = new LogEntry(ts, severity, parts[2], messagePart, diagCode);
        return true;
    }
}
