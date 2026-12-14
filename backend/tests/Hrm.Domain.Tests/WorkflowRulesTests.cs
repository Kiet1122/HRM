using Hrm.Domain.Common;
using Hrm.Domain.Workflow;

namespace Hrm.Domain.Tests;

public sealed class WorkflowRulesTests
{
    [Fact]
    public void Fixed_template_follows_configuration_lifecycle()
    {
        var version=new WorkflowVersion(Guid.NewGuid(),Guid.NewGuid(),1,new DateOnly(2026,8,1),null,"LEAVE_MANAGER_HR",480,480,60,true,"Tạo workflow",DateTimeOffset.UtcNow,"HR");
        version.Validate("checksum",DateTimeOffset.UtcNow,"HR");version.Approve(DateTimeOffset.UtcNow,"HR");version.Activate(new DateOnly(2026,8,17),DateTimeOffset.UtcNow,"HR");
        Assert.Equal(WorkflowLifecycle.Active,version.LifecycleStatus);
    }

    [Fact]
    public void Dynamic_template_is_rejected()
    {
        var error=Assert.Throws<DomainRuleException>(()=>new WorkflowVersion(Guid.NewGuid(),Guid.NewGuid(),1,new DateOnly(2026,8,1),null,"CUSTOM_SCRIPT",480,480,60,true,"Không hợp lệ",DateTimeOffset.UtcNow,"HR"));
        Assert.Equal("WORKFLOW_TEMPLATE_UNSUPPORTED",error.Code);
    }

    [Fact]
    public void Overtime_can_have_no_manager_sla()
    {
        var version=new WorkflowVersion(Guid.NewGuid(),Guid.NewGuid(),1,new DateOnly(2026,8,1),null,"OVERTIME_HR",0,480,60,true,"Tạo workflow OT",DateTimeOffset.UtcNow,"HR");
        Assert.Equal(0,version.ManagerSlaMinutes);
    }
}
