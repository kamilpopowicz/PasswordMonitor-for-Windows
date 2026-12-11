namespace PasswordMonitor.Windows.Core.Updates;

public enum UpdateUrgency
{
    Normal,
    Critical
}

public sealed record UpdatePersistedState(
    DateTimeOffset? LastAutomaticCheckAtUtc = null,
    DateTimeOffset? LastBackgroundErrorAtUtc = null,
    string? LastBackgroundErrorCode = null,
    DateTimeOffset? InFlightClaimedAtUtc = null,
    DateTimeOffset? NormalRemindLaterUntilUtc = null,
    string? CachedCandidateVersion = null,
    DateTimeOffset? CachedCandidateFetchedAtUtc = null,
    UpdateUrgency? CachedCandidateUrgency = null);

/// <summary>
/// Parity policy synced with macOS v1.13.0 + feat/daily-update-check-cooldown (commit d7922e2):
/// - 24-hour automatic check success cooldown
/// - 1-hour failure retry cooldown (keeping visible error context)
/// - 2-minute in-flight deduplication TTL
/// - 7-day normal remind-later suppression (ignored by critical updates)
/// </summary>
public static class UpdateMonitorPolicy
{
    public static readonly TimeSpan DefaultSuccessCooldown = TimeSpan.FromHours(24);
    public static readonly TimeSpan DefaultFailureCooldown = TimeSpan.FromHours(1);
    public static readonly TimeSpan DefaultInFlightTtl = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan NormalRemindLaterInterval = TimeSpan.FromDays(7);
    public static readonly TimeSpan DefaultCandidateFreshnessWindow = TimeSpan.FromHours(1);

    public static bool ShouldRunAutomaticCheck(
        bool automaticChecksEnabled,
        UpdatePersistedState state,
        DateTimeOffset nowUtc,
        TimeSpan? successCooldown = null,
        TimeSpan? failureCooldown = null,
        TimeSpan? inFlightTtl = null)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!automaticChecksEnabled)
        {
            return false;
        }

        TimeSpan effectiveInFlight = inFlightTtl ?? DefaultInFlightTtl;
        if (state.InFlightClaimedAtUtc.HasValue && (nowUtc - state.InFlightClaimedAtUtc.Value) < effectiveInFlight)
        {
            return false;
        }

        TimeSpan effectiveFailure = failureCooldown ?? DefaultFailureCooldown;
        if (state.LastBackgroundErrorAtUtc.HasValue)
        {
            bool errorIsMoreRecentThanSuccess = !state.LastAutomaticCheckAtUtc.HasValue
                || state.LastBackgroundErrorAtUtc.Value >= state.LastAutomaticCheckAtUtc.Value;

            if (errorIsMoreRecentThanSuccess)
            {
                return (nowUtc - state.LastBackgroundErrorAtUtc.Value) >= effectiveFailure;
            }
        }

        TimeSpan effectiveSuccess = successCooldown ?? DefaultSuccessCooldown;
        if (state.LastAutomaticCheckAtUtc.HasValue)
        {
            return (nowUtc - state.LastAutomaticCheckAtUtc.Value) >= effectiveSuccess;
        }

        return true;
    }

    public static bool ShouldSuppressPromptForRemindLater(
        UpdateUrgency urgency,
        UpdatePersistedState state,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (urgency == UpdateUrgency.Critical)
        {
            return false;
        }

        return state.NormalRemindLaterUntilUtc.HasValue && nowUtc < state.NormalRemindLaterUntilUtc.Value;
    }

    public static bool IsCachedCandidateFresh(
        UpdatePersistedState state,
        DateTimeOffset nowUtc,
        TimeSpan? freshnessWindow = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (string.IsNullOrWhiteSpace(state.CachedCandidateVersion) || !state.CachedCandidateFetchedAtUtc.HasValue)
        {
            return false;
        }

        TimeSpan window = freshnessWindow ?? DefaultCandidateFreshnessWindow;
        return (nowUtc - state.CachedCandidateFetchedAtUtc.Value) <= window;
    }

    public static UpdatePersistedState ApplyRemindLater(UpdatePersistedState state, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state with { NormalRemindLaterUntilUtc = nowUtc + NormalRemindLaterInterval };
    }
}
