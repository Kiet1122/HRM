using Hrm.Domain.Common;

namespace Hrm.Domain.Attendance;

public sealed class BlockShiftSchedule : VersionedEntity
{
    private BlockShiftSchedule() { }

    public BlockShiftSchedule(Guid id, Guid organizationNodeId, DateOnly effectiveFrom, DateOnly? effectiveTo, string? reason, DateTimeOffset now)
    {
        if (effectiveTo is not null && effectiveTo < effectiveFrom)
            throw new DomainRuleException("INVALID_SCHEDULE_RANGE", "Khoảng hiệu lực lịch không hợp lệ.");
        Id = id;
        OrganizationNodeId = organizationNodeId;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Status = ShiftScheduleStatus.Active;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        CreatedAtUtc = UpdatedAtUtc = now;
    }

    public Guid OrganizationNodeId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public ShiftScheduleStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public bool IsEffectiveOn(DateOnly date) =>
        EffectiveFrom <= date && (EffectiveTo is null || EffectiveTo >= date);

    public void CloseAt(DateOnly effectiveTo, DateTimeOffset now)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainRuleException("INVALID_SCHEDULE_RANGE", "Ngày kết thúc lịch không hợp lệ.");
        EffectiveTo = effectiveTo;
        Status = ShiftScheduleStatus.Inactive;
        UpdatedAtUtc = now;
        Touch();
    }

    public void Inactivate(DateOnly effectiveTo, string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do ngừng lịch.");
        CloseAt(effectiveTo, now);
        Reason = reason.Trim();
    }

    public void Reactivate(DateOnly effectiveFrom, string reason, DateTimeOffset now)
    {
        if (Status == ShiftScheduleStatus.Active)
            throw new DomainRuleException("SCHEDULE_ALREADY_ACTIVE", "Lịch đang được áp dụng.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do kích hoạt lại lịch.");
        EffectiveFrom = effectiveFrom;
        EffectiveTo = null;
        Status = ShiftScheduleStatus.Active;
        Reason = reason.Trim();
        UpdatedAtUtc = now;
        Touch();
    }
}

public sealed class BlockShiftScheduleDay : VersionedEntity
{
    private BlockShiftScheduleDay() { }

    public BlockShiftScheduleDay(Guid id, Guid scheduleId, int dayOfWeek, ShiftScheduleDayType dayType, Guid? shiftVersionId)
    {
        if (dayOfWeek is < 1 or > 7)
            throw new DomainRuleException("INVALID_DAY_OF_WEEK", "Thứ trong tuần phải từ 1 đến 7.");
        if (dayType == ShiftScheduleDayType.WorkDay && shiftVersionId is null)
            throw new DomainRuleException("SHIFT_VERSION_REQUIRED", "Ngày làm việc phải chọn Shift Version.");
        if (dayType == ShiftScheduleDayType.DayOff && shiftVersionId is not null)
            throw new DomainRuleException("DAY_OFF_SHIFT_FORBIDDEN", "Ngày nghỉ không được gắn Shift Version.");
        Id = id;
        BlockShiftScheduleId = scheduleId;
        DayOfWeek = dayOfWeek;
        DayType = dayType;
        ShiftVersionId = shiftVersionId;
    }

    public Guid BlockShiftScheduleId { get; private set; }
    public int DayOfWeek { get; private set; }
    public ShiftScheduleDayType DayType { get; private set; }
    public Guid? ShiftVersionId { get; private set; }
}
