using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Organization;

namespace Hrm.Application.Organization;

public sealed record CreateOrganizationNodeCommand(
    string Code,
    string Name,
    Guid? ParentId,
    short DescriptiveLevel,
    DateOnly EffectiveFrom,
    string? NodeType = null);

public sealed record UpdateOrganizationNodeCommand(
    string Name,
    Guid? ParentId,
    short DescriptiveLevel,
    DateOnly? EffectiveTo,
    string Reason,
    string? NodeType = null);

public sealed record MoveOrganizationNodeCommand(
    Guid? ParentId,
    DateOnly EffectiveFrom,
    string Reason);

public sealed record AssignDirectManagerCommand(
    Guid EmployeeId,
    Guid ManagerEmployeeId,
    DateOnly EffectiveFrom,
    long ExpectedAssignmentRevision,
    string Reason);

public sealed record AssignEmployeeOrganizationCommand(
    Guid EmployeeId,
    Guid OrganizationNodeId,
    DateOnly EffectiveFrom,
    long ExpectedAssignmentVersion,
    string Reason);

public sealed record AssignOrganizationLeaderCommand(
    Guid OrganizationNodeId,
    Guid EmployeeId,
    string LeaderRole,
    DateOnly EffectiveFrom,
    long ExpectedAssignmentVersion,
    string Reason);

public sealed record OrganizationNodeLifecycleCommand(DateOnly EffectiveDate, string Reason);

public sealed record OrganizationNodeResult(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    short DescriptiveLevel,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string NodeType,
    long Version,
    int EmployeeCount,
    string? LeaderName = null);

public sealed class OrganizationUseCases(IHrmDbContext db, MutationSupport mutations)
{
    public IReadOnlyList<OrganizationNodeResult> ListScoped(Guid scopeVersionId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var nodes = (from node in db.OrganizationNodes
                     join scopeNode in db.OrganizationScopeNodes
                         on node.Id equals scopeNode.OrganizationNodeId
                     where scopeNode.ScopeVersionId == scopeVersionId
                           && node.EffectiveFrom <= today
                           && (node.EffectiveTo == null || node.EffectiveTo >= today)
                     orderby node.Name
                     select node).ToList();
        var employeeNodeIds = db.Employees
            .Where(employee => employee.EmploymentStatus == "Active")
            .Select(employee => employee.OrganizationNodeId)
            .ToList();
        var leaders = CurrentPositionLeaders(today);
        return nodes.Select(node => ToResult(
            node,
            CountEmployees(node.Id, nodes, employeeNodeIds),
            leaders.GetValueOrDefault(node.Id))).ToList();
    }

    public OrganizationNodeResult GetScoped(Guid scopeVersionId, Guid nodeId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var nodes = (from node in db.OrganizationNodes
                     join scopeNode in db.OrganizationScopeNodes
                         on node.Id equals scopeNode.OrganizationNodeId
                     where scopeNode.ScopeVersionId == scopeVersionId
                           && node.EffectiveFrom <= today
                           && (node.EffectiveTo == null || node.EffectiveTo >= today)
                     select node).ToList();
        var selected = Guard.Available(nodes.SingleOrDefault(node => node.Id == nodeId));
        var employeeNodeIds = db.Employees.Where(employee => employee.EmploymentStatus == "Active").Select(employee => employee.OrganizationNodeId).ToList();
        return ToResult(selected, CountEmployees(selected.Id, nodes, employeeNodeIds),
            CurrentPositionLeaders(today).GetValueOrDefault(selected.Id));
    }

    public async Task<(OrganizationNodeResult Node, MutationReceipt Receipt)> CreateAsync(
        CreateOrganizationNodeCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("organization.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayNode = Guard.Available(db.OrganizationNodes.SingleOrDefault(
                node => node.Id == replayId));
            return (ToResult(replayNode), MutationSupport.ReplayReceipt(replay, replayNode.Version));
        }
        if (db.OrganizationNodes.Any(node => node.Code == command.Code.ToUpper()))
            throw new UseCaseException(
                FailureKind.Conflict, "DUPLICATE_ORGANIZATION_CODE",
                "Mã đơn vị đã tồn tại.");
        var nodeType = OrganizationNodeTypes.Normalize(
            command.NodeType ?? OrganizationNodeTypes.FromDepth(command.DescriptiveLevel));
        if (command.ParentId is Guid parentId)
        {
            var parent = Guard.Available(db.OrganizationNodes.SingleOrDefault(node => node.Id == parentId));
            if (OrganizationNodeTypes.Rank(nodeType) <= OrganizationNodeTypes.Rank(parent.NodeType))
                throw new UseCaseException(
                    FailureKind.Validation,
                    "INVALID_ORGANIZATION_TYPE_ORDER",
                    "Loại đơn vị con phải thấp hơn loại đơn vị cha.");
        }
        else if (nodeType != "Company")
            throw new UseCaseException(
                FailureKind.Validation,
                "INVALID_ROOT_ORGANIZATION_LEVEL",
                "Đơn vị gốc phải có loại Company.");
        if (command.ParentId is null && db.OrganizationNodes.Any(node => node.ParentId == null && node.EffectiveTo == null))
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_ROOT_ALREADY_EXISTS", "Hệ thống chỉ được có một Company gốc.");
        if (db.OrganizationNodes.Any(node =>
                node.ParentId == command.ParentId
                && node.EffectiveTo == null
                && node.Name == command.Name.Trim()))
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_SIBLING_NAME_DUPLICATE", "Tên đơn vị đã tồn tại trong cùng đơn vị cha.");

        var node = new OrganizationNode(
            Guid.NewGuid(), command.Code, command.Name, command.ParentId,
            command.DescriptiveLevel, command.EffectiveFrom, nodeType);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(node);
            db.Add(new OrganizationStructureAssignment(
                Guid.NewGuid(), node.Id, node.ParentId, node.EffectiveFrom,
                "Tạo đơn vị tổ chức"));
            // A newly-created node must be included in the caller's active
            // organization scope; otherwise it is persisted but invisible
            // to the organization tree query.
            db.Add(new OrganizationScopeNode(
                Guid.NewGuid(),
                mutations.Context.ScopeVersionId,
                node.Id));
            var receipt = mutations.RecordCommit(
                "organization.create",
                "CAP-REQ-002",
                nameof(OrganizationNode),
                node.Id,
                node.Version,
                "Created",
                envelope,
                ["organization-tree", "access-context-validation"]);
            await Task.CompletedTask;
            return (ToResult(node), receipt);
        }, cancellationToken);
    }

    public async Task<(OrganizationNodeResult Node, MutationReceipt Receipt)> UpdateAsync(
        Guid nodeId,
        UpdateOrganizationNodeCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("organization.update", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayNode = Guard.Available(db.OrganizationNodes.SingleOrDefault(
                node => node.Id == replayId));
            return (ToResult(replayNode), MutationSupport.ReplayReceipt(replay, replayNode.Version));
        }
        var node = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == nodeId));
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(
                FailureKind.Validation, "EXPECTED_VERSION_REQUIRED",
                "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, node.Version);
        if (command.ParentId != node.ParentId)
            throw new UseCaseException(FailureKind.Validation, "ORGANIZATION_MOVE_REQUIRED", "Thay đổi đơn vị cha phải thực hiện bằng thao tác di chuyển.");
        EnsureNoOrganizationCycle(nodeId, node.ParentId);
        if (command.EffectiveTo is not null)
        {
            if (db.OrganizationNodes.Any(item => item.ParentId == nodeId && item.EffectiveTo == null))
                throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_HAS_CHILDREN", "Không thể xóa đơn vị vẫn còn đơn vị con.");
            if (db.Employees.Any(item => item.OrganizationNodeId == nodeId && item.EmploymentStatus == "Active"))
                throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_HAS_EMPLOYEES", "Không thể xóa đơn vị vẫn còn nhân viên đang làm việc.");
        }
        var nodeType = OrganizationNodeTypes.Normalize(
            command.NodeType ?? node.NodeType);
        if (command.ParentId is Guid parentId)
        {
            var parent = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == parentId));
            if (OrganizationNodeTypes.Rank(nodeType) <= OrganizationNodeTypes.Rank(parent.NodeType))
                throw new UseCaseException(FailureKind.Validation, "INVALID_ORGANIZATION_TYPE_ORDER", "Loại đơn vị con phải thấp hơn loại đơn vị cha.");
        }
        else if (nodeType != "Company")
            throw new UseCaseException(FailureKind.Validation, "INVALID_ROOT_ORGANIZATION_LEVEL", "Đơn vị gốc phải có loại Company.");
        if (db.OrganizationNodes.Any(item =>
                item.Id != nodeId
                && item.ParentId == command.ParentId
                && item.EffectiveTo == null
                && item.Name == command.Name.Trim()))
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_SIBLING_NAME_DUPLICATE", "Tên đơn vị đã tồn tại trong cùng đơn vị cha.");
        node.Update(command.Name, command.ParentId, command.DescriptiveLevel, command.EffectiveTo, nodeType);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "organization.update",
                "CAP-REQ-002",
                nameof(OrganizationNode),
                node.Id,
                node.Version,
                "Updated",
                envelope,
                ["organization-tree", "scope-validation", "access-context-validation"],
                command.Reason);
            await Task.CompletedTask;
            return (ToResult(node), receipt);
        }, cancellationToken);
    }

    public async Task<(OrganizationNodeResult Node, MutationReceipt Receipt)> MoveAsync(
        Guid nodeId,
        MoveOrganizationNodeCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var node = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == nodeId));
        if (envelope.ExpectedVersion is not long expectedVersion)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expectedVersion, node.Version);
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new UseCaseException(FailureKind.Validation, "REASON_REQUIRED", "Phải có lý do di chuyển đơn vị.");
        if (command.EffectiveFrom < node.EffectiveFrom)
            throw new UseCaseException(FailureKind.Validation, "INVALID_EFFECTIVE_DATE", "Ngày di chuyển không được trước ngày hiệu lực của đơn vị.");

        EnsureNoOrganizationCycle(nodeId, command.ParentId);
        if (command.ParentId is Guid parentId)
        {
            var parent = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == parentId));
            if (parent.EffectiveFrom > command.EffectiveFrom || parent.EffectiveTo < command.EffectiveFrom)
                throw new UseCaseException(FailureKind.Conflict, "PARENT_NOT_ACTIVE", "Đơn vị cha phải đang hiệu lực tại ngày di chuyển.");
            if (OrganizationNodeTypes.Rank(node.NodeType) <= OrganizationNodeTypes.Rank(parent.NodeType))
                throw new UseCaseException(FailureKind.Validation, "INVALID_ORGANIZATION_TYPE_ORDER", "Loại đơn vị con phải thấp hơn loại đơn vị cha.");
            if (db.OrganizationNodes.Any(item => item.Id != nodeId && item.ParentId == parentId && item.Name == node.Name && item.EffectiveTo == null))
                throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_SIBLING_NAME_DUPLICATE", "Tên đơn vị đã tồn tại trong cùng đơn vị cha.");
        }
        else if (node.NodeType != "Company")
            throw new UseCaseException(FailureKind.Validation, "INVALID_ROOT_ORGANIZATION_LEVEL", "Đơn vị gốc phải có loại Company.");

        var current = db.OrganizationStructureAssignments
            .Where(item => item.OrganizationNodeId == nodeId && item.EffectiveTo == null)
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();
        if (current is not null && command.EffectiveFrom <= current.EffectiveFrom)
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_STRUCTURE_OVERLAP", "Lịch sử di chuyển bị chồng thời gian.");

        node.Update(node.Name, command.ParentId, node.DescriptiveLevel, node.EffectiveTo, node.NodeType);
        var assignment = new OrganizationStructureAssignment(
            Guid.NewGuid(), nodeId, command.ParentId, command.EffectiveFrom, command.Reason);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            current?.Close(command.EffectiveFrom.AddDays(-1));
            db.Add(assignment);
            var receipt = mutations.RecordCommit(
                "organization.move", "CAP-REQ-002", nameof(OrganizationNode), node.Id,
                node.Version, "Moved", envelope,
                ["organization-tree", "scope-validation", "access-context-validation"], command.Reason);
            await Task.CompletedTask;
            return (ToResult(node), receipt);
        }, cancellationToken);
    }

    public async Task<(DirectManagerAssignment Assignment, MutationReceipt Receipt)> AssignManagerAsync(
        AssignDirectManagerCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("organization.assign-manager", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayAssignment = Guard.Available(db.ManagerAssignments.SingleOrDefault(
                item => item.Id == replayId));
            return (
                replayAssignment,
                MutationSupport.ReplayReceipt(replay, replayAssignment.Revision));
        }
        var employee = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == command.EmployeeId));
        var manager = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == command.ManagerEmployeeId));
        if (employee.EmploymentStatus != "Active" || manager.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Nhân viên và quản lý phải đang Active.");
        if (command.EffectiveFrom < employee.EmploymentStartDate)
            throw new UseCaseException(FailureKind.Validation, "INVALID_EFFECTIVE_DATE", "Ngày phân công không được trước ngày bắt đầu làm việc.");
        var current = db.ManagerAssignments.SingleOrDefault(item =>
            item.EmployeeId == command.EmployeeId && item.IsCurrent);
        Guard.ExpectedVersion(command.ExpectedAssignmentRevision, current?.Revision ?? 0);
        if (current is not null && command.EffectiveFrom <= current.EffectiveFrom)
            throw new UseCaseException(FailureKind.Conflict, "MANAGER_ASSIGNMENT_OVERLAP", "Phân công quản lý bị chồng thời gian.");
        EnsureNoManagerCycle(command.EmployeeId, command.ManagerEmployeeId);

        var assignment = new DirectManagerAssignment(
            Guid.NewGuid(),
            command.EmployeeId,
            command.ManagerEmployeeId,
            command.EffectiveFrom,
            command.ExpectedAssignmentRevision + 1,
            command.Reason);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            current?.Close(command.EffectiveFrom.AddDays(-1));
            db.Add(assignment);
            var receipt = mutations.RecordCommit(
                "organization.assign-manager",
                "CAP-REQ-002",
                nameof(DirectManagerAssignment),
                assignment.Id,
                assignment.Revision,
                "Assigned",
                envelope,
                ["manager-scope", "approval-queues", "access-context-validation"],
                command.Reason);
            await Task.CompletedTask;
            return (assignment, receipt);
        }, cancellationToken);
    }

    public Task<(OrganizationNodeResult Node, MutationReceipt Receipt)> InactivateAsync(
        Guid nodeId,
        OrganizationNodeLifecycleCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(nodeId, command, envelope, false, cancellationToken);

    public Task<(OrganizationNodeResult Node, MutationReceipt Receipt)> ReactivateAsync(
        Guid nodeId,
        OrganizationNodeLifecycleCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(nodeId, command, envelope, true, cancellationToken);

    private async Task<(OrganizationNodeResult Node, MutationReceipt Receipt)> ChangeStatusAsync(
        Guid nodeId,
        OrganizationNodeLifecycleCommand command,
        CommandEnvelope envelope,
        bool activate,
        CancellationToken cancellationToken)
    {
        var node = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == nodeId));
        if (envelope.ExpectedVersion is not long expectedVersion)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expectedVersion, node.Version);
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new UseCaseException(FailureKind.Validation, "REASON_REQUIRED", "Phải có lý do thay đổi trạng thái đơn vị.");

        if (!activate)
        {
            if (db.OrganizationNodes.Any(item => item.ParentId == nodeId && item.EffectiveTo == null))
                throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_HAS_ACTIVE_CHILDREN", "Không thể ngừng đơn vị còn đơn vị con Active.");
            if (db.OrganizationAssignments.Any(item => item.OrganizationNodeId == nodeId && item.EffectiveTo == null)
                || db.Employees.Any(item => item.OrganizationNodeId == nodeId && item.EmploymentStatus == "Active"))
                throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_HAS_ACTIVE_EMPLOYEES", "Không thể ngừng đơn vị còn nhân viên Active.");
            node.Update(node.Name, node.ParentId, node.DescriptiveLevel, command.EffectiveDate, node.NodeType);
        }
        else
        {
            if (node.ParentId is Guid parentId)
            {
                var parent = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == parentId));
                if (parent.EffectiveTo is not null)
                    throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_NOT_ACTIVE", "Đơn vị cha phải đang Active.");
            }
            node.Update(node.Name, node.ParentId, node.DescriptiveLevel, null, node.NodeType);
        }

        var operation = activate ? "organization.reactivate" : "organization.inactivate";
        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                operation, "CAP-REQ-002", nameof(OrganizationNode),
                node.Id, node.Version, activate ? "Reactivated" : "Inactivated", envelope,
                ["organization-tree", "access-context-validation"], command.Reason);
            await Task.CompletedTask;
            return (ToResult(node), receipt);
        }, cancellationToken);
    }

    public async Task<(EmployeeOrganizationAssignment Assignment, MutationReceipt Receipt)> AssignEmployeeAsync(
        AssignEmployeeOrganizationCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("organization.assign-employee", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayAssignment = Guard.Available(db.OrganizationAssignments.SingleOrDefault(item => item.Id == replayId));
            return (replayAssignment, MutationSupport.ReplayReceipt(replay, replayAssignment.Version));
        }

        var employee = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == command.EmployeeId));
        var node = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == command.OrganizationNodeId));
        if (employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Nhân viên phải đang Active.");
        if (node.EffectiveTo is not null)
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_NOT_ACTIVE", "Đơn vị đã ngừng hoạt động.");
        var current = db.OrganizationAssignments
            .Where(item => item.EmployeeId == command.EmployeeId && item.EffectiveTo == null)
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();
        Guard.ExpectedVersion(command.ExpectedAssignmentVersion, current?.Version ?? 0);
        if (current is not null && command.EffectiveFrom <= current.EffectiveFrom)
             throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_ASSIGNMENT_OVERLAP", "Phân công đơn vị bị chồng thời gian.");

        var assignment = new EmployeeOrganizationAssignment(
            Guid.NewGuid(), command.EmployeeId, command.OrganizationNodeId,
            command.EffectiveFrom, command.Reason);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            current?.Close(command.EffectiveFrom.AddDays(-1));
            employee.ApplyOrganizationProjection(command.OrganizationNodeId);
            db.Add(assignment);
            var receipt = mutations.RecordCommit(
                "organization.assign-employee", "CAP-REQ-002", nameof(EmployeeOrganizationAssignment),
                assignment.Id, assignment.Version, "Assigned", envelope,
                [$"employee:{command.EmployeeId}", "organization-tree"], command.Reason);
            await Task.CompletedTask;
            return (assignment, receipt);
        }, cancellationToken);
    }

    public async Task<(OrganizationLeaderAssignment Assignment, MutationReceipt Receipt)> AssignLeaderAsync(
        AssignOrganizationLeaderCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("organization.assign-leader", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayAssignment = Guard.Available(db.LeaderAssignments.SingleOrDefault(item => item.Id == replayId));
            return (replayAssignment, MutationSupport.ReplayReceipt(replay, replayAssignment.Version));
        }

        var node = Guard.Available(db.OrganizationNodes.SingleOrDefault(item => item.Id == command.OrganizationNodeId));
        var employee = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == command.EmployeeId));
        if (node.EffectiveTo is not null)
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_NOT_ACTIVE", "Đơn vị đã ngừng hoạt động.");
        if (employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Người được phân công phải đang Active.");
        if (command.LeaderRole is not ("Leader" or "Deputy"))
            throw new UseCaseException(FailureKind.Validation, "INVALID_LEADER_ROLE", "Vai trò chỉ gồm Leader hoặc Deputy.");
        var current = db.LeaderAssignments
            .Where(item => item.OrganizationNodeId == command.OrganizationNodeId
                && item.LeaderRole == command.LeaderRole
                && item.EffectiveTo == null)
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();
        Guard.ExpectedVersion(command.ExpectedAssignmentVersion, current?.Version ?? 0);
        if (current is not null && command.EffectiveFrom <= current.EffectiveFrom)
            throw new UseCaseException(FailureKind.Conflict, "LEADER_ASSIGNMENT_CONFLICT", "Phân công trưởng/phó bị chồng thời gian.");

        var assignment = new OrganizationLeaderAssignment(
            Guid.NewGuid(), command.OrganizationNodeId, command.EmployeeId,
            command.LeaderRole, command.EffectiveFrom, command.Reason);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            current?.Close(command.EffectiveFrom.AddDays(-1));
            db.Add(assignment);
            var receipt = mutations.RecordCommit(
                "organization.assign-leader", "CAP-REQ-002", nameof(OrganizationLeaderAssignment),
                assignment.Id, assignment.Version, "Assigned", envelope,
                ["organization-tree"], command.Reason);
            await Task.CompletedTask;
            return (assignment, receipt);
        }, cancellationToken);
    }

    private void EnsureNoOrganizationCycle(Guid nodeId, Guid? proposedParentId)
    {
        var cursor = proposedParentId;
        var visited = new HashSet<Guid>();
        while (cursor is Guid current)
        {
            if (current == nodeId || !visited.Add(current))
                throw new UseCaseException(
                    FailureKind.Validation, "ORGANIZATION_CYCLE",
                    "Thay đổi sẽ tạo vòng lặp trong cây tổ chức.");
            cursor = db.OrganizationStructureAssignments
                .Where(item => item.OrganizationNodeId == current && item.EffectiveTo == null)
                .OrderByDescending(item => item.EffectiveFrom)
                .Select(item => item.ParentId)
                .SingleOrDefault()
                ?? db.OrganizationNodes
                    .Where(node => node.Id == current)
                    .Select(node => node.ParentId)
                    .SingleOrDefault();
        }
    }

    private void EnsureNoManagerCycle(Guid employeeId, Guid managerEmployeeId)
    {
        var cursor = managerEmployeeId;
        var visited = new HashSet<Guid>();
        while (visited.Add(cursor))
        {
            if (cursor == employeeId)
                throw new UseCaseException(
                    FailureKind.Validation, "MANAGER_CYCLE",
                    "Thay đổi sẽ tạo vòng lặp quản lý.");
            var parent = db.ManagerAssignments
                .Where(item => item.EmployeeId == cursor && item.IsCurrent)
                .Select(item => (Guid?)item.ManagerEmployeeId)
                .SingleOrDefault();
            if (parent is null)
                return;
            cursor = parent.Value;
        }
        throw new UseCaseException(
            FailureKind.Validation, "MANAGER_CYCLE",
            "Quan hệ quản lý hiện tại không hợp lệ.");
    }

    private IReadOnlyDictionary<Guid, string> CurrentPositionLeaders(DateOnly today)
    {
        var candidates = (from organization in db.OrganizationAssignments
                          join employee in db.Employees on organization.EmployeeId equals employee.Id
                          join positionAssignment in db.PositionAssignments on employee.Id equals positionAssignment.EmployeeId
                          join position in db.JobPositions on positionAssignment.JobPositionId equals position.Id
                          where employee.EmploymentStatus == "Active"
                                && organization.EffectiveFrom <= today
                                && (organization.EffectiveTo == null || organization.EffectiveTo >= today)
                                && positionAssignment.EffectiveFrom <= today
                                && (positionAssignment.EffectiveTo == null || positionAssignment.EffectiveTo >= today)
                                && position.IsActive
                          select new
                          {
                              organization.OrganizationNodeId,
                              employee.DisplayName,
                              PositionName = position.Name
                          }).ToList();

        return candidates
            .Where(candidate => IsLeadershipPosition(candidate.PositionName))
            .GroupBy(candidate => candidate.OrganizationNodeId)
            .ToDictionary(
                group => group.Key,
                group => string.Join(" · ", group
                    .Select(candidate => $"{candidate.DisplayName} · {candidate.PositionName}")
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)));
    }

    private static bool IsLeadershipPosition(string positionName) =>
        !positionName.Contains("Phó", StringComparison.OrdinalIgnoreCase)
        && (positionName.Contains("Trưởng", StringComparison.OrdinalIgnoreCase)
            || positionName.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase)
            || positionName.Contains("Quản đốc", StringComparison.OrdinalIgnoreCase));

    private static OrganizationNodeResult ToResult(OrganizationNode node, int employeeCount = 0, string? leaderName = null) =>
        new(
            node.Id, node.Code, node.Name, node.ParentId, node.DescriptiveLevel,
            node.EffectiveFrom, node.EffectiveTo, node.NodeType, node.Version, employeeCount, leaderName);

    private static int CountEmployees(Guid rootId, IReadOnlyList<OrganizationNode> nodes, IReadOnlyList<Guid> employeeNodeIds)
    {
        var parentByNode = nodes.ToDictionary(node => node.Id, node => node.ParentId);
        return employeeNodeIds.Count(employeeNodeId =>
        {
            var current = employeeNodeId;
            var visited = new HashSet<Guid>();
            while (visited.Add(current))
            {
                if (current == rootId) return true;
                if (!parentByNode.TryGetValue(current, out var parent) || parent is null) break;
                current = parent.Value;
            }
            return false;
        });
    }
}
