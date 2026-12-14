using Hrm.Domain.Common;
using Hrm.Domain.Payroll;

namespace Hrm.Domain.Tests;

public sealed class PayrollPeriodRulesTests
{
    [Fact]
    public void Period_follows_locked_lifecycle()
    {
        var period = new PayrollPeriod(Guid.NewGuid(), 2026, 8, 1, Guid.NewGuid(), DateTimeOffset.UtcNow, "HR");

        period.MarkSynchronized(DateTimeOffset.UtcNow, "HR");
        period.MarkCalculated(DateTimeOffset.UtcNow, "HR");
        period.StartReview(DateTimeOffset.UtcNow, "HR");
        period.FinalizePeriod(DateTimeOffset.UtcNow, "HR");

        Assert.Equal(PayrollPeriodLifecycle.Finalized, period.Status);
        Assert.NotNull(period.FinalizedAtUtc);
    }

    [Fact]
    public void Period_rejects_skipping_synchronization()
    {
        var period = new PayrollPeriod(Guid.NewGuid(), 2026, 8, 1, Guid.NewGuid(), DateTimeOffset.UtcNow, "HR");

        var error = Assert.Throws<DomainRuleException>(() => period.MarkCalculated(DateTimeOffset.UtcNow, "HR"));

        Assert.Equal("PAYROLL_PERIOD_STATE_INVALID", error.Code);
    }

    [Fact]
    public void Calculation_rejects_negative_net_pay()
    {
        var error = Assert.Throws<DomainRuleException>(() => new PayrollCalculation(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1_000_000m, 1_000_001m, DateTimeOffset.UtcNow));

        Assert.Equal("PAYROLL_NET_NEGATIVE", error.Code);
    }
}
