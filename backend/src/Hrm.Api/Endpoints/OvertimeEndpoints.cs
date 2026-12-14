using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Application.Workflow;
using Hrm.Domain.History;
using Hrm.Domain.Payroll;
using Hrm.Domain.Policy;
using Hrm.Domain.Workflow;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Api.Endpoints;

public static class OvertimeEndpoints
{
    public sealed record CreateRequest(Guid EmployeeId, DateOnly Date, TimeOnly Start, TimeOnly End, decimal Hours, string Reason);
    public sealed record HrDecisionCommand(string Action, string? Reason);
    public sealed record ResubmitCommand(string? Comment);

    public static void MapOvertimeEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/overtime/requests", async (
            HrmDbContext db, ICurrentAccessContext current, string? status, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        {
            if (from.HasValue && to.HasValue && to.Value < from.Value)
                return Results.BadRequest(new
                {
                    code = "OVERTIME_DATE_RANGE_INVALID",
                    detail = "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu."
                });

            var query = db.OvertimeRequestsSet.AsNoTracking();
            var access = current.GetRequired();
            if (access.Actor.ToString() == "Manager")
            {
                var managerId = access.EmployeeId
                    ?? throw new UseCaseException(FailureKind.Unavailable, "EMPLOYEE_CONTEXT_REQUIRED", "Tài khoản chưa liên kết nhân viên.");
                var directReportIds = await db.ManagerAssignmentsSet.AsNoTracking()
                    .Where(x => x.ManagerEmployeeId == managerId && x.IsCurrent)
                    .Select(x => x.EmployeeId)
                    .ToListAsync(ct);
                query = query.Where(x => directReportIds.Contains(x.RequesterId));
            }
            if (from.HasValue) query = query.Where(x => x.Date >= from.Value);
            if (to.HasValue) query = query.Where(x => x.Date <= to.Value);
            if (!string.IsNullOrWhiteSpace(status)
                && Enum.TryParse<OvertimeRequestStatus>(status, true, out var parsed))
                query = query.Where(x => x.Status == parsed);

            return Results.Ok(new
            {
                items = await query
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                    .Select(x => new
                {
                    id = x.Id,
                    requesterId = x.RequesterId,
                    appliedOvertimePolicyVersionId = x.AppliedOvertimePolicyVersionId,
                    appliedWorkflowVersionId = x.AppliedWorkflowVersionId,
                    date = x.Date,
                    start = x.Start,
                    end = x.End,
                    hours = x.Hours,
                    reason = x.Reason,
                    status = x.Status,
                    version = x.Version
                }).ToListAsync(ct)
            });
        }).RequireAuthorization(CanonicalPermissions.OvertimeViewScope);

        api.MapGet("/overtime/requests/{id:guid}", async (Guid id, HrmDbContext db, CancellationToken ct) =>
        {
            var item = await db.OvertimeRequestsSet.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new
                {
                    id = x.Id,
                    requesterId = x.RequesterId,
                    appliedOvertimePolicyVersionId = x.AppliedOvertimePolicyVersionId,
                    appliedWorkflowVersionId = x.AppliedWorkflowVersionId,
                    date = x.Date,
                    start = x.Start,
                    end = x.End,
                    hours = x.Hours,
                    reason = x.Reason,
                    status = x.Status,
                    version = x.Version
                })
                .SingleOrDefaultAsync(ct);
            return item is null ? Results.NotFound() : Results.Ok(item);
        }).RequireAuthorization(CanonicalPermissions.OvertimeViewScope);

        api.MapGet("/overtime/requests/{id:guid}/history", async (
            Guid id, HrmDbContext db, CancellationToken ct) =>
            Results.Ok(await db.ActivityHistorySet.AsNoTracking()
                .Where(x => x.AggregateType == "OvertimeRequest" && x.AggregateId == id)
                .OrderByDescending(x => x.OccurredAtUtc)
                .ToListAsync(ct)))
            .RequireAuthorization(CanonicalPermissions.OvertimeViewHistory);

        api.MapPost("/overtime/requests", async (
            CreateRequest input,
            HttpContext http,
            ICurrentAccessContext current,
            MutationSupport mutations,
            ApprovalTaskProjector approvalTasks,
            HrmDbContext db,
            CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, input, false);
            var replay = mutations.FindReplay("overtime.create", envelope);
            if (replay?.ResponseReference is Guid replayId)
            {
                var existing = await db.OvertimeRequestsSet.AsNoTracking().SingleAsync(x => x.Id == replayId, ct);
                return Results.Ok(existing);
            }
            var context = current.GetRequired();
            if (context.Actor.ToString() != "Manager")
                throw new UseCaseException(FailureKind.Unavailable, "OVERTIME_UNAVAILABLE", "Chỉ Manager được tạo yêu cầu tăng ca.");
            var managerId = context.EmployeeId
                ?? throw new UseCaseException(FailureKind.Unavailable, "EMPLOYEE_CONTEXT_REQUIRED", "Tài khoản chưa liên kết nhân viên.");
            if (!await db.ManagerAssignmentsSet.AnyAsync(x =>
                    x.ManagerEmployeeId == managerId
                    && x.EmployeeId == input.EmployeeId
                    && x.IsCurrent, ct))
                throw new UseCaseException(FailureKind.Unavailable, "OVERTIME_OUT_OF_SCOPE", "Nhân viên không thuộc cấp dưới trực tiếp của Manager.");
            var policyVersionId = await ResolvePolicyVersionIdAsync(db, input.Date, ct);
            var workflowVersionId = await ResolveWorkflowVersionIdAsync(db, input.Date, ct);
            var item = new OvertimeRequest(
                Guid.NewGuid(), input.EmployeeId, policyVersionId, workflowVersionId, input.Date, input.Start,
                input.End, input.Hours, input.Reason, DateTimeOffset.UtcNow);
            db.OvertimeRequestsSet.Add(item);
            approvalTasks.Project(
                "Overtime", item.Id, item.Version, item.AppliedWorkflowVersionId,
                "HRFinalReview", ApprovalTaskStatus.Open, item.RequesterId, null,
                CanonicalPermissions.OvertimeApproveHr, envelope.CorrelationId);
            mutations.RecordCommit("overtime.create", "CAP-REQ-005", nameof(OvertimeRequest), item.Id, item.Version,
                "OvertimeSubmitted", envelope, [$"overtime:{item.Id}"], input.Reason);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/hrm/v1/overtime/requests/{item.Id}", item);
        }).RequireAuthorization(CanonicalPermissions.OvertimeCreateForReport);

        api.MapPost("/overtime/requests/{id:guid}/hr-decision", async (
            Guid id, HrDecisionCommand command, HttpContext http,
            MutationSupport mutations, ApprovalTaskProjector approvalTasks,
            HrmDbContext db, CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var replay = mutations.FindReplay("overtime.hr-decision", envelope);
            if (replay?.ResponseReference is Guid replayId)
            {
                var replayItem = await db.OvertimeRequestsSet.AsNoTracking()
                    .SingleAsync(x => x.Id == replayId, ct);
                return Results.Ok(new { request = replayItem, version = replayItem.Version, replay = true });
            }
            var item = await db.OvertimeRequestsSet.FindAsync([id], ct);
            if (item is null) return Results.NotFound();
            if (envelope.ExpectedVersion != item.Version)
                throw new UseCaseException(FailureKind.Conflict, "VERSION_CONFLICT", "Dữ liệu tăng ca đã thay đổi; hãy tải lại.");
            var action = command.Action.Trim().ToLowerInvariant();
            switch (action)
            {
                case "approve":
                    item.Approve();
                    approvalTasks.Project(
                        "Overtime", item.Id, item.Version, item.AppliedWorkflowVersionId,
                        null, ApprovalTaskStatus.Completed, item.RequesterId, null,
                        CanonicalPermissions.OvertimeApproveHr, envelope.CorrelationId);
                    break;
                case "reject":
                    item.Reject();
                    approvalTasks.Project(
                        "Overtime", item.Id, item.Version, item.AppliedWorkflowVersionId,
                        null, ApprovalTaskStatus.Completed, item.RequesterId, null,
                        CanonicalPermissions.OvertimeApproveHr, envelope.CorrelationId);
                    break;
                case "request-information":
                    item.RequestInformation();
                    approvalTasks.Project(
                        "Overtime", item.Id, item.Version, item.AppliedWorkflowVersionId,
                        "HRFinalReview", ApprovalTaskStatus.WaitingForRequester,
                        item.RequesterId, null, CanonicalPermissions.OvertimeApproveHr,
                        envelope.CorrelationId);
                    break;
                default: return Results.BadRequest(new { code = "INVALID_ACTION", detail = "Action phải là approve, reject hoặc request-information." });
            }
            var receipt = mutations.RecordCommit(
                "overtime.hr-decision", "CAP-REQ-005", nameof(OvertimeRequest),
                item.Id, item.Version, action.ToUpperInvariant(), envelope,
                [$"overtime:{item.Id}", "approval-inbox"], command.Reason);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { request = item, version = item.Version, receipt });
        }).RequireAuthorization(CanonicalPermissions.OvertimeApproveHr);

        api.MapPost("/overtime/requests/{id:guid}/resubmit", async (
            Guid id, ResubmitCommand command, HttpContext http,
            ICurrentAccessContext current, MutationSupport mutations,
            ApprovalTaskProjector approvalTasks, HrmDbContext db,
            CancellationToken ct) =>
        {
            var envelope = CommandEnvelopeFactory.Create(http, command, true);
            var replay = mutations.FindReplay("overtime.resubmit", envelope);
            if (replay?.ResponseReference is Guid replayId)
            {
                var replayItem = await db.OvertimeRequestsSet.AsNoTracking()
                    .SingleAsync(x => x.Id == replayId, ct);
                return Results.Ok(new { request = replayItem, version = replayItem.Version, replay = true });
            }
            var item = await db.OvertimeRequestsSet.FindAsync([id], ct);
            if (item is null) return Results.NotFound();
            var context = current.GetRequired();
            if (context.EmployeeId != item.RequesterId)
                throw new UseCaseException(
                    FailureKind.Unavailable, "OVERTIME_UNAVAILABLE",
                    "Không tìm thấy yêu cầu tăng ca trong phạm vi của bạn.");
            if (envelope.ExpectedVersion != item.Version)
                throw new UseCaseException(
                    FailureKind.Conflict, "VERSION_CONFLICT",
                    "Dữ liệu tăng ca đã thay đổi; hãy tải lại.");
            item.Resubmit();
            approvalTasks.Project(
                "Overtime", item.Id, item.Version, item.AppliedWorkflowVersionId,
                "HRFinalReview", ApprovalTaskStatus.Open, item.RequesterId, null,
                CanonicalPermissions.OvertimeApproveHr, envelope.CorrelationId);
            var receipt = mutations.RecordCommit(
                "overtime.resubmit", "CAP-REQ-005", nameof(OvertimeRequest),
                item.Id, item.Version, "RESUBMITTED", envelope,
                [$"overtime:{item.Id}", "approval-inbox"], command.Comment);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { request = item, version = item.Version, receipt });
        }).RequireAuthorization(CanonicalPermissions.OvertimeCreateForReport);
    }

    private static async Task<Guid> ResolvePolicyVersionIdAsync(
        HrmDbContext db, DateOnly date, CancellationToken ct)
    {
        var candidates = await (
            from version in db.PolicyVersionsSet.AsNoTracking()
            join policy in db.PoliciesSet.AsNoTracking() on version.PolicyId equals policy.Id
            where policy.PolicyType == PolicyTypes.Overtime
                && version.LifecycleStatus == PolicyLifecycle.Active
                && version.EffectiveFrom <= date
                && (version.EffectiveTo == null || version.EffectiveTo >= date)
            orderby version.EffectiveFrom descending
            select version.Id).Take(2).ToListAsync(ct);

        if (candidates.Count == 0)
            throw new UseCaseException(
                FailureKind.Conflict,
                "OVERTIME_POLICY_REQUIRED",
                "Chưa có Overtime Policy đang áp dụng cho ngày tăng ca.");
        if (candidates.Count > 1)
            throw new UseCaseException(
                FailureKind.Conflict,
                "OVERTIME_POLICY_AMBIGUOUS",
                "Có nhiều Overtime Policy cùng hiệu lực cho ngày tăng ca.");
        return candidates[0];
    }

    private static async Task<Guid> ResolveWorkflowVersionIdAsync(HrmDbContext db,DateOnly date,CancellationToken ct)
    {
        var candidates=await(from version in db.WorkflowVersionsSet.AsNoTracking() join definition in db.WorkflowDefinitionsSet.AsNoTracking() on version.WorkflowDefinitionId equals definition.Id where definition.SourceType=="Overtime"&&version.RouteTemplateCode=="OVERTIME_HR"&&version.LifecycleStatus==WorkflowLifecycle.Active&&version.EffectiveFrom<=date&&(version.EffectiveTo==null||version.EffectiveTo>=date) select version.Id).Take(2).ToListAsync(ct);
        if(candidates.Count!=1)throw new UseCaseException(FailureKind.Conflict,"WORKFLOW_REQUIRED","Không xác định được đúng một Overtime Workflow Active.");return candidates[0];
    }

}
