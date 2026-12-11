using PasswordMonitor.Windows.Core.Domain;

namespace PasswordMonitor.Windows.Core.Storage;

public sealed record CachedPasswordStatus(
    int SchemaVersion,
    DateTimeOffset? LastSetUtc,
    DateTimeOffset? ExpirationUtc,
    bool ComputedFromAdPolicy,
    PasswordAccountFlag AccountFlag,
    DateTimeOffset FetchedAtUtc,
    string? MaskedDomainHint);

public interface IPasswordStatusCache
{
    Task<CachedPasswordStatus?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CachedPasswordStatus status, CancellationToken cancellationToken = default);
    Task DeleteAsync(CancellationToken cancellationToken = default);
}
