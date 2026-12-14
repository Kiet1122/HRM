using Hrm.Domain.Common;

namespace Hrm.Domain.Employees;

public sealed class JobPositionHistory : Entity
{
    private JobPositionHistory() { }

    public JobPositionHistory(
        Guid id, Guid jobPositionId, long version, string transition,
        string code, string name, string? description, bool isActive,
        string? reason, DateTimeOffset changedAtUtc, string changedBy)
    {
        Id = id;
        JobPositionId = jobPositionId;
        Version = version;
        Transition = transition;
        Code = code;
        Name = name;
        Description = description;
        IsActive = isActive;
        Reason = reason;
        ChangedAtUtc = changedAtUtc;
        ChangedBy = changedBy;
    }

    public Guid JobPositionId { get; private set; }
    public long Version { get; private set; }
    public string Transition { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
    public string ChangedBy { get; private set; } = string.Empty;
}
