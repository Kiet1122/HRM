using Hrm.Domain.Access;
using Hrm.Domain.Calendar;
using Hrm.Domain.Attendance;
using Hrm.Domain.Employees;
using Hrm.Domain.History;
using Hrm.Domain.Leave;
using Hrm.Domain.Organization;
using Hrm.Domain.Notifications;
using Hrm.Domain.Reporting;
using Hrm.Domain.Policy;
using Hrm.Domain.Payroll;
using Hrm.Domain.Workflow;
using Hrm.Domain.Analytics;
using PolicyEntity = Hrm.Domain.Policy.Policy;

namespace Hrm.Application.Abstractions;

public interface IHrmDbContext
{
    IQueryable<FictionalIdentity> Identities { get; }
    IQueryable<AccessContextAssignment> AccessContexts { get; }
    IQueryable<OrganizationNode> OrganizationNodes { get; }
    IQueryable<OrganizationStructureAssignment> OrganizationStructureAssignments { get; }
    IQueryable<OrganizationScopeNode> OrganizationScopeNodes { get; }
    IQueryable<DirectManagerAssignment> ManagerAssignments { get; }
    IQueryable<EmployeeOrganizationAssignment> OrganizationAssignments { get; }
    IQueryable<OrganizationLeaderAssignment> LeaderAssignments { get; }
    IQueryable<EmployeeRecord> Employees { get; }
    IQueryable<JobPosition> JobPositions { get; }
    IQueryable<EmployeePositionAssignment> PositionAssignments { get; }
    IQueryable<AttendancePeriod> AttendancePeriods { get; }
    IQueryable<ScheduledAttendanceDay> ScheduledAttendanceDays { get; }
    IQueryable<AttendanceRecord> AttendanceRecords { get; }
    IQueryable<AttendancePunch> AttendancePunches { get; }
    IQueryable<AttendanceException> AttendanceExceptions { get; }
    IQueryable<AttendanceAdjustment> AttendanceAdjustments { get; }
    IQueryable<AttendanceExceptionDecision> AttendanceExceptionDecisions { get; }
    IQueryable<AttendanceVerificationSession> AttendanceVerificationSessions { get; }
    IQueryable<WorkShift> WorkShifts { get; }
    IQueryable<WorkShiftVersion> WorkShiftVersions { get; }
    IQueryable<BlockShiftSchedule> BlockShiftSchedules { get; }
    IQueryable<BlockShiftScheduleDay> BlockShiftScheduleDays { get; }
    IQueryable<LeaveRequest> LeaveRequests { get; }
    IQueryable<LeaveBalance> LeaveBalances { get; }
    IQueryable<LeaveDecision> LeaveDecisions { get; }
    IQueryable<LeaveBalanceLedger> LeaveBalanceLedger { get; }
    IQueryable<LeavePolicyVersion> LeavePolicyVersions { get; }
    IQueryable<LeaveWorkflowVersion> LeaveWorkflowVersions { get; }
    IQueryable<ActivityHistoryEntry> ActivityHistory { get; }
    IQueryable<PermissionProfile> PermissionProfiles { get; }
    IQueryable<PermissionProfileEntry> PermissionProfileEntries { get; }
    IQueryable<PermissionCatalogEntry> PermissionCatalog { get; }
    IQueryable<OrganizationScopeVersion> OrganizationScopeVersions { get; }
    IQueryable<IdempotencyRecord> IdempotencyRecords { get; }
    IQueryable<PolicyEntity> Policies { get; }
    IQueryable<PolicyVersion> PolicyVersions { get; }
    IQueryable<PolicyParameter> PolicyParameters { get; }
    IQueryable<PolicyScope> PolicyScopes { get; }
    IQueryable<BusinessCalendar> BusinessCalendars { get; }
    IQueryable<BusinessCalendarVersion> BusinessCalendarVersions { get; }
    IQueryable<CalendarDayOverride> CalendarDayOverrides { get; }
    IQueryable<PayrollComponentDefinition> PayrollComponentDefinitions { get; }
    IQueryable<FormulaDefinition> FormulaDefinitions { get; }
    IQueryable<FormulaVersion> FormulaVersions { get; }
    IQueryable<FormulaVariableBinding> FormulaVariableBindings { get; }
    IQueryable<CompensationProfile> CompensationProfiles { get; }
    IQueryable<CompensationProfileVersion> CompensationProfileVersions { get; }
    IQueryable<RecurringCompensationItem> RecurringCompensationItems { get; }
    IQueryable<PayrollPeriod> PayrollPeriods { get; }
    IQueryable<PayrollSourceManifest> PayrollSourceManifests { get; }
    IQueryable<PayrollEmployeeSnapshot> PayrollEmployeeSnapshots { get; }
    IQueryable<PayrollCalculation> PayrollCalculations { get; }
    IQueryable<PayrollLineItem> PayrollLineItems { get; }
    IQueryable<PayrollIssue> PayrollIssues { get; }
    IQueryable<PayslipVersion> PayslipVersions { get; }
    IQueryable<PayslipRecord> PayslipRecords { get; }
    IQueryable<OvertimeRequest> OvertimeRequests { get; }
    IQueryable<WorkflowDefinition> WorkflowDefinitions { get; }
    IQueryable<WorkflowVersion> WorkflowVersions { get; }
    IQueryable<WorkflowStepDefinition> WorkflowSteps { get; }
    IQueryable<WorkflowInstance> WorkflowInstances { get; }
    IQueryable<WorkflowTransition> WorkflowTransitions { get; }
    IQueryable<WorkflowBlocker> WorkflowBlockers { get; }
    IQueryable<ApprovalTask> ApprovalTasks { get; }
    IQueryable<ApprovalTaskEvent> ApprovalTaskEvents { get; }
    IQueryable<Notification> Notifications { get; }
    IQueryable<NotificationDelivery> NotificationDeliveries { get; }
    IQueryable<NotificationTemplate> NotificationTemplates { get; }
    IQueryable<NotificationOutboxMessage> NotificationOutboxMessages { get; }
    IQueryable<NotificationDeadLetter> NotificationDeadLetters { get; }
    IQueryable<MetricDefinition> MetricDefinitions { get; }
    IQueryable<ReportDefinition> ReportDefinitions { get; }
    IQueryable<ReportRun> ReportRuns { get; }
    IQueryable<ReportExportFile> ReportExportFiles { get; }
    IQueryable<AiUseCaseDefinition> AiUseCases { get; }
    IQueryable<AiModelVersion> AiModelVersions { get; }
    IQueryable<AiAnalysisRun> AiAnalysisRuns { get; }
    IQueryable<AiInsight> AiInsights { get; }
    IQueryable<AiReviewFeedback> AiReviewFeedback { get; }
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
