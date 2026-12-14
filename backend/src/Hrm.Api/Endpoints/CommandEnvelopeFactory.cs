using System.Text.Json;
using Hrm.Application.Common;

namespace Hrm.Api.Endpoints;

public static class CommandEnvelopeFactory
{
    public static CommandEnvelope Create<T>(
        HttpContext context, T command, bool requireVersion)
    {
        var idempotencyKey = context.Request.Headers["Idempotency-Key"].ToString();
        if (idempotencyKey.Length is < 16 or > 100)
            throw new UseCaseException(
                FailureKind.Validation,
                "INVALID_IDEMPOTENCY_KEY",
                "Idempotency-Key phải có từ 16 đến 100 ký tự.");

        long? expectedVersion = null;
        var ifMatch = context.Request.Headers.IfMatch.ToString().Trim('"');
        if (long.TryParse(ifMatch, out var parsed))
            expectedVersion = parsed;
        else if (requireVersion)
            throw new UseCaseException(
                FailureKind.Validation,
                "IF_MATCH_REQUIRED",
                "Phải gửi If-Match chứa phiên bản dữ liệu hiện tại.");

        return new CommandEnvelope(
            idempotencyKey,
            OperationHash.Sha256(JsonSerializer.Serialize(command)),
            context.TraceIdentifier,
            expectedVersion);
    }
}
