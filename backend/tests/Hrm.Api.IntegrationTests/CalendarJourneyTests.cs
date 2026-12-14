using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class CalendarJourneyTests(SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Hr_can_create_validate_publish_revision_and_audit_calendar()
    {
        As(ActorType.HR);
        const short year = 2099;
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        var create = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendars/years/{year}/versions",
            new { name = $"Lịch kiểm thử {suffix}", reason = "Khởi tạo UAT lịch doanh nghiệp." }, $"calendar-create-{suffix}");
        var created = await Json(create);
        var id = created.RootElement.GetProperty("id").GetGuid();
        var version = created.RootElement.GetProperty("version").GetInt64();
        Assert.Equal("Draft", created.RootElement.GetProperty("status").GetString());

        var saveDay = await SendAsync(HttpMethod.Put, $"/api/hrm/v1/calendar-versions/{id}/days/{year}-09-02",
            new { dayType = "PublicHoliday", name = "Ngày nghỉ kiểm thử", isPaidDayOff = true, makeupForDate = (string?)null, description = "Dữ liệu UAT." },
            $"calendar-day-{suffix}", version);
        var saved = await Json(saveDay);
        version = saved.RootElement.GetProperty("version").GetInt64();

        var validate = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendar-versions/{id}/validate",
            new { reason = "Kiểm tra dữ liệu lịch." }, $"calendar-validate-{suffix}", version);
        var validated = await Json(validate);
        version = validated.RootElement.GetProperty("version").GetInt64();
        Assert.Equal("Validated", validated.RootElement.GetProperty("status").GetString());

        var publish = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendar-versions/{id}/publish",
            new { reason = "Ban hành lịch UAT." }, $"calendar-publish-{suffix}", version);
        var published = await Json(publish);
        version = published.RootElement.GetProperty("version").GetInt64();
        Assert.Equal("Published", published.RootElement.GetProperty("status").GetString());

        var resolved = await client.GetAsync($"/api/hrm/v1/calendar/resolve?date={year}-09-02&versionId={id}");
        var resolvedJson = await Json(resolved);
        Assert.Equal("PublicHoliday", resolvedJson.RootElement.GetProperty("dayType").GetString());

        var revision = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendar-versions/{id}/revisions",
            new { reason = "Tạo revision sau ban hành." }, $"calendar-revision-{suffix}", version);
        var revisionJson = await Json(revision);
        Assert.Equal("Draft", revisionJson.RootElement.GetProperty("status").GetString());
        Assert.Equal(id, revisionJson.RootElement.GetProperty("previousVersionId").GetGuid());

        var detail = await client.GetAsync($"/api/hrm/v1/calendar-versions/{revisionJson.RootElement.GetProperty("id").GetGuid()}");
        var detailJson = await Json(detail);
        Assert.Single(detailJson.RootElement.GetProperty("days").EnumerateArray());

        var history = await client.GetAsync($"/api/hrm/v1/calendar-versions/{id}/history");
        var historyJson = await Json(history);
        Assert.NotEmpty(historyJson.RootElement.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Employee_can_read_published_calendar_but_cannot_create()
    {
        As(ActorType.HR);
        const short year = 2098;
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var create = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendars/years/{year}/versions",
            new { name = $"Lịch public {suffix}", reason = "Chuẩn bị phân quyền đọc." }, $"calendar-public-{suffix}");
        var json = await Json(create);
        var id = json.RootElement.GetProperty("id").GetGuid();
        var version = json.RootElement.GetProperty("version").GetInt64();
        var validate = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendar-versions/{id}/validate", new { reason = "Kiểm tra." }, $"calendar-public-validate-{suffix}", version);
        version = (await Json(validate)).RootElement.GetProperty("version").GetInt64();
        await Json(await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendar-versions/{id}/publish", new { reason = "Ban hành." }, $"calendar-public-publish-{suffix}", version));

        As(ActorType.Employee);
        var list = await client.GetAsync($"/api/hrm/v1/calendars/years/{year}");
        var listed = await Json(list);
        Assert.Single(listed.RootElement.GetProperty("items").EnumerateArray());

        var denied = await SendAsync(HttpMethod.Post, $"/api/hrm/v1/calendars/years/{year}/versions", new { name = "Không được phép", reason = "test" }, $"calendar-denied-{suffix}");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, object body, string idempotencyKey, long? version = null)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = JsonContent.Create(body) };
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
