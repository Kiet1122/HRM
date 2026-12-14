using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Microsoft.Extensions.Configuration;

namespace Hrm.Infrastructure.Analytics;

public sealed class GroqAiAssistantProvider(HttpClient http, IConfiguration configuration)
    : IAiAssistantProvider
{
    private const string ProviderName = "Groq";

    public async Task<AiAssistantCompletion> CompleteAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken)
    {
        var apiKey = configuration["Groq:ApiKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new UseCaseException(
                FailureKind.Unavailable,
                "AI_ASSISTANT_NOT_CONFIGURED",
                "Trợ lý AI chưa được cấu hình. Hãy thêm Groq API key vào User Secrets của backend rồi khởi động lại ứng dụng.");
        }

        var model = configuration["Groq:Model"]?.Trim();
        if (string.IsNullOrWhiteSpace(model)) model = "openai/gpt-oss-120b";

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                model,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                temperature = 0.2,
                max_completion_tokens = 700
            }),
            Encoding.UTF8,
            "application/json");

        try
        {
            using var response = await http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw ProviderFailure(response.StatusCode);
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(
                responseStream,
                cancellationToken: cancellationToken);
            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content)) throw ProviderUnavailable();
            return new AiAssistantCompletion(ProviderName, model, content.Trim());
        }
        catch (UseCaseException)
        {
            throw;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw ProviderUnavailable();
        }
        catch (HttpRequestException)
        {
            throw ProviderUnavailable();
        }
        catch (JsonException)
        {
            throw ProviderUnavailable();
        }
        catch (KeyNotFoundException)
        {
            throw ProviderUnavailable();
        }
        catch (IndexOutOfRangeException)
        {
            throw ProviderUnavailable();
        }
    }

    private static UseCaseException ProviderFailure(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.Unauthorized => new UseCaseException(
            FailureKind.Unavailable,
            "AI_ASSISTANT_AUTHENTICATION_FAILED",
            "Groq không chấp nhận API key. Hãy kiểm tra khóa mới trong User Secrets; không gửi khóa qua chat hoặc lưu vào source."),
        HttpStatusCode.Forbidden => new UseCaseException(
            FailureKind.Unavailable,
            "AI_ASSISTANT_ACCESS_DENIED",
            "Tài khoản Groq chưa được phép dùng dịch vụ hoặc model đã chọn."),
        HttpStatusCode.NotFound => new UseCaseException(
            FailureKind.Unavailable,
            "AI_ASSISTANT_MODEL_UNAVAILABLE",
            "Không tìm thấy model Groq. Hãy chọn model còn được hỗ trợ trong User Secrets."),
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => new UseCaseException(
            FailureKind.Validation,
            "AI_ASSISTANT_REQUEST_REJECTED",
            "Groq từ chối cấu hình model hoặc tham số yêu cầu. Hãy kiểm tra Groq:Model rồi thử lại."),
        HttpStatusCode.TooManyRequests => new UseCaseException(
            FailureKind.Unavailable,
            "AI_ASSISTANT_RATE_LIMITED",
            "Groq đang giới hạn số lượt gọi. Hãy đợi một chút rồi thử lại."),
        _ => ProviderUnavailable()
    };

    private static UseCaseException ProviderUnavailable() => new(
        FailureKind.Unavailable,
        "AI_PROVIDER_UNAVAILABLE",
        "Groq hiện chưa thể trả lời. Hãy thử lại sau; hệ thống không lưu nội dung câu hỏi vào nhật ký.");
}
