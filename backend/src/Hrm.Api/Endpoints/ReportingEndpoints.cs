using Hrm.Application.Access;
using Hrm.Application.Reporting;

namespace Hrm.Api.Endpoints;

public static class ReportingEndpoints
{
    public static void MapReportingEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/dashboards/me",(DashboardUseCases u)=>Results.Ok(u.Self())).RequireAuthorization(CanonicalPermissions.DashboardViewSelf);
        api.MapGet("/dashboards/manager",(DashboardUseCases u)=>Results.Ok(u.Manager())).RequireAuthorization(CanonicalPermissions.DashboardViewScope);
        api.MapGet("/dashboards/hr",(DashboardUseCases u)=>Results.Ok(u.Hr())).RequireAuthorization(CanonicalPermissions.DashboardViewScope);
        api.MapGet("/dashboards/director",(DashboardUseCases u)=>Results.Ok(u.Director())).RequireAuthorization(CanonicalPermissions.DashboardViewCompany);
        api.MapGet("/dashboards/admin",(DashboardUseCases u)=>Results.Ok(u.Admin())).RequireAuthorization(CanonicalPermissions.DashboardViewTechnical);
        api.MapGet("/metrics/{code}",(string code,DashboardUseCases u)=>Results.Ok(u.MetricByCode(code))).RequireAuthorization();
        api.MapGet("/reports",(DashboardUseCases u)=>Results.Ok(u.Reports())).RequireAuthorization(CanonicalPermissions.ReportRun);
        api.MapPost("/report-runs", async (RunReportCommand command, ReportUseCases useCases, CancellationToken cancellationToken) => Results.Ok(await useCases.RunAsync(command, cancellationToken))).RequireAuthorization(CanonicalPermissions.ReportRun);
        api.MapGet("/report-runs/{id:guid}", (Guid id, ReportUseCases useCases) => Results.Ok(useCases.Get(id))).RequireAuthorization(CanonicalPermissions.ReportRun);
        api.MapPost("/report-runs/{id:guid}/exports", async (Guid id, CreateReportExportCommand command, ReportUseCases useCases, CancellationToken cancellationToken) => Results.Ok(await useCases.ExportAsync(id, command, cancellationToken))).RequireAuthorization(CanonicalPermissions.ReportRun);
        api.MapGet("/report-exports/{id:guid}/download", async (Guid id, ReportUseCases useCases, CancellationToken cancellationToken) =>
        {
            var file = await useCases.DownloadAsync(id, cancellationToken);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequireAuthorization(CanonicalPermissions.ReportRun);
    }
}
