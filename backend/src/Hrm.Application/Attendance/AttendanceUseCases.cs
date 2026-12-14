using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Attendance;
using Hrm.Domain.Payroll;
using Hrm.Domain.Policy;
using Hrm.Domain.Workflow;
using Hrm.Application.Workflow;

namespace Hrm.Application.Attendance;

public sealed record AttendanceRecordResult(
    Guid Id,
    Guid EmployeeId,
    DateOnly BusinessDate,
    DateTimeOffset? CheckInAt,
    DateTimeOffset? CheckOutAt,
    AttendanceRecordState State,
    string SourceType,
    long Version,
    Guid ScheduledAttendanceDayId,
    Guid? ShiftVersionId,
    Guid AttendancePolicyVersionId,
    Guid OrganizationAssignmentId,
    DateTimeOffset? ExpectedStartAtUtc = null,
    DateTimeOffset? ExpectedEndAtUtc = null,
    AttendanceDayResult DayResult = AttendanceDayResult.Pending,
    int LateMinutes = 0,
    int EarlyLeaveMinutes = 0,
    string? EmployeeNumber = null,
    string? EmployeeName = null,
    string? OrganizationCode = null,
    string? OrganizationName = null,
    Guid? ManagerEmployeeId = null,
    string? ManagerEmployeeNumber = null,
    string? ManagerName = null,
    Guid? PeriodId = null,
    string? ShiftCode = null,
    string? ShiftName = null,
    string? PolicyCode = null,
    string? PolicyName = null,
    decimal OvertimeMinutes = 0);

public sealed record AttendancePunchResult(
    Guid Id,
    Guid AttendanceRecordId,
    string Action,
    DateTimeOffset OccurredAt,
    string SourceType,
    Guid VerificationSessionId);

public sealed record AttendanceExceptionResult(
    Guid Id,
    Guid RecordId,
    string ExceptionType,
    string? Explanation,
    AttendanceExceptionState ReviewState,
    long Version,
    DateTimeOffset DueAtUtc);

public sealed record AttendanceAdjustmentResult(
    Guid Id,
    Guid RecordId,
    Guid EmployeeId,
    DateOnly BusinessDate,
    DateTimeOffset? PreviousCheckInAtUtc,
    DateTimeOffset? PreviousCheckOutAtUtc,
    DateTimeOffset? CorrectedCheckInAtUtc,
    DateTimeOffset? CorrectedCheckOutAtUtc,
    string Reason,
    DateTimeOffset CreatedAtUtc,
    string Actor,
    string? CorrelationId);

public sealed record AttendancePeriodResult(
    Guid Id,
    DateOnly StartDate,
    DateOnly EndDate,
    AttendancePeriodStatus Status,
    long Version,
    Guid? CompanyOrganizationNodeId = null);

public sealed record AttendanceVerificationStepResult(
    string Status,
    DateTimeOffset? VerifiedAtUtc,
    string? SafeReference,
    int? DistanceMeters = null,
    decimal? AccuracyMeters = null,
    decimal? MatchScore = null,
    decimal? LivenessScore = null,
    decimal? DecisionThreshold = null,
    string? ProviderVersion = null,
    bool EvidenceImageAvailable = false);

public sealed record AttendanceVerificationEvidenceResult(
    Guid SessionId,
    string Action,
    string SessionStatus,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    AttendanceVerificationStepResult Wifi,
    AttendanceVerificationStepResult Gps,
    AttendanceVerificationStepResult Qr,
    AttendanceVerificationStepResult Face);

public sealed record AttendanceListResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    bool HasMore);

public sealed record AttendanceActionCommand(
    string Action,
    DateTimeOffset BrowserInstant,
    string SourceType,
    long? ExpectedVersion,
    Guid VerificationSessionId);

public sealed record ExplainAttendanceExceptionCommand(string Explanation);
public sealed record SubmitAttendanceLogProcessingCommand(
    string RequestType,
    string Explanation);
public sealed record ManagerAttendanceDecisionCommand(string Action, string? Comment);
public sealed record HrAttendanceExceptionDecisionCommand(string Action, string Reason);
public sealed record AdjustAttendanceCommand(
    DateTimeOffset? CorrectedCheckInAt,
    DateTimeOffset? CorrectedCheckOutAt,
    string Reason);
public sealed record ReasonCommand(string Reason);

public sealed class AttendanceUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations,
    ApprovalTaskProjector approvalTasks)
{
    public AttendanceRecordResult GetScopedRecord(Guid recordId) => Enrich(ScopedRecord(recordId));

    public IReadOnlyList<AttendanceVerificationEvidenceResult> GetVerificationEvidence(Guid recordId)
    {
        var record = ScopedRecord(recordId);
        var sessionIds = db.AttendancePunches
            .Where(item => item.AttendanceRecordId == record.Id)
            .Select(item => item.VerificationSessionId)
            .Distinct()
            .ToList();

        return db.AttendanceVerificationSessions
            .Where(item => sessionIds.Contains(item.Id))
            .OrderBy(item => item.CreatedAtUtc)
            .AsEnumerable()
            .Select(ToVerificationEvidence)
            .ToList();
    }

    public IReadOnlyList<AttendanceRecordResult> ListOwn(
        DateOnly fromDate, DateOnly toDate, int take)
    {
        var employeeId = RequireEmployee();
        ValidateDateRange(fromDate, toDate);
        return db.AttendanceRecords
            .Where(record => record.EmployeeId == employeeId
                             && record.BusinessDate >= fromDate
                             && record.BusinessDate <= toDate)
            .OrderByDescending(record => record.BusinessDate)
            .Take(Math.Clamp(take, 1, 100))
            .Select(ToResult)
            .ToList();
    }

    public IReadOnlyList<AttendancePunchResult> ListOwnPunches(
        DateOnly fromDate, DateOnly toDate, int take)
    {
        var employeeId = RequireEmployee();
        ValidateDateRange(fromDate, toDate);
        var vietnamOffset = TimeSpan.FromHours(7);
        var fromUtc = new DateTimeOffset(
            fromDate.ToDateTime(TimeOnly.MinValue), vietnamOffset).ToUniversalTime();
        var toUtc = new DateTimeOffset(
            toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), vietnamOffset).ToUniversalTime();
        return db.AttendancePunches
            .Where(punch => punch.EmployeeId == employeeId
                            && punch.OccurredAtUtc >= fromUtc
                            && punch.OccurredAtUtc < toUtc)
            .OrderByDescending(punch => punch.OccurredAtUtc)
            .Take(Math.Clamp(take, 1, 500))
            .Select(punch => new AttendancePunchResult(
                punch.Id,
                punch.AttendanceRecordId,
                punch.Action,
                punch.OccurredAtUtc,
                punch.SourceType,
                punch.VerificationSessionId))
            .ToList();
    }

    public AttendanceListResult<AttendanceRecordResult> ListScoped(
        DateOnly fromDate, DateOnly toDate, int page, int take,
        Guid? employeeId = null,
        Guid? periodId = null,
        Guid? organizationNodeId = null,
        string? state = null,
        string? result = null)
    {
        ValidateDateRange(fromDate, toDate);
        var context = current.GetRequired();
        var parsedState = ParseState(state);
        var parsedResult = ParseDayResult(result);
        var query = (
            from record in db.AttendanceRecords
            join employee in db.Employees on record.EmployeeId equals employee.Id
            where record.BusinessDate >= fromDate
                  && record.BusinessDate <= toDate
                  && (!employeeId.HasValue || record.EmployeeId == employeeId.Value)
                  && (!periodId.HasValue || record.PeriodId == periodId.Value)
                  && (!parsedState.HasValue || record.State == parsedState.Value)
                  && (!parsedResult.HasValue || record.DayResult == parsedResult.Value)
                  && db.OrganizationAssignments.Any(assignment =>
                      assignment.EmployeeId == record.EmployeeId
                      && assignment.EffectiveFrom <= record.BusinessDate
                      && (assignment.EffectiveTo == null || assignment.EffectiveTo >= record.BusinessDate)
                      && (!organizationNodeId.HasValue || assignment.OrganizationNodeId == organizationNodeId.Value)
                      && db.OrganizationScopeNodes.Any(scopeNode =>
                          scopeNode.ScopeVersionId == context.ScopeVersionId
                          && scopeNode.OrganizationNodeId == assignment.OrganizationNodeId))
            orderby record.BusinessDate descending, employee.DisplayName
            select record)
            .AsQueryable();
        if (context.Actor == Hrm.Domain.Access.ActorType.Manager && context.EmployeeId is Guid managerId)
        {
            var directReportIds = db.ManagerAssignments
                .Where(assignment => assignment.IsCurrent && assignment.ManagerEmployeeId == managerId)
                .Select(assignment => assignment.EmployeeId)
                .ToList();
            query = query.Where(record => directReportIds.Contains(record.EmployeeId));
        }
        var pageSize = Math.Clamp(take, 1, 100);
        var currentPage = Math.Max(page, 1);
        var totalCount = query.Count();
        var records = query.Skip((currentPage - 1) * pageSize).Take(pageSize)
            .ToList();
        var items = records.Select(Enrich).ToList();
        return new AttendanceListResult<AttendanceRecordResult>(
            items, currentPage, pageSize, totalCount,
            currentPage * pageSize < totalCount);
    }

    public IReadOnlyList<AttendanceAdjustmentResult> ListScopedAdjustments(
        DateOnly fromDate,
        DateOnly toDate,
        int take,
        Guid? employeeId = null)
    {
        ValidateDateRange(fromDate, toDate);
        var context = current.GetRequired();
        var rows = (
            from adjustment in db.AttendanceAdjustments
            join record in db.AttendanceRecords on adjustment.AttendanceRecordId equals record.Id
            join employee in db.Employees on record.EmployeeId equals employee.Id
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where scopeNode.ScopeVersionId == context.ScopeVersionId
                  && record.BusinessDate >= fromDate
                  && record.BusinessDate <= toDate
                  && (!employeeId.HasValue || record.EmployeeId == employeeId.Value)
            orderby adjustment.CreatedAtUtc descending
            select new { adjustment, record })
            .Take(Math.Clamp(take, 1, 100))
            .ToList();

        var historyIds = rows.Select(item => item.adjustment.ActivityHistoryId).ToHashSet();
        var history = db.ActivityHistory
            .Where(item => historyIds.Contains(item.Id))
            .ToDictionary(item => item.Id);

        return rows.Select(item =>
        {
            history.TryGetValue(item.adjustment.ActivityHistoryId, out var audit);
            return new AttendanceAdjustmentResult(
                item.adjustment.Id,
                item.record.Id,
                item.record.EmployeeId,
                item.record.BusinessDate,
                item.adjustment.PreviousCheckInAtUtc,
                item.adjustment.PreviousCheckOutAtUtc,
                item.adjustment.CorrectedCheckInAtUtc,
                item.adjustment.CorrectedCheckOutAtUtc,
                item.adjustment.Reason,
                item.adjustment.CreatedAtUtc,
                audit?.Actor.ToString() ?? "Unknown",
                audit?.CorrelationId);
        }).ToList();
    }

    public AttendanceListResult<AttendanceExceptionResult> ListScopedExceptions(
        int page, int take, Guid? periodId = null, Guid? employeeId = null,
        string? state = null)
    {
        var context = current.GetRequired();
        var parsedState = ParseExceptionState(state);
        var query = (
            from exception in db.AttendanceExceptions
            join record in db.AttendanceRecords
                on exception.AttendanceRecordId equals record.Id
            join employee in db.Employees on record.EmployeeId equals employee.Id
            where (!periodId.HasValue || record.PeriodId == periodId.Value)
                && (!employeeId.HasValue || record.EmployeeId == employeeId.Value)
                && (!parsedState.HasValue || exception.ReviewState == parsedState.Value)
                && db.OrganizationAssignments.Any(assignment =>
                    assignment.EmployeeId == record.EmployeeId
                    && assignment.EffectiveFrom <= record.BusinessDate
                    && (assignment.EffectiveTo == null || assignment.EffectiveTo >= record.BusinessDate)
                    && db.OrganizationScopeNodes.Any(scopeNode =>
                        scopeNode.ScopeVersionId == context.ScopeVersionId
                        && scopeNode.OrganizationNodeId == assignment.OrganizationNodeId))
            orderby record.BusinessDate descending, exception.Id
            select exception).AsQueryable();
        var pageSize = Math.Clamp(take, 1, 100);
        var currentPage = Math.Max(page, 1);
        var totalCount = query.Count();
        var items = query.Skip((currentPage - 1) * pageSize).Take(pageSize)
            .AsEnumerable().Select(ToResult).ToList();
        return new AttendanceListResult<AttendanceExceptionResult>(
            items, currentPage, pageSize, totalCount,
            currentPage * pageSize < totalCount);
    }

    public IReadOnlyList<AttendanceExceptionResult> ListOwnExceptions(int take)
    {
        var employeeId = RequireEmployee();
        return (
            from exception in db.AttendanceExceptions
            join record in db.AttendanceRecords
                on exception.AttendanceRecordId equals record.Id
            where record.EmployeeId == employeeId
            orderby record.BusinessDate descending, exception.Id descending
            select exception)
            .Take(Math.Clamp(take, 1, 100))
            .Select(ToResult)
            .ToList();
    }

    public async Task<(AttendanceExceptionResult Exception, MutationReceipt Receipt)> SubmitLogProcessingAsync(
        Guid recordId,
        SubmitAttendanceLogProcessingCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.submit-log-processing", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayException = Guard.Available(db.AttendanceExceptions.SingleOrDefault(item => item.Id == replayId));
            return (ToResult(replayException), MutationSupport.ReplayReceipt(replay, replayException.Version));
        }

        if (string.IsNullOrWhiteSpace(command.Explanation))
            throw new UseCaseException(FailureKind.Validation, "EXPLANATION_REQUIRED", "Hãy nhập nội dung cần xử lý.");
        if (string.IsNullOrWhiteSpace(command.RequestType))
            throw new UseCaseException(FailureKind.Validation, "REQUEST_TYPE_REQUIRED", "Hãy chọn loại yêu cầu.");

        var employeeId = RequireEmployee();
        var record = Guard.Available(db.AttendanceRecords.SingleOrDefault(item => item.Id == recordId && item.EmployeeId == employeeId));
        var exceptionType = $"LogProcessing:{command.RequestType.Trim()}";
        var pending = db.AttendanceExceptions.Any(item => item.AttendanceRecordId == record.Id
            && item.ExceptionType == exceptionType
            && (item.ReviewState == AttendanceExceptionState.Open
                || item.ReviewState == AttendanceExceptionState.EmployeeSubmitted
                || item.ReviewState == AttendanceExceptionState.Returned));
        if (pending)
            throw new UseCaseException(FailureKind.Conflict, "LOG_PROCESSING_ALREADY_PENDING", "Lượt chấm công này đã có yêu cầu xử lý đang chờ.");

        var exception = new AttendanceException(Guid.NewGuid(), record.Id, ResolveWorkflow(record.BusinessDate).Id, exceptionType);
        exception.Explain(command.Explanation);
        db.Add(exception);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var manager=db.ManagerAssignments.SingleOrDefault(x=>x.EmployeeId==record.EmployeeId&&x.EffectiveFrom<=record.BusinessDate&&(x.EffectiveTo==null||x.EffectiveTo>=record.BusinessDate))??throw new UseCaseException(FailureKind.Conflict,"DIRECT_MANAGER_REQUIRED","Nhân viên chưa có Direct Manager.");
            approvalTasks.Project("AttendanceAdjustment",exception.Id,exception.Version,exception.AppliedWorkflowVersionId,"ManagerReview",ApprovalTaskStatus.Open,record.EmployeeId,manager.ManagerEmployeeId,CanonicalPermissions.AttendanceConfirmException,envelope.CorrelationId);
            var receipt = mutations.RecordCommit(
                "attendance.submit-log-processing",
                "CAP-REQ-005",
                nameof(AttendanceException),
                exception.Id,
                exception.Version,
                "Submitted",
                envelope,
                [$"attendance:{record.Id}", $"attendance-exception:{exception.Id}", "manager-exception-queue"],
                command.Explanation);
            await Task.CompletedTask;
            return (ToResult(exception), receipt);
        }, cancellationToken);
    }

    public IReadOnlyList<AttendancePeriodResult> ListScopedPeriods(int take, int? year = null, string? status = null)
    {
        var context = current.GetRequired();
        return db.AttendancePeriods
            .Where(period => period.ScopeVersionId == context.ScopeVersionId
                && (!year.HasValue || period.StartDate.Year == year.Value)
                && (string.IsNullOrWhiteSpace(status) || period.Status.ToString() == status))
            .OrderByDescending(period => period.StartDate)
            .Take(Math.Clamp(take, 1, 100))
            .Select(ToResult)
            .ToList();
    }

    public async Task<(AttendanceRecordResult Record, MutationReceipt Receipt)> CheckAsync(
        AttendanceActionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.check", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayRecord = Guard.Available(db.AttendanceRecords.SingleOrDefault(
                record => record.Id == replayId && record.EmployeeId == RequireEmployee()));
            return (
                ToResult(replayRecord),
                MutationSupport.ReplayReceipt(replay, replayRecord.Version));
        }
        var employeeId = RequireEmployee();
        var context = current.GetRequired();
        var businessDate = VietnamBusinessDate(command.BrowserInstant);
        var verificationSession = db.AttendanceVerificationSessions.SingleOrDefault(item =>
            item.Id == command.VerificationSessionId && item.EmployeeId == employeeId);
        if (verificationSession is null)
            throw new UseCaseException(
                FailureKind.Conflict, "VERIFICATION_SESSION_REQUIRED",
                "Lượt chấm công phải đi qua phiên xác thực của chính nhân viên.");
        if (verificationSession.Action != command.Action
            || verificationSession.CurrentStep != VerificationStep.ReadyToCommit
            || verificationSession.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            throw new UseCaseException(
                FailureKind.Conflict, "VERIFICATION_NOT_COMPLETE",
                "Chưa hoàn tất hoặc phiên xác thực đã hết hạn.");
        if (command.Action is not ("CheckIn" or "CheckOut"))
            throw new UseCaseException(
                FailureKind.Validation, "INVALID_ATTENDANCE_ACTION",
                "Action chấm công không hợp lệ.");
        var period = db.AttendancePeriods.SingleOrDefault(item =>
            item.ScopeVersionId == context.ScopeVersionId
            && item.StartDate <= businessDate && item.EndDate >= businessDate
            && (item.Status == AttendancePeriodStatus.Open
                || item.Status == AttendancePeriodStatus.Reopened));
        ScheduledAttendanceDay? scheduledDay = null;
        if (period is null)
        {
            var closedPeriod = db.AttendancePeriods.SingleOrDefault(item =>
                item.ScopeVersionId == context.ScopeVersionId
                && item.StartDate <= businessDate && item.EndDate >= businessDate);
            if (closedPeriod?.Status == AttendancePeriodStatus.Closed)
                throw new UseCaseException(FailureKind.Conflict, "PERIOD_CLOSED",
                    "Kỳ công đã đóng; không tự động mở lại.");
            throw new UseCaseException(FailureKind.Conflict, "ATTENDANCE_PERIOD_REQUIRED",
                "Chưa có kỳ công Open/Reopened cho ngày chấm công.");
        }
        scheduledDay = db.ScheduledAttendanceDays.SingleOrDefault(item =>
            item.PeriodId == period.Id && item.EmployeeId == employeeId && item.BusinessDate == businessDate);
        if (scheduledDay is null)
            throw new UseCaseException(FailureKind.Conflict, "SCHEDULED_DAY_REQUIRED",
                "Chưa sinh lịch cần công cho nhân viên và ngày nghiệp vụ.");
        if (scheduledDay.DayType != ScheduledAttendanceDayType.WorkDay || scheduledDay.ShiftVersionId is null)
            throw new UseCaseException(FailureKind.Conflict, "NOT_SCHEDULED_WORKDAY",
                "Ngày nghiệp vụ không phải ngày làm việc theo lịch.");
        var requiredPeriod = period ?? throw new UseCaseException(
            FailureKind.Conflict, "ATTENDANCE_PERIOD_REQUIRED", "Kỳ công chưa sẵn sàng.");
        var record = db.AttendanceRecords.SingleOrDefault(item =>
            item.EmployeeId == employeeId && item.BusinessDate == businessDate);
        if (record is null)
        {
            record = new AttendanceRecord(
                Guid.NewGuid(),
                scheduledDay?.Id ?? throw new UseCaseException(
                    FailureKind.Conflict, "SCHEDULED_DAY_REQUIRED",
                    "Chưa sinh lịch cần công cho nhân viên và ngày nghiệp vụ."),
                requiredPeriod.Id,
                employeeId,
                businessDate,
                scheduledDay.ShiftVersionId,
                scheduledDay.AttendancePolicyVersionId,
                scheduledDay.OrganizationAssignmentId,
                command.SourceType);
            db.Add(record);
        }
        else if (command.ExpectedVersion is long expected)
            Guard.ExpectedVersion(expected, record.Version);

        if (string.Equals(command.Action, "CheckIn", StringComparison.Ordinal))
            record.CheckIn(command.BrowserInstant.ToUniversalTime(), scheduledDay?.ExpectedStartAtUtc);
        else if (string.Equals(command.Action, "CheckOut", StringComparison.Ordinal))
            record.CheckOut(command.BrowserInstant.ToUniversalTime(), scheduledDay?.ExpectedEndAtUtc);
        db.Add(new AttendancePunch(
            Guid.NewGuid(), record.Id, employeeId, command.Action,
            command.BrowserInstant.ToUniversalTime(), command.SourceType,
            command.VerificationSessionId));

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "attendance.check",
                "CAP-REQ-005",
                nameof(AttendanceRecord),
                record.Id,
                record.Version,
                command.Action,
                envelope,
                [$"attendance:{record.Id}", "attendance-self", "attendance-scope"]);
            await Task.CompletedTask;
            return (ToResult(record), receipt);
        }, cancellationToken);
    }

    public async Task<(AttendanceExceptionResult Exception, MutationReceipt Receipt)> ExplainAsync(
        Guid exceptionId,
        ExplainAttendanceExceptionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.explain", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayException = Guard.Available(db.AttendanceExceptions.SingleOrDefault(
                item => item.Id == replayId));
            return (
                ToResult(replayException),
                MutationSupport.ReplayReceipt(replay, replayException.Version));
        }
        var employeeId = RequireEmployee();
        var exception = Guard.Available((
            from item in db.AttendanceExceptions
            join record in db.AttendanceRecords
                on item.AttendanceRecordId equals record.Id
            where item.Id == exceptionId && record.EmployeeId == employeeId
            select item).SingleOrDefault());
        RequireExpectedVersion(envelope, exception.Version);
        exception.Explain(command.Explanation);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var record = db.AttendanceRecords.Single(item => item.Id == exception.AttendanceRecordId);
            var manager = db.ManagerAssignments.SingleOrDefault(item =>
                item.EmployeeId == record.EmployeeId
                && item.EffectiveFrom <= record.BusinessDate
                && (item.EffectiveTo == null || item.EffectiveTo >= record.BusinessDate))
                ?? throw new UseCaseException(
                    FailureKind.Conflict,
                    "DIRECT_MANAGER_REQUIRED",
                    "Nhân viên chưa có quản lý trực tiếp tại ngày chấm công.");
            approvalTasks.Project(
                "AttendanceAdjustment",
                exception.Id,
                exception.Version,
                exception.AppliedWorkflowVersionId,
                "ManagerReview",
                ApprovalTaskStatus.Open,
                record.EmployeeId,
                manager.ManagerEmployeeId,
                CanonicalPermissions.AttendanceConfirmException,
                envelope.CorrelationId);
            var receipt = mutations.RecordCommit(
                "attendance.explain",
                "CAP-REQ-005",
                nameof(AttendanceException),
                exception.Id,
                exception.Version,
                "Explained",
                envelope,
                [$"attendance-exception:{exception.Id}", "manager-exception-queue"]);
            await Task.CompletedTask;
            return (ToResult(exception), receipt);
        }, cancellationToken);
    }

    public async Task<(AttendanceExceptionResult Exception, MutationReceipt Receipt)> ManagerDecideAsync(
        Guid exceptionId,
        ManagerAttendanceDecisionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.confirm-exception", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayException = Guard.Available(db.AttendanceExceptions.SingleOrDefault(
                item => item.Id == replayId));
            return (
                ToResult(replayException),
                MutationSupport.ReplayReceipt(replay, replayException.Version));
        }
        var managerEmployeeId = RequireEmployee();
        var projection = (
            from exception in db.AttendanceExceptions
            join record in db.AttendanceRecords
                on exception.AttendanceRecordId equals record.Id
            join assignment in db.ManagerAssignments
                on record.EmployeeId equals assignment.EmployeeId
            where exception.Id == exceptionId
                  && assignment.IsCurrent
                  && assignment.ManagerEmployeeId == managerEmployeeId
            select new { Exception = exception, Record = record })
            .SingleOrDefault();
        if (projection is null)
            throw Unavailable();
        RequireInCurrentScope(projection.Record.EmployeeId);
        RequireExpectedVersion(envelope, projection.Exception.Version);
        var confirm = command.Action switch
        {
            "Confirm" => true,
            "Return" => false,
            _ => throw new UseCaseException(
                FailureKind.Validation, "INVALID_DECISION",
                "Quyết định của quản lý không hợp lệ.")
        };
        projection.Exception.ManagerDecide(confirm);
        var historyId = Guid.NewGuid();

        return await db.ExecuteInTransactionAsync(async token =>
        {
            if (confirm)
            {
                approvalTasks.Project(
                    "AttendanceAdjustment",
                    projection.Exception.Id,
                    projection.Exception.Version,
                    projection.Exception.AppliedWorkflowVersionId,
                    "HRFinalReview",
                    ApprovalTaskStatus.Open,
                    projection.Record.EmployeeId,
                    null,
                    CanonicalPermissions.AttendanceResolveException,
                    envelope.CorrelationId);
            }
            else
            {
                approvalTasks.Project(
                    "AttendanceAdjustment",
                    projection.Exception.Id,
                    projection.Exception.Version,
                    projection.Exception.AppliedWorkflowVersionId,
                    "ManagerReview",
                    ApprovalTaskStatus.WaitingForRequester,
                    projection.Record.EmployeeId,
                    managerEmployeeId,
                    CanonicalPermissions.AttendanceConfirmException,
                    envelope.CorrelationId);
            }
            db.Add(new AttendanceExceptionDecision(
                Guid.NewGuid(),
                projection.Exception.Id,
                current.GetRequired().Revision,
                command.Action,
                command.Comment,
                DateTimeOffset.UtcNow,
                historyId));
            var receipt = mutations.RecordCommit(
                "attendance.confirm-exception",
                "CAP-REQ-005",
                nameof(AttendanceException),
                projection.Exception.Id,
                projection.Exception.Version,
                command.Action,
                envelope,
                [$"attendance-exception:{projection.Exception.Id}", "hr-attendance-readiness"],
                command.Comment,
                historyId);
            await Task.CompletedTask;
            return (ToResult(projection.Exception), receipt);
        }, cancellationToken);
    }

    public async Task<(AttendanceExceptionResult Exception, MutationReceipt Receipt)> HrDecideAsync(
        Guid exceptionId,
        HrAttendanceExceptionDecisionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new UseCaseException(FailureKind.Validation, "REASON_REQUIRED", "HR phải nhập lý do xử lý ngoại lệ.");

        var replay = mutations.FindReplay("attendance.hr-decide-exception", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayException = Guard.Available(db.AttendanceExceptions.SingleOrDefault(item => item.Id == replayId));
            return (ToResult(replayException), MutationSupport.ReplayReceipt(replay, replayException.Version));
        }

        var projection = (
            from exception in db.AttendanceExceptions
            join record in db.AttendanceRecords on exception.AttendanceRecordId equals record.Id
            select new { Exception = exception, Record = record })
            .SingleOrDefault(item => item.Exception.Id == exceptionId);
        if (projection is null) throw Unavailable();
        RequireInCurrentScope(projection.Record.EmployeeId);
        RequireExpectedVersion(envelope, projection.Exception.Version);

        switch (command.Action)
        {
            case "Resolve":
                projection.Exception.HrResolve();
                break;
            case "Reject":
                projection.Exception.HrReject();
                break;
            default:
                throw new UseCaseException(FailureKind.Validation, "INVALID_DECISION", "Quyết định HR không hợp lệ.");
        }

        var historyId = Guid.NewGuid();
        return await db.ExecuteInTransactionAsync(async token =>
        {
            if (command.Action == "Resolve")
            {
                approvalTasks.Project(
                    "AttendanceAdjustment",
                    projection.Exception.Id,
                    projection.Exception.Version,
                    projection.Exception.AppliedWorkflowVersionId,
                    null,
                    ApprovalTaskStatus.Completed,
                    projection.Record.EmployeeId,
                    null,
                    CanonicalPermissions.AttendanceResolveException,
                    envelope.CorrelationId);
            }
            else
            {
                var manager = db.ManagerAssignments.SingleOrDefault(item =>
                    item.EmployeeId == projection.Record.EmployeeId
                    && item.EffectiveFrom <= projection.Record.BusinessDate
                    && (item.EffectiveTo == null || item.EffectiveTo >= projection.Record.BusinessDate))
                    ?? throw new UseCaseException(
                        FailureKind.Conflict,
                        "DIRECT_MANAGER_REQUIRED",
                        "Nhân viên chưa có quản lý trực tiếp tại ngày chấm công.");
                approvalTasks.Project(
                    "AttendanceAdjustment",
                    projection.Exception.Id,
                    projection.Exception.Version,
                    projection.Exception.AppliedWorkflowVersionId,
                    "ManagerReview",
                    ApprovalTaskStatus.WaitingForRequester,
                    projection.Record.EmployeeId,
                    manager.ManagerEmployeeId,
                    CanonicalPermissions.AttendanceConfirmException,
                    envelope.CorrelationId);
            }
            var receipt = mutations.RecordCommit(
                "attendance.hr-decide-exception",
                "CAP-REQ-005",
                nameof(AttendanceException),
                projection.Exception.Id,
                projection.Exception.Version,
                command.Action,
                envelope,
                [$"attendance-exception:{projection.Exception.Id}", "hr-attendance-readiness"],
                command.Reason,
                historyId);
            await Task.CompletedTask;
            return (ToResult(projection.Exception), receipt);
        }, cancellationToken);
    }

    public async Task<(AttendanceRecordResult Record, MutationReceipt Receipt)> AdjustAsync(
        Guid recordId,
        AdjustAttendanceCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.adjust", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayRecord = ScopedRecord(replayId);
            return (
                ToResult(replayRecord),
                MutationSupport.ReplayReceipt(replay, replayRecord.Version));
        }
        var record = ScopedRecord(recordId);
        var period = Guard.Available(db.AttendancePeriods.SingleOrDefault(
            item => item.Id == record.PeriodId));
        if (period.Status == AttendancePeriodStatus.Closed)
            throw new UseCaseException(
                FailureKind.Conflict, "PERIOD_CLOSED",
                "Kỳ công đã chốt; phải mở lại trước khi điều chỉnh.");

        var resolvedException = db.AttendanceExceptions
            .Where(item => item.AttendanceRecordId == record.Id)
            .OrderByDescending(item => item.Version)
            .FirstOrDefault();
        if (resolvedException is null || resolvedException.ReviewState != AttendanceExceptionState.HRResolved)
            throw new UseCaseException(
                FailureKind.Conflict, "ATTENDANCE_EXCEPTION_REQUIRED",
                "Chỉ được điều chỉnh bản ghi sau khi ngoại lệ đã được HR xử lý.");

        RequireExpectedVersion(envelope, record.Version);
        var previousCheckIn = record.CheckInAtUtc;
        var previousCheckOut = record.CheckOutAtUtc;
        record.Adjust(
            command.CorrectedCheckInAt?.ToUniversalTime(),
            command.CorrectedCheckOutAt?.ToUniversalTime());
        var historyId = Guid.NewGuid();

        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(new AttendanceAdjustment(
                Guid.NewGuid(),
                record.Id,
                previousCheckIn,
                previousCheckOut,
                record.CheckInAtUtc,
                record.CheckOutAtUtc,
                command.Reason,
                current.GetRequired().Revision,
                DateTimeOffset.UtcNow,
                historyId));
            var receipt = mutations.RecordCommit(
                "attendance.adjust",
                "CAP-REQ-005",
                nameof(AttendanceRecord),
                record.Id,
                record.Version,
                "Adjusted",
                envelope,
                [$"attendance:{record.Id}", "attendance-readiness", "hr-dashboard"],
                command.Reason,
                historyId);
            await Task.CompletedTask;
            return (ToResult(record), receipt);
        }, cancellationToken);
    }

    public async Task<(AttendancePeriodResult Period, MutationReceipt Receipt)> ClosePeriodAsync(
        Guid periodId,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.close", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayPeriod = ScopedPeriod(replayId);
            return (
                ToResult(replayPeriod),
                MutationSupport.ReplayReceipt(replay, replayPeriod.Version));
        }
        var period = ScopedPeriod(periodId);
        RequireExpectedVersion(envelope, period.Version);
        var unresolved = (
            from exception in db.AttendanceExceptions
            join record in db.AttendanceRecords
                on exception.AttendanceRecordId equals record.Id
            where record.PeriodId == period.Id
                  && exception.ReviewState != AttendanceExceptionState.HRResolved
                  && exception.ReviewState != AttendanceExceptionState.HRRejected
                  && exception.ReviewState != AttendanceExceptionState.Expired
            select exception.Id).Any();
        if (unresolved)
            throw new UseCaseException(
                FailureKind.Conflict, "UNRESOLVED_ATTENDANCE_EXCEPTIONS",
                "Kỳ công còn ngoại lệ chưa được xử lý.");
        var invalidChronology = db.AttendanceRecords.Any(record =>
            record.PeriodId == period.Id
            && record.CheckInAtUtc != null
            && record.CheckOutAtUtc != null
            && record.CheckOutAtUtc <= record.CheckInAtUtc);
        if (invalidChronology)
            throw new UseCaseException(
                FailureKind.Conflict, "INVALID_ATTENDANCE_CHRONOLOGY",
                "Kỳ công còn bản ghi có thời gian không hợp lệ.");
        if (period.Status != AttendancePeriodStatus.Closing)
            period.StartClosing(DateTimeOffset.UtcNow);
        period.Close(DateTimeOffset.UtcNow);

        return await PersistPeriodAsync(
            period, "attendance.close", "Closed", null, envelope, cancellationToken);
    }

    public async Task<(AttendancePeriodResult Period, MutationReceipt Receipt)> ReopenPeriodAsync(
        Guid periodId,
        ReasonCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("attendance.reopen", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayPeriod = ScopedPeriod(replayId);
            return (
                ToResult(replayPeriod),
                MutationSupport.ReplayReceipt(replay, replayPeriod.Version));
        }
        var period = ScopedPeriod(periodId);
        RequireExpectedVersion(envelope, period.Version);
        period.Reopen(command.Reason, DateTimeOffset.UtcNow);
        return await PersistPeriodAsync(
            period, "attendance.reopen", "Reopened", command.Reason,
            envelope, cancellationToken);
    }

    private async Task<(AttendancePeriodResult Period, MutationReceipt Receipt)> PersistPeriodAsync(
        AttendancePeriod period,
        string operation,
        string transition,
        string? reason,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                operation,
                "CAP-REQ-005",
                nameof(AttendancePeriod),
                period.Id,
                period.Version,
                transition,
                envelope,
                [$"attendance-period:{period.Id}", "payroll-readiness", "hr-dashboard"],
                reason);
            await Task.CompletedTask;
            return (ToResult(period), receipt);
        }, cancellationToken);

    private AttendanceRecord ScopedRecord(Guid recordId)
    {
        var context = current.GetRequired();
        return Guard.Available((
            from record in db.AttendanceRecords
            where record.Id == recordId
                  && db.OrganizationAssignments.Any(assignment =>
                      assignment.EmployeeId == record.EmployeeId
                      && assignment.EffectiveFrom <= record.BusinessDate
                      && (assignment.EffectiveTo == null || assignment.EffectiveTo >= record.BusinessDate)
                      && db.OrganizationScopeNodes.Any(scopeNode =>
                          scopeNode.ScopeVersionId == context.ScopeVersionId
                          && scopeNode.OrganizationNodeId == assignment.OrganizationNodeId))
            select record).SingleOrDefault());
    }

    private AttendancePeriod ScopedPeriod(Guid periodId)
    {
        var context = current.GetRequired();
        return Guard.Available(db.AttendancePeriods.SingleOrDefault(
            item => item.Id == periodId && item.ScopeVersionId == context.ScopeVersionId));
    }

    private void RequireInCurrentScope(Guid employeeId)
    {
        var scopeVersionId = current.GetRequired().ScopeVersionId;
        var visible = (
            from employee in db.Employees
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where employee.Id == employeeId && scopeNode.ScopeVersionId == scopeVersionId
            select employee.Id).Any();
        if (!visible)
            throw Unavailable();
    }

    private Guid RequireEmployee() =>
        current.GetRequired().EmployeeId ?? throw Unavailable();

    private static void RequireExpectedVersion(CommandEnvelope envelope, long actual)
    {
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(
                FailureKind.Validation, "EXPECTED_VERSION_REQUIRED",
                "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, actual);
    }

    private static void ValidateDateRange(DateOnly fromDate, DateOnly toDate)
    {
        if (toDate < fromDate || toDate.DayNumber - fromDate.DayNumber > 366)
            throw new UseCaseException(
                FailureKind.Validation, "INVALID_DATE_RANGE",
                "Khoảng ngày không hợp lệ hoặc vượt quá 366 ngày.");
    }

    private static AttendanceRecordState? ParseState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state)) return null;
        return Enum.TryParse<AttendanceRecordState>(state.Trim(), true, out var parsed)
            ? parsed
            : throw new UseCaseException(
                FailureKind.Validation,
                "INVALID_ATTENDANCE_STATE",
                "Invalid attendance state.");
    }

    private static AttendanceDayResult? ParseDayResult(string? result)
    {
        if (string.IsNullOrWhiteSpace(result)) return null;
        return Enum.TryParse<AttendanceDayResult>(result.Trim(), true, out var parsed)
            ? parsed
            : throw new UseCaseException(
                FailureKind.Validation,
                "INVALID_ATTENDANCE_RESULT",
                "Invalid attendance result.");
    }

    private static AttendanceExceptionState? ParseExceptionState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state)) return null;
        return Enum.TryParse<AttendanceExceptionState>(state.Trim(), true, out var parsed)
            ? parsed
            : throw new UseCaseException(
                FailureKind.Validation,
                "INVALID_ATTENDANCE_EXCEPTION_STATE",
                "Invalid attendance exception state.");
    }

    private static DateOnly VietnamBusinessDate(DateTimeOffset instant)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Ho_Chi_Minh");
        return DateOnly.FromDateTime(
             TimeZoneInfo.ConvertTime(instant, timeZone).DateTime);
    }

    private static AttendanceVerificationEvidenceResult ToVerificationEvidence(
        AttendanceVerificationSession session) =>
        new(
            session.Id,
            session.Action,
            session.CurrentStep.ToString(),
            session.CreatedAtUtc,
            session.CompletedAtUtc,
            new AttendanceVerificationStepResult(
                session.WifiVerifiedAtUtc is null ? "NotVerified" : "Verified",
                session.WifiVerifiedAtUtc,
                MaskReference(session.VerifiedNetworkReference)),
            new AttendanceVerificationStepResult(
                session.GpsVerifiedAtUtc is null ? "NotVerified" : "Verified",
                session.GpsVerifiedAtUtc,
                session.GpsVerifiedAtUtc is null ? null : "Geofence",
                session.DistanceMeters,
                session.GpsAccuracyMeters),
            new AttendanceVerificationStepResult(
                session.QrVerifiedAtUtc is null ? "NotVerified" : "Verified",
                session.QrVerifiedAtUtc,
                session.QrVerifiedAtUtc is null ? null : "Office QR"),
            new AttendanceVerificationStepResult(
                session.FaceVerifiedAtUtc is null ? "NotVerified" : "Verified",
                session.FaceVerifiedAtUtc,
                session.FaceVerifiedAtUtc is null ? null : "Face evidence",
                MatchScore: session.FaceMatchScore,
                LivenessScore: session.FaceLivenessScore,
                DecisionThreshold: session.FaceDecisionThreshold,
                ProviderVersion: session.FaceProviderVersion,
                EvidenceImageAvailable: !string.IsNullOrWhiteSpace(session.FaceProviderReference)));

    private static string? MaskReference(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Length <= 4 ? "••••" : $"••••{value[^4..]}";

    private static AttendanceRecordResult ToResult(AttendanceRecord record) =>
        new(
            record.Id, record.EmployeeId, record.BusinessDate,
            record.CheckInAtUtc, record.CheckOutAtUtc, record.State,
            record.SourceType, record.Version, record.ScheduledAttendanceDayId,
            record.ShiftVersionId, record.AttendancePolicyVersionId,
             record.OrganizationAssignmentId, null, null, record.DayResult,
             record.LateMinutes, record.EarlyLeaveMinutes, PeriodId: record.PeriodId);

    private AttendanceRecordResult Enrich(AttendanceRecord record)
    {
        var employee = db.Employees.Single(item => item.Id == record.EmployeeId);
        var scheduledDay = db.ScheduledAttendanceDays.SingleOrDefault(item => item.Id == record.ScheduledAttendanceDayId);
        var organizationAssignment = db.OrganizationAssignments.SingleOrDefault(item => item.Id == record.OrganizationAssignmentId);
        var organization = organizationAssignment is null
            ? null
            : db.OrganizationNodes.SingleOrDefault(item => item.Id == organizationAssignment.OrganizationNodeId);
        var managerAssignment = db.ManagerAssignments
            .Where(item => item.EmployeeId == record.EmployeeId
                && item.EffectiveFrom <= record.BusinessDate
                && (item.EffectiveTo == null || item.EffectiveTo >= record.BusinessDate))
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();
        var manager = managerAssignment is null
            ? null
            : db.Employees.SingleOrDefault(item => item.Id == managerAssignment.ManagerEmployeeId);
        var shift = record.ShiftVersionId is Guid shiftVersionId
            ? (from version in db.WorkShiftVersions
               join workShift in db.WorkShifts on version.WorkShiftId equals workShift.Id
               where version.Id == shiftVersionId
               select workShift).SingleOrDefault()
            : null;
        var policy = from version in db.PolicyVersions
                     join policyRow in db.Policies on version.PolicyId equals policyRow.Id
                     where version.Id == record.AttendancePolicyVersionId
                     select policyRow;
        var policyRowResult = policy.SingleOrDefault();
        var overtimeMinutes = (db.OvertimeRequests
            .Where(item => item.RequesterId == record.EmployeeId
                && item.Date == record.BusinessDate
                && item.Status == OvertimeRequestStatus.Approved)
            .Sum(item => (decimal?)item.Hours) ?? 0m) * 60m;
        return new AttendanceRecordResult(
            record.Id, record.EmployeeId, record.BusinessDate,
            record.CheckInAtUtc, record.CheckOutAtUtc, record.State,
            record.SourceType, record.Version, record.ScheduledAttendanceDayId,
            record.ShiftVersionId, record.AttendancePolicyVersionId,
             record.OrganizationAssignmentId, scheduledDay?.ExpectedStartAtUtc,
             scheduledDay?.ExpectedEndAtUtc, record.DayResult, record.LateMinutes,
             record.EarlyLeaveMinutes, employee.EmployeeNumber, employee.DisplayName,
             organization?.Code, organization?.Name, manager?.Id,
             manager?.EmployeeNumber, manager?.DisplayName, record.PeriodId,
             shift?.Code, shift?.Name, policyRowResult?.Code, policyRowResult?.Name,
             overtimeMinutes);
    }

    private WorkflowVersion ResolveWorkflow(DateOnly date)
    {
        var candidates=(from version in db.WorkflowVersions
                        join definition in db.WorkflowDefinitions on version.WorkflowDefinitionId equals definition.Id
                        where definition.SourceType=="AttendanceAdjustment"
                              && version.RouteTemplateCode=="ATTENDANCE_MANAGER_HR"
                              && version.LifecycleStatus==WorkflowLifecycle.Active
                              && version.EffectiveFrom<=date
                              && (version.EffectiveTo==null||version.EffectiveTo>=date)
                        select version).Take(2).ToList();
        if(candidates.Count!=1)throw new UseCaseException(FailureKind.Conflict,"WORKFLOW_REQUIRED","Không xác định được đúng một Attendance Workflow Active.");
        return candidates[0];
    }

    private static AttendanceExceptionResult ToResult(AttendanceException exception) =>
        new(
            exception.Id, exception.AttendanceRecordId, exception.ExceptionType,
            exception.Explanation, exception.ReviewState, exception.Version, exception.DueAtUtc);

    private static AttendancePeriodResult ToResult(AttendancePeriod period) =>
        new(period.Id, period.StartDate, period.EndDate, period.Status, period.Version,
            period.CompanyOrganizationNodeId);

    private static UseCaseException Unavailable() =>
        new(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Không thể cung cấp tài nguyên này.");
}
