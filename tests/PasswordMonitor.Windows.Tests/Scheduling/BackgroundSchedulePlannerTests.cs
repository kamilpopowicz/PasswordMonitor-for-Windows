using PasswordMonitor.Windows.Core.Scheduling;
using Xunit;

namespace PasswordMonitor.Windows.Tests.Scheduling;

public sealed class BackgroundSchedulePlannerTests
{
    [Fact]
    [Trait("Tier", "Unit")]
    public void ComputeNextDailySlot_AdvancesToTomorrowWhenTodayPassed()
    {
        var beforeSlot = new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero);
        ScheduledSlot today = BackgroundSchedulePlanner.ComputeNextDailySlot("09:00", beforeSlot, TimeZoneInfo.Utc);
        Assert.Equal("2026-12-10@09:00", today.SlotKey);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero), today.TriggerAtUtc);

        var afterSlot = new DateTimeOffset(2026, 12, 10, 9, 1, 0, TimeSpan.Zero);
        ScheduledSlot tomorrow = BackgroundSchedulePlanner.ComputeNextDailySlot("09:00", afterSlot, TimeZoneInfo.Utc);
        Assert.Equal("2026-12-11@09:00", tomorrow.SlotKey);
    }

    [Fact]
    [Trait("Tier", "Unit")]
    public void DetectMissedSlotAfterWake_FindsSlotMissedWhileAsleep()
    {
        var sleptAt = new DateTimeOffset(2026, 12, 10, 7, 30, 0, TimeSpan.Zero);
        var wokeAt = new DateTimeOffset(2026, 12, 10, 10, 15, 0, TimeSpan.Zero);

        ScheduledSlot? missed = BackgroundSchedulePlanner.DetectMissedSlotAfterWake("09:00", sleptAt, wokeAt, TimeZoneInfo.Utc);
        Assert.NotNull(missed);
        Assert.Equal("2026-12-10@09:00", missed.SlotKey);

        ScheduledSlot? none = BackgroundSchedulePlanner.DetectMissedSlotAfterWake("11:00", sleptAt, wokeAt, TimeZoneInfo.Utc);
        Assert.Null(none);
    }
}
