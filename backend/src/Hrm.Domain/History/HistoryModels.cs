using Hrm.Domain.Access;
using Hrm.Domain.Common;

namespace Hrm.Domain.History;

public sealed class ActivityHistoryEntry : Entity
{
    private ActivityHistoryEntry() { }

    public ActivityHistoryEntry(
        Guid id, Guid operationId, string correlationId, long actorContextRevision,
        ActorType actor, string capabilityId, string aggregateType, Guid aggregateId,
        string transition, string? safeReason, DateTimeOffset occurredAtUtc)
    {
        Id = id;
        OperationId = operationId;
        CorrelationId = correlationId;
        ActorContextRevision = actorContextRevision;
        Actor = actor;
        CapabilityId = capabilityId;
        AggregateType = aggregateType;
        AggregateId = aggregateId;
        Transition = transition;
        SafeReason = safeReason;
        OccurredAtUtc = occurredAtUtc;
    }
    public ActivityHistoryEntry(
        Guid id, Guid operationId, string correlationId, long actorContextRevision,
        ActorType actor, string capabilityId, string aggregateType, Guid aggregateId,
        string transition, string? safeReason, DateTimeOffset occurredAtUtc,
        string? beforeSnapshot, string? afterSnapshot)
        : this(id, operationId, correlationId, actorContextRevision, actor, capabilityId,
            aggregateType, aggregateId, transition, safeReason, occurredAtUtc)
    {
        BeforeSnapshot = beforeSnapshot;
        AfterSnapshot = afterSnapshot;
    }
    public Guid OperationId { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;
    public long ActorContextRevision { get; private set; }
    public ActorType Actor { get; private set; }
    public string CapabilityId { get; private set; } = string.Empty;
    public string AggregateType { get; private set; } = string.Empty;
    public Guid AggregateId { get; private set; }
    public string Transition { get; private set; } = string.Empty;
    public string? SafeReason { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string? BeforeSnapshot { get; private set; }
    public string? AfterSnapshot { get; private set; }
}

public sealed class IdempotencyRecord : Entity
{
    private IdempotencyRecord() { }

    public IdempotencyRecord(
        Guid id, Guid identityId, string operationCode, string keyHash,
        string requestFingerprint, short responseStatus, Guid? responseReference,
        DateTimeOffset expiresAtUtc)
    {
        Id = id;
        IdentityId = identityId;
        OperationCode = operationCode;
        KeyHash = keyHash;
        RequestFingerprint = requestFingerprint;
        ResponseStatus = responseStatus;
        ResponseReference = responseReference;
        ExpiresAtUtc = expiresAtUtc;
    }
    public Guid IdentityId { get; private set; }
    public string OperationCode { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public string RequestFingerprint { get; private set; } = string.Empty;
    public short ResponseStatus { get; private set; }
    public Guid? ResponseReference { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
}
