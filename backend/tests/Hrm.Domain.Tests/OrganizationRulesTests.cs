using Hrm.Domain.Common;
using Hrm.Domain.Organization;

namespace Hrm.Domain.Tests;

public sealed class OrganizationRulesTests
{
    [Fact]
    public void Organization_node_rejects_self_parent()
    {
        var id = Guid.NewGuid();
        var error = Assert.Throws<DomainRuleException>(() =>
            new OrganizationNode(id, "OPS", "Vận hành", id, 1, new DateOnly(2026, 1, 1)));
        Assert.Equal("SELF_PARENT", error.Code);
    }

    [Fact]
    public void Direct_manager_rejects_self_management()
    {
        var employeeId = Guid.NewGuid();
        var error = Assert.Throws<DomainRuleException>(() =>
            new DirectManagerAssignment(
                Guid.NewGuid(), employeeId, employeeId,
                new DateOnly(2026, 1, 1), 1, "Thiết lập"));
        Assert.Equal("SELF_MANAGEMENT", error.Code);
    }

    [Fact]
    public void Organization_update_rejects_self_parent()
    {
        var node = new OrganizationNode(
            Guid.NewGuid(), "OPS", "Vận hành", null, 1, new DateOnly(2026, 1, 1));

        var error = Assert.Throws<DomainRuleException>(() =>
            node.Update("Vận hành", node.Id, 1, null));

        Assert.Equal("SELF_PARENT", error.Code);
    }

    [Fact]
    public void Closing_manager_assignment_preserves_history()
    {
        var assignment = new DirectManagerAssignment(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 1, 1), 1, "Thiết lập ban đầu");

        assignment.Close(new DateOnly(2026, 7, 24));

        Assert.False(assignment.IsCurrent);
        Assert.Equal(new DateOnly(2026, 7, 24), assignment.EffectiveTo);
    }
}
