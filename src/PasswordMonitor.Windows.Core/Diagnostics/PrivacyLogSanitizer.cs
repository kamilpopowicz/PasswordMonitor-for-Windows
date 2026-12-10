using System.Text;
using System.Text.RegularExpressions;

namespace PasswordMonitor.Windows.Core.Diagnostics;

public sealed partial class PrivacyLogSanitizer : ILogSanitizer
{
    public string SanitizeMessage(string rawMessage)
    {
        if (string.IsNullOrEmpty(rawMessage))
        {
            return string.Empty;
        }

        string text = AnsiEscapeRegex().Replace(rawMessage, string.Empty);
        text = EmailRegex().Replace(text, "[REDACTED_EMAIL]");
        text = LdapDnRegex().Replace(text, "[REDACTED_LDAP_DN]");
        text = DomainUserRegex().Replace(text, "[REDACTED_ACCOUNT]");
        text = WindowsUserProfilePathRegex().Replace(text, @"C:\Users\[REDACTED]\");
        text = EscapeControlCharacters(text);
        return text;
    }

    public string MaskIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "[NONE]";
        }

        string trimmed = EscapeControlCharacters(value.Trim());
        if (trimmed.Length <= 2)
        {
            return "***";
        }

        return string.Concat(trimmed[0], "***", trimmed[^1]);
    }

    private static string EscapeControlCharacters(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char ch in input)
        {
            switch (ch)
            {
                case '\0':
                    sb.Append("\\0");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                default:
                    if (char.IsControl(ch))
                    {
                        sb.Append("\\u");
                        sb.Append(((int)ch).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                    break;
            }
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"\x1B\[[0-9;]*[A-Za-z]", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscapeRegex();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\b(?:CN|OU|DC)=[^,\s;""']+(?:,(?:CN|OU|DC)=[^,\s;""']+)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LdapDnRegex();

    [GeneratedRegex(@"\b[A-Za-z0-9._-]{2,32}\\[A-Za-z0-9._-]{2,64}\b", RegexOptions.CultureInvariant)]
    private static partial Regex DomainUserRegex();

    [GeneratedRegex(@"[A-Za-z]:\\Users\\[^\\\s""']+\\", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WindowsUserProfilePathRegex();
}
