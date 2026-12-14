using System.Security.Cryptography;
using System.Text;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Attendance;

namespace Hrm.Application.Attendance;

public sealed record AttendanceVerificationOptions(
    int SessionLifetimeMinutes,
    decimal OfficeLatitude,
    decimal OfficeLongitude,
    int RadiusMeters,
    IReadOnlyList<string> TrustedNetworkPrefixes,
    bool EnableDevelopmentEvidence,
    string OfficeLocationCode,
    string QrSigningKey,
    int QrLifetimeSeconds,
    string FaceVerificationMode);

public sealed record FaceVerificationResult(
    bool Matched,
    bool LivenessPassed,
    string? Reference,
    string Assurance,
    decimal? MatchScore = null,
    decimal? LivenessScore = null,
    decimal? DecisionThreshold = null,
    string? ProviderVersion = null);

public interface IFaceVerificationProvider
{
    Task<FaceVerificationResult> VerifyAsync(
        Guid employeeId, string enrollmentReference,
        IReadOnlyList<string> probeFrames, CancellationToken cancellationToken);
}

public sealed record VerificationSessionResult(
    Guid Id, string Action, VerificationStep CurrentStep,
    DateTimeOffset ExpiresAt, long Version,
    int? DistanceMeters, string? DemoQrToken, string? DemoFaceProbeToken,
    decimal? DemoOfficeLatitude, decimal? DemoOfficeLongitude, int RadiusMeters);

public sealed record WifiVerificationCommand(string? NetworkReference);
public sealed record GpsVerificationCommand(decimal Latitude, decimal Longitude, decimal AccuracyMeters);
public sealed record QrVerificationCommand(string Token);
public sealed record FaceVerificationCommand(IReadOnlyList<string> ProbeFrames);
public sealed record CommitVerificationCommand(long? ExpectedAttendanceVersion);
public sealed record OfficeQrChallengeResult(
    string Token, string LocationCode, DateTimeOffset ExpiresAt);

public sealed class AttendanceVerificationUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    AttendanceVerificationOptions options,
    IFaceVerificationProvider faceProvider,
    AttendancePeriodUseCases periods)
{
    public async Task<VerificationSessionResult> StartAsync(
        string action, CancellationToken cancellationToken)
    {
        var employeeId = RequireEmployee();
        var now = DateTimeOffset.UtcNow;
        var businessDate = DateOnly.FromDateTime(
            now.ToOffset(TimeSpan.FromHours(7)).DateTime);

        // A company has one attendance period per month. Ensure it exists before
        // opening a verification session so the later commit cannot fail only
        // because the monthly period was never materialized.
        var periodCommand = new CreateAttendancePeriodCommand(
            businessDate.Year, businessDate.Month);
        var periodEnvelope = new CommandEnvelope(
            $"attendance-auto-period-{businessDate:yyyyMM}",
            OperationHash.Sha256($"attendance-auto-period:{businessDate:yyyy-MM}"),
            $"attendance-auto-period:{businessDate:yyyyMM}");
        await periods.EnsureAsync(periodCommand, periodEnvelope, cancellationToken);

        var session = new AttendanceVerificationSession(
            Guid.NewGuid(), employeeId, action, string.Empty, now,
            now.AddMinutes(Math.Clamp(options.SessionLifetimeMinutes, 2, 30)));
        db.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return ToResult(session, null, null);
    }

    public VerificationSessionResult Get(Guid sessionId) =>
        ToResult(OwnSession(sessionId), null, null);

    public VerificationSessionResult RequireReady(Guid sessionId)
    {
        var session = OwnSession(sessionId);
        if (session.CurrentStep != VerificationStep.ReadyToCommit)
            throw new UseCaseException(
                FailureKind.Conflict, "VERIFICATION_NOT_COMPLETE",
                "Chưa hoàn tất toàn bộ bước xác minh.");
        return ToResult(session, null, null);
    }

    public async Task<VerificationSessionResult> VerifyWifiAsync(
        Guid sessionId, string remoteIp, WifiVerificationCommand command,
        CancellationToken cancellationToken)
    {
        var session = OwnSession(sessionId);
        var reference = string.IsNullOrWhiteSpace(command.NetworkReference)
            ? remoteIp
            : command.NetworkReference.Trim();
        var trusted = options.TrustedNetworkPrefixes.Any(prefix =>
            reference.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        if (!trusted && !(options.EnableDevelopmentEvidence && reference == "demo-office-wifi"))
            throw new UseCaseException(
                FailureKind.Conflict, "UNTRUSTED_OFFICE_NETWORK",
                "Thiết bị không thuộc mạng nội bộ được phép.");
        session.VerifyWifi(reference, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToResult(session, null, null);
    }

    public async Task<VerificationSessionResult> VerifyGpsAsync(
        Guid sessionId, GpsVerificationCommand command,
        CancellationToken cancellationToken)
    {
        if (command.AccuracyMeters <= 0 || command.AccuracyMeters > 150)
            throw new UseCaseException(
                FailureKind.Validation, "GPS_ACCURACY_INSUFFICIENT",
                "Độ chính xác GPS không đạt yêu cầu.");
        var session = OwnSession(sessionId);
        var distance = DistanceMeters(
            command.Latitude, command.Longitude,
            options.OfficeLatitude, options.OfficeLongitude);
        if (distance > options.RadiusMeters)
            throw new UseCaseException(
                FailureKind.Conflict, "OUTSIDE_ATTENDANCE_RADIUS",
                $"Vị trí cách điểm làm việc {distance} m, vượt phạm vi {options.RadiusMeters} m.");
        session.VerifyGps(command.Latitude, command.Longitude, distance, command.AccuracyMeters, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToResult(session, null, null);
    }

    public async Task<VerificationSessionResult> VerifyQrAsync(
        Guid sessionId, QrVerificationCommand command,
        CancellationToken cancellationToken)
    {
        var session = OwnSession(sessionId);
        if (!IsValidOfficeQr(command.Token, DateTimeOffset.UtcNow))
            throw new UseCaseException(
                FailureKind.Conflict, "INVALID_QR_CHALLENGE",
                "Mã QR không hợp lệ hoặc đã hết hạn.");
        session.VerifyQr(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToResult(session, null, null);
    }

    public OfficeQrChallengeResult CurrentOfficeQr()
    {
        var now = DateTimeOffset.UtcNow;
        var lifetime = Math.Clamp(options.QrLifetimeSeconds, 15, 120);
        var window = now.ToUnixTimeSeconds() / lifetime;
        var payload = $"{options.OfficeLocationCode}.{window}";
        var signature = Sign(payload);
        return new OfficeQrChallengeResult(
            $"v1.{payload}.{signature}",
            options.OfficeLocationCode,
            DateTimeOffset.FromUnixTimeSeconds((window + 1) * lifetime));
    }

    public async Task<VerificationSessionResult> VerifyFaceAsync(
        Guid sessionId, FaceVerificationCommand command,
        CancellationToken cancellationToken)
    {
        var session = OwnSession(sessionId);
        var identity = db.Identities.SingleOrDefault(item => item.EmployeeId == session.EmployeeId && item.UserName != null);
        if (identity?.FaceEnrollmentReference is null)
            throw new UseCaseException(FailureKind.Conflict, "FACE_NOT_ENROLLED", "Nhân viên chưa được đăng ký khuôn mặt.");
        if (command.ProbeFrames is not { Count: >= 3 and <= 6 }
            || command.ProbeFrames.Any(string.IsNullOrWhiteSpace))
            throw new UseCaseException(
                FailureKind.Validation, "FACE_SCAN_INCOMPLETE",
                "Cần quét liên tục khuôn mặt bằng camera trước khi ghi nhận chấm công.");
        var result = await faceProvider.VerifyAsync(
            session.EmployeeId, identity.FaceEnrollmentReference,
            command.ProbeFrames, cancellationToken);
        if (!result.Matched || !result.LivenessPassed
            || string.IsNullOrWhiteSpace(result.Reference))
            throw new UseCaseException(
                FailureKind.Conflict, "FACE_NOT_MATCHED",
                "Không xác minh được khuôn mặt.");
        session.VerifyFace(
            result.Reference!,
            result.MatchScore,
            result.LivenessScore,
            result.DecisionThreshold,
            result.ProviderVersion ?? result.Assurance,
            DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToResult(session, null, null);
    }

    public async Task<AttendanceVerificationSession> CompleteAsync(
        Guid sessionId, CancellationToken cancellationToken)
    {
        var session = OwnSession(sessionId);
        session.Complete(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return session;
    }

    private AttendanceVerificationSession OwnSession(Guid sessionId)
    {
        var employeeId = RequireEmployee();
        return Guard.Available(db.AttendanceVerificationSessions.SingleOrDefault(
            item => item.Id == sessionId && item.EmployeeId == employeeId));
    }

    private Guid RequireEmployee() => current.GetRequired().EmployeeId
        ?? throw new UseCaseException(
            FailureKind.Unavailable, "RESOURCE_UNAVAILABLE",
            "Không thể cung cấp tài nguyên được yêu cầu.");

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private bool IsValidOfficeQr(string token, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        var parts = token.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4 || parts[0] != "v1"
            || parts[1] != options.OfficeLocationCode
            || !long.TryParse(parts[2], out var tokenWindow))
            return false;
        var lifetime = Math.Clamp(options.QrLifetimeSeconds, 15, 120);
        var currentWindow = now.ToUnixTimeSeconds() / lifetime;
        if (Math.Abs(currentWindow - tokenWindow) > 1) return false;
        var expected = Sign($"{parts[1]}.{parts[2]}");
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(parts[3]));
    }

    private string Sign(string value) =>
        Convert.ToHexString(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(options.QrSigningKey),
            Encoding.UTF8.GetBytes(value)));

    private static int DistanceMeters(
        decimal latitude, decimal longitude,
        decimal targetLatitude, decimal targetLongitude)
    {
        const double earthRadius = 6_371_000;
        static double Radians(decimal value) => (double)value * Math.PI / 180;
        var deltaLatitude = Radians(targetLatitude - latitude);
        var deltaLongitude = Radians(targetLongitude - longitude);
        var sourceLatitude = Radians(latitude);
        var destinationLatitude = Radians(targetLatitude);
        var value = Math.Pow(Math.Sin(deltaLatitude / 2), 2)
                    + Math.Cos(sourceLatitude) * Math.Cos(destinationLatitude)
                    * Math.Pow(Math.Sin(deltaLongitude / 2), 2);
        return (int)Math.Round(
            earthRadius * 2 * Math.Atan2(Math.Sqrt(value), Math.Sqrt(1 - value)));
    }

    private VerificationSessionResult ToResult(
        AttendanceVerificationSession session,
        string? demoQrToken,
        string? demoFaceProbeToken)
    {
        return new(session.Id, session.Action, session.CurrentStep, session.ExpiresAtUtc,
            session.Version, session.DistanceMeters,
            options.EnableDevelopmentEvidence ? demoQrToken : null,
            options.EnableDevelopmentEvidence ? demoFaceProbeToken : null,
            options.EnableDevelopmentEvidence ? options.OfficeLatitude : null,
            options.EnableDevelopmentEvidence ? options.OfficeLongitude : null,
            options.RadiusMeters);
    }
}
