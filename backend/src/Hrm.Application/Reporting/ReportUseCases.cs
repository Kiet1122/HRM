using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.History;
using Hrm.Domain.Reporting;

namespace Hrm.Application.Reporting;

public sealed record RunReportCommand(string ReportCode, DateOnly? From, DateOnly? To);
public sealed record CreateReportExportCommand(string Format);
public sealed record ReportDownload(string FileName, string ContentType, byte[] Content);

public sealed class ReportUseCases(IHrmDbContext db, ICurrentAccessContext current)
{
    public async Task<object> RunAsync(RunReportCommand command, CancellationToken cancellationToken)
    {
        var access = current.GetRequired();
        Require(CanonicalPermissions.ReportRun);
        var definition = db.ReportDefinitions
            .Where(x => x.Code == command.ReportCode && x.Status == "Published")
            .OrderByDescending(x => x.DefinitionVersion)
            .FirstOrDefault()
            ?? throw new UseCaseException(FailureKind.Unavailable, "REPORT_NOT_FOUND", "Không tìm thấy báo cáo đã công bố.");
        Require(definition.RequiredPermission);
        ValidateRange(command.From, command.To);
        var employeeIds = ResolveEmployeeScope(access);
        var rows = BuildRows(definition.Code, employeeIds, command.From, command.To, access.Actor);
        if (rows.Count > definition.ExportLimit)
            throw new UseCaseException(FailureKind.Conflict, "REPORT_EXPORT_LIMIT_EXCEEDED", "Số dòng báo cáo vượt giới hạn đã công bố.");
        var now = DateTimeOffset.UtcNow;
        var filtersJson = JsonSerializer.Serialize(new { command.From, command.To });
        var run = new ReportRun(Guid.NewGuid(), definition.Id, access.IdentityId, access.Revision, ScopeName(access.Actor), filtersJson, Hash(filtersJson), now, rows.Count, JsonSerializer.Serialize(rows));
        db.Add(run);
        if (definition.Sensitivity != "Normal") AddAudit("SensitiveReportRun", run.Id, definition.Code, rows.Count, now);
        await db.SaveChangesAsync(cancellationToken);
        return ToResult(run, definition);
    }

    public object Get(Guid id)
    {
        var access = current.GetRequired();
        var run = db.ReportRuns.SingleOrDefault(x => x.Id == id)
            ?? throw new UseCaseException(FailureKind.Unavailable, "REPORT_RUN_NOT_FOUND", "Không tìm thấy lần chạy báo cáo.");
        if (run.RequesterIdentityId != access.IdentityId && !access.Permissions.Contains(CanonicalPermissions.ReportAuditView))
            throw new UseCaseException(FailureKind.Unavailable, "REPORT_RUN_NOT_FOUND", "Không tìm thấy lần chạy báo cáo.");
        var definition = db.ReportDefinitions.Single(x => x.Id == run.ReportDefinitionId);
        return ToResult(run, definition);
    }

    public async Task<object> ExportAsync(Guid runId, CreateReportExportCommand command, CancellationToken cancellationToken)
    {
        var access = current.GetRequired();
        var run = db.ReportRuns.SingleOrDefault(x => x.Id == runId)
            ?? throw new UseCaseException(FailureKind.Unavailable, "REPORT_RUN_NOT_FOUND", "Không tìm thấy lần chạy báo cáo.");
        if (run.RequesterIdentityId != access.IdentityId)
            throw new UseCaseException(FailureKind.Unavailable, "REPORT_RUN_NOT_FOUND", "Không tìm thấy lần chạy báo cáo.");
        var definition = db.ReportDefinitions.Single(x => x.Id == run.ReportDefinitionId);
        Require(ExportPermission(definition.Code));
        if (access.Actor != ActorType.HR)
            throw new UseCaseException(FailureKind.Unavailable, "REPORT_EXPORT_FORBIDDEN", "Chỉ HR có quyền riêng mới được xuất báo cáo nghiệp vụ.");
        var format = command.Format.Trim().ToUpperInvariant();
        if (format is not ("CSV" or "XLSX"))
            throw new UseCaseException(FailureKind.Validation, "REPORT_FORMAT_INVALID", "Định dạng xuất chỉ hỗ trợ CSV hoặc XLSX.");
        var rows = ParseRows(run.ResultJson);
        var content = format == "CSV" ? BuildCsv(rows) : BuildXlsx(definition.Name, rows);
        var now = DateTimeOffset.UtcNow;
        var fileName = $"{definition.Code}-{now:yyyyMMddHHmmss}.{format.ToLowerInvariant()}";
        var export = new ReportExportFile(Guid.NewGuid(), run.Id, access.IdentityId, format, fileName, content, HashBytes(content), now);
        db.Add(export);
        AddAudit("ReportExportCompleted", export.Id, definition.Code, run.RowCount, now);
        await db.SaveChangesAsync(cancellationToken);
        return new { export.Id, export.ReportRunId, export.Format, export.FileName, export.Checksum, export.ExpiresAtUtc, export.DownloadCount };
    }

    public async Task<ReportDownload> DownloadAsync(Guid exportId, CancellationToken cancellationToken)
    {
        var access = current.GetRequired();
        var export = db.ReportExportFiles.SingleOrDefault(x => x.Id == exportId && x.RequesterIdentityId == access.IdentityId)
            ?? throw new UseCaseException(FailureKind.Unavailable, "REPORT_EXPORT_NOT_FOUND", "Không tìm thấy file xuất báo cáo.");
        if (DateTimeOffset.UtcNow > export.ExpiresAtUtc)
            throw new UseCaseException(FailureKind.Conflict, "REPORT_FILE_EXPIRED", "File báo cáo đã hết hạn.");
        if (export.DownloadCount > 0)
            throw new UseCaseException(FailureKind.Conflict, "REPORT_FILE_ALREADY_DOWNLOADED", "File báo cáo chỉ được tải một lần.");
        export.MarkDownloaded(DateTimeOffset.UtcNow);
        AddAudit("ReportExportDownloaded", export.Id, export.Format, 0, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return new ReportDownload(export.FileName, export.Format == "CSV" ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", export.Content);
    }

    private List<Dictionary<string, object?>> BuildRows(string code, IReadOnlyCollection<Guid> employeeIds, DateOnly? dateFrom, DateOnly? dateTo, ActorType actor)
    {
        var employees = db.Employees.Where(x => employeeIds.Contains(x.Id));
        if (actor == ActorType.Director && code == "ATTENDANCE_MONTH")
        {
            var records = (from record in db.AttendanceRecords
                           join employee in employees on record.EmployeeId equals employee.Id
                           where employeeIds.Contains(record.EmployeeId)
                               && (dateFrom == null || record.BusinessDate >= dateFrom)
                               && (dateTo == null || record.BusinessDate <= dateTo)
                           orderby record.BusinessDate, employee.EmployeeNumber
                           select new { employee.EmployeeNumber, employee.DisplayName, record.BusinessDate, record.DayResult, record.CheckInAtUtc, record.CheckOutAtUtc, record.LateMinutes, record.EarlyLeaveMinutes })
                .ToList();
            return records.Select(x => Row(
                    ("Mã nhân viên", x.EmployeeNumber),
                    ("Họ và tên", x.DisplayName),
                    ("Ngày công", x.BusinessDate),
                    ("Kết quả", x.DayResult),
                    ("Giờ vào", x.CheckInAtUtc),
                    ("Giờ ra", x.CheckOutAtUtc),
                    ("Phút đi muộn", x.LateMinutes),
                    ("Phút về sớm", x.EarlyLeaveMinutes)))
                .ToList();
        }
        if (actor == ActorType.Director && code == "LEAVE_REQUESTS")
        {
            var requests = (from request in db.LeaveRequests
                            join employee in employees on request.EmployeeId equals employee.Id
                            where employeeIds.Contains(request.EmployeeId)
                                && (dateFrom == null || request.EndDate >= dateFrom)
                                && (dateTo == null || request.StartDate <= dateTo)
                            orderby request.StartDate, employee.EmployeeNumber
                            select new { employee.EmployeeNumber, employee.DisplayName, request.StartDate, request.EndDate, request.Status }).ToList();
            return requests.Select(request => Row(
                    ("Mã nhân viên", request.EmployeeNumber),
                    ("Họ và tên", request.DisplayName),
                    ("Từ ngày", request.StartDate),
                    ("Đến ngày", request.EndDate),
                    ("Trạng thái", request.Status)))
                .ToList();
        }
        if (actor == ActorType.Director && code == "OVERTIME_REQUESTS")
        {
            var requests = (from request in db.OvertimeRequests
                            join employee in employees on request.RequesterId equals employee.Id
                            where employeeIds.Contains(request.RequesterId)
                                && (dateFrom == null || request.Date >= dateFrom)
                                && (dateTo == null || request.Date <= dateTo)
                            orderby request.Date, employee.EmployeeNumber
                            select new { employee.EmployeeNumber, employee.DisplayName, request.Date, request.Hours, request.Status }).ToList();
            return requests.Select(request => Row(
                    ("Mã nhân viên", request.EmployeeNumber),
                    ("Họ và tên", request.DisplayName),
                    ("Ngày", request.Date),
                    ("Số giờ", request.Hours),
                    ("Trạng thái", request.Status)))
                .ToList();
        }
        if (code == "EMPLOYEE_LIST")
            return employees.OrderBy(x => x.EmployeeNumber).Select(x => new { x.EmployeeNumber, x.DisplayName, x.WorkEmail, x.EmploymentStartDate, x.EmploymentStatus }).ToList()
                .Select(x => Row(("Mã nhân viên", x.EmployeeNumber), ("Họ tên", x.DisplayName), ("Email", x.WorkEmail), ("Ngày vào làm", x.EmploymentStartDate), ("Trạng thái", x.EmploymentStatus))).ToList();
        if (code == "ATTENDANCE_MONTH")
            return (from record in db.AttendanceRecords join employee in employees on record.EmployeeId equals employee.Id where (dateFrom == null || record.BusinessDate >= dateFrom) && (dateTo == null || record.BusinessDate <= dateTo) orderby record.BusinessDate, employee.EmployeeNumber select new { employee.EmployeeNumber, employee.DisplayName, record.BusinessDate, record.DayResult, record.LateMinutes, record.EarlyLeaveMinutes }).ToList()
                .Select(x => Row(("Mã nhân viên", x.EmployeeNumber), ("Họ tên", x.DisplayName), ("Ngày công", x.BusinessDate), ("Kết quả", x.DayResult), ("Phút đi muộn", x.LateMinutes), ("Phút về sớm", x.EarlyLeaveMinutes))).ToList();
        if (code == "LEAVE_REQUESTS")
            return (from request in db.LeaveRequests join employee in employees on request.EmployeeId equals employee.Id where (dateFrom == null || request.EndDate >= dateFrom) && (dateTo == null || request.StartDate <= dateTo) orderby request.StartDate select new { employee.EmployeeNumber, employee.DisplayName, request.StartDate, request.EndDate, request.Status }).ToList()
                .Select(x => Row(("Mã nhân viên", x.EmployeeNumber), ("Họ tên", x.DisplayName), ("Từ ngày", x.StartDate), ("Đến ngày", x.EndDate), ("Trạng thái", x.Status))).ToList();
        if (code == "OVERTIME_REQUESTS")
            return (from request in db.OvertimeRequests join employee in employees on request.RequesterId equals employee.Id where (dateFrom == null || request.Date >= dateFrom) && (dateTo == null || request.Date <= dateTo) orderby request.Date select new { employee.EmployeeNumber, employee.DisplayName, request.Date, request.Hours, request.Status }).ToList()
                .Select(x => Row(("Mã nhân viên", x.EmployeeNumber), ("Họ tên", x.DisplayName), ("Ngày", x.Date), ("Số giờ", x.Hours), ("Trạng thái", x.Status))).ToList();
        if (code == "PAYROLL_SUMMARY" && actor is ActorType.HR or ActorType.Director)
        {
            var periods = (from period in db.PayrollPeriods
                           where period.Status == "Finalized"
                           join calculation in db.PayrollCalculations on period.Id equals calculation.PayrollPeriodId into calculations
                           select new
                           {
                               period.Year,
                               period.Month,
                               period.Revision,
                               period.Status,
                               EmployeeCount = calculations.Count(),
                               GrossAmount = calculations.Sum(x => (decimal?)x.GrossAmount) ?? 0m,
                               Deductions = calculations.Sum(x => (decimal?)x.Deductions) ?? 0m,
                               NetAmount = calculations.Sum(x => (decimal?)x.NetAmount) ?? 0m,
                           }).ToList();
            return periods.OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
                .Select(x => Row(
                    ("Năm", x.Year),
                    ("Tháng", x.Month),
                    ("Lần chạy", x.Revision),
                    ("Số nhân viên", x.EmployeeCount),
                    ("Tổng lương gộp", x.GrossAmount),
                    ("Tổng khấu trừ", x.Deductions),
                    ("Tổng thực nhận", x.NetAmount),
                    ("Trạng thái", x.Status)))
                .ToList();
        }
        if (code == "PAYROLL_DETAIL" && actor == ActorType.HR)
            return (from calculation in db.PayrollCalculations join employee in employees on calculation.EmployeeId equals employee.Id join period in db.PayrollPeriods on calculation.PayrollPeriodId equals period.Id where period.Status == "Finalized" select new { employee.EmployeeNumber, employee.DisplayName, period.Year, period.Month, calculation.NetAmount }).ToList()
                .Select(x => Row(("Mã nhân viên", x.EmployeeNumber), ("Họ tên", x.DisplayName), ("Năm", x.Year), ("Tháng", x.Month), ("Thực lĩnh", x.NetAmount))).ToList();
        throw new UseCaseException(FailureKind.Validation, "REPORT_NOT_SUPPORTED", "Báo cáo chưa được hỗ trợ trong MVP.");
    }

    private IReadOnlyCollection<Guid> ResolveEmployeeScope(CurrentAccessContext access) => access.Actor switch
    {
        ActorType.Employee when access.EmployeeId is Guid id => [id],
        ActorType.Manager when access.EmployeeId is Guid managerId => db.ManagerAssignments.Where(x => x.ManagerEmployeeId == managerId && x.IsCurrent).Select(x => x.EmployeeId).ToList(),
        ActorType.HR or ActorType.Director => db.Employees.Select(x => x.Id).ToList(),
        _ => throw new UseCaseException(FailureKind.Unavailable, "OUT_OF_SCOPE", "Vai trò hiện hành không có phạm vi báo cáo nghiệp vụ.")
    };

    private static void ValidateRange(DateOnly? from, DateOnly? to)
    {
        if (from is not null && to is not null && (to < from || to.Value.DayNumber - from.Value.DayNumber > 366))
            throw new UseCaseException(FailureKind.Validation, "REPORT_RANGE_TOO_LARGE", "Khoảng ngày không hợp lệ hoặc vượt quá 366 ngày.");
    }

    private void Require(string permission)
    {
        if (!current.GetRequired().Permissions.Contains(permission))
            throw new UseCaseException(FailureKind.Unavailable, "PERMISSION_DENIED", "Bạn không có quyền thực hiện thao tác này.");
    }

    private static string ExportPermission(string code) => code switch
    {
        "EMPLOYEE_LIST" => CanonicalPermissions.ReportEmployeeExport,
        "ATTENDANCE_MONTH" => CanonicalPermissions.ReportAttendanceExport,
        "LEAVE_REQUESTS" => CanonicalPermissions.ReportLeaveExport,
        "OVERTIME_REQUESTS" => CanonicalPermissions.ReportOvertimeExport,
        "PAYROLL_SUMMARY" or "PAYROLL_DETAIL" => CanonicalPermissions.ReportPayrollExport,
        _ => throw new UseCaseException(FailureKind.Validation, "REPORT_NOT_SUPPORTED", "Báo cáo chưa hỗ trợ xuất file.")
    };

    private void AddAudit(string transition, Guid aggregateId, string detail, int rowCount, DateTimeOffset now)
    {
        var access = current.GetRequired();
        db.Add(new ActivityHistoryEntry(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid().ToString("N"), access.Revision, access.Actor, "CAP-REP-004", "Report", aggregateId, transition, $"{detail}; rows={rowCount}", now));
    }

    private static object ToResult(ReportRun run, ReportDefinition definition) => new { run.Id, reportCode = definition.Code, definitionVersion = definition.DefinitionVersion, definition.Name, run.Scope, run.FiltersJson, run.Status, run.RowCount, rows = JsonSerializer.Deserialize<JsonElement>(run.ResultJson), run.SourceAsOf, run.StartedAtUtc, run.CompletedAtUtc, run.Version };
    private static string ScopeName(ActorType actor) => actor switch { ActorType.Employee => "Self", ActorType.Manager => "DirectReports", ActorType.HR => "Company", ActorType.Director => "CompanyAggregate", _ => "None" };
    private static Dictionary<string, object?> Row(params (string Name, object? Value)[] cells) => cells.ToDictionary(x => x.Name, x => x.Value);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static string HashBytes(byte[] value) => Convert.ToHexString(SHA256.HashData(value));

    private static List<Dictionary<string, string>> ParseRows(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateArray().Select(row => row.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.ValueKind == JsonValueKind.Null ? string.Empty : property.Value.ToString())).ToList();
    }

    private static byte[] BuildCsv(IReadOnlyList<Dictionary<string, string>> rows)
    {
        var headers = rows.FirstOrDefault()?.Keys.ToList() ?? [];
        var builder = new StringBuilder("\uFEFF");
        builder.AppendLine(string.Join(',', headers.Select(Csv)));
        foreach (var row in rows) builder.AppendLine(string.Join(',', headers.Select(header => Csv(SafeCell(row.GetValueOrDefault(header))))));
        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    private static byte[] BuildXlsx(string sheetName, IReadOnlyList<Dictionary<string, string>> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(string.IsNullOrWhiteSpace(sheetName) ? "Báo cáo" : sheetName[..Math.Min(31, sheetName.Length)]);
        var headers = rows.FirstOrDefault()?.Keys.ToList() ?? [];
        for (var column = 0; column < headers.Count; column++) sheet.Cell(1, column + 1).Value = headers[column];
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            for (var column = 0; column < headers.Count; column++)
                sheet.Cell(rowIndex + 2, column + 1).Value = SafeCell(rows[rowIndex].GetValueOrDefault(headers[column]));
        if (headers.Count > 0) { sheet.Range(1, 1, 1, headers.Count).Style.Font.Bold = true; sheet.Columns().AdjustToContents(); }
        using var stream = new MemoryStream(); workbook.SaveAs(stream); return stream.ToArray();
    }

    private static string SafeCell(string? value) => !string.IsNullOrEmpty(value) && "=+-@".Contains(value[0]) ? $"'{value}" : value ?? string.Empty;
    private static string Csv(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
