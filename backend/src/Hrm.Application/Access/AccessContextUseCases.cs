using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using System.Text.Json;

namespace Hrm.Application.Access;

public sealed record ConfigureAccessContextCommand(
    ActorType Actor,
    Guid ProfileVersionId,
    Guid OrganizationNodeId,
    Guid ScopeVersionId);

public sealed record AccessContextResult(
    Guid IdentityId,
    ActorType Actor,
    Guid ProfileVersionId,
    Guid OrganizationNodeId,
    Guid ScopeVersionId,
    long Revision,
    bool Active);

public sealed class AccessContextUseCases(
    IHrmDbContext db,
    MutationSupport mutations)
{
    public IReadOnlyList<AccessContextResult> List(int take = 100) =>
        db.AccessContexts
            .OrderByDescending(context => context.ValidFromUtc)
            .Take(Math.Clamp(take, 1, 100))
            .Select(ToResult)
            .ToList();

    public AccessContextResult? Get(Guid identityId) =>
        db.AccessContexts
            .Where(context => context.IdentityId == identityId)
            .OrderByDescending(context => context.Revision)
            .Select(ToResult)
            .FirstOrDefault();

    public async Task<(AccessContextResult Context, MutationReceipt Receipt)> ConfigureAsync(
        Guid identityId,
        ConfigureAccessContextCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var actorContext = mutations.Context;
        if (actorContext.Actor == ActorType.Admin
            && actorContext.IdentityId == identityId
            && command.Actor != ActorType.Admin)
            throw new UseCaseException(
                FailureKind.Validation,
                "SELF_PRIVILEGE_ESCALATION_FORBIDDEN",
                "Admin không thể tự gán cho mình Access Context nghiệp vụ.");

        var replay = mutations.FindReplay("access-context.configure", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayContext = Get(identityId)
                ?? throw new UseCaseException(FailureKind.Conflict, "ACCESS_CONTEXT_REPLAY_UNAVAILABLE", "Không tìm thấy ngữ cảnh quyền đã xử lý.");
            return (replayContext, MutationSupport.ReplayReceipt(replay, replayContext.Revision));
        }

        var identity = Guard.Available(db.Identities.SingleOrDefault(item => item.Id == identityId));
        if (!identity.IsActive)
            throw Unavailable();
        var profile = Guard.Available(db.PermissionProfiles.SingleOrDefault(
            item => item.Id == command.ProfileVersionId));
        if (profile.CompatibleActor != command.Actor
            || profile.Lifecycle != LifecycleStatus.Active)
            throw new UseCaseException(
                FailureKind.Validation,
                "PROFILE_ACTOR_INCOMPATIBLE",
                "Profile không hoạt động hoặc không tương thích với actor.");
        if (!db.OrganizationNodes.Any(node => node.Id == command.OrganizationNodeId))
            throw Unavailable();
        var scope = Guard.Available(db.OrganizationScopeVersions.SingleOrDefault(
            item => item.Id == command.ScopeVersionId));
        if (!scope.IsActive || !db.OrganizationScopeNodes.Any(
                item => item.ScopeVersionId == scope.Id
                        && item.OrganizationNodeId == command.OrganizationNodeId))
            throw new UseCaseException(
                FailureKind.Validation,
                "INVALID_SCOPE",
                "Scope không hoạt động hoặc không chứa nút tổ chức đã chọn.");

        var currentRevision = db.AccessContexts
            .Where(item => item.IdentityId == identityId)
            .Select(item => item.Revision)
            .ToList()
            .DefaultIfEmpty(0)
            .Max();
        if (envelope.ExpectedVersion is long expected)
            Guard.ExpectedVersion(expected, currentRevision);
        var assignment = new AccessContextAssignment(
            Guid.NewGuid(),
            identityId,
            command.Actor,
            command.ProfileVersionId,
            command.OrganizationNodeId,
            command.ScopeVersionId,
            currentRevision + 1,
            DateTimeOffset.UtcNow);
        var previous = db.AccessContexts
            .Where(item => item.IdentityId == identityId && item.IsActive)
            .OrderByDescending(item => item.Revision)
            .FirstOrDefault();

        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(assignment);
            var receipt = mutations.RecordCommit(
                "access-context.configure",
                "CAP-REQ-002",
                nameof(AccessContextAssignment),
                assignment.Id,
                assignment.Revision,
                "Configured",
                envelope,
                ["access-contexts", $"access-context:{identityId}"],
                beforeSnapshot: Snapshot(previous),
                afterSnapshot: Snapshot(assignment));
            await Task.CompletedTask;
            return (ToResult(assignment), receipt);
        }, cancellationToken);
    }

    public async Task<(AccessContextResult Context, MutationReceipt Receipt)> ActivateAsync(
        Guid identityId,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("access-context.activate", envelope);
        if (replay is not null)
        {
            var replayContext = Get(identityId)
                ?? throw new UseCaseException(FailureKind.Conflict, "ACCESS_CONTEXT_REPLAY_UNAVAILABLE", "Không tìm thấy ngữ cảnh quyền đã xử lý.");
            return (replayContext, MutationSupport.ReplayReceipt(replay, replayContext.Revision));
        }
        var target = Guard.Available(db.AccessContexts
            .Where(item => item.IdentityId == identityId)
            .OrderByDescending(item => item.Revision)
            .FirstOrDefault());
        if (envelope.ExpectedVersion is long expected)
            Guard.ExpectedVersion(expected, target.Revision);
        if (!db.PermissionProfiles.Any(profile =>
                profile.Id == target.ProfileId
                && profile.CompatibleActor == target.Actor
                && profile.Lifecycle == LifecycleStatus.Active))
            throw new UseCaseException(
                FailureKind.Conflict,
                "AUTHORITY_INVALID",
                "Không thể kích hoạt ngữ cảnh chưa hợp lệ.");

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var activeContexts = db.AccessContexts.Where(item =>
                    item.IdentityId == identityId && item.IsActive && item.Id != target.Id)
                .ToList();
            foreach (var active in activeContexts)
                active.Supersede(DateTimeOffset.UtcNow);
            // The database enforces one active context per identity with a filtered unique index.
            // Persist superseding revisions before activating the new revision, inside the same
            // transaction, so SQL Server never observes two active rows for the identity.
            await db.SaveChangesAsync(token);
            target.Activate();
            var receipt = mutations.RecordCommit(
                "access-context.activate",
                "CAP-REQ-002",
                nameof(AccessContextAssignment),
                target.Id,
                target.Revision,
                "Activated",
                envelope,
                ["current-context", "protected-projections"],
                beforeSnapshot: JsonSerializer.Serialize(new
                {
                    identityId,
                    activeContexts = activeContexts.Select(Snapshot).ToArray(),
                    target = Snapshot(target)
                }),
                afterSnapshot: JsonSerializer.Serialize(new
                {
                    identityId,
                    activeContext = Snapshot(target)
                }));
            await Task.CompletedTask;
            return (ToResult(target), receipt);
        }, cancellationToken);
    }

    private static AccessContextResult ToResult(AccessContextAssignment context) =>
        new(
            context.IdentityId,
            context.Actor,
            context.ProfileId,
            context.OrganizationNodeId,
            context.ScopeVersionId,
            context.Revision,
            context.IsActive);

    private static string? Snapshot(AccessContextAssignment? context) => context is null
        ? null
        : JsonSerializer.Serialize(new
        {
            context.IdentityId,
            actor = context.Actor.ToString(),
            context.ProfileId,
            context.OrganizationNodeId,
            context.ScopeVersionId,
            context.Revision,
            context.IsActive
        });

    private static UseCaseException Unavailable() =>
        new(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Không thể cung cấp tài nguyên này.");
}
