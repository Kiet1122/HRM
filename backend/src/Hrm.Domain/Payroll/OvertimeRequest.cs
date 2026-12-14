using Hrm.Domain.Common;
namespace Hrm.Domain.Payroll;
public enum OvertimeRequestStatus { Submitted, InformationRequired, Approved, Rejected }
public sealed class OvertimeRequest : VersionedEntity
{
    private OvertimeRequest() { }
    public OvertimeRequest(Guid id, Guid requesterId, Guid appliedOvertimePolicyVersionId, Guid appliedWorkflowVersionId, DateOnly date, TimeOnly start, TimeOnly end, decimal hours, string reason, DateTimeOffset createdAt)
    { if (appliedOvertimePolicyVersionId == Guid.Empty) throw new DomainRuleException("OVERTIME_POLICY_REQUIRED", "Chưa xác định được Overtime Policy."); if(appliedWorkflowVersionId==Guid.Empty)throw new DomainRuleException("WORKFLOW_REQUIRED","Chưa xác định được Workflow."); if (end <= start || hours <= 0) throw new DomainRuleException("INVALID_OVERTIME", "Khoảng thời gian tăng ca không hợp lệ."); Id=id; RequesterId=requesterId; AppliedOvertimePolicyVersionId=appliedOvertimePolicyVersionId;AppliedWorkflowVersionId=appliedWorkflowVersionId; Date=date; Start=start; End=end; Hours=hours; Reason=reason.Trim(); CreatedAt=createdAt; Status=OvertimeRequestStatus.Submitted; }
    public Guid RequesterId { get; private set; } public Guid? AppliedOvertimePolicyVersionId { get; private set; } public Guid AppliedWorkflowVersionId{get;private set;} public DateOnly Date { get; private set; } public TimeOnly Start { get; private set; } public TimeOnly End { get; private set; } public decimal Hours { get; private set; } public string Reason { get; private set; } = string.Empty; public OvertimeRequestStatus Status { get; private set; } public DateTimeOffset CreatedAt { get; private set; }
    public void RequestInformation()
    {
        if (Status != OvertimeRequestStatus.Submitted)
            throw new DomainRuleException("OVERTIME_NOT_PENDING", "Chỉ yêu cầu đang chờ HR mới được yêu cầu bổ sung.");
        Status = OvertimeRequestStatus.InformationRequired;
        IncrementVersion();
    }

    public void Approve()
    {
        if (Status is not (OvertimeRequestStatus.Submitted or OvertimeRequestStatus.InformationRequired))
            throw new DomainRuleException("OVERTIME_NOT_PENDING", "Yêu cầu tăng ca không còn chờ HR xử lý.");
        Status = OvertimeRequestStatus.Approved;
        IncrementVersion();
    }

    public void Reject()
    {
        if (Status is not (OvertimeRequestStatus.Submitted or OvertimeRequestStatus.InformationRequired))
            throw new DomainRuleException("OVERTIME_NOT_PENDING", "Yêu cầu tăng ca không còn chờ HR xử lý.");
        Status = OvertimeRequestStatus.Rejected;
        IncrementVersion();
    }
    public void Resubmit(){if(Status!=OvertimeRequestStatus.InformationRequired)throw new DomainRuleException("OVERTIME_NOT_RETURNED","Chỉ yêu cầu cần bổ sung mới được gửi lại.");Status=OvertimeRequestStatus.Submitted;IncrementVersion();}
}
