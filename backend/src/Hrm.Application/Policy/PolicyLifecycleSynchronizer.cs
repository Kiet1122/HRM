using Hrm.Application.Abstractions;
using Hrm.Domain.Access;
using Hrm.Domain.History;
using Hrm.Domain.Policy;

namespace Hrm.Application.Policy;

/// <summary>
/// Applies date-driven policy lifecycle transitions. The operation is idempotent:
/// already transitioned versions are ignored and every transition is audited.
/// </summary>
public sealed class PolicyLifecycleSynchronizer(IHrmDbContext db)
{
    private const string SystemActor = "system:policy-lifecycle";

    public async Task<int> SynchronizeAsync(
        DateOnly businessDate,
        DateTimeOffset occurredAtUtc,
        CancellationToken cancellationToken = default)
    {
        var changed = 0;

        var expired = db.PolicyVersions
            .Where(version => version.LifecycleStatus == PolicyLifecycle.Active
                && version.EffectiveTo != null
                && version.EffectiveTo < businessDate)
            .ToList();
        foreach (var version in expired)
        {
            version.Expire(occurredAtUtc, SystemActor);
            AddAudit(version, "PolicyExpired", occurredAtUtc);
            changed++;
        }

        var ready = db.PolicyVersions
            .Where(version => version.LifecycleStatus == PolicyLifecycle.Approved
                && version.EffectiveFrom <= businessDate)
            .OrderBy(version => version.EffectiveFrom)
            .ToList();
        foreach (var version in ready)
        {
            if (HasOverlap(version))
                continue;

            version.Activate(businessDate, occurredAtUtc, SystemActor);
            AddAudit(version, "PolicyActivated", occurredAtUtc);
            changed++;
        }

        if (changed > 0)
            await db.SaveChangesAsync(cancellationToken);
        return changed;
    }

    private bool HasOverlap(PolicyVersion candidate)
    {
        var versions = db.PolicyVersions
            .Where(version => version.Id != candidate.Id
                && version.PolicyId == candidate.PolicyId
                && version.LifecycleStatus != PolicyLifecycle.Rejected
                && version.LifecycleStatus != PolicyLifecycle.Cancelled
                && version.LifecycleStatus != PolicyLifecycle.Expired
                && version.LifecycleStatus != PolicyLifecycle.Suspended)
            .ToList();
        return versions.Any(existing =>
            existing.EffectiveFrom <= (candidate.EffectiveTo ?? DateOnly.MaxValue)
            && candidate.EffectiveFrom <= (existing.EffectiveTo ?? DateOnly.MaxValue));
    }

    private void AddAudit(
        PolicyVersion version,
        string transition,
        DateTimeOffset occurredAtUtc)
    {
        db.Add(new ActivityHistoryEntry(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid().ToString(),
            0,
            ActorType.Admin,
            "policy.lifecycle",
            nameof(PolicyVersion),
            version.Id,
            transition,
            "Tự động theo ngày hiệu lực chính sách.",
            occurredAtUtc,
            null,
            $"{{\"status\":\"{version.LifecycleStatus}\",\"version\":{version.Version}}}"));
    }
}
