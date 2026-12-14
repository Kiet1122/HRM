using Hrm.Domain.Common;

namespace Hrm.Domain.Employees;

public sealed class EmployeePositionAssignment : VersionedEntity
{
    private EmployeePositionAssignment() { }

    public EmployeePositionAssignment(
        Guid id,
        Guid employeeId,
        Guid jobPositionId,
        DateOnly effectiveFrom,
        string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do phân công chức vụ.");

        Id = id;
        EmployeeId = employeeId;
        JobPositionId = jobPositionId;
        EffectiveFrom = effectiveFrom;
        ChangeReason = reason.Trim();
    }

    public Guid EmployeeId { get; private set; }
    public Guid JobPositionId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public string ChangeReason { get; private set; } = string.Empty;

    public void Close(DateOnly effectiveTo)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainRuleException("INVALID_EFFECTIVE_DATE", "Ngày kết thúc phân công không hợp lệ.");
        EffectiveTo = effectiveTo;
        Touch();
    }
}
