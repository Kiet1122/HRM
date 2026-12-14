using Hrm.Application.Access;
using Hrm.Application.Workflow;

namespace Hrm.Api.Endpoints;

public static class ApprovalTaskEndpoints
{
    public static void MapApprovalTaskEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/approval-tasks/inbox",(ApprovalInboxUseCases u)=>Results.Ok(u.Inbox())).RequireAuthorization(CanonicalPermissions.ApprovalViewInbox);
        api.MapGet("/approval-tasks/{id:guid}",(Guid id,ApprovalInboxUseCases u)=>Results.Ok(u.Get(id))).RequireAuthorization(CanonicalPermissions.ApprovalViewInbox);
        api.MapGet("/approval-tasks/{id:guid}/history",(Guid id,ApprovalInboxUseCases u)=>Results.Ok(u.History(id))).RequireAuthorization(CanonicalPermissions.ApprovalViewHistory);
        api.MapGet("/approval-escalations",(ApprovalInboxUseCases u)=>Results.Ok(u.Escalations())).RequireAuthorization(CanonicalPermissions.ApprovalViewEscalation);
        api.MapPost("/approval-tasks/{id:guid}/reminders",async(Guid id,HttpContext h,ApprovalInboxUseCases u,CancellationToken ct)=>Results.Ok(await u.SendReminderAsync(id,CommandEnvelopeFactory.Create(h,new { taskId=id },true),ct))).RequireAuthorization(CanonicalPermissions.ApprovalSendReminder);
        api.MapPost("/approval-tasks/reconcile",async(HttpContext h,ApprovalInboxUseCases u,CancellationToken ct)=>Results.Ok(await u.ReconcileAsync(h.Request.Headers.TryGetValue("X-Correlation-Id",out var c)?c.ToString():Guid.NewGuid().ToString(),ct))).RequireAuthorization(CanonicalPermissions.WorkflowReconcile);
    }
}
