using Hrm.Application.Access;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hrm.Api.Endpoints;

/// <summary>
/// Safe, read-only projection of runtime configuration for the Admin workspace.
/// Secrets and mutable HR/business configuration are deliberately excluded.
/// </summary>
public static class SystemSettingsEndpoints
{
    public static void MapSystemSettingsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/system/settings", async (
                IConfiguration configuration,
                IWebHostEnvironment environment,
                HrmDbContext db,
                CancellationToken cancellationToken) =>
            {
                var databaseConnected = false;
                try
                {
                    databaseConnected = await db.Database.CanConnectAsync(cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    databaseConnected = false;
                }

                var faceMode = configuration["FaceVerification:Mode"] ?? "Disabled";
                var groqKeyConfigured = !string.IsNullOrWhiteSpace(configuration["Groq:ApiKey"]);
                var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                var trustedNetworks = configuration.GetSection("AttendanceVerification:TrustedNetworkPrefixes").Get<string[]>() ?? [];

                return Results.Ok(new
                {
                    generatedAtUtc = DateTimeOffset.UtcNow,
                    environment = environment.EnvironmentName,
                    application = new
                    {
                        status = "Running",
                        database = new { connected = databaseConnected, source = "SQL Server" },
                        frontend = new { allowedOriginsCount = allowedOrigins.Length },
                        timezone = "Asia/Ho_Chi_Minh"
                    },
                    attendance = new
                    {
                        verificationMode = faceMode,
                        editable = environment.IsDevelopment(),
                        source = environment.IsDevelopment() ? "appsettings.Development.json" : "Môi trường triển khai",
                        officeLocationCode = configuration["AttendanceVerification:OfficeLocationCode"] ?? "—",
                        officeLatitude = configuration.GetValue("AttendanceVerification:OfficeLatitude", 0m),
                        officeLongitude = configuration.GetValue("AttendanceVerification:OfficeLongitude", 0m),
                        radiusMeters = configuration.GetValue("AttendanceVerification:RadiusMeters", 0),
                        sessionLifetimeMinutes = configuration.GetValue("AttendanceVerification:SessionLifetimeMinutes", 0),
                        trustedNetworkPrefixesCount = trustedNetworks.Length,
                        trustedNetworkPrefixes = trustedNetworks,
                        developmentEvidenceEnabled = environment.IsDevelopment()
                            && configuration.GetValue("AttendanceVerification:EnableDevelopmentEvidence", false)
                    },
                    ai = new
                    {
                        provider = groqKeyConfigured ? "Groq" : "Chưa cấu hình",
                        model = configuration["Groq:Model"] ?? "Mặc định",
                        apiKeyConfigured = groqKeyConfigured,
                        secretsVisible = false
                    },
                    security = new
                    {
                        httpsRequired = !environment.IsDevelopment()
                            || configuration.GetValue("Authentication:RequireHttpsMetadata", true),
                        authenticationConfigured = !string.IsNullOrWhiteSpace(configuration["Authentication:SigningKey"]),
                        secretsVisible = false,
                        configurationSource = "Visual Studio User Secrets / môi trường chạy"
                    }
                });
            })
            .RequireAuthorization(CanonicalPermissions.AccessContextConfigure);

        api.MapPut("/system/settings/attendance", async (
                AttendanceRuntimeSettingsRequest request,
                IWebHostEnvironment environment,
                CancellationToken cancellationToken) =>
            {
                if (!environment.IsDevelopment())
                    return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Không cho phép sửa cấu hình runtime ngoài môi trường phát triển.");
                if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
                    return Results.BadRequest(new { code = "ATTENDANCE_GPS_INVALID", message = "Tọa độ GPS không hợp lệ." });
                if (request.RadiusMeters is < 10 or > 100000)
                    return Results.BadRequest(new { code = "ATTENDANCE_RADIUS_INVALID", message = "Bán kính phải từ 10 đến 100.000 mét." });
                if (string.IsNullOrWhiteSpace(request.LocationCode) || request.LocationCode.Trim().Length > 80)
                    return Results.BadRequest(new { code = "ATTENDANCE_LOCATION_CODE_INVALID", message = "Mã địa điểm không hợp lệ." });
                var prefixes = (request.TrustedNetworkPrefixes ?? [])
                    .Select(item => item.Trim())
                    .Where(item => item.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                if (prefixes.Length == 0)
                    return Results.BadRequest(new { code = "ATTENDANCE_WIFI_REQUIRED", message = "Phải có ít nhất một mạng Wi‑Fi/IP tin cậy." });

                var path = Path.Combine(environment.ContentRootPath, "appsettings.Development.json");
                if (!File.Exists(path))
                    return Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Không tìm thấy file cấu hình môi trường phát triển.");
                var root = JsonNode.Parse(await File.ReadAllTextAsync(path, cancellationToken))?.AsObject()
                    ?? throw new InvalidOperationException("Không thể đọc appsettings.Development.json.");
                var attendance = root["AttendanceVerification"] as JsonObject ?? new JsonObject();
                attendance["OfficeLatitude"] = request.Latitude;
                attendance["OfficeLongitude"] = request.Longitude;
                attendance["RadiusMeters"] = request.RadiusMeters;
                attendance["OfficeLocationCode"] = request.LocationCode.Trim();
                attendance["TrustedNetworkPrefixes"] = new JsonArray(prefixes.Select(item => (JsonNode?)JsonValue.Create(item)).ToArray());
                root["AttendanceVerification"] = attendance;
                await File.WriteAllTextAsync(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), cancellationToken);

                return Results.Ok(new
                {
                    saved = true,
                    requiresRestart = true,
                    message = "Đã lưu cấu hình GPS và Wi‑Fi/IP. Hãy khởi động lại Hrm.Api trong Visual Studio để áp dụng cho luồng chấm công."
                });
            })
            .RequireAuthorization(CanonicalPermissions.AccessContextConfigure);
    }
}

public sealed record AttendanceRuntimeSettingsRequest(
    decimal Latitude,
    decimal Longitude,
    int RadiusMeters,
    string LocationCode,
    string[]? TrustedNetworkPrefixes);
