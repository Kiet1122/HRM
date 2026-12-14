using Hrm.Domain.Common;

namespace Hrm.Domain.Attendance;

public enum WorkShiftStatus { Active, Inactive }
public enum ShiftVersionStatus { Active, Inactive }
public enum ShiftScheduleStatus { Active, Inactive }
public enum ShiftScheduleDayType { WorkDay, DayOff }

public sealed class WorkShift : VersionedEntity
{
    private WorkShift() { }

    public WorkShift(Guid id, string code, string name, DateTimeOffset now)
    {
        Id = id;
        Code = RequiredCode(code);
        Name = RequiredName(name);
        Status = WorkShiftStatus.Active;
        CreatedAtUtc = UpdatedAtUtc = now;
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public WorkShiftStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Inactivate(DateTimeOffset now)
    {
        if (Status != WorkShiftStatus.Active)
            throw new DomainRuleException("SHIFT_ALREADY_INACTIVE", "Ca đã ngừng áp dụng.");
        Status = WorkShiftStatus.Inactive;
        UpdatedAtUtc = now;
        Touch();
    }

    public void Reactivate(DateTimeOffset now)
    {
        if (Status != WorkShiftStatus.Inactive)
            throw new DomainRuleException("SHIFT_ALREADY_ACTIVE", "Ca đang được áp dụng.");
        Status = WorkShiftStatus.Active;
        UpdatedAtUtc = now;
        Touch();
    }

    private static string RequiredCode(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > 40
            ? throw new DomainRuleException("INVALID_SHIFT_CODE", "Mã ca không hợp lệ.")
            : value.Trim().ToUpperInvariant();

    private static string RequiredName(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > 160
            ? throw new DomainRuleException("INVALID_SHIFT_NAME", "Tên ca không hợp lệ.")
            : value.Trim();
}

public sealed class WorkShiftVersion : VersionedEntity
{
    private WorkShiftVersion() { }

    public WorkShiftVersion(
        Guid id,
        Guid workShiftId,
        int versionNumber,
        TimeOnly startLocalTime,
        TimeOnly endLocalTime,
        byte endDayOffset,
        TimeOnly? breakStartLocalTime,
        byte? breakStartDayOffset,
        TimeOnly? breakEndLocalTime,
        byte? breakEndDayOffset,
        decimal standardHours,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        string? changeReason,
        DateTimeOffset now)
    {
        Validate(versionNumber, startLocalTime, endLocalTime, endDayOffset,
            breakStartLocalTime, breakStartDayOffset, breakEndLocalTime, breakEndDayOffset,
            standardHours, effectiveFrom, effectiveTo);
        Id = id;
        WorkShiftId = workShiftId;
        VersionNumber = versionNumber;
        StartLocalTime = startLocalTime;
        EndLocalTime = endLocalTime;
        EndDayOffset = endDayOffset;
        BreakStartLocalTime = breakStartLocalTime;
        BreakStartDayOffset = breakStartDayOffset;
        BreakEndLocalTime = breakEndLocalTime;
        BreakEndDayOffset = breakEndDayOffset;
        StandardHours = standardHours;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Status = ShiftVersionStatus.Active;
        ChangeReason = string.IsNullOrWhiteSpace(changeReason) ? null : changeReason.Trim();
        CreatedAtUtc = UpdatedAtUtc = now;
    }

    public Guid WorkShiftId { get; private set; }
    public int VersionNumber { get; private set; }
    public TimeOnly StartLocalTime { get; private set; }
    public TimeOnly EndLocalTime { get; private set; }
    public byte EndDayOffset { get; private set; }
    public TimeOnly? BreakStartLocalTime { get; private set; }
    public byte? BreakStartDayOffset { get; private set; }
    public TimeOnly? BreakEndLocalTime { get; private set; }
    public byte? BreakEndDayOffset { get; private set; }
    public decimal StandardHours { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public ShiftVersionStatus Status { get; private set; }
    public string? ChangeReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public decimal DurationHours => (EndMinutes() - StartMinutes()) / 60m;
    public decimal BreakHours => BreakStartLocalTime is null ? 0m : (BreakEndMinutes() - BreakStartMinutes()) / 60m;

    public bool IsEffectiveOn(DateOnly date) =>
        EffectiveFrom <= date && (EffectiveTo is null || EffectiveTo >= date);

    public void CloseAt(DateOnly effectiveTo, DateTimeOffset now)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainRuleException("INVALID_SHIFT_VERSION_RANGE", "Ngày kết thúc version không hợp lệ.");
        EffectiveTo = effectiveTo;
        Status = ShiftVersionStatus.Inactive;
        UpdatedAtUtc = now;
        Touch();
    }

    public void Inactivate(DateTimeOffset now)
    {
        Status = ShiftVersionStatus.Inactive;
        UpdatedAtUtc = now;
        Touch();
    }

    private int StartMinutes() => StartLocalTime.Hour * 60 + StartLocalTime.Minute;
    private int EndMinutes() => EndLocalTime.Hour * 60 + EndLocalTime.Minute + EndDayOffset * 24 * 60;
    private int BreakStartMinutes() => BreakStartLocalTime!.Value.Hour * 60 + BreakStartLocalTime.Value.Minute + BreakStartDayOffset!.Value * 24 * 60;
    private int BreakEndMinutes() => BreakEndLocalTime!.Value.Hour * 60 + BreakEndLocalTime.Value.Minute + BreakEndDayOffset!.Value * 24 * 60;

    private static void Validate(
        int versionNumber,
        TimeOnly start,
        TimeOnly end,
        byte endDayOffset,
        TimeOnly? breakStart,
        byte? breakStartDayOffset,
        TimeOnly? breakEnd,
        byte? breakEndDayOffset,
        decimal standardHours,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo)
    {
        if (versionNumber < 1 || endDayOffset > 1)
            throw new DomainRuleException("INVALID_SHIFT_VERSION", "Version ca không hợp lệ.");
        if (effectiveTo is not null && effectiveTo < effectiveFrom)
            throw new DomainRuleException("INVALID_SHIFT_VERSION_RANGE", "Khoảng hiệu lực không hợp lệ.");
        var startMinutes = start.Hour * 60 + start.Minute;
        var endMinutes = end.Hour * 60 + end.Minute + endDayOffset * 24 * 60;
        var durationMinutes = endMinutes - startMinutes;
        if (durationMinutes <= 0 || durationMinutes > 16 * 60)
            throw new DomainRuleException("INVALID_SHIFT_DURATION", "Thời lượng ca phải lớn hơn 0 và không quá 16 giờ.");
        if (standardHours <= 0 || standardHours > durationMinutes / 60m)
            throw new DomainRuleException("INVALID_STANDARD_HOURS", "Giờ công chuẩn phải lớn hơn 0 và không vượt thời lượng ca.");

        var hasBreak = breakStart is not null || breakEnd is not null || breakStartDayOffset is not null || breakEndDayOffset is not null;
        if (!hasBreak) return;
        if (breakStart is null || breakEnd is null || breakStartDayOffset is null || breakEndDayOffset is null
            || breakStartDayOffset > 1 || breakEndDayOffset > 1)
            throw new DomainRuleException("INVALID_SHIFT_BREAK", "Khoảng nghỉ phải có đủ giờ và ngày offset.");
        var breakStartMinutes = breakStart.Value.Hour * 60 + breakStart.Value.Minute + breakStartDayOffset.Value * 24 * 60;
        var breakEndMinutes = breakEnd.Value.Hour * 60 + breakEnd.Value.Minute + breakEndDayOffset.Value * 24 * 60;
        if (breakStartMinutes < startMinutes || breakEndMinutes <= breakStartMinutes || breakEndMinutes > endMinutes)
            throw new DomainRuleException("INVALID_SHIFT_BREAK", "Khoảng nghỉ phải nằm hoàn toàn trong ca.");
    }
}
