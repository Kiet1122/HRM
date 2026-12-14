namespace Hrm.Application.Employees;

public sealed record FaceEnrollmentProviderResult(string Reference, string ProviderVersion);

public interface IFaceEnrollmentProvider
{
    bool IsSimulation { get; }

    Task<FaceEnrollmentProviderResult> EnrollAsync(
        Guid employeeId,
        string imageDataUrl,
        CancellationToken cancellationToken);
}
