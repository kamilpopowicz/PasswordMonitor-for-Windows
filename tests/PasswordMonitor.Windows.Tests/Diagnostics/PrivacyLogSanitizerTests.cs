using PasswordMonitor.Windows.Core.Diagnostics;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Diagnostics;

public sealed class PrivacyLogSanitizerTests
{
    private readonly PrivacyLogSanitizer _sanitizer = new();

    [Fact]
    [Trait("Tier", "SecurityNegative")]
    public void SanitizeMessage_RedactsPiiAndEscapesControlCharacters()
    {
        string raw = "User CORP\\jdoe (jan.kowalski@corp.example.com) CN=Jan,OU=Users,DC=corp,DC=local at C:\\Users\\jdoe\\secret\r\nFAKE_LOG\0\x1B[31mRED";
        string sanitized = _sanitizer.SanitizeMessage(raw);

        Assert.DoesNotContain("jdoe", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("jan.kowalski@corp.example.com", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("OU=Users", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\r", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\0", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\x1B", sanitized, StringComparison.Ordinal);
        Assert.Contains("[REDACTED_EMAIL]", sanitized, StringComparison.Ordinal);
        Assert.Contains("[REDACTED_LDAP_DN]", sanitized, StringComparison.Ordinal);
        Assert.Contains("[REDACTED_ACCOUNT]", sanitized, StringComparison.Ordinal);
        Assert.Contains("\\r\\n", sanitized, StringComparison.Ordinal);
        Assert.Contains("\\0", sanitized, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Tier", "Unit")]
    [InlineData(null, "[NONE]")]
    [InlineData("", "[NONE]")]
    [InlineData("ab", "***")]
    [InlineData("corp.example.com", "c***m")]
    public void MaskIdentifier_HidesInternalCharacters(string? input, string expected)
    {
        Assert.Equal(expected, _sanitizer.MaskIdentifier(input));
    }
}
