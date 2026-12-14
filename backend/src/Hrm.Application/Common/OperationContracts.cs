using System.Security.Cryptography;
using System.Text;
using Hrm.Domain.Common;

namespace Hrm.Application.Common;

public enum FailureKind { Unavailable, Conflict, Stale, Validation }

public sealed class UseCaseException(
    FailureKind kind, string code, string message) : Exception(message)
{
    public FailureKind Kind { get; } = kind;
    public string Code { get; } = code;
}

public sealed record CommandEnvelope(
    string IdempotencyKey,
    string RequestFingerprint,
    string CorrelationId,
    long? ExpectedVersion = null);

public sealed record MutationReceipt(
    Guid OperationId,
    Guid AggregateId,
    long Version,
    string CommitStatus,
    IReadOnlyList<string> AffectedResources);

public static class OperationHash
{
    public static string Sha256(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

public static class Guard
{
    public static void ExpectedVersion(long expected, long actual)
    {
        if (expected != actual)
            throw new UseCaseException(
                FailureKind.Stale,
                "STALE_VERSION",
                "Dữ liệu đã thay đổi. Vui lòng tải lại trước khi thử lại.");
    }

    public static T Available<T>(T? value) where T : class =>
        value ?? throw new UseCaseException(
            FailureKind.Unavailable,
            "RESOURCE_UNAVAILABLE",
            "Không thể cung cấp tài nguyên này.");
}
