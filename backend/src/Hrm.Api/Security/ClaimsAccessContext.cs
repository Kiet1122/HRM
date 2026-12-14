using System.Security.Claims;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Domain.Access;

namespace Hrm.Api.Security;

public sealed class ClaimsAccessContext(
    IHttpContextAccessor accessor,
    IHrmDbContext db) : ICurrentAccessContext
{
    public CurrentAccessContext GetRequired()
    {
        var user = accessor.HttpContext?.User
            ?? throw new UnauthorizedAccessException("Không có ngữ cảnh yêu cầu.");
        if (user.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("Danh tính chưa được xác thực.");

        var identityId = RequiredGuid(user, "identity_id", ClaimTypes.NameIdentifier, "sub");
        var identity = db.Identities.SingleOrDefault(item =>
            item.Id == identityId && item.IsActive && !item.IsLocked)
            ?? throw new UnauthorizedAccessException("Danh tính không khả dụng.");
        if (identity.EmployeeId is Guid linkedEmployeeId
            && !db.Employees.Any(item => item.Id == linkedEmployeeId && item.EmploymentStatus == "Active"))
            throw new UnauthorizedAccessException("Nhân viên không còn hoạt động.");
        var assignment = db.AccessContexts.SingleOrDefault(item =>
            item.IdentityId == identityId && item.IsActive)
            ?? throw new UnauthorizedAccessException("Access Context không khả dụng.");
        var profile = db.PermissionProfiles.SingleOrDefault(item =>
            item.Id == assignment.ProfileId
            && item.Lifecycle == LifecycleStatus.Active
            && item.CompatibleActor == assignment.Actor)
            ?? throw new UnauthorizedAccessException("Permission Profile không hợp lệ.");
        var permissionIds = db.PermissionProfileEntries
            .Where(item => item.ProfileId == profile.Id)
            .Select(item => item.PermissionId);
        var permissions = db.PermissionCatalog
            .Where(item => permissionIds.Contains(item.Id)
                           && item.Lifecycle == LifecycleStatus.Active)
            .Select(item => item.CanonicalCode)
            .ToHashSet(StringComparer.Ordinal);

        return new CurrentAccessContext(
            identityId,
            identity.EmployeeId,
            assignment.Actor,
            assignment.Revision,
            assignment.ScopeVersionId,
            permissions);
    }

    private static Guid RequiredGuid(ClaimsPrincipal user, params string[] claimTypes)
    {
        foreach (var type in claimTypes)
            if (Guid.TryParse(user.FindFirstValue(type), out var value))
                return value;
        throw new UnauthorizedAccessException($"Thiếu claim bắt buộc: {claimTypes[0]}.");
    }
}
