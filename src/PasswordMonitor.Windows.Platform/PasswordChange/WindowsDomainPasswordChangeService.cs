using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;
using PasswordMonitor.Windows.Core.Diagnostics;
using PasswordMonitor.Windows.Core.PasswordChange;
using PasswordMonitor.Windows.Platform.Directory;

namespace PasswordMonitor.Windows.Platform.PasswordChange;

/// <summary>
/// Windows-native domain password change adapter using NetUserChangePassword (NetAPI32).
/// Zeroes caller-provided character buffers in finally and never logs password material.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WindowsDomainPasswordChangeService : IPasswordChangeService
{
    private readonly ILogService? _logger;
    private readonly TimeProvider _timeProvider;

    public WindowsDomainPasswordChangeService(ILogService? logger = null, TimeProvider? timeProvider = null)
    {
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PasswordChangeResult> ChangeDomainPasswordAsync(
        char[] currentPassword,
        char[] newPassword,
        DateTimeOffset? lastPasswordSetUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(currentPassword);
        ArgumentNullException.ThrowIfNull(newPassword);

        try
        {
            return await Task.Run(() => ExecuteChangeSync(currentPassword, newPassword, lastPasswordSetUtc, cancellationToken), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger?.Log(LogSeverity.Warning, "PasswordChange", "Domain password change cancelled or timed out.", DiagnosticCode.PasswordCancelledOrTimedOut);
            return new PasswordChangeResult(false, PasswordChangeOutcome.CancelledOrTimedOut, DiagnosticCode.PasswordCancelledOrTimedOut);
        }
        finally
        {
            Array.Clear(currentPassword, 0, currentPassword.Length);
            Array.Clear(newPassword, 0, newPassword.Length);
        }
    }

    private PasswordChangeResult ExecuteChangeSync(
        char[] currentPassword,
        char[] newPassword,
        DateTimeOffset? lastPasswordSetUtc,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        (bool dcReachable, _, string? domainDns) = DomainDiscoveryInterop.DiscoverDomainController();
        if (!dcReachable || string.IsNullOrWhiteSpace(domainDns))
        {
            _logger?.Log(LogSeverity.Warning, "PasswordChange", "Domain controller unreachable during pre-flight password change check.", DiagnosticCode.PasswordDomainUnavailable);
            return new PasswordChangeResult(false, PasswordChangeOutcome.DomainUnavailable, DiagnosticCode.PasswordDomainUnavailable);
        }

        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        string fullName = identity.Name;
        int slashIndex = fullName.IndexOf('\\', StringComparison.Ordinal);
        string userName = slashIndex >= 0 ? fullName[(slashIndex + 1)..] : fullName;

        string? candidateHint = InferLocalHint(newPassword);

        string oldPwdStr = new(currentPassword);
        string newPwdStr = new(newPassword);

        uint status = NetUserChangePassword(domainDns, userName, oldPwdStr, newPwdStr);
        PasswordChangeResult result = PasswordChangeErrorMapper.MapWin32Status(
            status,
            lastPasswordSetUtc,
            _timeProvider.GetUtcNow(),
            candidateHint);

        if (result.Succeeded)
        {
            _logger?.Log(LogSeverity.Info, "PasswordChange", "Active Directory password updated successfully.");
        }
        else
        {
            _logger?.Log(LogSeverity.Warning, "PasswordChange", $"Active Directory password change rejected ({result.Outcome}).", result.DiagnosticCode);
        }

        return result;
    }

    private static string? InferLocalHint(char[] newPassword)
    {
        if (newPassword.Length < 8) return "too-short";
        if (newPassword.Length > 127) return "too-long";
        if (!newPassword.Any(char.IsLetter)) return "missing-letter";
        if (!newPassword.Any(char.IsDigit)) return "missing-digit";
        return null;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint NetUserChangePassword(
        string domainname,
        string username,
        string oldpassword,
        string newpassword);
}
