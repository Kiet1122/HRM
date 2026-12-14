using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hrm.Application.Common;
using Hrm.Application.Employees;
using Microsoft.Extensions.Configuration;

namespace Hrm.Infrastructure.Attendance;

public sealed class DevelopmentFaceEnrollmentProvider : IFaceEnrollmentProvider
{
    public bool IsSimulation => true;

    public Task<FaceEnrollmentProviderResult> EnrollAsync(
        Guid employeeId,
        string imageDataUrl,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(imageDataUrl)));
        return Task.FromResult(new FaceEnrollmentProviderResult(
            $"dev-face:{employeeId:N}:{digest[..32]}",
            "SimulatedDevelopment (mô phỏng, không phải nhận diện sinh trắc học thật)"));
    }
}

public sealed class MachineLearningFaceEnrollmentProvider(
    HttpClient http,
    IConfiguration configuration) : IFaceEnrollmentProvider
{
    public bool IsSimulation => false;

    public async Task<FaceEnrollmentProviderResult> EnrollAsync(
        Guid employeeId,
        string imageDataUrl,
        CancellationToken cancellationToken)
    {
        var endpoint = configuration["FaceEnrollment:MachineLearningEndpoint"];
        if (string.IsNullOrWhiteSpace(endpoint))
            throw new UseCaseException(
                FailureKind.Unavailable,
                "FACE_ENROLLMENT_PROVIDER_UNAVAILABLE",
                "Dịch vụ đăng ký khuôn mặt chưa được cấu hình.");

        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(endpoint,
                new { employeeId, imageDataUrl }, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new UseCaseException(
                FailureKind.Unavailable,
                "FACE_ENROLLMENT_PROVIDER_UNAVAILABLE",
                "Dịch vụ nhận diện khuôn mặt nội bộ chưa chạy. Hãy mở dịch vụ quét khuôn mặt rồi thử lại.");
        }
        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var detail = await ReadProviderDetailAsync(response, cancellationToken);
                if (response.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
                    throw new UseCaseException(
                        FailureKind.Validation,
                        "FACE_ENROLLMENT_IMAGE_REJECTED",
                        detail ?? "Không nhận diện được khuôn mặt trong ảnh. Hãy nhìn thẳng camera, đủ sáng và chụp lại.");

                if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                    throw new UseCaseException(
                        FailureKind.Conflict,
                        "FACE_ENROLLMENT_ALREADY_EXISTS",
                        "Dịch vụ đã có dữ liệu khuôn mặt cho tài khoản này nhưng hồ sơ chưa đồng bộ. Vui lòng liên hệ HR để kiểm tra; không đăng ký lặp nhiều lần.");

                throw new UseCaseException(
                    FailureKind.Unavailable,
                    "FACE_ENROLLMENT_PROVIDER_FAILED",
                    detail ?? "Dịch vụ nhận diện chưa thể đăng ký khuôn mặt. Vui lòng thử lại sau.");
            }

            var result = await response.Content.ReadFromJsonAsync<EnrollmentResult>(cancellationToken);
            if (result is not { Accepted: true } || string.IsNullOrWhiteSpace(result.Reference))
                throw new UseCaseException(
                    FailureKind.Validation,
                    "FACE_ENROLLMENT_REJECTED",
                    "Ảnh chưa đạt yêu cầu đăng ký. Hãy chụp lại rõ mặt và đủ sáng.");

            return new FaceEnrollmentProviderResult(
                result.Reference,
                result.ProviderVersion ?? "MachineLearning");
        }
    }

    private static async Task<string?> ReadProviderDetailAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("detail", out var detail) &&
                detail.ValueKind == JsonValueKind.String)
            {
                var message = detail.GetString()?.Trim();
                return string.IsNullOrWhiteSpace(message) ? null : message[..Math.Min(message.Length, 240)];
            }
        }
        catch (JsonException)
        {
            // Keep the stable user-facing fallback when the local provider returns malformed JSON.
        }

        return null;
    }

    private sealed record EnrollmentResult(bool Accepted, string? Reference, string? ProviderVersion);
}

public sealed class DisabledFaceEnrollmentProvider : IFaceEnrollmentProvider
{
    public bool IsSimulation => false;

    public Task<FaceEnrollmentProviderResult> EnrollAsync(
        Guid employeeId,
        string imageDataUrl,
        CancellationToken cancellationToken) =>
        throw new UseCaseException(
            FailureKind.Unavailable,
            "FACE_ENROLLMENT_DISABLED",
            "Tính năng đăng ký khuôn mặt hiện chưa được bật.");
}
