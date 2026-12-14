using Hrm.Application.Access;
using Hrm.Application.Payroll;

namespace Hrm.Api.Endpoints;

public static class PayrollEndpoints
{
    public static void MapPayrollEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/payroll/periods", (PayrollUseCases useCases) => Results.Ok(useCases.List())).RequireAuthorization(CanonicalPermissions.PayrollView);
        api.MapGet("/payroll/periods/{id:guid}", (Guid id, PayrollUseCases useCases) => Results.Ok(useCases.Get(id))).RequireAuthorization(CanonicalPermissions.PayrollView);
        api.MapGet("/payroll/periods/{id:guid}/employees", (Guid id, PayrollUseCases useCases) => Results.Ok(useCases.Employees(id))).RequireAuthorization(CanonicalPermissions.PayrollView);
        api.MapGet("/payroll/periods/{id:guid}/employees/{employeeId:guid}", (Guid id, Guid employeeId, PayrollUseCases useCases) => Results.Ok(useCases.EmployeeDetail(id, employeeId))).RequireAuthorization(CanonicalPermissions.PayrollView);
        api.MapPost("/payroll/periods/{id:guid}/employees/{employeeId:guid}/export", async (Guid id, Guid employeeId, PayrollExportCommand command, PayrollUseCases useCases, CancellationToken ct) =>
        {
            var file = await useCases.ExportEmployeeAsync(id, employeeId, command, ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization(CanonicalPermissions.PayrollExport);
        api.MapGet("/payroll/periods/{id:guid}/issues", (Guid id, PayrollUseCases useCases) => Results.Ok(useCases.Issues(id))).RequireAuthorization(CanonicalPermissions.PayrollView);
        api.MapGet("/payroll/periods/{id:guid}/history", (Guid id, PayrollUseCases useCases) => Results.Ok(useCases.History(id))).RequireAuthorization(CanonicalPermissions.PayrollViewHistory);
        api.MapPost("/payroll/periods/{id:guid}/export", async (Guid id, PayrollExportCommand command, PayrollUseCases useCases, CancellationToken ct) =>
        {
            var file = await useCases.ExportAsync(id, command, ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization(CanonicalPermissions.PayrollExport);
        api.MapPost("/payroll/periods", async (OpenPayrollPeriodCommand command, HttpContext http, PayrollUseCases useCases, CancellationToken ct) => Results.Created("/api/hrm/v1/payroll/periods", await useCases.OpenAsync(command, CommandEnvelopeFactory.Create(http, command, false), ct))).RequireAuthorization(CanonicalPermissions.PayrollOpen);
        api.MapPost("/payroll/periods/{id:guid}/synchronize", async (Guid id, HttpContext http, PayrollUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.SynchronizeAsync(id, CommandEnvelopeFactory.Create(http, new { id }, true), ct))).RequireAuthorization(CanonicalPermissions.PayrollSynchronize);
        api.MapPost("/payroll/periods/{id:guid}/calculate", async (Guid id, HttpContext http, PayrollUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.CalculateAsync(id, CommandEnvelopeFactory.Create(http, new { id }, true), ct))).RequireAuthorization(CanonicalPermissions.PayrollCalculate);
        api.MapPost("/payroll/periods/{id:guid}/start-review", async (Guid id, HttpContext http, PayrollUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.StartReviewAsync(id, CommandEnvelopeFactory.Create(http, new { id }, true), ct))).RequireAuthorization(CanonicalPermissions.PayrollReview);
        api.MapPost("/payroll/periods/{id:guid}/finalize", async (Guid id, PayrollActionCommand command, HttpContext http, PayrollUseCases useCases, CancellationToken ct) => Results.Ok(await useCases.FinalizeAsync(id, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.PayrollFinalize);
        api.MapPost("/payroll/periods/{id:guid}/reopen", async (Guid id, PayrollActionCommand command, HttpContext http, PayrollUseCases useCases, CancellationToken ct) => Results.Created("/api/hrm/v1/payroll/periods", await useCases.ReopenAsync(id, command, CommandEnvelopeFactory.Create(http, command, true), ct))).RequireAuthorization(CanonicalPermissions.PayrollReopen);
    }
}
