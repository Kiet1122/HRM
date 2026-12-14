using Hrm.Domain.Common;
using System.Text.Json;

namespace Hrm.Domain.Policy;

public static class PolicyLifecycle
{
    public const string Draft = "Draft";
    public const string PendingApproval = "PendingApproval";
    public const string Approved = "Approved";
    public const string Active = "Active";
    public const string Rejected = "Rejected";
    public const string Suspended = "Suspended";
    public const string Expired = "Expired";
    public const string Cancelled = "Cancelled";
}

public static class PolicyTypes
{
    public const string Attendance = "Attendance";
    public const string Leave = "Leave";
    public const string Overtime = "Overtime";
    public const string Salary = "Salary";
    public const string Bonus = "Bonus";
    public const string Allowance = "Allowance";
    public const string Deduction = "Deduction";
    public const string Insurance = "Insurance";
    public const string Benefit = "Benefit";
    public const string Tax = "Tax";

    public static readonly string[] Mvp = [Attendance, Leave, Overtime, Salary, Bonus, Allowance, Deduction, Insurance, Benefit, Tax];

    public static bool IsMvp(string value) => Mvp.Contains(value, StringComparer.OrdinalIgnoreCase);
}

public sealed class Policy : VersionedEntity
{
    private Policy() { }

    public Policy(Guid id, string code, string name, string policyType, DateTimeOffset now, string actor)
    {
        Id = id;
        Code = Required(code, nameof(code), 64).ToUpperInvariant();
        Name = Required(name, nameof(name), 200);
        PolicyType = NormalizeType(policyType);
        CreatedAtUtc = now;
        CreatedBy = Required(actor, nameof(actor), 80);
        UpdatedAtUtc = now;
        UpdatedBy = CreatedBy;
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string PolicyType { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;

    public void UpdateDraft(string name, DateTimeOffset now, string actor)
    {
        Name = Required(name, nameof(name), 200);
        UpdatedAtUtc = now;
        UpdatedBy = Required(actor, nameof(actor), 80);
        Touch();
    }

    private static string NormalizeType(string value) =>
        PolicyTypes.Mvp.FirstOrDefault(item => item.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new DomainRuleException("POLICY_TYPE_INVALID", "Loại chính sách không thuộc phạm vi MVP.");

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > max
            ? throw new DomainRuleException("INVALID_FIELD", $"{field} không hợp lệ.")
            : value.Trim();
}

public sealed class PolicyVersion : VersionedEntity
{
    private PolicyVersion() { }

    public PolicyVersion(
        Guid id, Guid policyId, int versionNumber, string templateCode,
        DateOnly effectiveFrom, DateOnly? effectiveTo, string changeReason,
        DateTimeOffset now, string actor)
    {
        if (effectiveTo is not null && effectiveTo < effectiveFrom)
            throw new DomainRuleException("POLICY_DATE_RANGE_INVALID", "Ngày hiệu lực đến không hợp lệ.");
        Id = id;
        PolicyId = policyId;
        VersionNumber = versionNumber;
        TemplateCode = Required(templateCode, nameof(templateCode), 64).ToUpperInvariant();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        ChangeReason = Required(changeReason, nameof(changeReason), 500);
        LifecycleStatus = PolicyLifecycle.Draft;
        CreatedAtUtc = now;
        CreatedBy = Required(actor, nameof(actor), 80);
        UpdatedAtUtc = now;
        UpdatedBy = CreatedBy;
    }

    public Guid PolicyId { get; private set; }
    public int VersionNumber { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public string LifecycleStatus { get; private set; } = PolicyLifecycle.Draft;
    public string TemplateCode { get; private set; } = string.Empty;
    public string? LegalBasis { get; private set; }
    public string ChangeReason { get; private set; } = string.Empty;
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public string? PublishedBy { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? SuspendedBy { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    /// <summary>
    /// Controlled payroll effect and condition tree snapshot. The application validates
    /// the schema before it is persisted; it is never evaluated as executable code.
    /// </summary>
    public string? PayrollEffectJson { get; private set; }

    public bool IsMutableDraft => LifecycleStatus is PolicyLifecycle.Draft or PolicyLifecycle.Rejected;

    public void UpdateDraft(
        string templateCode, DateOnly effectiveFrom, DateOnly? effectiveTo,
        string changeReason, string? legalBasis, string? payrollEffectJson,
        DateTimeOffset now, string actor)
    {
        EnsureMutableDraft();
        if (effectiveTo is not null && effectiveTo < effectiveFrom)
            throw new DomainRuleException("POLICY_DATE_RANGE_INVALID", "Ngày hiệu lực đến không hợp lệ.");
        TemplateCode = Required(templateCode, nameof(templateCode), 64).ToUpperInvariant();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        ChangeReason = Required(changeReason, nameof(changeReason), 500);
        LegalBasis = string.IsNullOrWhiteSpace(legalBasis) ? null : legalBasis.Trim();
        SetPayrollEffect(payrollEffectJson);
        TouchAudit(now, actor);
    }

    public void UpdateDraft(
        string templateCode, DateOnly effectiveFrom, DateOnly? effectiveTo,
        string changeReason, string? legalBasis, DateTimeOffset now, string actor) =>
        UpdateDraft(templateCode, effectiveFrom, effectiveTo, changeReason, legalBasis, null, now, actor);

    public void SetLegalBasis(string? legalBasis)
    {
        LegalBasis = string.IsNullOrWhiteSpace(legalBasis) ? null : legalBasis.Trim();
    }

    public void SetPayrollEffect(string? payrollEffectJson)
    {
        PayrollEffectJson = string.IsNullOrWhiteSpace(payrollEffectJson)
            ? null
            : payrollEffectJson.Trim();
    }

    public void Submit(DateTimeOffset now, string actor)
    {
        EnsureStatus(PolicyLifecycle.Draft, "POLICY_DRAFT_REQUIRED");
        LifecycleStatus = PolicyLifecycle.PendingApproval;
        TouchAudit(now, actor);
    }

    public void Approve(DateTimeOffset now, string actor)
    {
        EnsureStatus(PolicyLifecycle.PendingApproval, "POLICY_PENDING_APPROVAL_REQUIRED");
        LifecycleStatus = PolicyLifecycle.Approved;
        ApprovedBy = actor;
        ApprovedAtUtc = now;
        TouchAudit(now, actor);
    }

    public void Reject(DateTimeOffset now, string actor)
    {
        EnsureStatus(PolicyLifecycle.PendingApproval, "POLICY_PENDING_APPROVAL_REQUIRED");
        LifecycleStatus = PolicyLifecycle.Rejected;
        TouchAudit(now, actor);
    }

    public void Cancel(DateTimeOffset now, string actor, string reason)
    {
        if (LifecycleStatus is not (PolicyLifecycle.Draft or PolicyLifecycle.Rejected or PolicyLifecycle.Approved))
            throw new DomainRuleException("POLICY_VERSION_IMMUTABLE", "Chỉ được hủy bản nháp, bản bị từ chối hoặc bản đã duyệt chưa ban hành.");
        ChangeReason = Required(reason, nameof(reason), 500);
        LifecycleStatus = PolicyLifecycle.Cancelled;
        TouchAudit(now, actor);
    }

    public void Publish(DateOnly today, DateTimeOffset now, string actor)
    {
        EnsureStatus(PolicyLifecycle.Approved, "POLICY_APPROVAL_REQUIRED");
        PublishedBy = actor;
        PublishedAtUtc = now;
        if (EffectiveFrom <= today)
            LifecycleStatus = PolicyLifecycle.Active;
        TouchAudit(now, actor);
    }

    public void Activate(DateOnly today, DateTimeOffset now, string actor)
    {
        if (LifecycleStatus != PolicyLifecycle.Approved || EffectiveFrom > today)
            throw new DomainRuleException("POLICY_NOT_READY", "Chính sách chưa đến ngày hiệu lực hoặc chưa được duyệt.");
        LifecycleStatus = PolicyLifecycle.Active;
        TouchAudit(now, actor);
    }

    public void Suspend(DateTimeOffset now, string actor, string reason)
    {
        EnsureStatus(PolicyLifecycle.Active, "POLICY_NOT_ACTIVE");
        ChangeReason = Required(reason, nameof(reason), 500);
        LifecycleStatus = PolicyLifecycle.Suspended;
        SuspendedBy = actor;
        SuspendedAtUtc = now;
        TouchAudit(now, actor);
    }

    public void Reactivate(DateOnly today, DateTimeOffset now, string actor)
    {
        EnsureStatus(PolicyLifecycle.Suspended, "POLICY_NOT_SUSPENDED");
        if (EffectiveTo is not null && EffectiveTo < today)
            throw new DomainRuleException("POLICY_EXPIRED", "Không thể kích hoạt lại chính sách đã hết hiệu lực.");
        LifecycleStatus = PolicyLifecycle.Active;
        TouchAudit(now, actor);
    }

    public void Expire(DateTimeOffset now, string actor)
    {
        if (LifecycleStatus == PolicyLifecycle.Active)
        {
            LifecycleStatus = PolicyLifecycle.Expired;
            TouchAudit(now, actor);
        }
    }

    private void EnsureMutableDraft()
    {
        if (!IsMutableDraft)
            throw new DomainRuleException("POLICY_VERSION_IMMUTABLE", "Chỉ được sửa bản nháp hoặc bản bị từ chối.");
    }

    private void EnsureStatus(string expected, string code)
    {
        if (!string.Equals(LifecycleStatus, expected, StringComparison.Ordinal))
            throw new DomainRuleException(code, $"Chính sách phải ở trạng thái {expected}.");
    }

    private void TouchAudit(DateTimeOffset now, string actor)
    {
        UpdatedAtUtc = now;
        UpdatedBy = Required(actor, nameof(actor), 80);
        Touch();
    }

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > max
            ? throw new DomainRuleException("INVALID_FIELD", $"{field} không hợp lệ.")
            : value.Trim();
}

public sealed class PolicyParameter : Entity
{
    private PolicyParameter() { }

    public PolicyParameter(
        Guid id, Guid policyVersionId, string parameterCode, string displayName,
        string dataType, string unit, string valueJson, decimal? minValue,
        decimal? maxValue, bool isRequired)
    {
        Id = id;
        PolicyVersionId = policyVersionId;
        ParameterCode = Required(parameterCode, nameof(parameterCode), 80).ToUpperInvariant();
        DisplayName = Required(displayName, nameof(displayName), 160);
        DataType = Required(dataType, nameof(dataType), 24);
        Unit = Required(unit, nameof(unit), 24);
        ValueJson = Required(valueJson, nameof(valueJson), 2000);
        MinValue = minValue;
        MaxValue = maxValue;
        IsRequired = isRequired;
        SetTypedValue(ValueJson);
    }

    public Guid PolicyVersionId { get; private set; }
    public string ParameterCode { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string DataType { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public string ValueJson { get; private set; } = string.Empty;
    public decimal? ValueDecimal { get; private set; }
    public bool? ValueBoolean { get; private set; }
    public DateOnly? ValueDate { get; private set; }
    public string? ValueText { get; private set; }
    public decimal? MinValue { get; private set; }
    public decimal? MaxValue { get; private set; }
    public bool IsRequired { get; private set; }

    public void UpdateValue(string valueJson)
    {
        if (string.IsNullOrWhiteSpace(valueJson) || valueJson.Trim().Length > 2000)
            throw new DomainRuleException("POLICY_PARAMETER_INVALID", "Giá trị tham số không hợp lệ.");
        ValueJson = valueJson.Trim();
        SetTypedValue(ValueJson);
    }

    private void SetTypedValue(string valueJson)
    {
        ValueDecimal = null;
        ValueBoolean = null;
        ValueDate = null;
        ValueText = null;
        try
        {
            using var document = JsonDocument.Parse(valueJson);
            var value = document.RootElement;
            switch (DataType)
            {
                case "decimal" when value.TryGetDecimal(out var decimalValue):
                    ValueDecimal = decimalValue;
                    break;
                case "boolean" when value.ValueKind is JsonValueKind.True or JsonValueKind.False:
                    ValueBoolean = value.GetBoolean();
                    break;
                case "date" when value.ValueKind == JsonValueKind.String
                    && DateOnly.TryParse(value.GetString(), out var dateValue):
                    ValueDate = dateValue;
                    break;
                case "enum" or "text" when value.ValueKind == JsonValueKind.String:
                    ValueText = value.GetString();
                    break;
            }
        }
        catch (JsonException)
        {
            // Legacy rows are retained as snapshots; new values are validated upstream.
        }
    }

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > max
            ? throw new DomainRuleException("POLICY_PARAMETER_INVALID", $"{field} không hợp lệ.")
            : value.Trim();
}

public sealed class PolicyScope : Entity
{
    private PolicyScope() { }

    public PolicyScope(Guid id, Guid policyVersionId)
    {
        Id = id;
        PolicyVersionId = policyVersionId;
        ScopeType = "Company";
    }

    public Guid PolicyVersionId { get; private set; }
    public string ScopeType { get; private set; } = "Company";
    public Guid? OrganizationNodeId { get; private set; }
}
