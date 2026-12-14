using Hrm.Application.Access;
using Hrm.Application.Calendar;

namespace Hrm.Api.Endpoints;

public static class CalendarEndpoints
{
    public static void MapCalendarEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/calendars/years/{year:int}", (short year, CalendarUseCases useCases) => Results.Ok(new { items = useCases.List(year) }))
            .RequireAuthorization(CanonicalPermissions.CalendarView);
        api.MapGet("/calendar-versions/{id:guid}", (Guid id, CalendarUseCases useCases) => Results.Ok(useCases.Get(id)))
            .RequireAuthorization(CanonicalPermissions.CalendarView);
        api.MapGet("/calendar-versions/{id:guid}/history", async (Guid id, CalendarUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.History(id, ct)))
            .RequireAuthorization(CanonicalPermissions.CalendarViewHistory);
        api.MapGet("/calendar/resolve", async (DateOnly date, Guid? versionId, CalendarUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.Resolve(date, versionId, ct)))
            .RequireAuthorization(CanonicalPermissions.CalendarView);
        api.MapGet("/calendar/audit", (DateTimeOffset? from, DateTimeOffset? to, CalendarUseCases useCases) => Results.Ok(useCases.Audit(from, to)))
            .RequireAuthorization(CanonicalPermissions.CalendarViewAudit);
        api.MapPost("/calendars/years/{year:int}/versions", async (short year, CreateCalendarVersionCommand command, HttpContext http, CalendarUseCases useCases, CancellationToken ct) =>
        {
            command = command with { Year = year };
            var envelope = CommandEnvelopeFactory.Create(http, command, false);
            return Results.Created("/api/hrm/v1/calendar-versions", await useCases.CreateAsync(command, envelope, ct));
        }).RequireAuthorization(CanonicalPermissions.CalendarCreate);
        api.MapPost("/calendar-versions/{id:guid}/validate", async (Guid id, HttpContext http, CalendarUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, new { id }, false);
            return Results.Ok(await useCases.ValidateAsync(id, envelope, ct));
        }).RequireAuthorization(CanonicalPermissions.CalendarValidate);
        api.MapPost("/calendar-versions/{id:guid}/publish", async (Guid id, CalendarActionCommand command, HttpContext http, CalendarUseCases useCases, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            return Results.Ok(await useCases.PublishAsync(id, command, envelope, ct));
        }).RequireAuthorization(CanonicalPermissions.CalendarPublish);
        api.MapPut("/calendar-versions/{id:guid}/days/{date}", async (Guid id, DateOnly date, CalendarDayCommand command, HttpContext http, CalendarUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.UpsertDayAsync(id,date,command,CommandEnvelopeFactory.Create(http,command,true),ct)))
            .RequireAuthorization(CanonicalPermissions.CalendarUpdateDraft);
        api.MapPost("/calendar-versions/{id:guid}/days/{date}/remove", async (Guid id, DateOnly date, CalendarActionCommand command, HttpContext http, CalendarUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.RemoveDayAsync(id,date,command,CommandEnvelopeFactory.Create(http,command,true),ct)))
            .RequireAuthorization(CanonicalPermissions.CalendarUpdateDraft);
        api.MapPost("/calendar-versions/{id:guid}/revisions", async (Guid id, CalendarActionCommand command, HttpContext http, CalendarUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.CreateRevisionAsync(id,command,CommandEnvelopeFactory.Create(http,command,false),ct)))
            .RequireAuthorization(CanonicalPermissions.CalendarCreateRevision);
        api.MapPost("/calendar-versions/{id:guid}/impact-preview", (Guid id, CalendarImpactCommand command, CalendarUseCases useCases) => Results.Ok(useCases.Preview(id,command)))
            .RequireAuthorization(CanonicalPermissions.CalendarPreviewImpact);
    }
}
