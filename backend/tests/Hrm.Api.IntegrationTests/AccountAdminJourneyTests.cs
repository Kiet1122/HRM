using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Api.IntegrationTests;

public sealed class AccountAdminJourneyTests(
    SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Admin_can_read_account_details_history_permissions_and_access_context_catalog()
    {
        As(ActorType.Admin);
        using var listResponse = await client.GetAsync("/api/hrm/v1/accounts?search=NV-401&status=active");
        using var list = await Json(listResponse);
        var account = list.RootElement.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("NV-401", account.GetProperty("employeeNumber").GetString());
        var accountId = account.GetProperty("id").GetGuid();

        using var detailResponse = await client.GetAsync($"/api/hrm/v1/accounts/{accountId}");
        using var detail = await Json(detailResponse);
        Assert.Equal("Sơn Phạm", detail.RootElement.GetProperty("employeeName").GetString());

        using var historyResponse = await client.GetAsync($"/api/hrm/v1/accounts/{accountId}/history");
        using var history = await Json(historyResponse);
        Assert.True(history.RootElement.GetProperty("items").ValueKind == JsonValueKind.Array);

        using var permissionsResponse = await client.GetAsync("/api/hrm/v1/permissions");
        using var permissions = await Json(permissionsResponse);
        Assert.Contains(permissions.RootElement.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("code").GetString() == "account.reset_password");
        Assert.Contains(permissions.RootElement.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("code").GetString() == "iam.audit_view");

        using var catalogResponse = await client.GetAsync("/api/hrm/v1/access-context-catalog");
        using var catalog = await Json(catalogResponse);
        Assert.Contains(catalog.RootElement.GetProperty("profiles").EnumerateArray(), item =>
            item.GetProperty("actor").GetString() == "Admin");
        Assert.NotEmpty(catalog.RootElement.GetProperty("scopes").EnumerateArray());
    }

    [Fact]
    public async Task Admin_can_read_filtered_iam_audit_without_exposing_secrets()
    {
        As(ActorType.Admin);
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        using var response = await client.GetAsync($"/api/hrm/v1/iam/audit?from={today.AddDays(-30):yyyy-MM-dd}&to={today:yyyy-MM-dd}&page=1&pageSize=10");
        using var body = await Json(response);
        Assert.True(body.RootElement.TryGetProperty("items", out var items));
        Assert.True(body.RootElement.TryGetProperty("totalCount", out _));
        foreach (var item in items.EnumerateArray())
        {
            Assert.True(item.TryGetProperty("actor", out _));
            Assert.True(item.TryGetProperty("transition", out _));
            Assert.False(item.TryGetProperty("password", out _));
            Assert.False(item.TryGetProperty("passwordHash", out _));
        }
    }

    [Theory]
    [InlineData(ActorType.Employee)]
    [InlineData(ActorType.Manager)]
    [InlineData(ActorType.HR)]
    [InlineData(ActorType.Director)]
    public async Task Business_actors_are_denied_all_admin_iam_reads_and_mutations(ActorType actor)
    {
        As(actor);
        var paths = new[]
        {
            "/api/hrm/v1/accounts",
            "/api/hrm/v1/permissions",
            "/api/hrm/v1/access-context-catalog",
            "/api/hrm/v1/access-contexts",
            "/api/hrm/v1/iam/audit"
        };
        foreach (var path in paths)
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        var identityId = DemoScenarioIds.Identity(ActorType.Employee);
        var mutationRequests = new HttpRequestMessage[]
        {
            new(HttpMethod.Put, $"/api/hrm/v1/access-contexts/{identityId}")
            {
                Content = JsonContent.Create(new { actor = "Employee", profileVersionId = Guid.NewGuid(), organizationNodeId = Guid.NewGuid(), scopeVersionId = Guid.NewGuid() })
            },
            new(HttpMethod.Post, $"/api/hrm/v1/access-contexts/{identityId}/activate")
            {
                Content = JsonContent.Create(new { })
            },
            new(HttpMethod.Post, $"/api/hrm/v1/accounts/{identityId}/lock")
            {
                Content = JsonContent.Create(new { reason = "RBAC test" })
            }
        };
        foreach (var request in mutationRequests)
        {
            using (request)
            {
                request.Headers.Add("Idempotency-Key", $"iam-rbac-{Guid.NewGuid():N}");
                request.Headers.TryAddWithoutValidation("If-Match", "\"1\"");
                using var response = await client.SendAsync(request);
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }
    }

    [Fact]
    public async Task IAM_foreign_keys_are_present_in_the_database()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
        var count = await db.Database.SqlQueryRaw<int>(
            """
            SELECT COUNT(*) AS [Value]
            FROM sys.foreign_keys
            WHERE [name] IN (
                N'FK_AccessContextAssignment_FictionalIdentity_IdentityId',
                N'FK_AccessContextAssignment_PermissionProfile_ProfileId',
                N'FK_AccessContextAssignment_OrganizationNode_OrganizationNodeId',
                N'FK_AccessContextAssignment_OrganizationScopeVersion_ScopeVersionId',
                N'FK_PermissionProfileEntry_PermissionCatalogEntry_PermissionId')
            """).SingleAsync();
        Assert.Equal(5, count);
    }

    [Fact]
    public async Task Admin_can_view_organization_projection_but_cannot_change_organization_data()
    {
        As(ActorType.Admin);
        using var listResponse = await client.GetAsync("/api/hrm/v1/organization/nodes");
        using var list = await Json(listResponse);
        var nodes = list.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.NotEmpty(nodes);
        Assert.Contains(nodes, item => item.GetProperty("nodeType").GetString() == "Company");
        Assert.Contains(nodes, item =>
            item.TryGetProperty("leaderName", out var leader)
            && leader.ValueKind == JsonValueKind.String
            && leader.GetString()!.Contains("An Nguyễn", StringComparison.Ordinal));
        Assert.Contains(nodes, item => item.GetProperty("code").GetString() == "OFFICE-HR"
            && item.TryGetProperty("leaderName", out var leader)
            && leader.ValueKind == JsonValueKind.String
            && leader.GetString()!.Contains("Mai Hoàng", StringComparison.Ordinal));

        using var createResponse = await client.PostAsJsonAsync("/api/hrm/v1/organization/nodes", new
        {
            code = $"ADMIN-ORG-{Guid.NewGuid():N}",
            name = "Không được tạo bởi Admin",
            parentId = (Guid?)null,
            descriptiveLevel = 0,
            nodeType = "Company",
            effectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd")
        });
        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);

        var nodeId = nodes[0].GetProperty("id").GetGuid();
        using var updateResponse = await client.PatchAsJsonAsync($"/api/hrm/v1/organization/nodes/{nodeId}", new
        {
            name = "Không được sửa bởi Admin",
            parentId = (Guid?)null,
            descriptiveLevel = 0,
            effectiveTo = (DateOnly?)null,
            reason = "RBAC test",
            nodeType = "Company"
        });
        Assert.Equal(HttpStatusCode.Forbidden, updateResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_password_reset_returns_temporary_secret_once_and_audits_reason()
    {
        As(ActorType.Admin);
        var accountId = DemoScenarioIds.Identity(ActorType.Employee);
        using var detailResponse = await client.GetAsync($"/api/hrm/v1/accounts/{accountId}");
        using var detail = await Json(detailResponse);
        var version = detail.RootElement.GetProperty("version").GetInt64();

        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"/api/hrm/v1/accounts/{accountId}/reset-password")
        {
            Content = JsonContent.Create(new { reason = "Kiểm thử quy trình đặt lại mật khẩu" })
        };
        request.Headers.Add("Idempotency-Key", "admin-reset-password-journey-001");
        request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        using var response = await client.SendAsync(request);
        using var result = await Json(response);
        Assert.False(string.IsNullOrWhiteSpace(result.RootElement.GetProperty("temporaryPassword").GetString()));
        Assert.True(result.RootElement.GetProperty("account").GetProperty("mustChangePassword").GetBoolean());

        using (var historyResponse = await client.GetAsync($"/api/hrm/v1/accounts/{accountId}/history"))
        using (var history = await Json(historyResponse))
            Assert.Contains(history.RootElement.GetProperty("items").EnumerateArray(), item =>
                item.GetProperty("transition").GetString() == "PasswordReset");

        using var replayRequest = new HttpRequestMessage(
            HttpMethod.Post, $"/api/hrm/v1/accounts/{accountId}/reset-password")
        {
            Content = JsonContent.Create(new { reason = "Kiểm thử quy trình đặt lại mật khẩu" })
        };
        replayRequest.Headers.Add("Idempotency-Key", "admin-reset-password-journey-001");
        replayRequest.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        using var replayResponse = await client.SendAsync(replayRequest);
        using var replay = await Json(replayResponse);
        Assert.True(replay.RootElement.GetProperty("replay").GetBoolean());
        Assert.Equal(JsonValueKind.Null, replay.RootElement.GetProperty("temporaryPassword").ValueKind);
    }

    [Fact]
    public async Task Non_admin_cannot_read_account_administration_data()
    {
        As(ActorType.HR);
        using var accounts = await client.GetAsync("/api/hrm/v1/accounts");
        using var permissions = await client.GetAsync("/api/hrm/v1/permissions");
        Assert.Equal(HttpStatusCode.Forbidden, accounts.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, permissions.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_assign_business_access_context_to_self()
    {
        As(ActorType.Admin);
        var identityId = DemoScenarioIds.Identity(ActorType.Admin);
        using var currentResponse = await client.GetAsync($"/api/hrm/v1/access-contexts/{identityId}");
        using var current = await Json(currentResponse);
        var revision = current.RootElement.GetProperty("revision").GetInt64();

        using var catalogResponse = await client.GetAsync("/api/hrm/v1/access-context-catalog");
        using var catalog = await Json(catalogResponse);
        var hrProfileId = catalog.RootElement.GetProperty("profiles").EnumerateArray()
            .Single(item => item.GetProperty("actor").GetString() == "HR")
            .GetProperty("id").GetGuid();
        var scope = catalog.RootElement.GetProperty("scopes").EnumerateArray().First();
        var scopeId = scope.GetProperty("id").GetGuid();
        var nodeId = scope.GetProperty("nodes").EnumerateArray().First().GetProperty("nodeId").GetGuid();

        using var request = new HttpRequestMessage(HttpMethod.Put,
            $"/api/hrm/v1/access-contexts/{identityId}")
        {
            Content = JsonContent.Create(new
            {
                actor = "HR",
                profileVersionId = hrProfileId,
                organizationNodeId = nodeId,
                scopeVersionId = scopeId
            })
        };
        request.Headers.Add("Idempotency-Key", "admin-self-escalation-denied-001");
        request.Headers.TryAddWithoutValidation("If-Match", $"\"{revision}\"");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("SELF_PRIVILEGE_ESCALATION_FORBIDDEN", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Admin_can_create_activate_and_read_a_new_access_context_revision()
    {
        As(ActorType.Admin);
        var identityId = DemoScenarioIds.Identity(ActorType.Employee);
        using var currentResponse = await client.GetAsync($"/api/hrm/v1/access-contexts/{identityId}");
        using var current = await Json(currentResponse);
        var originalRevision = current.RootElement.GetProperty("revision").GetInt64();

        using var catalogResponse = await client.GetAsync("/api/hrm/v1/access-context-catalog");
        using var catalog = await Json(catalogResponse);
        var hrProfile = catalog.RootElement.GetProperty("profiles").EnumerateArray()
            .Single(item => item.GetProperty("actor").GetString() == "HR");
        var scope = catalog.RootElement.GetProperty("scopes").EnumerateArray().First();
        var scopeId = scope.GetProperty("id").GetGuid();
        var nodeId = scope.GetProperty("nodes").EnumerateArray().First().GetProperty("nodeId").GetGuid();

        using var configureRequest = new HttpRequestMessage(HttpMethod.Put,
            $"/api/hrm/v1/access-contexts/{identityId}")
        {
            Content = JsonContent.Create(new
            {
                actor = "HR",
                profileVersionId = hrProfile.GetProperty("id").GetGuid(),
                organizationNodeId = nodeId,
                scopeVersionId = scopeId
            })
        };
        configureRequest.Headers.Add("Idempotency-Key", $"admin-context-configure-{Guid.NewGuid():N}");
        configureRequest.Headers.TryAddWithoutValidation("If-Match", $"\"{originalRevision}\"");
        using var configureResponse = await client.SendAsync(configureRequest);
        using var configured = await Json(configureResponse);
        var configuredContext = configured.RootElement.GetProperty("context");
        var nextRevision = configuredContext.GetProperty("revision").GetInt64();
        Assert.Equal(originalRevision + 1, nextRevision);
        Assert.False(configuredContext.GetProperty("active").GetBoolean());

        using var activateRequest = new HttpRequestMessage(HttpMethod.Post,
            $"/api/hrm/v1/access-contexts/{identityId}/activate")
        {
            Content = JsonContent.Create(new { })
        };
        activateRequest.Headers.Add("Idempotency-Key", $"admin-context-activate-{Guid.NewGuid():N}");
        activateRequest.Headers.TryAddWithoutValidation("If-Match", $"\"{nextRevision}\"");
        using var activateResponse = await client.SendAsync(activateRequest);
        using var activated = await Json(activateResponse);
        Assert.True(activated.RootElement.GetProperty("context").GetProperty("active").GetBoolean());

        using var listResponse = await client.GetAsync("/api/hrm/v1/access-contexts?pageSize=500");
        using var listed = await Json(listResponse);
        Assert.Contains(listed.RootElement.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("identityId").GetGuid() == identityId
            && item.GetProperty("revision").GetInt64() == nextRevision
            && item.GetProperty("actor").GetString() == "HR"
            && item.GetProperty("active").GetBoolean());

        using var staleRequest = new HttpRequestMessage(HttpMethod.Put,
            $"/api/hrm/v1/access-contexts/{identityId}")
        {
            Content = JsonContent.Create(new
            {
                actor = "HR",
                profileVersionId = hrProfile.GetProperty("id").GetGuid(),
                organizationNodeId = nodeId,
                scopeVersionId = scopeId
            })
        };
        staleRequest.Headers.Add("Idempotency-Key", $"admin-context-stale-{Guid.NewGuid():N}");
        staleRequest.Headers.TryAddWithoutValidation("If-Match", $"\"{originalRevision}\"");
        using var staleResponse = await client.SendAsync(staleRequest);
        Assert.Equal(HttpStatusCode.PreconditionFailed, staleResponse.StatusCode);
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}");
        return JsonDocument.Parse(content);
    }
}
