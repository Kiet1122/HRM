using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Hrm.Api.IntegrationTests;

public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task Health_endpoint_is_public_and_reports_sql_server()
    {
        using var response = await _client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"database\":\"SQL Server\"", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/api/hrm/v1/me")]
    [InlineData("/api/hrm/v1/access-contexts")]
    [InlineData("/api/hrm/v1/organization/nodes")]
    [InlineData("/api/hrm/v1/employees")]
    [InlineData("/api/hrm/v1/employees/me")]
    [InlineData("/api/hrm/v1/attendance/me/records?from=2026-07-01&to=2026-07-31")]
    [InlineData("/api/hrm/v1/attendance/records?from=2026-07-01&to=2026-07-31")]
    [InlineData("/api/hrm/v1/leave/me/requests")]
    [InlineData("/api/hrm/v1/leave/requests")]
    [InlineData("/api/hrm/v1/leave/balances")]
    public async Task Phase_one_endpoints_default_deny_anonymous_callers(string path)
    {
        using var response = await _client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
