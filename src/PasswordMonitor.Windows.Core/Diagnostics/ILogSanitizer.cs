namespace PasswordMonitor.Windows.Core.Diagnostics;

public interface ILogSanitizer
{
    string SanitizeMessage(string rawMessage);
    string MaskIdentifier(string? value);
}
