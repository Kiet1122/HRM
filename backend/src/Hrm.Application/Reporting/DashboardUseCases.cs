using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.Attendance;
using Hrm.Domain.Leave;
using Hrm.Domain.Payroll;

namespace Hrm.Application.Reporting;

public sealed record MetricResult(string MetricCode, int DefinitionVersion, string Name, decimal? Value, string Unit, DateTimeOffset AsOf, string Freshness, string? SuppressionReason, string Source);
public sealed record DashboardResult(string Scope, DateTimeOffset AsOf, string Freshness, IReadOnlyList<MetricResult> Metrics);

public sealed class DashboardUseCases(IHrmDbContext db, ICurrentAccessContext current)
{
    public DashboardResult Self() => BuildDashboard("Self", SelfEmployeeIds(), false);

    public DashboardResult Manager()
    {
        RequireActor(ActorType.Manager);
        var managerId = current.GetRequired().EmployeeId ?? throw new UseCaseException(FailureKind.Unavailable, "EMPLOYEE_CONTEXT_REQUIRED", "Tài khoản chưa liên kết nhân viên.");
        var ids = db.ManagerAssignments.Where(x => x.ManagerEmployeeId == managerId && x.IsCurrent).Select(x => x.EmployeeId).ToList();
        return BuildDashboard("DirectReports", ids, false);
    }

    public DashboardResult Hr()
    {
        RequireActor(ActorType.HR);
        return BuildDashboard("Company", ActiveCompanyEmployeeIds(), false);
    }

    public DashboardResult Director()
    {
        RequireActor(ActorType.Director);
        return BuildDashboard("CompanyAggregate", ActiveCompanyEmployeeIds(), true);
    }

    public DashboardResult Admin()
    {
        RequireActor(ActorType.Admin);
        var asOf = DateTimeOffset.UtcNow;
        return new DashboardResult("Technical", asOf, "Live",
        [
            BuildMetric("ActiveAccounts", db.Identities.Count(x => x.IsActive && !x.IsLocked), null, asOf),
            BuildMetric("LockedAccounts", db.Identities.Count(x => x.IsLocked), null, asOf),
            BuildMetric("PendingNotificationOutbox", db.NotificationOutboxMessages.Count(x => x.Status == "Pending" || x.Status == "Failed"), null, asOf),
            BuildMetric("OpenWorkflowBlockers", db.WorkflowBlockers.Count(x => x.Status == "Open"), null, asOf)
        ]);
    }

    public MetricResult MetricByCode(string code)
    {
        var dashboard = current.GetRequired().Actor switch
        {
            ActorType.Employee => Self(),
            ActorType.Manager => Manager(),
            ActorType.HR => Hr(),
            ActorType.Director => Director(),
            ActorType.Admin => Admin(),
            _ => throw new UseCaseException(FailureKind.Unavailable, "METRIC_NOT_AVAILABLE", "Chỉ số không khả dụng trong phạm vi hiện hành.")
        };
        return dashboard.Metrics.SingleOrDefault(x => string.Equals(x.MetricCode, code, StringComparison.OrdinalIgnoreCase))
            ?? throw new UseCaseException(FailureKind.Unavailable, "METRIC_NOT_AVAILABLE", "Chỉ số không khả dụng trong phạm vi hiện hành.");
    }

    public object Reports()
    {
        var permissions = current.GetRequired().Permissions;
        var items = db.ReportDefinitions
            .Where(x => x.Status == "Published" && permissions.Contains(x.RequiredPermission))
            .OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.DefinitionVersion, x.Name, x.SourceOwner, x.ColumnsJson, x.FiltersJson, x.RequiredPermission, x.Sensitivity, x.ExportLimit })
            .ToList();
        return new { items };
    }

    private DashboardResult BuildDashboard(string scope, IReadOnlyCollection<Guid> employeeIds, bool suppressSensitive)
    {
        var now = DateTimeOffset.UtcNow;
        var vietnamNow = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, "SE Asia Standard Time");
        var today = DateOnly.FromDateTime(vietnamNow.DateTime);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var active = db.Employees.Count(x => employeeIds.Contains(x.Id) && x.EmploymentStatus == "Active");
        var scheduled = db.ScheduledAttendanceDays.Count(x => employeeIds.Contains(x.EmployeeId) && x.BusinessDate >= monthStart && x.BusinessDate <= monthEnd && x.DayType == ScheduledAttendanceDayType.WorkDay);
        var present = db.AttendanceRecords.Count(x => employeeIds.Contains(x.EmployeeId) && x.BusinessDate >= monthStart && x.BusinessDate <= monthEnd && x.CheckInAtUtc != null);
        decimal? rate = scheduled == 0 ? null : Math.Round(present * 100m / scheduled, 2);
        var exceptions = (from exception in db.AttendanceExceptions join record in db.AttendanceRecords on exception.AttendanceRecordId equals record.Id where employeeIds.Contains(record.EmployeeId) && exception.ReviewState != AttendanceExceptionState.HRResolved && exception.ReviewState != AttendanceExceptionState.HRRejected && exception.ReviewState != AttendanceExceptionState.Expired select exception.Id).Count();
        var leave = db.LeaveRequests.Count(x => employeeIds.Contains(x.EmployeeId) && (x.Status == LeaveRequestStatus.Submitted || x.Status == LeaveRequestStatus.ManagerApproved || x.Status == LeaveRequestStatus.InformationRequired));
        var overtime = db.OvertimeRequests.Where(x => employeeIds.Contains(x.RequesterId) && x.Status == OvertimeRequestStatus.Approved && x.Date >= monthStart && x.Date <= monthEnd).Sum(x => (decimal?)x.Hours) ?? 0;
        var payrollPeriod = db.PayrollPeriods.Where(x => x.Status == PayrollPeriodLifecycle.Finalized).OrderByDescending(x => x.Year).ThenByDescending(x => x.Month).ThenByDescending(x => x.Revision).FirstOrDefault();
        decimal? payroll = null;
        if (payrollPeriod is not null && !suppressSensitive && current.GetRequired().Permissions.Contains(CanonicalPermissions.PayrollView))
            payroll = db.PayrollCalculations.Where(x => x.PayrollPeriodId == payrollPeriod.Id && employeeIds.Contains(x.EmployeeId)).Sum(x => (decimal?)x.NetAmount) ?? 0;
        if (payrollPeriod is not null && suppressSensitive && active >= 5)
            payroll = db.PayrollCalculations.Where(x => x.PayrollPeriodId == payrollPeriod.Id).Sum(x => (decimal?)x.NetAmount) ?? 0;

        return new DashboardResult(scope, now, "Live",
        [
            BuildMetric("ActiveHeadcount", active, null, now),
            BuildMetric("AttendancePresenceRate", rate, scheduled == 0 ? "SOURCE_NOT_READY" : null, now),
            BuildMetric("OpenAttendanceExceptions", exceptions, null, now),
            BuildMetric("PendingLeaveRequests", leave, null, now),
            BuildMetric("ApprovedOvertimeHours", overtime, null, now),
            BuildMetric("PayrollNetCost", payroll, payrollPeriod is null ? "SOURCE_NOT_READY" : suppressSensitive && active < 5 ? "MINIMUM_COHORT" : payroll is null ? "PERMISSION_REQUIRED" : null, now)
        ]);
    }

    private MetricResult BuildMetric(string code, decimal? value, string? suppression, DateTimeOffset asOf)
    {
        var definition = db.MetricDefinitions.Where(x => x.Code == code && x.Status == "Published").OrderByDescending(x => x.DefinitionVersion).FirstOrDefault()
            ?? throw new UseCaseException(FailureKind.Unavailable, "METRIC_NOT_AVAILABLE", $"Chỉ số {code} chưa được công bố.");
        return new MetricResult(definition.Code, definition.DefinitionVersion, definition.Name, value, definition.Unit, asOf, "Live", suppression, definition.SourceOwner);
    }

    private List<Guid> ActiveCompanyEmployeeIds() => db.Employees.Where(x => x.EmploymentStatus == "Active").Select(x => x.Id).ToList();
    private List<Guid> SelfEmployeeIds()
    {
        var id = current.GetRequired().EmployeeId ?? throw new UseCaseException(FailureKind.Unavailable, "EMPLOYEE_CONTEXT_REQUIRED", "Tài khoản chưa liên kết nhân viên.");
        return [id];
    }
    private void RequireActor(ActorType actor)
    {
        if (current.GetRequired().Actor != actor)
            throw new UseCaseException(FailureKind.Unavailable, "DASHBOARD_NOT_AVAILABLE", "Dashboard không thuộc vai trò hiện hành.");
    }
}
