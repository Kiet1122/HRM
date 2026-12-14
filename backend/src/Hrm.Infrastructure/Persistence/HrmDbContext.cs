using Hrm.Application.Abstractions;
using Hrm.Domain.Access;
using Hrm.Domain.Attendance;
using Hrm.Domain.Approvals;
using Hrm.Domain.Calendar;
using Hrm.Domain.Employees;
using Hrm.Domain.History;
using Hrm.Domain.Leave;
using Hrm.Domain.Organization;
using Hrm.Domain.Notifications;
using Hrm.Domain.Reporting;
using Hrm.Domain.Analytics;
using Hrm.Domain.Payroll;
using Hrm.Domain.Workflow;
using Hrm.Domain.Policy;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Infrastructure.Persistence;

public sealed class HrmDbContext(DbContextOptions<HrmDbContext> options)
    : DbContext(options), IHrmDbContext
{
    public DbSet<FictionalIdentity> IdentitiesSet => Set<FictionalIdentity>();
    public DbSet<PermissionCatalogEntry> PermissionCatalog => Set<PermissionCatalogEntry>();
    public DbSet<PermissionProfile> PermissionProfiles => Set<PermissionProfile>();
    public DbSet<PermissionProfileEntry> PermissionProfileEntries => Set<PermissionProfileEntry>();
    public DbSet<AccessContextAssignment> AccessContextsSet => Set<AccessContextAssignment>();
    public DbSet<OrganizationNode> OrganizationNodesSet => Set<OrganizationNode>();
    public DbSet<OrganizationStructureAssignment> OrganizationStructureAssignmentsSet => Set<OrganizationStructureAssignment>();
    public DbSet<OrganizationScopeVersion> OrganizationScopeVersions => Set<OrganizationScopeVersion>();
    public DbSet<OrganizationScopeNode> OrganizationScopeNodesSet => Set<OrganizationScopeNode>();
    public DbSet<DirectManagerAssignment> ManagerAssignmentsSet => Set<DirectManagerAssignment>();
    public DbSet<EmployeeOrganizationAssignment> OrganizationAssignmentsSet => Set<EmployeeOrganizationAssignment>();
    public DbSet<OrganizationLeaderAssignment> LeaderAssignmentsSet => Set<OrganizationLeaderAssignment>();
    public DbSet<EmployeeRecord> EmployeesSet => Set<EmployeeRecord>();
    public DbSet<JobPosition> JobPositions => Set<JobPosition>();
    public DbSet<EmployeePositionAssignment> PositionAssignmentsSet => Set<EmployeePositionAssignment>();
    public DbSet<AttendancePeriod> AttendancePeriodsSet => Set<AttendancePeriod>();
    public DbSet<ScheduledAttendanceDay> ScheduledAttendanceDaysSet => Set<ScheduledAttendanceDay>();
    public DbSet<AttendanceRecord> AttendanceRecordsSet => Set<AttendanceRecord>();
    public DbSet<AttendancePunch> AttendancePunchesSet => Set<AttendancePunch>();
    public DbSet<AttendanceException> AttendanceExceptionsSet => Set<AttendanceException>();
    public DbSet<AttendanceAdjustment> AttendanceAdjustments => Set<AttendanceAdjustment>();
    public DbSet<AttendanceExceptionDecision> AttendanceExceptionDecisionsSet =>
        Set<AttendanceExceptionDecision>();
    public DbSet<AttendanceVerificationSession> AttendanceVerificationSessionsSet =>
        Set<AttendanceVerificationSession>();
    public DbSet<WorkShift> WorkShiftsSet => Set<WorkShift>();
    public DbSet<WorkShiftVersion> WorkShiftVersions => Set<WorkShiftVersion>();
    public DbSet<BlockShiftSchedule> BlockShiftSchedules => Set<BlockShiftSchedule>();
    public DbSet<BlockShiftScheduleDay> BlockShiftScheduleDays => Set<BlockShiftScheduleDay>();
    public DbSet<LeaveRequest> LeaveRequestsSet => Set<LeaveRequest>();
    public DbSet<LeaveDecision> LeaveDecisions => Set<LeaveDecision>();
    public DbSet<LeaveBalance> LeaveBalancesSet => Set<LeaveBalance>();
    public DbSet<LeaveBalanceLedger> LeaveBalanceLedger => Set<LeaveBalanceLedger>();
    public DbSet<LeavePolicyVersion> LeavePolicyVersionsSet => Set<LeavePolicyVersion>();
    public DbSet<LeaveWorkflowVersion> LeaveWorkflowVersionsSet => Set<LeaveWorkflowVersion>();
    public DbSet<ActivityHistoryEntry> ActivityHistorySet => Set<ActivityHistoryEntry>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<PayslipRecord> PayslipRecords => Set<PayslipRecord>();
    public DbSet<OvertimeRequest> OvertimeRequestsSet => Set<OvertimeRequest>();
    public DbSet<HrApprovalRequest> HrApprovalRequests => Set<HrApprovalRequest>();
    public DbSet<Policy> PoliciesSet => Set<Policy>();
    public DbSet<PolicyVersion> PolicyVersionsSet => Set<PolicyVersion>();
    public DbSet<PolicyParameter> PolicyParametersSet => Set<PolicyParameter>();
    public DbSet<PolicyScope> PolicyScopesSet => Set<PolicyScope>();
    public DbSet<BusinessCalendar> BusinessCalendarsSet => Set<BusinessCalendar>();
    public DbSet<BusinessCalendarVersion> BusinessCalendarVersionsSet => Set<BusinessCalendarVersion>();
    public DbSet<CalendarDayOverride> CalendarDayOverridesSet => Set<CalendarDayOverride>();
    public DbSet<PayrollComponentDefinition> PayrollComponentDefinitionsSet => Set<PayrollComponentDefinition>();
    public DbSet<FormulaDefinition> FormulaDefinitionsSet => Set<FormulaDefinition>();
    public DbSet<FormulaVersion> FormulaVersionsSet => Set<FormulaVersion>();
    public DbSet<FormulaVariableBinding> FormulaVariableBindingsSet => Set<FormulaVariableBinding>();
    public DbSet<CompensationProfile> CompensationProfilesSet => Set<CompensationProfile>();
    public DbSet<CompensationProfileVersion> CompensationProfileVersionsSet => Set<CompensationProfileVersion>();
    public DbSet<RecurringCompensationItem> RecurringCompensationItemsSet => Set<RecurringCompensationItem>();
    public DbSet<PayrollPeriod> PayrollPeriodsSet => Set<PayrollPeriod>();
    public DbSet<PayrollSourceManifest> PayrollSourceManifestsSet => Set<PayrollSourceManifest>();
    public DbSet<PayrollEmployeeSnapshot> PayrollEmployeeSnapshotsSet => Set<PayrollEmployeeSnapshot>();
    public DbSet<PayrollCalculation> PayrollCalculationsSet => Set<PayrollCalculation>();
    public DbSet<PayrollLineItem> PayrollLineItemsSet => Set<PayrollLineItem>();
    public DbSet<PayrollIssue> PayrollIssuesSet => Set<PayrollIssue>();
    public DbSet<PayslipVersion> PayslipVersionsSet => Set<PayslipVersion>();
    public DbSet<WorkflowDefinition> WorkflowDefinitionsSet => Set<WorkflowDefinition>();
    public DbSet<WorkflowVersion> WorkflowVersionsSet => Set<WorkflowVersion>();
    public DbSet<WorkflowStepDefinition> WorkflowStepsSet => Set<WorkflowStepDefinition>();
    public DbSet<WorkflowInstance> WorkflowInstancesSet => Set<WorkflowInstance>();
    public DbSet<WorkflowTransition> WorkflowTransitionsSet => Set<WorkflowTransition>();
    public DbSet<WorkflowBlocker> WorkflowBlockersSet => Set<WorkflowBlocker>();
    public DbSet<ApprovalTask> ApprovalTasksSet => Set<ApprovalTask>();
    public DbSet<ApprovalTaskEvent> ApprovalTaskEventsSet => Set<ApprovalTaskEvent>();
    public DbSet<Notification> NotificationsSet => Set<Notification>();
    public DbSet<NotificationDelivery> NotificationDeliveriesSet => Set<NotificationDelivery>();
    public DbSet<NotificationTemplate> NotificationTemplatesSet => Set<NotificationTemplate>();
    public DbSet<NotificationOutboxMessage> NotificationOutboxMessagesSet => Set<NotificationOutboxMessage>();
    public DbSet<NotificationDeadLetter> NotificationDeadLettersSet => Set<NotificationDeadLetter>();
    public DbSet<MetricDefinition> MetricDefinitionsSet => Set<MetricDefinition>();
    public DbSet<ReportDefinition> ReportDefinitionsSet => Set<ReportDefinition>();
    public DbSet<ReportRun> ReportRunsSet => Set<ReportRun>();
    public DbSet<ReportExportFile> ReportExportFilesSet => Set<ReportExportFile>();
    public DbSet<AiUseCaseDefinition> AiUseCasesSet => Set<AiUseCaseDefinition>();
    public DbSet<AiModelVersion> AiModelVersionsSet => Set<AiModelVersion>();
    public DbSet<AiAnalysisRun> AiAnalysisRunsSet => Set<AiAnalysisRun>();
    public DbSet<AiInsight> AiInsightsSet => Set<AiInsight>();
    public DbSet<AiReviewFeedback> AiReviewFeedbackSet => Set<AiReviewFeedback>();

    IQueryable<FictionalIdentity> IHrmDbContext.Identities => IdentitiesSet;
    IQueryable<AccessContextAssignment> IHrmDbContext.AccessContexts => AccessContextsSet;
    IQueryable<OrganizationNode> IHrmDbContext.OrganizationNodes => OrganizationNodesSet;
    IQueryable<OrganizationStructureAssignment> IHrmDbContext.OrganizationStructureAssignments => OrganizationStructureAssignmentsSet;
    IQueryable<OrganizationScopeNode> IHrmDbContext.OrganizationScopeNodes => OrganizationScopeNodesSet;
    IQueryable<DirectManagerAssignment> IHrmDbContext.ManagerAssignments => ManagerAssignmentsSet;
    IQueryable<EmployeeOrganizationAssignment> IHrmDbContext.OrganizationAssignments => OrganizationAssignmentsSet;
    IQueryable<OrganizationLeaderAssignment> IHrmDbContext.LeaderAssignments => LeaderAssignmentsSet;
    IQueryable<EmployeeRecord> IHrmDbContext.Employees => EmployeesSet;
    IQueryable<JobPosition> IHrmDbContext.JobPositions => JobPositions;
    IQueryable<EmployeePositionAssignment> IHrmDbContext.PositionAssignments => PositionAssignmentsSet;
    IQueryable<AttendancePeriod> IHrmDbContext.AttendancePeriods => AttendancePeriodsSet;
    IQueryable<ScheduledAttendanceDay> IHrmDbContext.ScheduledAttendanceDays => ScheduledAttendanceDaysSet;
    IQueryable<AttendanceRecord> IHrmDbContext.AttendanceRecords => AttendanceRecordsSet;
    IQueryable<AttendancePunch> IHrmDbContext.AttendancePunches => AttendancePunchesSet;
    IQueryable<AttendanceException> IHrmDbContext.AttendanceExceptions => AttendanceExceptionsSet;
    IQueryable<AttendanceAdjustment> IHrmDbContext.AttendanceAdjustments => AttendanceAdjustments;
    IQueryable<AttendanceExceptionDecision> IHrmDbContext.AttendanceExceptionDecisions =>
        AttendanceExceptionDecisionsSet;
    IQueryable<AttendanceVerificationSession> IHrmDbContext.AttendanceVerificationSessions =>
        AttendanceVerificationSessionsSet;
    IQueryable<WorkShift> IHrmDbContext.WorkShifts => WorkShiftsSet;
    IQueryable<WorkShiftVersion> IHrmDbContext.WorkShiftVersions => WorkShiftVersions;
    IQueryable<BlockShiftSchedule> IHrmDbContext.BlockShiftSchedules => BlockShiftSchedules;
    IQueryable<BlockShiftScheduleDay> IHrmDbContext.BlockShiftScheduleDays => BlockShiftScheduleDays;
    IQueryable<LeaveRequest> IHrmDbContext.LeaveRequests => LeaveRequestsSet;
    IQueryable<LeaveBalance> IHrmDbContext.LeaveBalances => LeaveBalancesSet;
    IQueryable<LeaveDecision> IHrmDbContext.LeaveDecisions => LeaveDecisions;
    IQueryable<LeaveBalanceLedger> IHrmDbContext.LeaveBalanceLedger => LeaveBalanceLedger;
    IQueryable<LeavePolicyVersion> IHrmDbContext.LeavePolicyVersions => LeavePolicyVersionsSet;
    IQueryable<LeaveWorkflowVersion> IHrmDbContext.LeaveWorkflowVersions => LeaveWorkflowVersionsSet;
    IQueryable<ActivityHistoryEntry> IHrmDbContext.ActivityHistory => ActivityHistorySet;
    IQueryable<PermissionProfile> IHrmDbContext.PermissionProfiles => PermissionProfiles;
    IQueryable<PermissionProfileEntry> IHrmDbContext.PermissionProfileEntries => PermissionProfileEntries;
    IQueryable<PermissionCatalogEntry> IHrmDbContext.PermissionCatalog => PermissionCatalog;
    IQueryable<OrganizationScopeVersion> IHrmDbContext.OrganizationScopeVersions => OrganizationScopeVersions;
    IQueryable<IdempotencyRecord> IHrmDbContext.IdempotencyRecords => IdempotencyRecords;
    IQueryable<Policy> IHrmDbContext.Policies => PoliciesSet;
    IQueryable<PolicyVersion> IHrmDbContext.PolicyVersions => PolicyVersionsSet;
    IQueryable<PolicyParameter> IHrmDbContext.PolicyParameters => PolicyParametersSet;
    IQueryable<PolicyScope> IHrmDbContext.PolicyScopes => PolicyScopesSet;
    IQueryable<BusinessCalendar> IHrmDbContext.BusinessCalendars => BusinessCalendarsSet;
    IQueryable<BusinessCalendarVersion> IHrmDbContext.BusinessCalendarVersions => BusinessCalendarVersionsSet;
    IQueryable<CalendarDayOverride> IHrmDbContext.CalendarDayOverrides => CalendarDayOverridesSet;
    IQueryable<PayrollComponentDefinition> IHrmDbContext.PayrollComponentDefinitions => PayrollComponentDefinitionsSet;
    IQueryable<FormulaDefinition> IHrmDbContext.FormulaDefinitions => FormulaDefinitionsSet;
    IQueryable<FormulaVersion> IHrmDbContext.FormulaVersions => FormulaVersionsSet;
    IQueryable<FormulaVariableBinding> IHrmDbContext.FormulaVariableBindings => FormulaVariableBindingsSet;
    IQueryable<CompensationProfile> IHrmDbContext.CompensationProfiles => CompensationProfilesSet;
    IQueryable<CompensationProfileVersion> IHrmDbContext.CompensationProfileVersions => CompensationProfileVersionsSet;
    IQueryable<RecurringCompensationItem> IHrmDbContext.RecurringCompensationItems => RecurringCompensationItemsSet;
    IQueryable<PayrollPeriod> IHrmDbContext.PayrollPeriods => PayrollPeriodsSet;
    IQueryable<PayrollSourceManifest> IHrmDbContext.PayrollSourceManifests => PayrollSourceManifestsSet;
    IQueryable<PayrollEmployeeSnapshot> IHrmDbContext.PayrollEmployeeSnapshots => PayrollEmployeeSnapshotsSet;
    IQueryable<PayrollCalculation> IHrmDbContext.PayrollCalculations => PayrollCalculationsSet;
    IQueryable<PayrollLineItem> IHrmDbContext.PayrollLineItems => PayrollLineItemsSet;
    IQueryable<PayrollIssue> IHrmDbContext.PayrollIssues => PayrollIssuesSet;
    IQueryable<PayslipVersion> IHrmDbContext.PayslipVersions => PayslipVersionsSet;
    IQueryable<PayslipRecord> IHrmDbContext.PayslipRecords => PayslipRecords;
    IQueryable<OvertimeRequest> IHrmDbContext.OvertimeRequests => OvertimeRequestsSet;
    IQueryable<WorkflowDefinition> IHrmDbContext.WorkflowDefinitions => WorkflowDefinitionsSet;
    IQueryable<WorkflowVersion> IHrmDbContext.WorkflowVersions => WorkflowVersionsSet;
    IQueryable<WorkflowStepDefinition> IHrmDbContext.WorkflowSteps => WorkflowStepsSet;
    IQueryable<WorkflowInstance> IHrmDbContext.WorkflowInstances => WorkflowInstancesSet;
    IQueryable<WorkflowTransition> IHrmDbContext.WorkflowTransitions => WorkflowTransitionsSet;
    IQueryable<WorkflowBlocker> IHrmDbContext.WorkflowBlockers => WorkflowBlockersSet;
    IQueryable<ApprovalTask> IHrmDbContext.ApprovalTasks => ApprovalTasksSet;
    IQueryable<ApprovalTaskEvent> IHrmDbContext.ApprovalTaskEvents => ApprovalTaskEventsSet;
    IQueryable<Notification> IHrmDbContext.Notifications => NotificationsSet;
    IQueryable<NotificationDelivery> IHrmDbContext.NotificationDeliveries => NotificationDeliveriesSet;
    IQueryable<NotificationTemplate> IHrmDbContext.NotificationTemplates => NotificationTemplatesSet;
    IQueryable<NotificationOutboxMessage> IHrmDbContext.NotificationOutboxMessages => NotificationOutboxMessagesSet;
    IQueryable<NotificationDeadLetter> IHrmDbContext.NotificationDeadLetters => NotificationDeadLettersSet;
    IQueryable<MetricDefinition> IHrmDbContext.MetricDefinitions => MetricDefinitionsSet;
    IQueryable<ReportDefinition> IHrmDbContext.ReportDefinitions => ReportDefinitionsSet;
    IQueryable<ReportRun> IHrmDbContext.ReportRuns => ReportRunsSet;
    IQueryable<ReportExportFile> IHrmDbContext.ReportExportFiles => ReportExportFilesSet;
    IQueryable<AiUseCaseDefinition> IHrmDbContext.AiUseCases => AiUseCasesSet;
    IQueryable<AiModelVersion> IHrmDbContext.AiModelVersions => AiModelVersionsSet;
    IQueryable<AiAnalysisRun> IHrmDbContext.AiAnalysisRuns => AiAnalysisRunsSet;
    IQueryable<AiInsight> IHrmDbContext.AiInsights => AiInsightsSet;
    IQueryable<AiReviewFeedback> IHrmDbContext.AiReviewFeedback => AiReviewFeedbackSet;

    void IHrmDbContext.Add<T>(T entity) => Set<T>().Add(entity);
    void IHrmDbContext.Remove<T>(T entity) => Set<T>().Remove(entity);

    async Task<T> IHrmDbContext.ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            var result = await operation(cancellationToken);
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("hrm");
        ConfigureAccess(modelBuilder);
        ConfigureOrganization(modelBuilder);
        ConfigureEmployees(modelBuilder);
        ConfigureAttendance(modelBuilder);
        ConfigureLeave(modelBuilder);
        ConfigureHistory(modelBuilder);
        ConfigurePayroll(modelBuilder);
        ConfigurePolicies(modelBuilder);
        ConfigureApprovals(modelBuilder);
        ConfigureCalendar(modelBuilder);
        ConfigureFormula(modelBuilder);
        ConfigureCompensation(modelBuilder);
        ConfigureWorkflow(modelBuilder);
    }

    private static void ConfigureWorkflow(ModelBuilder b)
    {
        b.Entity<WorkflowDefinition>(e=>{e.ToTable("WorkflowDefinition");e.HasKey(x=>x.Id);e.Property(x=>x.Code).HasMaxLength(64);e.Property(x=>x.Name).HasMaxLength(160);e.Property(x=>x.SourceType).HasMaxLength(40);e.Property(x=>x.Description).HasMaxLength(500);e.Property(x=>x.ScopeType).HasMaxLength(24);e.Property(x=>x.CreatedBy).HasMaxLength(80);e.Property(x=>x.UpdatedBy).HasMaxLength(80);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>x.Code).IsUnique();e.HasIndex(x=>x.SourceType);});
        b.Entity<WorkflowVersion>(e=>{e.ToTable("WorkflowVersion",t=>{t.HasCheckConstraint("CK_WorkflowVersion_Date","[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");t.HasCheckConstraint("CK_WorkflowVersion_Lifecycle","[LifecycleStatus] IN ('Draft','Validated','Approved','Active','Inactive','Expired','Cancelled')");});e.HasKey(x=>x.Id);e.Property(x=>x.LifecycleStatus).HasMaxLength(24);e.Property(x=>x.RouteTemplateCode).HasMaxLength(64);e.Property(x=>x.ChangeReason).HasMaxLength(500);e.Property(x=>x.Checksum).HasMaxLength(128);e.Property(x=>x.CreatedBy).HasMaxLength(80);e.Property(x=>x.UpdatedBy).HasMaxLength(80);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.WorkflowDefinitionId,x.VersionNumber}).IsUnique();e.HasIndex(x=>new{x.LifecycleStatus,x.EffectiveFrom,x.EffectiveTo});e.HasOne<WorkflowDefinition>().WithMany().HasForeignKey(x=>x.WorkflowDefinitionId).OnDelete(DeleteBehavior.Restrict);e.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x=>x.PreviousVersionId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<WorkflowStepDefinition>(e=>{e.ToTable("WorkflowStepDefinition");e.HasKey(x=>x.Id);e.Property(x=>x.StepCode).HasMaxLength(64);e.Property(x=>x.ActorResolverType).HasMaxLength(40);e.Property(x=>x.AllowedActions).HasMaxLength(200);e.Property(x=>x.EscalationTarget).HasMaxLength(40);e.HasIndex(x=>new{x.WorkflowVersionId,x.Sequence}).IsUnique();e.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x=>x.WorkflowVersionId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<WorkflowInstance>(e=>{e.ToTable("WorkflowInstance");e.HasKey(x=>x.Id);e.Property(x=>x.SourceType).HasMaxLength(40);e.Property(x=>x.CurrentStepCode).HasMaxLength(64);e.Property(x=>x.RuntimeStatus).HasMaxLength(24);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.SourceType,x.SourceId}).IsUnique().HasFilter("[RuntimeStatus] IN ('Running','Blocked')");e.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x=>x.WorkflowVersionId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<WorkflowTransition>(e=>{e.ToTable("WorkflowTransition");e.HasKey(x=>x.Id);e.Property(x=>x.FromStep).HasMaxLength(64);e.Property(x=>x.ToStep).HasMaxLength(64);e.Property(x=>x.Action).HasMaxLength(40);e.Property(x=>x.EffectKey).HasMaxLength(128);e.HasIndex(x=>x.EffectKey).IsUnique();e.HasIndex(x=>new{x.WorkflowInstanceId,x.Sequence}).IsUnique();e.HasOne<WorkflowInstance>().WithMany().HasForeignKey(x=>x.WorkflowInstanceId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<WorkflowBlocker>(e=>{e.ToTable("WorkflowBlocker");e.HasKey(x=>x.Id);e.Property(x=>x.SourceType).HasMaxLength(40).IsRequired();e.Property(x=>x.BlockerCode).HasMaxLength(80).IsRequired();e.Property(x=>x.Message).HasMaxLength(500).IsRequired();e.Property(x=>x.Status).HasMaxLength(16).IsRequired();e.Property(x=>x.ResolutionReference).HasMaxLength(160);e.Property(x=>x.Version).IsConcurrencyToken();e.ToTable(t=>t.HasCheckConstraint("CK_WorkflowBlocker_Status","[Status] IN ('Open','Resolved')"));e.HasIndex(x=>new{x.SourceType,x.SourceId,x.BlockerCode}).IsUnique().HasFilter("[Status] = 'Open'");e.HasOne<WorkflowInstance>().WithMany().HasForeignKey(x=>x.WorkflowInstanceId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<ApprovalTask>(e=>{e.ToTable("ApprovalTask",t=>t.HasCheckConstraint("CK_ApprovalTask_Status","[TaskStatus] IN ('Open','WaitingForRequester','Completed','Cancelled','Expired')"));e.HasKey(x=>x.Id);e.Property(x=>x.SourceType).HasMaxLength(40);e.Property(x=>x.Stage).HasMaxLength(40);e.Property(x=>x.TaskStatus).HasMaxLength(32);e.Property(x=>x.RequiredPermission).HasMaxLength(100);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.SourceType,x.SourceId,x.Stage}).IsUnique().HasFilter("[TaskStatus] IN ('Open','WaitingForRequester')");e.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x=>x.RequesterEmployeeId).OnDelete(DeleteBehavior.Restrict);e.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x=>x.AssigneeEmployeeId).OnDelete(DeleteBehavior.Restrict);e.HasOne<OrganizationScopeVersion>().WithMany().HasForeignKey(x=>x.ScopeVersionId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<ApprovalTaskEvent>(e=>{e.ToTable("ApprovalTaskEvent");e.HasKey(x=>x.Id);e.Property(x=>x.EventType).HasMaxLength(40);e.Property(x=>x.CorrelationId).HasMaxLength(100);e.HasIndex(x=>new{x.ApprovalTaskId,x.OccurredAtUtc});e.HasOne<ApprovalTask>().WithMany().HasForeignKey(x=>x.ApprovalTaskId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<Notification>(e=>{e.ToTable("Notification",t=>t.HasCheckConstraint("CK_Notification_AudienceActor","[AudienceActor] IN ('Employee','Manager','HR','Director','Admin')"));e.HasKey(x=>x.Id);e.Property(x=>x.AudienceActor).HasConversion<string>().HasMaxLength(16).IsRequired();e.Property(x=>x.EventType).HasMaxLength(80).IsRequired();e.Property(x=>x.SourceType).HasMaxLength(40).IsRequired();e.Property(x=>x.TemplateCode).HasMaxLength(80).IsRequired();e.Property(x=>x.Title).HasMaxLength(180).IsRequired();e.Property(x=>x.Body).HasMaxLength(500).IsRequired();e.Property(x=>x.Severity).HasMaxLength(24).IsRequired();e.Property(x=>x.RouteKey).HasMaxLength(80).IsRequired();e.Property(x=>x.RouteParametersJson).HasMaxLength(500).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.EventId,x.RecipientIdentityId,x.AudienceActor,x.TemplateCode,x.TemplateVersion}).IsUnique();e.HasIndex(x=>new{x.RecipientIdentityId,x.AudienceActor,x.ArchivedAtUtc,x.ReadAtUtc,x.CreatedAtUtc});e.HasOne<FictionalIdentity>().WithMany().HasForeignKey(x=>x.RecipientIdentityId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<NotificationDelivery>(e=>{e.ToTable("NotificationDelivery");e.HasKey(x=>x.Id);e.Property(x=>x.Channel).HasMaxLength(20).IsRequired();e.Property(x=>x.Status).HasMaxLength(24).IsRequired();e.Property(x=>x.LastFailureCode).HasMaxLength(80);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.NotificationId,x.Channel}).IsUnique();e.HasOne<Notification>().WithMany().HasForeignKey(x=>x.NotificationId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<NotificationTemplate>(e=>{e.ToTable("NotificationTemplate");e.HasKey(x=>x.Id);e.Property(x=>x.Code).HasMaxLength(80).IsRequired();e.Property(x=>x.EventType).HasMaxLength(80).IsRequired();e.Property(x=>x.TitleTemplate).HasMaxLength(180).IsRequired();e.Property(x=>x.BodyTemplate).HasMaxLength(500).IsRequired();e.Property(x=>x.AllowedVariablesJson).HasMaxLength(1000).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.Checksum).HasMaxLength(128).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.Code,x.TemplateVersion}).IsUnique();});
        b.Entity<NotificationOutboxMessage>(e=>{e.ToTable("NotificationOutboxMessage",t=>t.HasCheckConstraint("CK_NotificationOutboxMessage_AudienceActor","[AudienceActor] IN ('Employee','Manager','HR','Director','Admin')"));e.HasKey(x=>x.Id);e.Property(x=>x.AudienceActor).HasConversion<string>().HasMaxLength(16).IsRequired();e.Property(x=>x.EventType).HasMaxLength(80).IsRequired();e.Property(x=>x.SourceType).HasMaxLength(40).IsRequired();e.Property(x=>x.TemplateCode).HasMaxLength(80).IsRequired();e.Property(x=>x.VariablesJson).HasMaxLength(1000).IsRequired();e.Property(x=>x.Severity).HasMaxLength(24).IsRequired();e.Property(x=>x.RouteKey).HasMaxLength(80).IsRequired();e.Property(x=>x.RouteParametersJson).HasMaxLength(500).IsRequired();e.Property(x=>x.CorrelationId).HasMaxLength(100).IsRequired();e.Property(x=>x.Status).HasMaxLength(24).IsRequired();e.Property(x=>x.LastFailureCode).HasMaxLength(80);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.EventId,x.RecipientEmployeeId,x.AudienceActor,x.TemplateCode}).IsUnique();e.HasIndex(x=>new{x.Status,x.NextAttemptAtUtc});e.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x=>x.RecipientEmployeeId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<NotificationDeadLetter>(e=>{e.ToTable("NotificationDeadLetter");e.HasKey(x=>x.Id);e.Property(x=>x.FailureCode).HasMaxLength(80).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>x.OutboxMessageId).IsUnique();e.HasOne<NotificationOutboxMessage>().WithMany().HasForeignKey(x=>x.OutboxMessageId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<MetricDefinition>(e=>{e.ToTable("MetricDefinition");e.HasKey(x=>x.Id);e.Property(x=>x.Code).HasMaxLength(80).IsRequired();e.Property(x=>x.Name).HasMaxLength(160).IsRequired();e.Property(x=>x.SourceOwner).HasMaxLength(40).IsRequired();e.Property(x=>x.Grain).HasMaxLength(40).IsRequired();e.Property(x=>x.Unit).HasMaxLength(32).IsRequired();e.Property(x=>x.Sensitivity).HasMaxLength(24).IsRequired();e.Property(x=>x.CalculationSpec).HasMaxLength(1000).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.Checksum).HasMaxLength(128).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.Code,x.DefinitionVersion}).IsUnique();});
        b.Entity<ReportDefinition>(e=>{e.ToTable("ReportDefinition");e.HasKey(x=>x.Id);e.Property(x=>x.Code).HasMaxLength(80).IsRequired();e.Property(x=>x.Name).HasMaxLength(160).IsRequired();e.Property(x=>x.SourceOwner).HasMaxLength(40).IsRequired();e.Property(x=>x.ColumnsJson).HasMaxLength(2000).IsRequired();e.Property(x=>x.FiltersJson).HasMaxLength(1000).IsRequired();e.Property(x=>x.RequiredPermission).HasMaxLength(100).IsRequired();e.Property(x=>x.Sensitivity).HasMaxLength(24).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.Checksum).HasMaxLength(128).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.Code,x.DefinitionVersion}).IsUnique();});
        b.Entity<ReportRun>(e=>{e.ToTable("ReportRun");e.HasKey(x=>x.Id);e.Property(x=>x.Scope).HasMaxLength(40).IsRequired();e.Property(x=>x.FiltersJson).HasMaxLength(2000).IsRequired();e.Property(x=>x.FilterHash).HasMaxLength(128).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.ResultJson).HasColumnType("nvarchar(max)").IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.RequesterIdentityId,x.StartedAtUtc});e.HasOne<ReportDefinition>().WithMany().HasForeignKey(x=>x.ReportDefinitionId).OnDelete(DeleteBehavior.Restrict);e.HasOne<FictionalIdentity>().WithMany().HasForeignKey(x=>x.RequesterIdentityId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<ReportExportFile>(e=>{e.ToTable("ReportExportFile");e.HasKey(x=>x.Id);e.Property(x=>x.Format).HasMaxLength(8).IsRequired();e.Property(x=>x.FileName).HasMaxLength(240).IsRequired();e.Property(x=>x.Content).HasColumnType("varbinary(max)").IsRequired();e.Property(x=>x.Checksum).HasMaxLength(128).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.RequesterIdentityId,x.CreatedAtUtc});e.HasOne<ReportRun>().WithMany().HasForeignKey(x=>x.ReportRunId).OnDelete(DeleteBehavior.Restrict);e.HasOne<FictionalIdentity>().WithMany().HasForeignKey(x=>x.RequesterIdentityId).OnDelete(DeleteBehavior.Restrict);});
        b.Entity<AiUseCaseDefinition>(e=>{e.ToTable("AiUseCaseDefinition");e.HasKey(x=>x.Id);e.Property(x=>x.Code).HasMaxLength(80).IsRequired();e.Property(x=>x.Purpose).HasMaxLength(500).IsRequired();e.Property(x=>x.ModelClass).HasMaxLength(80).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.Checksum).HasMaxLength(128).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.Code,x.DefinitionVersion}).IsUnique();});
        b.Entity<AiModelVersion>(e=>{e.ToTable("AiModelVersion");e.HasKey(x=>x.Id);e.Property(x=>x.Code).HasMaxLength(80).IsRequired();e.Property(x=>x.ModelClass).HasMaxLength(80).IsRequired();e.Property(x=>x.FeatureSchemaVersion).HasMaxLength(40).IsRequired();e.Property(x=>x.Threshold).HasPrecision(8,6);e.Property(x=>x.Contamination).HasPrecision(8,6);e.Property(x=>x.EvalDatasetVersion).HasMaxLength(80).IsRequired();e.Property(x=>x.EvalMetricsJson).HasMaxLength(1000).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.ArtifactHash).HasMaxLength(128).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>new{x.Code,x.ModelVersion}).IsUnique();});
        b.Entity<AiAnalysisRun>(e=>{e.ToTable("AiAnalysisRun");e.HasKey(x=>x.Id);e.Property(x=>x.Scope).HasMaxLength(40).IsRequired();e.Property(x=>x.InputSnapshotHash).HasMaxLength(128).IsRequired();e.Property(x=>x.SourceWatermarksJson).HasMaxLength(1000).IsRequired();e.Property(x=>x.Status).HasMaxLength(20).IsRequired();e.Property(x=>x.FailureCode).HasMaxLength(80);e.Property(x=>x.Version).IsConcurrencyToken();e.HasOne<AiUseCaseDefinition>().WithMany().HasForeignKey(x=>x.UseCaseId).OnDelete(DeleteBehavior.Restrict);e.HasOne<AiModelVersion>().WithMany().HasForeignKey(x=>x.ModelVersionId).OnDelete(DeleteBehavior.Restrict);e.HasOne<FictionalIdentity>().WithMany().HasForeignKey(x=>x.RequesterIdentityId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.RequesterIdentityId,x.StartedAtUtc});});
        b.Entity<AiInsight>(e=>{e.ToTable("AiInsight");e.HasKey(x=>x.Id);e.Property(x=>x.Category).HasMaxLength(80).IsRequired();e.Property(x=>x.Summary).HasMaxLength(1000).IsRequired();e.Property(x=>x.EvidenceJson).HasMaxLength(2000).IsRequired();e.Property(x=>x.Score).HasPrecision(8,6);e.Property(x=>x.Confidence).HasPrecision(8,6);e.Property(x=>x.Limitations).HasMaxLength(1000).IsRequired();e.Property(x=>x.ReviewStatus).HasMaxLength(24).IsRequired();e.Property(x=>x.Version).IsConcurrencyToken();e.HasOne<AiAnalysisRun>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);e.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x=>x.EmployeeId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.RunId,x.Score});});
        b.Entity<AiReviewFeedback>(e=>{e.ToTable("AiReviewFeedback");e.HasKey(x=>x.Id);e.Property(x=>x.Outcome).HasMaxLength(24).IsRequired();e.Property(x=>x.ReasonCode).HasMaxLength(80).IsRequired();e.HasOne<AiInsight>().WithMany().HasForeignKey(x=>x.InsightId).OnDelete(DeleteBehavior.Restrict);e.HasOne<FictionalIdentity>().WithMany().HasForeignKey(x=>x.ReviewerIdentityId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.InsightId,x.ReviewedAtUtc});});
    }

    private static void ConfigureCompensation(ModelBuilder builder)
    {
        builder.Entity<CompensationProfile>(e=>{e.ToTable("CompensationProfile");e.HasKey(x=>x.Id);e.Property(x=>x.Version).IsConcurrencyToken();e.HasIndex(x=>x.EmployeeId).IsUnique();e.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x=>x.EmployeeId).OnDelete(DeleteBehavior.Restrict);});
        builder.Entity<CompensationProfileVersion>(e=>{e.ToTable("CompensationProfileVersion",t=>{t.HasCheckConstraint("CK_CompensationProfileVersion_Date","[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");t.HasCheckConstraint("CK_CompensationProfileVersion_Amount","[BaseSalaryAmount] >= 0 AND [EmploymentFraction] > 0 AND [EmploymentFraction] <= 1");});e.HasKey(x=>x.Id);e.Property(x=>x.BaseSalaryAmount).HasPrecision(18,2);e.Property(x=>x.EmploymentFraction).HasPrecision(5,4);e.Property(x=>x.CurrencyCode).HasMaxLength(3);e.Property(x=>x.PayFrequency).HasMaxLength(16);e.Property(x=>x.LifecycleStatus).HasMaxLength(16);e.Property(x=>x.ChangeReason).HasMaxLength(500);e.Property(x=>x.Checksum).HasMaxLength(128);e.Property(x=>x.Version).IsConcurrencyToken();e.HasOne<CompensationProfile>().WithMany().HasForeignKey(x=>x.CompensationProfileId).OnDelete(DeleteBehavior.Restrict);e.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x=>x.EmployeeId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.CompensationProfileId,x.VersionNumber}).IsUnique();e.HasIndex(x=>new{x.EmployeeId,x.LifecycleStatus,x.EffectiveFrom,x.EffectiveTo});});
        builder.Entity<RecurringCompensationItem>(e=>{e.ToTable("RecurringCompensationItem");e.HasKey(x=>x.Id);e.Property(x=>x.ComponentCode).HasMaxLength(64);e.Property(x=>x.DisplayName).HasMaxLength(160);e.Property(x=>x.ValueType).HasMaxLength(24);e.Property(x=>x.Value).HasPrecision(18,4);e.Property(x=>x.Unit).HasMaxLength(24);e.HasOne<CompensationProfileVersion>().WithMany().HasForeignKey(x=>x.CompensationProfileVersionId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.CompensationProfileVersionId,x.ComponentCode}).IsUnique();});
    }

    private static void ConfigureFormula(ModelBuilder builder)
    {
        builder.Entity<PayrollComponentDefinition>(entity =>
        {
            entity.ToTable("PayrollComponentDefinition"); entity.HasKey(x=>x.Id);
            entity.Property(x=>x.Code).HasMaxLength(64).IsRequired(); entity.HasIndex(x=>x.Code).IsUnique();
            entity.Property(x=>x.Name).HasMaxLength(160).IsRequired(); entity.Property(x=>x.Category).HasMaxLength(24).IsRequired(); entity.Property(x=>x.OutputUnit).HasMaxLength(24).IsRequired(); entity.Property(x=>x.LifecycleStatus).HasMaxLength(24).IsRequired(); entity.Property(x=>x.Version).IsConcurrencyToken();
        });
        builder.Entity<FormulaDefinition>(entity =>
        {
            entity.ToTable("FormulaDefinition"); entity.HasKey(x=>x.Id); entity.Property(x=>x.Code).HasMaxLength(64).IsRequired(); entity.HasIndex(x=>x.Code).IsUnique(); entity.Property(x=>x.Name).HasMaxLength(160).IsRequired(); entity.Property(x=>x.RuleKey).HasMaxLength(64).IsRequired(); entity.Property(x=>x.Version).IsConcurrencyToken(); entity.HasOne<PayrollComponentDefinition>().WithMany().HasForeignKey(x=>x.PayrollComponentDefinitionId).OnDelete(DeleteBehavior.Restrict); entity.HasIndex(x=>new{x.PayrollComponentDefinitionId,x.RuleKey});
        });
        builder.Entity<FormulaVersion>(entity =>
        {
            entity.ToTable("FormulaVersion", table => { table.HasCheckConstraint("CK_FormulaVersion_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]"); table.HasCheckConstraint("CK_FormulaVersion_Budget", "[OperationBudget] BETWEEN 1 AND 100"); }); entity.HasKey(x=>x.Id); entity.Property(x=>x.TemplateCode).HasMaxLength(64).IsRequired(); entity.Property(x=>x.ExpressionTreeJson).HasColumnType("nvarchar(max)").IsRequired(); entity.Property(x=>x.OutputUnit).HasMaxLength(24).IsRequired(); entity.Property(x=>x.NegativePolicy).HasMaxLength(24).IsRequired(); entity.Property(x=>x.LifecycleStatus).HasMaxLength(24).IsRequired(); entity.Property(x=>x.ChangeReason).HasMaxLength(500).IsRequired(); entity.Property(x=>x.TreeChecksum).HasMaxLength(128); entity.Property(x=>x.Version).IsConcurrencyToken(); entity.HasOne<FormulaDefinition>().WithMany().HasForeignKey(x=>x.FormulaDefinitionId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x=>x.PolicyVersionId).OnDelete(DeleteBehavior.Restrict); entity.HasIndex(x=>new{x.FormulaDefinitionId,x.VersionNumber}).IsUnique(); entity.HasIndex(x=>new{x.LifecycleStatus,x.EffectiveFrom,x.EffectiveTo}); entity.HasIndex(x=>x.PolicyVersionId);
        });
        builder.Entity<FormulaVariableBinding>(entity =>
        {
            entity.ToTable("FormulaVariableBinding"); entity.HasKey(x=>x.Id); entity.Property(x=>x.VariableCode).HasMaxLength(80).IsRequired(); entity.Property(x=>x.SourceType).HasMaxLength(40).IsRequired(); entity.Property(x=>x.Unit).HasMaxLength(24).IsRequired(); entity.Property(x=>x.DefaultValueJson).HasMaxLength(1000); entity.HasOne<FormulaVersion>().WithMany().HasForeignKey(x=>x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict); entity.HasIndex(x=>new{x.FormulaVersionId,x.VariableCode}).IsUnique();
        });
    }

    private static void ConfigureCalendar(ModelBuilder builder)
    {
        builder.Entity<BusinessCalendar>(entity =>
        {
            entity.ToTable("BusinessCalendar"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired(); entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.TimeZoneId).HasMaxLength(64).IsRequired(); entity.Property(x => x.Version).IsConcurrencyToken(); entity.HasIndex(x => x.Code).IsUnique();
        });
        builder.Entity<BusinessCalendarVersion>(entity =>
        {
            entity.ToTable("BusinessCalendarVersion", table => table.HasCheckConstraint("CK_BusinessCalendarVersion_Year", "[Year] BETWEEN 2000 AND 2100"));
            entity.HasKey(x => x.Id); entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16); entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DefaultWorkingWeekJson).HasColumnType("nvarchar(max)").IsRequired(); entity.Property(x => x.Checksum).HasMaxLength(128); entity.Property(x => x.Reason).HasMaxLength(500).IsRequired(); entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.BusinessCalendarId, x.Year, x.VersionNumber }).IsUnique(); entity.HasIndex(x => new { x.BusinessCalendarId, x.Year, x.Status }).HasFilter("[Status] = 'Published'").IsUnique();
            entity.HasOne<BusinessCalendar>().WithMany().HasForeignKey(x => x.BusinessCalendarId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<BusinessCalendarVersion>().WithMany().HasForeignKey(x => x.PreviousVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<CalendarDayOverride>(entity =>
        {
            entity.ToTable("CalendarDayOverride", table => table.HasCheckConstraint("CK_CalendarDayOverride_Makeup", "[DayType] <> 'MakeupWorkingDay' OR [MakeupForDate] IS NOT NULL"));
            entity.HasKey(x => x.Id); entity.Property(x => x.DayType).HasConversion<string>().HasMaxLength(24); entity.Property(x => x.Source).HasConversion<string>().HasMaxLength(24); entity.Property(x => x.Name).HasMaxLength(200).IsRequired(); entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.Version).IsConcurrencyToken(); entity.HasIndex(x => new { x.CalendarVersionId, x.BusinessDate }).IsUnique().HasFilter("[IsRemoved] = 0"); entity.HasOne<BusinessCalendarVersion>().WithMany().HasForeignKey(x => x.CalendarVersionId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAccess(ModelBuilder builder)
    {
        builder.Entity<FictionalIdentity>(entity =>
        {
            entity.ToTable("FictionalIdentity");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DisplayReference).HasMaxLength(120).IsRequired();
            entity.Property(x => x.UserName).HasMaxLength(32);
            entity.Property(x => x.PasswordHash).HasMaxLength(512);
            entity.Property(x => x.LockedReason).HasMaxLength(500);
            entity.Property(x => x.FaceEnrollmentReference).HasMaxLength(160);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.EmployeeId).IsUnique().HasFilter("[EmployeeId] IS NOT NULL");
            entity.HasIndex(x => x.UserName).IsUnique().HasFilter("[UserName] IS NOT NULL");
            entity.HasIndex(x => x.FaceEnrollmentReference).IsUnique().HasFilter("[FaceEnrollmentReference] IS NOT NULL");
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_FictionalIdentity_ProvisionedFields",
                "[UserName] IS NULL OR ([EmployeeId] IS NOT NULL AND [PasswordHash] IS NOT NULL)"));
        });
        builder.Entity<PermissionCatalogEntry>(entity =>
        {
            entity.ToTable("PermissionCatalogEntry");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CanonicalCode).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.CanonicalCode).IsUnique();
            entity.Property(x => x.Lifecycle).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.CapabilityId).HasMaxLength(40);
            entity.Property(x => x.CatalogVersion).HasMaxLength(32);
        });
        builder.Entity<PermissionProfile>(entity =>
        {
            entity.ToTable("PermissionProfile");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(80);
            entity.Property(x => x.CompatibleActor).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Lifecycle).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(x => new { x.Code, x.ProfileVersion }).IsUnique();
            entity.HasMany(x => x.Entries).WithOne().HasForeignKey(x => x.ProfileId);
        });
        builder.Entity<PermissionProfileEntry>(entity =>
        {
            entity.ToTable("PermissionProfileEntry");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.ProfileId, x.PermissionId }).IsUnique();
            entity.HasOne<PermissionCatalogEntry>().WithMany()
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AccessContextAssignment>(entity =>
        {
            entity.ToTable("AccessContextAssignment");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Actor).HasConversion<string>().HasMaxLength(16);
            entity.HasOne<FictionalIdentity>().WithMany()
                .HasForeignKey(x => x.IdentityId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PermissionProfile>().WithMany()
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationNode>().WithMany()
                .HasForeignKey(x => x.OrganizationNodeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationScopeVersion>().WithMany()
                .HasForeignKey(x => x.ScopeVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.IdentityId, x.Revision }).IsUnique();
            entity.HasIndex(x => new { x.IdentityId, x.IsActive })
                .IsUnique()
                .HasFilter("[IsActive] = 1");
        });
    }

    private static void ConfigureOrganization(ModelBuilder builder)
    {
        builder.Entity<OrganizationNode>(entity =>
        {
            entity.ToTable("OrganizationNode", table => table.HasCheckConstraint(
                "CK_OrganizationNode_TypeDepth",
                "[NodeType] IN ('Company','Division','Department','Team','Group') AND [DescriptiveLevel] BETWEEN 0 AND 4"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40);
            entity.Property(x => x.Name).HasMaxLength(160);
            entity.Property(x => x.NodeType).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrganizationStructureAssignment>(entity =>
        {
            entity.ToTable("OrganizationStructureAssignment");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ChangeReason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.OrganizationNodeId, x.EffectiveFrom }).IsUnique();
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.OrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrganizationScopeVersion>(entity =>
        {
            entity.ToTable("OrganizationScopeVersion");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(80);
            entity.Property(x => x.Lifecycle).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(x => new { x.Code, x.Revision }).IsUnique();
            entity.HasMany(x => x.Nodes).WithOne().HasForeignKey(x => x.ScopeVersionId);
        });
        builder.Entity<OrganizationScopeNode>(entity =>
        {
            entity.ToTable("OrganizationScopeNode");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.InclusionType).HasMaxLength(24);
            entity.HasIndex(x => new { x.ScopeVersionId, x.OrganizationNodeId }).IsUnique();
        });
        builder.Entity<DirectManagerAssignment>(entity =>
        {
            entity.ToTable("DirectManagerAssignment", table => table.HasCheckConstraint(
                "CK_DirectManagerAssignment_NotSelf",
                "[EmployeeId] <> [ManagerEmployeeId]"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ChangeReason).HasMaxLength(500);
            entity.HasIndex(x => new { x.EmployeeId, x.Revision }).IsUnique();
            entity.HasIndex(x => new { x.EmployeeId, x.IsCurrent })
                .IsUnique().HasFilter("[IsCurrent] = 1");
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.ManagerEmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<EmployeeOrganizationAssignment>(entity =>
        {
            entity.ToTable("EmployeeOrganizationAssignment", table => table.HasCheckConstraint(
                "CK_EmployeeOrganizationAssignment_DateRange",
                "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ChangeReason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.EmployeeId, x.EffectiveFrom }).IsUnique();
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.OrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrganizationLeaderAssignment>(entity =>
        {
            entity.ToTable("OrganizationLeaderAssignment", table => table.HasCheckConstraint(
                "CK_OrganizationLeaderAssignment_RoleDate",
                "[LeaderRole] IN ('Leader','Deputy') AND ([EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom])"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LeaderRole).HasMaxLength(16).IsRequired();
            entity.Property(x => x.ChangeReason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.OrganizationNodeId, x.LeaderRole, x.EffectiveFrom }).IsUnique();
            entity.HasIndex(x => new { x.OrganizationNodeId, x.LeaderRole })
                .IsUnique()
                .HasFilter("[EffectiveTo] IS NULL");
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.OrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureEmployees(ModelBuilder builder)
    {
        builder.Entity<JobPosition>(entity =>
        {
            entity.ToTable("JobPosition");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.Name).IsUnique();
        });
        builder.Entity<JobPositionHistory>(entity =>
        {
            entity.ToTable("JobPositionHistory");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Transition).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.Property(x => x.ChangedBy).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => new { x.JobPositionId, x.Version });
            entity.HasOne<JobPosition>().WithMany().HasForeignKey(x => x.JobPositionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EmployeeRecord>(entity =>
        {
            entity.ToTable("EmployeeRecord", table => table.HasCheckConstraint(
                "CK_EmployeeRecord_StatusDate",
                "[EmploymentStatus] IN ('Active','Inactive') AND ([EmploymentEndDate] IS NULL OR [EmploymentEndDate] >= [EmploymentStartDate])"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EmployeeNumber).HasMaxLength(32);
            entity.Property(x => x.PreferredName).HasMaxLength(120);
            entity.Property(x => x.DisplayName).HasMaxLength(160);
            entity.Property(x => x.WorkEmail).HasMaxLength(254);
            entity.Property(x => x.WorkPhone).HasMaxLength(32);
            entity.Property(x => x.PersonalEmail).HasMaxLength(254);
            entity.Property(x => x.PersonalPhone).HasMaxLength(32);
            entity.Property(x => x.ProfileImageUrl).HasColumnType("nvarchar(max)");
            entity.Property(x => x.JobTitle).HasMaxLength(160);
            entity.Property(x => x.EmploymentType).HasMaxLength(40);
            entity.Property(x => x.WorkLocation).HasMaxLength(160);
            entity.Property(x => x.Gender).HasMaxLength(32);
            entity.Property(x => x.Ethnicity).HasMaxLength(64);
            entity.Property(x => x.EmploymentStatus).HasMaxLength(32);
            entity.Property(x => x.InactiveReason).HasMaxLength(500);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.EmployeeNumber).IsUnique();
            entity.HasIndex(x => x.WorkEmail).IsUnique().HasFilter("[WorkEmail] IS NOT NULL");
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.OrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<EmployeePositionAssignment>(entity =>
        {
            entity.ToTable("EmployeePositionAssignment", table => table.HasCheckConstraint(
                "CK_EmployeePositionAssignment_DateRange",
                "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ChangeReason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.EmployeeId, x.EffectiveFrom }).IsUnique();
            entity.HasIndex(x => x.EmployeeId).IsUnique().HasFilter("[EffectiveTo] IS NULL");
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JobPosition>().WithMany().HasForeignKey(x => x.JobPositionId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAttendance(ModelBuilder builder)
    {
        builder.Entity<WorkShift>(entity =>
        {
            entity.ToTable("WorkShift", "hrm", table =>
            {
                table.HasCheckConstraint("CK_WorkShift_Status", "[Status] IN ('Active','Inactive')");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.Code).IsUnique();
        });
        builder.Entity<WorkShiftVersion>(entity =>
        {
            entity.ToTable("WorkShiftVersion", "hrm", table =>
            {
                table.HasCheckConstraint("CK_WorkShiftVersion_DayOffset", "[EndDayOffset] IN (0,1) AND ([BreakStartDayOffset] IS NULL OR [BreakStartDayOffset] IN (0,1)) AND ([BreakEndDayOffset] IS NULL OR [BreakEndDayOffset] IN (0,1))");
                table.HasCheckConstraint("CK_WorkShiftVersion_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                table.HasCheckConstraint("CK_WorkShiftVersion_Duration", "[StandardHours] > 0 AND [StandardHours] <= 16");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.StartLocalTime).HasColumnType("time");
            entity.Property(x => x.EndLocalTime).HasColumnType("time");
            entity.Property(x => x.BreakStartLocalTime).HasColumnType("time");
            entity.Property(x => x.BreakEndLocalTime).HasColumnType("time");
            entity.Property(x => x.StandardHours).HasPrecision(8, 2);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.ChangeReason).HasMaxLength(500);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.WorkShiftId, x.VersionNumber }).IsUnique();
            entity.HasIndex(x => new { x.WorkShiftId, x.EffectiveFrom }).IsUnique();
            entity.HasOne<WorkShift>().WithMany().HasForeignKey(x => x.WorkShiftId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<BlockShiftSchedule>(entity =>
        {
            entity.ToTable("BlockShiftSchedule", "hrm", table =>
            {
                table.HasCheckConstraint("CK_BlockShiftSchedule_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                table.HasCheckConstraint("CK_BlockShiftSchedule_Status", "[Status] IN ('Active','Inactive')");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.OrganizationNodeId, x.EffectiveFrom }).IsUnique();
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.OrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<BlockShiftScheduleDay>(entity =>
        {
            entity.ToTable("BlockShiftScheduleDay", "hrm", table =>
            {
                table.HasCheckConstraint("CK_BlockShiftScheduleDay_DayOfWeek", "[DayOfWeek] BETWEEN 1 AND 7");
                table.HasCheckConstraint("CK_BlockShiftScheduleDay_Type", "([DayType] = 'WorkDay' AND [ShiftVersionId] IS NOT NULL) OR ([DayType] = 'DayOff' AND [ShiftVersionId] IS NULL)");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DayType).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(x => new { x.BlockShiftScheduleId, x.DayOfWeek }).IsUnique();
            entity.HasOne<BlockShiftSchedule>().WithMany().HasForeignKey(x => x.BlockShiftScheduleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkShiftVersion>().WithMany().HasForeignKey(x => x.ShiftVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AttendancePeriod>(entity =>
        {
            entity.ToTable("AttendancePeriod");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.ReopenReason).HasMaxLength(500);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.AppliedBusinessCalendarVersionId);
            // Mỗi tháng của công ty chỉ có một kỳ công; StartDate luôn là ngày đầu tháng.
            entity.HasIndex(x => x.StartDate).IsUnique();
            entity.HasIndex(x => new { x.CompanyOrganizationNodeId, x.StartDate }).IsUnique();
            entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.CompanyOrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BusinessCalendarVersion>().WithMany().HasForeignKey(x => x.AppliedBusinessCalendarVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.ScopeVersionId, x.StartDate, x.EndDate }).IsUnique();
        });
        builder.Entity<ScheduledAttendanceDay>(entity =>
        {
            entity.ToTable("ScheduledAttendanceDay", "hrm", table =>
            {
                table.HasCheckConstraint("CK_ScheduledAttendanceDay_DateRange",
                    "[ExpectedEndAtUtc] IS NULL OR [ExpectedStartAtUtc] IS NULL OR [ExpectedEndAtUtc] > [ExpectedStartAtUtc]");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DayType).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.Result).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.PeriodId, x.EmployeeId, x.BusinessDate }).IsUnique();
            entity.HasIndex(x => new { x.EmployeeId, x.BusinessDate });
            entity.HasOne<AttendancePeriod>().WithMany().HasForeignKey(x => x.PeriodId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkShiftVersion>().WithMany().HasForeignKey(x => x.ShiftVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.AttendancePolicyVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeOrganizationAssignment>().WithMany().HasForeignKey(x => x.OrganizationAssignmentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AttendanceRecord>(entity =>
        {
            entity.ToTable("AttendanceRecord");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.State).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.DayResult).HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(x => x.SourceType).HasMaxLength(32);
            entity.Property(x => x.LateMinutes).IsRequired();
            entity.Property(x => x.EarlyLeaveMinutes).IsRequired();
            entity.Property(x => x.CreatedAtUtc).IsRequired();
            entity.Property(x => x.UpdatedAtUtc).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.EmployeeId, x.BusinessDate }).IsUnique();
            entity.HasIndex(x => x.ScheduledAttendanceDayId).IsUnique();
            entity.HasOne<ScheduledAttendanceDay>().WithMany().HasForeignKey(x => x.ScheduledAttendanceDayId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AttendancePeriod>().WithMany().HasForeignKey(x => x.PeriodId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkShiftVersion>().WithMany().HasForeignKey(x => x.ShiftVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.AttendancePolicyVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeOrganizationAssignment>().WithMany().HasForeignKey(x => x.OrganizationAssignmentId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable("AttendanceRecord", "hrm", table =>
            {
                table.HasCheckConstraint("CK_AttendanceRecord_Minutes", "[LateMinutes] >= 0 AND [EarlyLeaveMinutes] >= 0");
                table.HasCheckConstraint("CK_AttendanceRecord_Chronology", "[CheckOutAtUtc] IS NULL OR [CheckInAtUtc] IS NULL OR [CheckOutAtUtc] > [CheckInAtUtc]");
            });
        });
        builder.Entity<AttendancePunch>(entity =>
        {
            entity.ToTable("AttendancePunch");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasMaxLength(16).IsRequired();
            entity.Property(x => x.SourceType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.VerificationSessionId).IsRequired();
            entity.HasIndex(x => new { x.EmployeeId, x.OccurredAtUtc });
            entity.HasIndex(x => x.AttendanceRecordId);
            entity.HasIndex(x => x.VerificationSessionId);
            entity.HasOne<AttendanceRecord>().WithMany().HasForeignKey(x => x.AttendanceRecordId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AttendanceVerificationSession>().WithMany().HasForeignKey(x => x.VerificationSessionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AttendanceException>(entity =>
        {
            entity.ToTable("AttendanceException");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ExceptionType).HasMaxLength(48);
            entity.Property(x => x.Explanation).HasMaxLength(1000);
            entity.Property(x => x.ReviewState).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.DueAtUtc).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasOne<AttendanceRecord>().WithMany().HasForeignKey(x => x.AttendanceRecordId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x => x.AppliedWorkflowVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.AttendanceRecordId, x.ExceptionType })
                .IsUnique()
                .HasFilter("[ReviewState] IN ('Open','EmployeeSubmitted','Explained','Returned','ManagerConfirmed')");
        });
        builder.Entity<AttendanceAdjustment>(entity =>
        {
            entity.ToTable("AttendanceAdjustment");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.HasOne<AttendanceRecord>().WithMany().HasForeignKey(x => x.AttendanceRecordId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AttendanceExceptionDecision>(entity =>
        {
            entity.ToTable("AttendanceExceptionDecision");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasMaxLength(32);
            entity.Property(x => x.Comment).HasMaxLength(1000);
            entity.HasIndex(x => new { x.AttendanceExceptionId, x.DecidedAtUtc });
            entity.HasOne<AttendanceException>().WithMany().HasForeignKey(x => x.AttendanceExceptionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AttendanceVerificationSession>(entity =>
        {
            entity.ToTable("AttendanceVerificationSession");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasMaxLength(16);
            entity.Property(x => x.CurrentStep).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.QrTokenHash).HasMaxLength(64);
            entity.Property(x => x.VerifiedNetworkReference).HasMaxLength(120);
            entity.Property(x => x.FaceProviderReference).HasMaxLength(160);
            entity.Property(x => x.FaceProviderVersion).HasMaxLength(80);
            entity.Property(x => x.Latitude).HasPrecision(10, 7);
            entity.Property(x => x.Longitude).HasPrecision(10, 7);
            entity.Property(x => x.GpsAccuracyMeters).HasPrecision(9, 2);
            entity.Property(x => x.FaceMatchScore).HasPrecision(6, 5);
            entity.Property(x => x.FaceLivenessScore).HasPrecision(6, 5);
            entity.Property(x => x.FaceDecisionThreshold).HasPrecision(6, 5);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.EmployeeId, x.CreatedAtUtc });
        });

    }

    private static void ConfigureLeave(ModelBuilder builder)
    {
        builder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("LeaveRequest");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LeaveType).HasMaxLength(40);
            entity.Property(x => x.Quantity).HasPrecision(9, 2);
            entity.Property(x => x.PrivateReason).HasMaxLength(1000);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasMany(x => x.Decisions).WithOne().HasForeignKey(x => x.LeaveRequestId);
            entity.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x => x.AppliedWorkflowVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LeaveDecision>(entity =>
        {
            entity.ToTable("LeaveDecision");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Stage).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Action).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.Comment).HasMaxLength(1000);
        });
        builder.Entity<LeaveBalance>(entity =>
        {
            entity.ToTable("LeaveBalance");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LeaveType).HasMaxLength(40);
            entity.Property(x => x.AvailableQuantity).HasPrecision(9, 2);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.EmployeeId, x.LeaveType }).IsUnique();
        });
        builder.Entity<LeaveBalanceLedger>(entity =>
        {
            entity.ToTable("LeaveBalanceLedger");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(9, 2);
            entity.Property(x => x.EffectType).HasMaxLength(32);
            entity.HasIndex(x => new { x.LeaveRequestId, x.EffectType }).IsUnique();
        });
        builder.Entity<LeavePolicyVersion>(entity =>
        {
            entity.ToTable("LeavePolicyVersion");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LeaveType).HasMaxLength(40);
            entity.Property(x => x.MaximumQuantityPerRequest).HasPrecision(9, 2);
            entity.HasIndex(x => new
            {
                x.ScopeVersionId,
                x.LeaveType,
                x.EffectiveFrom,
                x.IsActive
            });
        });
        builder.Entity<LeaveWorkflowVersion>(entity =>
        {
            entity.ToTable("LeaveWorkflowVersion");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RouteCode).HasMaxLength(80);
            entity.HasIndex(x => new { x.ScopeVersionId, x.EffectiveFrom, x.IsActive });
        });
    }

    private static void ConfigureHistory(ModelBuilder builder)
    {
        builder.Entity<ActivityHistoryEntry>(entity =>
        {
            entity.ToTable("ActivityHistoryEntry");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Actor).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.CorrelationId).HasMaxLength(80);
            entity.Property(x => x.CapabilityId).HasMaxLength(40);
            entity.Property(x => x.AggregateType).HasMaxLength(60);
            entity.Property(x => x.Transition).HasMaxLength(80);
            entity.Property(x => x.SafeReason).HasMaxLength(500);
            entity.Property(x => x.BeforeSnapshot).HasColumnType("nvarchar(max)");
            entity.Property(x => x.AfterSnapshot).HasColumnType("nvarchar(max)");
            entity.HasIndex(x => x.OperationId).IsUnique();
        });
        builder.Entity<IdempotencyRecord>(entity =>
        {
            entity.ToTable("IdempotencyRecord");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OperationCode).HasMaxLength(80);
            entity.Property(x => x.KeyHash).HasMaxLength(128);
            entity.Property(x => x.RequestFingerprint).HasMaxLength(128);
            entity.HasIndex(x => new { x.IdentityId, x.OperationCode, x.KeyHash }).IsUnique();
        });
    }

    private static void ConfigurePayroll(ModelBuilder builder)
    {
        builder.Entity<PayrollPeriod>(entity =>
        {
            entity.ToTable("PayrollPeriod", table => table.HasCheckConstraint("CK_PayrollPeriod_Status", "[Status] IN ('Open','Synchronized','Calculated','UnderReview','Finalized','Superseded')"));
            entity.HasKey(x => x.Id); entity.Property(x => x.Status).HasMaxLength(24).IsRequired(); entity.Property(x => x.CreatedBy).HasMaxLength(80).IsRequired(); entity.Property(x => x.UpdatedBy).HasMaxLength(80).IsRequired(); entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.Year, x.Month, x.Revision }).IsUnique(); entity.HasIndex(x => new { x.Year, x.Month, x.Status });
            entity.HasOne<AttendancePeriod>().WithMany().HasForeignKey(x => x.AttendancePeriodId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PayrollPeriod>().WithMany().HasForeignKey(x => x.PreviousPeriodId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PayrollSourceManifest>(entity =>
        {
            entity.ToTable("PayrollSourceManifest"); entity.HasKey(x => x.Id); entity.Property(x => x.SourceType).HasMaxLength(40).IsRequired(); entity.Property(x => x.SourceReference).HasMaxLength(160).IsRequired(); entity.Property(x => x.Checksum).HasMaxLength(128).IsRequired(); entity.HasIndex(x => new { x.PayrollPeriodId, x.SourceType, x.Checksum }).IsUnique(); entity.HasOne<PayrollPeriod>().WithMany().HasForeignKey(x => x.PayrollPeriodId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PayrollEmployeeSnapshot>(entity =>
        {
            entity.ToTable("PayrollEmployeeSnapshot", table => { table.HasCheckConstraint("CK_PayrollEmployeeSnapshot_Days", "[StandardDays] >= 0 AND [PayableDays] >= 0"); table.HasCheckConstraint("CK_PayrollEmployeeSnapshot_Amount", "[BaseSalary] >= 0 AND [EmploymentFraction] > 0"); });
            entity.HasKey(x => x.Id); entity.Property(x => x.EmployeeNumber).HasMaxLength(32).IsRequired(); entity.Property(x => x.EmployeeName).HasMaxLength(160).IsRequired(); entity.Property(x => x.Ethnicity).HasMaxLength(64); entity.Property(x => x.BaseSalary).HasPrecision(18,2); entity.Property(x => x.EmploymentFraction).HasPrecision(5,4); entity.Property(x => x.StandardDays).HasPrecision(8,2); entity.Property(x => x.PayableDays).HasPrecision(8,2); entity.Property(x => x.PaidLeaveDays).HasPrecision(8,2); entity.Property(x => x.OvertimeMinutes).HasPrecision(10,2); entity.HasIndex(x => new { x.PayrollPeriodId, x.EmployeeId }).IsUnique(); entity.HasOne<PayrollPeriod>().WithMany().HasForeignKey(x => x.PayrollPeriodId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<CompensationProfileVersion>().WithMany().HasForeignKey(x => x.CompensationProfileVersionId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<OrganizationNode>().WithMany().HasForeignKey(x => x.OrganizationNodeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PayrollCalculation>(entity =>
        {
            entity.ToTable("PayrollCalculation", table => { table.HasCheckConstraint("CK_PayrollCalculation_Amounts", "[GrossAmount] >= 0 AND [Deductions] >= 0 AND [NetAmount] >= 0"); }); entity.HasKey(x => x.Id); entity.Property(x => x.GrossAmount).HasPrecision(18,2); entity.Property(x => x.Deductions).HasPrecision(18,2); entity.Property(x => x.NetAmount).HasPrecision(18,2); entity.Property(x => x.Version).IsConcurrencyToken(); entity.HasIndex(x => new { x.PayrollPeriodId, x.EmployeeId }).IsUnique(); entity.HasOne<PayrollPeriod>().WithMany().HasForeignKey(x => x.PayrollPeriodId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<PayrollEmployeeSnapshot>().WithMany().HasForeignKey(x => x.EmployeeSnapshotId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PayrollLineItem>(entity =>
        {
            entity.ToTable("PayrollLineItem", table => table.HasCheckConstraint("CK_PayrollLineItem_Amount", "[Amount] >= 0")); entity.HasKey(x => x.Id); entity.Property(x => x.ComponentCode).HasMaxLength(64).IsRequired(); entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired(); entity.Property(x => x.Category).HasMaxLength(24).IsRequired(); entity.Property(x => x.Amount).HasPrecision(18,2); entity.Property(x => x.PolicyBranchCode).HasMaxLength(64); entity.Property(x => x.EvaluationTraceJson).HasColumnType("nvarchar(max)"); entity.HasIndex(x => new { x.PayrollCalculationId, x.ComponentCode }).IsUnique(); entity.HasOne<PayrollCalculation>().WithMany().HasForeignKey(x => x.PayrollCalculationId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<FormulaVersion>().WithMany().HasForeignKey(x => x.FormulaVersionId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.AppliedPolicyVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PayrollIssue>(entity =>
        {
            entity.ToTable("PayrollIssue", table => table.HasCheckConstraint("CK_PayrollIssue_Severity", "[Severity] IN ('HardBlocker','Warning')")); entity.HasKey(x => x.Id); entity.Property(x => x.Code).HasMaxLength(80).IsRequired(); entity.Property(x => x.Message).HasMaxLength(1000).IsRequired(); entity.Property(x => x.Severity).HasMaxLength(24).IsRequired(); entity.HasIndex(x => new { x.PayrollPeriodId, x.IsResolved, x.Severity }); entity.HasOne<PayrollPeriod>().WithMany().HasForeignKey(x => x.PayrollPeriodId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PayslipVersion>(entity =>
        {
            entity.ToTable("PayslipVersion"); entity.HasKey(x => x.Id); entity.Property(x => x.GrossAmount).HasPrecision(18,2); entity.Property(x => x.Deductions).HasPrecision(18,2); entity.Property(x => x.NetAmount).HasPrecision(18,2); entity.HasIndex(x => new { x.EmployeeId, x.Year, x.Month, x.Revision }).IsUnique(); entity.HasOne<PayrollPeriod>().WithMany().HasForeignKey(x => x.PayrollPeriodId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<PayrollCalculation>().WithMany().HasForeignKey(x => x.PayrollCalculationId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OvertimeRequest>(entity =>
        {
            entity.ToTable("OvertimeRequest", table => table.HasCheckConstraint(
                "CK_OvertimeRequest_Status",
                "[Status] IN ('Submitted','InformationRequired','Approved','Rejected')"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Hours).HasPrecision(8, 2);
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.AppliedOvertimePolicyVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x => x.AppliedWorkflowVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<EmployeeRecord>().WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.AppliedOvertimePolicyVersionId);
            entity.Property(x => x.Version).IsConcurrencyToken();
        });
        builder.Entity<PayslipRecord>(entity =>
        {
            entity.ToTable("PayslipRecord");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.Property(x => x.GrossAmount).HasPrecision(18, 2);
            entity.Property(x => x.Deductions).HasPrecision(18, 2);
            entity.Property(x => x.NetAmount).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.EmployeeId, x.Year, x.Month }).IsUnique();
            entity.Property(x => x.Version).IsConcurrencyToken();
        });
    }

    private static void ConfigurePolicies(ModelBuilder builder)
    {
        builder.Entity<Policy>(entity =>
        {
            entity.ToTable("Policy", table => table.HasCheckConstraint(
                "CK_Policy_Type", "[PolicyType] IN ('Attendance','Leave','Overtime','Salary','Bonus','Allowance','Deduction','Insurance','Benefit','Tax')"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.PolicyType).HasMaxLength(24).IsRequired();
            entity.Property(x => x.CreatedBy).HasMaxLength(80).IsRequired();
            entity.Property(x => x.UpdatedBy).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.PolicyType);
        });
        builder.Entity<PolicyVersion>(entity =>
        {
            entity.ToTable("PolicyVersion", table => table.HasCheckConstraint(
                "CK_PolicyVersion_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LifecycleStatus).HasMaxLength(24).IsRequired();
            entity.Property(x => x.TemplateCode).HasMaxLength(64).IsRequired();
            entity.Property(x => x.LegalBasis).HasMaxLength(500);
            entity.Property(x => x.ChangeReason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CreatedBy).HasMaxLength(80).IsRequired();
            entity.Property(x => x.UpdatedBy).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ApprovedBy).HasMaxLength(80);
            entity.Property(x => x.PublishedBy).HasMaxLength(80);
            entity.Property(x => x.SuspendedBy).HasMaxLength(80);
            entity.Property(x => x.PayrollEffectJson).HasColumnType("nvarchar(max)");
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PolicyId, x.VersionNumber }).IsUnique();
            entity.HasIndex(x => new { x.LifecycleStatus, x.EffectiveFrom, x.EffectiveTo });
        });
        builder.Entity<PolicyParameter>(entity =>
        {
            entity.ToTable("PolicyParameter");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ParameterCode).HasMaxLength(80).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.DataType).HasMaxLength(24).IsRequired();
            entity.Property(x => x.Unit).HasMaxLength(24).IsRequired();
            entity.Property(x => x.ValueJson).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.ValueDecimal).HasPrecision(18, 4);
            entity.Property(x => x.ValueText).HasMaxLength(2000);
            entity.Property(x => x.MinValue).HasPrecision(18, 4);
            entity.Property(x => x.MaxValue).HasPrecision(18, 4);
            entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.PolicyVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PolicyVersionId, x.ParameterCode }).IsUnique();
        });
        builder.Entity<PolicyScope>(entity =>
        {
            entity.ToTable("PolicyScope", table => table.HasCheckConstraint(
                "CK_PolicyScope_Company", "[ScopeType] = 'Company' AND [OrganizationNodeId] IS NULL"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ScopeType).HasMaxLength(16).IsRequired();
            entity.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.PolicyVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PolicyVersionId).IsUnique();
        });
    }

    private static void ConfigureApprovals(ModelBuilder builder)
    {
        builder.Entity<HrApprovalRequest>(entity =>
        {
            entity.ToTable("HrApprovalRequest"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Category).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(x => x.EmployeeName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(240).IsRequired();
            entity.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.Category, x.Status, x.CreatedAtUtc });
        });
    }
}
