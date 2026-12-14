using Hrm.Domain.Common;
using Hrm.Domain.Access;

namespace Hrm.Domain.Notifications;

public static class NotificationSeverity
{
    public const string Info = "Info";
    public const string ActionRequired = "ActionRequired";
    public const string Warning = "Warning";
    public const string Security = "Security";
}

public static class NotificationDeliveryStatus
{
    public const string Pending = "Pending";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string DeadLettered = "DeadLettered";
}

public sealed class Notification : VersionedEntity
{
    private Notification() { }
    public Notification(
        Guid id, Guid recipientIdentityId, Guid eventId, string eventType,
        string sourceType, Guid sourceId, string templateCode, int templateVersion,
        string title, string body, string severity, string routeKey,
        string routeParametersJson, DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc, ActorType audienceActor = ActorType.Employee)
    {
        Id = id;
        RecipientIdentityId = recipientIdentityId;
        AudienceActor = audienceActor;
        EventId = eventId;
        EventType = Required(eventType, 80);
        SourceType = Required(sourceType, 40);
        SourceId = sourceId;
        TemplateCode = Required(templateCode, 80);
        TemplateVersion = templateVersion;
        Title = Required(title, 180);
        Body = Required(body, 500);
        Severity = severity;
        RouteKey = Required(routeKey, 80);
        RouteParametersJson = Required(routeParametersJson, 500);
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }
    public Guid RecipientIdentityId { get; private set; }
    public ActorType AudienceActor { get; private set; }
    public Guid EventId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string SourceType { get; private set; } = string.Empty;
    public Guid SourceId { get; private set; }
    public string TemplateCode { get; private set; } = string.Empty;
    public int TemplateVersion { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string Severity { get; private set; } = NotificationSeverity.Info;
    public string RouteKey { get; private set; } = string.Empty;
    public string RouteParametersJson { get; private set; } = "{}";
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }
    public DateTimeOffset? ArchivedAtUtc { get; private set; }
    public void MarkRead(DateTimeOffset now) { if (ReadAtUtc is null) { ReadAtUtc = now; Touch(); } }
    public void MarkUnread() { if (ReadAtUtc is not null) { ReadAtUtc = null; Touch(); } }
    public void Archive(DateTimeOffset now) { if (ArchivedAtUtc is null) { ArchivedAtUtc = now; Touch(); } }
    private static string Required(string value, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > max
            ? throw new DomainRuleException("NOTIFICATION_FIELD_INVALID", "Dữ liệu thông báo không hợp lệ.")
            : value.Trim();
}

public sealed class NotificationDelivery : VersionedEntity
{
    private NotificationDelivery() { }
    public NotificationDelivery(Guid id, Guid notificationId, DateTimeOffset now)
    {
        Id = id;
        NotificationId = notificationId;
        Channel = "InApp";
        Status = NotificationDeliveryStatus.Pending;
        NextAttemptAtUtc = now;
    }
    public Guid NotificationId { get; private set; }
    public string Channel { get; private set; } = "InApp";
    public string Status { get; private set; } = NotificationDeliveryStatus.Pending;
    public int AttemptCount { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public string? LastFailureCode { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }
    public void Deliver(DateTimeOffset now) { Status = NotificationDeliveryStatus.Delivered; AttemptCount++; DeliveredAtUtc = now; NextAttemptAtUtc = null; LastFailureCode = null; Touch(); }
    public void Fail(string code, DateTimeOffset next, bool deadLetter)
    {
        AttemptCount++;
        LastFailureCode = code;
        Status = deadLetter ? NotificationDeliveryStatus.DeadLettered : NotificationDeliveryStatus.Failed;
        NextAttemptAtUtc = deadLetter ? null : next;
        Touch();
    }
    public void Retry(DateTimeOffset now) { Status = NotificationDeliveryStatus.Pending; NextAttemptAtUtc = now; LastFailureCode = null; Touch(); }
}

public sealed class NotificationTemplate : VersionedEntity
{
    private NotificationTemplate() { }
    public NotificationTemplate(Guid id, string code, int version, string eventType,
        string titleTemplate, string bodyTemplate, string allowedVariablesJson, string checksum)
    {
        Id = id; Code = code; TemplateVersion = version; EventType = eventType;
        TitleTemplate = titleTemplate; BodyTemplate = bodyTemplate;
        AllowedVariablesJson = allowedVariablesJson; Checksum = checksum; Status = "Published";
    }
    public string Code { get; private set; } = string.Empty;
    public int TemplateVersion { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string TitleTemplate { get; private set; } = string.Empty;
    public string BodyTemplate { get; private set; } = string.Empty;
    public string AllowedVariablesJson { get; private set; } = "[]";
    public string Status { get; private set; } = "Published";
    public string Checksum { get; private set; } = string.Empty;
}

public sealed class NotificationOutboxMessage : VersionedEntity
{
    private NotificationOutboxMessage() { }
    public NotificationOutboxMessage(
        Guid id, Guid eventId, string eventType, string sourceType, Guid sourceId,
        Guid recipientEmployeeId, string templateCode, string variablesJson,
        string severity, string routeKey, string routeParametersJson,
        string correlationId, DateTimeOffset now,
        ActorType audienceActor = ActorType.Employee)
    {
        Id = id; EventId = eventId; EventType = eventType; SourceType = sourceType;
        SourceId = sourceId; RecipientEmployeeId = recipientEmployeeId;
        AudienceActor = audienceActor;
        TemplateCode = templateCode; VariablesJson = variablesJson; Severity = severity;
        RouteKey = routeKey; RouteParametersJson = routeParametersJson;
        CorrelationId = correlationId; Status = "Pending"; CreatedAtUtc = now;
        NextAttemptAtUtc = now;
    }
    public Guid EventId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string SourceType { get; private set; } = string.Empty;
    public Guid SourceId { get; private set; }
    public Guid RecipientEmployeeId { get; private set; }
    public ActorType AudienceActor { get; private set; }
    public string TemplateCode { get; private set; } = string.Empty;
    public string VariablesJson { get; private set; } = "{}";
    public string Severity { get; private set; } = NotificationSeverity.Info;
    public string RouteKey { get; private set; } = string.Empty;
    public string RouteParametersJson { get; private set; } = "{}";
    public string CorrelationId { get; private set; } = string.Empty;
    public string Status { get; private set; } = "Pending";
    public int AttemptCount { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public string? LastFailureCode { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public void Complete(DateTimeOffset now) { Status = "Delivered"; AttemptCount++; ProcessedAtUtc = now; NextAttemptAtUtc = null; Touch(); }
    public void Fail(string code, DateTimeOffset next, bool deadLetter) { AttemptCount++; LastFailureCode = code; Status = deadLetter ? "DeadLettered" : "Failed"; NextAttemptAtUtc = deadLetter ? null : next; Touch(); }
    public void Retry(DateTimeOffset now) { Status = "Pending"; NextAttemptAtUtc = now; LastFailureCode = null; Touch(); }
}

public sealed class NotificationDeadLetter : VersionedEntity
{
    private NotificationDeadLetter() { }
    public NotificationDeadLetter(Guid id, Guid outboxMessageId, Guid eventId,
        string failureCode, DateTimeOffset now)
    {
        Id = id; OutboxMessageId = outboxMessageId; EventId = eventId;
        FailureCode = failureCode; CreatedAtUtc = now;
    }
    public Guid OutboxMessageId { get; private set; }
    public Guid EventId { get; private set; }
    public string FailureCode { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RetriedAtUtc { get; private set; }
    public void MarkRetried(DateTimeOffset now) { RetriedAtUtc = now; Touch(); }
}
