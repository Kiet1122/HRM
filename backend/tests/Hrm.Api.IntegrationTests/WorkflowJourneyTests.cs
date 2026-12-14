using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class WorkflowJourneyTests(SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Hr_can_read_workflow_library_instances_and_audit_with_filters()
    {
        As(ActorType.HR);

        using var definitionsResponse = await client.GetAsync("/api/hrm/v1/workflow-definitions");
        using var definitions = await Json(definitionsResponse);
        Assert.True(definitions.RootElement.GetProperty("items").GetArrayLength() > 0);

        using var instancesResponse = await client.GetAsync(
            "/api/hrm/v1/workflow-instances?sourceType=Leave&runtimeStatus=Pending&pageSize=50");
        using var instances = await Json(instancesResponse);
        Assert.True(instances.RootElement.TryGetProperty("items", out _));
        Assert.True(instances.RootElement.TryGetProperty("hasMore", out _));

        using var auditResponse = await client.GetAsync("/api/hrm/v1/workflow/audit");
        using var audit = await Json(auditResponse);
        Assert.True(audit.RootElement.TryGetProperty("items", out _));
    }

    [Fact]
    public async Task Employee_cannot_read_workflow_management_endpoints()
    {
        As(ActorType.Employee);

        using var definitions = await client.GetAsync("/api/hrm/v1/workflow-definitions");
        using var instances = await client.GetAsync("/api/hrm/v1/workflow-instances");
        using var audit = await client.GetAsync("/api/hrm/v1/workflow/audit");

        Assert.Equal(HttpStatusCode.Forbidden, definitions.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, instances.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
    }

    [Fact]
    public async Task Hr_can_complete_workflow_lifecycle_with_if_match_and_audit()
    {
        As(ActorType.HR);
        using var definitionsBeforeResponse = await client.GetAsync("/api/hrm/v1/workflow-definitions");
        using var definitionsBefore = await Json(definitionsBeforeResponse);
        var activeOvertime = definitionsBefore.RootElement.GetProperty("items").EnumerateArray()
            .First(x => x.GetProperty("sourceType").GetString() == "Overtime"
                && x.GetProperty("versions").EnumerateArray().Any(v => v.GetProperty("status").GetString() == "Active"));
        var oldVersion = activeOvertime.GetProperty("versions").EnumerateArray()
            .First(v => v.GetProperty("status").GetString() == "Active");
        var oldVersionId = oldVersion.GetProperty("id").GetGuid();
        var code = $"WF-UAT-{DateTime.UtcNow:MMddHHmmssfff}";
        using var create = await Send(HttpMethod.Post, "/api/hrm/v1/workflow-definitions", new
        {
            code,
            name = "Workflow UAT tăng ca",
            sourceType = "Overtime",
            description = "Luồng UAT lifecycle bước 6",
            routeTemplateCode = "OVERTIME_HR",
            effectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).ToString("yyyy-MM-dd"),
            effectiveTo = (DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(30)).ToString("yyyy-MM-dd"),
            managerSlaMinutes = 480,
            hrSlaMinutes = 480,
            reminderBeforeMinutes = 60,
            allowRequestInformation = true,
            changeReason = "Kiểm thử vòng đời bước 6"
        }, "workflow-lifecycle-create-001");
        using var created = await Json(create);
        var definitionId = created.RootElement.GetProperty("id").GetGuid();
        var version = LatestVersion(created.RootElement);
        var versionId = version.GetProperty("id").GetGuid();

        using var validate = await Command($"/api/hrm/v1/workflow-versions/{versionId}/validate", version.GetProperty("version").GetInt64(), "workflow-lifecycle-validate-001");
        using var validated = await Json(validate);
        version = LatestVersion(validated.RootElement);
        Assert.Equal("Validated", version.GetProperty("status").GetString());

        using var approve = await SendCommand($"/api/hrm/v1/workflow-versions/{versionId}/approve", version.GetProperty("version").GetInt64(), new { reason = "Đã kiểm tra cấu hình" }, "workflow-lifecycle-approve-001");
        using var approved = await Json(approve);
        version = LatestVersion(approved.RootElement);
        Assert.Equal("Approved", version.GetProperty("status").GetString());

        using var stopExisting = await SendCommand($"/api/hrm/v1/workflow-versions/{oldVersionId}/inactivate", oldVersion.GetProperty("version").GetInt64(), new { reason = "Tạm dừng để kiểm thử version UAT" }, "workflow-lifecycle-stop-existing-001");
        using var stoppedExisting = await Json(stopExisting);

        using var activate = await SendCommand($"/api/hrm/v1/workflow-versions/{versionId}/activate", version.GetProperty("version").GetInt64(), new { reason = "Ban hành cấu hình UAT" }, "workflow-lifecycle-activate-001");
        using var activated = await Json(activate);
        version = LatestVersion(activated.RootElement);
        Assert.Equal("Active", version.GetProperty("status").GetString());

        using var inactivate = await SendCommand($"/api/hrm/v1/workflow-versions/{versionId}/inactivate", version.GetProperty("version").GetInt64(), new { reason = "Kết thúc UAT" }, "workflow-lifecycle-inactivate-001");
        using var inactivated = await Json(inactivate);
        version = LatestVersion(inactivated.RootElement);
        Assert.Equal("Inactive", version.GetProperty("status").GetString());

        using var reactivate = await SendCommand($"/api/hrm/v1/workflow-versions/{versionId}/activate", version.GetProperty("version").GetInt64(), new { reason = "Kích hoạt lại để kiểm thử UAT" }, "workflow-lifecycle-reactivate-001");
        using var reactivated = await Json(reactivate);
        version = LatestVersion(reactivated.RootElement);
        Assert.Equal("Active", version.GetProperty("status").GetString());

        using var stopUatAgain = await SendCommand($"/api/hrm/v1/workflow-versions/{versionId}/inactivate", version.GetProperty("version").GetInt64(), new { reason = "Kết thúc UAT" }, "workflow-lifecycle-inactivate-again-001");
        using var stoppedUatAgain = await Json(stopUatAgain);
        version = LatestVersion(stoppedUatAgain.RootElement);
        Assert.Equal("Inactive", version.GetProperty("status").GetString());

        using var restoreExisting = await SendCommand($"/api/hrm/v1/workflow-versions/{oldVersionId}/activate", stoppedExisting.RootElement.GetProperty("versions").EnumerateArray().First(v => v.GetProperty("id").GetGuid() == oldVersionId).GetProperty("version").GetInt64(), new { reason = "Khôi phục workflow hiện hành sau UAT" }, "workflow-lifecycle-restore-existing-001");
        using var restoredExisting = await Json(restoreExisting);
        Assert.Equal("Active", restoredExisting.RootElement.GetProperty("versions").EnumerateArray().First(v => v.GetProperty("id").GetGuid() == oldVersionId).GetProperty("status").GetString());

        using var historyResponse = await client.GetAsync($"/api/hrm/v1/workflow-definitions/{definitionId}/history");
        using var history = await Json(historyResponse);
        var transitions = history.RootElement.GetProperty("items").EnumerateArray()
            .Select(x => x.TryGetProperty("transition", out var transition) ? transition.GetString() : x.GetProperty("Transition").GetString())
            .ToArray();
        Assert.Contains("WorkflowVersionValidated", transitions);
        Assert.Contains("WorkflowVersionApproved", transitions);
        Assert.Contains("WorkflowVersionActivated", transitions);
        Assert.Contains("WorkflowVersionInactivated", transitions);
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string uri, object body, string key)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request);
    }

    private Task<HttpResponseMessage> Command(string uri, long version, string key) =>
        SendWithVersion(uri, version, new { }, key);

    private Task<HttpResponseMessage> SendCommand(string uri, long version, object body, string key) =>
        SendWithVersion(uri, version, body, key);

    private async Task<HttpResponseMessage> SendWithVersion(string uri, long version, object body, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(body) };
        request.Headers.TryAddWithoutValidation("If-Match", version.ToString());
        request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request);
    }

    private static JsonElement LatestVersion(JsonElement definition) => definition.GetProperty("versions")
        .EnumerateArray().OrderByDescending(x => x.GetProperty("versionNumber").GetInt32()).First();

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}");
        return JsonDocument.Parse(content);
    }
}
