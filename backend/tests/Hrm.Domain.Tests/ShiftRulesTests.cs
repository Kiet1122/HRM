using Hrm.Domain.Attendance;
using Hrm.Domain.Common;

namespace Hrm.Domain.Tests;

public sealed class ShiftRulesTests
{
    [Fact]
    public void Overnight_shift_uses_next_business_day_offset()
    {
        var version = NewVersion(end: new TimeOnly(6, 0), endDayOffset: 1);

        Assert.Equal(8m, version.DurationHours);
        Assert.True(version.IsEffectiveOn(new DateOnly(2026, 8, 9)));
    }

    [Fact]
    public void Shift_longer_than_sixteen_hours_is_rejected()
    {
        var error = Assert.Throws<DomainRuleException>(() => NewVersion(end: new TimeOnly(17, 1), endDayOffset: 1));

        Assert.Equal("INVALID_SHIFT_DURATION", error.Code);
    }

    [Fact]
    public void Break_must_be_inside_shift()
    {
        var error = Assert.Throws<DomainRuleException>(() => new WorkShiftVersion(
            Guid.NewGuid(), Guid.NewGuid(), 1,
            new TimeOnly(8, 0), new TimeOnly(17, 0), 0,
            new TimeOnly(7, 0), 0, new TimeOnly(7, 30), 0,
            8m, new DateOnly(2026, 8, 9), null, null, DateTimeOffset.UtcNow));

        Assert.Equal("INVALID_SHIFT_BREAK", error.Code);
    }

    [Fact]
    public void Schedule_day_requires_version_for_workday_and_forbids_it_on_day_off()
    {
        var workDayError = Assert.Throws<DomainRuleException>(() =>
            new BlockShiftScheduleDay(Guid.NewGuid(), Guid.NewGuid(), 1, ShiftScheduleDayType.WorkDay, null));
        var dayOffError = Assert.Throws<DomainRuleException>(() =>
            new BlockShiftScheduleDay(Guid.NewGuid(), Guid.NewGuid(), 7, ShiftScheduleDayType.DayOff, Guid.NewGuid()));

        Assert.Equal("SHIFT_VERSION_REQUIRED", workDayError.Code);
        Assert.Equal("DAY_OFF_SHIFT_FORBIDDEN", dayOffError.Code);
    }

    private static WorkShiftVersion NewVersion(TimeOnly end, byte endDayOffset) =>
        new(Guid.NewGuid(), Guid.NewGuid(), 1, new TimeOnly(22, 0), end, endDayOffset,
            null, null, null, null, 8m, new DateOnly(2026, 8, 9), null, null, DateTimeOffset.UtcNow);
}
