using Hrm.Api.Middleware;
using Hrm.Api.Security;
using Hrm.Api.Endpoints;
using Hrm.Api.Services;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Attendance;
using Hrm.Application.Common;
using Hrm.Application.Calendar;
using Hrm.Application.Employees;
using Hrm.Application.Leave;
using Hrm.Application.Organization;
using Hrm.Application.Policy;
using Hrm.Application.Payroll;
using Hrm.Application.Workflow;
using Hrm.Application.Notifications;
using Hrm.Application.Reporting;
using Hrm.Application.Analytics;
using Hrm.Domain.Access;
using Hrm.Infrastructure;
using Hrm.Infrastructure.Demo;
using Hrm.Infrastructure.Attendance;
using Hrm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using System.Text.Json.Serialization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddAntiforgery();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentAccessContext, ClaimsAccessContext>();
builder.Services.AddScoped<IAuthorizationHandler, CanonicalPermissionHandler>();
builder.Services.AddScoped<MutationSupport>();
builder.Services.AddScoped<AccessContextUseCases>();
builder.Services.AddScoped<AccountUseCases>();
builder.Services.AddScoped<OrganizationUseCases>();
builder.Services.AddScoped<EmployeeUseCases>();
builder.Services.AddHttpClient<MachineLearningFaceEnrollmentProvider>();
builder.Services.AddScoped<EmployeeImportExportUseCases>();
builder.Services.AddScoped<AttendanceExportUseCases>();
builder.Services.AddScoped<JobPositionUseCases>();
builder.Services.AddScoped<AttendanceUseCases>();
builder.Services.AddScoped<AttendanceDailyReviewSynchronizer>();
builder.Services.AddScoped<AttendancePeriodUseCases>();
builder.Services.AddScoped<AttendanceVerificationUseCases>();
builder.Services.AddScoped<ShiftUseCases>();
builder.Services.AddScoped<LeaveUseCases>();
builder.Services.AddScoped<PolicyUseCases>();
builder.Services.AddScoped<PolicyLifecycleSynchronizer>();
builder.Services.AddScoped<CalendarUseCases>();
builder.Services.AddScoped<FormulaUseCases>();
builder.Services.AddScoped<CompensationUseCases>();
builder.Services.AddScoped<PayrollUseCases>();
builder.Services.AddScoped<WorkflowUseCases>();
builder.Services.AddScoped<ApprovalInboxUseCases>();
builder.Services.AddScoped<ApprovalTaskProjector>();
builder.Services.AddScoped<NotificationOutboxWriter>();
builder.Services.AddScoped<NotificationOutboxProcessor>();
builder.Services.AddScoped<NotificationUseCases>();
builder.Services.AddScoped<DashboardUseCases>();
builder.Services.AddScoped<ReportUseCases>();
builder.Services.AddScoped<AiAnalyticsUseCases>();
builder.Services.AddHostedService<PolicyLifecycleWorker>();
builder.Services.AddHostedService<AttendanceDailyReviewWorker>();
builder.Services.AddHostedService<NotificationOutboxWorker>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
var verificationOptions = new AttendanceVerificationOptions(
    builder.Configuration.GetValue("AttendanceVerification:SessionLifetimeMinutes", 10),
    builder.Configuration.GetValue("AttendanceVerification:OfficeLatitude", 11.060585m),
    builder.Configuration.GetValue("AttendanceVerification:OfficeLongitude", 106.697455m),
    builder.Configuration.GetValue("AttendanceVerification:RadiusMeters", 2000),
    builder.Configuration.GetSection("AttendanceVerification:TrustedNetworkPrefixes")
        .Get<string[]>() ?? ["127.", "::1", "192.168.2."],
    builder.Environment.IsDevelopment()
        && builder.Configuration.GetValue("AttendanceVerification:EnableDevelopmentEvidence", false),
    builder.Configuration.GetValue("AttendanceVerification:OfficeLocationCode", "PHUC_AN_CN3"),
    builder.Configuration["AttendanceVerification:QrSigningKey"]
        ?? throw new InvalidOperationException("AttendanceVerification:QrSigningKey is required."),
    builder.Configuration.GetValue("AttendanceVerification:QrLifetimeSeconds", 30),
    builder.Configuration.GetValue("FaceVerification:Mode", "Disabled"));
if (builder.Environment.IsProduction()
    && verificationOptions.QrSigningKey.StartsWith("REPLACE_", StringComparison.Ordinal))
    throw new InvalidOperationException(
        "AttendanceVerification:QrSigningKey must come from a production secret store.");
if (builder.Environment.IsProduction()
    && string.Equals(
        verificationOptions.FaceVerificationMode,
        "Simulated",
        StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException(
        "Simulated face verification is forbidden outside Development.");
builder.Services.AddSingleton(verificationOptions);
builder.Services.AddHttpClient<MachineLearningFaceVerificationProvider>();
builder.Services.AddScoped<IFaceVerificationProvider>(services =>
    string.Equals(
        verificationOptions.FaceVerificationMode,
        "MachineLearning",
        StringComparison.OrdinalIgnoreCase)
        ? services.GetRequiredService<MachineLearningFaceVerificationProvider>()
        : new DevelopmentFaceVerificationProvider(
            builder.Environment.IsDevelopment(),
            verificationOptions.FaceVerificationMode));
builder.Services.AddScoped<IFaceEnrollmentProvider>(services =>
    string.Equals(verificationOptions.FaceVerificationMode, "MachineLearning", StringComparison.OrdinalIgnoreCase)
        ? services.GetRequiredService<MachineLearningFaceEnrollmentProvider>()
        : builder.Environment.IsDevelopment()
            && string.Equals(verificationOptions.FaceVerificationMode, "Simulated", StringComparison.OrdinalIgnoreCase)
                ? new DevelopmentFaceEnrollmentProvider()
                : new DisabledFaceEnrollmentProvider());
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy =>
    {
        var origins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];
        if (origins.Length > 0)
            policy.WithOrigins(origins)
                .AllowAnyHeader()
                .AllowAnyMethod();
    }));

var jwtKey = builder.Configuration["Authentication:SigningKey"]
    ?? throw new InvalidOperationException("Authentication:SigningKey is required.");
var authentication = builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"];
        options.Audience = builder.Configuration["Authentication:Audience"];
        options.RequireHttpsMetadata =
            builder.Configuration.GetValue("Authentication:RequireHttpsMetadata", true);
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = "final-hrm",
            ValidateAudience = true,
            ValidAudience = "final-hrm-api",
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in typeof(CanonicalPermissions)
                 .GetFields()
                 .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                 .Select(field => (string)field.GetRawConstantValue()!))
        options.AddPolicy(permission, policy =>
            policy.RequireAuthenticatedUser()
                .AddRequirements(new CanonicalPermissionRequirement(permission)));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var migrationScope = app.Services.CreateScope();
    var db = migrationScope.ServiceProvider.GetRequiredService<HrmDbContext>();
    try
    {
        await db.Database.MigrateAsync();
        if (app.Configuration.GetValue("DemoMode:SeedOnStartup", false))
            await migrationScope.ServiceProvider
                .GetRequiredService<DemoScenarioSeeder>()
                .SeedAsync();
    }
    catch (Exception exception)
    {
        migrationScope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("DevelopmentDatabaseMigration")
            .LogWarning(exception, "Development database migration was not applied.");
    }
}

// Handle expected business failures before the framework exception handler so
// API clients receive the same structured error contract on every route.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (UseCaseException exception)
    {
        var handler = context.RequestServices.GetRequiredService<IExceptionHandler>();
        await handler.TryHandleAsync(context, exception, context.RequestAborted);
    }
});
app.UseExceptionHandler();
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

if (app.Environment.IsDevelopment())
    app.MapOpenApi("/openapi/{documentName}.json");

var lanFrontendPath = app.Configuration["LanHosting:FrontendPath"];
if (!string.IsNullOrWhiteSpace(lanFrontendPath)
    && Directory.Exists(lanFrontendPath))
{
    var frontendFiles = new PhysicalFileProvider(lanFrontendPath);
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = frontendFiles
    });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = frontendFiles
    });
}

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "Hrm.Api",
    database = "SQL Server"
})).AllowAnonymous();

app.MapPost("/api/auth/login", async (LoginRequest request, HrmDbContext db) =>
{
    var identity = db.IdentitiesSet.SingleOrDefault(item =>
        item.UserName == request.Username.Trim());
    var employee = identity?.EmployeeId is Guid employeeId
        ? db.EmployeesSet.SingleOrDefault(item => item.Id == employeeId)
        : null;
    var access = identity is null
        ? null
        : db.AccessContextsSet.SingleOrDefault(item => item.IdentityId == identity.Id && item.IsActive);
    if (identity is null
        || employee is null
        || access is null
        || !identity.IsActive
        || identity.IsLocked
        || employee.EmploymentStatus != "Active"
        || !identity.VerifyPassword(request.Password))
        return Results.Unauthorized();
    identity.MarkLoggedIn(DateTimeOffset.UtcNow);
    await db.SaveChangesAsync();
    var roles = new List<string> { "employee" };
    if (access.Actor != ActorType.Employee)
        roles.Add(access.Actor.ToString().ToLowerInvariant());
    var claims = new[]
    {
        new Claim("identity_id", identity.Id.ToString()),
        new Claim(ClaimTypes.NameIdentifier, identity.Id.ToString()),
        new Claim(ClaimTypes.Name, employee.DisplayName)
    };
    var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken("final-hrm", "final-hrm-api", claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
    return Results.Ok(new
    {
        accessToken = new JwtSecurityTokenHandler().WriteToken(token),
        accountId = identity.Id,
        name = employee.DisplayName,
        employeeCode = employee.EmployeeNumber,
        roles,
        mustChangePassword = identity.MustChangePassword
    });
}).AllowAnonymous();

app.MapPost("/api/auth/change-password", async (
    ChangePasswordRequest request,
    HttpContext http,
    HrmDbContext db) =>
{
    var claim = http.User.FindFirstValue("identity_id") ?? http.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(claim, out var identityId))
        return Results.Unauthorized();
    var identity = db.IdentitiesSet.SingleOrDefault(item => item.Id == identityId);
    if (identity is null || !identity.IsActive || identity.IsLocked)
        return Results.Unauthorized();
    identity.ChangePassword(request.CurrentPassword, request.NewPassword, DateTimeOffset.UtcNow);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

var api = app.MapGroup("/api/hrm/v1").RequireAuthorization();

api.MapGet("/me", (ICurrentAccessContext current) =>
{
    var context = current.GetRequired();
    return Results.Ok(new
    {
        context.IdentityId,
        context.EmployeeId,
        actor = context.Actor.ToString(),
        context.Revision,
        context.ScopeVersionId
    });
}).RequireAuthorization(CanonicalPermissions.AccountViewSelf);

api.MapPhaseOneEndpoints();
api.MapAccountEndpoints();
api.MapAttendanceEndpoints();
api.MapLeaveEndpoints();
api.MapSelfServiceEndpoints();
api.MapOvertimeEndpoints();
api.MapShiftEndpoints();
api.MapPolicyEndpoints();
api.MapCalendarEndpoints();
api.MapFormulaEndpoints();
api.MapCompensationEndpoints();
api.MapPayrollEndpoints();
api.MapWorkflowEndpoints();
api.MapApprovalTaskEndpoints();
api.MapNotificationEndpoints();
api.MapActivityEndpoints();
api.MapReportingEndpoints();
api.MapAiAnalyticsEndpoints();
api.MapSystemSettingsEndpoints();

app.Map("/api/{**path}", () => Results.NotFound());

if (!string.IsNullOrWhiteSpace(lanFrontendPath)
    && File.Exists(Path.Combine(lanFrontendPath, "index.html")))
    app.MapFallback(async context =>
        await context.Response.SendFileAsync(
            Path.Combine(lanFrontendPath, "index.html")));

app.Run();

public partial class Program;

public sealed record LoginRequest(string Username, string Password);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
