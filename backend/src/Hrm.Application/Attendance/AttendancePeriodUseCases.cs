using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Attendance;
using Hrm.Domain.Calendar;
using Hrm.Domain.Employees;
using Hrm.Domain.Organization;
using Hrm.Domain.Policy;

namespace Hrm.Application.Attendance;

public sealed record CreateAttendancePeriodCommand(int Year, int Month);

public sealed record AttendancePeriodCreationResult(
    AttendancePeriodResult Period,
    Guid CompanyOrganizationNodeId,
    int ScheduledDayCount,
    int WorkDayCount);

public sealed record AttendancePeriodReadinessResult(
    Guid PeriodId,
    AttendancePeriodStatus Status,
    int ScheduledDayCount,
    int WorkDayCount,
    int PresentOrAdjustedCount,
    int PendingExceptionCount,
    int MissingAttendanceCount,
    bool CanClose,
    IReadOnlyList<string> BlockingReasons);

public sealed record AttendancePeriodPreflightFailure(
    string Code,
    string Detail);

/// <summary>
/// Owns period creation and the immutable scheduled-day snapshot.
/// Punching and exception workflows stay in AttendanceUseCases.
/// </summary>
public sealed class AttendancePeriodUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations)
{
    /// <summary>
    /// Performs the non-mutating preflight needed to return a normal API response
    /// for the most common schedule creation error. This intentionally does not
    /// throw so a debugger cannot pause the API before the UI receives the error.
    /// </summary>
    public AttendancePeriodPreflightFailure? FindPreflightFailure(
        CreateAttendancePeriodCommand command,
        bool allowExistingPeriod = false)
    {
        if (command.Year is < 2000 or > 2100 || command.Month is < 1 or > 12)
            return new AttendancePeriodPreflightFailure(
                "INVALID_ATTENDANCE_PERIOD_MONTH",
                "Năm phải từ 2000 đến 2100 và tháng phải từ 1 đến 12.");

        var start = new DateOnly(command.Year, command.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var context = current.GetRequired();
        var company = db.OrganizationNodes.SingleOrDefault(node =>
            node.NodeType == "Company" && node.ParentId == null &&
            node.EffectiveFrom <= start && (node.EffectiveTo == null || node.EffectiveTo >= start));
        if (company is null)
            return new AttendancePeriodPreflightFailure(
                "COMPANY_ROOT_REQUIRED",
                "Chưa có Company root đang hiệu lực để tạo kỳ công.");
        if (db.AttendancePeriods.Any(period =>
                (period.CompanyOrganizationNodeId == company.Id ||
                 period.ScopeVersionId == context.ScopeVersionId) &&
                period.StartDate == start))
        {
            if (allowExistingPeriod) return null;
            return new AttendancePeriodPreflightFailure(
                "ATTENDANCE_PERIOD_DUPLICATE_MONTH",
                "Mỗi tháng chỉ được có một kỳ công toàn công ty.");
        }

        var policy = (from version in db.PolicyVersions
                      join policyItem in db.Policies on version.PolicyId equals policyItem.Id
                      where policyItem.PolicyType == PolicyTypes.Attendance &&
                          version.LifecycleStatus == PolicyLifecycle.Active &&
                          version.EffectiveFrom <= start &&
                          (version.EffectiveTo == null || version.EffectiveTo >= start)
                      orderby version.EffectiveFrom descending
                      select version).FirstOrDefault();
        if (policy is null)
            return new AttendancePeriodPreflightFailure(
                "ATTENDANCE_POLICY_REQUIRED",
                "Chưa có Attendance Policy Active phù hợp để tạo kỳ công.");

        var calendar = FindBusinessCalendarVersion(start);
        if (calendar is null)
            return new AttendancePeriodPreflightFailure(
                "BUSINESS_CALENDAR_REQUIRED",
                $"Chưa có Lịch doanh nghiệp Published cho năm {start.Year}.");

        var employees = db.Employees
            .Where(employee => employee.EmploymentStatus == "Active")
            .ToList();
        if (employees.Count == 0)
            return new AttendancePeriodPreflightFailure(
                "ACTIVE_EMPLOYEES_REQUIRED",
                "Chưa có nhân viên Active để sinh lịch cần công.");

        var assignments = db.OrganizationAssignments.ToList();
        var nodes = db.OrganizationNodes.ToDictionary(node => node.Id);
        var schedules = db.BlockShiftSchedules
            .Where(schedule => schedule.Status == ShiftScheduleStatus.Active)
            .ToList();
        var days = db.BlockShiftScheduleDays.ToList();
        var shiftVersions = db.WorkShiftVersions
            .Where(version => version.Status == ShiftVersionStatus.Active)
            .ToList();
        var calendarDays = db.CalendarDayOverrides
            .Where(day => day.CalendarVersionId == calendar.Id && !day.IsRemoved)
            .ToList();

        foreach (var employee in employees)
        {
            for (var date = start; date <= end; date = date.AddDays(1))
            {
                if (!IsEmployedOn(employee, date))
                    continue;

                var hasAssignment = assignments.Any(item =>
                    item.EmployeeId == employee.Id &&
                    item.EffectiveFrom <= date &&
                    (item.EffectiveTo == null || item.EffectiveTo >= date));
                if (!hasAssignment)
                    return new AttendancePeriodPreflightFailure(
                        "EMPLOYEE_ORGANIZATION_ASSIGNMENT_REQUIRED",
                        $"Nhân viên {employee.EmployeeNumber} chưa có phân công tổ chức tại {date:yyyy-MM-dd}.");

                var calendarDay = calendarDays.SingleOrDefault(day => day.BusinessDate == date);
                if (calendarDay?.DayType is CalendarDayType.PublicHoliday or CalendarDayType.CompanyHoliday)
                    continue;

                var assignment = assignments
                    .Where(item => item.EmployeeId == employee.Id && item.EffectiveFrom <= date &&
                        (item.EffectiveTo == null || item.EffectiveTo >= date))
                    .OrderByDescending(item => item.EffectiveFrom)
                    .First();
                var scheduleScopeId = ResolveScheduleScope(assignment.OrganizationNodeId, nodes);
                if (scheduleScopeId is null)
                    return new AttendancePeriodPreflightFailure(
                        "SCHEDULE_SCOPE_REQUIRED",
                        $"Nhân viên {employee.EmployeeNumber} chưa thuộc Khối hoặc Công ty có cấu hình ca tại {date:yyyy-MM-dd}.");

                var schedule = schedules
                    .Where(item => item.OrganizationNodeId == scheduleScopeId.Value && item.IsEffectiveOn(date))
                    .OrderByDescending(item => item.EffectiveFrom)
                    .FirstOrDefault();
                if (schedule is null)
                    return new AttendancePeriodPreflightFailure(
                        "SHIFT_SCHEDULE_NOT_CONFIGURED",
                        $"Khối hoặc Công ty chưa có lịch ca tại {date:yyyy-MM-dd}.");

                var dayOfWeek = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
                var scheduleDay = days.SingleOrDefault(item =>
                    item.BlockShiftScheduleId == schedule.Id && item.DayOfWeek == dayOfWeek);
                if (scheduleDay is null)
                    return new AttendancePeriodPreflightFailure(
                        "SHIFT_SCHEDULE_PATTERN_REQUIRED",
                        $"Lịch ca của Khối thiếu cấu hình thứ {dayOfWeek}.");

                var shift = scheduleDay.ShiftVersionId is Guid shiftId
                    ? shiftVersions
                        .Where(item => item.Id == shiftId && item.IsEffectiveOn(date))
                        .OrderByDescending(item => item.EffectiveFrom)
                        .FirstOrDefault()
                    : null;
                if (scheduleDay.DayType == ShiftScheduleDayType.WorkDay && shift is null)
                    return new AttendancePeriodPreflightFailure(
                        "SHIFT_VERSION_NOT_EFFECTIVE",
                        $"Shift Version không hiệu lực tại {date:yyyy-MM-dd}.");
            }
        }

        return null;
    }

    /// <summary>
    /// Ensures that the requested company month has exactly one period.
    /// Existing periods are returned as-is; only a missing period goes through
    /// the normal dependency validation and snapshot transaction.
    /// </summary>
    public async Task<(AttendancePeriodCreationResult Result, MutationReceipt? Receipt)> EnsureAsync(
        CreateAttendancePeriodCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        ValidateMonth(command);
        var start = new DateOnly(command.Year, command.Month, 1);
        var context = current.GetRequired();
        var company = db.OrganizationNodes.SingleOrDefault(node =>
            node.NodeType == "Company" && node.ParentId == null
            && node.EffectiveFrom <= start
            && (node.EffectiveTo == null || node.EffectiveTo >= start));

        if (company is not null)
        {
            var existing = db.AttendancePeriods.SingleOrDefault(period =>
                period.CompanyOrganizationNodeId == company.Id
                && period.ScopeVersionId == context.ScopeVersionId
                && period.StartDate == start);
            if (existing is not null)
            {
                var days = db.ScheduledAttendanceDays
                    .Where(day => day.PeriodId == existing.Id)
                    .ToList();
                var addedRecords = EnsureScheduledAttendanceRecords(existing, days);
                MutationReceipt? receipt = null;
                if (addedRecords > 0)
                {
                    receipt = await db.ExecuteInTransactionAsync(async _ =>
                    {
                        var commit = mutations.RecordCommit(
                            "attendance-period.materialize-records", "CAP-REQ-005", nameof(AttendancePeriod), existing.Id,
                            existing.Version, "AttendanceRecordsMaterialized", envelope,
                            [$"attendance-period:{existing.Id}", "attendance-records", "payroll-readiness"]);
                        await Task.CompletedTask;
                        return commit;
                    }, cancellationToken);
                }
                return (
                    new AttendancePeriodCreationResult(
                        ToResult(existing),
                        company.Id,
                        days.Count,
                        days.Count(day => day.DayType == ScheduledAttendanceDayType.WorkDay)),
                    receipt);
            }
        }

        var created = await CreateAsync(command, envelope, cancellationToken);
        return (created.Result, created.Receipt);
    }

    public async Task<(AttendancePeriodCreationResult Result, MutationReceipt Receipt)> CreateAsync(
        CreateAttendancePeriodCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        ValidateMonth(command);
        var start = new DateOnly(command.Year, command.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var context = current.GetRequired();

        var company = db.OrganizationNodes.SingleOrDefault(node =>
            node.NodeType == "Company" && node.ParentId == null &&
            node.EffectiveFrom <= start && (node.EffectiveTo == null || node.EffectiveTo >= start));
        if (company is null)
            throw new UseCaseException(FailureKind.Conflict, "COMPANY_ROOT_REQUIRED",
                "Chưa có Company root đang hiệu lực để tạo kỳ công.");
        if (db.AttendancePeriods.Any(period =>
                (period.CompanyOrganizationNodeId == company.Id ||
                 period.ScopeVersionId == context.ScopeVersionId) &&
                period.StartDate == start))
            throw new UseCaseException(FailureKind.Conflict, "ATTENDANCE_PERIOD_DUPLICATE_MONTH",
                "Mỗi tháng chỉ được có một kỳ công toàn công ty.");

        var policy = FindAttendancePolicy(start);
        var calendar = FindBusinessCalendarVersion(start) ?? throw new UseCaseException(
            FailureKind.Conflict, "BUSINESS_CALENDAR_REQUIRED",
            $"Chưa có Lịch doanh nghiệp Published cho năm {start.Year}.");
        var employees = db.Employees
            .Where(employee => employee.EmploymentStatus == "Active")
            .ToList();
        if (employees.Count == 0)
            throw new UseCaseException(FailureKind.Conflict, "ACTIVE_EMPLOYEES_REQUIRED",
                "Chưa có nhân viên Active để sinh lịch cần công.");

        var period = new AttendancePeriod(Guid.NewGuid(), context.ScopeVersionId, start, end, policy.Id, calendar.Id);
        period.SetCompanyOrganizationNode(company.Id);
        var scheduledDays = BuildSchedule(period, employees, policy.Id, calendar.Id, start, end);
        if (scheduledDays.Count == 0)
            throw new UseCaseException(FailureKind.Conflict, "SCHEDULED_DAYS_REQUIRED",
                "Không sinh được lịch cần công từ cấu hình ca hiện hành.");

        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(period);
            foreach (var day in scheduledDays) db.Add(day);
            AddScheduledAttendanceRecords(period, scheduledDays);
            var commit = mutations.RecordCommit(
                "attendance-period.create", "CAP-REQ-005", nameof(AttendancePeriod), period.Id,
                period.Version, "CreatedAndScheduled", envelope,
                [$"attendance-period:{period.Id}", "attendance-schedule", "payroll-readiness"]);
            await Task.CompletedTask;
            return commit;
        }, cancellationToken);

        var result = new AttendancePeriodCreationResult(
            ToResult(period), company.Id, scheduledDays.Count,
            scheduledDays.Count(day => day.DayType == ScheduledAttendanceDayType.WorkDay));
                return (result, receipt);
    }

    public AttendancePeriodReadinessResult Readiness(Guid periodId)
    {
        var period = FindVisiblePeriod(periodId);
        var days = db.ScheduledAttendanceDays.Where(day => day.PeriodId == period.Id).ToList();
        var records = db.AttendanceRecords.Where(record => record.PeriodId == period.Id).ToList();
        var recordIds = records.Select(record => record.Id).ToHashSet();
        var recordsByScheduledDay = records.ToDictionary(record => record.ScheduledAttendanceDayId);
        var pendingExceptions = db.AttendanceExceptions.Count(exception =>
            recordIds.Contains(exception.AttendanceRecordId) &&
            exception.ReviewState != AttendanceExceptionState.HRResolved
            && exception.ReviewState != AttendanceExceptionState.HRRejected
            && exception.ReviewState != AttendanceExceptionState.Expired);
        var missing = days.Count(day => day.DayType == ScheduledAttendanceDayType.WorkDay &&
            (!recordsByScheduledDay.TryGetValue(day.Id, out var record)
             || record.State == AttendanceRecordState.NotCheckedIn));
        var invalidChronology = records.Any(record => record.CheckInAtUtc is not null &&
            record.CheckOutAtUtc is not null && record.CheckOutAtUtc <= record.CheckInAtUtc);
        var reasons = new List<string>();
        if (pendingExceptions > 0) reasons.Add("UNRESOLVED_ATTENDANCE_EXCEPTIONS");
        if (missing > 0) reasons.Add("MISSING_ATTENDANCE");
        if (invalidChronology) reasons.Add("INVALID_ATTENDANCE_CHRONOLOGY");
        if (period.Status == AttendancePeriodStatus.Closed) reasons.Add("PERIOD_CLOSED");
        return new AttendancePeriodReadinessResult(
            period.Id, period.Status, days.Count,
            days.Count(day => day.DayType == ScheduledAttendanceDayType.WorkDay),
            records.Count(record => record.State is AttendanceRecordState.CheckedOut or AttendanceRecordState.Adjusted),
            pendingExceptions, missing, reasons.Count == 0, reasons);
    }

    public async Task<(AttendancePeriodResult Period, MutationReceipt Receipt)> StartClosingAsync(
        Guid periodId, CommandEnvelope envelope, CancellationToken cancellationToken)
    {
        var period = FindVisiblePeriod(periodId);
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED",
                "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, period.Version);
        var readiness = Readiness(periodId);
        if (!readiness.CanClose)
            throw new UseCaseException(FailureKind.Conflict, "ATTENDANCE_PERIOD_NOT_READY",
                $"Kỳ công chưa sẵn sàng đóng: {string.Join(", ", readiness.BlockingReasons)}.");
        period.StartClosing(DateTimeOffset.UtcNow);
        return await db.ExecuteInTransactionAsync(async _ =>
        {
            var receipt = mutations.RecordCommit(
                "attendance-period.start-closing", "CAP-REQ-005", nameof(AttendancePeriod), period.Id,
                period.Version, "Closing", envelope,
                [$"attendance-period:{period.Id}", "payroll-readiness"]);
            await Task.CompletedTask;
            return (ToResult(period), receipt);
        }, cancellationToken);
    }

    private List<ScheduledAttendanceDay> BuildSchedule(
        AttendancePeriod period,
        IReadOnlyList<EmployeeRecord> employees,
        Guid policyId,
        Guid businessCalendarVersionId,
        DateOnly start,
        DateOnly end)
    {
        var nodes = db.OrganizationNodes.ToDictionary(node => node.Id);
        var assignments = db.OrganizationAssignments.ToList();
        var schedules = db.BlockShiftSchedules.Where(schedule => schedule.Status == ShiftScheduleStatus.Active).ToList();
        var days = db.BlockShiftScheduleDays.ToList();
        var shiftVersions = db.WorkShiftVersions
            .Where(version => version.Status == ShiftVersionStatus.Active)
            .ToList();
        var calendarDays = db.CalendarDayOverrides
            .Where(day => day.CalendarVersionId == businessCalendarVersionId && !day.IsRemoved)
            .ToList();
        var result = new List<ScheduledAttendanceDay>();

        foreach (var employee in employees)
        {
            for (var date = start; date <= end; date = date.AddDays(1))
            {
                if (!IsEmployedOn(employee, date))
                    continue;

                var assignment = assignments
                    .Where(item => item.EmployeeId == employee.Id && item.EffectiveFrom <= date &&
                        (item.EffectiveTo == null || item.EffectiveTo >= date))
                    .OrderByDescending(item => item.EffectiveFrom)
                    .FirstOrDefault();
                if (assignment is null)
                    throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_ORGANIZATION_ASSIGNMENT_REQUIRED",
                        $"Nhân viên {employee.EmployeeNumber} chưa có phân công tổ chức tại {date:yyyy-MM-dd}.");

                var calendarDay = calendarDays.SingleOrDefault(day => day.BusinessDate == date);
                if (calendarDay?.DayType is CalendarDayType.PublicHoliday or CalendarDayType.CompanyHoliday)
                {
                    result.Add(new ScheduledAttendanceDay(
                        Guid.NewGuid(), period.Id, employee.Id, date, null,
                        policyId, assignment.Id, null, null,
                        ScheduledAttendanceDayType.Holiday));
                    continue;
                }

                var scheduleScopeId = FindScheduleScope(assignment.OrganizationNodeId, nodes);
                var schedule = schedules.Where(item => item.OrganizationNodeId == scheduleScopeId && item.IsEffectiveOn(date))
                    .OrderByDescending(item => item.EffectiveFrom).FirstOrDefault();
                if (schedule is null)
                    throw new UseCaseException(FailureKind.Conflict, "SHIFT_SCHEDULE_NOT_CONFIGURED",
                        $"Khối hoặc Công ty chưa có lịch ca tại {date:yyyy-MM-dd}.");
                var dayOfWeek = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
                var scheduleDay = days.SingleOrDefault(item => item.BlockShiftScheduleId == schedule.Id && item.DayOfWeek == dayOfWeek);
                if (scheduleDay is null)
                    throw new UseCaseException(FailureKind.Conflict, "SHIFT_SCHEDULE_PATTERN_REQUIRED",
                        $"Lịch ca của Khối thiếu cấu hình thứ {dayOfWeek}.");
                 var shift = scheduleDay.ShiftVersionId is Guid shiftId
                    ? shiftVersions
                        .Where(item => item.Id == shiftId && item.IsEffectiveOn(date))
                        .OrderByDescending(item => item.EffectiveFrom)
                        .FirstOrDefault()
                    : null;
                if (scheduleDay.DayType == ShiftScheduleDayType.WorkDay && shift is null)
                    throw new UseCaseException(FailureKind.Conflict, "SHIFT_VERSION_NOT_EFFECTIVE",
                        $"Shift Version không hiệu lực tại {date:yyyy-MM-dd}.");
                DateTimeOffset? expectedStart = shift is null ? null : ToUtc(date, shift.StartLocalTime);
                DateTimeOffset? expectedEnd = shift is null ? null : ToUtc(date.AddDays(shift.EndDayOffset), shift.EndLocalTime);
                result.Add(new ScheduledAttendanceDay(
                    Guid.NewGuid(), period.Id, employee.Id, date, scheduleDay.ShiftVersionId,
                    policyId, assignment.Id, expectedStart, expectedEnd,
                    scheduleDay.DayType == ShiftScheduleDayType.DayOff
                        ? ScheduledAttendanceDayType.DayOff
                        : ScheduledAttendanceDayType.WorkDay));
            }
        }
        return result;
    }

    private int EnsureScheduledAttendanceRecords(AttendancePeriod period, IReadOnlyList<ScheduledAttendanceDay> days)
    {
        var existingDayIds = db.AttendanceRecords
            .Where(record => record.PeriodId == period.Id)
            .Select(record => record.ScheduledAttendanceDayId)
            .ToHashSet();
        var added = 0;
        foreach (var day in days.Where(item => item.DayType == ScheduledAttendanceDayType.WorkDay))
        {
            if (!existingDayIds.Add(day.Id)) continue;
            db.Add(AttendanceRecord.CreateScheduledAbsence(
                Guid.NewGuid(), day.Id, period.Id, day.EmployeeId, day.BusinessDate,
                day.ShiftVersionId, day.AttendancePolicyVersionId, day.OrganizationAssignmentId));
            added++;
        }
        return added;
    }

    private void AddScheduledAttendanceRecords(AttendancePeriod period, IReadOnlyList<ScheduledAttendanceDay> days) =>
        EnsureScheduledAttendanceRecords(period, days);

    private static bool IsEmployedOn(EmployeeRecord employee, DateOnly date) =>
        employee.EmploymentStartDate <= date &&
        (employee.EmploymentEndDate is null || employee.EmploymentEndDate >= date);

    private static Guid? ResolveScheduleScope(Guid nodeId, IReadOnlyDictionary<Guid, OrganizationNode> nodes)
    {
        var visited = new HashSet<Guid>();
        var current = nodes.GetValueOrDefault(nodeId);
        while (current is not null
            && current.NodeType is not ("Division" or "Company")
            && visited.Add(current.Id))
            current = current.ParentId is Guid parentId ? nodes.GetValueOrDefault(parentId) : null;
        return current?.NodeType is "Division" or "Company" ? current.Id : null;
    }

    private PolicyVersion FindAttendancePolicy(DateOnly date) =>
        (from version in db.PolicyVersions
         join policy in db.Policies on version.PolicyId equals policy.Id
         where policy.PolicyType == PolicyTypes.Attendance &&
             version.LifecycleStatus == PolicyLifecycle.Active && version.EffectiveFrom <= date &&
             (version.EffectiveTo == null || version.EffectiveTo >= date)
         orderby version.EffectiveFrom descending
         select version).FirstOrDefault() ?? throw new UseCaseException(
            FailureKind.Conflict, "ATTENDANCE_POLICY_REQUIRED",
            "Chưa có Attendance Policy Active phù hợp để tạo kỳ công.");

    private BusinessCalendarVersion? FindBusinessCalendarVersion(DateOnly date) =>
        db.BusinessCalendarVersions
            .Where(version => version.Year == date.Year && version.Status == CalendarVersionStatus.Published)
            .OrderByDescending(version => version.VersionNumber)
            .FirstOrDefault();

    private AttendancePeriod FindVisiblePeriod(Guid id)
    {
        var scope = current.GetRequired().ScopeVersionId;
        return Guard.Available(db.AttendancePeriods.SingleOrDefault(period =>
            period.Id == id && period.ScopeVersionId == scope));
    }

    private static Guid FindScheduleScope(Guid nodeId, IReadOnlyDictionary<Guid, OrganizationNode> nodes)
    {
        return ResolveScheduleScope(nodeId, nodes) ?? throw new UseCaseException(FailureKind.Conflict, "SCHEDULE_SCOPE_REQUIRED",
            "Nhân viên chưa thuộc Khối hoặc Công ty có cấu hình ca.");
    }

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time) =>
        new DateTimeOffset(date.ToDateTime(time), TimeSpan.FromHours(7)).ToUniversalTime();

    private static void ValidateMonth(CreateAttendancePeriodCommand command)
    {
        if (command.Year is < 2000 or > 2100 || command.Month is < 1 or > 12)
            throw new UseCaseException(FailureKind.Validation, "INVALID_ATTENDANCE_PERIOD_MONTH",
                "Năm/tháng kỳ công không hợp lệ.");
    }

    private static AttendancePeriodResult ToResult(AttendancePeriod period) =>
        new(period.Id, period.StartDate, period.EndDate, period.Status, period.Version,
            period.CompanyOrganizationNodeId);
}
