using Hrm.Domain.Common;
using Hrm.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Hrm.Api.Middleware;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IWebHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // A disconnected client (navigation, browser timeout, or closed tab) cancels
        // RequestAborted and therefore any EF query using that token. There is no
        // useful response to write, and this is not an application failure.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug(
                "Request was canceled by the client; TraceId {TraceId}",
                context.TraceIdentifier);
            return true;
        }

        if (context.Response.HasStarted)
            return false;

        var (status, code, title, detail) = exception switch
        {
            UseCaseException useCase => (
                useCase.Kind switch
                {
                    FailureKind.Unavailable when useCase.Code.StartsWith("AI_ASSISTANT_", StringComparison.Ordinal)
                        || useCase.Code == "AI_PROVIDER_UNAVAILABLE"
                        || useCase.Code.StartsWith("FACE_VERIFICATION_PROVIDER_", StringComparison.Ordinal) => StatusCodes.Status503ServiceUnavailable,
                    FailureKind.Unavailable => StatusCodes.Status404NotFound,
                    FailureKind.Conflict => StatusCodes.Status409Conflict,
                    FailureKind.Stale => StatusCodes.Status412PreconditionFailed,
                    _ => StatusCodes.Status422UnprocessableEntity
                },
                useCase.Code,
                useCase.Kind == FailureKind.Unavailable
                    ? useCase.Code.StartsWith("AI_ASSISTANT_", StringComparison.Ordinal)
                        || useCase.Code == "AI_PROVIDER_UNAVAILABLE"
                            ? "Trợ lý AI chưa sẵn sàng"
                            : "Không thể cung cấp tài nguyên"
                    : "Không thể thực hiện thao tác",
                useCase.Message),
            DomainRuleException domain => (
                StatusCodes.Status422UnprocessableEntity,
                domain.Code,
                "Dữ liệu hoặc trạng thái không hợp lệ",
                domain.Message),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "CONTEXT_UNAVAILABLE",
                "Không thể xác lập ngữ cảnh truy cập",
                "Vui lòng xác thực lại."),
            OperationCanceledException => (
                StatusCodes.Status408RequestTimeout,
                "REQUEST_TIMEOUT",
                "Request timeout",
                "The request timed out. Please try again."),
            DbUpdateConcurrencyException => (
                StatusCodes.Status412PreconditionFailed,
                "CONCURRENCY_CONFLICT",
                "Dữ liệu đã thay đổi",
                "Bản ghi đã được thay đổi bởi một thao tác khác. Hãy tải lại dữ liệu rồi thực hiện lại."),
            DbUpdateException => (
                StatusCodes.Status409Conflict,
                "DATABASE_CONSTRAINT_VIOLATION",
                "Database constraint violation",
                "The data could not be saved because it conflicts with a database constraint."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "UNEXPECTED_ERROR",
                "Không thể xử lý yêu cầu",
                "Đã xảy ra lỗi không mong đợi.")
        };

        logger.Log(
            exception is UseCaseException or DomainRuleException ? LogLevel.Warning : LogLevel.Error,
            exception,
            "API failure {Code}; TraceId {TraceId}",
            code,
            context.TraceIdentifier);
        if (environment.IsDevelopment() && status == StatusCodes.Status500InternalServerError)
            detail = exception.Message;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        try
        {
            await context.Response.WriteAsJsonAsync(
                new
                {
                    type = $"https://httpstatuses.com/{status}",
                    title,
                    status,
                    detail,
                    code,
                    correlationId = context.TraceIdentifier,
                    noDataSaved = exception is UseCaseException failedUseCase
                        && failedUseCase.Code == "EMPLOYEE_ORGANIZATION_ASSIGNMENT_REQUIRED"
                },
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            logger.LogDebug("The client disconnected while the API error response was being written.");
        }
        catch (IOException)
        {
            logger.LogDebug("The client disconnected while the API error response was being written.");
        }
        return true;
    }
}
