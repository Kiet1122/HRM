using Hrm.Application.Access;
using Hrm.Application.Notifications;

namespace Hrm.Api.Endpoints;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/notifications/me", (
            int? pageSize, string? readState, string? severity,
            string? sourceType, string? search, DateOnly? from, DateOnly? to,
            string? audienceActor,
            NotificationUseCases useCases) => Results.Ok(useCases.List(
                pageSize ?? 50, readState, severity, sourceType, search, from, to, audienceActor)))
            .RequireAuthorization(CanonicalPermissions.NotificationViewSelf);
        api.MapGet("/notifications/me/unread-count", (string? audienceActor, NotificationUseCases useCases) =>
                Results.Ok(useCases.UnreadCount(audienceActor)))
            .RequireAuthorization(CanonicalPermissions.NotificationViewSelf);
        api.MapGet("/notifications/me/{id:guid}", (Guid id, string? audienceActor, NotificationUseCases useCases) =>
                Results.Ok(useCases.Get(id, audienceActor)))
            .RequireAuthorization(CanonicalPermissions.NotificationViewSelf);
        api.MapPost("/notifications/me/{id:guid}/read", async (
            Guid id, string? audienceActor, HttpContext http, NotificationUseCases useCases,
            CancellationToken ct) => Results.Ok(await useCases.MarkAsync(
                id, true, CommandEnvelopeFactory.Create(http, new { id, audienceActor }, false), ct, audienceActor)))
            .RequireAuthorization(CanonicalPermissions.NotificationMarkSelf);
        api.MapPost("/notifications/me/{id:guid}/unread", async (
            Guid id, string? audienceActor, HttpContext http, NotificationUseCases useCases,
            CancellationToken ct) => Results.Ok(await useCases.MarkAsync(
                id, false, CommandEnvelopeFactory.Create(http, new { id, audienceActor }, false), ct, audienceActor)))
            .RequireAuthorization(CanonicalPermissions.NotificationMarkSelf);
        api.MapPost("/notifications/me/read-all", async (
            string? audienceActor, HttpContext http, NotificationUseCases useCases, CancellationToken ct) =>
                Results.Ok(await useCases.ReadAllAsync(
                    CommandEnvelopeFactory.Create(http, new { all = true, audienceActor }, false), ct, audienceActor)))
            .RequireAuthorization(CanonicalPermissions.NotificationMarkSelf);
        api.MapPost("/notifications/broadcast", async (
            BroadcastNotificationCommand command,
            HttpContext http,
            NotificationUseCases useCases,
            CancellationToken ct) => Results.Ok(await useCases.BroadcastAsync(
                command, CommandEnvelopeFactory.Create(http, command, false), ct)))
            .RequireAuthorization(CanonicalPermissions.NotificationBroadcast);
        api.MapGet("/notification-deliveries", (int? pageSize, NotificationUseCases useCases) =>
                Results.Ok(useCases.Deliveries(pageSize ?? 50)))
            .RequireAuthorization(CanonicalPermissions.NotificationDeliveryView);
        api.MapPost("/notification-dead-letters/{id:guid}/retry", async (
            Guid id, HttpContext http, NotificationUseCases useCases,
            CancellationToken ct) => Results.Ok(await useCases.RetryAsync(
                id, CommandEnvelopeFactory.Create(http, new { id }, false), ct)))
            .RequireAuthorization(CanonicalPermissions.NotificationDeliveryRetry);
    }
}
