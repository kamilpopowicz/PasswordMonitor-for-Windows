namespace PasswordMonitor.Windows.Core.PasswordChange;

public enum PasswordStrengthLevel
{
    VeryWeak,
    Weak,
    Fair,
    Strong
}

public sealed record PasswordStrengthAssessment(
    PasswordStrengthLevel Level,
    int Score,
    bool MeetsMinimumLength,
    bool HasUppercase,
    bool HasLowercase,
    bool HasDigit,
    bool HasSymbol,
    bool DiffersFromCurrent,
    bool HasNoLeadingOrTrailingWhitespace);

/// <summary>
/// Local advisory strength analyzer. Domain Controller policy remains authoritative.
/// Never stores or logs evaluated password values.
/// </summary>
public static class PasswordStrengthAnalyzer
{
    public const int RecommendedMinLength = 12;

    public static PasswordStrengthAssessment Evaluate(string? candidatePassword, string? currentPassword = null)
    {
        if (string.IsNullOrEmpty(candidatePassword))
        {
            return new PasswordStrengthAssessment(
                PasswordStrengthLevel.VeryWeak,
                Score: 0,
                MeetsMinimumLength: false,
                HasUppercase: false,
                HasLowercase: false,
                HasDigit: false,
                HasSymbol: false,
                DiffersFromCurrent: false,
                HasNoLeadingOrTrailingWhitespace: true);
        }

        bool meetsLength = candidatePassword.Length >= RecommendedMinLength;
        bool hasUpper = candidatePassword.Any(char.IsUpper);
        bool hasLower = candidatePassword.Any(char.IsLower);
        bool hasDigit = candidatePassword.Any(char.IsDigit);
        bool hasSymbol = candidatePassword.Any(ch => !char.IsLetterOrDigit(ch) && !char.IsWhiteSpace(ch));
        bool differs = string.IsNullOrEmpty(currentPassword) || !string.Equals(candidatePassword, currentPassword, StringComparison.Ordinal);
        bool noEdgeWhitespace = !char.IsWhiteSpace(candidatePassword[0]) && !char.IsWhiteSpace(candidatePassword[^1]);

        int score = 0;
        if (candidatePassword.Length >= 8) score += 20;
        if (meetsLength) score += 20;
        if (candidatePassword.Length >= 16) score += 10;
        if (hasUpper) score += 12;
        if (hasLower) score += 12;
        if (hasDigit) score += 13;
        if (hasSymbol) score += 13;

        if (!differs)
        {
            score = Math.Min(score, 15);
        }

        score = Math.Clamp(score, 0, 100);
        PasswordStrengthLevel level = score switch
        {
            >= 80 => PasswordStrengthLevel.Strong,
            >= 55 => PasswordStrengthLevel.Fair,
            >= 30 => PasswordStrengthLevel.Weak,
            _ => PasswordStrengthLevel.VeryWeak
        };

        return new PasswordStrengthAssessment(
            level,
            score,
            meetsLength,
            hasUpper,
            hasLower,
            hasDigit,
            hasSymbol,
            differs,
            noEdgeWhitespace);
    }
}
