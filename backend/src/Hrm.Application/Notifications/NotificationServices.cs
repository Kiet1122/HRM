using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.History;
using Hrm.Domain.Notifications;

namespace Hrm.Application.Notifications;

public sealed class NotificationOutboxWriter(IHrmDbContext db)
{
    public void EnqueueForEmployee(
        Guid recipientEmployeeId,
        string eventType,
        string sourceType,
        Guid sourceId,
        long sourceVersion,
        string templateCode,
        IReadOnlyDictionary<string, string> variables,
        string severity,
        string routeKey,
        object routeParameters,
        string correlationId,
        ActorType audienceActor = ActorType.Employee)
    {
        var eventId = StableEventId(
            $"{eventType}|{sourceType}|{sourceId:N}|{sourceVersion}|{recipientEmployeeId:N}|{templateCode}");
        if (db.NotificationOutboxMessages.Any(item =>
            item.EventId == eventId
            && item.RecipientEmployeeId == recipientEmployeeId
            && item.AudienceActor == audienceActor
            && item.TemplateCode == templateCode)) return;
        db.Add(new NotificationOutboxMessage(
            Guid.NewGuid(), eventId, eventType, sourceType, sourceId,
            recipientEmployeeId, templateCode, JsonSerializer.Serialize(variables),
            severity, routeKey, JsonSerializer.Serialize(routeParameters),
            correlationId, DateTimeOffset.UtcNow, audienceActor));
    }

    public void EnqueueForHr(
        string eventType,
        string sourceType,
        Guid sourceId,
        long sourceVersion,
        string templateCode,
        IReadOnlyDictionary<string, string> variables,
        string severity,
        string routeKey,
        object routeParameters,
        string correlationId)
    {
        var employeeIds = (
            from assignment in db.AccessContexts
            join identity in db.Identities on assignment.IdentityId equals identity.Id
            where assignment.IsActive && assignment.Actor == ActorType.HR
                && identity.IsActive && !identity.IsLocked && identity.EmployeeId != null
            select identity.EmployeeId!.Value).Distinct().ToList();
        foreach (var employeeId in employeeIds)
            EnqueueForEmployee(
                employeeId, eventType, sourceType, sourceId, sourceVersion,
                templateCode, variables, severity, routeKey, routeParameters,
                correlationId, ActorType.HR);
    }

    private static Guid StableEventId(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return new Guid(bytes[..16]);
    }
}

public sealed class NotificationOutboxProcessor(IHrmDbContext db)
{
    public async Task<object> ProcessAsync(int take, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var messages = db.NotificationOutboxMessages
            .Where(item => (item.Status == "Pending" || item.Status == "Failed")
                && (item.NextAttemptAtUtc == null || item.NextAttemptAtUtc <= now))
            .OrderBy(item => item.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 100))
            .ToList();
        var delivered = 0;
        var failed = 0;
        foreach (var message in messages)
        {
            try
            {
                Process(message, now);
                message.Complete(now);
                delivered++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                var deadLetter = message.AttemptCount >= 4;
                message.Fail("NOTIFICATION_DELIVERY_FAILED", now.AddMinutes(
                    Math.Min(60, Math.Pow(2, message.AttemptCount + 1))), deadLetter);
                if (deadLetter && !db.NotificationDeadLetters.Any(item =>
                    item.OutboxMessageId == message.Id))
                    db.Add(new NotificationDeadLetter(
                        Guid.NewGuid(), message.Id, message.EventId,
                        "NOTIFICATION_DELIVERY_FAILED", now));
                failed++;
            }
        }
        await db.SaveChangesAsync(ct);
        return new { examined = messages.Count, delivered, failed };
    }

    private void Process(NotificationOutboxMessage message, DateTimeOffset now)
    {
        var identity = message.AudienceActor == ActorType.Employee
            ? db.Identities.SingleOrDefault(item => item.EmployeeId == message.RecipientEmployeeId
                && item.IsActive && !item.IsLocked)
            : (from item in db.Identities
               join context in db.AccessContexts on item.Id equals context.IdentityId
               where item.EmployeeId == message.RecipientEmployeeId
                   && item.IsActive && !item.IsLocked
                   && context.IsActive && context.Actor == message.AudienceActor
               select item).FirstOrDefault();
        if (identity is null)
            throw new UseCaseException(
                FailureKind.Conflict, "NOTIFICATION_RECIPIENT_UNAVAILABLE",
                "Tài khoản người nhận không khả dụng.");
        var template = db.NotificationTemplates.SingleOrDefault(item =>
            item.Code == message.TemplateCode && item.Status == "Published")
            ?? throw new UseCaseException(
                FailureKind.Conflict, "NOTIFICATION_TEMPLATE_INVALID",
                "Không tìm thấy template thông báo đã phát hành.");
        if (db.Notifications.Any(item => item.EventId == message.EventId
            && item.RecipientIdentityId == identity.Id
            && item.AudienceActor == message.AudienceActor
            && item.TemplateCode == template.Code
            && item.TemplateVersion == template.TemplateVersion)) return;
        var variables = JsonSerializer.Deserialize<Dictionary<string, string>>(
            message.VariablesJson) ?? [];
        var allowed = JsonSerializer.Deserialize<string[]>(template.AllowedVariablesJson) ?? [];
        if (variables.Keys.Any(key => !allowed.Contains(key, StringComparer.Ordinal)))
            throw new UseCaseException(
                FailureKind.Validation, "NOTIFICATION_TEMPLATE_INVALID",
                "Biến template không nằm trong danh sách cho phép.");
        var title = Render(template.TitleTemplate, variables);
        var body = Render(template.BodyTemplate, variables);
        var notification = new Notification(
            Guid.NewGuid(), identity.Id, message.EventId, message.EventType,
            message.SourceType, message.SourceId, template.Code,
            template.TemplateVersion, title, body, message.Severity,
            message.RouteKey, message.RouteParametersJson, now, now.AddDays(180),
            message.AudienceActor);
        var delivery = new NotificationDelivery(Guid.NewGuid(), notification.Id, now);
        delivery.Deliver(now);
        db.Add(notification);
        db.Add(delivery);
    }

    private static string Render(
        string template, IReadOnlyDictionary<string, string> variables)
    {
        var result = template;
        foreach (var variable in variables)
            result = result.Replace(
                $"{{{variable.Key}}}", variable.Value,
                StringComparison.Ordinal);
        if (result.Contains('{') || result.Contains('}'))
            throw new UseCaseException(
                FailureKind.Validation, "NOTIFICATION_TEMPLATE_INVALID",
                "Template còn biến chưa được cung cấp.");
        return result;
    }
}

public sealed class NotificationUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations)
{
    private static readonly JsonSerializerOptions BroadcastJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public object List(
        int take, string? readState, string? severity, string? sourceType,
        string? search, DateOnly? from, DateOnly? to, string? audience = null)
    {
        if (from is not null && to is not null && from > to)
            throw new UseCaseException(
                FailureKind.Validation, "NOTIFICATION_DATE_RANGE_INVALID",
                "Ngày bắt đầu không được sau ngày kết thúc.");
        var audienceActor = ResolveAudience(audience);
        var identityId = current.GetRequired().IdentityId;
        var now = DateTimeOffset.UtcNow;
        var query = db.Notifications.Where(item =>
            item.RecipientIdentityId == identityId
            && item.AudienceActor == audienceActor
            && item.ArchivedAtUtc == null && item.ExpiresAtUtc > now);
        if (readState == "read") query = query.Where(item => item.ReadAtUtc != null);
        if (readState == "unread") query = query.Where(item => item.ReadAtUtc == null);
        if (!string.IsNullOrWhiteSpace(severity)) query = query.Where(item => item.Severity == severity);
        if (!string.IsNullOrWhiteSpace(sourceType)) query = query.Where(item => item.SourceType == sourceType);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(item => item.Title.Contains(value) || item.Body.Contains(value));
        }
        if (from is not null) query = query.Where(item => item.CreatedAtUtc >= new DateTimeOffset(from.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime());
        if (to is not null) query = query.Where(item => item.CreatedAtUtc < new DateTimeOffset(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime());
        var items = query.OrderByDescending(item => item.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 100)).Select(ToResult).ToList();
        return new { items, hasMore = items.Count == Math.Clamp(take, 1, 100) };
    }

    public object UnreadCount(string? audience = null)
    {
        var audienceActor = ResolveAudience(audience);
        var identityId = current.GetRequired().IdentityId;
        var now = DateTimeOffset.UtcNow;
        return new { count = db.Notifications.Count(item =>
            item.RecipientIdentityId == identityId && item.AudienceActor == audienceActor && item.ReadAtUtc == null
            && item.ArchivedAtUtc == null && item.ExpiresAtUtc > now) };
    }

    public object Get(Guid id, string? audience = null) => ToResult(FindSelf(id, ResolveAudience(audience)));

    public async Task<object> MarkAsync(
        Guid id, bool read, CommandEnvelope envelope, CancellationToken ct,
        string? audience = null)
    {
        var operation = read ? "notification.read" : "notification.unread";
        var replay = mutations.FindReplay(operation, envelope);
        var audienceActor = ResolveAudience(audience);
        if (replay?.ResponseReference is Guid replayId) return ToResult(FindSelf(replayId, audienceActor));
        var item = FindSelf(id, audienceActor);
        if (read) item.MarkRead(DateTimeOffset.UtcNow); else item.MarkUnread();
        mutations.RecordCommit(
            operation, "CAP-NOT-001", nameof(Notification), item.Id, item.Version,
            read ? "NotificationRead" : "NotificationUnread", envelope,
            ["notification-inbox", "notification-unread-count"]);
        await db.SaveChangesAsync(ct);
        return ToResult(item);
    }

    public async Task<object> ReadAllAsync(CommandEnvelope envelope, CancellationToken ct,
        string? audience = null)
    {
        var replay = mutations.FindReplay("notification.read_all", envelope);
        if (replay is not null) return new { updated = 0, replay = true };
        var audienceActor = ResolveAudience(audience);
        var identityId = current.GetRequired().IdentityId;
        var items = db.Notifications.Where(item => item.RecipientIdentityId == identityId
            && item.AudienceActor == audienceActor
            && item.ReadAtUtc == null && item.ArchivedAtUtc == null).ToList();
        var now = DateTimeOffset.UtcNow;
        foreach (var item in items) item.MarkRead(now);
        mutations.RecordCommit(
            "notification.read_all", "CAP-NOT-001", "NotificationInbox",
            identityId, 0, "NotificationsReadAll", envelope,
            ["notification-inbox", "notification-unread-count"]);
        await db.SaveChangesAsync(ct);
        return new { updated = items.Count };
    }

    public async Task<object> BroadcastAsync(
        BroadcastNotificationCommand command,
        CommandEnvelope envelope,
        CancellationToken ct)
    {
        var context = current.GetRequired();
        if (context.Actor != ActorType.HR
            || !context.Permissions.Contains(CanonicalPermissions.NotificationBroadcast))
            throw new UseCaseException(
                FailureKind.Unavailable, "NOTIFICATION_BROADCAST_NOT_AVAILABLE",
                "Tài khoản không có quyền gửi thông báo toàn công ty.");

        var title = RequiredText(command.Title, "Tiêu đề", 180);
        var body = RequiredText(command.Body, "Nội dung", 500);
        var replay = mutations.FindReplay("notification.broadcast", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return BroadcastReceipt(replayId);

        var senderName = context.EmployeeId is Guid senderEmployeeId
            ? db.Employees.SingleOrDefault(item => item.Id == senderEmployeeId)?.DisplayName
            : null;
        senderName = string.IsNullOrWhiteSpace(senderName) ? "Nhân sự" : senderName;
        var recipients = (from identity in db.Identities
                          join employee in db.Employees on identity.EmployeeId equals employee.Id
                          where identity.IsActive && !identity.IsLocked
                              && identity.EmployeeId != null
                              && employee.EmploymentStatus == "Active"
                          select new { identity.Id, EmployeeId = employee.Id })
            .ToList()
            .GroupBy(item => item.EmployeeId)
            .Select(group => group.OrderBy(item => item.Id).First())
            .ToList();
        if (recipients.Count == 0)
            throw new UseCaseException(
                FailureKind.Conflict, "NOTIFICATION_RECIPIENTS_EMPTY",
                "Hiện không có nhân viên Active nào có tài khoản khả dụng để nhận thông báo.");

        var now = DateTimeOffset.UtcNow;
        var announcementId = Guid.NewGuid();
        var variablesJson = JsonSerializer.Serialize(
            new Dictionary<string, string> { ["title"] = title, ["body"] = body },
            BroadcastJsonOptions);
        var routeParametersJson = JsonSerializer.Serialize(new
        {
            announcementId,
            senderName
        });

        return await db.ExecuteInTransactionAsync(async _ =>
        {
            foreach (var recipient in recipients)
            {
                db.Add(new NotificationOutboxMessage(
                    Guid.NewGuid(), announcementId, "CompanyAnnouncementSent",
                    "CompanyAnnouncement", announcementId, recipient.EmployeeId,
                    "COMPANY_ANNOUNCEMENT", variablesJson,
                    NotificationSeverity.Info, "CompanyAnnouncement",
                    routeParametersJson, envelope.CorrelationId, now,
                    ActorType.Employee));
            }

            mutations.RecordCommit(
                "notification.broadcast", "CAP-NOT-001", "CompanyAnnouncement",
                announcementId, 1, "CompanyAnnouncementSent", envelope,
                ["company-announcement", "notification-inbox"],
                $"HR gửi thông báo đến {recipients.Count} nhân viên Active.",
                afterSnapshot: JsonSerializer.Serialize(new
                {
                    title,
                    body,
                    senderName,
                    recipientCount = recipients.Count,
                    sentAtUtc = now
                }, BroadcastJsonOptions));

            await Task.CompletedTask;
            return new
            {
                id = announcementId,
                title,
                senderName,
                recipientCount = recipients.Count,
                queuedAtUtc = now,
                status = "Queued"
            };
        }, ct);
    }

    public object Deliveries(int take) => new { items = db.NotificationDeliveries
        .OrderByDescending(item => item.Id).Take(Math.Clamp(take, 1, 100))
        .Select(item => new { item.Id, item.NotificationId, item.Channel, item.Status,
            item.AttemptCount, item.NextAttemptAtUtc, item.LastFailureCode,
            item.DeliveredAtUtc, item.Version }).ToList() };

    public async Task<object> RetryAsync(
        Guid deadLetterId, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay = mutations.FindReplay("notification.retry", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return new { id = replayId, replay = true };
        var dead = db.NotificationDeadLetters.SingleOrDefault(item => item.Id == deadLetterId)
            ?? throw new UseCaseException(
                FailureKind.Unavailable, "NOTIFICATION_NOT_AVAILABLE",
                "Không tìm thấy dead-letter.");
        var message = db.NotificationOutboxMessages.Single(item => item.Id == dead.OutboxMessageId);
        message.Retry(DateTimeOffset.UtcNow);
        dead.MarkRetried(DateTimeOffset.UtcNow);
        mutations.RecordCommit(
            "notification.retry", "CAP-NOT-001", nameof(NotificationDeadLetter),
            dead.Id, dead.Version, "NotificationDeadLetterRetried", envelope,
            ["notification-delivery"]);
        await db.SaveChangesAsync(ct);
        return new { id = dead.Id, status = message.Status };
    }

    private Notification FindSelf(Guid id, ActorType audienceActor)
    {
        var identityId = current.GetRequired().IdentityId;
        return db.Notifications.SingleOrDefault(item =>
            item.Id == id && item.RecipientIdentityId == identityId
            && item.AudienceActor == audienceActor)
            ?? throw new UseCaseException(
                FailureKind.Unavailable, "NOTIFICATION_NOT_AVAILABLE",
                "Không tìm thấy thông báo.");
    }

    private ActorType ResolveAudience(string? audience)
    {
        var context = current.GetRequired();
        if (string.IsNullOrWhiteSpace(audience)) return context.Actor;
        if (!Enum.TryParse<ActorType>(audience, true, out var requested)
            || !Enum.IsDefined(requested))
            throw new UseCaseException(
                FailureKind.Validation, "NOTIFICATION_AUDIENCE_INVALID",
                "Không xác định được hộp thư thông báo.");
        if (requested == context.Actor) return requested;
        // Personal notifications remain self-only. A linked active employee can
        // open their own Employee inbox from a management workspace on mobile,
        // without changing the server's access context for any other API.
        if (requested == ActorType.Employee && context.EmployeeId is Guid employeeId
            && db.Employees.Any(item => item.Id == employeeId && item.EmploymentStatus == "Active"))
            return requested;
        throw new UseCaseException(
            FailureKind.Unavailable, "NOTIFICATION_AUDIENCE_UNAVAILABLE",
            "Hộp thư này không thuộc vai trò hiện tại của tài khoản.");
    }

    private object BroadcastReceipt(Guid id)
    {
        var messages = db.NotificationOutboxMessages
            .Where(item => item.SourceType == "CompanyAnnouncement" && item.SourceId == id)
            .ToList();
        var audit = db.ActivityHistory.SingleOrDefault(item =>
            item.AggregateType == "CompanyAnnouncement" && item.AggregateId == id);
        var snapshot = audit?.AfterSnapshot is null
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(audit.AfterSnapshot);
        return new
        {
            id,
            title = snapshot is not null && snapshot.TryGetValue("title", out var title)
                ? title.GetString() : null,
            senderName = snapshot is not null && snapshot.TryGetValue("senderName", out var sender)
                ? sender.GetString() : null,
            recipientCount = messages.Count,
            queuedAtUtc = audit?.OccurredAtUtc,
            status = messages.All(item => item.Status == "Delivered") ? "Delivered" : "Queued"
        };
    }

    private static string RequiredText(string? value, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > maxLength)
            throw new UseCaseException(
                FailureKind.Validation, "NOTIFICATION_BROADCAST_INVALID",
                $"{field} là bắt buộc và không được vượt quá {maxLength} ký tự.");
        return trimmed;
    }

    private static object ToResult(Notification item) => new
    {
        item.Id, item.Title, item.Body,
        category = item.SourceType,
        audienceActor = item.AudienceActor.ToString(),
        item.Severity, item.SourceType, item.SourceId,
        item.EventType, item.RouteKey, item.RouteParametersJson,
        createdAt = item.CreatedAtUtc,
        isRead = item.ReadAtUtc != null,
        item.ReadAtUtc, item.ArchivedAtUtc, item.ExpiresAtUtc, item.Version
    };
}

public sealed record BroadcastNotificationCommand(string Title, string Body);
