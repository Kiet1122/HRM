using Hrm.Application.Access;
using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Application.Notifications;
using Hrm.Domain.Workflow;
using Hrm.Domain.Notifications;
using Hrm.Domain.Access;

namespace Hrm.Application.Workflow;

public sealed class ApprovalTaskProjector(
    IHrmDbContext db,
    ICurrentAccessContext current,
    NotificationOutboxWriter notifications)
{
    public void Project(
        string sourceType,
        Guid sourceId,
        long sourceVersion,
        Guid workflowVersionId,
        string? stage,
        string taskStatus,
        Guid requesterId,
        Guid? assigneeId,
        string permission,
        string correlationId)
    {
        var now = DateTimeOffset.UtcNow;
        var context = current.GetRequired();
        var actorId = context.EmployeeId ?? context.IdentityId;
        foreach (var blocker in db.WorkflowBlockers.Where(item =>
                     item.SourceType == sourceType
                     && item.SourceId == sourceId
                     && item.Status == "Open").ToList())
            blocker.Resolve($"workflow:{correlationId}", now);
        var activeTasks = db.ApprovalTasks
            .Where(item => item.SourceType == sourceType
                && item.SourceId == sourceId
                && (item.TaskStatus == ApprovalTaskStatus.Open
                    || item.TaskStatus == ApprovalTaskStatus.WaitingForRequester))
            .ToList();

        foreach (var old in activeTasks.Where(item => stage is null || item.Stage != stage))
        {
            old.Sync(sourceVersion, ApprovalTaskStatus.Completed, now);
            db.Add(new ApprovalTaskEvent(
                Guid.NewGuid(), old.Id, "Completed", actorId,
                sourceVersion, correlationId, now));
        }

        if (stage is not null)
        {
            var task = activeTasks.SingleOrDefault(item => item.Stage == stage);
            if (task is null)
            {
                var stepCode = StageCode(stage);
                var step = db.WorkflowSteps.SingleOrDefault(item =>
                    item.WorkflowVersionId == workflowVersionId
                    && item.StepCode == stepCode)
                    ?? throw new UseCaseException(
                        FailureKind.Conflict,
                        "WORKFLOW_STEP_REQUIRED",
                        "Workflow thiếu bước phê duyệt bắt buộc.");
                task = new ApprovalTask(
                    Guid.NewGuid(), sourceType, sourceId, sourceVersion, stage,
                    requesterId, assigneeId, permission, context.ScopeVersionId,
                    now, now.AddMinutes(step.SlaMinutes));
                if (taskStatus != ApprovalTaskStatus.Open)
                    task.Sync(sourceVersion, taskStatus, now);
                db.Add(task);
                db.Add(new ApprovalTaskEvent(
                    Guid.NewGuid(), task.Id,
                    taskStatus == ApprovalTaskStatus.WaitingForRequester ? "Waiting" : "Opened",
                    actorId, sourceVersion, correlationId, now));
                NotifyTask(
                    sourceType, sourceId, sourceVersion, stage, taskStatus,
                    requesterId, assigneeId, correlationId);
            }
            else if (task.SourceVersion != sourceVersion || task.TaskStatus != taskStatus)
            {
                task.Sync(sourceVersion, taskStatus, now);
                db.Add(new ApprovalTaskEvent(
                    Guid.NewGuid(), task.Id,
                    taskStatus == ApprovalTaskStatus.WaitingForRequester ? "Waiting" : "Reopened",
                    actorId, sourceVersion, correlationId, now));
                NotifyTask(
                    sourceType, sourceId, sourceVersion, stage, taskStatus,
                    requesterId, assigneeId, correlationId);
            }
        }
        else
        {
            notifications.EnqueueForEmployee(
                requesterId, "SourceStatusUpdated", sourceType, sourceId,
                sourceVersion, "SOURCE_STATUS_UPDATED",
                new Dictionary<string, string> { ["sourceLabel"] = SourceLabel(sourceType) },
                NotificationSeverity.Info, SourceRoute(sourceType),
                new { sourceId }, correlationId);
        }

        ProjectInstance(
            sourceType, sourceId, sourceVersion, workflowVersionId,
            stage, taskStatus, actorId, now);
    }

    public void Block(
        string sourceType,
        Guid sourceId,
        long sourceVersion,
        Guid workflowVersionId,
        string stage,
        string blockerCode,
        string message,
        string correlationId)
    {
        var now = DateTimeOffset.UtcNow;
        var context = current.GetRequired();
        var actorId = context.EmployeeId ?? context.IdentityId;
        foreach (var task in db.ApprovalTasks.Where(item =>
                     item.SourceType == sourceType
                     && item.SourceId == sourceId
                     && (item.TaskStatus == ApprovalTaskStatus.Open
                         || item.TaskStatus == ApprovalTaskStatus.WaitingForRequester)).ToList())
        {
            task.Sync(sourceVersion, ApprovalTaskStatus.Completed, now);
            db.Add(new ApprovalTaskEvent(
                Guid.NewGuid(), task.Id, "Blocked", actorId,
                sourceVersion, correlationId, now));
        }

        var stepCode = StageCode(stage);
        var instance = db.WorkflowInstances.SingleOrDefault(item =>
            item.SourceType == sourceType
            && item.SourceId == sourceId
            && (item.RuntimeStatus == WorkflowRuntimeStatus.Running
                || item.RuntimeStatus == WorkflowRuntimeStatus.Blocked));
        if (instance is null)
        {
            instance = new WorkflowInstance(
                Guid.NewGuid(), sourceType, sourceId, workflowVersionId,
                stepCode, sourceVersion, now);
            db.Add(instance);
        }
        instance.Sync(stepCode, WorkflowRuntimeStatus.Blocked, sourceVersion, now);
        if (!db.WorkflowBlockers.Any(item => item.SourceType == sourceType
            && item.SourceId == sourceId && item.BlockerCode == blockerCode
            && item.Status == "Open"))
            db.Add(new WorkflowBlocker(
                Guid.NewGuid(), instance.Id, sourceType, sourceId,
                blockerCode, message, now));
    }

    private void ProjectInstance(
        string sourceType,
        Guid sourceId,
        long sourceVersion,
        Guid workflowVersionId,
        string? stage,
        string taskStatus,
        Guid actorId,
        DateTimeOffset now)
    {
        var stepCode = stage is null ? "END" : StageCode(stage);
        var instance = db.WorkflowInstances.SingleOrDefault(item =>
            item.SourceType == sourceType
            && item.SourceId == sourceId
            && (item.RuntimeStatus == WorkflowRuntimeStatus.Running
                || item.RuntimeStatus == WorkflowRuntimeStatus.Blocked));

        if (instance is null)
        {
            if (stage is null) return;
            instance = new WorkflowInstance(
                Guid.NewGuid(), sourceType, sourceId, workflowVersionId,
                stepCode, sourceVersion, now);
            db.Add(instance);
        }

        var runtimeStatus = stage is null
            ? WorkflowRuntimeStatus.Completed
            : taskStatus == ApprovalTaskStatus.WaitingForRequester
                ? WorkflowRuntimeStatus.Blocked
                : WorkflowRuntimeStatus.Running;
        var previousStep = instance.CurrentStepCode;
        var effectKey = $"{sourceType}:{sourceId:N}:{sourceVersion}:{stepCode}:{runtimeStatus}";
        if (db.WorkflowTransitions.Any(item => item.EffectKey == effectKey))
        {
            instance.Sync(stepCode, runtimeStatus, sourceVersion, now);
            return;
        }

        var nextSequence = db.WorkflowTransitions
            .Where(item => item.WorkflowInstanceId == instance.Id)
            .Select(item => (int?)item.Sequence)
            .Max() ?? 0;
        instance.Sync(stepCode, runtimeStatus, sourceVersion, now);
        db.Add(new WorkflowTransition(
            Guid.NewGuid(), instance.Id, nextSequence + 1,
            previousStep, stepCode,
            stage is null ? "Complete" : taskStatus,
            actorId, null, effectKey, now));
    }

    private static string StageCode(string stage) => stage switch
    {
        "ManagerReview" => "MANAGER_REVIEW",
        "HRFinalReview" => "HR_FINAL_REVIEW",
        _ => throw new UseCaseException(
            FailureKind.Validation,
            "WORKFLOW_STAGE_UNSUPPORTED",
            "Bước workflow không được hỗ trợ.")
    };

    private void NotifyTask(
        string sourceType, Guid sourceId, long sourceVersion,
        string stage, string taskStatus, Guid requesterId,
        Guid? assigneeId, string correlationId)
    {
        if (taskStatus == ApprovalTaskStatus.WaitingForRequester)
        {
            notifications.EnqueueForEmployee(
                requesterId, "InformationRequired", sourceType, sourceId,
                sourceVersion, "SOURCE_INFORMATION_REQUIRED",
                new Dictionary<string, string> { ["sourceLabel"] = SourceLabel(sourceType) },
                NotificationSeverity.ActionRequired, SourceRoute(sourceType),
                new { sourceId }, correlationId);
            return;
        }
        if (taskStatus != ApprovalTaskStatus.Open) return;
        var variables = new Dictionary<string, string>
        {
            ["sourceLabel"] = SourceLabel(sourceType)
        };
        if (assigneeId is Guid employeeId)
            notifications.EnqueueForEmployee(
                employeeId, "ApprovalTaskAssigned", sourceType, sourceId,
                sourceVersion, "APPROVAL_TASK_ASSIGNED", variables,
                NotificationSeverity.ActionRequired, "ApprovalInbox",
                new { sourceType, sourceId, stage }, correlationId,
                stage == "ManagerReview" ? ActorType.Manager : ActorType.HR);
        else
            notifications.EnqueueForHr(
                "ApprovalTaskAssigned", sourceType, sourceId,
                sourceVersion, "APPROVAL_TASK_ASSIGNED", variables,
                NotificationSeverity.ActionRequired, "ApprovalInbox",
                new { sourceType, sourceId, stage }, correlationId);
    }

    private static string SourceLabel(string sourceType) => sourceType switch
    {
        "Leave" => "yêu cầu nghỉ phép",
        "Overtime" => "yêu cầu tăng ca",
        "AttendanceAdjustment" => "ngoại lệ chấm công",
        _ => "yêu cầu nhân sự"
    };

    private static string SourceRoute(string sourceType) => sourceType switch
    {
        "Leave" => "LeaveRequest",
        "Overtime" => "OvertimeRequest",
        "AttendanceAdjustment" => "AttendanceException",
        _ => "Home"
    };
}
