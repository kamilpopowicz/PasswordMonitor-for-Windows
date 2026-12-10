using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.State;

namespace PasswordMonitor.Windows.Core.Directory;

public sealed record DirectoryReadResult(
    bool Succeeded,
    IdentityEnvironmentMode IdentityMode,
    PasswordStatusSnapshot? Snapshot,
    string? DiagnosticCode);

public interface IActiveDirectoryProvider
{
    Task<IdentityEnvironmentMode> DetectIdentityEnvironmentAsync(CancellationToken cancellationToken = default);
    Task<DirectoryReadResult> ReadCurrentUserPasswordStatusAsync(
        int configuredMaxPasswordAgeDays,
        CancellationToken cancellationToken = default);
}
