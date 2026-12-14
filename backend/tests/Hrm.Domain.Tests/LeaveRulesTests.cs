using Hrm.Domain.Common;
using Hrm.Domain.Leave;

namespace Hrm.Domain.Tests;

public sealed class LeaveRulesTests
{
    [Fact]
    public void Hr_cannot_approve_before_manager()
    {
        var request = NewRequest();

        var error = Assert.Throws<DomainRuleException>(() =>
            request.ApplyHrDecision(LeaveDecisionAction.Approve));

        Assert.Equal("INVALID_LEAVE_STATE", error.Code);
    }

    [Fact]
    public void Required_route_is_manager_then_hr()
    {
        var request = NewRequest();

        request.ApplyManagerDecision(LeaveDecisionAction.Approve);
        request.ApplyHrDecision(LeaveDecisionAction.Approve);

        Assert.Equal(LeaveRequestStatus.Approved, request.Status);
        Assert.Equal(3, request.Version);
    }

    [Fact]
    public void Rejection_requires_reason()
    {
        var error = Assert.Throws<DomainRuleException>(() =>
            new LeaveDecision(
                Guid.NewGuid(),
                Guid.NewGuid(),
                LeaveDecisionStage.Manager,
                LeaveDecisionAction.Reject,
                1,
                Guid.NewGuid(),
                null,
                DateTimeOffset.UtcNow,
                Guid.NewGuid()));

        Assert.Equal("DECISION_REASON_REQUIRED", error.Code);
    }

    [Fact]
    public void Balance_deduction_cannot_go_below_zero()
    {
        var balance = new LeaveBalance(
            Guid.NewGuid(), Guid.NewGuid(), "Annual", 2);

        var error = Assert.Throws<DomainRuleException>(() =>
            balance.Deduct(3));

        Assert.Equal("INSUFFICIENT_LEAVE_BALANCE", error.Code);
        Assert.Equal(2, balance.AvailableQuantity);
    }

    [Fact]
    public void Information_required_can_be_edited_and_resubmitted()
    {
        var request = NewRequest();
        request.ApplyManagerDecision(LeaveDecisionAction.RequestInformation);

        request.EditReturned(
            "Annual",
            new DateOnly(2026, 8, 10),
            new DateOnly(2026, 8, 11),
            2,
            "Bổ sung lý do",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);

        Assert.Equal(LeaveRequestStatus.Submitted, request.Status);
    }

    private static LeaveRequest NewRequest() =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Annual",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 1),
            1,
            "Nghỉ phép",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);
}
