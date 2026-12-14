using Hrm.Application.Access;
using Hrm.Application.Payroll;

namespace Hrm.Api.Endpoints;

public static class CompensationEndpoints
{
    public static void MapCompensationEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/compensation/me",(CompensationUseCases useCases)=>Results.Ok(useCases.Own())).RequireAuthorization(CanonicalPermissions.CompensationViewSelf);
        api.MapGet("/compensation/profiles",(CompensationUseCases useCases)=>Results.Ok(useCases.List())).RequireAuthorization(CanonicalPermissions.CompensationView);
        api.MapGet("/compensation/profiles/{employeeId:guid}",(Guid employeeId,CompensationUseCases useCases)=>Results.Ok(useCases.Get(employeeId))).RequireAuthorization(CanonicalPermissions.CompensationView);
        api.MapGet("/compensation/profiles/{employeeId:guid}/history",(Guid employeeId,CompensationUseCases useCases)=>Results.Ok(useCases.History(employeeId))).RequireAuthorization(CanonicalPermissions.CompensationViewHistory);
        api.MapGet("/compensation/profiles/{employeeId:guid}/resolve",(Guid employeeId,DateOnly date,CompensationUseCases useCases)=>Results.Ok(useCases.Resolve(employeeId,date))).RequireAuthorization(CanonicalPermissions.CompensationResolve);
        api.MapPost("/compensation/profiles/{employeeId:guid}/versions",async(Guid employeeId,CompensationDraftCommand command,HttpContext http,CompensationUseCases useCases,CancellationToken ct)=>Results.Created("/api/hrm/v1/compensation/profiles",await useCases.CreateAsync(employeeId,command,CommandEnvelopeFactory.Create(http,command,false),ct))).RequireAuthorization(CanonicalPermissions.CompensationCreate);
        api.MapPost("/compensation/profiles/{employeeId:guid}/versions/{versionId:guid}/validate",async(Guid employeeId,Guid versionId,HttpContext http,CompensationUseCases useCases,CancellationToken ct)=>Results.Ok(await useCases.ValidateAsync(employeeId,versionId,CommandEnvelopeFactory.Create(http,new{employeeId,versionId},true),ct))).RequireAuthorization(CanonicalPermissions.CompensationValidate);
        api.MapPost("/compensation/profiles/{employeeId:guid}/versions/{versionId:guid}/activate",async(Guid employeeId,Guid versionId,CompensationActionCommand command,HttpContext http,CompensationUseCases useCases,CancellationToken ct)=>Results.Ok(await useCases.ActivateAsync(employeeId,versionId,command,CommandEnvelopeFactory.Create(http,command,true),ct))).RequireAuthorization(CanonicalPermissions.CompensationActivate);
        api.MapPost("/compensation/profiles/{employeeId:guid}/versions/{versionId:guid}/cancel",async(Guid employeeId,Guid versionId,CompensationActionCommand command,HttpContext http,CompensationUseCases useCases,CancellationToken ct)=>Results.Ok(await useCases.CancelAsync(employeeId,versionId,command,CommandEnvelopeFactory.Create(http,command,true),ct))).RequireAuthorization(CanonicalPermissions.CompensationCancel);
    }
}
