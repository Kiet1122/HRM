using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Domain.History;
using System.Text.Json;

namespace Hrm.Application.Common;

public sealed class MutationSupport(IHrmDbContext db, ICurrentAccessContext current)
{
    public CurrentAccessContext Context => current.GetRequired();

    public IdempotencyRecord? FindReplay(string operationCode, CommandEnvelope envelope)
    {
        var context = Context;
        var keyHash = OperationHash.Sha256(envelope.IdempotencyKey);
        var record = db.IdempotencyRecords.SingleOrDefault(item =>
            item.IdentityId == context.IdentityId
            && item.OperationCode == operationCode
            && item.KeyHash == keyHash);
        if (record is not null
            && !string.Equals(
                record.RequestFingerprint,
                envelope.RequestFingerprint,
                StringComparison.Ordinal))
            throw new UseCaseException(
                FailureKind.Conflict,
                "IDEMPOTENCY_KEY_REUSED",
                "Idempotency-Key đã được dùng cho một yêu cầu khác.");
        return record;
    }

    public MutationReceipt RecordCommit(
        string operationCode,
        string capabilityId,
        string aggregateType,
        Guid aggregateId,
        long version,
        string transition,
        CommandEnvelope envelope,
        IReadOnlyList<string> affectedResources,
        string? safeReason = null,
        Guid? activityHistoryId = null,
        string? beforeSnapshot = null,
        string? afterSnapshot = null)
    {
        var context = Context;
        var operationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        db.Add(new ActivityHistoryEntry(
            activityHistoryId ?? Guid.NewGuid(),
            operationId,
            envelope.CorrelationId,
            context.Revision,
            context.Actor,
            capabilityId,
            aggregateType,
            aggregateId,
            transition,
            safeReason,
            now,
            beforeSnapshot,
            afterSnapshot ?? JsonSerializer.Serialize(new
            {
                aggregateType,
                aggregateId,
                version,
                transition
            })));
        db.Add(new IdempotencyRecord(
            Guid.NewGuid(),
            context.IdentityId,
            operationCode,
            OperationHash.Sha256(envelope.IdempotencyKey),
            envelope.RequestFingerprint,
            200,
            aggregateId,
            now.AddHours(24)));
        return new MutationReceipt(
            operationId,
            aggregateId,
            version,
            "COMMITTED",
            affectedResources);
    }

    public static MutationReceipt ReplayReceipt(
        IdempotencyRecord record, long version) =>
        new(
            Guid.Empty,
            record.ResponseReference ?? Guid.Empty,
            version,
            "COMMITTED",
            []);
}
