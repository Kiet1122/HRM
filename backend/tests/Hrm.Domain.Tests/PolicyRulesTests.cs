using Hrm.Domain.Policy;
using Hrm.Domain.Common;
using PolicyDefinition = Hrm.Domain.Policy.Policy;

namespace Hrm.Domain.Tests;

public sealed class PolicyRulesTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 8, 13, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Future_version_is_approved_until_effective_date_then_activates_and_expires()
    {
        var policy = new PolicyDefinition(Guid.NewGuid(), "ATT-TEST-001", "Attendance test", PolicyTypes.Attendance, Now, "hr");
        var version = new PolicyVersion(
            Guid.NewGuid(), policy.Id, 1, "ATT-001", new DateOnly(2026, 9, 1),
            new DateOnly(2026, 9, 30), "test", Now, "hr");

        version.Submit(Now, "hr");
        version.Approve(Now, "hr");
        version.Publish(new DateOnly(2026, 8, 13), Now, "hr");
        Assert.Equal(PolicyLifecycle.Approved, version.LifecycleStatus);

        version.Activate(new DateOnly(2026, 9, 1), Now, "system:policy-lifecycle");
        Assert.Equal(PolicyLifecycle.Active, version.LifecycleStatus);

        version.Expire(Now, "system:policy-lifecycle");
        Assert.Equal(PolicyLifecycle.Expired, version.LifecycleStatus);
    }

    [Fact]
    public void Active_version_cannot_be_edited_directly()
    {
        var version = new PolicyVersion(
            Guid.NewGuid(), Guid.NewGuid(), 1, "OT-001", new DateOnly(2026, 8, 1),
            null, "test", Now, "hr");
        version.Submit(Now, "hr");
        version.Approve(Now, "hr");
        version.Publish(new DateOnly(2026, 8, 13), Now, "hr");

        var exception = Assert.Throws<DomainRuleException>(() => version.UpdateDraft(
            "OT-001", new DateOnly(2026, 8, 1), null, "attempt", null, Now, "hr"));

        Assert.Equal("POLICY_VERSION_IMMUTABLE", exception.Code);
    }

    [Fact]
    public void Suspended_version_can_reactivate_before_expiry()
    {
        var version = new PolicyVersion(
            Guid.NewGuid(), Guid.NewGuid(), 1, "LEAVE-001", new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 31), "test", Now, "hr");
        version.Submit(Now, "hr");
        version.Approve(Now, "hr");
        version.Publish(new DateOnly(2026, 8, 13), Now, "hr");
        version.Suspend(Now, "hr", "Tạm ngưng kiểm thử");
        version.Reactivate(new DateOnly(2026, 8, 20), Now, "hr");

        Assert.Equal(PolicyLifecycle.Active, version.LifecycleStatus);
    }
}
