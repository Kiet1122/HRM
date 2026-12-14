using Hrm.Domain.Access;

namespace Hrm.Application.Access;

public sealed record CurrentAccessContext(
    Guid IdentityId,
    Guid? EmployeeId,
    ActorType Actor,
    long Revision,
    Guid ScopeVersionId,
    IReadOnlySet<string> Permissions);

public interface ICurrentAccessContext
{
    CurrentAccessContext GetRequired();
}
