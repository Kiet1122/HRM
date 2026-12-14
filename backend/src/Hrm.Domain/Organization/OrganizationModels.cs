using Hrm.Domain.Common;

namespace Hrm.Domain.Organization;

public sealed class OrganizationNode : VersionedEntity
{
    private OrganizationNode() { }

    public OrganizationNode(
        Guid id, string code, string name, Guid? parentId, short descriptiveLevel,
        DateOnly effectiveFrom, string? nodeType = null)
    {
        if (id == parentId)
            throw new DomainRuleException("SELF_PARENT", "Nút tổ chức không thể là cha của chính nó.");
        Id = id;
        Code = Required(code, nameof(code), 40).ToUpperInvariant();
        Name = Required(name, nameof(name), 160);
        ParentId = parentId;
        DescriptiveLevel = descriptiveLevel;
        NodeType = OrganizationNodeTypes.Normalize(nodeType ?? OrganizationNodeTypes.FromDepth(descriptiveLevel));
        EffectiveFrom = effectiveFrom;
        CreatedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        CreatedBy = UpdatedBy = "system";
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid? ParentId { get; private set; }
    public short DescriptiveLevel { get; private set; }
    public string NodeType { get; private set; } = string.Empty;
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = "system";
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = "system";

    public void Update(
        string name, Guid? parentId, short descriptiveLevel,
        DateOnly? effectiveTo, string? nodeType = null)
    {
        if (parentId == Id)
            throw new DomainRuleException("SELF_PARENT", "Nút tổ chức không thể là cha của chính nó.");
        if (effectiveTo is not null && effectiveTo < EffectiveFrom)
            throw new DomainRuleException("INVALID_EFFECTIVE_DATE", "Ngày kết thúc không hợp lệ.");
        Name = Required(name, nameof(name), 160);
        ParentId = parentId;
        DescriptiveLevel = descriptiveLevel;
        NodeType = OrganizationNodeTypes.Normalize(nodeType ?? NodeType);
        EffectiveTo = effectiveTo;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Length > max
            ? throw new DomainRuleException("INVALID_FIELD", $"{field} không hợp lệ.")
            : value.Trim();
}

public static class OrganizationNodeTypes
{
    public static readonly string[] Ordered = ["Company", "Division", "Department", "Team", "Group"];

    public static string Normalize(string value) =>
        Ordered.FirstOrDefault(item => item.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new DomainRuleException("INVALID_ORGANIZATION_TYPE", "Loại đơn vị không hợp lệ.");

    public static string FromDepth(short depth) =>
        depth switch
        {
            0 => "Company",
            1 => "Division",
            2 => "Department",
            3 => "Team",
            _ => "Group"
        };

    public static int Rank(string value) =>
        Array.IndexOf(Ordered, Normalize(value));
}

public sealed class OrganizationStructureAssignment : VersionedEntity
{
    private OrganizationStructureAssignment() { }

    public OrganizationStructureAssignment(
        Guid id, Guid organizationNodeId, Guid? parentId,
        DateOnly effectiveFrom, string reason)
    {
        if (parentId == organizationNodeId)
            throw new DomainRuleException("SELF_PARENT", "Đơn vị không thể là cha của chính nó.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do thay đổi cấu trúc tổ chức.");
        Id = id;
        OrganizationNodeId = organizationNodeId;
        ParentId = parentId;
        EffectiveFrom = effectiveFrom;
        ChangeReason = reason.Trim();
    }

    public Guid OrganizationNodeId { get; private set; }
    public Guid? ParentId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public string ChangeReason { get; private set; } = string.Empty;

    public void Close(DateOnly effectiveTo)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainRuleException("INVALID_EFFECTIVE_DATE", "Ngày kết thúc cấu trúc không hợp lệ.");
        EffectiveTo = effectiveTo;
        Touch();
    }
}

public sealed class EmployeeOrganizationAssignment : VersionedEntity
{
    private EmployeeOrganizationAssignment() { }

    public EmployeeOrganizationAssignment(
        Guid id, Guid employeeId, Guid organizationNodeId,
        DateOnly effectiveFrom, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do phân công đơn vị.");
        Id = id;
        EmployeeId = employeeId;
        OrganizationNodeId = organizationNodeId;
        EffectiveFrom = effectiveFrom;
        ChangeReason = reason.Trim();
    }

    public Guid EmployeeId { get; private set; }
    public Guid OrganizationNodeId { get; private set; }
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

public sealed class OrganizationLeaderAssignment : VersionedEntity
{
    private OrganizationLeaderAssignment() { }

    public OrganizationLeaderAssignment(
        Guid id, Guid organizationNodeId, Guid employeeId, string leaderRole,
        DateOnly effectiveFrom, string reason)
    {
        if (leaderRole is not ("Leader" or "Deputy"))
            throw new DomainRuleException("INVALID_LEADER_ROLE", "Vai trò chỉ gồm Leader hoặc Deputy.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do phân công trưởng/phó đơn vị.");
        Id = id;
        OrganizationNodeId = organizationNodeId;
        EmployeeId = employeeId;
        LeaderRole = leaderRole;
        EffectiveFrom = effectiveFrom;
        ChangeReason = reason.Trim();
    }

    public Guid OrganizationNodeId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string LeaderRole { get; private set; } = string.Empty;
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

public sealed class OrganizationScopeVersion : Entity
{
    private OrganizationScopeVersion() { }

    public OrganizationScopeVersion(
        Guid id, string code, long revision, DateOnly effectiveFrom)
    {
        Id = id;
        Code = code;
        Revision = revision;
        EffectiveFrom = effectiveFrom;
        Lifecycle = Access.LifecycleStatus.Active;
    }
    public string Code { get; private set; } = string.Empty;
    public long Revision { get; private set; }
    public Access.LifecycleStatus Lifecycle { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public ICollection<OrganizationScopeNode> Nodes { get; private set; } = [];

    public bool IsActive => Lifecycle == Access.LifecycleStatus.Active;
}

public sealed class OrganizationScopeNode : Entity
{
    private OrganizationScopeNode() { }

    public OrganizationScopeNode(
        Guid id, Guid scopeVersionId, Guid organizationNodeId)
    {
        Id = id;
        ScopeVersionId = scopeVersionId;
        OrganizationNodeId = organizationNodeId;
    }
    public Guid ScopeVersionId { get; private set; }
    public Guid OrganizationNodeId { get; private set; }
    public string InclusionType { get; private set; } = "Explicit";
}

public sealed class DirectManagerAssignment : Entity
{
    private DirectManagerAssignment() { }

    public DirectManagerAssignment(
        Guid id, Guid employeeId, Guid managerEmployeeId, DateOnly effectiveFrom,
        long revision, string reason)
    {
        if (employeeId == managerEmployeeId)
            throw new DomainRuleException("SELF_MANAGEMENT", "Không được tự quản lý chính mình.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do thay đổi.");
        Id = id;
        EmployeeId = employeeId;
        ManagerEmployeeId = managerEmployeeId;
        EffectiveFrom = effectiveFrom;
        Revision = revision;
        ChangeReason = reason.Trim();
        IsCurrent = true;
    }

    public Guid EmployeeId { get; private set; }
    public Guid ManagerEmployeeId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public bool IsCurrent { get; private set; }
    public long Revision { get; private set; }
    public string ChangeReason { get; private set; } = string.Empty;

    public void Close(DateOnly effectiveTo)
    {
        if (!IsCurrent)
            return;
        if (effectiveTo < EffectiveFrom)
            throw new DomainRuleException("INVALID_EFFECTIVE_DATE", "Ngày kết thúc không hợp lệ.");
        EffectiveTo = effectiveTo;
        IsCurrent = false;
    }
}
