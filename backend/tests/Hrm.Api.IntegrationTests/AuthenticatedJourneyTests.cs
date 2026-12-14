using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class AuthenticatedJourneyTests(
    SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Employee_manager_hr_journeys_commit_against_sql_server()
    {
        await factory.EnsureCurrentAttendanceScenarioAsync();
        var currentBusinessDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        As(ActorType.Employee);
        using (var me = await _client.GetAsync("/api/hrm/v1/me"))
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using (var ownBalances = await _client.GetAsync(
                   "/api/hrm/v1/leave/me/balances"))
        {
            var ownBalancesJson = await Json(ownBalances);
            Assert.All(
                ownBalancesJson.RootElement.GetProperty("items").EnumerateArray(),
                item => Assert.Equal(
                    DemoScenarioIds.Employee(ActorType.Employee),
                    item.GetProperty("employeeId").GetGuid()));
        }

        var checkInSession = await StartAndVerifyAttendance("CheckIn", "attendance-session-checkin-0001");
        var checkIn = await PostAsync(
            $"/api/hrm/v1/attendance/me/verification-sessions/{checkInSession}/commit",
            new { expectedAttendanceVersion = (long?)null },
            "attendance-checkin-0001");
        var checkInJson = await Json(checkIn);
        Assert.Equal("CheckedIn", checkInJson.RootElement
            .GetProperty("record").GetProperty("state").GetString());
        var attendanceVersion = checkInJson.RootElement
            .GetProperty("record").GetProperty("version").GetInt64();

        var checkOutSession = await StartAndVerifyAttendance("CheckOut", "attendance-session-checkout-0001");
        var checkOut = await PostAsync(
            $"/api/hrm/v1/attendance/me/verification-sessions/{checkOutSession}/commit",
            new { expectedAttendanceVersion = attendanceVersion },
            "attendance-checkout-0001");
        var checkOutJson = await Json(checkOut);
        Assert.Equal("CheckedOut", checkOutJson.RootElement
            .GetProperty("record").GetProperty("state").GetString());
        using (var punches = await _client.GetAsync(
                   $"/api/hrm/v1/attendance/me/punches?from={currentBusinessDate:yyyy-MM-dd}&to={currentBusinessDate:yyyy-MM-dd}&pageSize=100"))
        {
            var punchesJson = await Json(punches);
            var items = punchesJson.RootElement.GetProperty("items").EnumerateArray().ToArray();
            Assert.Equal(2, items.Length);
            Assert.Equal("CheckOut", items[0].GetProperty("action").GetString());
            Assert.Equal("CheckIn", items[1].GetProperty("action").GetString());
            Assert.All(items, item => Assert.NotEqual(
                Guid.Empty,
                item.GetProperty("verificationSessionId").GetGuid()));
        }

        var submit = await PostAsync(
            "/api/hrm/v1/leave/me/requests",
            new
            {
                leaveType = "Annual",
                startDate = "2026-08-03",
                endDate = "2026-08-04",
                quantity = 2,
                reason = "Việc cá nhân"
            },
            "leave-submit-0000001");
        Assert.Equal(HttpStatusCode.Created, submit.StatusCode);
        var submitJson = await Json(submit);
        var requestId = submitJson.RootElement
            .GetProperty("request").GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, submitJson.RootElement
            .GetProperty("request").GetProperty("appliedLeavePolicyVersionId").GetGuid());
        var requestVersion = submitJson.RootElement
            .GetProperty("request").GetProperty("version").GetInt64();

        As(ActorType.Manager);
        using (var managerInbox = await _client.GetAsync("/api/hrm/v1/approval-tasks/inbox"))
        {
            var inboxJson = await Json(managerInbox);
            var task = inboxJson.RootElement.GetProperty("items").EnumerateArray()
                .Single(item => item.GetProperty("sourceId").GetGuid() == requestId);
            Assert.Equal("ManagerReview", task.GetProperty("stage").GetString());
            Assert.Equal("Open", task.GetProperty("taskStatus").GetString());
        }
        using (var detail = await _client.GetAsync(
                   $"/api/hrm/v1/leave/requests/{requestId}"))
        {
            var detailJson = await Json(detail);
            Assert.Equal(JsonValueKind.Null, detailJson.RootElement
                .GetProperty("reason").ValueKind);
        }
        var managerDecision = await PostAsync(
            $"/api/hrm/v1/leave/requests/{requestId}/manager-decision",
            new { action = "Approve", comment = "Đồng ý" },
            "leave-manager-approve-01",
            requestVersion);
        var managerJson = await Json(managerDecision);
        var managerVersion = managerJson.RootElement
            .GetProperty("request").GetProperty("version").GetInt64();
        Assert.Equal("ManagerApproved", managerJson.RootElement
            .GetProperty("request").GetProperty("status").GetString());

        As(ActorType.HR);
        using (var hrInbox = await _client.GetAsync("/api/hrm/v1/approval-tasks/inbox"))
        {
            var inboxJson = await Json(hrInbox);
            var task = inboxJson.RootElement.GetProperty("items").EnumerateArray()
                .Single(item => item.GetProperty("sourceId").GetGuid() == requestId);
            Assert.Equal("HRFinalReview", task.GetProperty("stage").GetString());
            Assert.Equal("Open", task.GetProperty("taskStatus").GetString());
        }
        var hrDecision = await PostAsync(
            $"/api/hrm/v1/leave/requests/{requestId}/hr-decision",
            new { action = "Approve", comment = "Phê duyệt cuối" },
            "leave-hr-approve-00001",
            managerVersion);
        var hrJson = await Json(hrDecision);
        Assert.Equal("Approved", hrJson.RootElement
            .GetProperty("request").GetProperty("status").GetString());
        using (var instances = await _client.GetAsync("/api/hrm/v1/workflow-instances"))
        {
            var instancesJson = await Json(instances);
            var instance = instancesJson.RootElement.GetProperty("items").EnumerateArray()
                .Single(item => item.GetProperty("sourceId").GetGuid() == requestId);
            Assert.Equal("Completed", instance.GetProperty("runtimeStatus").GetString());
            Assert.NotEqual(Guid.Empty, instance.GetProperty("workflowVersionId").GetGuid());
        }

        using var balances = await _client.GetAsync("/api/hrm/v1/leave/balances");
        var balancesJson = await Json(balances);
        var employeeId = DemoScenarioIds.Employee(ActorType.Employee);
        var employeeBalance = balancesJson.RootElement.GetProperty("items")
            .EnumerateArray()
            .Single(item => item.GetProperty("employeeId").GetGuid() == employeeId);
        Assert.Equal(10m, employeeBalance
            .GetProperty("availableQuantity").GetDecimal());
    }

    [Fact]
    public async Task Manager_employee_queries_are_limited_to_current_direct_reports()
    {
        As(ActorType.Manager);

        using (var self = await _client.GetAsync("/api/hrm/v1/employees/me"))
        {
            Assert.Equal(HttpStatusCode.OK, self.StatusCode);
            using var selfJson = await Json(self);
            Assert.Equal(
                DemoScenarioIds.Employee(ActorType.Manager),
                selfJson.RootElement.GetProperty("id").GetGuid());
        }

        using (var directReports = await _client.GetAsync(
                   "/api/hrm/v1/employees?page=1&pageSize=100"))
        {
            using var listJson = await Json(directReports);
            var ids = listJson.RootElement.GetProperty("items")
                .EnumerateArray()
                .Select(item => item.GetProperty("id").GetGuid())
                .ToHashSet();

            Assert.Contains(DemoScenarioIds.Employee(ActorType.Employee), ids);
            Assert.DoesNotContain(DemoScenarioIds.Employee(ActorType.HR), ids);
            Assert.DoesNotContain(DemoScenarioIds.Employee(ActorType.Director), ids);
        }

        using (var unrelated = await _client.GetAsync(
                   $"/api/hrm/v1/employees/{DemoScenarioIds.Employee(ActorType.HR)}"))
            Assert.Equal(HttpStatusCode.NotFound, unrelated.StatusCode);
    }

    private async Task<Guid> StartAndVerifyAttendance(string action, string idempotencyPrefix)
    {
        var started = await PostAsync(
            "/api/hrm/v1/attendance/me/verification-sessions",
            new { action },
            $"{idempotencyPrefix}-start");
        var startedJson = await Json(started);
        var sessionId = startedJson.RootElement.GetProperty("id").GetGuid();

        using (var contextResponse = await _client.GetAsync(
                   "/api/hrm/v1/attendance/me/verification-context"))
        {
            var context = await Json(contextResponse);
            var networkReference = "demo-office-wifi";
            await PostAsync(
                $"/api/hrm/v1/attendance/me/verification-sessions/{sessionId}/wifi",
                new { networkReference },
                $"{idempotencyPrefix}-wifi");
            await PostAsync(
                $"/api/hrm/v1/attendance/me/verification-sessions/{sessionId}/gps",
                new
                {
                    latitude = context.RootElement.GetProperty("officeLatitude").GetDecimal(),
                    longitude = context.RootElement.GetProperty("officeLongitude").GetDecimal(),
                    accuracyMeters = 5m
                },
                $"{idempotencyPrefix}-gps");
        }

        var probe = "data:image/jpeg;base64," + new string('A', 2_000);
        await PostAsync(
            $"/api/hrm/v1/attendance/me/verification-sessions/{sessionId}/face",
            new { probeFrames = new[] { probe, probe, probe } },
            $"{idempotencyPrefix}-face");
        return sessionId;
    }

    [Fact]
    public async Task Scoped_exception_and_period_discovery_enable_controlled_transitions()
    {
        As(ActorType.Manager);
        using var exceptions = await _client.GetAsync(
            "/api/hrm/v1/attendance/exceptions?pageSize=25");
        var exceptionsJson = await Json(exceptions);
        var exception = exceptionsJson.RootElement.GetProperty("items")
            .EnumerateArray()
            .Single(item => item.GetProperty("exceptionType").GetString() == "LateArrival");
        var exceptionId = exception.GetProperty("id").GetGuid();
        var exceptionVersion = exception.GetProperty("version").GetInt64();
        Assert.Equal("Explained", exception.GetProperty("reviewState").GetString());

        var confirmation = await PostAsync(
            $"/api/hrm/v1/attendance/exceptions/{exceptionId}/manager-decision",
            new { action = "Confirm", comment = "Đã đối chiếu" },
            "attendance-confirm-0001",
            exceptionVersion);
        var confirmationJson = await Json(confirmation);
        Assert.Equal("ManagerConfirmed", confirmationJson.RootElement
            .GetProperty("exception").GetProperty("reviewState").GetString());

        As(ActorType.HR);
        var hrResolution = await PostAsync(
            $"/api/hrm/v1/attendance/exceptions/{exceptionId}/hr-decision",
            new { action = "Resolve", reason = "HR đã đối soát và xác nhận điều chỉnh." },
            "attendance-hr-resolve-0001",
            confirmationJson.RootElement.GetProperty("exception").GetProperty("version").GetInt64());
        var hrResolutionJson = await Json(hrResolution);
        Assert.Equal("HRResolved", hrResolutionJson.RootElement
            .GetProperty("exception").GetProperty("reviewState").GetString());

        using var periods = await _client.GetAsync(
            "/api/hrm/v1/attendance/periods?pageSize=25");
        var periodsJson = await Json(periods);
        var period = periodsJson.RootElement.GetProperty("items")
            .EnumerateArray()
            .Single(item => item.GetProperty("startDate").GetString() == "2026-07-01");
        var periodId = period.GetProperty("id").GetGuid();
        var periodVersion = period.GetProperty("version").GetInt64();

        var close = await PostAsync(
            $"/api/hrm/v1/attendance/periods/{periodId}/close",
            new { },
            "attendance-close-00001",
            periodVersion);
        var closeJson = await Json(close);
        Assert.Equal("Closed", closeJson.RootElement
            .GetProperty("period").GetProperty("status").GetString());
        var closedVersion = closeJson.RootElement
            .GetProperty("period").GetProperty("version").GetInt64();

        var reopen = await PostAsync(
            $"/api/hrm/v1/attendance/periods/{periodId}/reopen",
            new { reason = "Bổ sung đối soát" },
            "attendance-reopen-0001",
            closedVersion);
        var reopenJson = await Json(reopen);
        Assert.Equal("Reopened", reopenJson.RootElement
            .GetProperty("period").GetProperty("status").GetString());
    }

    private void As(ActorType actor)
    {
        _client.DefaultRequestHeaders.Remove("X-Test-Subject");
        _client.DefaultRequestHeaders.Add(
            "X-Test-Subject",
            DemoScenarioIds.Identity(actor).ToString());
    }

    private async Task<HttpResponseMessage> PostAsync(
        string uri,
        object body,
        string idempotencyKey,
        long? version = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (version is not null)
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        var response = await _client.SendAsync(request);
        Assert.True(
            response.IsSuccessStatusCode,
            $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return response;
    }

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        Assert.True(
            response.IsSuccessStatusCode,
            $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}
