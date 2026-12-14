using System.Text.Json;
using ClosedXML.Excel;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.History;

namespace Hrm.Application.Attendance;

public sealed class AttendanceExportUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current)
{
    public byte[] Export(
        DateOnly fromDate,
        DateOnly toDate,
        Guid? employeeId,
        string? state,
        string correlationId)
    {
        if (fromDate > toDate)
            throw new UseCaseException(FailureKind.Validation, "INVALID_DATE_RANGE", "Khoảng ngày xuất công không hợp lệ.");

        var context = current.GetRequired();
        var records = (
            from record in db.AttendanceRecords
            join employee in db.Employees on record.EmployeeId equals employee.Id
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where scopeNode.ScopeVersionId == context.ScopeVersionId
                  && record.BusinessDate >= fromDate
                  && record.BusinessDate <= toDate
                  && (!employeeId.HasValue || record.EmployeeId == employeeId.Value)
            select new { record, employee })
            .ToList();

        if (!string.IsNullOrWhiteSpace(state))
            records = records
                .Where(item => item.record.State.ToString().Equals(state.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("ChamCong");
        var headers = new[]
        {
            "Mã bản ghi", "Mã nhân viên", "Tên nhân viên", "Ngày làm việc",
            "Giờ vào UTC", "Giờ ra UTC", "Trạng thái", "Nguồn xác minh", "Version"
        };

        for (var index = 0; index < headers.Length; index++)
        {
            var cell = sheet.Cell(1, index + 1);
            cell.Value = headers[index];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        var row = 2;
        foreach (var item in records.OrderByDescending(item => item.record.BusinessDate)
                     .ThenBy(item => item.employee.EmployeeNumber))
        {
            var values = new object?[]
            {
                item.record.Id.ToString(),
                item.employee.EmployeeNumber,
                item.employee.DisplayName,
                item.record.BusinessDate.ToString("yyyy-MM-dd"),
                item.record.CheckInAtUtc?.ToString("O"),
                item.record.CheckOutAtUtc?.ToString("O"),
                item.record.State.ToString(),
                item.record.SourceType,
                item.record.Version
            };
            for (var index = 0; index < values.Length; index++)
                sheet.Cell(row, index + 1).Value = values[index]?.ToString() ?? string.Empty;
            row++;
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();

        db.Add(new ActivityHistoryEntry(
            Guid.NewGuid(),
            Guid.NewGuid(),
            correlationId,
            context.Revision,
            context.Actor,
            "attendance.export",
            "AttendanceExport",
            context.ScopeVersionId,
            "Exported",
            null,
            DateTimeOffset.UtcNow,
            null,
            JsonSerializer.Serialize(new
            {
                from = fromDate,
                to = toDate,
                employeeId,
                state,
                recordCount = records.Count
            })));

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
