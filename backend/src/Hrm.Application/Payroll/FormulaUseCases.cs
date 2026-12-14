using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Common;
using Hrm.Domain.Payroll;
using Hrm.Domain.Policy;

namespace Hrm.Application.Payroll;

public sealed class FormulaComponentCommand
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = "Earning";
    public string OutputUnit { get; init; } = "VND";
    public int DisplayOrder { get; init; }
}

public sealed class FormulaBindingCommand
{
    public string VariableCode { get; init; } = string.Empty;
    public bool IsRequired { get; init; } = true;
    public string? DefaultValueJson { get; init; }
}

public class FormulaDraftCommand
{
    public Guid? PolicyVersionId { get; init; }
    public string TemplateCode { get; init; } = string.Empty;
    public decimal ConstantValue { get; init; }
    public string? PrimaryVariableCode { get; init; }
    public string? SecondaryVariableCode { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public string NegativePolicy { get; init; } = "Error";
    public int OperationBudget { get; init; } = 20;
    public string ChangeReason { get; init; } = string.Empty;
    public IReadOnlyList<FormulaBindingCommand> Bindings { get; init; } = [];
}

public sealed class CreateFormulaCommand : FormulaDraftCommand
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ComponentCode { get; init; } = string.Empty;
    public string RuleKey { get; init; } = "DEFAULT";
}

public sealed class FormulaActionCommand { public string Reason { get; init; } = string.Empty; }
public sealed class FormulaSimulationCommand { public IReadOnlyDictionary<string, decimal> Inputs { get; init; } = new Dictionary<string, decimal>(); }

public sealed class FormulaUseCases(IHrmDbContext db, MutationSupport mutations, ICurrentAccessContext current)
{
    private static readonly IReadOnlyDictionary<string,(string Unit,string Source)> VariableCatalog = new Dictionary<string,(string,string)>(StringComparer.OrdinalIgnoreCase)
    {
        ["BASE_SALARY"]=("VND","Compensation"), ["PAYABLE_DAYS"]=("Day","Attendance"), ["STANDARD_WORKING_DAYS"]=("Day","Calendar"), ["PAID_LEAVE_DAYS"]=("Day","Leave"), ["UNPAID_LEAVE_DAYS"]=("Day","Leave"), ["OVERTIME_WEEKDAY_MINUTES"]=("Minute","Overtime"), ["POLICY_RATE"]=("Percent","PolicyOutput"), ["POLICY_AMOUNT"]=("VND","PolicyOutput"),
    };
    private static readonly HashSet<string> Templates = ["FIXED_AMOUNT", "MULTIPLY", "PRORATE_BY_DAYS"];

    public object VariableCatalogResult() => new { items = VariableCatalog.OrderBy(x=>x.Key).Select(x=>new { code=x.Key, unit=x.Value.Unit, sourceType=x.Value.Source, dataType="Decimal", isRequired=true }) };
    public object Components() => new { items=db.PayrollComponentDefinitions.OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Code).Select(ToComponent).ToList() };
    public object List() => new { items=db.FormulaDefinitions.OrderBy(x=>x.Code).Select(ToDefinition).ToList() };
    public object TotalFormula()
    {
        var activeEffects = (from version in db.PolicyVersions
                             join policy in db.Policies on version.PolicyId equals policy.Id
                             where version.LifecycleStatus == PolicyLifecycle.Active && version.PayrollEffectJson != null
                             select new { version, policy }).ToList();
        var earnings = new List<string> { "LƯƠNG CƠ BẢN" };
        var deductions = new List<string>();
        var effects = new List<object>();
        var invalidEffects = new List<object>();
        foreach (var item in activeEffects)
        {
            try
            {
                using var document = JsonDocument.Parse(item.version.PayrollEffectJson!);
                var root = document.RootElement;
                var outputCode = root.GetProperty("outputCode").GetString() ?? "OUTPUT";
                var displayName = root.GetProperty("displayName").GetString() ?? outputCode;
                var category = root.GetProperty("category").GetString() ?? "Earning";
                if (category.Equals("Deduction", StringComparison.OrdinalIgnoreCase)) deductions.Add(displayName);
                else if (category.Equals("Earning", StringComparison.OrdinalIgnoreCase)) earnings.Add(displayName);
                effects.Add(new
                {
                    policyVersionId = item.version.Id,
                    policyCode = item.policy.Code,
                    policyName = item.policy.Name,
                    outputCode,
                    displayName,
                    category,
                    mode = root.GetProperty("mode").GetString(),
                    baseVariableCode = root.GetProperty("baseVariableCode").GetString(),
                    branchCount = root.GetProperty("branches").GetArrayLength(),
                    effectiveFrom = item.version.EffectiveFrom,
                    effectiveTo = item.version.EffectiveTo
                });
            }
            catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                invalidEffects.Add(new { policyVersionId = item.version.Id, policyCode = item.policy.Code, message = "Cấu hình tác động Payroll không hợp lệ; cần kiểm tra lại chính sách." });
            }
        }
        var expression = $"TỔNG THU NHẬP = {string.Join(" + ", earnings)}";
        if (deductions.Count > 0) expression += $" - ({string.Join(" + ", deductions)})";
        return new
        {
            code = "PAYROLL_TOTAL",
            name = "Công thức tổng hợp thu nhập và khấu trừ",
            expression,
            engine = "Policy Condition Tree + Formula Catalog",
            readOnly = true,
            activePolicyCount = effects.Count,
            blockedPolicyCount = invalidEffects.Count,
            policies = effects,
            policyErrors = invalidEffects
        };
    }
    public object Get(Guid id) => ToDefinition(FindDefinition(id));

    public object GetVersion(Guid id, Guid versionId)
    {
        var definition = FindDefinition(id);
        var version = FindVersion(id, versionId);
        return new
        {
            formula = new { definition.Id, definition.Code, definition.Name, definition.RuleKey, definition.Version },
            version = new
            {
                version.Id, version.FormulaDefinitionId, version.VersionNumber, version.PolicyVersionId,
                version.TemplateCode, version.ExpressionTreeJson, version.OutputUnit, version.NegativePolicy,
                version.OperationBudget, version.LifecycleStatus, version.EffectiveFrom, version.EffectiveTo,
                version.ChangeReason, version.TreeChecksum, version.CreatedBy, version.CreatedAtUtc,
                version.UpdatedBy, version.UpdatedAtUtc
            },
            bindings = db.FormulaVariableBindings.Where(x => x.FormulaVersionId == versionId)
                .OrderBy(x => x.VariableCode)
                .Select(x => new { x.VariableCode, x.SourceType, x.Unit, x.IsRequired, x.DefaultValueJson })
                .ToList(),
            policy = PolicyInfo(db, version.PolicyVersionId)
        };
    }

    public object Readiness(Guid id, Guid versionId)
    {
        var definition = FindDefinition(id);
        var version = FindVersion(id, versionId);
        var bindings = db.FormulaVariableBindings.Where(x => x.FormulaVersionId == versionId).ToList();
        var checks = new List<object>();
        try { EnsureValid(version, bindings); checks.Add(new { code = "FORMULA_VALID", passed = true, message = "Cấu trúc và biến hợp lệ." }); }
        catch (UseCaseException exception) { checks.Add(new { code = exception.Code, passed = false, message = exception.Message }); }
        try { EnsurePolicyBinding(version.PolicyVersionId, FindComponent(definition.PayrollComponentDefinitionId).Code, version.EffectiveFrom, false); checks.Add(new { code = "POLICY_DEPENDENCY", passed = true, message = "Policy liên kết hợp lệ." }); }
        catch (UseCaseException exception) { checks.Add(new { code = exception.Code, passed = false, message = exception.Message }); }
        var overlap = HasActiveOverlap(definition, version);
        checks.Add(new { code = "FORMULA_VERSION_OVERLAP", passed = !overlap, message = overlap ? "Có Formula Active khác trùng component, rule và thời gian hiệu lực." : "Không có version Active bị trùng." });
        return new { formulaId = id, formulaVersionId = versionId, status = version.LifecycleStatus, canActivate = checks.All(x => (bool)x.GetType().GetProperty("passed")!.GetValue(x)!), checks };
    }

    public object History(Guid id)
    {
        var versionIds = db.FormulaVersions.Where(x => x.FormulaDefinitionId == id).Select(x => x.Id).ToHashSet();
        return new
        {
            items = db.ActivityHistory
                .Where(x => (x.AggregateType == nameof(FormulaDefinition) && x.AggregateId == id)
                    || (x.AggregateType == nameof(FormulaVersion) && versionIds.Contains(x.AggregateId)))
                .OrderByDescending(x => x.OccurredAtUtc).Take(200).ToList()
        };
    }

    public async Task<object> CreateComponentAsync(FormulaComponentCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay=mutations.FindReplay("formula.component.create",envelope); if(replay?.ResponseReference is Guid replayId) return ToComponent(FindComponent(replayId));
        if(db.PayrollComponentDefinitions.Any(x=>x.Code==command.Code.Trim().ToUpperInvariant())) throw new UseCaseException(FailureKind.Conflict,"FORMULA_COMPONENT_DUPLICATE","Mã component đã tồn tại.");
        if(command.Category is not ("Earning" or "Deduction" or "EmployerCost" or "Information")) throw new UseCaseException(FailureKind.Validation,"FORMULA_COMPONENT_INVALID","Category component không hợp lệ.");
        var ctx=current.GetRequired(); var component=new PayrollComponentDefinition(Guid.NewGuid(),command.Code,command.Name,command.Category,command.OutputUnit,command.DisplayOrder,DateTimeOffset.UtcNow,ctx.Actor.ToString()); db.Add(component); mutations.RecordCommit("formula.component.create","CAP-REP-003",nameof(PayrollComponentDefinition),component.Id,component.Version,"FormulaComponentCreated",envelope,[$"component:{component.Id}"],"Tạo payroll component."); await db.SaveChangesAsync(ct); return ToComponent(component);
    }

    public async Task<object> CreateAsync(CreateFormulaCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay=mutations.FindReplay("formula.create",envelope); if(replay?.ResponseReference is Guid replayId) return Get(replayId);
        if(db.FormulaDefinitions.Any(x=>x.Code==command.Code.Trim().ToUpperInvariant())) throw new UseCaseException(FailureKind.Conflict,"FORMULA_CODE_DUPLICATE","Mã công thức đã tồn tại.");
        var component=db.PayrollComponentDefinitions.SingleOrDefault(x=>x.Code==command.ComponentCode.Trim().ToUpperInvariant()) ?? throw new UseCaseException(FailureKind.Validation,"FORMULA_COMPONENT_INVALID","Không tìm thấy component.");
        EnsurePolicyBinding(command.PolicyVersionId, component.Code, command.EffectiveFrom, requireActive: false);
        var ctx=current.GetRequired(); var now=DateTimeOffset.UtcNow; var formula=new FormulaDefinition(Guid.NewGuid(),command.Code,command.Name,component.Id,command.RuleKey,now,ctx.Actor.ToString()); var version=BuildVersion(formula.Id,1,component.OutputUnit,command,now,ctx.Actor.ToString()); db.Add(formula); db.Add(version); AddBindings(version.Id,command.Bindings); mutations.RecordCommit("formula.create","CAP-REP-003",nameof(FormulaDefinition),formula.Id,formula.Version,"FormulaCreated",envelope,[$"formula:{formula.Id}", $"formula-version:{version.Id}"],command.ChangeReason); await db.SaveChangesAsync(ct); return Get(formula.Id);
    }

    public async Task<object> CreateVersionAsync(Guid id, FormulaDraftCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay=mutations.FindReplay("formula.create_version",envelope); if(replay?.ResponseReference is Guid replayId) return Get(replayId);
        var formula=FindDefinition(id); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),formula.Version); var component=FindComponent(formula.PayrollComponentDefinitionId); EnsurePolicyBinding(command.PolicyVersionId, component.Code, command.EffectiveFrom, requireActive: false); var next=(db.FormulaVersions.Where(x=>x.FormulaDefinitionId==id).Select(x=>(int?)x.VersionNumber).Max()??0)+1; var ctx=current.GetRequired(); var version=BuildVersion(id,next,component.OutputUnit,command,DateTimeOffset.UtcNow,ctx.Actor.ToString()); db.Add(version); formula.IncrementVersion(); AddBindings(version.Id,command.Bindings); mutations.RecordCommit("formula.create_version","CAP-REP-003",nameof(FormulaDefinition),id,formula.Version,"FormulaVersionCreated",envelope,[$"formula:{id}", $"formula-version:{version.Id}"],command.ChangeReason); await db.SaveChangesAsync(ct); return Get(id);
    }

    public async Task<object> UpdateDraftAsync(Guid id, Guid versionId, FormulaDraftCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var formula=FindDefinition(id); var version=FindVersion(id,versionId); var component=FindComponent(formula.PayrollComponentDefinitionId); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),version.Version); ValidateDraft(command); EnsurePolicyBinding(command.PolicyVersionId, component.Code, command.EffectiveFrom, requireActive: false); version.UpdateDraft(command.TemplateCode, BuildExpression(command),command.EffectiveFrom,command.EffectiveTo,command.NegativePolicy,command.OperationBudget,command.ChangeReason,DateTimeOffset.UtcNow,current.GetRequired().Actor.ToString()); ReplaceBindings(version.Id, command.Bindings); mutations.RecordCommit("formula.update_draft","CAP-REP-003",nameof(FormulaVersion),version.Id,version.Version,"FormulaDraftUpdated",envelope,[$"formula:{formula.Id}", $"formula-version:{version.Id}"],command.ChangeReason); await db.SaveChangesAsync(ct); return Get(id);
    }

    public async Task<object> ValidateAsync(Guid id, Guid versionId, CommandEnvelope envelope, CancellationToken ct)
    {
        var version=FindVersion(id,versionId); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),version.Version); var bindings=db.FormulaVariableBindings.Where(x=>x.FormulaVersionId==versionId).ToList(); EnsureValid(version,bindings); var definition=FindDefinition(id); EnsurePolicyBinding(version.PolicyVersionId, FindComponent(definition.PayrollComponentDefinitionId).Code, version.EffectiveFrom, requireActive: false); version.Validate(Checksum(version),DateTimeOffset.UtcNow,current.GetRequired().Actor.ToString()); mutations.RecordCommit("formula.validate","CAP-REP-003",nameof(FormulaVersion),version.Id,version.Version,"FormulaValidated",envelope,[$"formula:{id}", $"formula-version:{version.Id}"],"Kiểm tra công thức."); await db.SaveChangesAsync(ct); return Get(id);
    }

    public async Task<object> ApproveAsync(Guid id, Guid versionId, FormulaActionCommand command, CommandEnvelope envelope, CancellationToken ct) => await ActionAsync(id,versionId,command,envelope,ct,"formula.approve","FormulaApproved",(v,n,a)=>v.Approve(n,a));
    public async Task<object> InactivateAsync(Guid id, Guid versionId, FormulaActionCommand command, CommandEnvelope envelope, CancellationToken ct) => await ActionAsync(id,versionId,command,envelope,ct,"formula.inactivate","FormulaInactivated",(v,n,a)=>v.Inactivate(command.Reason,n,a));
    public async Task<object> CancelAsync(Guid id, Guid versionId, FormulaActionCommand command, CommandEnvelope envelope, CancellationToken ct) => await ActionAsync(id,versionId,command,envelope,ct,"formula.cancel","FormulaCancelled",(v,n,a)=>v.Cancel(command.Reason,n,a));
    public async Task<object> ActivateAsync(Guid id, Guid versionId, FormulaActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var version=FindVersion(id,versionId); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),version.Version); EnsureValid(version,db.FormulaVariableBindings.Where(x=>x.FormulaVersionId==versionId).ToList()); var definition=FindDefinition(id); var component=FindComponent(definition.PayrollComponentDefinitionId); EnsurePolicyBinding(version.PolicyVersionId, component.Code, version.EffectiveFrom, requireActive: true); if(HasActiveOverlap(definition, version)) throw new UseCaseException(FailureKind.Conflict,"FORMULA_VERSION_OVERLAP","Đã có Formula version Active trùng component, rule và hiệu lực."); var ctx=current.GetRequired(); version.Activate(DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)),DateTimeOffset.UtcNow,ctx.Actor.ToString()); component.Activate(DateTimeOffset.UtcNow,ctx.Actor.ToString()); mutations.RecordCommit("formula.activate","CAP-REP-003",nameof(FormulaVersion),version.Id,version.Version,"FormulaActivated",envelope,[$"formula:{id}", $"formula-version:{version.Id}"],command.Reason); await db.SaveChangesAsync(ct); return Get(id);
    }

    public object Simulate(Guid id, Guid versionId, FormulaSimulationCommand command)
    {
        var version=FindVersion(id,versionId); var values=command.Inputs.ToDictionary(x=>x.Key.ToUpperInvariant(),x=>x.Value,StringComparer.OrdinalIgnoreCase); var result=version.TemplateCode switch { "FIXED_AMOUNT"=>DecimalValue(version.ExpressionTreeJson,"constant"), "MULTIPLY"=>DecimalValue(version.ExpressionTreeJson,"constant")*Read(values,JsonValue(version.ExpressionTreeJson,"primary")), "PRORATE_BY_DAYS"=>SafeDivide(Read(values,JsonValue(version.ExpressionTreeJson,"primary"))*Read(values,JsonValue(version.ExpressionTreeJson,"secondary")),Read(values,"STANDARD_WORKING_DAYS")), _=>throw new UseCaseException(FailureKind.Validation,"FORMULA_TEMPLATE_INVALID","Template không hợp lệ.") }; if(version.NegativePolicy=="ClampZero"&&result<0) result=0; if(version.NegativePolicy=="Error"&&result<0) throw new UseCaseException(FailureKind.Validation,"FORMULA_NEGATIVE_VALUE","Công thức tạo giá trị âm."); return new { formulaVersionId=version.Id, value=result, unit=version.OutputUnit, trace=new[] { $"Template {version.TemplateCode}", $"Kết quả {result}" }, inputSnapshotHash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(values)))) };
    }

    private async Task<object> ActionAsync(Guid id,Guid versionId,FormulaActionCommand command,CommandEnvelope envelope,CancellationToken ct,string operation,string transition,Action<FormulaVersion,DateTimeOffset,string> action) { var version=FindVersion(id,versionId); Guard.ExpectedVersion(envelope.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match."),version.Version); var ctx=current.GetRequired(); action(version,DateTimeOffset.UtcNow,ctx.Actor.ToString()); mutations.RecordCommit(operation,"CAP-REP-003",nameof(FormulaVersion),version.Id,version.Version,transition,envelope,[$"formula:{id}", $"formula-version:{version.Id}"],command.Reason); await db.SaveChangesAsync(ct); return Get(id); }
    private FormulaVersion BuildVersion(Guid formulaId,int number,string outputUnit,FormulaDraftCommand command,DateTimeOffset now,string actor) { ValidateDraft(command); return new FormulaVersion(Guid.NewGuid(),formulaId,number,command.PolicyVersionId,command.EffectiveFrom,command.EffectiveTo,command.TemplateCode,BuildExpression(command),outputUnit,command.NegativePolicy,command.OperationBudget,command.ChangeReason,now,actor); }
    private void AddBindings(Guid versionId,IReadOnlyList<FormulaBindingCommand> bindings) { var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach(var binding in bindings) { var variableCode = binding.VariableCode.Trim().ToUpperInvariant(); if(!seen.Add(variableCode)) throw new UseCaseException(FailureKind.Validation,"FORMULA_VARIABLE_DUPLICATE",$"Biến {variableCode} bị bind trùng."); if(!VariableCatalog.TryGetValue(variableCode,out var catalog)) throw new UseCaseException(FailureKind.Validation,"FORMULA_VARIABLE_UNKNOWN",$"Biến {variableCode} không nằm trong catalog."); db.Add(new FormulaVariableBinding(Guid.NewGuid(),versionId,variableCode,catalog.Source,catalog.Unit,binding.IsRequired,binding.DefaultValueJson)); } }
    private void ReplaceBindings(Guid versionId,IReadOnlyList<FormulaBindingCommand> bindings) { foreach (var binding in db.FormulaVariableBindings.Where(x => x.FormulaVersionId == versionId).ToList()) db.Remove(binding); AddBindings(versionId, bindings); }
    private static void ValidateDraft(FormulaDraftCommand command) { var template = command.TemplateCode.Trim().ToUpperInvariant(); if(!Templates.Contains(template)) throw new UseCaseException(FailureKind.Validation,"FORMULA_TEMPLATE_INVALID","Template công thức không được hỗ trợ."); if(command.NegativePolicy is not ("Error" or "ClampZero")) throw new UseCaseException(FailureKind.Validation,"FORMULA_NEGATIVE_POLICY_INVALID","Cách xử lý giá trị âm không hợp lệ."); if(template == "MULTIPLY"&&string.IsNullOrWhiteSpace(command.PrimaryVariableCode)) throw new UseCaseException(FailureKind.Validation,"FORMULA_INPUT_REQUIRED","Template Multiply cần biến chính."); if(template == "PRORATE_BY_DAYS"&&(string.IsNullOrWhiteSpace(command.PrimaryVariableCode)||string.IsNullOrWhiteSpace(command.SecondaryVariableCode))) throw new UseCaseException(FailureKind.Validation,"FORMULA_INPUT_REQUIRED","Template Prorate cần hai biến."); }
    private static string BuildExpression(FormulaDraftCommand command)=>JsonSerializer.Serialize(new { schemaVersion=1, template=command.TemplateCode.Trim().ToUpperInvariant(), constant=command.ConstantValue, primary=command.PrimaryVariableCode?.Trim().ToUpperInvariant(), secondary=command.SecondaryVariableCode?.Trim().ToUpperInvariant() });
    private static string Checksum(FormulaVersion version)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(version.ExpressionTreeJson)));
    private static string JsonValue(string json,string name)=>JsonDocument.Parse(json).RootElement.GetProperty(name).GetString()??throw new UseCaseException(FailureKind.Validation,"FORMULA_INPUT_REQUIRED","Thiếu biến trong template.");
    private static decimal DecimalValue(string json,string name)=>JsonDocument.Parse(json).RootElement.GetProperty(name).GetDecimal();
    private static decimal Read(IReadOnlyDictionary<string,decimal> values,string name)=>values.TryGetValue(name,out var value)?value:throw new UseCaseException(FailureKind.Validation,"FORMULA_INPUT_REQUIRED",$"Thiếu đầu vào {name}.");
    private static decimal SafeDivide(decimal left,decimal right)=>right==0?throw new UseCaseException(FailureKind.Validation,"FORMULA_DIVIDE_BY_ZERO","Không thể chia cho 0."):left/right;
    private FormulaDefinition FindDefinition(Guid id)=>db.FormulaDefinitions.SingleOrDefault(x=>x.Id==id)??throw new UseCaseException(FailureKind.Unavailable,"FORMULA_NOT_FOUND","Không tìm thấy công thức.");
    private FormulaVersion FindVersion(Guid formulaId,Guid id)=>db.FormulaVersions.SingleOrDefault(x=>x.Id==id&&x.FormulaDefinitionId==formulaId)??throw new UseCaseException(FailureKind.Unavailable,"FORMULA_VERSION_NOT_FOUND","Không tìm thấy version công thức.");
    private PayrollComponentDefinition FindComponent(Guid id)=>db.PayrollComponentDefinitions.SingleOrDefault(x=>x.Id==id)??throw new UseCaseException(FailureKind.Unavailable,"FORMULA_COMPONENT_INVALID","Không tìm thấy component.");
    private static object ToComponent(PayrollComponentDefinition x)=>new { id=x.Id, code=x.Code, name=x.Name, category=x.Category, outputUnit=x.OutputUnit, displayOrder=x.DisplayOrder, status=x.LifecycleStatus, version=x.Version };
    private object ToDefinition(FormulaDefinition x)=>new { id=x.Id, code=x.Code, name=x.Name, component=ToComponent(FindComponent(x.PayrollComponentDefinitionId)), ruleKey=x.RuleKey, version=x.Version, versions=db.FormulaVersions.Where(v=>v.FormulaDefinitionId==x.Id).OrderByDescending(v=>v.VersionNumber).Select(v=>new { id=v.Id, versionNumber=v.VersionNumber, status=v.LifecycleStatus, templateCode=v.TemplateCode, effectiveFrom=v.EffectiveFrom, effectiveTo=v.EffectiveTo, outputUnit=v.OutputUnit, negativePolicy=v.NegativePolicy, operationBudget=v.OperationBudget, policyVersionId=v.PolicyVersionId, policy=PolicyInfo(db, v.PolicyVersionId), policyLinkStatus=v.PolicyVersionId == null ? "Missing" : "Linked", version=v.Version, bindings=db.FormulaVariableBindings.Where(b=>b.FormulaVersionId==v.Id).Select(b=>new { code=b.VariableCode, unit=b.Unit, sourceType=b.SourceType, isRequired=b.IsRequired }).ToList() }).ToList() };
    private static object? PolicyInfo(IHrmDbContext database, Guid? policyVersionId) => policyVersionId is not Guid id ? null : (from version in database.PolicyVersions join policy in database.Policies on version.PolicyId equals policy.Id where version.Id == id select new { id=version.Id, code=policy.Code, name=policy.Name, policyType=policy.PolicyType, versionNumber=version.VersionNumber, status=version.LifecycleStatus, effectiveFrom=version.EffectiveFrom, effectiveTo=version.EffectiveTo }).SingleOrDefault();
    private void EnsurePolicyBinding(Guid? policyVersionId, string componentCode, DateOnly effectiveFrom, bool requireActive)
    {
        if (policyVersionId is not Guid id)
            throw new UseCaseException(FailureKind.Validation, "FORMULA_POLICY_REQUIRED", "Công thức phải liên kết với một phiên bản chính sách.");
        var policyVersion = (from version in db.PolicyVersions join policy in db.Policies on version.PolicyId equals policy.Id where version.Id == id select new { version, policy.PolicyType }).SingleOrDefault()
            ?? throw new UseCaseException(FailureKind.Validation, "FORMULA_POLICY_NOT_FOUND", "Không tìm thấy phiên bản chính sách liên kết.");
        if (requireActive && policyVersion.version.LifecycleStatus != PolicyLifecycle.Active)
            throw new UseCaseException(FailureKind.Conflict, "FORMULA_POLICY_NOT_ACTIVE", "Chính sách liên kết chưa Active nên công thức chưa thể kích hoạt.");
        if (policyVersion.version.EffectiveFrom > effectiveFrom || policyVersion.version.EffectiveTo < effectiveFrom)
            throw new UseCaseException(FailureKind.Validation, "FORMULA_POLICY_DATE_MISMATCH", "Ngày hiệu lực công thức không nằm trong thời gian hiệu lực của chính sách.");
        var expectedType = componentCode.ToUpperInvariant() switch
        {
            var code when code.StartsWith("OVERTIME") => PolicyTypes.Overtime,
            var code when code.StartsWith("ALLOWANCE") => PolicyTypes.Allowance,
            var code when code.StartsWith("BONUS") => PolicyTypes.Bonus,
            var code when code.StartsWith("INSURANCE") => PolicyTypes.Insurance,
            var code when code.StartsWith("DEDUCTION") || code.StartsWith("DEDUCT") => PolicyTypes.Deduction,
            var code when code.StartsWith("BENEFIT") => PolicyTypes.Benefit,
            var code when code.StartsWith("TAX") => PolicyTypes.Tax,
            var code when code.StartsWith("SALARY") => PolicyTypes.Salary,
            _ => null
        };
        if (expectedType is not null && !policyVersion.PolicyType.Equals(expectedType, StringComparison.OrdinalIgnoreCase))
            throw new UseCaseException(FailureKind.Validation, "FORMULA_POLICY_TYPE_MISMATCH", $"Component {componentCode} phải liên kết với {expectedType} Policy.");
    }
    private static void EnsureValid(FormulaVersion version,IReadOnlyList<FormulaVariableBinding> bindings) { if(!Templates.Contains(version.TemplateCode)) throw new UseCaseException(FailureKind.Validation,"FORMULA_TEMPLATE_INVALID","Template không hợp lệ."); if(version.NegativePolicy is not ("Error" or "ClampZero")) throw new UseCaseException(FailureKind.Validation,"FORMULA_NEGATIVE_POLICY_INVALID","Cách xử lý giá trị âm không hợp lệ."); if(bindings.GroupBy(x=>x.VariableCode).Any(x=>x.Count()>1)) throw new UseCaseException(FailureKind.Validation,"FORMULA_VARIABLE_DUPLICATE","Không được bind trùng biến."); using var expression=JsonDocument.Parse(version.ExpressionTreeJson); foreach(var name in new[]{"primary","secondary"}) { if(!expression.RootElement.TryGetProperty(name,out var node)||node.ValueKind is JsonValueKind.Null) continue; var code=node.GetString(); if(!string.IsNullOrWhiteSpace(code)&&!bindings.Any(x=>x.VariableCode.Equals(code,StringComparison.OrdinalIgnoreCase))) throw new UseCaseException(FailureKind.Validation,"FORMULA_INPUT_REQUIRED",$"Thiếu binding cho {code}."); } }
    private bool HasActiveOverlap(FormulaDefinition definition, FormulaVersion candidate) =>
        (from otherVersion in db.FormulaVersions
         join otherDefinition in db.FormulaDefinitions on otherVersion.FormulaDefinitionId equals otherDefinition.Id
         where otherVersion.Id != candidate.Id
             && otherVersion.LifecycleStatus == FormulaLifecycle.Active
             && otherDefinition.PayrollComponentDefinitionId == definition.PayrollComponentDefinitionId
             && otherDefinition.RuleKey == definition.RuleKey
             && otherVersion.EffectiveFrom <= candidate.EffectiveTo.GetValueOrDefault(DateOnly.MaxValue)
             && (otherVersion.EffectiveTo == null || otherVersion.EffectiveTo >= candidate.EffectiveFrom)
         select otherVersion.Id).Any();
}
