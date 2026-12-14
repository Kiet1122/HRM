using Hrm.Application.Access;
using Hrm.Application.Payroll;

namespace Hrm.Api.Endpoints;

public static class FormulaEndpoints
{
    public static void MapFormulaEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/formula-variable-catalog", (FormulaUseCases useCases) => Results.Ok(useCases.VariableCatalogResult())).RequireAuthorization(CanonicalPermissions.FormulaView);
        api.MapGet("/payroll-components", (FormulaUseCases useCases) => Results.Ok(useCases.Components())).RequireAuthorization(CanonicalPermissions.FormulaView);
        api.MapGet("/formulas", (FormulaUseCases useCases) => Results.Ok(useCases.List())).RequireAuthorization(CanonicalPermissions.FormulaView);
        api.MapGet("/formulas/total", (FormulaUseCases useCases) => Results.Ok(useCases.TotalFormula())).RequireAuthorization(CanonicalPermissions.FormulaView);
        api.MapGet("/formulas/{id:guid}", (Guid id, FormulaUseCases useCases) => Results.Ok(useCases.Get(id))).RequireAuthorization(CanonicalPermissions.FormulaView);
        api.MapGet("/formulas/{id:guid}/versions/{versionId:guid}", (Guid id, Guid versionId, FormulaUseCases useCases) => Results.Ok(useCases.GetVersion(id, versionId))).RequireAuthorization(CanonicalPermissions.FormulaView);
        api.MapGet("/formulas/{id:guid}/history", (Guid id, FormulaUseCases useCases) => Results.Ok(useCases.History(id))).RequireAuthorization(CanonicalPermissions.FormulaViewHistory);
        api.MapGet("/formulas/{id:guid}/versions/{versionId:guid}/readiness", (Guid id, Guid versionId, FormulaUseCases useCases) => Results.Ok(useCases.Readiness(id, versionId))).RequireAuthorization(CanonicalPermissions.FormulaValidate);
        api.MapPost("/payroll-components", async (FormulaComponentCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Created("/api/hrm/v1/payroll-components", await useCases.CreateComponentAsync(command, CommandEnvelopeFactory.Create(http, command, false), ct))).RequireAuthorization(CanonicalPermissions.FormulaComponentCreate);
        api.MapPost("/formulas", async (CreateFormulaCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Created("/api/hrm/v1/formulas", await useCases.CreateAsync(command, CommandEnvelopeFactory.Create(http, command, false), ct))).RequireAuthorization(CanonicalPermissions.FormulaCreate);
        api.MapPost("/formulas/{id:guid}/versions", async (Guid id, FormulaDraftCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.CreateVersionAsync(id, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaCreateVersion);
        api.MapPatch("/formulas/{id:guid}/versions/{versionId:guid}", async (Guid id, Guid versionId, FormulaDraftCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.UpdateDraftAsync(id, versionId, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaUpdateDraft);
        api.MapPost("/formulas/{id:guid}/versions/{versionId:guid}/validate", async (Guid id, Guid versionId, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.ValidateAsync(id, versionId, CommandEnvelopeFactory.Create(http, new { id, versionId }, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaValidate);
        api.MapPost("/formulas/{id:guid}/versions/{versionId:guid}/approve", async (Guid id, Guid versionId, FormulaActionCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.ApproveAsync(id, versionId, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaApprove);
        api.MapPost("/formulas/{id:guid}/versions/{versionId:guid}/activate", async (Guid id, Guid versionId, FormulaActionCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.ActivateAsync(id, versionId, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaActivate);
        api.MapPost("/formulas/{id:guid}/versions/{versionId:guid}/inactivate", async (Guid id, Guid versionId, FormulaActionCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.InactivateAsync(id, versionId, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaInactivate);
        api.MapPost("/formulas/{id:guid}/versions/{versionId:guid}/cancel", async (Guid id, Guid versionId, FormulaActionCommand command, HttpContext http, FormulaUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.CancelAsync(id, versionId, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.FormulaCancel);
        api.MapPost("/formulas/{id:guid}/versions/{versionId:guid}/simulate", (Guid id, Guid versionId, FormulaSimulationCommand command, FormulaUseCases useCases) => Results.Ok(useCases.Simulate(id, versionId, command))).RequireAuthorization(CanonicalPermissions.FormulaSimulate);
    }
}
