using Hrm.Domain.Common;

namespace Hrm.Domain.Payroll;

public static class CompensationLifecycle { public const string Draft="Draft"; public const string Validated="Validated"; public const string Active="Active"; public const string Superseded="Superseded"; public const string Cancelled="Cancelled"; }

public sealed class CompensationProfile : VersionedEntity
{
    private CompensationProfile() { }
    public CompensationProfile(Guid id, Guid employeeId, DateTimeOffset now, string actor) { Id=id; EmployeeId=employeeId; CreatedAtUtc=now;CreatedBy=actor;UpdatedAtUtc=now;UpdatedBy=actor; }
    public Guid EmployeeId { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; } public string CreatedBy { get; private set; }=string.Empty; public DateTimeOffset UpdatedAtUtc { get; private set; } public string UpdatedBy { get; private set; }=string.Empty;
    public void TouchAudit(DateTimeOffset now,string actor){UpdatedAtUtc=now;UpdatedBy=actor;Touch();}
}

public sealed class CompensationProfileVersion : VersionedEntity
{
    private CompensationProfileVersion() { }
    public CompensationProfileVersion(Guid id,Guid profileId,Guid employeeId,int number,DateOnly from,DateOnly? to,decimal baseSalary,decimal fraction,string reason,DateTimeOffset now,string actor){if(to is not null&&to<from)throw new DomainRuleException("COMPENSATION_DATE_RANGE_INVALID","Ngày hiệu lực không hợp lệ.");if(baseSalary<0||fraction<=0||fraction>1)throw new DomainRuleException("COMPENSATION_AMOUNT_INVALID","Mức lương hoặc tỷ lệ làm việc không hợp lệ.");Id=id;CompensationProfileId=profileId;EmployeeId=employeeId;VersionNumber=number;EffectiveFrom=from;EffectiveTo=to;BaseSalaryAmount=baseSalary;EmploymentFraction=fraction;CurrencyCode="VND";PayFrequency="Monthly";ChangeReason=Required(reason);LifecycleStatus=CompensationLifecycle.Draft;CreatedAtUtc=now;CreatedBy=actor;UpdatedAtUtc=now;UpdatedBy=actor;}
    public Guid CompensationProfileId{get;private set;} public Guid EmployeeId{get;private set;} public int VersionNumber{get;private set;} public DateOnly EffectiveFrom{get;private set;} public DateOnly? EffectiveTo{get;private set;} public decimal BaseSalaryAmount{get;private set;} public string CurrencyCode{get;private set;}=string.Empty; public string PayFrequency{get;private set;}=string.Empty; public decimal EmploymentFraction{get;private set;} public string LifecycleStatus{get;private set;}=CompensationLifecycle.Draft; public string ChangeReason{get;private set;}=string.Empty; public string? Checksum{get;private set;} public DateTimeOffset CreatedAtUtc{get;private set;} public string CreatedBy{get;private set;}=string.Empty; public DateTimeOffset UpdatedAtUtc{get;private set;} public string UpdatedBy{get;private set;}=string.Empty;
    public void Validate(string checksum,DateTimeOffset now,string actor){Ensure(CompensationLifecycle.Draft);Checksum=checksum;LifecycleStatus=CompensationLifecycle.Validated;Audit(now,actor);} public void Activate(DateTimeOffset now,string actor){Ensure(CompensationLifecycle.Validated);LifecycleStatus=CompensationLifecycle.Active;Audit(now,actor);} public void Supersede(DateTimeOffset now,string actor){Ensure(CompensationLifecycle.Active);LifecycleStatus=CompensationLifecycle.Superseded;Audit(now,actor);} public void Cancel(string reason,DateTimeOffset now,string actor){if(LifecycleStatus!=CompensationLifecycle.Draft)throw new DomainRuleException("COMPENSATION_VERSION_IMMUTABLE","Chỉ Draft được hủy.");ChangeReason=Required(reason);LifecycleStatus=CompensationLifecycle.Cancelled;Audit(now,actor);} private void Ensure(string s){if(LifecycleStatus!=s)throw new DomainRuleException("COMPENSATION_LIFECYCLE_INVALID",$"Hồ sơ lương phải ở trạng thái {s}.");}private void Audit(DateTimeOffset n,string a){UpdatedAtUtc=n;UpdatedBy=a;Touch();}private static string Required(string v)=>string.IsNullOrWhiteSpace(v)||v.Trim().Length>500?throw new DomainRuleException("INVALID_REASON","Lý do không hợp lệ."):v.Trim();
}

public sealed class RecurringCompensationItem : Entity
{
    private RecurringCompensationItem() { }
    public RecurringCompensationItem(Guid id,Guid versionId,string code,string name,string valueType,decimal value,string unit){if(value<0)throw new DomainRuleException("COMPENSATION_AMOUNT_INVALID","Khoản định kỳ không được âm.");Id=id;CompensationProfileVersionId=versionId;ComponentCode=Required(code,64).ToUpperInvariant();DisplayName=Required(name,160);ValueType=Required(valueType,24);Value=value;Unit=Required(unit,24);}
    public Guid CompensationProfileVersionId{get;private set;} public string ComponentCode{get;private set;}=string.Empty; public string DisplayName{get;private set;}=string.Empty; public string ValueType{get;private set;}=string.Empty; public decimal Value{get;private set;} public string Unit{get;private set;}=string.Empty; private static string Required(string v,int max)=>string.IsNullOrWhiteSpace(v)||v.Trim().Length>max?throw new DomainRuleException("COMPENSATION_COMPONENT_INVALID","Khoản định kỳ không hợp lệ."):v.Trim();
}
