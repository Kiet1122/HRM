using Hrm.Application.Access;
using Microsoft.AspNetCore.Authorization;

namespace Hrm.Api.Security;

public sealed record CanonicalPermissionRequirement(string Permission)
    : IAuthorizationRequirement;

public sealed class CanonicalPermissionHandler(
    ICurrentAccessContext currentAccessContext)
    : AuthorizationHandler<CanonicalPermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CanonicalPermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return Task.CompletedTask;
        try
        {
            var current = currentAccessContext.GetRequired();
            if (current.Permissions.Contains(requirement.Permission))
                context.Succeed(requirement);
        }
        catch (UnauthorizedAccessException)
        {
            // Fail closed. The endpoint returns the standard authorization result.
        }
        return Task.CompletedTask;
    }
}
