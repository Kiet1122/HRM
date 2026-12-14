using Hrm.Domain.Common;

namespace Hrm.Domain.Workflow;

public static class WorkflowLifecycle { public const string Draft="Draft"; public const string Validated="Validated"; public const string Approved="Approved"; public const string Active="Active"; public const string Inactive="Inactive"; public const string Expired="Expired"; public const string Cancelled="Cancelled"; }
public static class WorkflowRuntimeStatus { public const string Running="Running"; public const string Completed="Completed"; public const string Cancelled="Cancelled"; public const string Blocked="Blocked"; }
public static class ApprovalTaskStatus { public const string Open="Open"; public const string WaitingForRequester="WaitingForRequester"; public const string Completed="Completed"; public const string Cancelled="Cancelled"; public const string Expired="Expired"; }

public sealed class WorkflowDefinition : VersionedEntity
{
    private WorkflowDefinition() { }
    public WorkflowDefinition(Guid id,string code,string name,string sourceType,string description,DateTimeOffset now,string actor){Id=id;Code=Required(code,64).ToUpperInvariant();Name=Required(name,160);SourceType=Required(sourceType,40);Description=Required(description,500);ScopeType="Company";CreatedAtUtc=UpdatedAtUtc=now;CreatedBy=UpdatedBy=actor;}
    public string Code{get;private set;}=string.Empty; public string Name{get;private set;}=string.Empty; public string SourceType{get;private set;}=string.Empty; public string Description{get;private set;}=string.Empty; public string ScopeType{get;private set;}="Company"; public Guid? CurrentVersionId{get;private set;} public DateTimeOffset CreatedAtUtc{get;private set;} public string CreatedBy{get;private set;}=string.Empty; public DateTimeOffset UpdatedAtUtc{get;private set;} public string UpdatedBy{get;private set;}=string.Empty;
    public void SetCurrent(Guid versionId,DateTimeOffset now,string actor){CurrentVersionId=versionId;UpdatedAtUtc=now;UpdatedBy=actor;Touch();}
    private static string Required(string v,int max)=>string.IsNullOrWhiteSpace(v)||v.Trim().Length>max?throw new DomainRuleException("WORKFLOW_FIELD_INVALID","Thông tin workflow không hợp lệ."):v.Trim();
}

public sealed class WorkflowVersion : VersionedEntity
{
    private WorkflowVersion() { }
    public WorkflowVersion(Guid id,Guid definitionId,int number,DateOnly from,DateOnly? to,string template,int managerSla,int hrSla,int reminder,bool allowInfo,string reason,DateTimeOffset now,string actor,Guid? previous=null){if(to is not null&&to<from)throw new DomainRuleException("WORKFLOW_DATE_INVALID","Ngày hiệu lực không hợp lệ.");ValidateParameters(template,managerSla,hrSla,reminder);Id=id;WorkflowDefinitionId=definitionId;VersionNumber=number;EffectiveFrom=from;EffectiveTo=to;RouteTemplateCode=template;ManagerSlaMinutes=managerSla;HrSlaMinutes=hrSla;ReminderBeforeMinutes=reminder;AllowRequestInformation=allowInfo;ChangeReason=Required(reason);LifecycleStatus=WorkflowLifecycle.Draft;PreviousVersionId=previous;CreatedAtUtc=UpdatedAtUtc=now;CreatedBy=UpdatedBy=actor;}
    public Guid WorkflowDefinitionId{get;private set;} public int VersionNumber{get;private set;} public DateOnly EffectiveFrom{get;private set;} public DateOnly? EffectiveTo{get;private set;} public string LifecycleStatus{get;private set;}=WorkflowLifecycle.Draft; public string RouteTemplateCode{get;private set;}=string.Empty; public int ManagerSlaMinutes{get;private set;} public int HrSlaMinutes{get;private set;} public int ReminderBeforeMinutes{get;private set;} public bool AllowRequestInformation{get;private set;} public string ChangeReason{get;private set;}=string.Empty; public string? Checksum{get;private set;} public Guid? PreviousVersionId{get;private set;} public DateTimeOffset CreatedAtUtc{get;private set;} public string CreatedBy{get;private set;}=string.Empty; public DateTimeOffset UpdatedAtUtc{get;private set;} public string UpdatedBy{get;private set;}=string.Empty;
    public void UpdateDraft(DateOnly from,DateOnly? to,int managerSla,int hrSla,int reminder,bool allowInfo,string reason,DateTimeOffset now,string actor){Ensure(WorkflowLifecycle.Draft);if(to is not null&&to<from)throw new DomainRuleException("WORKFLOW_DATE_INVALID","Ngày hiệu lực không hợp lệ.");ValidateParameters(RouteTemplateCode,managerSla,hrSla,reminder);EffectiveFrom=from;EffectiveTo=to;ManagerSlaMinutes=managerSla;HrSlaMinutes=hrSla;ReminderBeforeMinutes=reminder;AllowRequestInformation=allowInfo;ChangeReason=Required(reason);Audit(now,actor);}
    public void Validate(string checksum,DateTimeOffset now,string actor){Ensure(WorkflowLifecycle.Draft);Checksum=checksum;LifecycleStatus=WorkflowLifecycle.Validated;Audit(now,actor);} public void Approve(DateTimeOffset now,string actor){Ensure(WorkflowLifecycle.Validated);LifecycleStatus=WorkflowLifecycle.Approved;Audit(now,actor);} public void Activate(DateOnly date,DateTimeOffset now,string actor){if(LifecycleStatus is not (WorkflowLifecycle.Approved or WorkflowLifecycle.Inactive))throw new DomainRuleException("WORKFLOW_LIFECYCLE_INVALID","Workflow phải ở trạng thái Approved hoặc Inactive.");if(EffectiveFrom>date)throw new DomainRuleException("WORKFLOW_NOT_EFFECTIVE","Chưa đến ngày hiệu lực.");LifecycleStatus=WorkflowLifecycle.Active;Audit(now,actor);} public void Inactivate(string reason,DateTimeOffset now,string actor){Ensure(WorkflowLifecycle.Active);ChangeReason=Required(reason);LifecycleStatus=WorkflowLifecycle.Inactive;Audit(now,actor);}
    private void Ensure(string state){if(LifecycleStatus!=state)throw new DomainRuleException("WORKFLOW_LIFECYCLE_INVALID",$"Workflow phải ở trạng thái {state}.");} private void Audit(DateTimeOffset n,string a){UpdatedAtUtc=n;UpdatedBy=a;Touch();} private static string Required(string v)=>string.IsNullOrWhiteSpace(v)||v.Trim().Length>500?throw new DomainRuleException("REASON_REQUIRED","Phải nhập lý do hợp lệ."):v.Trim(); private static void ValidateParameters(string t,int m,int h,int r){if(t is not("LEAVE_MANAGER_HR" or "ATTENDANCE_MANAGER_HR" or "OVERTIME_HR"))throw new DomainRuleException("WORKFLOW_TEMPLATE_UNSUPPORTED","Template workflow không được hỗ trợ.");if(m<0||h<1||r<0||r>Math.Max(m,h))throw new DomainRuleException("WORKFLOW_PARAMETER_INVALID","SLA hoặc thời điểm nhắc không hợp lệ.");}
}

public sealed class WorkflowStepDefinition : Entity
{
    private WorkflowStepDefinition() { }
    public WorkflowStepDefinition(Guid id,Guid versionId,string code,int sequence,string resolver,string actions,int sla,string escalation){Id=id;WorkflowVersionId=versionId;StepCode=code;Sequence=sequence;ActorResolverType=resolver;AllowedActions=actions;SlaMinutes=sla;EscalationTarget=escalation;}
    public Guid WorkflowVersionId{get;private set;} public string StepCode{get;private set;}=string.Empty; public int Sequence{get;private set;} public string ActorResolverType{get;private set;}=string.Empty; public string AllowedActions{get;private set;}=string.Empty; public int SlaMinutes{get;private set;} public string EscalationTarget{get;private set;}=string.Empty;
}

public sealed class WorkflowInstance : VersionedEntity
{
    private WorkflowInstance() { }
    public WorkflowInstance(Guid id,string sourceType,Guid sourceId,Guid versionId,string firstStep,long sourceVersion,DateTimeOffset now){Id=id;SourceType=sourceType;SourceId=sourceId;WorkflowVersionId=versionId;CurrentStepCode=firstStep;SourceVersionAtStart=SourceVersionLastSync=sourceVersion;RuntimeStatus=WorkflowRuntimeStatus.Running;StartedAtUtc=now;}
    public string SourceType{get;private set;}=string.Empty; public Guid SourceId{get;private set;} public Guid WorkflowVersionId{get;private set;} public string CurrentStepCode{get;private set;}=string.Empty; public string RuntimeStatus{get;private set;}=WorkflowRuntimeStatus.Running; public long SourceVersionAtStart{get;private set;} public long SourceVersionLastSync{get;private set;} public DateTimeOffset StartedAtUtc{get;private set;} public DateTimeOffset? CompletedAtUtc{get;private set;}
    public void Sync(string step,string status,long sourceVersion,DateTimeOffset now){CurrentStepCode=step;RuntimeStatus=status;SourceVersionLastSync=sourceVersion;if(status is WorkflowRuntimeStatus.Completed or WorkflowRuntimeStatus.Cancelled)CompletedAtUtc=now;Touch();}
}

public sealed class WorkflowTransition : Entity
{
    private WorkflowTransition() { }
    public WorkflowTransition(Guid id,Guid instanceId,int sequence,string from,string to,string action,Guid actorId,Guid? sourceDecisionId,string effectKey,DateTimeOffset now){Id=id;WorkflowInstanceId=instanceId;Sequence=sequence;FromStep=from;ToStep=to;Action=action;ActorId=actorId;SourceDecisionId=sourceDecisionId;EffectKey=effectKey;OccurredAtUtc=now;}
    public Guid WorkflowInstanceId{get;private set;} public int Sequence{get;private set;} public string FromStep{get;private set;}=string.Empty; public string ToStep{get;private set;}=string.Empty; public string Action{get;private set;}=string.Empty; public Guid ActorId{get;private set;} public Guid? SourceDecisionId{get;private set;} public string EffectKey{get;private set;}=string.Empty; public DateTimeOffset OccurredAtUtc{get;private set;}
}

public sealed class WorkflowBlocker : VersionedEntity
{
    private WorkflowBlocker() { }
    public WorkflowBlocker(
        Guid id, Guid? instanceId, string sourceType, Guid sourceId,
        string blockerCode, string message, DateTimeOffset now)
    {
        Id = id;
        WorkflowInstanceId = instanceId;
        SourceType = sourceType;
        SourceId = sourceId;
        BlockerCode = blockerCode;
        Message = message;
        Status = "Open";
        CreatedAtUtc = now;
    }
    public Guid? WorkflowInstanceId { get; private set; }
    public string SourceType { get; private set; } = string.Empty;
    public Guid SourceId { get; private set; }
    public string BlockerCode { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string Status { get; private set; } = "Open";
    public string? ResolutionReference { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public void Resolve(string reference, DateTimeOffset now)
    {
        if (Status == "Resolved") return;
        Status = "Resolved";
        ResolutionReference = string.IsNullOrWhiteSpace(reference)
            ? "reconciled"
            : reference.Trim();
        ResolvedAtUtc = now;
        Touch();
    }
}

public sealed class ApprovalTask : VersionedEntity
{
    private ApprovalTask() { }
    public ApprovalTask(Guid id,string sourceType,Guid sourceId,long sourceVersion,string stage,Guid requesterId,Guid? assigneeId,string permission,Guid scopeVersionId,DateTimeOffset opened,DateTimeOffset due){Id=id;SourceType=sourceType;SourceId=sourceId;SourceVersion=sourceVersion;Stage=stage;RequesterEmployeeId=requesterId;AssigneeEmployeeId=assigneeId;RequiredPermission=permission;ScopeVersionId=scopeVersionId;TaskStatus=ApprovalTaskStatus.Open;OpenedAtUtc=opened;DueAtUtc=due;}
    public string SourceType{get;private set;}=string.Empty; public Guid SourceId{get;private set;} public long SourceVersion{get;private set;} public string Stage{get;private set;}=string.Empty; public string TaskStatus{get;private set;}=ApprovalTaskStatus.Open; public Guid RequesterEmployeeId{get;private set;} public Guid? AssigneeEmployeeId{get;private set;} public string RequiredPermission{get;private set;}=string.Empty; public Guid ScopeVersionId{get;private set;} public DateTimeOffset OpenedAtUtc{get;private set;} public DateTimeOffset DueAtUtc{get;private set;} public DateTimeOffset? CompletedAtUtc{get;private set;}
    public void Sync(long sourceVersion,string status,DateTimeOffset now){SourceVersion=sourceVersion;TaskStatus=status;if(status is ApprovalTaskStatus.Completed or ApprovalTaskStatus.Cancelled)CompletedAtUtc=now;Touch();}
}

public sealed class ApprovalTaskEvent : Entity
{
    private ApprovalTaskEvent() { }
    public ApprovalTaskEvent(Guid id,Guid taskId,string eventType,Guid actorId,long sourceVersion,string correlationId,DateTimeOffset now){Id=id;ApprovalTaskId=taskId;EventType=eventType;ActorId=actorId;SourceVersion=sourceVersion;CorrelationId=correlationId;OccurredAtUtc=now;}
    public Guid ApprovalTaskId{get;private set;} public string EventType{get;private set;}=string.Empty; public Guid ActorId{get;private set;} public long SourceVersion{get;private set;} public string CorrelationId{get;private set;}=string.Empty; public DateTimeOffset OccurredAtUtc{get;private set;}
}
