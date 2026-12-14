using Hrm.Domain.Common;

namespace Hrm.Domain.Approvals;

public enum HrApprovalCategory { Overtime, Leave, AttendanceAdjustment, BusinessTrip, Expense, EmployeeUpdate }
public enum HrApprovalStatus { Pending, InformationRequired, Approved, Rejected }

public sealed class HrApprovalRequest : VersionedEntity
{
    private HrApprovalRequest() { }
    public HrApprovalRequest(Guid id, HrApprovalCategory category, Guid requesterId, string employeeName, string title, string payloadJson, DateTimeOffset createdAtUtc)
    { Id=id; Category=category; RequesterId=requesterId; EmployeeName=employeeName.Trim(); Title=title.Trim(); PayloadJson=payloadJson; CreatedAtUtc=createdAtUtc; Status=HrApprovalStatus.Pending; }
    public HrApprovalCategory Category { get; private set; }
    public Guid RequesterId { get; private set; }
    public string EmployeeName { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public HrApprovalStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public void Approve() => Status = HrApprovalStatus.Approved;
    public void Reject() => Status = HrApprovalStatus.Rejected;
    public void RequestInformation() => Status = HrApprovalStatus.InformationRequired;
}
