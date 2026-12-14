using Hrm.Domain.Common;

namespace Hrm.Domain.Payroll;

public static class FormulaLifecycle
{
    public const string Draft = "Draft";
    public const string Validated = "Validated";
    public const string Approved = "Approved";
    public const string Active = "Active";
    public const string Inactive = "Inactive";
    public const string Expired = "Expired";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
}

public sealed class PayrollComponentDefinition : VersionedEntity
{
    private PayrollComponentDefinition() { }
    public PayrollComponentDefinition(Guid id, string code, string name, string category, string outputUnit, int displayOrder, DateTimeOffset now, string actor)
    { Id=id; Code=Required(code,64).ToUpperInvariant(); Name=Required(name,160); Category=Required(category,24); OutputUnit=Required(outputUnit,24); DisplayOrder=displayOrder; LifecycleStatus=FormulaLifecycle.Draft; CreatedAtUtc=now; CreatedBy=actor; UpdatedAtUtc=now; UpdatedBy=actor; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string OutputUnit { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }
    public bool PayslipVisible { get; private set; } = true;
    public string LifecycleStatus { get; private set; } = FormulaLifecycle.Draft;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    public void Activate(DateTimeOffset now,string actor) { LifecycleStatus=FormulaLifecycle.Active; UpdatedAtUtc=now; UpdatedBy=actor; Touch(); }
    private static string Required(string value,int max) => string.IsNullOrWhiteSpace(value)||value.Trim().Length>max ? throw new DomainRuleException("FORMULA_COMPONENT_INVALID","Thông tin component không hợp lệ.") : value.Trim();
}

public sealed class FormulaDefinition : VersionedEntity
{
    private FormulaDefinition() { }
    public FormulaDefinition(Guid id, string code, string name, Guid componentId, string ruleKey, DateTimeOffset now, string actor)
    { Id=id; Code=Required(code,64).ToUpperInvariant(); Name=Required(name,160); PayrollComponentDefinitionId=componentId; RuleKey=string.IsNullOrWhiteSpace(ruleKey)?"DEFAULT":Required(ruleKey,64).ToUpperInvariant(); CreatedAtUtc=now; CreatedBy=actor; UpdatedAtUtc=now; UpdatedBy=actor; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid PayrollComponentDefinitionId { get; private set; }
    public string RuleKey { get; private set; } = "DEFAULT";
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    private static string Required(string value,int max) => string.IsNullOrWhiteSpace(value)||value.Trim().Length>max ? throw new DomainRuleException("INVALID_FIELD","Thông tin công thức không hợp lệ.") : value.Trim();
}

public sealed class FormulaVersion : VersionedEntity
{
    private FormulaVersion() { }
    public FormulaVersion(Guid id, Guid formulaId, int versionNumber, Guid? policyVersionId, DateOnly effectiveFrom, DateOnly? effectiveTo, string templateCode, string expressionTreeJson, string outputUnit, string negativePolicy, int operationBudget, string reason, DateTimeOffset now, string actor)
    { if(effectiveTo is not null&&effectiveTo<effectiveFrom) throw new DomainRuleException("FORMULA_DATE_RANGE_INVALID","Ngày hiệu lực không hợp lệ."); Id=id; FormulaDefinitionId=formulaId; PolicyVersionId=policyVersionId; VersionNumber=versionNumber; EffectiveFrom=effectiveFrom; EffectiveTo=effectiveTo; TemplateCode=Required(templateCode,64).ToUpperInvariant(); ExpressionTreeJson=Required(expressionTreeJson,8000); OutputUnit=Required(outputUnit,24); NegativePolicy=Required(negativePolicy,24); OperationBudget=operationBudget is <1 or >100 ? throw new DomainRuleException("FORMULA_BUDGET_EXCEEDED","Operation budget phải từ 1 đến 100.") : operationBudget; ChangeReason=Required(reason,500); LifecycleStatus=FormulaLifecycle.Draft; CreatedAtUtc=now; CreatedBy=actor; UpdatedAtUtc=now; UpdatedBy=actor; }
    public Guid FormulaDefinitionId { get; private set; }
    public Guid? PolicyVersionId { get; private set; }
    public int VersionNumber { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public string TemplateCode { get; private set; } = string.Empty;
    public string ExpressionTreeJson { get; private set; } = string.Empty;
    public string OutputUnit { get; private set; } = string.Empty;
    public string NegativePolicy { get; private set; } = string.Empty;
    public int OperationBudget { get; private set; }
    public string LifecycleStatus { get; private set; } = FormulaLifecycle.Draft;
    public string ChangeReason { get; private set; } = string.Empty;
    public string? TreeChecksum { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    public void UpdateDraft(string templateCode,string expressionTreeJson,DateOnly from,DateOnly? to,string negativePolicy,int budget,string reason,DateTimeOffset now,string actor) { Ensure(FormulaLifecycle.Draft); if(to is not null&&to<from) throw new DomainRuleException("FORMULA_DATE_RANGE_INVALID","Ngày hiệu lực không hợp lệ."); TemplateCode=Required(templateCode,64).ToUpperInvariant(); ExpressionTreeJson=Required(expressionTreeJson,8000); EffectiveFrom=from; EffectiveTo=to; NegativePolicy=Required(negativePolicy,24); OperationBudget=budget is <1 or >100 ? throw new DomainRuleException("FORMULA_BUDGET_EXCEEDED","Operation budget phải từ 1 đến 100.") : budget; ChangeReason=Required(reason,500); UpdateAudit(now,actor); }
    public void Validate(string checksum,DateTimeOffset now,string actor) { Ensure(FormulaLifecycle.Draft); TreeChecksum=Required(checksum,128); LifecycleStatus=FormulaLifecycle.Validated; UpdateAudit(now,actor); }
    public void Approve(DateTimeOffset now,string actor) { Ensure(FormulaLifecycle.Validated); LifecycleStatus=FormulaLifecycle.Approved; UpdateAudit(now,actor); }
    public void Activate(DateOnly date,DateTimeOffset now,string actor) { Ensure(FormulaLifecycle.Approved); if(EffectiveFrom>date) throw new DomainRuleException("FORMULA_NOT_READY","Chưa đến ngày hiệu lực."); LifecycleStatus=FormulaLifecycle.Active; UpdateAudit(now,actor); }
    public void Inactivate(string reason,DateTimeOffset now,string actor) { Ensure(FormulaLifecycle.Active); LifecycleStatus=FormulaLifecycle.Inactive; ChangeReason=Required(reason,500); UpdateAudit(now,actor); }
    public void Cancel(string reason,DateTimeOffset now,string actor) { if(LifecycleStatus is FormulaLifecycle.Active or FormulaLifecycle.Inactive) throw new DomainRuleException("FORMULA_VERSION_IMMUTABLE","Không thể hủy version đã áp dụng."); LifecycleStatus=FormulaLifecycle.Cancelled; ChangeReason=Required(reason,500); UpdateAudit(now,actor); }
    private void Ensure(string status) { if(LifecycleStatus!=status) throw new DomainRuleException("FORMULA_LIFECYCLE_INVALID",$"Công thức phải ở trạng thái {status}."); }
    private void UpdateAudit(DateTimeOffset now,string actor) { UpdatedAtUtc=now; UpdatedBy=actor; Touch(); }
    private static string Required(string value,int max) => string.IsNullOrWhiteSpace(value)||value.Trim().Length>max ? throw new DomainRuleException("INVALID_FIELD","Thông tin version công thức không hợp lệ.") : value.Trim();
}

public sealed class FormulaVariableBinding : Entity
{
    private FormulaVariableBinding() { }
    public FormulaVariableBinding(Guid id,Guid formulaVersionId,string variableCode,string sourceType,string unit,bool required,string? defaultValueJson=null)
    { Id=id; FormulaVersionId=formulaVersionId; VariableCode=Required(variableCode,80).ToUpperInvariant(); SourceType=Required(sourceType,40); Unit=Required(unit,24); IsRequired=required; DefaultValueJson=defaultValueJson; }
    public Guid FormulaVersionId { get; private set; }
    public string VariableCode { get; private set; } = string.Empty;
    public string SourceType { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public bool IsRequired { get; private set; }
    public string? DefaultValueJson { get; private set; }
    private static string Required(string value,int max) => string.IsNullOrWhiteSpace(value)||value.Trim().Length>max ? throw new DomainRuleException("FORMULA_VARIABLE_UNKNOWN","Biến công thức không hợp lệ.") : value.Trim();
}
