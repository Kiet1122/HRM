using Hrm.Application.Access;
using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Attendance;
using Hrm.Domain.Leave;
using Hrm.Domain.Payroll;
using Hrm.Domain.Workflow;
using Hrm.Domain.Notifications;
using Hrm.Application.Notifications;
using Hrm.Domain.Access;

namespace Hrm.Application.Workflow;

public sealed class ApprovalInboxUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations,
    ApprovalTaskProjector projector,
    NotificationOutboxWriter notifications)
{
    private sealed record Desired(string SourceType,Guid SourceId,long SourceVersion,Guid WorkflowVersionId,string Stage,string Status,Guid Requester,Guid? Assignee,string Permission,int SlaMinutes);

    public object Inbox()
    {
        var context=current.GetRequired();var employeeId=context.EmployeeId;
        var query=db.ApprovalTasks.Where(x=>x.TaskStatus==ApprovalTaskStatus.Open||x.TaskStatus==ApprovalTaskStatus.WaitingForRequester);
        query=context.Actor.ToString() switch { "Manager"=>query.Where(x=>x.AssigneeEmployeeId==employeeId), "HR"=>query.Where(x=>x.AssigneeEmployeeId==null&&x.ScopeVersionId==context.ScopeVersionId), _=>query.Where(x=>false) };
        return new{items=query.OrderBy(x=>x.DueAtUtc).Select(x=>new{x.Id,x.SourceType,x.SourceId,x.SourceVersion,x.Stage,x.TaskStatus,x.RequesterEmployeeId,x.AssigneeEmployeeId,x.RequiredPermission,x.OpenedAtUtc,x.DueAtUtc,isOverdue=x.DueAtUtc<DateTimeOffset.UtcNow,x.Version}).ToList()};
    }
    public object Get(Guid id){var x=FindVisible(id);return new{task=x,history=db.ApprovalTaskEvents.Where(e=>e.ApprovalTaskId==id).OrderByDescending(e=>e.OccurredAtUtc).ToList(),sourceLink=SourceLink(x)};}
    public object History(Guid id){FindVisible(id);return new{items=db.ApprovalTaskEvents.Where(x=>x.ApprovalTaskId==id).OrderByDescending(x=>x.OccurredAtUtc).ToList()};}
    public object Escalations()
    {
        var context = current.GetRequired();
        if (context.Actor != ActorType.Director)
            throw new UseCaseException(FailureKind.Unavailable, "OUT_OF_SCOPE", "Chỉ Director được xem escalation tổng hợp.");
        var now = DateTimeOffset.UtcNow;
        var items = db.ApprovalTasks
            .Where(x => (x.TaskStatus == ApprovalTaskStatus.Open || x.TaskStatus == ApprovalTaskStatus.WaitingForRequester)
                && x.DueAtUtc < now)
            .OrderBy(x => x.DueAtUtc)
            .Select(x => new
            {
                x.Id,
                x.SourceType,
                x.Stage,
                x.TaskStatus,
                x.OpenedAtUtc,
                x.DueAtUtc,
                x.Version,
                overdueMinutes = (int)Math.Max(0, (now - x.DueAtUtc).TotalMinutes)
            }).ToList();
        return new { items, total = items.Count, asOf = now };
    }
    public async Task<object> SendReminderAsync(Guid id, CommandEnvelope envelope, CancellationToken ct)
    {
        var context = current.GetRequired();
        if (context.Actor != ActorType.Director)
            throw new UseCaseException(FailureKind.Unavailable, "OUT_OF_SCOPE", "Chỉ Director được gửi nhắc escalation.");
        var replay = mutations.FindReplay("approval.send_reminder", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return new { id = replayId, status = "SENT", replayed = true };
        var task = db.ApprovalTasks.SingleOrDefault(x => x.Id == id)
            ?? throw new UseCaseException(FailureKind.Unavailable, "APPROVAL_TASK_UNAVAILABLE", "Không tìm thấy task escalation.");
        Guard.ExpectedVersion(envelope.ExpectedVersion ?? throw new UseCaseException(FailureKind.Validation, "IF_MATCH_REQUIRED", "Phải gửi If-Match."), task.Version);
        if (task.TaskStatus is not (ApprovalTaskStatus.Open or ApprovalTaskStatus.WaitingForRequester) || task.DueAtUtc >= DateTimeOffset.UtcNow)
            throw new UseCaseException(FailureKind.Conflict, "ESCALATION_NOT_OVERDUE", "Task chưa quá hạn hoặc đã được xử lý.");
        var correlationId = envelope.CorrelationId;
        var variables = new Dictionary<string, string> { ["sourceLabel"] = SourceLabel(task.SourceType) };
        if (task.AssigneeEmployeeId is Guid assignee)
            notifications.EnqueueForEmployee(assignee, "ApprovalEscalationReminder", task.SourceType, task.SourceId, task.SourceVersion, "APPROVAL_ESCALATION_REMINDER", variables, NotificationSeverity.ActionRequired, "ApprovalInbox", new { taskId = task.Id, stage = task.Stage }, correlationId, task.Stage == "ManagerReview" ? ActorType.Manager : ActorType.HR);
        else
            notifications.EnqueueForHr("ApprovalEscalationReminder", task.SourceType, task.SourceId, task.SourceVersion, "APPROVAL_ESCALATION_REMINDER", variables, NotificationSeverity.ActionRequired, "ApprovalInbox", new { taskId = task.Id, stage = task.Stage }, correlationId);
        mutations.RecordCommit("approval.send_reminder", "CAP-APR-004", nameof(ApprovalTask), task.Id, task.Version, "ReminderSent", envelope, ["approval-escalations", $"approval-task:{task.Id}"]);
        await db.SaveChangesAsync(ct);
        return new { id = task.Id, status = "SENT", replayed = false };
    }
    public async Task<object> ReconcileAsync(string correlationId,CancellationToken ct)
    {
        var desired=BuildDesired();var active=db.ApprovalTasks.Where(x=>x.TaskStatus==ApprovalTaskStatus.Open||x.TaskStatus==ApprovalTaskStatus.WaitingForRequester).ToList();var projected=0;var blocked=0;var closed=0;
        foreach(var item in desired)
        {
            if (item.Stage == "ManagerReview" && item.Assignee is null)
            {
                projector.Block(item.SourceType,item.SourceId,item.SourceVersion,item.WorkflowVersionId,item.Stage,"WORKFLOW_MANAGER_REQUIRED","Không tìm thấy Direct Manager hiện hành.",correlationId);
                blocked++;
                continue;
            }
            projector.Project(item.SourceType,item.SourceId,item.SourceVersion,item.WorkflowVersionId,item.Stage,item.Status,item.Requester,item.Assignee,item.Permission,correlationId);
            projected++;
        }
        foreach(var group in active.Where(x=>!desired.Any(d=>d.SourceType==x.SourceType&&d.SourceId==x.SourceId&&d.Stage==x.Stage)).GroupBy(x=>new{x.SourceType,x.SourceId}))
        {
            var task=group.OrderByDescending(x=>x.SourceVersion).First();var instance=db.WorkflowInstances.SingleOrDefault(x=>x.SourceType==task.SourceType&&x.SourceId==task.SourceId&&(x.RuntimeStatus==WorkflowRuntimeStatus.Running||x.RuntimeStatus==WorkflowRuntimeStatus.Blocked));if(instance is null)continue;projector.Project(task.SourceType,task.SourceId,task.SourceVersion,instance.WorkflowVersionId,null,ApprovalTaskStatus.Completed,task.RequesterEmployeeId,null,task.RequiredPermission,correlationId);closed++;
        }
        await db.SaveChangesAsync(ct);return new{projected,blocked,closed,total=desired.Count};
    }

    public async Task<object> ReconcileInstanceAsync(
        Guid instanceId, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay = mutations.FindReplay("workflow.reconcile", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return InstanceResult(replayId);
        var instance = db.WorkflowInstances.SingleOrDefault(x => x.Id == instanceId)
            ?? throw new UseCaseException(
                FailureKind.Unavailable, "WORKFLOW_INSTANCE_NOT_FOUND",
                "Không tìm thấy workflow instance.");
        Guard.ExpectedVersion(
            envelope.ExpectedVersion ?? throw new UseCaseException(
                FailureKind.Validation, "IF_MATCH_REQUIRED", "Phải gửi If-Match."),
            instance.Version);
        var desired = BuildDesired().SingleOrDefault(x =>
            x.SourceType == instance.SourceType && x.SourceId == instance.SourceId);
        if (desired is null)
        {
            var task = db.ApprovalTasks.FirstOrDefault(x =>
                x.SourceType == instance.SourceType && x.SourceId == instance.SourceId);
            projector.Project(
                instance.SourceType, instance.SourceId, instance.SourceVersionLastSync,
                instance.WorkflowVersionId, null, ApprovalTaskStatus.Completed,
                task?.RequesterEmployeeId ?? Guid.Empty, null,
                task?.RequiredPermission ?? CanonicalPermissions.ApprovalViewInbox,
                envelope.CorrelationId);
        }
        else if (desired.Stage == "ManagerReview" && desired.Assignee is null)
        {
            projector.Block(
                desired.SourceType, desired.SourceId, desired.SourceVersion,
                desired.WorkflowVersionId, desired.Stage,
                "WORKFLOW_MANAGER_REQUIRED", "Không tìm thấy Direct Manager hiện hành.",
                envelope.CorrelationId);
        }
        else
        {
            projector.Project(
                desired.SourceType, desired.SourceId, desired.SourceVersion,
                desired.WorkflowVersionId, desired.Stage, desired.Status,
                desired.Requester, desired.Assignee, desired.Permission,
                envelope.CorrelationId);
        }
        mutations.RecordCommit(
            "workflow.reconcile", "CAP-WFL-001", nameof(WorkflowInstance),
            instance.Id, instance.Version, "WorkflowReconciled", envelope,
            [$"workflow-instance:{instance.Id}", "approval-inbox"],
            "Đồng bộ projection theo trạng thái module nguồn.");
        await db.SaveChangesAsync(ct);
        return InstanceResult(instance.Id);
    }
    private List<Desired> BuildDesired()
    {
        var result=new List<Desired>();
        foreach(var x in db.LeaveRequests.Where(x=>x.Status==LeaveRequestStatus.Submitted||x.Status==LeaveRequestStatus.ManagerApproved||x.Status==LeaveRequestStatus.InformationRequired).ToList())
        {
            var manager=db.ManagerAssignments.SingleOrDefault(m=>m.EmployeeId==x.EmployeeId&&m.IsCurrent);var waiting=x.Status==LeaveRequestStatus.InformationRequired?ApprovalTaskStatus.WaitingForRequester:ApprovalTaskStatus.Open;
            if(x.Status is LeaveRequestStatus.Submitted or LeaveRequestStatus.InformationRequired)result.Add(new("Leave",x.Id,x.Version,x.AppliedWorkflowVersionId,"ManagerReview",waiting,x.EmployeeId,manager?.ManagerEmployeeId,CanonicalPermissions.LeaveApproveManager,Sla(x.AppliedWorkflowVersionId,"MANAGER_REVIEW")));
            if(x.Status==LeaveRequestStatus.ManagerApproved)result.Add(new("Leave",x.Id,x.Version,x.AppliedWorkflowVersionId,"HRFinalReview",ApprovalTaskStatus.Open,x.EmployeeId,null,CanonicalPermissions.LeaveApproveHr,Sla(x.AppliedWorkflowVersionId,"HR_FINAL_REVIEW")));
        }
        foreach(var x in db.OvertimeRequests.Where(x=>x.Status==OvertimeRequestStatus.Submitted||x.Status==OvertimeRequestStatus.InformationRequired).ToList())result.Add(new("Overtime",x.Id,x.Version,x.AppliedWorkflowVersionId,"HRFinalReview",x.Status==OvertimeRequestStatus.InformationRequired?ApprovalTaskStatus.WaitingForRequester:ApprovalTaskStatus.Open,x.RequesterId,null,CanonicalPermissions.OvertimeApproveHr,Sla(x.AppliedWorkflowVersionId,"HR_FINAL_REVIEW")));
        foreach(var ex in db.AttendanceExceptions.Where(x=>x.ReviewState==AttendanceExceptionState.EmployeeSubmitted||x.ReviewState==AttendanceExceptionState.ManagerConfirmed).ToList())
        {
            var record=db.AttendanceRecords.Single(r=>r.Id==ex.AttendanceRecordId);if(ex.ReviewState==AttendanceExceptionState.EmployeeSubmitted){var manager=db.ManagerAssignments.SingleOrDefault(m=>m.EmployeeId==record.EmployeeId&&m.IsCurrent);result.Add(new("AttendanceAdjustment",ex.Id,ex.Version,ex.AppliedWorkflowVersionId,"ManagerReview",ApprovalTaskStatus.Open,record.EmployeeId,manager?.ManagerEmployeeId,CanonicalPermissions.AttendanceConfirmException,Sla(ex.AppliedWorkflowVersionId,"MANAGER_REVIEW")));}else result.Add(new("AttendanceAdjustment",ex.Id,ex.Version,ex.AppliedWorkflowVersionId,"HRFinalReview",ApprovalTaskStatus.Open,record.EmployeeId,null,CanonicalPermissions.AttendanceResolveException,Sla(ex.AppliedWorkflowVersionId,"HR_FINAL_REVIEW")));
        }
        return result;
    }
    private int Sla(Guid workflowVersionId,string step)=>db.WorkflowSteps.SingleOrDefault(x=>x.WorkflowVersionId==workflowVersionId&&x.StepCode==step)?.SlaMinutes??throw new UseCaseException(FailureKind.Conflict,"WORKFLOW_STEP_REQUIRED","Workflow snapshot thiếu bước phê duyệt bắt buộc.");
    private object InstanceResult(Guid id){var x=db.WorkflowInstances.Single(item=>item.Id==id);return new{instance=x,tasks=db.ApprovalTasks.Where(t=>t.SourceType==x.SourceType&&t.SourceId==x.SourceId).OrderByDescending(t=>t.OpenedAtUtc).ToList(),transitions=db.WorkflowTransitions.Where(t=>t.WorkflowInstanceId==id).OrderBy(t=>t.Sequence).ToList(),blockers=db.WorkflowBlockers.Where(b=>b.SourceType==x.SourceType&&b.SourceId==x.SourceId).OrderByDescending(b=>b.CreatedAtUtc).ToList()};}
    private ApprovalTask FindVisible(Guid id){var context=current.GetRequired();var task=db.ApprovalTasks.SingleOrDefault(x=>x.Id==id)??throw new UseCaseException(FailureKind.Unavailable,"APPROVAL_TASK_UNAVAILABLE","Không tìm thấy task.");if(context.Actor.ToString()=="Manager"&&task.AssigneeEmployeeId!=context.EmployeeId)throw new UseCaseException(FailureKind.Unavailable,"APPROVAL_TASK_UNAVAILABLE","Task không thuộc phạm vi.");if(context.Actor.ToString()=="HR"&&task.ScopeVersionId!=context.ScopeVersionId)throw new UseCaseException(FailureKind.Unavailable,"APPROVAL_TASK_UNAVAILABLE","Task không thuộc phạm vi.");return task;}
    private static string SourceLink(ApprovalTask x)=>x.SourceType switch{"Leave"=>$"/manage/hr/leave/approvals/{x.SourceId}","Overtime"=>$"/manage/hr/overtime/{x.SourceId}","AttendanceAdjustment"=>$"/manage/hr/attendance/exceptions/{x.SourceId}",_=>"/manage"};
    private static string SourceLabel(string sourceType) => sourceType switch
    {
        "Leave" => "yêu cầu nghỉ phép",
        "Overtime" => "yêu cầu tăng ca",
        "AttendanceAdjustment" => "ngoại lệ chấm công",
        _ => "yêu cầu nhân sự"
    };
}
