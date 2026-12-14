using System.Text.Json;
using Hrm.Application.Access;
using Hrm.Domain.Approvals;
using Hrm.Domain.History;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Api.Endpoints;

public static class HrApprovalEndpoints
{
    public sealed record CreateRequest(HrApprovalCategory Category, string EmployeeName, string Title, JsonElement Data);
    public static void MapHrApprovalEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/approvals", async (HrmDbContext db, HrApprovalCategory? category, HrApprovalStatus? status, CancellationToken ct) => { var q=db.HrApprovalRequests.AsNoTracking(); if(category is not null) q=q.Where(x=>x.Category==category); if(status is not null) q=q.Where(x=>x.Status==status); return Results.Ok(new { items=await q.OrderByDescending(x=>x.CreatedAtUtc).ToListAsync(ct) }); });
        api.MapPost("/approvals", async (CreateRequest input, ICurrentAccessContext current, HrmDbContext db, HttpContext http, CancellationToken ct) => { var ctx=current.GetRequired(); var item=new HrApprovalRequest(Guid.NewGuid(),input.Category,ctx.EmployeeId??ctx.IdentityId,input.EmployeeName,input.Title,input.Data.GetRawText(),DateTimeOffset.UtcNow); db.HrApprovalRequests.Add(item); AddLog(db,ctx,http,item.Id,"SUBMITTED"); await db.SaveChangesAsync(ct); return Results.Created($"/api/hrm/v1/approvals/{item.Id}",item); });
        api.MapPost("/approvals/{id:guid}/{action}", async (Guid id, string action, ICurrentAccessContext current, HrmDbContext db, HttpContext http, CancellationToken ct) => { var item=await db.HrApprovalRequests.FindAsync([id],ct); if(item is null)return Results.NotFound(); if(item.Status is HrApprovalStatus.Approved or HrApprovalStatus.Rejected)return Results.Conflict(new {code="APPROVAL_ALREADY_DECIDED"}); var normalized=action.ToLowerInvariant(); if(normalized=="approve")item.Approve(); else if(normalized=="reject")item.Reject(); else if(normalized is "request-information" or "request_info")item.RequestInformation(); else return Results.BadRequest(new {code="INVALID_ACTION"}); var ctx=current.GetRequired(); AddLog(db,ctx,http,id,normalized.ToUpperInvariant()); await db.SaveChangesAsync(ct); return Results.Ok(item); });
        api.MapGet("/approvals/{id:guid}/history", async (Guid id, HrmDbContext db, CancellationToken ct) => Results.Ok(await db.ActivityHistorySet.AsNoTracking().Where(x=>x.AggregateType=="HrApprovalRequest"&&x.AggregateId==id).OrderByDescending(x=>x.OccurredAtUtc).ToListAsync(ct)));
    }
    private static void AddLog(HrmDbContext db, CurrentAccessContext ctx, HttpContext http, Guid id, string action) => db.ActivityHistorySet.Add(new ActivityHistoryEntry(Guid.NewGuid(),Guid.NewGuid(),http.Request.Headers.TryGetValue("X-Correlation-Id",out var c)?c.ToString():Guid.NewGuid().ToString(),ctx.Revision,ctx.Actor,"hr.approval","HrApprovalRequest",id,action,null,DateTimeOffset.UtcNow));
}
