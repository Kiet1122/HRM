using Hrm.Application.Attendance;

namespace Hrm.Infrastructure.Attendance;

public sealed class DevelopmentFaceVerificationProvider(
    bool isDevelopment,
    string mode)
    : IFaceVerificationProvider
{
    public Task<FaceVerificationResult> VerifyAsync(
        Guid employeeId, string enrollmentReference,
        IReadOnlyList<string> probeFrames, CancellationToken cancellationToken)
    {
        var simulated = isDevelopment
            && string.Equals(mode, "Simulated", StringComparison.OrdinalIgnoreCase);
        var matched = simulated
            && !string.IsNullOrWhiteSpace(enrollmentReference)
            && probeFrames is { Count: >= 3 }
            && probeFrames.All(frame => frame.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal)
                && frame.Length > 1_000);
        return Task.FromResult(new FaceVerificationResult(
            matched,
            matched,
            matched ? $"camera-capture:{employeeId}:{DateTimeOffset.UtcNow:O}" : null,
            matched ? "SimulatedDevelopment" : "Disabled",
            matched ? 0.99m : null,
            matched ? 0.98m : null,
            matched ? 0.85m : null,
            "development-face-v1"));
    }
}
