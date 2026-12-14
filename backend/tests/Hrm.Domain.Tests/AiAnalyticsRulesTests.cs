using Hrm.Domain.Analytics;
using Hrm.Domain.Common;

namespace Hrm.Domain.Tests;

public sealed class AiAnalyticsRulesTests
{
    [Fact]
    public void Use_case_kill_switch_requires_reason_and_changes_status()
    {
        var item = new AiUseCaseDefinition(Guid.NewGuid(), "ATTENDANCE_OT_ANOMALY", 1, "Phát hiện bất thường", "IsolationForest", 5, "Approved", "checksum");

        var error = Assert.Throws<DomainRuleException>(() => item.Suspend(""));
        Assert.Equal("AI_SUSPEND_REASON_REQUIRED", error.Code);

        item.Suspend("Dừng để kiểm tra dữ liệu");
        Assert.Equal("Suspended", item.Status);
    }

    [Fact]
    public void Suspended_model_can_be_reactivated_by_controlled_operation()
    {
        var item = new AiModelVersion(Guid.NewGuid(), "IF-TEST", 1, "IsolationForest", "attendance-v1", .5m, .1m, "eval-v1", "{}", "Suspended", "artifact");

        item.Activate();
        Assert.Equal("Active", item.Status);
    }
}
