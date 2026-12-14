using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Application.Attendance;
using Microsoft.Extensions.Configuration;

namespace Hrm.Infrastructure.Attendance;

public sealed class MachineLearningFaceVerificationProvider(
    HttpClient http,
    IConfiguration configuration)
    : IFaceVerificationProvider
{
    public async Task<FaceVerificationResult>
        VerifyAsync(
            Guid employeeId,
            string enrollmentReference,
            IReadOnlyList<string> probeFrames,
            CancellationToken cancellationToken)
    {
        var endpoint = configuration["FaceVerification:MachineLearningEndpoint"]
            ?? throw new InvalidOperationException(
                "FaceVerification:MachineLearningEndpoint is required.");
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(
                endpoint,
                new { employeeId, enrollmentReference, imageDataUrls = probeFrames },
                cancellationToken);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new Hrm.Application.Common.UseCaseException(
                Hrm.Application.Common.FailureKind.Unavailable,
                "FACE_VERIFICATION_PROVIDER_TIMEOUT",
                "Dịch vụ nhận diện khuôn mặt phản hồi quá lâu. Hãy thử lại sau.");
        }
        catch (HttpRequestException)
        {
            throw new Hrm.Application.Common.UseCaseException(
                Hrm.Application.Common.FailureKind.Unavailable,
                "FACE_VERIFICATION_PROVIDER_UNAVAILABLE",
                "Dịch vụ nhận diện khuôn mặt nội bộ chưa chạy. Hãy mở dịch vụ quét khuôn mặt rồi thử lại.");
        }
        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var isBadScan = response.StatusCode is System.Net.HttpStatusCode.UnprocessableEntity;
                var isOldReference = response.StatusCode is System.Net.HttpStatusCode.Conflict;
                var isSimulatedReference = enrollmentReference.StartsWith("dev-face:", StringComparison.Ordinal);
                var providerDetail = await ReadProviderDetailAsync(response, cancellationToken);
                throw new Hrm.Application.Common.UseCaseException(
                    isBadScan || isOldReference
                        ? Hrm.Application.Common.FailureKind.Conflict
                        : Hrm.Application.Common.FailureKind.Unavailable,
                    isOldReference ? "FACE_REFERENCE_NOT_FOUND" : "FACE_VERIFICATION_PROVIDER_FAILED",
                    isOldReference
                        ? isSimulatedReference
                            ? "Đăng ký hiện tại chỉ là mô phỏng. Vào Không gian cá nhân > Hồ sơ cá nhân, chọn ‘Chuyển sang nhận diện thật’ và đăng ký bằng camera một lần."
                            : "Đăng ký hiện tại chưa có embedding trong dịch vụ nhận diện. HR cần kiểm tra trạng thái trước khi bạn chấm công bằng khuôn mặt."
                        : isBadScan
                            ? providerDetail ?? "Không quét được khuôn mặt rõ ràng. Hãy giữ một khuôn mặt trong khung hình, đủ sáng và thử lại."
                            : "Dịch vụ nhận diện khuôn mặt chưa sẵn sàng. Hãy thử lại sau.");
            }
            MlFaceResult? result;
            try
            {
                result = await response.Content.ReadFromJsonAsync<MlFaceResult>(cancellationToken);
            }
            catch (JsonException)
            {
                throw new Hrm.Application.Common.UseCaseException(
                    Hrm.Application.Common.FailureKind.Unavailable,
                    "FACE_VERIFICATION_PROVIDER_INVALID_RESPONSE",
                    "Dịch vụ nhận diện khuôn mặt trả về dữ liệu không hợp lệ. Hãy thử lại sau.");
            }

            if (result is null)
                throw new Hrm.Application.Common.UseCaseException(
                    Hrm.Application.Common.FailureKind.Unavailable,
                    "FACE_VERIFICATION_PROVIDER_INVALID_RESPONSE",
                    "Dịch vụ nhận diện khuôn mặt chưa trả về kết quả. Hãy thử lại sau.");

            return new FaceVerificationResult(
                result.Matched,
                result.LivenessPassed,
                result.Reference,
                "MachineLearning",
                result.MatchScore,
                result.LivenessScore,
                result.DecisionThreshold,
                result.ProviderVersion);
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
            if (document.RootElement.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String)
            {
                var message = detail.GetString()?.Trim();
                return string.IsNullOrWhiteSpace(message)
                    ? null
                    : message[..Math.Min(message.Length, 240)];
            }
        }
        catch (JsonException)
        {
            // Keep the stable UI message when the local provider returns malformed JSON.
        }

        return null;
    }

    private sealed record MlFaceResult(
        bool Matched,
        bool LivenessPassed,
        string? Reference,
        decimal? MatchScore,
        decimal? LivenessScore,
        decimal? DecisionThreshold,
        string? ProviderVersion);
}
