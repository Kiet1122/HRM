using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Application.Policy;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Hrm.Api.Endpoints;

public static class PolicyEndpoints
{
    public static RouteGroupBuilder MapPolicyEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/policies", (PolicyUseCases useCases, string? type, string? status, string? search) =>
                Results.Ok(new { items = useCases.List(type, status, search), hasMore = false }))
            .RequireAuthorization(CanonicalPermissions.PolicyView);

        api.MapGet("/policies/{id:guid}", (Guid id, PolicyUseCases useCases) =>
                Results.Ok(useCases.Get(id)))
            .RequireAuthorization(CanonicalPermissions.PolicyView);

        api.MapGet("/policy-templates", (PolicyUseCases useCases) =>
                Results.Ok(new { items = useCases.ListTemplates() }))
            .RequireAuthorization(CanonicalPermissions.PolicyView);

        api.MapGet("/policies/{id:guid}/history", (Guid id, PolicyUseCases useCases, Hrm.Infrastructure.Persistence.HrmDbContext db) =>
        {
            _ = useCases.Get(id);
            var versionIds = db.PolicyVersionsSet.Where(x => x.PolicyId == id).Select(x => x.Id).ToList();
            var items = db.ActivityHistorySet.AsNoTracking()
                .Where(x => (x.AggregateType == "Policy" && x.AggregateId == id)
                    || (x.AggregateType == "PolicyVersion" && versionIds.Contains(x.AggregateId)))
                .OrderByDescending(x => x.OccurredAtUtc)
                .ToList();
            return Results.Ok(new { items });
        }).RequireAuthorization(CanonicalPermissions.PolicyViewHistory);

        api.MapPost("/policies", async (JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            var validation = PolicyRequestParser.ValidateCreate(body);
            if (validation.Count > 0)
                return Results.ValidationProblem(
                    validation,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Dữ liệu tạo chính sách chưa hợp lệ.");
            var command = PolicyRequestParser.CreatePolicy(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, false);
            var result = await useCases.CreateAsync(command, envelope, ct);
            return Results.Created($"/api/hrm/v1/policies/{result.Policy.Id}", new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyCreate);

        api.MapPatch("/policies/{id:guid}/draft", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            var command = PolicyRequestParser.UpdateDraft(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.UpdateDraftAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyUpdateDraft);

        api.MapPost("/policies/{id:guid}/versions", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            var command = PolicyRequestParser.CreateVersion(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.CreateVersionAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyUpdate);

        api.MapPost("/policies/{id:guid}/submit", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "submit");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.SubmitAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicySubmit);

        api.MapPost("/policies/{id:guid}/approve", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "approve");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.ApproveAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyApprove);

        api.MapPost("/policies/{id:guid}/reject", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "reject");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.RejectAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyReject);

        api.MapPost("/policies/{id:guid}/publish", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "publish");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.PublishAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyPublish);

        api.MapPost("/policies/{id:guid}/suspend", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "suspend");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.SuspendAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicySuspend);

        api.MapPost("/policies/{id:guid}/reactivate", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "reactivate");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.ReactivateAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyReactivate);

        api.MapPost("/policies/{id:guid}/cancel", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            id = useCases.ResolveVersionId(id, "cancel");
            var command = PolicyRequestParser.Action(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var result = await useCases.CancelAsync(id, command, envelope, ct);
            return Results.Ok(new { policy = result.Policy, receipt = result.Receipt });
        }).RequireAuthorization(CanonicalPermissions.PolicyCancel);

        api.MapPost("/policies/{id:guid}/simulate", async (Guid id, JsonElement body, HttpContext http, PolicyUseCases useCases, CancellationToken ct) =>
        {
            var command = PolicyRequestParser.Simulation(body);
            var envelope = CommandEnvelopeFactory.Create(http, command, false);
            return Results.Ok(await useCases.SimulateAsync(id, command, envelope, ct));
        }).RequireAuthorization(CanonicalPermissions.PolicySimulate);

        return api;
    }
}

internal static class PolicyRequestParser
{
    public static IReadOnlyDictionary<string, string[]> ValidateCreate(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return new Dictionary<string, string[]>
            {
                ["body"] = ["Payload phải là một object JSON."]
            };

        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in new[] { "code", "name", "policyType", "templateCode", "effectiveFrom", "changeReason" })
        {
            if (!body.TryGetProperty(name, out var value)
                || value.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(value.GetString()))
                errors[name] = [$"Trường {name} là bắt buộc."];
        }
        return errors;
    }

    public static CreatePolicyCommand CreatePolicy(JsonElement body) => new()
    {
        Code = RequiredText(body, "code"),
        Name = RequiredText(body, "name"),
        PolicyType = RequiredText(body, "policyType"),
        TemplateCode = RequiredText(body, "templateCode"),
        EffectiveFrom = RequiredDate(body, "effectiveFrom"),
        EffectiveTo = OptionalDate(body, "effectiveTo"),
        LegalBasis = OptionalText(body, "legalBasis"),
        ChangeReason = RequiredText(body, "changeReason"),
        Parameters = Parameters(body),
        PayrollEffectJson = OptionalRawJson(body, "payrollEffect")
    };

    public static UpdatePolicyDraftCommand UpdateDraft(JsonElement body) => new()
    {
        Name = RequiredText(body, "name"),
        TemplateCode = RequiredText(body, "templateCode"),
        EffectiveFrom = RequiredDate(body, "effectiveFrom"),
        EffectiveTo = OptionalDate(body, "effectiveTo"),
        LegalBasis = OptionalText(body, "legalBasis"),
        ChangeReason = RequiredText(body, "changeReason"),
        Parameters = Parameters(body),
        PayrollEffectJson = OptionalRawJson(body, "payrollEffect")
    };

    public static CreatePolicyVersionCommand CreateVersion(JsonElement body) => new()
    {
        TemplateCode = RequiredText(body, "templateCode"),
        EffectiveFrom = RequiredDate(body, "effectiveFrom"),
        EffectiveTo = OptionalDate(body, "effectiveTo"),
        LegalBasis = OptionalText(body, "legalBasis"),
        ChangeReason = RequiredText(body, "changeReason"),
        Parameters = Parameters(body),
        PayrollEffectJson = OptionalRawJson(body, "payrollEffect")
    };

    public static PolicyActionCommand Action(JsonElement body) => new()
    {
        Reason = OptionalText(body, "reason")
    };

    public static PolicySimulationCommand Simulation(JsonElement body) => new()
    {
        PolicyVersionId = OptionalGuid(body, "policyVersionId"),
        BusinessDate = RequiredDate(body, "businessDate"),
        Hours = OptionalDecimal(body, "hours"),
        Quantity = OptionalDecimal(body, "quantity"),
        LateMinutes = OptionalDecimal(body, "lateMinutes"),
        EarlyMinutes = OptionalDecimal(body, "earlyMinutes"),
        DayType = OptionalText(body, "dayType")
    };

    private static IReadOnlyList<PolicyParameterRequest> Parameters(JsonElement body)
    {
        if (!body.TryGetProperty("parameters", out var value) || value.ValueKind == JsonValueKind.Null)
            return [];
        if (value.ValueKind != JsonValueKind.Array)
            throw Invalid("POLICY_PARAMETERS_INVALID", "parameters phải là mảng.");
        return value.EnumerateArray().Select(item => new PolicyParameterRequest
        {
            Code = RequiredText(item, "code"),
            ValueJson = RequiredValueJson(item, "valueJson")
        }).ToList();
    }

    private static string? OptionalRawJson(JsonElement body, string name)
    {
        if (!body.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.Object)
            throw Invalid("POLICY_PAYROLL_EFFECT_INVALID", $"Trường {name} phải là object.");
        return value.GetRawText();
    }

    private static string RequiredValueJson(JsonElement body, string name)
    {
        if (!body.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
            throw Invalid("POLICY_PARAMETER_INVALID", $"Thiếu tham số {name}.");
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText();
    }

    private static string RequiredText(JsonElement body, string name)
    {
        if (!body.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            throw Invalid("POLICY_REQUEST_INVALID", $"Thiếu trường {name}.");
        var text = value.GetString()?.Trim() ?? string.Empty;
        if (text.Length == 0)
            throw Invalid("POLICY_REQUEST_INVALID", $"Trường {name} không được để trống.");
        return text;
    }

    private static string? OptionalText(JsonElement body, string name)
    {
        if (!body.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.String)
            throw Invalid("POLICY_REQUEST_INVALID", $"Trường {name} không hợp lệ.");
        return value.GetString();
    }

    private static DateOnly RequiredDate(JsonElement body, string name)
    {
        var text = RequiredText(body, name);
        if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", out var date))
            throw Invalid("POLICY_DATE_INVALID", $"Trường {name} phải có định dạng yyyy-MM-dd.");
        return date;
    }

    private static DateOnly? OptionalDate(JsonElement body, string name)
    {
        var text = OptionalText(body, name);
        if (text is null) return null;
        if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", out var date))
            throw Invalid("POLICY_DATE_INVALID", $"Trường {name} phải có định dạng yyyy-MM-dd.");
        return date;
    }

    private static Guid? OptionalGuid(JsonElement body, string name)
    {
        var text = OptionalText(body, name);
        if (text is null) return null;
        return Guid.TryParse(text, out var value)
            ? value
            : throw Invalid("POLICY_REQUEST_INVALID", $"Trường {name} không hợp lệ.");
    }

    private static decimal? OptionalDecimal(JsonElement body, string name)
    {
        if (!body.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var result))
            throw Invalid("POLICY_REQUEST_INVALID", $"Trường {name} không hợp lệ.");
        return result;
    }

    private static UseCaseException Invalid(string code, string message) =>
        new(FailureKind.Validation, code, message);
}
