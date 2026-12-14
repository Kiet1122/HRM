using System.Security.Cryptography;
using System.Text;
using Hrm.Application.Access;
using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Calendar;
using Hrm.Domain.History;

namespace Hrm.Application.Calendar;

public sealed record CreateCalendarVersionCommand(short Year, string Name, string Reason);
public sealed record CalendarActionCommand(string Reason);
public sealed record CalendarDayCommand(CalendarDayType DayType, string Name, bool IsPaidDayOff, DateOnly? MakeupForDate, string? Description);
public sealed record CalendarImpactCommand(short TargetYear);

public sealed class CalendarUseCases(IHrmDbContext db, MutationSupport mutations, ICurrentAccessContext current)
{
    public object List(short year)
    {
        var context=current.GetRequired(); var query=db.BusinessCalendarVersions.Where(x=>x.Year==year);
        if(!context.Permissions.Contains(CanonicalPermissions.CalendarCreate)) query=query.Where(x=>x.Status==CalendarVersionStatus.Published);
        return query.OrderByDescending(x=>x.VersionNumber).Select(ToResult).ToList();
    }
    public object Get(Guid id)
    {
        var version=db.BusinessCalendarVersions.SingleOrDefault(x=>x.Id==id) ?? throw new UseCaseException(FailureKind.Unavailable,"CALENDAR_VERSION_NOT_FOUND","Không tìm thấy version lịch.");
        return ToDetailResult(version);
    }
    public async Task<object> CreateAsync(CreateCalendarVersionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        if(command.Year is < 2000 or > 2100) throw new UseCaseException(FailureKind.Validation,"CALENDAR_YEAR_OUT_OF_RANGE","Năm không hợp lệ.");
        var replay=mutations.FindReplay("calendar.create_version",envelope); if(replay?.ResponseReference is Guid rid) return Get(rid);
        var context=current.GetRequired(); var calendar=db.BusinessCalendars.SingleOrDefault();
        if(calendar is null){calendar=new BusinessCalendar(Guid.NewGuid(),"COMPANY", "Lịch doanh nghiệp",DateTimeOffset.UtcNow,context.Actor.ToString()); db.Add(calendar);}
        var previous=db.BusinessCalendarVersions.Where(x=>x.BusinessCalendarId==calendar.Id&&x.Year==command.Year).OrderByDescending(x=>x.VersionNumber).FirstOrDefault();
        var version=new BusinessCalendarVersion(Guid.NewGuid(),calendar.Id,command.Year,(previous?.VersionNumber??0)+1,command.Name,command.Reason,context.Actor.ToString(),DateTimeOffset.UtcNow,previous?.Id); db.Add(version);
        mutations.RecordCommit("calendar.create_version","CAP-REQ-008",nameof(BusinessCalendarVersion),version.Id,version.Version,"CalendarVersionCreated",envelope,[$"calendar-version:{version.Id}"],command.Reason); await db.SaveChangesAsync(ct); return ToResult(version);
    }
    public async Task<object> ValidateAsync(Guid id, CommandEnvelope envelope, CancellationToken ct)
    {
        var v=await Find(id,ct); if(v.Status!=CalendarVersionStatus.Draft) throw new UseCaseException(FailureKind.Conflict,"CALENDAR_VERSION_IMMUTABLE","Chỉ Draft mới được validate.");
        var checksum=Checksum(v); var context=current.GetRequired(); v.Validate(checksum,context.Actor.ToString(),DateTimeOffset.UtcNow); await db.SaveChangesAsync(ct); return ToResult(v);
    }
    public async Task<object> PublishAsync(Guid id, CalendarActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay=mutations.FindReplay("calendar.publish",envelope); if(replay?.ResponseReference is Guid rid) return Get(rid);
        var v=await Find(id,ct); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),v.Version);
        var context=current.GetRequired(); var existing=db.BusinessCalendarVersions.Where(x=>x.BusinessCalendarId==v.BusinessCalendarId&&x.Year==v.Year&&x.Status==CalendarVersionStatus.Published).ToList(); foreach(var old in existing) old.Supersede(context.Actor.ToString(),DateTimeOffset.UtcNow);
        v.Publish(Checksum(v),context.Actor.ToString(),DateTimeOffset.UtcNow); mutations.RecordCommit("calendar.publish","CAP-REQ-008",nameof(BusinessCalendarVersion),v.Id,v.Version,"CalendarPublished",envelope,[$"calendar-version:{v.Id}"],command.Reason); await db.SaveChangesAsync(ct); return ToResult(v);
    }
    public async Task<object> UpsertDayAsync(Guid id, DateOnly date, CalendarDayCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var version=await Find(id,ct); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),version.Version);
        if(version.Status!=CalendarVersionStatus.Draft) throw new UseCaseException(FailureKind.Conflict,"CALENDAR_VERSION_IMMUTABLE","Chỉ Draft mới được sửa ngày.");
        if(date.Year!=version.Year) throw new UseCaseException(FailureKind.Validation,"CALENDAR_DATE_OUTSIDE_YEAR","Ngày không thuộc năm của version.");
        if(command.DayType==CalendarDayType.MakeupWorkingDay && command.MakeupForDate is null) throw new UseCaseException(FailureKind.Validation,"CALENDAR_MAKEUP_DATE_REQUIRED","Ngày làm bù phải tham chiếu ngày nghỉ.");
        var day=db.CalendarDayOverrides.SingleOrDefault(x=>x.CalendarVersionId==id&&x.BusinessDate==date&&!x.IsRemoved); var context=current.GetRequired();
        if(day is null){day=new CalendarDayOverride(Guid.NewGuid(),id,date,command.DayType,command.Name,command.IsPaidDayOff,command.MakeupForDate,context.Actor.ToString(),DateTimeOffset.UtcNow,command.Description); db.Add(day);} else day.Update(command.DayType,command.Name,command.IsPaidDayOff,command.MakeupForDate,command.Description);
        version.IncrementVersion(); mutations.RecordCommit("calendar.update_day","CAP-REQ-008",nameof(BusinessCalendarVersion),version.Id,version.Version,"CalendarDayUpdated",envelope,[$"calendar-version:{id}", $"calendar-day:{day.Id}"],command.Name); await db.SaveChangesAsync(ct); return ToResult(version);
    }
    public async Task<object> RemoveDayAsync(Guid id, DateOnly date, CalendarActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var version=await Find(id,ct); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),version.Version); if(version.Status!=CalendarVersionStatus.Draft) throw new UseCaseException(FailureKind.Conflict,"CALENDAR_VERSION_IMMUTABLE","Chỉ Draft mới được xóa ngày.");
        var day=db.CalendarDayOverrides.SingleOrDefault(x=>x.CalendarVersionId==id&&x.BusinessDate==date&&!x.IsRemoved) ?? throw new UseCaseException(FailureKind.Unavailable,"CALENDAR_DAY_NOT_FOUND","Không tìm thấy ngày override."); day.Remove(); version.IncrementVersion(); mutations.RecordCommit("calendar.remove_day","CAP-REQ-008",nameof(BusinessCalendarVersion),id,version.Version,"CalendarDayRemoved",envelope,[$"calendar-version:{id}", $"calendar-day:{day.Id}"],command.Reason); await db.SaveChangesAsync(ct); return ToResult(version);
    }
    public async Task<object> CreateRevisionAsync(Guid id, CalendarActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var previous=await Find(id,ct); if(previous.Status!=CalendarVersionStatus.Published) throw new UseCaseException(FailureKind.Conflict,"CALENDAR_VERSION_INVALID","Chỉ Published mới tạo revision."); var context=current.GetRequired(); var nextNumber=db.BusinessCalendarVersions.Where(x=>x.BusinessCalendarId==previous.BusinessCalendarId&&x.Year==previous.Year).Select(x=>(int?)x.VersionNumber).Max()??0;
        var revision=new BusinessCalendarVersion(Guid.NewGuid(),previous.BusinessCalendarId,previous.Year,nextNumber+1,previous.Name,command.Reason,context.Actor.ToString(),DateTimeOffset.UtcNow,previous.Id); db.Add(revision); foreach(var old in db.CalendarDayOverrides.Where(x=>x.CalendarVersionId==id&&!x.IsRemoved).ToList()) db.Add(new CalendarDayOverride(Guid.NewGuid(),revision.Id,old.BusinessDate,old.DayType,old.Name,old.IsPaidDayOff,old.MakeupForDate,context.Actor.ToString(),DateTimeOffset.UtcNow,old.Description)); mutations.RecordCommit("calendar.create_revision","CAP-REQ-008",nameof(BusinessCalendarVersion),revision.Id,revision.Version,"CalendarRevisionCreated",envelope,[$"calendar-version:{revision.Id}", $"calendar-previous:{id}"],command.Reason); await db.SaveChangesAsync(ct); return ToResult(revision);
    }
    public object Preview(Guid id, CalendarImpactCommand command)
    {
        var version=db.BusinessCalendarVersions.SingleOrDefault(x=>x.Id==id) ?? throw new UseCaseException(FailureKind.Unavailable,"CALENDAR_VERSION_NOT_FOUND","Không tìm thấy version lịch."); var days=db.CalendarDayOverrides.Where(x=>x.CalendarVersionId==id&&!x.IsRemoved).ToList(); return new { versionId=id, targetYear=command.TargetYear, overrideCount=days.Count, byDayType=days.GroupBy(x=>x.DayType).ToDictionary(x=>x.Key.ToString(),x=>x.Count()), warning=version.Status==CalendarVersionStatus.Published?"Published không tự tính lại Attendance Closed hoặc Payroll Finalized.":null };
    }
    public object Audit(DateTimeOffset? from, DateTimeOffset? to)
    { var query=db.ActivityHistory.Where(x=>x.AggregateType==nameof(BusinessCalendarVersion)); if(from is not null) query=query.Where(x=>x.OccurredAtUtc>=from); if(to is not null) query=query.Where(x=>x.OccurredAtUtc<=to); return new { items=query.OrderByDescending(x=>x.OccurredAtUtc).Take(200).ToList() }; }
    public async Task<object> Resolve(DateOnly date, Guid? versionId, CancellationToken ct)
    {
        var v=versionId is Guid requested?Find(requested,ct).GetAwaiter().GetResult():db.BusinessCalendarVersions.Where(x=>x.Year==date.Year&&x.Status==CalendarVersionStatus.Published).SingleOrDefault() ?? throw new UseCaseException(FailureKind.Unavailable,"CALENDAR_NOT_PUBLISHED","Năm chưa có lịch Published.");
        var day=db.CalendarDayOverrides.SingleOrDefault(x=>x.CalendarVersionId==v.Id&&x.BusinessDate==date&&!x.IsRemoved); var type=day?.DayType ?? (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday?CalendarDayType.WeeklyRestDay:CalendarDayType.WorkingDay); return new { versionId=v.Id, year=v.Year, date, dayType=type, isPaidDayOff=day?.IsPaidDayOff??false, source=day is null?"DefaultWorkingWeek":"Override" };
    }
    public Task<object> History(Guid id,CancellationToken ct)=>Task.FromResult<object>(new{items=db.ActivityHistory.Where(x=>x.AggregateId==id).OrderByDescending(x=>x.OccurredAtUtc).ToList()});
    private Task<BusinessCalendarVersion> Find(Guid id,CancellationToken ct)=>Task.FromResult(db.BusinessCalendarVersions.SingleOrDefault(x=>x.Id==id)??throw new UseCaseException(FailureKind.Unavailable,"CALENDAR_VERSION_NOT_FOUND","Không tìm thấy version lịch."));
    private static string Checksum(BusinessCalendarVersion v)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{v.BusinessCalendarId}|{v.Year}|{v.VersionNumber}|{v.DefaultWorkingWeekJson}")));
    private static object ToResult(BusinessCalendarVersion v)=>new{id=v.Id,calendarId=v.BusinessCalendarId,year=v.Year,versionNumber=v.VersionNumber,status=v.Status,name=v.Name,previousVersionId=v.PreviousVersionId,checksum=v.Checksum,version=v.Version};
    private object ToDetailResult(BusinessCalendarVersion v)=>new
    {
        id=v.Id, calendarId=v.BusinessCalendarId, year=v.Year, versionNumber=v.VersionNumber,
        status=v.Status, name=v.Name, previousVersionId=v.PreviousVersionId, checksum=v.Checksum,
        version=v.Version, defaultWorkingWeekJson=v.DefaultWorkingWeekJson,
        days=db.CalendarDayOverrides.Where(x=>x.CalendarVersionId==v.Id&&!x.IsRemoved).OrderBy(x=>x.BusinessDate).Select(x=>new
        {
            id=x.Id, date=x.BusinessDate, dayType=x.DayType, name=x.Name, description=x.Description,
            isPaidDayOff=x.IsPaidDayOff, makeupForDate=x.MakeupForDate, source=x.Source, version=x.Version
        }).ToList()
    };
}
