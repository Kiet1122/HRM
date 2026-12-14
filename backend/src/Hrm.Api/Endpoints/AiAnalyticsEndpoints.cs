using Hrm.Application.Access;
using Hrm.Application.Analytics;

namespace Hrm.Api.Endpoints;

public static class AiAnalyticsEndpoints
{
    public static void MapAiAnalyticsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/ai/use-cases",(AiAnalyticsUseCases u)=>Results.Ok(u.Catalog())).RequireAuthorization(CanonicalPermissions.AiCatalogView);
        api.MapPost("/ai/analysis-runs",async(StartAiAnalysisCommand c,AiAnalyticsUseCases u,CancellationToken ct)=>Results.Ok(await u.RunAsync(c,ct))).RequireAuthorization(CanonicalPermissions.AiAnalysisRun);
        api.MapGet("/ai/analysis-runs/{id:guid}",(Guid id,AiAnalyticsUseCases u)=>Results.Ok(u.Run(id))).RequireAuthorization(CanonicalPermissions.AiInsightViewScope);
        api.MapGet("/ai/insights",(string? reviewStatus,AiAnalyticsUseCases u)=>Results.Ok(u.Insights(reviewStatus))).RequireAuthorization(CanonicalPermissions.AiInsightViewScope);
        api.MapPost("/ai/insights/{id:guid}/reviews",async(Guid id,ReviewAiInsightCommand c,HttpContext context,AiAnalyticsUseCases u,CancellationToken ct)=>{var envelope=CommandEnvelopeFactory.Create(context,c,true);return Results.Ok(await u.ReviewAsync(id,envelope.ExpectedVersion!.Value,c,ct));}).RequireAuthorization(CanonicalPermissions.AiInsightReview);
        api.MapPost("/ai/assistant/messages",async(AiAssistantCommand c,AiAnalyticsUseCases u,CancellationToken ct)=>Results.Ok(await u.AssistantAsync(c,ct))).RequireAuthorization(CanonicalPermissions.AiAssistantUse);
        api.MapGet("/ai/model-versions",(AiAnalyticsUseCases u)=>Results.Ok(u.Models())).RequireAuthorization(CanonicalPermissions.AiModelManage);
        api.MapPost("/ai/model-versions/{id:guid}/activate",async(Guid id,HttpContext context,AiAnalyticsUseCases u,CancellationToken ct)=>{var envelope=CommandEnvelopeFactory.Create(context,new { reason="activate"},true);return Results.Ok(await u.ActivateModelAsync(id,envelope.ExpectedVersion!.Value,ct));}).RequireAuthorization(CanonicalPermissions.AiModelManage);
        api.MapPost("/ai/use-cases/{id:guid}/suspend",async(Guid id,AiKillSwitchCommand c,HttpContext context,AiAnalyticsUseCases u,CancellationToken ct)=>{var envelope=CommandEnvelopeFactory.Create(context,c,true);return Results.Ok(await u.SuspendUseCaseAsync(id,envelope.ExpectedVersion!.Value,c,ct));}).RequireAuthorization(CanonicalPermissions.AiModelManage);
        api.MapGet("/ai/audit",(AiAnalyticsUseCases u)=>Results.Ok(u.AuditLog())).RequireAuthorization(CanonicalPermissions.AiAuditView);
    }
}
