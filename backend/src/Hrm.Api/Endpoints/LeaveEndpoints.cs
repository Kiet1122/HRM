using Hrm.Application.Access;
using Hrm.Application.Leave;
using Hrm.Domain.Leave;

namespace Hrm.Api.Endpoints;

public static class LeaveEndpoints
{
    public static RouteGroupBuilder MapLeaveEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/leave/me/requests", (LeaveUseCases useCases, int? pageSize) =>
                Results.Ok(new
                {
                    items = useCases.ListOwn(pageSize ?? 25),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.LeaveViewSelf);

        api.MapGet("/leave/me/balances", (LeaveUseCases useCases) =>
                Results.Ok(new
                {
                    items = useCases.ListOwnBalances(),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.LeaveViewSelf);

        api.MapPost("/leave/me/requests", async (
                SubmitLeaveCommand command,
                HttpContext http,
                LeaveUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.SubmitAsync(
                    command, envelope, cancellationToken);
                return Results.Created(
                    $"/api/hrm/v1/leave/me/requests/{result.Request.Id}",
                    new { request = result.Request, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.LeaveSubmit);

        api.MapGet("/leave/me/requests/{requestId:guid}", (
                Guid requestId,
                LeaveUseCases useCases) =>
                Results.Ok(useCases.GetOwn(requestId)))
            .RequireAuthorization(CanonicalPermissions.LeaveViewSelf);

        api.MapPatch("/leave/me/requests/{requestId:guid}", async (
                Guid requestId,
                SubmitLeaveCommand command,
                HttpContext http,
                LeaveUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.EditReturnedAsync(
                    requestId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    request = result.Request,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.LeaveEditReturned);

        api.MapPost("/leave/me/requests/{requestId:guid}/cancel", async (
                Guid requestId,
                HttpContext http,
                LeaveUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var command = new { requestId, action = "cancel" };
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.CancelAsync(
                    requestId, envelope, cancellationToken);
                return Results.Ok(new
                {
                    request = result.Request,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.LeaveCancelPending);

        api.MapGet("/leave/requests", (
                LeaveRequestStatus? status,
                int? pageSize,
                LeaveUseCases useCases) =>
                Results.Ok(new
                {
                    items = useCases.ListScoped(status, pageSize ?? 25),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.LeaveViewScope);

        api.MapGet("/leave/requests/{requestId:guid}", (
                Guid requestId,
                LeaveUseCases useCases) =>
                Results.Ok(useCases.GetScoped(requestId)))
            .RequireAuthorization(CanonicalPermissions.LeaveViewScope);

        api.MapPost("/leave/requests/{requestId:guid}/manager-decision", async (
                Guid requestId,
                LeaveDecisionCommand command,
                HttpContext http,
                LeaveUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ManagerDecideAsync(
                    requestId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    request = result.Request,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.LeaveApproveManager);

        api.MapPost("/leave/requests/{requestId:guid}/hr-decision", async (
                Guid requestId,
                LeaveDecisionCommand command,
                HttpContext http,
                LeaveUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.HrDecideAsync(
                    requestId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    request = result.Request,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.LeaveApproveHr);

        api.MapGet("/leave/balances", (LeaveUseCases useCases, int? pageSize) =>
                Results.Ok(new
                {
                    items = useCases.ListBalances(pageSize ?? 25),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.LeaveManageBalance);

        return api;
    }
}
