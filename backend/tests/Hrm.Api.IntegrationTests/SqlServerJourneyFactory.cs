using System.Security.Claims;
using System.Text.Encodings.Web;
using Hrm.Application.Abstractions;
using Hrm.Application.Analytics;
using Hrm.Application.Notifications;
using Hrm.Api.Services;
using Hrm.Domain.Access;
using Hrm.Domain.Attendance;
using Hrm.Domain.Policy;
using Hrm.Infrastructure.Demo;
using Hrm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Hrm.Api.IntegrationTests;

public sealed class SqlServerJourneyFactory :
    WebApplicationFactory<Program>,
    IAsyncLifetime
{
    private readonly string _databaseName =
        $"FinalHrmTests_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("AttendanceVerification:EnableDevelopmentEvidence", "true");
        builder.UseSetting("FaceVerification:Mode", "Simulated");
        builder.ConfigureServices(services =>
        {
            var notificationWorker = services.SingleOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(NotificationOutboxWorker));
            if (notificationWorker is not null) services.Remove(notificationWorker);
            var attendanceReviewWorker = services.SingleOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(AttendanceDailyReviewWorker));
            if (attendanceReviewWorker is not null) services.Remove(attendanceReviewWorker);
            services.RemoveAll<DbContextOptions<HrmDbContext>>();
            services.RemoveAll<HrmDbContext>();
            services.RemoveAll<IHrmDbContext>();
            services.AddDbContext<HrmDbContext>(options =>
                options.UseSqlServer(ConnectionString));
            services.AddScoped<IHrmDbContext>(provider =>
                provider.GetRequiredService<HrmDbContext>());
            services.RemoveAll<IAiAssistantProvider>();
            services.AddSingleton<IAiAssistantProvider, TestAiAssistantProvider>();

            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        TestAuthenticationHandler.SchemeName;
                    options.DefaultChallengeScheme =
                        TestAuthenticationHandler.SchemeName;
                    options.DefaultForbidScheme =
                        TestAuthenticationHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    _ => { });
        });
    }

    public async Task InitializeAsync()
    {
        _ = Server;
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
        await db.Database.MigrateAsync();
        await scope.ServiceProvider
            .GetRequiredService<DemoScenarioSeeder>()
            .SeedAsync();
    }

    public async Task EnsureCurrentAttendanceScenarioAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
        var businessDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var start = new DateOnly(businessDate.Year, businessDate.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var period = await db.AttendancePeriodsSet
            .SingleOrDefaultAsync(item => item.StartDate == start);

        var employeeId = DemoScenarioIds.Employee(ActorType.Employee);
        var identity = await db.IdentitiesSet.SingleAsync(item => item.EmployeeId == employeeId);
        if (identity.FaceEnrollmentReference is null)
            identity.EnrollFace("qa-face-provider-nv001", DateTimeOffset.UtcNow);
        var assignment = await db.OrganizationAssignmentsSet
            .Where(item => item.EmployeeId == employeeId && item.EffectiveFrom <= businessDate
                && (item.EffectiveTo == null || item.EffectiveTo >= businessDate))
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstAsync();
        var attendancePolicyVersion = await (
            from version in db.PolicyVersionsSet
            join policyDefinition in db.PoliciesSet on version.PolicyId equals policyDefinition.Id
            where policyDefinition.PolicyType == PolicyTypes.Attendance
                && version.LifecycleStatus == PolicyLifecycle.Active
            orderby version.EffectiveFrom descending
            select version).FirstAsync();
        var shift = await db.WorkShiftVersions
            .Where(item => item.Status == ShiftVersionStatus.Active
                && item.EffectiveFrom <= businessDate
                && (item.EffectiveTo == null || item.EffectiveTo >= businessDate))
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstAsync();

        if (period is null)
        {
            period = new AttendancePeriod(
                Guid.NewGuid(), DemoScenarioIds.Scope, start, end, attendancePolicyVersion.Id);
            period.SetCompanyOrganizationNode(DemoScenarioIds.RootNode);
            db.AttendancePeriodsSet.Add(period);
        }
        else
        {
            if (period.Status == AttendancePeriodStatus.Closing)
                period.Close(DateTimeOffset.UtcNow);
            if (period.Status == AttendancePeriodStatus.Closed)
                period.Reopen("Chuẩn bị dữ liệu integration test.", DateTimeOffset.UtcNow);
        }

        var expectedStart = new DateTimeOffset(businessDate.ToDateTime(shift.StartLocalTime), TimeSpan.FromHours(7)).ToUniversalTime();
        var expectedEnd = new DateTimeOffset(businessDate.AddDays(shift.EndDayOffset).ToDateTime(shift.EndLocalTime), TimeSpan.FromHours(7)).ToUniversalTime();
        if (!await db.ScheduledAttendanceDaysSet.AnyAsync(item =>
                item.PeriodId == period.Id
                && item.EmployeeId == employeeId
                && item.BusinessDate == businessDate))
        {
            var day = new ScheduledAttendanceDay(
                Guid.NewGuid(), period.Id, employeeId, businessDate, shift.Id,
                period.AppliedWorkPolicyVersionId, assignment.Id, expectedStart,
                expectedEnd, ScheduledAttendanceDayType.WorkDay);
            db.ScheduledAttendanceDaysSet.Add(day);
        }
        await db.SaveChangesAsync();
    }

    public async Task ProcessNotificationsAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<NotificationOutboxProcessor>()
            .ProcessAsync(100, CancellationToken.None);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
        await db.Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }

    private string ConnectionString =>
        $"Server=(localdb)\\MSSQLLocalDB;Database={_databaseName};" +
        "Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";
}

public sealed class TestAiAssistantProvider : IAiAssistantProvider
{
    public Task<AiAssistantCompletion> CompleteAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken) => Task.FromResult(
        new AiAssistantCompletion("Groq-Test", "test-model", "Đây là câu trả lời tham vấn giả lập cho kiểm thử."));
}

public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "IntegrationTest";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Subject", out var subject)
            || !Guid.TryParse(subject, out var identityId))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, identityId.ToString())],
            SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
