using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Api.Endpoints;

public static class AccountEndpoints
{
    public static RouteGroupBuilder MapAccountEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/accounts", (AccountUseCases useCases, int? take, string? search, string? status) =>
                Results.Ok(new { items = useCases.List(take ?? 200, search, status), hasMore = false }))
            .RequireAuthorization(CanonicalPermissions.AccountView);

        api.MapGet("/accounts/provision-candidates", (AccountUseCases useCases, int? take) =>
                Results.Ok(new { items = useCases.ProvisionCandidates(take ?? 200), hasMore = false }))
            .RequireAuthorization(CanonicalPermissions.AccountProvision);

        api.MapGet("/accounts/{id:guid}", (Guid id, AccountUseCases useCases) =>
                Results.Ok(useCases.Get(id)))
            .RequireAuthorization(CanonicalPermissions.AccountView);

        api.MapGet("/accounts/{id:guid}/history", async (
                Guid id, HrmDbContext db, CancellationToken cancellationToken) =>
            {
                if (!await db.IdentitiesSet.AsNoTracking().AnyAsync(item => item.Id == id, cancellationToken))
                    return Results.NotFound();
                var history = await db.ActivityHistorySet.AsNoTracking()
                    .Where(item => item.AggregateType == nameof(FictionalIdentity) && item.AggregateId == id)
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .ThenByDescending(item => item.Id)
                    .Select(item => new
                    {
                        item.Id,
                        item.Transition,
                        actor = item.Actor.ToString(),
                        item.CapabilityId,
                        item.SafeReason,
                        item.OccurredAtUtc,
                        item.CorrelationId
                    })
                    .ToListAsync(cancellationToken);
                return Results.Ok(new { items = history, hasMore = false });
            })
            .RequireAuthorization(CanonicalPermissions.AccountView);

        api.MapGet("/permissions", async (HrmDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(new
                {
                    items = await db.PermissionCatalog.AsNoTracking()
                        .OrderBy(item => item.CanonicalCode)
                        .Select(item => new
                        {
                            id = item.Id,
                            code = item.CanonicalCode,
                            capabilityId = item.CapabilityId,
                            version = item.CatalogVersion,
                            status = item.Lifecycle.ToString()
                        })
                        .ToListAsync(cancellationToken),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.PermissionCatalogView);

        api.MapGet("/access-context-catalog", async (HrmDbContext db, CancellationToken cancellationToken) =>
            {
                var profiles = await db.PermissionProfiles.AsNoTracking()
                    .Where(item => item.Lifecycle == LifecycleStatus.Active)
                    .OrderBy(item => item.CompatibleActor)
                    .ThenBy(item => item.Code)
                    .Select(item => new
                    {
                        item.Id,
                        item.Code,
                        item.ProfileVersion,
                        actor = item.CompatibleActor.ToString()
                    })
                    .ToListAsync(cancellationToken);
                var profileIds = profiles.Select(item => item.Id).ToArray();
                var profilePermissions = await (
                    from entry in db.PermissionProfileEntries.AsNoTracking()
                    join permission in db.PermissionCatalog.AsNoTracking()
                        on entry.PermissionId equals permission.Id
                    where profileIds.Contains(entry.ProfileId)
                    orderby permission.CanonicalCode
                    select new { entry.ProfileId, permission = permission.CanonicalCode })
                    .ToListAsync(cancellationToken);

                var scopes = await db.OrganizationScopeVersions.AsNoTracking()
                    .Where(item => item.Lifecycle == LifecycleStatus.Active)
                    .OrderByDescending(item => item.Revision)
                    .Select(item => new { item.Id, item.Code, item.Revision })
                    .ToListAsync(cancellationToken);
                var scopeIds = scopes.Select(item => item.Id).ToArray();
                var scopeNodes = await (
                    from scopeNode in db.OrganizationScopeNodesSet.AsNoTracking()
                    join node in db.OrganizationNodesSet.AsNoTracking()
                        on scopeNode.OrganizationNodeId equals node.Id
                    where scopeIds.Contains(scopeNode.ScopeVersionId)
                    orderby node.Name
                    select new
                    {
                        scopeNode.ScopeVersionId,
                        nodeId = node.Id,
                        node.Code,
                        node.Name
                    })
                    .ToListAsync(cancellationToken);

                return Results.Ok(new
                {
                    profiles = profiles.Select(profile => new
                    {
                        profile.Id,
                        profile.Code,
                        profile.ProfileVersion,
                        profile.actor,
                        permissions = profilePermissions
                            .Where(item => item.ProfileId == profile.Id)
                            .Select(item => item.permission)
                            .ToArray()
                    }),
                    scopes = scopes.Select(scope => new
                    {
                        scope.Id,
                        scope.Code,
                        scope.Revision,
                        nodes = scopeNodes.Where(node => node.ScopeVersionId == scope.Id)
                            .Select(node => new { node.nodeId, node.Code, node.Name })
                    })
                });
            })
            .RequireAuthorization(CanonicalPermissions.AccessContextView);

        api.MapGet("/iam/audit", async (
                DateOnly? from,
                DateOnly? to,
                string? actor,
                string? operation,
                Guid? scopeId,
                Guid? organizationNodeId,
                Guid? identityId,
                int? page,
                int? pageSize,
                HrmDbContext db,
                CancellationToken cancellationToken) =>
            {
                var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
                var fromDate = from ?? today.AddDays(-29);
                var toDate = to ?? today;
                if (toDate < fromDate)
                    return Results.BadRequest(new { code = "IAM_AUDIT_DATE_RANGE_INVALID", message = "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu." });
                if (toDate.DayNumber - fromDate.DayNumber > 365)
                    return Results.BadRequest(new { code = "IAM_AUDIT_DATE_RANGE_TOO_LARGE", message = "Khoảng tra cứu tối đa là 366 ngày." });
                if (!string.IsNullOrWhiteSpace(actor)
                    && !Enum.TryParse<ActorType>(actor, true, out _))
                    return Results.BadRequest(new { code = "IAM_AUDIT_ACTOR_INVALID", message = "Vai trò người thao tác không hợp lệ." });

                var fromUtc = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();
                var toUtc = new DateTimeOffset(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();
                var accessContexts = db.AccessContextsSet.AsNoTracking();
                if (scopeId is Guid requestedScopeId)
                    accessContexts = accessContexts.Where(item => item.ScopeVersionId == requestedScopeId);
                if (organizationNodeId is Guid requestedNodeId)
                    accessContexts = accessContexts.Where(item => item.OrganizationNodeId == requestedNodeId);
                if (identityId is Guid requestedIdentityId)
                    accessContexts = accessContexts.Where(item => item.IdentityId == requestedIdentityId);

                var contextRows = await accessContexts
                    .Select(item => new { item.Id, item.IdentityId })
                    .ToListAsync(cancellationToken);
                var contextIdentityById = contextRows.ToDictionary(item => item.Id, item => item.IdentityId);
                var contextIds = contextIdentityById.Keys.ToArray();
                var identityIds = contextIdentityById.Values.Distinct().ToArray();

                var query = db.ActivityHistorySet.AsNoTracking()
                    .Where(item => item.OccurredAtUtc >= fromUtc && item.OccurredAtUtc < toUtc)
                    .Where(item => item.AggregateType == nameof(FictionalIdentity)
                        || item.AggregateType == nameof(AccessContextAssignment)
                        || item.AggregateType == nameof(PermissionProfile)
                        || item.AggregateType == nameof(PermissionCatalogEntry));
                if (!string.IsNullOrWhiteSpace(actor)
                    && Enum.TryParse<ActorType>(actor, true, out var actorType))
                    query = query.Where(item => item.Actor == actorType);
                if (!string.IsNullOrWhiteSpace(operation))
                {
                    var term = operation.Trim();
                    query = query.Where(item =>
                        item.Transition.Contains(term)
                        || item.CapabilityId.Contains(term)
                        || item.AggregateType.Contains(term));
                }
                if (scopeId.HasValue || organizationNodeId.HasValue || identityId.HasValue)
                    query = query.Where(item =>
                        (item.AggregateType == nameof(AccessContextAssignment) && contextIds.Contains(item.AggregateId))
                        || (item.AggregateType == nameof(FictionalIdentity) && identityIds.Contains(item.AggregateId)));

                var currentPage = Math.Max(page ?? 1, 1);
                var currentPageSize = Math.Clamp(pageSize ?? 25, 1, 100);
                var totalCount = await query.CountAsync(cancellationToken);
                var rows = await query
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .ThenByDescending(item => item.Id)
                    .Skip((currentPage - 1) * currentPageSize)
                    .Take(currentPageSize)
                    .Select(item => new
                    {
                        item.Id,
                        item.OperationId,
                        item.CorrelationId,
                        item.ActorContextRevision,
                        item.Actor,
                        item.CapabilityId,
                        item.AggregateType,
                        item.AggregateId,
                        item.Transition,
                        item.SafeReason,
                        beforeSnapshot = item.AggregateType == nameof(AccessContextAssignment) ? item.BeforeSnapshot : null,
                        afterSnapshot = item.AggregateType == nameof(AccessContextAssignment) ? item.AfterSnapshot : null,
                        item.OccurredAtUtc
                    })
                    .ToListAsync(cancellationToken);

                var items = rows.Select(item => new
                {
                    item.Id,
                    item.OperationId,
                    item.CorrelationId,
                    item.ActorContextRevision,
                    actor = item.Actor.ToString(),
                    item.CapabilityId,
                    item.AggregateType,
                    item.AggregateId,
                    targetIdentityId = item.AggregateType == nameof(FictionalIdentity)
                        ? item.AggregateId
                        : contextIdentityById.GetValueOrDefault(item.AggregateId),
                    item.Transition,
                    item.SafeReason,
                    item.beforeSnapshot,
                    item.afterSnapshot,
                    item.OccurredAtUtc
                });
                return Results.Ok(new
                {
                    items,
                    page = currentPage,
                    pageSize = currentPageSize,
                    totalCount,
                    from = fromDate,
                    to = toDate,
                    hasMore = currentPage * currentPageSize < totalCount
                });
            })
            .RequireAuthorization(CanonicalPermissions.IamAuditView);

        api.MapPost("/accounts", async (
                ProvisionAccountRequest request,
                HttpContext http,
                AccountUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, request, false);
                var result = await useCases.ProvisionAsync(request.EmployeeId, envelope, cancellationToken);
                return Results.Created($"/api/hrm/v1/accounts/{result.Account.Id}", new
                {
                    account = result.Account,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AccountProvision);

        api.MapPost("/accounts/{id:guid}/lock", async (
                Guid id,
                AccountLifecycleRequest request,
                HttpContext http,
                AccountUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, request, true);
                var result = await useCases.LockAsync(id, request.Reason, envelope, cancellationToken);
                return Results.Ok(new { account = result.Account, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.AccountLock);

        api.MapPost("/accounts/{id:guid}/unlock", async (
                Guid id,
                AccountLifecycleRequest request,
                HttpContext http,
                AccountUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, request, true);
                var result = await useCases.UnlockAsync(id, request.Reason, envelope, cancellationToken);
                return Results.Ok(new { account = result.Account, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.AccountUnlock);

        api.MapPost("/accounts/{id:guid}/reset-password", async (
                Guid id,
                AccountLifecycleRequest request,
                HttpContext http,
                AccountUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, request, true);
                var result = await useCases.ResetPasswordAsync(
                    id, request.Reason, envelope, cancellationToken);
                return Results.Ok(new
                {
                    account = result.Account,
                    temporaryPassword = result.TemporaryPassword,
                    replay = result.TemporaryPassword is null,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AccountResetPassword);

        return api;
    }
}

public sealed record ProvisionAccountRequest(Guid EmployeeId);
public sealed record AccountLifecycleRequest(string Reason);
