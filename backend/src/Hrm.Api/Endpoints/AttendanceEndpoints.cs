using Hrm.Application.Access;
using Hrm.Application.Abstractions;
using Hrm.Application.Attendance;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Api.Endpoints;

public static class AttendanceEndpoints
{
    public static RouteGroupBuilder MapAttendanceEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/attendance/me/verification-context", (
                HttpContext http,
                AttendanceVerificationOptions options) =>
        {
            var remoteIp = GetRemoteIp(http);
            var trusted = options.TrustedNetworkPrefixes.Any(prefix =>
                remoteIp.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            return Results.Ok(new
            {
                observedNetworkReference = remoteIp,
                isTrustedNetwork = trusted,
                trustedNetworkPrefixes = options.TrustedNetworkPrefixes,
                officeLatitude = options.OfficeLatitude,
                officeLongitude = options.OfficeLongitude,
                radiusMeters = options.RadiusMeters
            });
        })
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapGet("/attendance/office-qr/current", (
                AttendanceVerificationUseCases useCases) =>
                Results.Ok(useCases.CurrentOfficeQr()))
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapPost("/attendance/me/verification-sessions", async (
                StartAttendanceVerificationCommand command,
                AttendanceVerificationUseCases useCases,
                CancellationToken cancellationToken) =>
                Results.Created(
                    "/api/hrm/v1/attendance/me/verification-sessions",
                    await useCases.StartAsync(command.Action, cancellationToken)))
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapGet("/attendance/me/verification-sessions/{sessionId:guid}", (
                Guid sessionId,
                AttendanceVerificationUseCases useCases) =>
                Results.Ok(useCases.Get(sessionId)))
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapPost("/attendance/me/verification-sessions/{sessionId:guid}/wifi", async (
                Guid sessionId,
                WifiVerificationCommand command,
                HttpContext http,
                AttendanceVerificationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var remoteIp = GetRemoteIp(http);
                return Results.Ok(await useCases.VerifyWifiAsync(
                    sessionId, remoteIp, command, cancellationToken));
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapPost("/attendance/me/verification-sessions/{sessionId:guid}/gps", async (
                Guid sessionId,
                GpsVerificationCommand command,
                AttendanceVerificationUseCases useCases,
                CancellationToken cancellationToken) =>
                Results.Ok(await useCases.VerifyGpsAsync(
                    sessionId, command, cancellationToken)))
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapPost("/attendance/me/verification-sessions/{sessionId:guid}/qr", async (
                Guid sessionId,
                QrVerificationCommand command,
                AttendanceVerificationUseCases useCases,
                CancellationToken cancellationToken) =>
                Results.Ok(await useCases.VerifyQrAsync(
                    sessionId, command, cancellationToken)))
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapPost("/attendance/me/verification-sessions/{sessionId:guid}/face", async (
                Guid sessionId,
                FaceVerificationCommand command,
                AttendanceVerificationUseCases useCases,
                CancellationToken cancellationToken) =>
                Results.Ok(await useCases.VerifyFaceAsync(
                    sessionId, command, cancellationToken)))
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapPost("/attendance/me/verification-sessions/{sessionId:guid}/commit", async (
                Guid sessionId,
                CommitVerificationCommand command,
                HttpContext http,
                AttendanceVerificationUseCases verification,
                AttendanceUseCases attendance,
                CancellationToken cancellationToken) =>
            {
                var session = verification.RequireReady(sessionId);
                var attendanceCommand = new AttendanceActionCommand(
                    session.Action,
                    DateTimeOffset.UtcNow,
                    "Browser",
                    command.ExpectedAttendanceVersion,
                    session.Id);
                var envelope = CommandEnvelopeFactory.Create(
                    http, attendanceCommand, false);
                var result = await attendance.CheckAsync(
                    attendanceCommand, envelope, cancellationToken);
                await verification.CompleteAsync(sessionId, cancellationToken);
                return Results.Ok(new
                {
                    session = verification.Get(sessionId),
                    record = result.Record,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceCheck);

        api.MapGet("/attendance/me/records", (
                DateOnly from,
                DateOnly to,
                int? pageSize,
                AttendanceUseCases useCases) =>
                Results.Ok(new
                {
                    items = useCases.ListOwn(from, to, pageSize ?? 25),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.AttendanceViewSelf);

        api.MapGet("/attendance/me/punches", (
                DateOnly from,
                DateOnly to,
                int? pageSize,
                AttendanceUseCases useCases) =>
                Results.Ok(new
                {
                    items = useCases.ListOwnPunches(from, to, pageSize ?? 100),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.AttendanceViewSelf);

        api.MapGet("/attendance/me/log-processing-requests", (
                int? pageSize,
                AttendanceUseCases useCases) =>
                Results.Ok(new
                {
                    items = useCases.ListOwnExceptions(pageSize ?? 100),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.AttendanceViewSelf);

        api.MapPost("/attendance/me/records/{recordId:guid}/log-processing-requests", async (
                Guid recordId,
                SubmitAttendanceLogProcessingCommand command,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.SubmitLogProcessingAsync(recordId, command, envelope, cancellationToken);
                return Results.Created($"/api/hrm/v1/attendance/exceptions/{result.Exception.Id}", new
                {
                    exception = result.Exception,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceExplain);

        api.MapPut("/attendance/exceptions/{exceptionId:guid}/explanation", async (
                Guid exceptionId,
                ExplainAttendanceExceptionCommand command,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ExplainAsync(
                    exceptionId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    exception = result.Exception,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceExplain);

        api.MapGet("/attendance/records", (
                DateOnly? from,
                DateOnly? to,
                int? page,
                int? pageSize,
                Guid? employeeId,
                Guid? periodId,
                Guid? organizationNodeId,
                string? state,
                string? result,
                AttendanceUseCases useCases) =>
            {
                var start = from ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
                var end = to ?? start.AddMonths(1).AddDays(-1);
                var response = useCases.ListScoped(
                    start, end, page ?? 1, pageSize ?? 50, employeeId,
                    periodId, organizationNodeId, state, result);
                return Results.Ok(new
                {
                    items = response.Items,
                    page = response.Page,
                    pageSize = response.PageSize,
                    totalCount = response.TotalCount,
                    hasMore = response.HasMore
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceViewScope);

        api.MapGet("/attendance/records/{recordId:guid}", (
                Guid recordId,
                AttendanceUseCases useCases) => Results.Ok(useCases.GetScopedRecord(recordId)))
            .RequireAuthorization(CanonicalPermissions.AttendanceViewScope);

        api.MapGet("/attendance/records/{recordId:guid}/verification-evidence", (
                Guid recordId,
                AttendanceUseCases useCases) => Results.Ok(new
                {
                    items = useCases.GetVerificationEvidence(recordId)
                }))
            .RequireAuthorization(CanonicalPermissions.AttendanceViewHistory);

        api.MapGet("/attendance/records/{recordId:guid}/history", (
                Guid recordId,
                int? pageSize,
                AttendanceUseCases useCases,
                HrmDbContext db) =>
            {
                _ = useCases.GetScopedRecord(recordId);
                var items = db.ActivityHistorySet.AsNoTracking()
                    .Where(item => item.AggregateId == recordId)
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .Take(Math.Clamp(pageSize ?? 100, 1, 200))
                    .ToList();
                return Results.Ok(new { items, hasMore = false });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceViewHistory);

        api.MapGet("/attendance/adjustments", (
                DateOnly from,
                DateOnly to,
                int? pageSize,
                Guid? employeeId,
                AttendanceUseCases useCases) =>
                Results.Ok(new
                {
                    items = useCases.ListScopedAdjustments(from, to, pageSize ?? 25, employeeId),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.AttendanceAdjust);

        api.MapGet("/attendance/export", async (
                DateOnly from,
                DateOnly to,
                Guid? employeeId,
                string? state,
                AttendanceExportUseCases useCases,
                HrmDbContext db,
                HttpContext http,
                CancellationToken cancellationToken) =>
            {
                var file = useCases.Export(from, to, employeeId, state, http.TraceIdentifier);
                await db.SaveChangesAsync(cancellationToken);
                return Results.File(
                    file,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"HRM_Attendance_{from:yyyyMMdd}_{to:yyyyMMdd}.xlsx");
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceExport);

        api.MapGet("/reports/attendance/summary", (
                DateOnly? from,
                DateOnly? to,
                Hrm.Infrastructure.Persistence.HrmDbContext db,
                ICurrentAccessContext current) =>
            {
                var context = current.GetRequired();
                var start = from ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
                var end = to ?? start.AddMonths(1).AddDays(-1);
                if (end < start || end.DayNumber - start.DayNumber > 366)
                    return Results.BadRequest(new { code = "INVALID_DATE_RANGE", detail = "Khoảng ngày báo cáo không hợp lệ." });

                var employeeIds = (
                    from employee in db.EmployeesSet
                    join scopeNode in db.OrganizationScopeNodesSet
                        on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                    where scopeNode.ScopeVersionId == context.ScopeVersionId
                          && employee.EmploymentStatus == "Active"
                    select employee.Id).ToHashSet();
                var records = db.AttendanceRecordsSet
                    .Where(record => employeeIds.Contains(record.EmployeeId)
                                     && record.BusinessDate >= start
                                     && record.BusinessDate <= end)
                    .ToList();
                var checkedInEmployees = records
                    .Where(record => record.CheckInAtUtc is not null)
                    .Select(record => record.EmployeeId)
                    .Distinct()
                    .Count();
                return Results.Ok(new
                {
                    from = start,
                    to = end,
                    employeeCount = employeeIds.Count,
                    checkedInEmployeeCount = checkedInEmployees,
                    attendanceRate = employeeIds.Count == 0 ? 0 : Math.Round((double)checkedInEmployees / employeeIds.Count * 100, 1),
                    recordCount = records.Count,
                    source = "HRM API"
                });
            })
            .RequireAuthorization(CanonicalPermissions.ReportsStrategic);

        api.MapGet("/attendance/exceptions", (
                int? page,
                int? pageSize,
                Guid? periodId,
                Guid? employeeId,
                string? state,
                AttendanceUseCases useCases) =>
            {
                var response = useCases.ListScopedExceptions(
                    page ?? 1, pageSize ?? 50, periodId, employeeId, state);
                return Results.Ok(new
                {
                    items = response.Items,
                    page = response.Page,
                    pageSize = response.PageSize,
                    totalCount = response.TotalCount,
                    hasMore = response.HasMore
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceViewScope);

        api.MapGet("/attendance/periods", (
                int? page,
                int? pageSize,
                int? year,
                string? status,
                AttendanceUseCases useCases) =>
            {
                var items = useCases.ListScopedPeriods(pageSize ?? 50, year, status);
                var currentPage = Math.Max(page ?? 1, 1);
                var pageSizeValue = Math.Clamp(pageSize ?? 50, 1, 100);
                return Results.Ok(new
                {
                    items = items.Skip((currentPage - 1) * pageSizeValue).Take(pageSizeValue).ToList(),
                    page = currentPage,
                    pageSize = pageSizeValue,
                    totalCount = items.Count,
                    hasMore = currentPage * pageSizeValue < items.Count
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceViewScope);

        api.MapPost("/attendance/periods", async (
                CreateAttendancePeriodCommand command,
                HttpContext http,
                AttendancePeriodUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var preflightFailure = useCases.FindPreflightFailure(command);
                if (preflightFailure is not null)
                {
                    return Results.Conflict(new
                    {
                        type = "https://httpstatuses.com/409",
                        title = "Không thể tạo kỳ công",
                        status = StatusCodes.Status409Conflict,
                        detail = preflightFailure.Detail,
                        code = preflightFailure.Code,
                        correlationId = http.TraceIdentifier,
                        noDataSaved = true
                    });
                }

                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.CreateAsync(command, envelope, cancellationToken);
                return Results.Created($"/api/hrm/v1/attendance/periods/{result.Result.Period.Id}",
                    new { period = result.Result.Period, result.Result.CompanyOrganizationNodeId,
                        result.Result.ScheduledDayCount, result.Result.WorkDayCount, result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.AttendancePeriodCreate);

        api.MapGet("/attendance/periods/{periodId:guid}/readiness", (
                Guid periodId,
                AttendancePeriodUseCases useCases) => Results.Ok(useCases.Readiness(periodId)))
            .RequireAuthorization(CanonicalPermissions.AttendanceViewScope);

        api.MapPost("/attendance/periods/ensure", async (
                CreateAttendancePeriodCommand command,
                HttpContext http,
                AttendancePeriodUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var preflightFailure = useCases.FindPreflightFailure(command, allowExistingPeriod: true);
                if (preflightFailure is not null)
                {
                    return Results.Conflict(new
                    {
                        type = "https://httpstatuses.com/409",
                        title = "Không thể tự sinh kỳ công",
                        status = StatusCodes.Status409Conflict,
                        detail = preflightFailure.Detail,
                        code = preflightFailure.Code,
                        correlationId = http.TraceIdentifier,
                        noDataSaved = true
                    });
                }

                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.EnsureAsync(command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    period = result.Result.Period,
                    result.Result.CompanyOrganizationNodeId,
                    result.Result.ScheduledDayCount,
                    result.Result.WorkDayCount,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendancePeriodCreate);

        api.MapGet("/attendance/audit", (
                DateTimeOffset? from,
                DateTimeOffset? to,
                string? aggregateType,
                Guid? aggregateId,
                int? page,
                int? pageSize,
                HrmDbContext db,
                ICurrentAccessContext current) =>
            {
                var context = current.GetRequired();
                var query = db.ActivityHistorySet.AsNoTracking()
                    .Where(item => item.AggregateType == nameof(Hrm.Domain.Attendance.AttendanceRecord)
                        || item.AggregateType == nameof(Hrm.Domain.Attendance.AttendanceException)
                        || item.AggregateType == nameof(Hrm.Domain.Attendance.AttendancePeriod)
                        || item.AggregateType == nameof(Hrm.Domain.Attendance.AttendanceAdjustment)
                        || item.AggregateType == "AttendanceExport");
                var visibleEmployeeIds =
                    from employee in db.EmployeesSet
                    join scopeNode in db.OrganizationScopeNodesSet
                        on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                    where scopeNode.ScopeVersionId == context.ScopeVersionId
                    select employee.Id;
                var visibleRecordIds = db.AttendanceRecordsSet
                    .Where(record => visibleEmployeeIds.Contains(record.EmployeeId))
                    .Select(record => record.Id);
                var visibleExceptionIds = db.AttendanceExceptionsSet
                    .Where(exception => visibleRecordIds.Contains(exception.AttendanceRecordId))
                    .Select(exception => exception.Id);
                var visibleAdjustmentIds = db.AttendanceAdjustments
                    .Where(adjustment => visibleRecordIds.Contains(adjustment.AttendanceRecordId))
                    .Select(adjustment => adjustment.Id);
                var visiblePeriodIds = db.AttendancePeriodsSet
                    .Where(period => period.ScopeVersionId == context.ScopeVersionId)
                    .Select(period => period.Id);
                query = query.Where(item =>
                    (item.AggregateType == nameof(Hrm.Domain.Attendance.AttendanceRecord)
                        && visibleRecordIds.Contains(item.AggregateId))
                    || (item.AggregateType == nameof(Hrm.Domain.Attendance.AttendanceException)
                        && visibleExceptionIds.Contains(item.AggregateId))
                    || (item.AggregateType == nameof(Hrm.Domain.Attendance.AttendanceAdjustment)
                        && visibleAdjustmentIds.Contains(item.AggregateId))
                    || (item.AggregateType == nameof(Hrm.Domain.Attendance.AttendancePeriod)
                        && visiblePeriodIds.Contains(item.AggregateId))
                    || item.AggregateType == "AttendanceExport");
                if (from is not null) query = query.Where(item => item.OccurredAtUtc >= from.Value);
                if (to is not null) query = query.Where(item => item.OccurredAtUtc <= to.Value);
                if (!string.IsNullOrWhiteSpace(aggregateType))
                    query = query.Where(item => item.AggregateType == aggregateType);
                if (aggregateId is not null)
                    query = query.Where(item => item.AggregateId == aggregateId.Value);

                var currentPage = Math.Max(page ?? 1, 1);
                var currentPageSize = Math.Clamp(pageSize ?? 50, 1, 200);
                var totalCount = query.Count();
                var items = query
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .Skip((currentPage - 1) * currentPageSize)
                    .Take(currentPageSize)
                    .ToList();
                return Results.Ok(new
                {
                    items,
                    page = currentPage,
                    pageSize = currentPageSize,
                    totalCount,
                    hasMore = currentPage * currentPageSize < totalCount
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceViewAudit);

        api.MapPost("/attendance/periods/{periodId:guid}/start-closing", async (
                Guid periodId,
                HttpContext http,
                AttendancePeriodUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var command = new { periodId, action = "start-closing" };
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.StartClosingAsync(periodId, envelope, cancellationToken);
                return Results.Ok(new { period = result.Period, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceClose);

        api.MapPost("/attendance/exceptions/{exceptionId:guid}/manager-decision", async (
                Guid exceptionId,
                ManagerAttendanceDecisionCommand command,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ManagerDecideAsync(
                    exceptionId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    exception = result.Exception,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceConfirmException);

        api.MapPost("/attendance/exceptions/{exceptionId:guid}/hr-decision", async (
                Guid exceptionId,
                HrAttendanceExceptionDecisionCommand command,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.HrDecideAsync(exceptionId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    exception = result.Exception,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceResolveException);

        api.MapPost("/attendance/records/{recordId:guid}/adjustments", async (
                Guid recordId,
                AdjustAttendanceCommand command,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.AdjustAsync(
                    recordId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    record = result.Record,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceAdjust);

        api.MapPost("/attendance/periods/{periodId:guid}/close", async (
                Guid periodId,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var command = new { periodId, action = "close" };
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ClosePeriodAsync(
                    periodId, envelope, cancellationToken);
                return Results.Ok(new
                {
                    period = result.Period,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceClose);

        api.MapPost("/attendance/periods/{periodId:guid}/reopen", async (
                Guid periodId,
                ReasonCommand command,
                HttpContext http,
                AttendanceUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ReopenPeriodAsync(
                    periodId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    period = result.Period,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.AttendanceReopen);

        return api;
    }

    private static string GetRemoteIp(HttpContext http)
    {
        var address = http.Connection.RemoteIpAddress;
        return address?.IsIPv4MappedToIPv6 == true
            ? address.MapToIPv4().ToString()
            : address?.ToString() ?? "unknown";
    }
}

public sealed record StartAttendanceVerificationCommand(string Action);
