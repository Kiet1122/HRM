using System.Text.Json;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.Common;
using Hrm.Domain.Policy;
using PolicyEntity = Hrm.Domain.Policy.Policy;

namespace Hrm.Application.Policy;

// These request models intentionally use property binding instead of positional
// record constructors. Minimal API body binding is more reliable for nested
// policy payloads (especially nullable DateOnly fields and parameter arrays)
// when the client sends a real JSON request from the UI.
public sealed class PolicyParameterRequest
{
    public string Code { get; init; } = string.Empty;
    public string ValueJson { get; init; } = string.Empty;
}

public sealed class CreatePolicyCommand
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string PolicyType { get; init; } = string.Empty;
    public string TemplateCode { get; init; } = string.Empty;
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public string? LegalBasis { get; init; }
    public string ChangeReason { get; init; } = string.Empty;
    public IReadOnlyList<PolicyParameterRequest> Parameters { get; init; } = [];
    public string? PayrollEffectJson { get; init; }
}

public sealed class CreatePolicyVersionCommand
{
    public string TemplateCode { get; init; } = string.Empty;
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public string? LegalBasis { get; init; }
    public string ChangeReason { get; init; } = string.Empty;
    public IReadOnlyList<PolicyParameterRequest> Parameters { get; init; } = [];
    public string? PayrollEffectJson { get; init; }
}

public sealed class UpdatePolicyDraftCommand
{
    public string Name { get; init; } = string.Empty;
    public string TemplateCode { get; init; } = string.Empty;
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public string? LegalBasis { get; init; }
    public string ChangeReason { get; init; } = string.Empty;
    public IReadOnlyList<PolicyParameterRequest> Parameters { get; init; } = [];
    public string? PayrollEffectJson { get; init; }
}

public sealed class PolicyActionCommand
{
    public string? Reason { get; init; }
}

public sealed class PolicySimulationCommand
{
    public Guid? PolicyVersionId { get; init; }
    public DateOnly BusinessDate { get; init; }
    public decimal? Hours { get; init; }
    public decimal? Quantity { get; init; }
    public decimal? LateMinutes { get; init; }
    public decimal? EarlyMinutes { get; init; }
    public string? DayType { get; init; }
}

public sealed record PolicyParameterDefinition(
    string Code, string DisplayName, string DataType, string Unit,
    decimal? MinValue, decimal? MaxValue, bool IsRequired, IReadOnlyList<string> AllowedValues);
public sealed record PolicyTemplateResult(
    string Code, string PolicyType, string Name, IReadOnlyList<PolicyParameterDefinition> Parameters);
public sealed record PolicyParameterResult(
    Guid Id, string Code, string DisplayName, string DataType, string Unit,
    string ValueJson, decimal? ValueDecimal, bool? ValueBoolean, DateOnly? ValueDate,
    string? ValueText, decimal? MinValue, decimal? MaxValue, bool IsRequired);
public sealed record PolicyVersionResult(
    Guid Id, Guid PolicyId, int VersionNumber, string Status, string TemplateCode,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, string? LegalBasis, string ChangeReason,
    string CreatedBy, DateTimeOffset CreatedAtUtc, string? ApprovedBy, DateTimeOffset? ApprovedAtUtc,
    string? PublishedBy, DateTimeOffset? PublishedAtUtc, long Version,
    IReadOnlyList<PolicyParameterResult> Parameters, string? PayrollEffectJson);
public sealed record PolicySummaryResult(
    Guid Id, string Code, string Name, string PolicyType, string Status,
    DateOnly? EffectiveFrom, DateOnly? EffectiveTo, int CurrentVersion, long Version,
    IReadOnlyList<PolicyVersionResult> Versions);
public sealed record PolicySimulationResult(
    Guid PolicyVersionId, string PolicyType, string TemplateCode, DateOnly BusinessDate,
    IReadOnlyDictionary<string, object?> Inputs, IReadOnlyDictionary<string, object?> Outputs,
    IReadOnlyList<string> Warnings);

public sealed class PolicyUseCases(IHrmDbContext db, MutationSupport mutations, ICurrentAccessContext current)
{
    private static readonly IReadOnlyDictionary<string, PolicyTemplateResult> Templates = BuildTemplates();

    public IReadOnlyList<PolicySummaryResult> List(string? type = null, string? status = null, string? search = null)
    {
        var policies = db.Policies.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(type)) policies = policies.Where(x => x.PolicyType.Equals(type, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            policies = policies.Where(x => x.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        var canViewDrafts = current.GetRequired().Actor == ActorType.HR;
        return policies.OrderBy(x => x.Code).Select(ToSummary)
            .Where(x => canViewDrafts || x.Status == PolicyLifecycle.Active)
            .Where(x => string.IsNullOrWhiteSpace(status) || x.Status.Equals(status, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public PolicySummaryResult Get(Guid id)
    {
        var summary = ToSummary(FindPolicy(id));
        if (current.GetRequired().Actor != ActorType.HR && summary.Status != PolicyLifecycle.Active)
            throw new UseCaseException(FailureKind.Unavailable, "POLICY_NOT_FOUND", "Không tìm thấy chính sách đang áp dụng.");
        return summary;
    }

    public IReadOnlyList<PolicyTemplateResult> ListTemplates() => Templates.Values.OrderBy(x => x.PolicyType).ThenBy(x => x.Code).ToList();

    public async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> CreateAsync(
        CreatePolicyCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay = mutations.FindReplay("policy.create", envelope);
        if (replay?.ResponseReference is Guid replayId) return (Get(replayId), MutationSupport.ReplayReceipt(replay, FindPolicy(replayId).Version));
        ValidateTypeAndTemplate(command.PolicyType, command.TemplateCode);
        EnsureUniqueCode(command.Code);
        var context = current.GetRequired();
        var now = DateTimeOffset.UtcNow;
        var policy = new PolicyEntity(Guid.NewGuid(), command.Code, command.Name, command.PolicyType, now, context.Actor.ToString());
        var version = BuildVersion(policy.Id, 1, command.TemplateCode, command.EffectiveFrom, command.EffectiveTo,
            command.LegalBasis, command.ChangeReason, command.Parameters, command.PayrollEffectJson, now, context.Actor.ToString());
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(policy); db.Add(version); db.Add(new PolicyScope(Guid.NewGuid(), version.Id));
            foreach (var parameter in BuildParameters(version.Id, command.TemplateCode, command.Parameters)) db.Add(parameter);
            return mutations.RecordCommit("policy.create", "CAP-REQ-007", "Policy", policy.Id, policy.Version,
                "PolicyCreated", envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], command.ChangeReason);
        }, ct);
        return (Get(policy.Id), receipt);
    }

    public async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> UpdateDraftAsync(
        Guid id, UpdatePolicyDraftCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay = mutations.FindReplay("policy.draft.update", envelope);
        if (replay?.ResponseReference is Guid replayId) return (Get(replayId), MutationSupport.ReplayReceipt(replay, FindPolicy(replayId).Version));
        var policy = FindPolicy(id);
        Guard.ExpectedVersion(envelope.ExpectedVersion ?? throw new UseCaseException(FailureKind.Validation, "IF_MATCH_REQUIRED", "Phải gửi If-Match."), policy.Version);
        ValidateTypeAndTemplate(policy.PolicyType, command.TemplateCode);
        var version = CurrentDraft(id) ?? throw new DomainRuleException("POLICY_DRAFT_NOT_FOUND", "Không tìm thấy bản nháp để sửa.");
        var before = JsonSerializer.Serialize(ToVersion(version));
        var context = current.GetRequired();
        ValidatePayrollEffect(command.PayrollEffectJson);
        version.UpdateDraft(command.TemplateCode, command.EffectiveFrom, command.EffectiveTo, command.ChangeReason,
            command.LegalBasis, command.PayrollEffectJson, DateTimeOffset.UtcNow, context.Actor.ToString());
        EnsureNoOverlap(version);
        ReplaceParameters(version, command.TemplateCode, command.Parameters);
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            return mutations.RecordCommit("policy.draft.update", "CAP-REQ-007", "Policy", policy.Id, policy.Version,
                "PolicyDraftUpdated", envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], command.ChangeReason,
                beforeSnapshot: before, afterSnapshot: JsonSerializer.Serialize(ToVersion(version)));
        }, ct);
        return (Get(id), receipt);
    }

    public async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> CreateVersionAsync(
        Guid id, CreatePolicyVersionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay = mutations.FindReplay("policy.version.create", envelope);
        if (replay?.ResponseReference is Guid replayId) return (Get(replayId), MutationSupport.ReplayReceipt(replay, FindPolicy(replayId).Version));
        var policy = FindPolicy(id);
        Guard.ExpectedVersion(envelope.ExpectedVersion ?? throw new UseCaseException(FailureKind.Validation, "IF_MATCH_REQUIRED", "Phải gửi If-Match."), policy.Version);
        ValidateTypeAndTemplate(policy.PolicyType, command.TemplateCode);
        if (db.PolicyVersions.Any(x => x.PolicyId == id && (x.LifecycleStatus == PolicyLifecycle.Draft || x.LifecycleStatus == PolicyLifecycle.Rejected)))
            throw new UseCaseException(FailureKind.Conflict, "POLICY_DRAFT_EXISTS", "Chính sách đã có bản nháp chưa hoàn tất.");
        var latest = db.PolicyVersions.Where(x => x.PolicyId == id).OrderByDescending(x => x.VersionNumber).FirstOrDefault();
        var context = current.GetRequired();
        var now = DateTimeOffset.UtcNow;
        var version = BuildVersion(id, latest?.VersionNumber + 1 ?? 1, command.TemplateCode, command.EffectiveFrom,
            command.EffectiveTo, command.LegalBasis, command.ChangeReason, command.Parameters, command.PayrollEffectJson, now, context.Actor.ToString());
        EnsureNoOverlap(version);
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(version); db.Add(new PolicyScope(Guid.NewGuid(), version.Id));
            foreach (var parameter in BuildParameters(version.Id, command.TemplateCode, command.Parameters)) db.Add(parameter);
            return mutations.RecordCommit("policy.version.create", "CAP-REQ-007", "Policy", id, policy.Version,
                "PolicyVersionCreated", envelope, [$"policy:{id}", $"policy-version:{version.Id}"], command.ChangeReason);
        }, ct);
        return (Get(id), receipt);
    }

    public Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> SubmitAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        TransitionAsync(id, "policy.submit", envelope, command.Reason, (version, actor, now) => version.Submit(now, actor), "PolicySubmitted", ct);

    public Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> ApproveAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        TransitionAsync(id, "policy.approve", envelope, command.Reason, (version, actor, now) => version.Approve(now, actor), "PolicyApproved", ct);

    public Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> RejectAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        TransitionAsync(id, "policy.reject", envelope, command.Reason, (version, actor, now) => version.Reject(now, actor), "PolicyRejected", ct);

    public async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> CancelAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var version = FindVersion(id);
        EnsureExpectedVersion(version, envelope);
        var reason = string.IsNullOrWhiteSpace(command.Reason)
            ? throw new UseCaseException(FailureKind.Validation, "POLICY_CANCEL_REASON_REQUIRED", "Lý do hủy là bắt buộc.")
            : command.Reason;
        var policy = FindPolicy(version.PolicyId);
        var context = current.GetRequired();
        version.Cancel(DateTimeOffset.UtcNow, context.Actor.ToString(), reason);
        var receipt = await db.ExecuteInTransactionAsync(async _ => mutations.RecordCommit("policy.cancel", "CAP-REQ-007", nameof(PolicyVersion), version.Id, version.Version,
            "PolicyCancelled", envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], reason), ct);
        return (Get(policy.Id), receipt);
    }

    public Guid ResolveVersionId(Guid id, string action)
    {
        if (db.PolicyVersions.Any(x => x.Id == id)) return id;
        var policy = FindPolicy(id);
        var status = action switch
        {
            "submit" => PolicyLifecycle.Draft,
            "approve" or "reject" => PolicyLifecycle.PendingApproval,
            "publish" => PolicyLifecycle.Approved,
            "suspend" => PolicyLifecycle.Active,
            "reactivate" => PolicyLifecycle.Suspended,
            "cancel" => PolicyLifecycle.Draft,
            _ => string.Empty
        };
        var version = db.PolicyVersions.Where(x => x.PolicyId == policy.Id && x.LifecycleStatus == status)
            .OrderByDescending(x => x.VersionNumber).FirstOrDefault();
        return version?.Id ?? throw new UseCaseException(FailureKind.Unavailable, "POLICY_VERSION_NOT_FOUND", "Không tìm thấy version phù hợp cho thao tác.");
    }

    public async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> PublishAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var version = FindVersion(id);
        EnsureExpectedVersion(version, envelope);
        EnsureNoOverlap(version);
        var policy = FindPolicy(version.PolicyId);
        var context = current.GetRequired();
        var now = DateTimeOffset.UtcNow;
        version.Publish(BusinessToday(), now, context.Actor.ToString());
        var receipt = await db.ExecuteInTransactionAsync(async _ => mutations.RecordCommit("policy.publish", "CAP-REQ-007", nameof(PolicyVersion), version.Id, version.Version,
            "PolicyPublished", envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], command.Reason), ct);
        return (Get(policy.Id), receipt);
    }

    public Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> SuspendAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        TransitionAsync(id, "policy.suspend", envelope, command.Reason, (version, actor, now) => version.Suspend(now, actor, command.Reason ?? "Tạm ngưng theo quyết định HR."), "PolicySuspended", ct);

    public async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> ReactivateAsync(Guid id, PolicyActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var version = FindVersion(id);
        EnsureExpectedVersion(version, envelope);
        EnsureNoOverlap(version, id);
        var policy = FindPolicy(version.PolicyId);
        var context = current.GetRequired();
        version.Reactivate(BusinessToday(), DateTimeOffset.UtcNow, context.Actor.ToString());
        var receipt = await db.ExecuteInTransactionAsync(async _ => mutations.RecordCommit("policy.reactivate", "CAP-REQ-007", nameof(PolicyVersion), version.Id, version.Version,
            "PolicyReactivated", envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], command.Reason), ct);
        return (Get(policy.Id), receipt);
    }

    public async Task<PolicySimulationResult> SimulateAsync(Guid id, PolicySimulationCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var policy = FindPolicy(id);
        var version = command.PolicyVersionId is Guid requested
            ? FindVersion(requested)
            : db.PolicyVersions.Where(x => x.PolicyId == id && (x.LifecycleStatus == PolicyLifecycle.Active || x.LifecycleStatus == PolicyLifecycle.Approved))
                .OrderByDescending(x => x.EffectiveFrom).FirstOrDefault()
              ?? throw new DomainRuleException("POLICY_VERSION_NOT_FOUND", "Không tìm thấy version để mô phỏng.");
        if (version.PolicyId != policy.Id) throw new DomainRuleException("POLICY_VERSION_INVALID", "Version không thuộc chính sách.");
        var inputs = new Dictionary<string, object?> { ["businessDate"] = command.BusinessDate, ["hours"] = command.Hours, ["quantity"] = command.Quantity, ["lateMinutes"] = command.LateMinutes, ["earlyMinutes"] = command.EarlyMinutes, ["dayType"] = command.DayType };
        var outputs = new Dictionary<string, object?>();
        var warnings = new List<string>();
        var parameters = db.PolicyParameters.Where(x => x.PolicyVersionId == version.Id).ToDictionary(x => x.ParameterCode, StringComparer.OrdinalIgnoreCase);
        if (policy.PolicyType == PolicyTypes.Overtime)
        {
            var multiplierCode = (command.DayType ?? "Normal").ToLowerInvariant() switch
            {
                "weeklyrest" or "weekend" => "WeeklyRestMultiplier",
                "holiday" => "HolidayMultiplier",
                _ => "NormalDayMultiplier"
            };
            var multiplier = DecimalValue(parameters, multiplierCode) ?? 0m;
            var hours = command.Hours ?? 0m;
            outputs["multiplier"] = multiplier;
            outputs["calculatedAmountFactor"] = hours * multiplier;
            if (hours < 0) warnings.Add("Số giờ không được âm.");
        }
        else if (policy.PolicyType == PolicyTypes.Leave)
        {
            var max = DecimalValue(parameters, "AnnualQuantity") ?? DecimalValue(parameters, "MarriageDays") ?? DecimalValue(parameters, "MaximumQuantityPerRequest");
            var quantity = command.Quantity ?? 0m;
            outputs["maximumQuantity"] = max;
            outputs["eligible"] = max is null || quantity <= max;
            if (max is not null && quantity > max) warnings.Add("Số ngày vượt giới hạn template.");
        }
        else
        {
            var late = command.LateMinutes ?? 0m;
            var early = command.EarlyMinutes ?? 0m;
            var threshold = DecimalValue(parameters, "LateThresholdMinutes") ?? 0m;
            outputs["late"] = late > threshold;
            outputs["early"] = early > (DecimalValue(parameters, "EarlyThresholdMinutes") ?? 0m);
            outputs["thresholdMinutes"] = threshold;
        }
        var context = current.GetRequired();
        var receipt = mutations.RecordCommit("policy.simulate", "CAP-REQ-007", nameof(PolicyVersion), version.Id, version.Version,
            "PolicySimulationExecuted", envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], "Mô phỏng read-only");
        await db.SaveChangesAsync(ct);
        _ = receipt;
        return new PolicySimulationResult(version.Id, policy.PolicyType, version.TemplateCode, command.BusinessDate, inputs, outputs, warnings);
    }

    private async Task<(PolicySummaryResult Policy, MutationReceipt Receipt)> TransitionAsync(
        Guid id, string operation, CommandEnvelope envelope, string? reason,
        Action<PolicyVersion, string, DateTimeOffset> transition, string eventName, CancellationToken ct)
    {
        var version = FindVersion(id);
        EnsureExpectedVersion(version, envelope);
        var policy = FindPolicy(version.PolicyId);
        var context = current.GetRequired();
        var now = DateTimeOffset.UtcNow;
        transition(version, context.Actor.ToString(), now);
        var receipt = await db.ExecuteInTransactionAsync(async _ => mutations.RecordCommit(operation, "CAP-REQ-007", nameof(PolicyVersion), version.Id, version.Version,
            eventName, envelope, [$"policy:{policy.Id}", $"policy-version:{version.Id}"], reason), ct);
        return (Get(policy.Id), receipt);
    }

    private PolicyEntity FindPolicy(Guid id) => db.Policies.SingleOrDefault(x => x.Id == id)
        ?? throw new UseCaseException(FailureKind.Unavailable, "POLICY_NOT_FOUND", "Không tìm thấy chính sách.");

    private PolicyVersion FindVersion(Guid id) => db.PolicyVersions.SingleOrDefault(x => x.Id == id)
        ?? throw new UseCaseException(FailureKind.Unavailable, "POLICY_VERSION_NOT_FOUND", "Không tìm thấy version chính sách.");

    private PolicyVersion? CurrentDraft(Guid policyId) => db.PolicyVersions.Where(x => x.PolicyId == policyId && (x.LifecycleStatus == PolicyLifecycle.Draft || x.LifecycleStatus == PolicyLifecycle.Rejected)).OrderByDescending(x => x.VersionNumber).FirstOrDefault();

    private void EnsureUniqueCode(string code)
    {
        var normalized = code.Trim().ToUpperInvariant();
        if (db.Policies.Any(x => x.Code == normalized)) throw new UseCaseException(FailureKind.Conflict, "POLICY_CODE_DUPLICATE", "Mã chính sách đã tồn tại.");
    }

    private void EnsureExpectedVersion(PolicyVersion version, CommandEnvelope envelope) =>
        Guard.ExpectedVersion(envelope.ExpectedVersion ?? throw new UseCaseException(FailureKind.Validation, "IF_MATCH_REQUIRED", "Phải gửi If-Match."), version.Version);

    private void EnsureNoOverlap(PolicyVersion candidate, Guid? ignoreVersionId = null)
    {
        var versions = db.PolicyVersions.Where(x => x.Id != (ignoreVersionId ?? Guid.Empty) && x.Id != candidate.Id
            && x.PolicyId == candidate.PolicyId
            && x.LifecycleStatus != PolicyLifecycle.Rejected
            && x.LifecycleStatus != PolicyLifecycle.Cancelled
            && x.LifecycleStatus != PolicyLifecycle.Expired
            && x.LifecycleStatus != PolicyLifecycle.Suspended).ToList();
        if (versions.Any(existing => Overlaps(existing.EffectiveFrom, existing.EffectiveTo, candidate.EffectiveFrom, candidate.EffectiveTo)))
            throw new UseCaseException(FailureKind.Conflict, "POLICY_VERSION_OVERLAP", "Version chính sách bị chồng thời gian hiệu lực.");
    }

    private static bool Overlaps(DateOnly fromA, DateOnly? toA, DateOnly fromB, DateOnly? toB) =>
        fromA <= (toB ?? DateOnly.MaxValue) && fromB <= (toA ?? DateOnly.MaxValue);

    private PolicySummaryResult ToSummary(PolicyEntity policy)
    {
        var versions = db.PolicyVersions.Where(x => x.PolicyId == policy.Id).OrderByDescending(x => x.VersionNumber).Select(ToVersion).ToList();
        var current = versions.FirstOrDefault(x => x.Status == PolicyLifecycle.Active)
            ?? versions.FirstOrDefault(x => x.Status == PolicyLifecycle.Approved)
            ?? versions.FirstOrDefault();
        return new PolicySummaryResult(policy.Id, policy.Code, policy.Name, policy.PolicyType,
            current?.Status ?? PolicyLifecycle.Draft, current?.EffectiveFrom, current?.EffectiveTo,
            current?.VersionNumber ?? 0, policy.Version, versions);
    }

    private PolicyVersionResult ToVersion(PolicyVersion version) => new(
        version.Id, version.PolicyId, version.VersionNumber, version.LifecycleStatus, version.TemplateCode,
        version.EffectiveFrom, version.EffectiveTo, version.LegalBasis, version.ChangeReason,
        version.CreatedBy, version.CreatedAtUtc, version.ApprovedBy, version.ApprovedAtUtc,
        version.PublishedBy, version.PublishedAtUtc, version.Version,
        db.PolicyParameters.Where(x => x.PolicyVersionId == version.Id).OrderBy(x => x.ParameterCode)
            .Select(x => new PolicyParameterResult(x.Id, x.ParameterCode, x.DisplayName, x.DataType, x.Unit,
                x.ValueJson, x.ValueDecimal, x.ValueBoolean, x.ValueDate, x.ValueText,
                x.MinValue, x.MaxValue, x.IsRequired)).ToList(), version.PayrollEffectJson);

    private static PolicyVersion BuildVersion(Guid policyId, int number, string templateCode, DateOnly from, DateOnly? to,
        string? legalBasis, string reason, IReadOnlyList<PolicyParameterRequest> parameters,
        string? payrollEffectJson, DateTimeOffset now, string actor)
    {
        var version = new PolicyVersion(Guid.NewGuid(), policyId, number, templateCode, from, to, reason, now, actor);
        if (!string.IsNullOrWhiteSpace(legalBasis)) version.SetLegalBasis(legalBasis);
        ValidateParameters(templateCode, parameters);
        ValidatePayrollEffect(payrollEffectJson);
        version.SetPayrollEffect(payrollEffectJson);
        return version;
    }

    private List<PolicyParameter> BuildParameters(Guid versionId, string templateCode, IReadOnlyList<PolicyParameterRequest> inputs)
    {
        var definitions = Template(templateCode).Parameters.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);
        return inputs.Select(input =>
        {
            if (!definitions.TryGetValue(input.Code.Trim(), out var definition))
                throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"Tham số {input.Code} không thuộc template.");
            return new PolicyParameter(Guid.NewGuid(), versionId, definition.Code, definition.DisplayName, definition.DataType,
                definition.Unit, input.ValueJson, definition.MinValue, definition.MaxValue, definition.IsRequired);
        }).ToList();
    }

    private void ReplaceParameters(PolicyVersion version, string templateCode, IReadOnlyList<PolicyParameterRequest> inputs)
    {
        ValidateParameters(templateCode, inputs);
        var existing = db.PolicyParameters.Where(x => x.PolicyVersionId == version.Id).ToDictionary(x => x.ParameterCode, StringComparer.OrdinalIgnoreCase);
        var incoming = inputs.Select(x => x.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var old in existing.Values.Where(x => !incoming.Contains(x.ParameterCode))) db.Remove(old);
        foreach (var parameter in inputs)
        {
            if (existing.TryGetValue(parameter.Code, out var currentParameter)) currentParameter.UpdateValue(parameter.ValueJson);
            else foreach (var created in BuildParameters(version.Id, templateCode, [parameter])) db.Add(created);
        }
    }

    private static void ValidateTypeAndTemplate(string policyType, string templateCode)
    {
        if (!PolicyTypes.IsMvp(policyType)) throw new DomainRuleException("POLICY_TYPE_INVALID", "Loại chính sách không thuộc phạm vi MVP.");
        var template = Template(templateCode);
        if (!template.PolicyType.Equals(policyType, StringComparison.OrdinalIgnoreCase))
            throw new DomainRuleException("POLICY_TEMPLATE_TYPE_MISMATCH", "Template không thuộc loại chính sách đã chọn.");
    }

    private static void ValidateParameters(string templateCode, IReadOnlyList<PolicyParameterRequest> parameters)
    {
        var definitions = Template(templateCode).Parameters.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var input in parameters)
        {
            if (!definitions.TryGetValue(input.Code.Trim(), out var definition))
                throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"Tham số {input.Code} không thuộc template.");
            if (string.IsNullOrWhiteSpace(input.ValueJson)) throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"Tham số {input.Code} không được trống.");
            ValidateValue(definition, input.ValueJson);
        }
        foreach (var definition in definitions.Values.Where(x => x.IsRequired))
            if (!parameters.Any(x => x.Code.Equals(definition.Code, StringComparison.OrdinalIgnoreCase)))
                throw new DomainRuleException("POLICY_PARAMETER_REQUIRED", $"Thiếu tham số bắt buộc {definition.Code}.");
    }

    private static void ValidateValue(PolicyParameterDefinition definition, string raw)
    {
        using var document = JsonDocument.Parse(raw);
        var value = document.RootElement;
        if (definition.DataType == "decimal" && (!value.TryGetDecimal(out var number)
            || (definition.MinValue is not null && number < definition.MinValue)
            || (definition.MaxValue is not null && number > definition.MaxValue)))
            throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"Giá trị {definition.Code} nằm ngoài giới hạn.");
        if (definition.DataType == "boolean" && (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False))
            throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"Tham số {definition.Code} phải là boolean.");
        if (definition.DataType is "enum" or "text")
        {
            var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            if (string.IsNullOrWhiteSpace(text) || (definition.AllowedValues.Count > 0 && !definition.AllowedValues.Contains(text, StringComparer.OrdinalIgnoreCase)))
                throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"Giá trị {definition.Code} không hợp lệ.");
        }
    }

    private static void ValidatePayrollEffect(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        if (raw.Length > 16000)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Cấu hình nhánh chính sách vượt quá giới hạn.");

        using var document = JsonDocument.Parse(raw);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Cấu hình tác động Payroll phải là object JSON.");
        var schemaVersion = root.TryGetProperty("schemaVersion", out var schema) && schema.TryGetInt32(out var schemaValue)
            ? schemaValue
            : 0;
        if (schemaVersion != 1)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Chỉ hỗ trợ schema nhánh chính sách phiên bản 1.");

        var outputCode = RequiredEffectText(root, "outputCode", 64);
        if (!outputCode.All(character => char.IsLetterOrDigit(character) || character == '_'))
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Mã output chỉ gồm chữ, số và dấu gạch dưới.");
        _ = RequiredEffectText(root, "displayName", 160);
        var category = RequiredEffectText(root, "category", 24);
        if (category is not ("Earning" or "Deduction" or "EmployerCost" or "Information"))
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Nhóm output không hợp lệ.");
        var mode = RequiredEffectText(root, "mode", 16);
        if (mode is not ("Money" or "Percent" or "Factor"))
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Kiểu giá trị chỉ gồm Money, Percent hoặc Factor.");
        if (!root.TryGetProperty("baseVariableCode", out var baseVariable) || baseVariable.ValueKind != JsonValueKind.String
            || baseVariable.GetString() is not ("BASE_SALARY" or "PAYABLE_DAYS"))
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Biến làm cơ sở chưa được catalog cho phép.");
        if (!root.TryGetProperty("defaultValue", out var defaultValue) || !defaultValue.TryGetDecimal(out var fallback) || fallback < 0)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Giá trị mặc định phải là số không âm.");
        if (!root.TryGetProperty("branches", out var branches) || branches.ValueKind != JsonValueKind.Array
            || branches.GetArrayLength() is < 1 or > 20)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Phải có từ 1 đến 20 nhánh điều kiện.");

        var branchCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conditionKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var branch in branches.EnumerateArray())
        {
            if (branch.ValueKind != JsonValueKind.Object)
                throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Nhánh điều kiện không hợp lệ.");
            var branchCode = RequiredEffectText(branch, "code", 64);
            if (!branchCodes.Add(branchCode))
                throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Mã nhánh bị trùng.");
            if (!branch.TryGetProperty("value", out var branchValue) || !branchValue.TryGetDecimal(out var amount) || amount < 0)
                throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Giá trị nhánh phải là số không âm.");
            if (!branch.TryGetProperty("conditions", out var conditions) || conditions.ValueKind != JsonValueKind.Array
                || conditions.GetArrayLength() is < 1 or > 5)
                throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Mỗi nhánh phải có từ 1 đến 5 điều kiện.");
            var normalizedConditions = new List<string>();
            foreach (var condition in conditions.EnumerateArray())
            {
                if (condition.ValueKind != JsonValueKind.Object)
                    throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", "Điều kiện không hợp lệ.");
                var field = RequiredEffectText(condition, "field", 40);
                if (field is not ("OrganizationNodeId" or "Ethnicity"))
                    throw new DomainRuleException("POLICY_CONDITION_SOURCE_NOT_ALLOWED", $"Nguồn điều kiện {field} chưa được catalog cho phép.");
                var op = RequiredEffectText(condition, "operator", 16);
                if (op != "Equals")
                    throw new DomainRuleException("POLICY_CONDITION_OPERATOR_NOT_ALLOWED", "MVP chỉ hỗ trợ phép so sánh Equals.");
                var value = RequiredEffectText(condition, "value", 160);
                if (field == "OrganizationNodeId" && !Guid.TryParse(value, out _))
                    throw new DomainRuleException("POLICY_CONDITION_VALUE_INVALID", $"Giá trị {field} phải là ID hợp lệ.");
                normalizedConditions.Add($"{field}:{op}:{value.ToUpperInvariant()}");
            }
            normalizedConditions.Sort(StringComparer.OrdinalIgnoreCase);
            if (!conditionKeys.Add(string.Join("&", normalizedConditions)))
                throw new DomainRuleException("POLICY_CONDITION_OVERLAP", "Hai nhánh có cùng điều kiện; hãy gộp hoặc đổi điều kiện.");
        }
    }

    private static string RequiredEffectText(JsonElement objectElement, string name, int maxLength)
    {
        if (!objectElement.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", $"Thiếu trường {name} trong cấu hình tác động Payroll.");
        var text = value.GetString()?.Trim() ?? string.Empty;
        if (text.Length == 0 || text.Length > maxLength)
            throw new DomainRuleException("POLICY_PAYROLL_EFFECT_INVALID", $"Trường {name} không hợp lệ.");
        return text;
    }

    private static decimal? DecimalValue(IReadOnlyDictionary<string, PolicyParameter> values, string code) =>
        values.TryGetValue(code, out var parameter)
            ? parameter.ValueDecimal ?? TryParseLegacyDecimal(parameter.ValueJson)
            : null;

    private static decimal? TryParseLegacyDecimal(string raw)
    {
        try
        {
            using var document = JsonDocument.Parse(raw);
            return document.RootElement.TryGetDecimal(out var value) ? value : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DateOnly BusinessToday()
    {
        var now = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
            DateTimeOffset.UtcNow,
            "SE Asia Standard Time");
        return DateOnly.FromDateTime(now.DateTime);
    }

    private static PolicyTemplateResult Template(string code) => Templates.TryGetValue(code.Trim().ToUpperInvariant(), out var template)
        ? template : throw new DomainRuleException("POLICY_TEMPLATE_NOT_FOUND", "Template chính sách không tồn tại.");

    private static IReadOnlyDictionary<string, PolicyTemplateResult> BuildTemplates()
    {
        static PolicyParameterDefinition N(string code, string name, string unit, decimal min, decimal max) => new(code, name, "decimal", unit, min, max, true, []);
        static PolicyParameterDefinition E(string code, string name, params string[] values) => new(code, name, "enum", "none", null, null, true, values);
        static PolicyParameterDefinition B(string code, string name) => new(code, name, "boolean", "none", null, null, true, []);
        var list = new[]
        {
            new PolicyTemplateResult("ATT-001", PolicyTypes.Attendance, "Quy tắc đi muộn/về sớm", [N("GraceMinutes", "Số phút ân hạn", "minute", 0, 120), N("LateThresholdMinutes", "Ngưỡng đi trễ", "minute", 0, 1440), N("EarlyThresholdMinutes", "Ngưỡng về sớm", "minute", 0, 1440)]),
            new PolicyTemplateResult("ATT-002", PolicyTypes.Attendance, "Ngày lễ và cuối tuần", [E("WeekendRule", "Quy tắc cuối tuần", "Working", "Rest"), new PolicyParameterDefinition("HolidayCalendarId", "Lịch ngày lễ", "text", "none", null, null, true, [])]),
            new PolicyTemplateResult("ATT-003", PolicyTypes.Attendance, "Thiếu check-in/check-out", [E("MissingPunchHandling", "Cách xử lý thiếu punch", "Exception", "Absent"), N("ExplanationDueHours", "Thời hạn giải trình", "hour", 0, 168)]),
            new PolicyTemplateResult("LEAVE-001", PolicyTypes.Leave, "Phép năm", [N("AnnualQuantity", "Số ngày phép năm", "day", 0, 365), E("AccrualMethod", "Cách cộng phép", "Annual", "Monthly"), N("CarryForwardQuantity", "Số ngày chuyển kỳ", "day", 0, 365)]),
            new PolicyTemplateResult("LEAVE-002", PolicyTypes.Leave, "Nghỉ việc riêng", [N("MarriageDays", "Kết hôn", "day", 0, 30), N("ChildMarriageDays", "Con kết hôn", "day", 0, 30), N("BereavementDays", "Tang chế", "day", 0, 30)]),
            new PolicyTemplateResult("LEAVE-003", PolicyTypes.Leave, "Nghỉ không hưởng lương", [B("ApprovalRequired", "Bắt buộc phê duyệt"), E("BalanceImpact", "Ảnh hưởng số dư", "None", "Deduct")]),
            new PolicyTemplateResult("OT-001", PolicyTypes.Overtime, "Hệ số tăng ca", [N("NormalDayMultiplier", "Hệ số ngày thường", "multiplier", 0, 10), N("WeeklyRestMultiplier", "Hệ số ngày nghỉ tuần", "multiplier", 0, 10), N("HolidayMultiplier", "Hệ số ngày lễ", "multiplier", 0, 10)]),
            new PolicyTemplateResult("OT-002", PolicyTypes.Overtime, "Giới hạn tăng ca", [N("DailyLimitHours", "Giới hạn ngày", "hour", 0, 24), N("MonthlyLimitHours", "Giới hạn tháng", "hour", 0, 744), N("AnnualLimitHours", "Giới hạn năm", "hour", 0, 8760)]),
            new PolicyTemplateResult("OT-003", PolicyTypes.Overtime, "Tăng ca ban đêm", [N("NightMultiplier", "Hệ số ban đêm", "multiplier", 0, 10), B("RequiresApproval", "Bắt buộc phê duyệt")]),
            new PolicyTemplateResult("SAL-001", PolicyTypes.Salary, "Tỷ lệ lương thử việc", [N("ProbationSalaryRate", "Tỷ lệ lương thử việc", "percent", 0, 100)]),
            new PolicyTemplateResult("SAL-002", PolicyTypes.Salary, "Prorate lương tháng", [E("ProrationRule", "Quy tắc phân bổ", "CalendarDays", "WorkingDays"), N("StandardWorkingDays", "Ngày công chuẩn", "day", 1, 31)]),
            new PolicyTemplateResult("BON-001", PolicyTypes.Bonus, "Thưởng cố định", [N("BonusAmount", "Mức thưởng", "VND", 0, 1000000000)]),
            new PolicyTemplateResult("BON-002", PolicyTypes.Bonus, "Thưởng theo hiệu suất", [N("BonusRate", "Tỷ lệ thưởng", "percent", 0, 100)]),
            new PolicyTemplateResult("ALW-001", PolicyTypes.Allowance, "Phụ cấp cố định", [N("AllowanceAmount", "Mức phụ cấp", "VND", 0, 1000000000)]),
            new PolicyTemplateResult("ALW-002", PolicyTypes.Allowance, "Phụ cấp theo tỷ lệ", [N("AllowanceRate", "Tỷ lệ phụ cấp", "percent", 0, 100)]),
            new PolicyTemplateResult("ALW-ATTR-001", PolicyTypes.Allowance, "Quyền lợi theo thuộc tính nhân viên", [new PolicyParameterDefinition("EthnicityCode", "Mã dân tộc áp dụng", "text", "code", null, null, true, []), N("AllowanceAmount", "Mức quyền lợi", "VND", 0, 1000000000)]),
            new PolicyTemplateResult("DED-001", PolicyTypes.Deduction, "Khấu trừ cố định", [N("DeductionAmount", "Mức khấu trừ", "VND", 0, 1000000000)]),
            new PolicyTemplateResult("DED-002", PolicyTypes.Deduction, "Khấu trừ theo tỷ lệ", [N("DeductionRate", "Tỷ lệ khấu trừ", "percent", 0, 100)]),
            new PolicyTemplateResult("INS-001", PolicyTypes.Insurance, "Bảo hiểm phía nhân viên", [N("EmployeeInsuranceRate", "Tỷ lệ người lao động", "percent", 0, 100)]),
            new PolicyTemplateResult("INS-002", PolicyTypes.Insurance, "Bảo hiểm phía doanh nghiệp", [N("EmployerInsuranceRate", "Tỷ lệ doanh nghiệp", "percent", 0, 100)]),
            new PolicyTemplateResult("BEN-001", PolicyTypes.Benefit, "Phúc lợi bằng tiền", [N("BenefitAmount", "Mức phúc lợi", "VND", 0, 1000000000)]),
            new PolicyTemplateResult("BEN-002", PolicyTypes.Benefit, "Phúc lợi không trả trực tiếp", [new PolicyParameterDefinition("BenefitCode", "Mã phúc lợi", "text", "code", null, null, true, [])]),
            new PolicyTemplateResult("TAX-001", PolicyTypes.Tax, "Ngưỡng thu nhập chịu thuế", [N("TaxableThreshold", "Ngưỡng chịu thuế", "VND", 0, 1000000000)]),
            new PolicyTemplateResult("TAX-002", PolicyTypes.Tax, "Thuế theo tỷ lệ", [N("TaxRate", "Tỷ lệ thuế", "percent", 0, 100)]),
        };
        return list.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);
    }
}

file static class PolicyExtensions
{
    public static bool IsOpenDraft(this PolicyVersion version) => version.LifecycleStatus is PolicyLifecycle.Draft or PolicyLifecycle.Rejected;
}
