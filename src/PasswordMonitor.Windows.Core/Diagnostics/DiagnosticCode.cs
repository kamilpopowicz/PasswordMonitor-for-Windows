namespace PasswordMonitor.Windows.Core.Diagnostics;

public static class DiagnosticCode
{
    // Active Directory read diagnostics
    public const string AdNoDomain = "PM-AD-001";
    public const string AdUnsupportedEntraOnly = "PM-AD-002";
    public const string AdDcUnavailable = "PM-AD-003";
    public const string AdTimeout = "PM-AD-004";
    public const string AdPermissionDenied = "PM-AD-005";
    public const string AdUserNotFound = "PM-AD-006";
    public const string AdReadFailed = "PM-AD-010";

    // Domain password change diagnostics (parity with macOS PM-PWD-*)
    public const string PasswordInvalidCurrent = "PM-PWD-001";
    public const string PasswordPolicyRejected = "PM-PWD-002";
    public const string PasswordDomainUnavailable = "PM-PWD-003";
    public const string PasswordAccountLocked = "PM-PWD-004";
    public const string PasswordNotAuthorized = "PM-PWD-005";
    public const string PasswordCancelledOrTimedOut = "PM-PWD-010";

    // Cache / storage diagnostics
    public const string CacheCorrupted = "PM-CACHE-001";
    public const string CacheWriteFailed = "PM-CACHE-002";

    // Update diagnostics
    public const string UpdateCheckFailed = "PM-UPD-001";
    public const string UpdateSignatureInvalid = "PM-UPD-002";
    public const string UpdateHashMismatch = "PM-UPD-003";
    public const string UpdateDowngradeRejected = "PM-UPD-004";
    public const string UpdateInstallFailed = "PM-UPD-005";

    // IPC diagnostics
    public const string IpcUnauthorizedCaller = "PM-IPC-001";
}
