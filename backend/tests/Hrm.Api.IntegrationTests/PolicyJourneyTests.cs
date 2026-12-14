using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class PolicyJourneyTests(
    SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Hr_can_complete_policy_lifecycle_and_history_is_persisted()
    {
        As(ActorType.HR);
        var effectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var code = $"ATT-TEST-{Guid.NewGuid():N}"[..24].ToUpperInvariant();
        var create = await PostJson("/api/hrm/v1/policies", new
        {
            code,
            name = "Attendance lifecycle integration test",
            policyType = "Attendance",
            templateCode = "ATT-001",
            effectiveFrom,
            effectiveTo = effectiveFrom.AddDays(30),
            changeReason = "Integration test",
            parameters = new[]
            {
                new { code = "GraceMinutes", valueJson = "5" },
                new { code = "LateThresholdMinutes", valueJson = "15" },
                new { code = "EarlyThresholdMinutes", valueJson = "15" }
            }
        }, "policy-create-lifecycle-001");
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var created = await Json(create);
        var policy = created.RootElement.GetProperty("policy");
        var policyId = policy.GetProperty("id").GetGuid();
        var versionId = policy.GetProperty("versions")[0].GetProperty("id").GetGuid();
        var version = policy.GetProperty("versions")[0].GetProperty("version").GetInt64();

        var submitted = await PostJson($"/api/hrm/v1/policies/{versionId}/submit",
            new { reason = "Gửi duyệt kiểm thử" }, "policy-submit-lifecycle-001", version);
        var submittedVersion = await Version(submitted);
        Assert.Equal("PendingApproval", submittedVersion.Status);

        var approved = await PostJson($"/api/hrm/v1/policies/{versionId}/approve",
            new { reason = "Duyệt kiểm thử" }, "policy-approve-lifecycle-001", submittedVersion.Version);
        var approvedVersion = await Version(approved);
        Assert.Equal("Approved", approvedVersion.Status);

        var published = await PostJson($"/api/hrm/v1/policies/{versionId}/publish",
            new { reason = "Ban hành kiểm thử" }, "policy-publish-lifecycle-001", approvedVersion.Version);
        var activeVersion = await Version(published);
        Assert.Equal("Active", activeVersion.Status);

        var overlap = await PostJson($"/api/hrm/v1/policies/{policyId}/versions", new
        {
            templateCode = "ATT-001",
            effectiveFrom,
            effectiveTo = effectiveFrom.AddDays(10),
            changeReason = "Overlap must be rejected",
            parameters = new[]
            {
                new { code = "GraceMinutes", valueJson = "10" },
                new { code = "LateThresholdMinutes", valueJson = "20" },
                new { code = "EarlyThresholdMinutes", valueJson = "20" }
            }
        }, "policy-overlap-rejected-001", policy.GetProperty("version").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);

        var suspended = await PostJson($"/api/hrm/v1/policies/{versionId}/suspend",
            new { reason = "Tạm ngưng kiểm thử" }, "policy-suspend-lifecycle-001", activeVersion.Version);
        var suspendedVersion = await Version(suspended);
        Assert.Equal("Suspended", suspendedVersion.Status);

        var reactivated = await PostJson($"/api/hrm/v1/policies/{versionId}/reactivate",
            new { reason = "Kích hoạt lại kiểm thử" }, "policy-reactivate-lifecycle-001", suspendedVersion.Version);
        var reactivatedVersion = await Version(reactivated);
        Assert.Equal("Active", reactivatedVersion.Status);

        using var historyResponse = await client.GetAsync($"/api/hrm/v1/policies/{policyId}/history");
        using var history = await Json(historyResponse);
        var transitions = history.RootElement.GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("transition").GetString())
            .ToHashSet(StringComparer.Ordinal);
        Assert.Contains("PolicyCreated", transitions);
        Assert.Contains("PolicySubmitted", transitions);
        Assert.Contains("PolicyApproved", transitions);
        Assert.Contains("PolicyPublished", transitions);
        Assert.Contains("PolicySuspended", transitions);
        Assert.Contains("PolicyReactivated", transitions);
    }

    [Fact]
    public async Task Overtime_request_persists_the_applied_policy_version()
    {
        // Overtime is created by the Manager for a direct report in the locked MVP contract.
        As(ActorType.Manager);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var response = await PostJson("/api/hrm/v1/overtime/requests", new
        {
            employeeId = DemoScenarioIds.Employee(ActorType.Employee),
            date,
            start = "18:00:00",
            end = "20:00:00",
            hours = 2,
            reason = "Kiểm thử liên kết Overtime Policy"
        }, "overtime-policy-binding-001");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var created = await Json(response);
        var requestId = created.RootElement.GetProperty("id").GetGuid();
        var policyVersionId = created.RootElement
            .GetProperty("appliedOvertimePolicyVersionId").GetGuid();
        var workflowVersionId = created.RootElement
            .GetProperty("appliedWorkflowVersionId").GetGuid();
        var requestVersion = created.RootElement.GetProperty("version").GetInt64();
        Assert.NotEqual(Guid.Empty, policyVersionId);
        Assert.NotEqual(Guid.Empty, workflowVersionId);

        using (var scopedList = await client.GetAsync(
            $"/api/hrm/v1/overtime/requests?from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}"))
        using (var scopedJson = await Json(scopedList))
        {
            Assert.Contains(scopedJson.RootElement.GetProperty("items").EnumerateArray(), item =>
                item.GetProperty("id").GetGuid() == requestId);
        }
        using (var invalidRange = await client.GetAsync(
            $"/api/hrm/v1/overtime/requests?from={date.AddDays(1):yyyy-MM-dd}&to={date:yyyy-MM-dd}"))
            Assert.Equal(HttpStatusCode.BadRequest, invalidRange.StatusCode);

        using var detail = await client.GetAsync($"/api/hrm/v1/overtime/requests/{requestId}");
        using var detailJson = await Json(detail);
        Assert.Equal(policyVersionId, detailJson.RootElement
            .GetProperty("appliedOvertimePolicyVersionId").GetGuid());
        Assert.Equal(workflowVersionId, detailJson.RootElement
            .GetProperty("appliedWorkflowVersionId").GetGuid());

        As(ActorType.HR);
        using (var inboxResponse = await client.GetAsync("/api/hrm/v1/approval-tasks/inbox"))
        {
            using var inbox = await Json(inboxResponse);
            var task = inbox.RootElement.GetProperty("items").EnumerateArray()
                .Single(item => item.GetProperty("sourceId").GetGuid() == requestId);
            Assert.Equal("HRFinalReview", task.GetProperty("stage").GetString());
        }
        var approved = await PostJson(
            $"/api/hrm/v1/overtime/requests/{requestId}/hr-decision",
            new { action = "approve", reason = "Đủ điều kiện" },
            "overtime-policy-approve-001", requestVersion);
        using var approvedJson = await Json(approved);
        Assert.Equal("Approved", approvedJson.RootElement
            .GetProperty("request").GetProperty("status").GetString());

        var replay = await PostJson(
            $"/api/hrm/v1/overtime/requests/{requestId}/hr-decision",
            new { action = "approve", reason = "Đủ điều kiện" },
            "overtime-policy-approve-001", requestVersion);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
    }

    [Fact]
    public async Task Policy_rbac_allows_read_scope_but_only_hr_can_mutate()
    {
        As(ActorType.HR);
        using var listResponse = await client.GetAsync("/api/hrm/v1/policies");
        using var list = await Json(listResponse);
        var policyId = list.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();

        foreach (var actor in new[] { ActorType.Employee, ActorType.Manager, ActorType.Director })
        {
            As(actor);
            using var read = await client.GetAsync("/api/hrm/v1/policies");
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);
            using var history = await client.GetAsync($"/api/hrm/v1/policies/{policyId}/history");
            Assert.Equal(HttpStatusCode.Forbidden, history.StatusCode);
            using var mutate = await PostJson("/api/hrm/v1/policies", new { }, $"policy-rbac-{actor}");
            Assert.Equal(HttpStatusCode.Forbidden, mutate.StatusCode);
        }

        As(ActorType.Admin);
        using var adminHistory = await client.GetAsync($"/api/hrm/v1/policies/{policyId}/history");
        Assert.Equal(HttpStatusCode.OK, adminHistory.StatusCode);
        using var adminMutation = await PostJson("/api/hrm/v1/policies", new { }, "policy-rbac-admin");
        Assert.Equal(HttpStatusCode.Forbidden, adminMutation.StatusCode);
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add(
            "X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private async Task<HttpResponseMessage> PostJson(
        string uri, object body, string idempotencyKey, long? version = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (version is not null)
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        return await client.SendAsync(request);
    }

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}");
        return JsonDocument.Parse(content);
    }

    private static async Task<(string Status, long Version)> Version(HttpResponseMessage response)
    {
        using var json = await Json(response);
        var version = json.RootElement.GetProperty("policy").GetProperty("versions")[0];
        return (version.GetProperty("status").GetString()!, version.GetProperty("version").GetInt64());
    }
}
