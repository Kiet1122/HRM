using Hrm.Application.Access;
using Hrm.Application.Workflow;

namespace Hrm.Api.Endpoints;

public static class WorkflowEndpoints
{
    public static void MapWorkflowEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/workflow-definitions",(WorkflowUseCases u)=>Results.Ok(u.List())).RequireAuthorization(CanonicalPermissions.WorkflowView);
        api.MapGet("/workflow-definitions/{id:guid}",(Guid id,WorkflowUseCases u)=>Results.Ok(u.Get(id))).RequireAuthorization(CanonicalPermissions.WorkflowView);
        api.MapGet("/workflow-definitions/{id:guid}/history",(Guid id,WorkflowUseCases u)=>Results.Ok(u.History(id))).RequireAuthorization(CanonicalPermissions.WorkflowViewHistory);
        api.MapGet("/workflow-instances",(
            string? sourceType, string? runtimeStatus, int? pageSize,
            WorkflowUseCases u)=>Results.Ok(u.Instances(sourceType, runtimeStatus, pageSize ?? 200)))
            .RequireAuthorization(CanonicalPermissions.WorkflowViewInstances);
        api.MapGet("/workflow-instances/{id:guid}",(Guid id,WorkflowUseCases u)=>Results.Ok(u.Instance(id))).RequireAuthorization(CanonicalPermissions.WorkflowViewInstances);
        api.MapGet("/workflow/audit",(WorkflowUseCases u)=>Results.Ok(u.Audit())).RequireAuthorization(CanonicalPermissions.WorkflowViewAudit);
        api.MapPost("/workflow-definitions",async(WorkflowDraftCommand c,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Created("/api/hrm/v1/workflow-definitions",await u.CreateAsync(c,CommandEnvelopeFactory.Create(h,c,false),ct))).RequireAuthorization(CanonicalPermissions.WorkflowCreate);
        api.MapPost("/workflow-definitions/{id:guid}/versions",async(Guid id,WorkflowDraftCommand c,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Created($"/api/hrm/v1/workflow-definitions/{id}",await u.CreateVersionAsync(id,c,CommandEnvelopeFactory.Create(h,c,true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowCreateVersion);
        api.MapPatch("/workflow-versions/{id:guid}",async(Guid id,WorkflowUpdateCommand c,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Ok(await u.UpdateAsync(id,c,CommandEnvelopeFactory.Create(h,c,true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowUpdateDraft);
        api.MapPost("/workflow-versions/{id:guid}/validate",async(Guid id,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Ok(await u.ValidateAsync(id,CommandEnvelopeFactory.Create(h,new{id},true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowValidate);
        api.MapPost("/workflow-versions/{id:guid}/simulate",(Guid id,WorkflowSimulationCommand c,WorkflowUseCases u)=>Results.Ok(u.Simulate(id,c))).RequireAuthorization(CanonicalPermissions.WorkflowSimulate);
        api.MapPost("/workflow-versions/{id:guid}/approve",async(Guid id,WorkflowActionCommand c,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Ok(await u.ApproveAsync(id,c,CommandEnvelopeFactory.Create(h,c,true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowApprove);
        api.MapPost("/workflow-versions/{id:guid}/activate",async(Guid id,WorkflowActionCommand c,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Ok(await u.ActivateAsync(id,c,CommandEnvelopeFactory.Create(h,c,true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowActivate);
        api.MapPost("/workflow-versions/{id:guid}/inactivate",async(Guid id,WorkflowActionCommand c,HttpContext h,WorkflowUseCases u,CancellationToken ct)=>Results.Ok(await u.InactivateAsync(id,c,CommandEnvelopeFactory.Create(h,c,true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowInactivate);
        api.MapPost("/workflow-instances/{id:guid}/reconcile",async(Guid id,HttpContext h,ApprovalInboxUseCases u,CancellationToken ct)=>Results.Ok(await u.ReconcileInstanceAsync(id,CommandEnvelopeFactory.Create(h,new{id},true),ct))).RequireAuthorization(CanonicalPermissions.WorkflowReconcile);
    }
}
