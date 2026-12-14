using Hrm.Domain.Common;

namespace Hrm.Domain.Leave;

public enum LeaveRequestStatus
{
    Draft, Submitted, ManagerApproved, Approved, Rejected, InformationRequired, Cancelled
}
public enum LeaveDecisionStage { Manager, HR }
public enum LeaveDecisionAction { Approve, Reject, RequestInformation }

public sealed class LeaveRequest : VersionedEntity
{
    private LeaveRequest() { }

    public LeaveRequest(
        Guid id,
        Guid employeeId,
        string leaveType,
        DateOnly startDate,
        DateOnly endDate,
        decimal quantity,
        string? privateReason,
        Guid appliedLeavePolicyVersionId,
        Guid appliedWorkflowVersionId,
        Guid resolvedManagerAssignmentId,
        DateTimeOffset submittedAtUtc)
    {
        ValidateDatesAndQuantity(startDate, endDate, quantity);
        Id = id;
        EmployeeId = employeeId;
        LeaveType = Required(leaveType, "Loại nghỉ phép", 40);
        StartDate = startDate;
        EndDate = endDate;
        Quantity = quantity;
        PrivateReason = Optional(privateReason, 1000);
        AppliedLeavePolicyVersionId = appliedLeavePolicyVersionId;
        AppliedWorkflowVersionId = appliedWorkflowVersionId;
        ResolvedManagerAssignmentId = resolvedManagerAssignmentId;
        SubmittedAtUtc = submittedAtUtc;
        Status = LeaveRequestStatus.Submitted;
    }
    public Guid EmployeeId { get; private set; }
    public string LeaveType { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal Quantity { get; private set; }
    public string? PrivateReason { get; private set; }
    public LeaveRequestStatus Status { get; private set; }
    public Guid AppliedLeavePolicyVersionId { get; private set; }
    public Guid AppliedWorkflowVersionId { get; private set; }
    public Guid ResolvedManagerAssignmentId { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public ICollection<LeaveDecision> Decisions { get; private set; } = [];

    public void EditReturned(
        string leaveType,
        DateOnly startDate,
        DateOnly endDate,
        decimal quantity,
        string? privateReason,
        Guid appliedPolicyVersionId,
        Guid workflowVersionId,
        Guid managerAssignmentId,
        DateTimeOffset resubmittedAtUtc)
    {
        if (Status != LeaveRequestStatus.InformationRequired)
            throw new DomainRuleException(
                "INVALID_LEAVE_STATE",
                "Chỉ yêu cầu cần bổ sung thông tin mới được chỉnh sửa.");
        ValidateDatesAndQuantity(startDate, endDate, quantity);
        LeaveType = Required(leaveType, "Loại nghỉ phép", 40);
        StartDate = startDate;
        EndDate = endDate;
        Quantity = quantity;
        PrivateReason = Optional(privateReason, 1000);
        AppliedLeavePolicyVersionId = appliedPolicyVersionId;
        AppliedWorkflowVersionId = workflowVersionId;
        ResolvedManagerAssignmentId = managerAssignmentId;
        SubmittedAtUtc = resubmittedAtUtc;
        Status = LeaveRequestStatus.Submitted;
        Touch();
    }

    public void CancelPending()
    {
        if (Status is not (LeaveRequestStatus.Draft or LeaveRequestStatus.Submitted))
            throw new DomainRuleException(
                "INVALID_LEAVE_STATE",
                "Chỉ yêu cầu Draft/Submitted mới được hủy.");
        Status = LeaveRequestStatus.Cancelled;
        Touch();
    }

    public void ApplyManagerDecision(LeaveDecisionAction action)
    {
        if (Status != LeaveRequestStatus.Submitted)
            throw new DomainRuleException(
                "INVALID_LEAVE_STATE",
                "Yêu cầu không ở trạng thái chờ quản lý.");
        Status = action switch
        {
            LeaveDecisionAction.Approve => LeaveRequestStatus.ManagerApproved,
            LeaveDecisionAction.Reject => LeaveRequestStatus.Rejected,
            LeaveDecisionAction.RequestInformation => LeaveRequestStatus.InformationRequired,
            _ => throw new DomainRuleException("INVALID_DECISION", "Quyết định không hợp lệ.")
        };
        Touch();
    }

    public void ApplyHrDecision(LeaveDecisionAction action)
    {
        if (Status != LeaveRequestStatus.ManagerApproved)
            throw new DomainRuleException(
                "INVALID_LEAVE_STATE",
                "HR chỉ được quyết định sau khi Direct Manager đã duyệt.");
        Status = action switch
        {
            LeaveDecisionAction.Approve => LeaveRequestStatus.Approved,
            LeaveDecisionAction.Reject => LeaveRequestStatus.Rejected,
            LeaveDecisionAction.RequestInformation => LeaveRequestStatus.InformationRequired,
            _ => throw new DomainRuleException("INVALID_DECISION", "Quyết định không hợp lệ.")
        };
        Touch();
    }

    private static void ValidateDatesAndQuantity(
        DateOnly startDate, DateOnly endDate, decimal quantity)
    {
        if (endDate < startDate)
            throw new DomainRuleException("INVALID_LEAVE_DATES", "Khoảng ngày nghỉ không hợp lệ.");
        if (quantity <= 0 || quantity > 366)
            throw new DomainRuleException("INVALID_LEAVE_QUANTITY", "Số ngày nghỉ không hợp lệ.");
    }

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Length > max
            ? throw new DomainRuleException("INVALID_FIELD", $"{field} không hợp lệ.")
            : value.Trim();
    private static string? Optional(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null :
        value.Length > max
            ? throw new DomainRuleException("INVALID_FIELD", "Nội dung quá dài.")
            : value.Trim();
}

public sealed class LeaveDecision : Entity
{
    private LeaveDecision() { }

    public LeaveDecision(
        Guid id,
        Guid leaveRequestId,
        LeaveDecisionStage stage,
        LeaveDecisionAction action,
        long actorContextRevision,
        Guid? managerAssignmentId,
        string? comment,
        DateTimeOffset decidedAtUtc,
        Guid activityHistoryId)
    {
        if (action is LeaveDecisionAction.Reject or LeaveDecisionAction.RequestInformation
            && string.IsNullOrWhiteSpace(comment))
            throw new DomainRuleException(
                "DECISION_REASON_REQUIRED",
                "Phải có lý do khi từ chối hoặc yêu cầu bổ sung.");
        Id = id;
        LeaveRequestId = leaveRequestId;
        Stage = stage;
        Action = action;
        ActorContextRevision = actorContextRevision;
        ManagerAssignmentId = managerAssignmentId;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        DecidedAtUtc = decidedAtUtc;
        ActivityHistoryId = activityHistoryId;
    }
    public Guid LeaveRequestId { get; private set; }
    public LeaveDecisionStage Stage { get; private set; }
    public LeaveDecisionAction Action { get; private set; }
    public long ActorContextRevision { get; private set; }
    public Guid? ManagerAssignmentId { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset DecidedAtUtc { get; private set; }
    public Guid ActivityHistoryId { get; private set; }
}

public sealed class LeaveBalance : VersionedEntity
{
    private LeaveBalance() { }

    public LeaveBalance(Guid id, Guid employeeId, string leaveType, decimal availableQuantity)
    {
        if (availableQuantity < 0)
            throw new DomainRuleException("INVALID_BALANCE", "Số dư nghỉ phép không hợp lệ.");
        Id = id;
        EmployeeId = employeeId;
        LeaveType = leaveType;
        AvailableQuantity = availableQuantity;
    }
    public Guid EmployeeId { get; private set; }
    public string LeaveType { get; private set; } = string.Empty;
    public decimal AvailableQuantity { get; private set; }

    public void Deduct(decimal quantity)
    {
        if (quantity <= 0 || AvailableQuantity < quantity)
            throw new DomainRuleException(
                "INSUFFICIENT_LEAVE_BALANCE",
                "Số dư nghỉ phép không đủ.");
        AvailableQuantity -= quantity;
        Touch();
    }
}

public sealed class LeaveBalanceLedger : Entity
{
    private LeaveBalanceLedger() { }

    public LeaveBalanceLedger(
        Guid id,
        Guid leaveBalanceId,
        Guid leaveRequestId,
        Guid sourceDecisionId,
        decimal quantity,
        string effectType,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        LeaveBalanceId = leaveBalanceId;
        LeaveRequestId = leaveRequestId;
        SourceDecisionId = sourceDecisionId;
        Quantity = quantity;
        EffectType = effectType;
        CreatedAtUtc = createdAtUtc;
    }
    public Guid LeaveBalanceId { get; private set; }
    public Guid LeaveRequestId { get; private set; }
    public Guid SourceDecisionId { get; private set; }
    public decimal Quantity { get; private set; }
    public string EffectType { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
}

public sealed class LeavePolicyVersion : Entity
{
    private LeavePolicyVersion() { }

    public LeavePolicyVersion(
        Guid id, Guid scopeVersionId, string leaveType,
        DateOnly effectiveFrom, DateOnly? effectiveTo,
        decimal maximumQuantityPerRequest)
    {
        Id = id;
        ScopeVersionId = scopeVersionId;
        LeaveType = leaveType;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        MaximumQuantityPerRequest = maximumQuantityPerRequest;
        IsActive = true;
    }

    public Guid ScopeVersionId { get; private set; }
    public string LeaveType { get; private set; } = string.Empty;
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public bool IsActive { get; private set; }
    public decimal MaximumQuantityPerRequest { get; private set; }

    public void UpdateDraft(string leaveType, DateOnly effectiveFrom, DateOnly? effectiveTo, decimal maximumQuantityPerRequest)
    {
        if (IsActive) throw new InvalidOperationException("Active policy versions are immutable.");
        LeaveType = string.IsNullOrWhiteSpace(leaveType) ? throw new ArgumentException("Leave type is required.") : leaveType.Trim();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        MaximumQuantityPerRequest = maximumQuantityPerRequest;
    }

    public void ValidateDraft() { if (IsActive) throw new InvalidOperationException("Active policy is already validated."); }
    public void Activate() => IsActive = true;
    public void SetDraft() => IsActive = false;
    public void Inactivate() => IsActive = false;
}

public sealed class LeaveWorkflowVersion : Entity
{
    private LeaveWorkflowVersion() { }

    public LeaveWorkflowVersion(
        Guid id, Guid scopeVersionId, DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        Id = id;
        ScopeVersionId = scopeVersionId;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsActive = true;
    }

    public Guid ScopeVersionId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public bool IsActive { get; private set; }
    public string RouteCode { get; private set; } = "Employee>DirectManager>HR";
}
