using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.History;
using Hrm.Domain.Leave;
using Hrm.Domain.Organization;
using Hrm.Domain.Policy;
using Hrm.Domain.Workflow;
using Hrm.Application.Workflow;

namespace Hrm.Application.Leave;

public sealed record SubmitLeaveCommand(
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal Quantity,
    string? Reason);

public sealed record LeaveDecisionCommand(
    LeaveDecisionAction Action,
    string? Comment);

public sealed record LeaveDecisionResult(
    LeaveDecisionStage Stage,
    LeaveDecisionAction Action,
    string? Comment,
    DateTimeOffset DecidedAt);

public sealed record LeaveRequestResult(
    Guid Id,
    Guid EmployeeId,
    Guid AppliedLeavePolicyVersionId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal Quantity,
    string? Reason,
    LeaveRequestStatus Status,
    long Version,
    IReadOnlyList<LeaveDecisionResult> Decisions);

public sealed record LeaveBalanceResult(
    Guid Id,
    Guid EmployeeId,
    string LeaveType,
    decimal AvailableQuantity,
    long Version);

public sealed class LeaveUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations,
    ApprovalTaskProjector approvalTasks)
{
    private static readonly HashSet<string> SpecialLeaveTypes =
        ["Sick", "Maternity", "WorkInjury"];
    private static readonly HashSet<string> SupportedLeaveTypes =
        ["Annual", "Marriage", "ChildMarriage", "Bereavement", "Sick", "Maternity", "WorkInjury", "Unpaid"];

    public IReadOnlyList<LeaveRequestResult> ListOwn(int take)
    {
        var employeeId = RequireEmployee();
        return db.LeaveRequests
            .Where(request => request.EmployeeId == employeeId)
            .OrderByDescending(request => request.SubmittedAtUtc)
            .Take(Math.Clamp(take, 1, 100))
            .AsEnumerable()
            .Select(request => ToResult(request, includeReason: true))
            .ToList();
    }

    public LeaveRequestResult GetOwn(Guid requestId)
    {
        var employeeId = RequireEmployee();
        var request = Guard.Available(db.LeaveRequests.SingleOrDefault(
            item => item.Id == requestId && item.EmployeeId == employeeId));
        return ToResult(request, includeReason: true);
    }

    public IReadOnlyList<LeaveRequestResult> ListScoped(
        LeaveRequestStatus? status, int take)
    {
        var context = current.GetRequired();
        var query =
            from request in db.LeaveRequests
            join employee in db.Employees on request.EmployeeId equals employee.Id
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where scopeNode.ScopeVersionId == context.ScopeVersionId
                  && (status == null || request.Status == status)
            orderby request.SubmittedAtUtc
            select request;
        // Lý do riêng tư chỉ dành cho nhân viên sở hữu đơn và HR.
        // Quản lý chỉ nhận thông tin vận hành cần thiết theo phạm vi trực tiếp.
        var includeReason = context.Actor == ActorType.HR;
        return query.Take(Math.Clamp(take, 1, 100))
            .AsEnumerable()
            .Select(request => ToResult(request, includeReason))
            .ToList();
    }

    public LeaveRequestResult GetScoped(Guid requestId)
    {
        var request = ScopedRequest(requestId);
        var includeReason = current.GetRequired().Actor == ActorType.HR;
        return ToResult(request, includeReason);
    }

    public IReadOnlyList<LeaveBalanceResult> ListBalances(int take)
    {
        var context = current.GetRequired();
        return (
            from balance in db.LeaveBalances
            join employee in db.Employees on balance.EmployeeId equals employee.Id
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where scopeNode.ScopeVersionId == context.ScopeVersionId
            orderby employee.DisplayName, balance.LeaveType
            select new LeaveBalanceResult(
                balance.Id,
                balance.EmployeeId,
                balance.LeaveType,
                balance.AvailableQuantity,
                balance.Version))
            .Take(Math.Clamp(take, 1, 100))
            .ToList();
    }

    public IReadOnlyList<LeaveBalanceResult> ListOwnBalances()
    {
        var employeeId = RequireEmployee();
        return db.LeaveBalances
            .Where(balance => balance.EmployeeId == employeeId)
            .OrderBy(balance => balance.LeaveType)
            .Select(balance => new LeaveBalanceResult(
                balance.Id,
                balance.EmployeeId,
                balance.LeaveType,
                balance.AvailableQuantity,
                balance.Version))
            .ToList();
    }

    public async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> SubmitAsync(
        SubmitLeaveCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("leave.submit", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayRequest = OwnRequest(replayId);
            return Replay(replayRequest, replay, true);
        }
        var employeeId = RequireEmployee();
        var context = current.GetRequired();
        ValidateLeaveCommand(command);
        EnsureSufficientBalance(employeeId, command.LeaveType, command.Quantity);
        var policy = SelectPolicy(
            context.ScopeVersionId, command.LeaveType, command.StartDate, command.Quantity);
        var workflow = SelectWorkflow(context.ScopeVersionId, command.StartDate);
        var manager = ResolveManager(employeeId, command.StartDate);
        var request = new LeaveRequest(
            Guid.NewGuid(),
            employeeId,
            command.LeaveType,
            command.StartDate,
            command.EndDate,
            command.Quantity,
            command.Reason,
            policy.Id,
            workflow.Id,
            manager.Id,
            DateTimeOffset.UtcNow);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(request);
            approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,"ManagerReview",ApprovalTaskStatus.Open,request.EmployeeId,manager.ManagerEmployeeId,CanonicalPermissions.LeaveApproveManager,envelope.CorrelationId);
            var receipt = mutations.RecordCommit(
                "leave.submit",
                "CAP-REQ-004",
                nameof(LeaveRequest),
                request.Id,
                request.Version,
                "Submitted",
                envelope,
                [$"leave-request:{request.Id}", "manager-leave-queue", "leave-self"]);
            await Task.CompletedTask;
            return (ToResult(request, true), receipt);
        }, cancellationToken);
    }

    public async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> EditReturnedAsync(
        Guid requestId,
        SubmitLeaveCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("leave.edit-returned", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return Replay(OwnRequest(replayId), replay, true);
        var request = OwnRequest(requestId);
        RequireExpectedVersion(envelope, request.Version);
        var context = current.GetRequired();
        ValidateLeaveCommand(command);
        EnsureSufficientBalance(
            request.EmployeeId, command.LeaveType, command.Quantity);
        var policy = SelectPolicy(
            context.ScopeVersionId, command.LeaveType, command.StartDate, command.Quantity);
        var workflow = SelectWorkflow(context.ScopeVersionId, command.StartDate);
        var manager = ResolveManager(request.EmployeeId, command.StartDate);
        request.EditReturned(
            command.LeaveType,
            command.StartDate,
            command.EndDate,
            command.Quantity,
            command.Reason,
            policy.Id,
            workflow.Id,
            manager.Id,
            DateTimeOffset.UtcNow);

        return await PersistRequestAsync(
            request,
            "leave.edit-returned",
            "Resubmitted",
            ["leave-self", "manager-leave-queue"],
            envelope,
            cancellationToken);
    }

    public async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> CancelAsync(
        Guid requestId,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("leave.cancel-pending", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return Replay(OwnRequest(replayId), replay, true);
        var request = OwnRequest(requestId);
        RequireExpectedVersion(envelope, request.Version);
        request.CancelPending();
        return await PersistRequestAsync(
            request,
            "leave.cancel-pending",
            "Cancelled",
            ["leave-self", "manager-leave-queue"],
            envelope,
            cancellationToken);
    }

    public async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> ManagerDecideAsync(
        Guid requestId,
        LeaveDecisionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("leave.manager-decision", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return Replay(ScopedRequest(replayId), replay, false);
        var request = ScopedRequest(requestId);
        RequireExpectedVersion(envelope, request.Version);
        var managerEmployeeId = RequireEmployee();
        var assignment = Guard.Available(db.ManagerAssignments.SingleOrDefault(item =>
            item.Id == request.ResolvedManagerAssignmentId
            && item.IsCurrent
            && item.ManagerEmployeeId == managerEmployeeId
            && item.EmployeeId == request.EmployeeId));
        if (managerEmployeeId == request.EmployeeId)
            throw new UseCaseException(
                FailureKind.Conflict, "SELF_APPROVAL_FORBIDDEN",
                "Không được tự phê duyệt yêu cầu của chính mình.");
        ValidateDecisionComment(command);
        request.ApplyManagerDecision(command.Action);
        return await PersistDecisionAsync(
            request,
            LeaveDecisionStage.Manager,
            command,
            assignment,
            "leave.manager-decision",
            cancellationToken,
            envelope);
    }

    public async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> HrDecideAsync(
        Guid requestId,
        LeaveDecisionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("leave.hr-decision", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return Replay(ScopedRequest(replayId), replay, true);
        var request = ScopedRequest(requestId);
        RequireExpectedVersion(envelope, request.Version);
        ValidateDecisionComment(command);
        if (!db.LeaveDecisions.Any(decision =>
                decision.LeaveRequestId == request.Id
                && decision.Stage == LeaveDecisionStage.Manager
                && decision.Action == LeaveDecisionAction.Approve))
            throw new UseCaseException(
                FailureKind.Conflict, "MANAGER_APPROVAL_REQUIRED",
                "Phải có quyết định duyệt của Direct Manager trước.");
        var balance = command.Action == LeaveDecisionAction.Approve
            ? Guard.Available(db.LeaveBalances.SingleOrDefault(item =>
                item.EmployeeId == request.EmployeeId
                && item.LeaveType == request.LeaveType))
            : null;
        if (balance is not null
            && db.LeaveBalanceLedger.Any(item =>
                item.LeaveRequestId == request.Id && item.EffectType == "Deduction"))
            throw new UseCaseException(
                FailureKind.Conflict, "BALANCE_EFFECT_EXISTS",
                "Yêu cầu đã có hiệu ứng số dư.");
        request.ApplyHrDecision(command.Action);
        var historyId = Guid.NewGuid();
        var decision = new LeaveDecision(
            Guid.NewGuid(),
            request.Id,
            LeaveDecisionStage.HR,
            command.Action,
            current.GetRequired().Revision,
            null,
            command.Comment,
            DateTimeOffset.UtcNow,
            historyId);
        if (balance is not null)
            balance.Deduct(request.Quantity);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(decision);
            var manager=db.ManagerAssignments.Single(x=>x.Id==request.ResolvedManagerAssignmentId);
            if(command.Action==LeaveDecisionAction.RequestInformation)approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,"ManagerReview",ApprovalTaskStatus.WaitingForRequester,request.EmployeeId,manager.ManagerEmployeeId,CanonicalPermissions.LeaveApproveManager,envelope.CorrelationId);
            else approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,null,ApprovalTaskStatus.Completed,request.EmployeeId,null,string.Empty,envelope.CorrelationId);
            if (balance is not null)
                db.Add(new LeaveBalanceLedger(
                    Guid.NewGuid(),
                    balance.Id,
                    request.Id,
                    decision.Id,
                    request.Quantity,
                    "Deduction",
                    DateTimeOffset.UtcNow));
            var receipt = mutations.RecordCommit(
                "leave.hr-decision",
                "CAP-REQ-004",
                nameof(LeaveRequest),
                request.Id,
                request.Version,
                $"HR:{command.Action}",
                envelope,
                [$"leave-request:{request.Id}", "leave-self", "hr-leave-queue",
                    $"leave-balance:{request.EmployeeId}", "attendance-readiness"],
                command.Comment,
                historyId);
            await Task.CompletedTask;
            return (ToResult(request, true), receipt);
        }, cancellationToken);
    }

    private async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> PersistDecisionAsync(
        LeaveRequest request,
        LeaveDecisionStage stage,
        LeaveDecisionCommand command,
        DirectManagerAssignment assignment,
        string operation,
        CancellationToken cancellationToken,
        CommandEnvelope envelope)
    {
        var historyId = Guid.NewGuid();
        var decision = new LeaveDecision(
            Guid.NewGuid(),
            request.Id,
            stage,
            command.Action,
            current.GetRequired().Revision,
            assignment.Id,
            command.Comment,
            DateTimeOffset.UtcNow,
            historyId);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(decision);
            if(command.Action==LeaveDecisionAction.Approve)approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,"HRFinalReview",ApprovalTaskStatus.Open,request.EmployeeId,null,CanonicalPermissions.LeaveApproveHr,envelope.CorrelationId);
            else if(command.Action==LeaveDecisionAction.RequestInformation)approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,"ManagerReview",ApprovalTaskStatus.WaitingForRequester,request.EmployeeId,assignment.ManagerEmployeeId,CanonicalPermissions.LeaveApproveManager,envelope.CorrelationId);
            else approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,null,ApprovalTaskStatus.Completed,request.EmployeeId,null,string.Empty,envelope.CorrelationId);
            var receipt = mutations.RecordCommit(
                operation,
                "CAP-REQ-004",
                nameof(LeaveRequest),
                request.Id,
                request.Version,
                $"Manager:{command.Action}",
                envelope,
                [$"leave-request:{request.Id}", "leave-self", "manager-leave-queue",
                    "hr-leave-queue"],
                command.Comment,
                historyId);
            await Task.CompletedTask;
            return (ToResult(request, false), receipt);
        }, cancellationToken);
    }

    private static void ValidateDecisionComment(LeaveDecisionCommand command)
    {
        if (command.Action is LeaveDecisionAction.Reject or LeaveDecisionAction.RequestInformation
            && string.IsNullOrWhiteSpace(command.Comment))
            throw new UseCaseException(
                FailureKind.Validation,
                "DECISION_REASON_REQUIRED",
                "Vui lòng nhập lý do khi từ chối hoặc yêu cầu bổ sung.");
    }

    private async Task<(LeaveRequestResult Request, MutationReceipt Receipt)> PersistRequestAsync(
        LeaveRequest request,
        string operation,
        string transition,
        IReadOnlyList<string> affected,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        await db.ExecuteInTransactionAsync(async token =>
        {
            var manager=db.ManagerAssignments.SingleOrDefault(x=>x.Id==request.ResolvedManagerAssignmentId);
            if(operation=="leave.cancel-pending")approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,null,ApprovalTaskStatus.Cancelled,request.EmployeeId,null,string.Empty,envelope.CorrelationId);
            else if(operation=="leave.edit-returned")approvalTasks.Project("Leave",request.Id,request.Version,request.AppliedWorkflowVersionId,"ManagerReview",ApprovalTaskStatus.Open,request.EmployeeId,manager?.ManagerEmployeeId,CanonicalPermissions.LeaveApproveManager,envelope.CorrelationId);
            var receipt = mutations.RecordCommit(
                operation,
                "CAP-REQ-004",
                nameof(LeaveRequest),
                request.Id,
                request.Version,
                transition,
                envelope,
                affected);
            await Task.CompletedTask;
            return (ToResult(request, true), receipt);
        }, cancellationToken);

    private LeaveRequest OwnRequest(Guid requestId)
    {
        var employeeId = RequireEmployee();
        return Guard.Available(db.LeaveRequests.SingleOrDefault(item =>
            item.Id == requestId && item.EmployeeId == employeeId));
    }

    private LeaveRequest ScopedRequest(Guid requestId)
    {
        var context = current.GetRequired();
        return Guard.Available((
            from request in db.LeaveRequests
            join employee in db.Employees on request.EmployeeId equals employee.Id
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where request.Id == requestId
                  && scopeNode.ScopeVersionId == context.ScopeVersionId
            select request).SingleOrDefault());
    }

    private LeavePolicyVersion SelectPolicy(
        Guid scopeVersionId, string leaveType, DateOnly startDate, decimal quantity)
    {
        var genericPolicies = (
            from version in db.PolicyVersions
            join policy in db.Policies on version.PolicyId equals policy.Id
            where policy.PolicyType == PolicyTypes.Leave
                  && version.LifecycleStatus == PolicyLifecycle.Active
                  && version.EffectiveFrom <= startDate
                  && (version.EffectiveTo == null || version.EffectiveTo >= startDate)
            orderby version.EffectiveFrom descending
            select version).ToList();
        var generic = genericPolicies
            .Where(version => GenericPolicyMatchesLeaveType(version, leaveType))
            .ToList();
        if (generic.Count == 1)
        {
            var selected = generic[0];
            var maximum = GenericMaximumForLeaveType(selected, leaveType) ?? 365m;
            if (!SpecialLeaveTypes.Contains(leaveType) && quantity > maximum)
                throw new UseCaseException(FailureKind.Validation, "LEAVE_QUANTITY_EXCEEDS_POLICY", "Số ngày nghỉ vượt giới hạn policy.");
            return new LeavePolicyVersion(selected.Id, scopeVersionId, leaveType, selected.EffectiveFrom, selected.EffectiveTo, maximum);
        }
        if (generic.Count != 1)
            throw new UseCaseException(
                FailureKind.Conflict, "LEAVE_POLICY_SELECTION_FAILED",
                "Không xác định được đúng một Leave Policy áp dụng.");
        var selectedPolicy = generic[0];
        var maximumQuantity = GenericMaximumForLeaveType(selectedPolicy, leaveType) ?? 365m;
        if (!SpecialLeaveTypes.Contains(leaveType) && quantity > maximumQuantity)
            throw new UseCaseException(
                FailureKind.Validation, "LEAVE_QUANTITY_EXCEEDS_POLICY",
                "Số ngày nghỉ vượt giới hạn policy.");
        return new LeavePolicyVersion(
            selectedPolicy.Id,
            scopeVersionId,
            leaveType,
            selectedPolicy.EffectiveFrom,
            selectedPolicy.EffectiveTo,
            maximumQuantity);
    }

    private bool GenericPolicyMatchesLeaveType(PolicyVersion version, string leaveType)
    {
        var codes = db.PolicyParameters.Where(item => item.PolicyVersionId == version.Id).Select(item => item.ParameterCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return leaveType switch
        {
            "Annual" => version.TemplateCode == "LEAVE-001" && codes.Contains("AnnualQuantity"),
            "Marriage" or "ChildMarriage" or "Bereavement" => version.TemplateCode == "LEAVE-002",
            "Unpaid" => version.TemplateCode == "LEAVE-003",
            _ => false
        };
    }

    private decimal? GenericMaximumForLeaveType(PolicyVersion version, string leaveType)
    {
        var code = leaveType switch
        {
            "Annual" => "AnnualQuantity",
            "Marriage" => "MarriageDays",
            "ChildMarriage" => "ChildMarriageDays",
            "Bereavement" => "BereavementDays",
            _ => null
        };
        if (code is null) return null;
        var raw = db.PolicyParameters.SingleOrDefault(item => item.PolicyVersionId == version.Id && item.ParameterCode == code)?.ValueJson;
        return decimal.TryParse(raw, out var value) ? value : null;
    }

    private WorkflowVersion SelectWorkflow(Guid scopeVersionId, DateOnly startDate)
    {
        var workflows = (from version in db.WorkflowVersions
                         join definition in db.WorkflowDefinitions on version.WorkflowDefinitionId equals definition.Id
                         where definition.SourceType == "Leave"
                               && definition.ScopeType == "Company"
                               && version.RouteTemplateCode == "LEAVE_MANAGER_HR"
                               && version.LifecycleStatus == WorkflowLifecycle.Active
                               && version.EffectiveFrom <= startDate
                               && (version.EffectiveTo == null || version.EffectiveTo >= startDate)
                         select version).Take(2).ToList();
        if (workflows.Count != 1)
            throw new UseCaseException(
                FailureKind.Conflict, "LEAVE_WORKFLOW_SELECTION_FAILED",
                "Không xác định được đúng một Leave Workflow áp dụng.");
        return workflows[0];
    }

    private DirectManagerAssignment ResolveManager(Guid employeeId, DateOnly startDate)
    {
        var assignments = db.ManagerAssignments.Where(item =>
            item.EmployeeId == employeeId
            && item.EffectiveFrom <= startDate
            && (item.EffectiveTo == null || item.EffectiveTo >= startDate))
            .Take(2)
            .ToList();
        if (assignments.Count != 1)
            throw new UseCaseException(
                FailureKind.Conflict, "DIRECT_MANAGER_UNRESOLVED",
                "Không xác định được đúng một Direct Manager.");
        return assignments[0];
    }

    private void EnsureSufficientBalance(Guid employeeId, string leaveType, decimal quantity)
    {
        // Chế độ không trừ vào số dư phép năm; HR xác nhận hồ sơ ở bước duyệt.
        if (SpecialLeaveTypes.Contains(leaveType))
            return;
        var balance = db.LeaveBalances.SingleOrDefault(item =>
            item.EmployeeId == employeeId && item.LeaveType == leaveType);
        if (balance is null || balance.AvailableQuantity < quantity)
            throw new UseCaseException(
                FailureKind.Conflict, "INSUFFICIENT_LEAVE_BALANCE",
                "Số dư nghỉ phép không đủ.");
    }

    private static void ValidateLeaveCommand(SubmitLeaveCommand command)
    {
        if (!SupportedLeaveTypes.Contains(command.LeaveType))
            throw new UseCaseException(FailureKind.Validation, "LEAVE_TYPE_UNSUPPORTED", "Loại nghỉ phép không được hỗ trợ.");
        if (command.StartDate > command.EndDate || command.Quantity <= 0)
            throw new UseCaseException(FailureKind.Validation, "LEAVE_DATE_RANGE_INVALID", "Khoảng thời gian nghỉ không hợp lệ.");
        var calendarDays = command.EndDate.DayNumber - command.StartDate.DayNumber + 1;
        if (command.Quantity != calendarDays)
            throw new UseCaseException(FailureKind.Validation, "LEAVE_QUANTITY_INVALID", "Số ngày nghỉ phải khớp với khoảng ngày đã chọn.");
        var maximum = command.LeaveType switch
        {
            "Marriage" => 3,
            "ChildMarriage" => 1,
            "Bereavement" => 3,
            "Maternity" => 180,
            "Sick" => 365,
            "WorkInjury" => 365,
            _ => int.MaxValue
        };
        if (command.Quantity > maximum)
            throw new UseCaseException(FailureKind.Validation, "LEAVE_QUANTITY_EXCEEDS_RULE", "Số ngày nghỉ vượt quy định của loại nghỉ đã chọn.");
    }

    private LeaveRequestResult ToResult(LeaveRequest request, bool includeReason)
    {
        var decisions = db.LeaveDecisions
            .Where(decision => decision.LeaveRequestId == request.Id)
            .OrderBy(decision => decision.DecidedAtUtc)
            .Select(decision => new LeaveDecisionResult(
                decision.Stage,
                decision.Action,
                decision.Comment,
                decision.DecidedAtUtc))
            .ToList();
        return new LeaveRequestResult(
            request.Id,
            request.EmployeeId,
            request.AppliedLeavePolicyVersionId,
            request.LeaveType,
            request.StartDate,
            request.EndDate,
            request.Quantity,
            includeReason ? request.PrivateReason : null,
            request.Status,
            request.Version,
            decisions);
    }

    private (
        LeaveRequestResult Request,
        MutationReceipt Receipt) Replay(
        LeaveRequest request,
        IdempotencyRecord replay,
        bool includeReason)
    {
        return (
            ToResult(request, includeReason),
            MutationSupport.ReplayReceipt(replay, request.Version));
    }

    private Guid RequireEmployee() =>
        current.GetRequired().EmployeeId
        ?? throw new UseCaseException(
            FailureKind.Unavailable, "RESOURCE_UNAVAILABLE",
            "Không thể cung cấp tài nguyên này.");

    private static void RequireExpectedVersion(CommandEnvelope envelope, long actual)
    {
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(
                FailureKind.Validation, "EXPECTED_VERSION_REQUIRED",
                "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, actual);
    }
}
