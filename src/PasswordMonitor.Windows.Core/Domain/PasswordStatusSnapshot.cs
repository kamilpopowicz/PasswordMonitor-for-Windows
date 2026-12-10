namespace PasswordMonitor.Windows.Core.Domain;

public enum PasswordDataSource
{
    Live,
    OfflineCache,
    Unavailable
}

public enum PasswordStatusSeverity
{
    Healthy,
    Warning,
    Critical
}

public enum RemainingUnitKind
{
    Days,
    Hours,
    Minutes
}

public readonly record struct RemainingDisplayUnit(RemainingUnitKind Kind, int Value);

public sealed record PasswordExpirationDisplay(
    string WeekdayText,
    string DateTimeText,
    bool IsWeekendWindow);

public enum PasswordAccountFlag
{
    Normal,
    NeverExpires,
    MustChangeAtNextLogon
}

public sealed record PasswordStatusSnapshot(
    DateTimeOffset? LastSetUtc,
    DateTimeOffset? ExpirationUtc,
    PasswordDataSource Source,
    DateTimeOffset FetchedAtUtc,
    bool ComputedFromAdPolicy,
    PasswordAccountFlag AccountFlag = PasswordAccountFlag.Normal,
    string? MaskedDomainHint = null);
