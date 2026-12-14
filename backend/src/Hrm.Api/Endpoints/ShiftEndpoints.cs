using Hrm.Application.Access;
using Hrm.Application.Attendance;
using Hrm.Application.Common;
using Hrm.Domain.Attendance;
using Hrm.Infrastructure.Persistence;

namespace Hrm.Api.Endpoints;

public static class ShiftEndpoints
{
    public static void MapShiftEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/shifts", (ShiftUseCases useCases, string? search, WorkShiftStatus? status) =>
                Results.Ok(new { items = useCases.ListShifts(search, status), hasMore = false }))
            .RequireAuthorization(CanonicalPermissions.ShiftView);

        api.MapGet("/shifts/{id:guid}", (Guid id, ShiftUseCases useCases) =>
                Results.Ok(useCases.GetShift(id)))
            .RequireAuthorization(CanonicalPermissions.ShiftView);

        api.MapGet("/shifts/{id:guid}/history", (Guid id, HrmDbContext db) =>
                Results.Ok(new
                {
                    items = db.ActivityHistorySet.Where(item => item.AggregateId == id)
                        .OrderByDescending(item => item.OccurredAtUtc).ToList()
                }))
            .RequireAuthorization(CanonicalPermissions.ShiftViewHistory);

        api.MapPost("/shifts", async (CreateShiftCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, false);
            var result = await useCases.CreateShiftAsync(command, envelope, ct);
            return Results.Created($"/api/hrm/v1/shifts/{result.Shift.Id}", new { shift = result.Shift, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftCreate);

        api.MapPost("/shifts/{id:guid}/versions", async (Guid id, CreateShiftVersionCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.CreateVersionAsync(id, command, envelope, ct);
            return Results.Ok(new { shift = result.Shift, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftUpdate);

        api.MapPost("/shifts/{id:guid}/inactivate", async (Guid id, ShiftLifecycleCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.InactivateShiftAsync(id, command, envelope, ct);
            return Results.Ok(new { shift = result.Shift, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftInactivate);

        api.MapPost("/shifts/{id:guid}/reactivate", async (Guid id, ShiftLifecycleCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.ReactivateShiftAsync(id, command, envelope, ct);
            return Results.Ok(new { shift = result.Shift, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftReactivate);

        api.MapGet("/shift-schedules", (ShiftUseCases useCases, Guid? organizationNodeId, ShiftScheduleStatus? status) =>
                Results.Ok(new { items = useCases.ListSchedules(organizationNodeId, status), hasMore = false }))
            .RequireAuthorization(CanonicalPermissions.ShiftScheduleView);

        api.MapGet("/shift-schedules/{id:guid}", (Guid id, ShiftUseCases useCases) =>
                Results.Ok(useCases.GetSchedule(id)))
            .RequireAuthorization(CanonicalPermissions.ShiftScheduleView);

        api.MapGet("/shift-schedules/{id:guid}/history", (Guid id, ShiftUseCases useCases, HrmDbContext db) =>
            {
                _ = useCases.GetSchedule(id);
                return Results.Ok(new
                {
                    items = db.ActivityHistorySet.Where(item => item.AggregateId == id)
                        .OrderByDescending(item => item.OccurredAtUtc).ToList()
                });
            })
            .RequireAuthorization(CanonicalPermissions.ShiftViewHistory);

        api.MapGet("/shift-schedules/resolve", (Guid employeeId, DateOnly businessDate, ShiftUseCases useCases) =>
                Results.Ok(useCases.Resolve(employeeId, businessDate)))
            .RequireAuthorization(CanonicalPermissions.ShiftScheduleView);

        api.MapPost("/shift-schedules", async (CreateShiftScheduleCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, false);
            var result = await useCases.CreateScheduleAsync(command, envelope, ct);
            return Results.Created($"/api/hrm/v1/shift-schedules/{result.Schedule.Id}", new { schedule = result.Schedule, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftScheduleCreate);

        api.MapPost("/shift-schedules/{id:guid}/versions", async (Guid id, CreateShiftScheduleCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.CreateScheduleVersionAsync(id, command, envelope, ct);
            return Results.Ok(new { schedule = result.Schedule, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftScheduleUpdate);

        api.MapPost("/shift-schedules/{id:guid}/inactivate", async (Guid id, ShiftLifecycleCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.InactivateScheduleAsync(id, command, envelope, ct);
            return Results.Ok(new { schedule = result.Schedule, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftScheduleInactivate);

        api.MapPost("/shift-schedules/{id:guid}/reactivate", async (Guid id, ShiftLifecycleCommand command, HttpContext http, ShiftUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.ReactivateScheduleAsync(id, command, envelope, ct);
            return Results.Ok(new { schedule = result.Schedule, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.ShiftScheduleReactivate);
    }
}
