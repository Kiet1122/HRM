using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class ReportingJourneyTests(SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Dashboards_use_published_metric_catalog_and_role_scope()
    {
        As(ActorType.Manager);
        using var managerResponse = await client.GetAsync("/api/hrm/v1/dashboards/manager");
        using var manager = await Json(managerResponse);
        Assert.Equal("DirectReports", manager.RootElement.GetProperty("scope").GetString());
        Assert.All(manager.RootElement.GetProperty("metrics").EnumerateArray(), metric =>
        {
            Assert.True(metric.GetProperty("definitionVersion").GetInt32() > 0);
            Assert.False(string.IsNullOrWhiteSpace(metric.GetProperty("source").GetString()));
        });

        As(ActorType.Admin);
        using var adminResponse = await client.GetAsync("/api/hrm/v1/dashboards/admin");
        using var admin = await Json(adminResponse);
        Assert.Equal("Technical", admin.RootElement.GetProperty("scope").GetString());
        Assert.Contains(admin.RootElement.GetProperty("metrics").EnumerateArray(), metric => metric.GetProperty("metricCode").GetString() == "PendingNotificationOutbox");
    }

    [Fact]
    public async Task Hr_can_run_and_export_employee_report_but_manager_cannot_export()
    {
        As(ActorType.HR);
        using var runResponse = await Post("/api/hrm/v1/report-runs", new { reportCode = "EMPLOYEE_LIST", from = (string?)null, to = (string?)null });
        using var run = await Json(runResponse);
        var runId = run.RootElement.GetProperty("id").GetGuid();
        Assert.True(run.RootElement.GetProperty("rowCount").GetInt32() > 0);

        using var exportResponse = await Post($"/api/hrm/v1/report-runs/{runId}/exports", new { format = "CSV" });
        using var export = await Json(exportResponse);
        var exportId = export.RootElement.GetProperty("id").GetGuid();
        using var download = await client.GetAsync($"/api/hrm/v1/report-exports/{exportId}/download");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("text/csv", download.Content.Headers.ContentType?.MediaType);
        using var secondDownload = await client.GetAsync($"/api/hrm/v1/report-exports/{exportId}/download");
        Assert.Equal(HttpStatusCode.Conflict, secondDownload.StatusCode);

        As(ActorType.Manager);
        using var managerRunResponse = await Post("/api/hrm/v1/report-runs", new { reportCode = "EMPLOYEE_LIST", from = (string?)null, to = (string?)null });
        using var managerRun = await Json(managerRunResponse);
        var managerRunId = managerRun.RootElement.GetProperty("id").GetGuid();
        using var forbiddenExport = await Post($"/api/hrm/v1/report-runs/{managerRunId}/exports", new { format = "CSV" });
        Assert.Contains(forbiddenExport.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task Dashboard_and_report_scope_is_checked_for_all_actors_and_xlsx_export_works()
    {
        As(ActorType.Employee);
        using var employeeDashboard = await client.GetAsync("/api/hrm/v1/dashboards/me");
        Assert.Equal(HttpStatusCode.OK, employeeDashboard.StatusCode);
        using var employeeCompany = await client.GetAsync("/api/hrm/v1/dashboards/director");
        Assert.Equal(HttpStatusCode.Forbidden, employeeCompany.StatusCode);

        As(ActorType.Manager);
        using var managerDashboard = await client.GetAsync("/api/hrm/v1/dashboards/manager");
        Assert.Equal(HttpStatusCode.OK, managerDashboard.StatusCode);
        using var managerReport = await Post("/api/hrm/v1/report-runs", new { reportCode = "EMPLOYEE_LIST", from = (string?)null, to = (string?)null });
        using var managerReportJson = await Json(managerReport);
        var managerRows = managerReportJson.RootElement.GetProperty("rows").EnumerateArray().ToArray();
        Assert.All(managerRows, row => Assert.NotEqual("NV-301", row.GetProperty("Mã nhân viên").GetString()));

        As(ActorType.Director);
        using var directorDashboard = await client.GetAsync("/api/hrm/v1/dashboards/director");
        Assert.Equal(HttpStatusCode.OK, directorDashboard.StatusCode);
        using var directorReport = await Post("/api/hrm/v1/report-runs", new { reportCode = "PAYROLL_SUMMARY", from = (string?)null, to = (string?)null });
        using var directorReportJson = await Json(directorReport);
        Assert.All(directorReportJson.RootElement.GetProperty("rows").EnumerateArray(), row =>
            Assert.True(row.TryGetProperty("Tổng thực nhận", out _)));

        As(ActorType.Admin);
        using var adminDashboard = await client.GetAsync("/api/hrm/v1/dashboards/admin");
        Assert.Equal(HttpStatusCode.OK, adminDashboard.StatusCode);
        using var adminReport = await Post("/api/hrm/v1/report-runs", new { reportCode = "EMPLOYEE_LIST", from = (string?)null, to = (string?)null });
        Assert.Equal(HttpStatusCode.Forbidden, adminReport.StatusCode);

        As(ActorType.HR);
        using var hrRun = await Post("/api/hrm/v1/report-runs", new { reportCode = "EMPLOYEE_LIST", from = (string?)null, to = (string?)null });
        using var hrRunJson = await Json(hrRun);
        var hrRunId = hrRunJson.RootElement.GetProperty("id").GetGuid();
        using var xlsx = await Post($"/api/hrm/v1/report-runs/{hrRunId}/exports", new { format = "XLSX" });
        using var xlsxJson = await Json(xlsx);
        Assert.Equal("XLSX", xlsxJson.RootElement.GetProperty("format").GetString());
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private Task<HttpResponseMessage> Post(string uri, object body) => client.PostAsJsonAsync(uri, body);

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}");
        return JsonDocument.Parse(content);
    }
}
