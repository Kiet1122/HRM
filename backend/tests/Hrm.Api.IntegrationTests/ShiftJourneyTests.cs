using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class ShiftJourneyTests(SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Hr_can_create_version_schedule_and_keep_audit_history()
    {
        As(ActorType.HR);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var create = await PostAsync("/api/hrm/v1/shifts", new
        {
            code = $"TEST-{suffix}", name = $"Ca kiểm thử {suffix}", version = new
            {
                startLocalTime = "08:00", endLocalTime = "17:00", endDayOffset = 0,
                breakStartLocalTime = "12:00", breakStartDayOffset = 0,
                breakEndLocalTime = "13:00", breakEndDayOffset = 0,
                standardHours = 8, effectiveFrom = "2026-08-09", effectiveTo = (string?)null,
                changeReason = "Khởi tạo kiểm thử"
            }
        }, $"shift-create-{suffix}");
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await Json(create);
        var shift = created.RootElement.GetProperty("shift");
        var shiftId = shift.GetProperty("id").GetGuid();
        var shiftVersion = shift.GetProperty("version").GetInt64();

        var versionResponse = await PostAsync($"/api/hrm/v1/shifts/{shiftId}/versions", new
        {
            version = new
            {
                startLocalTime = "09:00", endLocalTime = "18:00", endDayOffset = 0,
                breakStartLocalTime = "12:00", breakStartDayOffset = 0,
                breakEndLocalTime = "13:00", breakEndDayOffset = 0,
                standardHours = 8, effectiveFrom = "2026-09-01", effectiveTo = (string?)null,
                changeReason = "Điều chỉnh giờ mùa mới"
            }
        }, $"shift-version-{suffix}", shiftVersion);
        Assert.Equal(HttpStatusCode.OK, versionResponse.StatusCode);
        var versionJson = await Json(versionResponse);
        var versionId = versionJson.RootElement.GetProperty("shift").GetProperty("versions")[1].GetProperty("id").GetGuid();

        using var nodesResponse = await client.GetAsync("/api/hrm/v1/organization/nodes");
        var nodes = await Json(nodesResponse);
        var division = nodes.RootElement.GetProperty("items").EnumerateArray().First(item => item.GetProperty("descriptiveLevel").GetInt32() == 1);
        var days = Enumerable.Range(1, 7).Select(day => new
        {
            dayOfWeek = day, dayType = day is 6 or 7 ? "DayOff" : "WorkDay",
            shiftVersionId = day is 6 or 7 ? (Guid?)null : versionId
        }).ToArray();
        var schedule = await PostAsync("/api/hrm/v1/shift-schedules", new
        {
            organizationNodeId = division.GetProperty("id").GetGuid(), effectiveFrom = "2026-09-01",
            effectiveTo = (string?)null, reason = "Lịch kiểm thử", days
        }, $"schedule-create-{suffix}");
        Assert.True(schedule.StatusCode == HttpStatusCode.Created,
            $"{schedule.StatusCode}: {await schedule.Content.ReadAsStringAsync()}");

        var history = await client.GetAsync($"/api/hrm/v1/shifts/{shiftId}/history");
        var historyJson = await Json(history);
        Assert.NotEmpty(historyJson.RootElement.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Employee_can_resolve_only_their_own_schedule()
    {
        var businessDate = "2026-09-14";
        As(ActorType.Employee);

        using var ownSchedule = await client.GetAsync(
            $"/api/hrm/v1/shift-schedules/resolve?employeeId={DemoScenarioIds.Employee(ActorType.Employee)}&businessDate={businessDate}");
        Assert.Equal(HttpStatusCode.OK, ownSchedule.StatusCode);

        using var anotherEmployeeSchedule = await client.GetAsync(
            $"/api/hrm/v1/shift-schedules/resolve?employeeId={DemoScenarioIds.Employee(ActorType.Manager)}&businessDate={businessDate}");
        Assert.Equal(HttpStatusCode.NotFound, anotherEmployeeSchedule.StatusCode);
    }

    [Fact]
    public async Task Manager_can_resolve_direct_report_but_not_an_unrelated_employee()
    {
        var businessDate = "2026-09-14";
        As(ActorType.Manager);

        using var directReportSchedule = await client.GetAsync(
            $"/api/hrm/v1/shift-schedules/resolve?employeeId={DemoScenarioIds.Employee(ActorType.Employee)}&businessDate={businessDate}");
        Assert.Equal(HttpStatusCode.OK, directReportSchedule.StatusCode);

        using var unrelatedSchedule = await client.GetAsync(
            $"/api/hrm/v1/shift-schedules/resolve?employeeId={DemoScenarioIds.Employee(ActorType.HR)}&businessDate={businessDate}");
        Assert.Equal(HttpStatusCode.NotFound, unrelatedSchedule.StatusCode);
    }

    [Fact]
    public async Task Hr_can_resolve_company_schedule_but_director_cannot_probe_an_employee_schedule()
    {
        var businessDate = "2026-09-14";
        As(ActorType.HR);
        using var hrSchedule = await client.GetAsync(
            $"/api/hrm/v1/shift-schedules/resolve?employeeId={DemoScenarioIds.Employee(ActorType.Manager)}&businessDate={businessDate}");
        Assert.Equal(HttpStatusCode.OK, hrSchedule.StatusCode);

        As(ActorType.Director);
        using var directorProbe = await client.GetAsync(
            $"/api/hrm/v1/shift-schedules/resolve?employeeId={DemoScenarioIds.Employee(ActorType.Manager)}&businessDate={businessDate}");
        Assert.Equal(HttpStatusCode.NotFound, directorProbe.StatusCode);
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private async Task<HttpResponseMessage> PostAsync(string uri, object body, string idempotencyKey, long? version = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (version is not null) request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        return await client.SendAsync(request);
    }

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}");
        return JsonDocument.Parse(content);
    }
}
