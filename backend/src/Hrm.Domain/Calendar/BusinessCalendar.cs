using Hrm.Domain.Common;

namespace Hrm.Domain.Calendar;

public enum CalendarVersionStatus { Draft, Validated, Published, Superseded, Archived }
public enum CalendarDayType { WorkingDay, WeeklyRestDay, PublicHoliday, CompanyHoliday, MakeupWorkingDay }
public enum CalendarDaySource { Manual, ApprovedImport, SystemBaseline }

public sealed class BusinessCalendar : VersionedEntity
{
    private BusinessCalendar() { }
    public BusinessCalendar(Guid id, string code, string name, DateTimeOffset now, string actor)
    { Id = id; Code = Required(code, 50); Name = Required(name, 200); TimeZoneId = "Asia/Ho_Chi_Minh"; CreatedAt = now; CreatedBy = actor; UpdatedAt = now; UpdatedBy = actor; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string TimeZoneId { get; private set; } = "Asia/Ho_Chi_Minh";
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    public void Rename(string name, string actor, DateTimeOffset now) { Name = Required(name, 200); UpdatedBy = actor; UpdatedAt = now; IncrementVersion(); }
    private static string Required(string value, int max) => string.IsNullOrWhiteSpace(value) || value.Trim().Length > max ? throw new DomainRuleException("INVALID_FIELD", "Giá trị lịch không hợp lệ.") : value.Trim();
}

public sealed class BusinessCalendarVersion : VersionedEntity
{
    private BusinessCalendarVersion() { }
    public BusinessCalendarVersion(Guid id, Guid calendarId, short year, int number, string name, string reason, string actor, DateTimeOffset now, Guid? previous = null)
    { Id=id; BusinessCalendarId=calendarId; Year=year; VersionNumber=number; Name=string.IsNullOrWhiteSpace(name)?$"Lịch {year}":name.Trim(); Status=CalendarVersionStatus.Draft; PreviousVersionId=previous; DefaultWorkingWeekJson="{\"schemaVersion\":1,\"monday\":true,\"tuesday\":true,\"wednesday\":true,\"thursday\":true,\"friday\":true,\"saturday\":false,\"sunday\":false}"; Reason=Required(reason); CreatedAt=now; CreatedBy=actor; UpdatedAt=now; UpdatedBy=actor; }
    public Guid BusinessCalendarId { get; private set; }
    public short Year { get; private set; }
    public int VersionNumber { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public CalendarVersionStatus Status { get; private set; }
    public Guid? PreviousVersionId { get; private set; }
    public string DefaultWorkingWeekJson { get; private set; } = string.Empty;
    public string? Checksum { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? PublishedBy { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    public void Validate(string checksum, string actor, DateTimeOffset now) { EnsureDraft(); Checksum=checksum; Status=CalendarVersionStatus.Validated; UpdatedBy=actor; UpdatedAt=now; IncrementVersion(); }
    public void Publish(string checksum, string actor, DateTimeOffset now) { if(Status != CalendarVersionStatus.Validated) throw new DomainRuleException("CALENDAR_VERSION_NOT_VALIDATED","Phải kiểm tra Draft trước khi ban hành lịch."); Checksum=checksum; Status=CalendarVersionStatus.Published; PublishedBy=actor; PublishedAt=now; UpdatedBy=actor; UpdatedAt=now; IncrementVersion(); }
    public void Supersede(string actor, DateTimeOffset now) { if(Status != CalendarVersionStatus.Published) throw new DomainRuleException("CALENDAR_VERSION_INVALID","Version không ở trạng thái Published."); Status=CalendarVersionStatus.Superseded; UpdatedBy=actor; UpdatedAt=now; IncrementVersion(); }
    private void EnsureDraft() { if(Status != CalendarVersionStatus.Draft) throw new DomainRuleException("CALENDAR_VERSION_IMMUTABLE","Chỉ Draft mới được sửa."); }
    private static string Required(string value) => string.IsNullOrWhiteSpace(value) || value.Trim().Length > 500 ? throw new DomainRuleException("INVALID_REASON","Lý do không hợp lệ.") : value.Trim();
}

public sealed class CalendarDayOverride : VersionedEntity
{
    private CalendarDayOverride() { }
    public CalendarDayOverride(Guid id, Guid versionId, DateOnly date, CalendarDayType type, string name, bool paid, DateOnly? makeup, string actor, DateTimeOffset now, string? description = null)
    { Id=id; CalendarVersionId=versionId; BusinessDate=date; DayType=type; Name=string.IsNullOrWhiteSpace(name)?type.ToString():name.Trim(); Description=description?.Trim(); IsPaidDayOff=paid; MakeupForDate=makeup; Source=CalendarDaySource.Manual; CreatedAt=now; CreatedBy=actor; }
    public Guid CalendarVersionId { get; private set; }
    public DateOnly BusinessDate { get; private set; }
    public CalendarDayType DayType { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsPaidDayOff { get; private set; }
    public DateOnly? MakeupForDate { get; private set; }
    public CalendarDaySource Source { get; private set; }
    public bool IsRemoved { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public void Update(CalendarDayType type, string name, bool paid, DateOnly? makeup, string? description)
    { DayType=type; Name=string.IsNullOrWhiteSpace(name)?type.ToString():name.Trim(); IsPaidDayOff=paid; MakeupForDate=makeup; Description=description?.Trim(); IncrementVersion(); }
    public void Remove() { IsRemoved=true; IncrementVersion(); }
}
