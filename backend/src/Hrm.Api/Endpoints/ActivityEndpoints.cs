using Hrm.Application.Access;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Api.Endpoints;

public static class ActivityEndpoints
{
    private static readonly IReadOnlyDictionary<string, string[]> ModuleAggregateTypes =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["employees"] = ["EmployeeRecord", "EmployeePositionAssignment", "EmployeeOrganizationAssignment", "EmployeeManagerAssignment", "EmployeeImport", "EmployeeExport"],
            ["positions"] = ["JobPosition"],
            ["organization"] = ["OrganizationNode", "OrganizationStructureAssignment", "OrganizationLeaderAssignment"],
            ["attendance"] = ["AttendanceRecord", "AttendanceException", "AttendancePeriod", "AttendanceAdjustment", "AttendanceExport", "AttendanceVerificationSession"],
            ["shifts"] = ["WorkShift", "BlockShiftSchedule"],
            ["leave"] = ["LeaveRequest", "LeaveBalance", "LeaveAccrual"],
            ["overtime"] = ["OvertimeRequest"],
            ["policy"] = ["Policy", "PolicyVersion"],
            ["calendar"] = ["BusinessCalendar", "BusinessCalendarVersion", "CalendarDayOverride"],
            ["formulas"] = ["FormulaDefinition", "FormulaVersion", "PayrollComponentDefinition"],
            ["compensation"] = ["CompensationProfile", "CompensationProfileVersion"],
            ["payroll"] = ["PayrollPeriod", "PayrollEmployeeSnapshot", "PayrollCalculation", "PayrollExport"],
            ["approvals"] = ["HrApprovalRequest", "ApprovalTask", "ApprovalTaskEvent"],
            ["workflows"] = ["WorkflowDefinition", "WorkflowVersion", "WorkflowInstance"],
            ["notifications"] = ["Notification", "NotificationDelivery", "CompanyAnnouncement"],
            ["reports"] = ["Report"],
            ["ai"] = ["AiAnalytics", "AiAnalysisRun", "AiInsight"]
        };

    public static void MapActivityEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/activity", async (
            DateOnly? from,
            DateOnly? to,
            string? module,
            string? actor,
            string? search,
            int? page,
            int? pageSize,
            HrmDbContext db,
            CancellationToken cancellationToken) =>
        {
            var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
            var fromDate = from ?? today.AddDays(-29);
            var toDate = to ?? today;
            if (toDate < fromDate)
                return Results.BadRequest(new { code = "ACTIVITY_DATE_RANGE_INVALID", message = "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu." });
            if (toDate.DayNumber - fromDate.DayNumber > 365)
                return Results.BadRequest(new { code = "ACTIVITY_DATE_RANGE_TOO_LARGE", message = "Khoảng ngày tra cứu tối đa là 366 ngày." });

            var fromUtc = VietnamStartOfDay(fromDate);
            var toUtc = VietnamStartOfDay(toDate.AddDays(1));
            var query = db.ActivityHistorySet.AsNoTracking()
                .Where(item => item.OccurredAtUtc >= fromUtc && item.OccurredAtUtc < toUtc)
                .Where(item => item.AggregateType != "FictionalIdentity"
                    && item.AggregateType != "AccessContext"
                    && item.AggregateType != "PermissionProfile"
                    && item.AggregateType != "PermissionCatalogEntry"
                    && item.AggregateType != "AuthenticationAudit"
                    && item.AggregateType != "AuthorizationAudit");

            if (!string.IsNullOrWhiteSpace(module))
            {
                if (!ModuleAggregateTypes.TryGetValue(module.Trim(), out var aggregateTypes))
                    return Results.BadRequest(new { code = "ACTIVITY_MODULE_INVALID", message = "Bộ lọc module không hợp lệ." });
                query = query.Where(item => aggregateTypes.Contains(item.AggregateType));
            }

            if (!string.IsNullOrWhiteSpace(actor))
            {
                if (!Enum.TryParse<Hrm.Domain.Access.ActorType>(actor, true, out var actorType))
                    return Results.BadRequest(new { code = "ACTIVITY_ACTOR_INVALID", message = "Bộ lọc người thao tác không hợp lệ." });
                query = query.Where(item => item.Actor == actorType);
            }

            var term = search?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                var pattern = $"%{EscapeLike(term)}%";
                query = query.Where(item =>
                    EF.Functions.Like(item.AggregateType, pattern, "\\")
                    || EF.Functions.Like(item.Transition, pattern, "\\")
                    || EF.Functions.Like(item.CapabilityId, pattern, "\\")
                    || (item.SafeReason != null && EF.Functions.Like(item.SafeReason, pattern, "\\"))
                    || EF.Functions.Like(item.CorrelationId, pattern, "\\"));
            }

            var currentPage = Math.Max(page ?? 1, 1);
            var currentPageSize = Math.Clamp(pageSize ?? 25, 1, 100);
            var totalCount = await query.CountAsync(cancellationToken);
            var entries = await query
                .OrderByDescending(item => item.OccurredAtUtc)
                .ThenByDescending(item => item.Id)
                .Skip((currentPage - 1) * currentPageSize)
                .Take(currentPageSize)
                .Select(item => new
                {
                    item.Id,
                    item.OperationId,
                    item.CorrelationId,
                    item.ActorContextRevision,
                    item.Actor,
                    item.CapabilityId,
                    item.AggregateType,
                    item.AggregateId,
                    item.Transition,
                    item.SafeReason,
                    item.OccurredAtUtc
                })
                .ToListAsync(cancellationToken);

            var items = entries.Select(item => new
            {
                item.Id,
                item.OperationId,
                item.CorrelationId,
                item.ActorContextRevision,
                actor = item.Actor.ToString(),
                item.CapabilityId,
                item.AggregateType,
                item.AggregateId,
                item.Transition,
                item.SafeReason,
                item.OccurredAtUtc,
                module = ModuleFor(item.AggregateType)
            });

            return Results.Ok(new
            {
                items,
                page = currentPage,
                pageSize = currentPageSize,
                totalCount,
                from = fromDate,
                to = toDate,
                hasMore = currentPage * currentPageSize < totalCount
            });
        }).RequireAuthorization(CanonicalPermissions.ReportAuditView);
    }

    private static DateTimeOffset VietnamStartOfDay(DateOnly date) =>
        new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();

    private static string EscapeLike(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal)
        .Replace("[", "\\[", StringComparison.Ordinal);

    private static string ModuleFor(string aggregateType) =>
        ModuleAggregateTypes.FirstOrDefault(pair => pair.Value.Contains(aggregateType, StringComparer.Ordinal)).Key ?? "other";
}
