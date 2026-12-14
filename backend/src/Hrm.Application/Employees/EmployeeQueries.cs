using Hrm.Application.Abstractions;

namespace Hrm.Application.Employees;

public sealed record EmployeeDirectoryItem(
    Guid Id, string EmployeeNumber, string DisplayName, string JobTitle, Guid? JobPositionId, string EmploymentType,
    DateOnly? DateOfBirth, string? Gender, string? Ethnicity, string? ProfileImageUrl, string OrganizationName,
    string OrganizationLevel, string EmploymentStatus, Guid OrganizationNodeId, long Version);

public sealed class EmployeeQueries(IHrmDbContext db)
{
    public IQueryable<EmployeeDirectoryItem> ScopedDirectory(IReadOnlySet<Guid> permittedNodeIds) =>
        from employee in db.Employees
        join node in db.OrganizationNodes on employee.OrganizationNodeId equals node.Id
        where permittedNodeIds.Contains(employee.OrganizationNodeId)
        orderby employee.DisplayName
        select new EmployeeDirectoryItem(
                employee.Id,
                employee.EmployeeNumber,
                employee.DisplayName,
                (from assignment in db.PositionAssignments
                 join position in db.JobPositions on assignment.JobPositionId equals position.Id
                 where assignment.EmployeeId == employee.Id && assignment.EffectiveTo == null
                 orderby assignment.EffectiveFrom descending
                 select position.Name).FirstOrDefault() ?? string.Empty,
                (from assignment in db.PositionAssignments
                 where assignment.EmployeeId == employee.Id && assignment.EffectiveTo == null
                 orderby assignment.EffectiveFrom descending
                 select (Guid?)assignment.JobPositionId).FirstOrDefault(),
                employee.EmploymentType,
                employee.DateOfBirth,
                employee.Gender,
                employee.Ethnicity,
                employee.ProfileImageUrl,
                node.Name,
                node.DescriptiveLevel == 0 ? "Công ty" : node.DescriptiveLevel == 1 ? "Khối" : node.DescriptiveLevel == 2 ? "Phòng ban" : node.DescriptiveLevel == 3 ? "Tổ" : "Nhóm",
                employee.EmploymentStatus,
                employee.OrganizationNodeId,
                employee.Version);
}
