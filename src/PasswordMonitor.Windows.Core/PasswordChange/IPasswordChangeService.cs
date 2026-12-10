using PasswordMonitor.Windows.Core.Diagnostics;

namespace PasswordMonitor.Windows.Core.PasswordChange;

public enum PasswordChangeOutcome
{
    Success,
    InvalidCurrentPassword,
    PolicyTooShort,
    PolicyTooLong,
    PolicyMissingLetter,
    PolicyMissingDigit,
    PolicyChangeTooSoon,
    PolicyHistoryOrComplexityRejected,
    DomainUnavailable,
    AccountLockedOrDisabled,
    NotAuthorized,
    CancelledOrTimedOut,
    UnknownFailure
}

public sealed record PasswordChangeResult(
    bool Succeeded,
    PasswordChangeOutcome Outcome,
    string? DiagnosticCode,
    bool RecentChangeHintApplicable = false);

public interface IPasswordChangeService
{
    Task<PasswordChangeResult> ChangeDomainPasswordAsync(
        char[] currentPassword,
        char[] newPassword,
        DateTimeOffset? lastPasswordSetUtc,
        CancellationToken cancellationToken = default);
}

public static class PasswordChangeErrorMapper
{
    // Win32 / NetAPI32 error codes returned by NetUserChangePassword
    public const uint ErrorSuccess = 0;
    public const uint ErrorAccessDenied = 5;
    public const uint ErrorInvalidPassword = 86;
    public const uint ErrorLogonFailure = 1326;
    public const uint ErrorPasswordRestriction = 1325;
    public const uint ErrorAccountLockedOut = 1909;
    public const uint ErrorAccountDisabled = 1331;
    public const uint ErrorNoLogonServers = 1311;
    public const uint ErrorBadNetpath = 53;
    public const uint NerrUserNotFound = 2221;
    public const uint NerrInvalidComputer = 2351;
    public const uint NerrPasswordTooShort = 2245;
    public const uint NerrPasswordCantChange = 2243;
    public const uint NerrPasswordHistConflict = 2246;
    public const uint NerrPasswordTooRecent = 2247;

    public static PasswordChangeResult MapWin32Status(
        uint win32Status,
        DateTimeOffset? lastPasswordSetUtc,
        DateTimeOffset nowUtc,
        string? candidateHintContext = null)
    {
        bool changedWithin24Hours = lastPasswordSetUtc.HasValue
            && (nowUtc - lastPasswordSetUtc.Value) < TimeSpan.FromHours(24);

        return win32Status switch
        {
            ErrorSuccess => new PasswordChangeResult(true, PasswordChangeOutcome.Success, null),
            ErrorInvalidPassword or ErrorLogonFailure => new PasswordChangeResult(false, PasswordChangeOutcome.InvalidCurrentPassword, DiagnosticCode.PasswordInvalidCurrent),
            NerrPasswordTooRecent => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyChangeTooSoon, DiagnosticCode.PasswordPolicyRejected, RecentChangeHintApplicable: true),
            NerrPasswordTooShort or ErrorPasswordRestriction => MapGenericPolicyRejection(changedWithin24Hours, candidateHintContext),
            NerrPasswordHistConflict => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyHistoryOrComplexityRejected, DiagnosticCode.PasswordPolicyRejected),
            ErrorAccountLockedOut or ErrorAccountDisabled => new PasswordChangeResult(false, PasswordChangeOutcome.AccountLockedOrDisabled, DiagnosticCode.PasswordAccountLocked),
            ErrorAccessDenied or NerrPasswordCantChange => new PasswordChangeResult(false, PasswordChangeOutcome.NotAuthorized, DiagnosticCode.PasswordNotAuthorized),
            ErrorNoLogonServers or ErrorBadNetpath or NerrInvalidComputer or NerrUserNotFound => new PasswordChangeResult(false, PasswordChangeOutcome.DomainUnavailable, DiagnosticCode.PasswordDomainUnavailable),
            _ => new PasswordChangeResult(false, PasswordChangeOutcome.UnknownFailure, DiagnosticCode.PasswordPolicyRejected)
        };
    }

    private static PasswordChangeResult MapGenericPolicyRejection(bool changedWithin24Hours, string? candidateHint)
    {
        if (changedWithin24Hours)
        {
            return new PasswordChangeResult(
                false,
                PasswordChangeOutcome.PolicyChangeTooSoon,
                DiagnosticCode.PasswordPolicyRejected,
                RecentChangeHintApplicable: true);
        }

        return candidateHint switch
        {
            "too-short" => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyTooShort, DiagnosticCode.PasswordPolicyRejected),
            "too-long" => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyTooLong, DiagnosticCode.PasswordPolicyRejected),
            "missing-letter" => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyMissingLetter, DiagnosticCode.PasswordPolicyRejected),
            "missing-digit" => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyMissingDigit, DiagnosticCode.PasswordPolicyRejected),
            _ => new PasswordChangeResult(false, PasswordChangeOutcome.PolicyHistoryOrComplexityRejected, DiagnosticCode.PasswordPolicyRejected)
        };
    }
}
