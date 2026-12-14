using System.Net;
using System.Text;
using Hrm.Application.Common;
using Hrm.Infrastructure.Analytics;
using Microsoft.Extensions.Configuration;

namespace Hrm.Api.IntegrationTests;

public sealed class GroqAiAssistantProviderTests
{
    [Fact]
    public async Task Sends_chat_completion_to_official_endpoint_and_reads_answer()
    {
        HttpRequestMessage? captured = null;
        using var http = new HttpClient(new StubHandler(request =>
        {
            captured = request;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"choices\":[{\"message\":{\"content\":\"Trả lời thử.\"}}]}",
                    Encoding.UTF8,
                    "application/json")
            };
        })) { BaseAddress = new Uri("https://api.groq.com/openai/v1/") };
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Groq:ApiKey"] = "test-secret",
            ["Groq:Model"] = "test-model"
        }).Build();
        var provider = new GroqAiAssistantProvider(http, config);

        var result = await provider.CompleteAsync("system", "user", CancellationToken.None);

        Assert.Equal("Groq", result.Provider);
        Assert.Equal("test-model", result.Model);
        Assert.Equal("Trả lời thử.", result.Content);
        Assert.Equal("Bearer", captured!.Headers.Authorization!.Scheme);
        Assert.Equal("test-secret", captured.Headers.Authorization.Parameter);
        Assert.Equal("https://api.groq.com/openai/v1/chat/completions", captured.RequestUri!.ToString());
    }

    [Fact]
    public async Task Missing_secret_fails_without_making_http_request()
    {
        var requestCount = 0;
        using var http = new HttpClient(new StubHandler(_ =>
        {
            requestCount++;
            return new HttpResponseMessage(HttpStatusCode.OK);
        })) { BaseAddress = new Uri("https://api.groq.com/openai/v1/") };
        var provider = new GroqAiAssistantProvider(http, new ConfigurationBuilder().Build());

        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            provider.CompleteAsync("system", "user", CancellationToken.None));

        Assert.Equal("AI_ASSISTANT_NOT_CONFIGURED", error.Code);
        Assert.Equal(0, requestCount);
    }

    [Fact]
    public async Task Uses_supported_default_model_when_no_model_override_is_configured()
    {
        string? sentBody = null;
        using var http = new HttpClient(new StubHandler(request =>
        {
            sentBody = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"choices\":[{\"message\":{\"content\":\"Trả lời thử.\"}}]}",
                    Encoding.UTF8,
                    "application/json")
            };
        })) { BaseAddress = new Uri("https://api.groq.com/openai/v1/") };
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Groq:ApiKey"] = "test-secret"
        }).Build();
        var provider = new GroqAiAssistantProvider(http, config);

        var result = await provider.CompleteAsync("system", "user", CancellationToken.None);

        Assert.Equal("openai/gpt-oss-120b", result.Model);
        Assert.Contains("\"model\":\"openai/gpt-oss-120b\"", sentBody);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "AI_ASSISTANT_AUTHENTICATION_FAILED")]
    [InlineData(HttpStatusCode.Forbidden, "AI_ASSISTANT_ACCESS_DENIED")]
    [InlineData(HttpStatusCode.NotFound, "AI_ASSISTANT_MODEL_UNAVAILABLE")]
    [InlineData(HttpStatusCode.TooManyRequests, "AI_ASSISTANT_RATE_LIMITED")]
    public async Task Classifies_provider_rejections_without_returning_raw_provider_details(
        HttpStatusCode statusCode,
        string expectedCode)
    {
        using var http = new HttpClient(new StubHandler(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent("provider internal response body")
        })) { BaseAddress = new Uri("https://api.groq.com/openai/v1/") };
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Groq:ApiKey"] = "test-secret"
        }).Build();
        var provider = new GroqAiAssistantProvider(http, config);

        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            provider.CompleteAsync("system", "user", CancellationToken.None));

        Assert.Equal(expectedCode, error.Code);
        Assert.DoesNotContain("provider internal response body", error.Message, StringComparison.Ordinal);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> response)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(response(request));
    }
}
