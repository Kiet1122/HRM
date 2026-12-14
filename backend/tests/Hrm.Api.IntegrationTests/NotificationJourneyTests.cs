using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Api.IntegrationTests;

public sealed class NotificationJourneyTests(
    SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Committed_overtime_creates_private_idempotent_hr_notification()
    {
        As(ActorType.Manager);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        using var create = await Post(
            "/api/hrm/v1/overtime/requests",
            new
            {
                employeeId = DemoScenarioIds.Employee(ActorType.Employee),
                date,
                start = "18:00:00",
                end = "20:00:00",
                hours = 2,
                reason = "Kiểm thử outbox thông báo"
            },
            "notification-overtime-create-001");
        using var created = await Json(create);
        var sourceId = created.RootElement.GetProperty("id").GetGuid();

        await factory.ProcessNotificationsAsync();
        await factory.ProcessNotificationsAsync();

        As(ActorType.HR);
        using var listResponse = await client.GetAsync(
            "/api/hrm/v1/notifications/me?readState=unread&pageSize=100");
        using var list = await Json(listResponse);
        var matches = list.RootElement.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("sourceId").GetGuid() == sourceId)
            .ToArray();
        Assert.Single(matches);
        var notificationId = matches[0].GetProperty("id").GetGuid();
        Assert.Equal("ActionRequired", matches[0].GetProperty("severity").GetString());
        Assert.DoesNotContain("outbox", matches[0].GetProperty("body").GetString()!,
            StringComparison.OrdinalIgnoreCase);

        // A linked personal workspace may read only its Employee inbox; it must
        // not surface an item delivered specifically to the HR role.
        using var personalInbox = await client.GetAsync(
            "/api/hrm/v1/notifications/me?audienceActor=Employee&pageSize=100");
        using var personalItems = await Json(personalInbox);
        Assert.DoesNotContain(personalItems.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == matches[0].GetProperty("id").GetGuid());
        using var otherRoleInbox = await client.GetAsync(
            "/api/hrm/v1/notifications/me?audienceActor=Manager&pageSize=100");
        Assert.Equal(HttpStatusCode.NotFound, otherRoleInbox.StatusCode);

        using var beforeCountResponse = await client.GetAsync(
            "/api/hrm/v1/notifications/me/unread-count");
        using var beforeCount = await Json(beforeCountResponse);
        var unreadBefore = beforeCount.RootElement.GetProperty("count").GetInt32();

        using var read = await Post(
            $"/api/hrm/v1/notifications/me/{notificationId}/read",
            new { }, "notification-read-001");
        using var readJson = await Json(read);
        Assert.True(readJson.RootElement.GetProperty("isRead").GetBoolean());

        using var count = await client.GetAsync("/api/hrm/v1/notifications/me/unread-count");
        using var countJson = await Json(count);
        Assert.Equal(unreadBefore - 1, countJson.RootElement.GetProperty("count").GetInt32());

        As(ActorType.Employee);
        using var forbidden = await client.GetAsync(
            $"/api/hrm/v1/notifications/me/{notificationId}");
        Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);

        As(ActorType.HR);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).ToString("yyyy-MM-dd");
        using var dateFilteredResponse = await client.GetAsync(
            $"/api/hrm/v1/notifications/me?from={today}&to={today}&pageSize=100");
        using var dateFiltered = await Json(dateFilteredResponse);
        Assert.Contains(dateFiltered.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == notificationId);
        using var invalidRange = await client.GetAsync(
            $"/api/hrm/v1/notifications/me?from={today}&to={DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-1):yyyy-MM-dd}");
        Assert.Equal((HttpStatusCode)422, invalidRange.StatusCode);
    }

    [Fact]
    public async Task Hr_can_broadcast_immutable_notice_to_active_employee_accounts()
    {
        As(ActorType.HR);
        var command = new
        {
            title = "Thông báo kiểm thử toàn công ty",
            body = "Vui lòng kiểm tra lịch làm việc trong tháng này."
        };
        using var response = await Post(
            "/api/hrm/v1/notifications/broadcast", command, "company-broadcast-001");
        using var result = await Json(response);
        var announcementId = result.RootElement.GetProperty("id").GetGuid();
        Assert.True(result.RootElement.GetProperty("recipientCount").GetInt32() > 0);
        Assert.Equal("Queued", result.RootElement.GetProperty("status").GetString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
            var audit = await db.ActivityHistorySet.SingleAsync(item =>
                item.AggregateType == "CompanyAnnouncement"
                && item.AggregateId == announcementId);
            Assert.Equal(ActorType.HR, audit.Actor);
            Assert.Contains(command.title, audit.AfterSnapshot, StringComparison.Ordinal);
            Assert.Contains("recipientCount", audit.AfterSnapshot, StringComparison.Ordinal);
        }

        using var replayResponse = await Post(
            "/api/hrm/v1/notifications/broadcast", command, "company-broadcast-001");
        using var replay = await Json(replayResponse);
        Assert.Equal(announcementId, replay.RootElement.GetProperty("id").GetGuid());

        await factory.ProcessNotificationsAsync();
        As(ActorType.Employee);
        using var inboxResponse = await client.GetAsync(
            "/api/hrm/v1/notifications/me?sourceType=CompanyAnnouncement&pageSize=100");
        using var inbox = await Json(inboxResponse);
        var item = Assert.Single(inbox.RootElement.GetProperty("items").EnumerateArray(),
            notification => notification.GetProperty("sourceId").GetGuid() == announcementId);
        Assert.Equal(command.title, item.GetProperty("title").GetString());
        Assert.Equal(command.body, item.GetProperty("body").GetString());
        Assert.Equal("CompanyAnnouncement", item.GetProperty("sourceType").GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            item.GetProperty("routeParametersJson").GetString()));

        foreach (var actor in new[] { ActorType.Employee, ActorType.Manager, ActorType.Director, ActorType.Admin })
        {
            As(actor);
            using var forbidden = await Post(
                "/api/hrm/v1/notifications/broadcast",
                new { title = "Không được gửi", body = "Không được gửi." },
                $"{actor}-broadcast-forbidden-001");
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }

        As(ActorType.HR);
        using var invalid = await Post(
            "/api/hrm/v1/notifications/broadcast",
            new { title = " ", body = "Nội dung" },
            "hr-broadcast-invalid-001");
        Assert.Equal((HttpStatusCode)422, invalid.StatusCode);
    }

    private void As(ActorType actor)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add(
            "X-Test-Subject", DemoScenarioIds.Identity(actor).ToString());
    }

    private async Task<HttpResponseMessage> Post(
        string uri, object body, string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return await client.SendAsync(request);
    }

    private static async Task<JsonDocument> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {content}");
        return JsonDocument.Parse(content);
    }
}
