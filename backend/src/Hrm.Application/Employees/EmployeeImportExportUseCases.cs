using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.Employees;
using Hrm.Domain.History;
using Hrm.Domain.Organization;

namespace Hrm.Application.Employees;

public sealed record EmployeeImportIssue(int Row, string Field, string Message);

public sealed record EmployeeImportResult(
    bool Committed,
    string FileName,
    string TemplateVersion,
    int TotalRows,
    int ValidRows,
    IReadOnlyList<EmployeeImportIssue> Issues,
    IReadOnlyList<Guid> EmployeeIds);

public sealed class EmployeeImportExportUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations)
{
    public const string TemplateVersion = "EMPLOYEE-IMPORT-v2";
    private const string SheetName = "NhanVien";
    private const string LookupSheetName = "DanhMuc";
    private const int HeaderRow = 3;
    private const int DataStartRow = HeaderRow + 1;
    private const int MaxImportRows = 1003;

    private static readonly string[] ImportHeaders =
    [
        "Tên thường gọi", "Họ và tên", "Ngày sinh", "Giới tính", "Dân tộc",
        "Email công việc", "Điện thoại công việc", "Email cá nhân", "Điện thoại cá nhân",
        "Nơi làm việc", "Ngày vào làm", "Loại hình", "Chức vụ", "Đơn vị tổ chức",
        "Quản lý trực tiếp"
    ];

    public byte[] Template()
    {
        var context = current.GetRequired();
        var positions = db.JobPositions
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .ToList();
        var nodes = (from node in db.OrganizationNodes
                     join scopeNode in db.OrganizationScopeNodes
                         on node.Id equals scopeNode.OrganizationNodeId
                     where scopeNode.ScopeVersionId == context.ScopeVersionId
                         && node.EffectiveTo == null
                     orderby node.DescriptiveLevel, node.Name
                     select node)
            .ToList();
        var employees = (from employee in db.Employees
                         join scopeNode in db.OrganizationScopeNodes
                             on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                         where scopeNode.ScopeVersionId == context.ScopeVersionId
                             && employee.EmploymentStatus == "Active"
                         orderby employee.DisplayName
                         select employee)
            .ToList();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName);
        var lookup = workbook.Worksheets.Add(LookupSheetName);
        sheet.Cell(1, 1).Value = "HRM_EMPLOYEE_IMPORT_TEMPLATE";
        sheet.Cell(1, 2).Value = TemplateVersion;
        sheet.Cell(2, 1).Value = "Mã nhân viên do hệ thống tự tạo; nhân viên mới luôn được tạo ở trạng thái Active.";
        sheet.Cell(2, 2).Value = "Chọn chức vụ, đơn vị và quản lý từ danh sách; mã hệ thống được tự đối chiếu, không cần nhập mã.";
        for (var index = 0; index < ImportHeaders.Length; index++)
        {
            var cell = sheet.Cell(HeaderRow, index + 1);
            cell.Value = ImportHeaders[index];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        sheet.Cell(DataStartRow, 1).Value = "Nguyen Van A";
        sheet.Cell(DataStartRow, 2).Value = "Nguyen Van A";
        sheet.Cell(DataStartRow, 3).Value = "1995-01-15";
        sheet.Cell(DataStartRow, 4).Value = "Nam";
        sheet.Cell(DataStartRow, 5).Value = "Kinh";
        sheet.Cell(DataStartRow, 7).Value = "0900000000";
        sheet.Cell(DataStartRow, 10).Value = "Ho Chi Minh";
        sheet.Cell(DataStartRow, 11).Value = "2026-08-09";
        sheet.Cell(DataStartRow, 12).Value = "FullTime";
        sheet.Cell(DataStartRow, 13).Value = positions.FirstOrDefault()?.Name ?? string.Empty;
        sheet.Cell(DataStartRow, 14).Value = nodes.FirstOrDefault(item => item.DescriptiveLevel >= 2)?.Name
            ?? nodes.FirstOrDefault()?.Name
            ?? string.Empty;
        sheet.Cell(DataStartRow, 15).Value = employees.FirstOrDefault() is { } manager
            ? ManagerLabel(manager)
            : string.Empty;
        sheet.Row(DataStartRow).Style.Font.FontColor = XLColor.Gray;

        lookup.Cell(1, 1).Value = "Tên chức vụ";
        lookup.Cell(1, 2).Value = "Mã chức vụ";
        lookup.Cell(1, 4).Value = "Tên đơn vị tổ chức";
        lookup.Cell(1, 5).Value = "Mã đơn vị tổ chức";
        lookup.Cell(1, 7).Value = "Tên quản lý";
        lookup.Cell(1, 8).Value = "Mã nhân viên";
        for (var index = 0; index < positions.Count; index++)
        {
            lookup.Cell(index + 2, 1).Value = positions[index].Name;
            lookup.Cell(index + 2, 2).Value = positions[index].Code;
        }
        for (var index = 0; index < nodes.Count; index++)
        {
            lookup.Cell(index + 2, 4).Value = nodes[index].Name;
            lookup.Cell(index + 2, 5).Value = nodes[index].Code;
        }
        for (var index = 0; index < employees.Count; index++)
        {
            lookup.Cell(index + 2, 7).Value = ManagerLabel(employees[index]);
            lookup.Cell(index + 2, 8).Value = employees[index].EmployeeNumber;
        }
        lookup.Row(1).Style.Font.Bold = true;

        AddListValidation(sheet, 13, lookup, 1, positions.Count);
        AddListValidation(sheet, 14, lookup, 4, nodes.Count);
        AddListValidation(sheet, 15, lookup, 7, employees.Count);
        sheet.Cell(HeaderRow, 16).Value = "Mã chức vụ (hệ thống)";
        sheet.Cell(HeaderRow, 17).Value = "Mã đơn vị (hệ thống)";
        sheet.Cell(HeaderRow, 18).Value = "Mã quản lý (hệ thống)";
        for (var row = DataStartRow; row <= MaxImportRows; row++)
        {
            sheet.Cell(row, 16).FormulaA1 = $"=IFERROR(VLOOKUP(M{row},DanhMuc!$A$2:$B${Math.Max(2, positions.Count + 1)},2,FALSE),\"\")";
            sheet.Cell(row, 17).FormulaA1 = $"=IFERROR(VLOOKUP(N{row},DanhMuc!$D$2:$E${Math.Max(2, nodes.Count + 1)},2,FALSE),\"\")";
            sheet.Cell(row, 18).FormulaA1 = $"=IFERROR(VLOOKUP(O{row},DanhMuc!$G$2:$H${Math.Max(2, employees.Count + 1)},2,FALSE),\"\")";
        }
        sheet.Columns(16, 18).Hide();
        sheet.SheetView.FreezeRows(HeaderRow);
        sheet.Columns().AdjustToContents();
        sheet.Column(2).Width = 24;
        sheet.Column(13).Width = 28;
        sheet.Column(14).Width = 28;
        sheet.Column(15).Width = 30;
        lookup.Visibility = XLWorksheetVisibility.VeryHidden;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] Export(string? search, string? status, string correlationId)
    {
        var context = current.GetRequired();
        var employees = (from employee in db.Employees
                         join scopeNode in db.OrganizationScopeNodes
                             on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                         where scopeNode.ScopeVersionId == context.ScopeVersionId
                         select employee).ToList();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
            employees = employees.Where(employee =>
                employee.EmployeeNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                || employee.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || employee.JobTitle.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
            employees = employees.Where(employee => employee.EmploymentStatus.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();

        var nodes = db.OrganizationNodes.ToDictionary(item => item.Id);
        var positions = db.JobPositions.ToDictionary(item => item.Id);
        var employeesById = employees.ToDictionary(item => item.Id);
        var assignments = db.PositionAssignments
            .Where(item => item.EffectiveTo == null)
            .ToList()
            .GroupBy(item => item.EmployeeId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.EffectiveFrom).First());
        var managers = db.ManagerAssignments
            .Where(item => item.IsCurrent)
            .ToList()
            .Where(item => employeesById.ContainsKey(item.EmployeeId))
            .ToDictionary(item => item.EmployeeId);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("DanhSachNhanVien");
        var headers = new[]
        {
            "Mã nhân viên", "Tên thường gọi", "Họ và tên", "Ngày sinh", "Giới tính", "Dân tộc",
            "Email công việc", "Điện thoại công việc", "Email cá nhân", "Điện thoại cá nhân",
            "Nơi làm việc", "Ngày vào làm", "Loại hình", "Trạng thái", "Ngày ngừng hoạt động",
            "Lý do ngừng hoạt động", "Mã chức vụ", "Tên chức vụ", "Mã đơn vị", "Tên đơn vị",
            "Mã quản lý", "Tên quản lý"
        };
        for (var index = 0; index < headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = headers[index];
            sheet.Cell(1, index + 1).Style.Font.Bold = true;
            sheet.Cell(1, index + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        var row = 2;
        foreach (var employee in employees.OrderBy(item => item.EmployeeNumber))
        {
            var position = assignments.TryGetValue(employee.Id, out var assignment)
                ? positions.GetValueOrDefault(assignment.JobPositionId)
                : null;
            var node = nodes.GetValueOrDefault(employee.OrganizationNodeId);
            var manager = managers.TryGetValue(employee.Id, out var managerAssignment)
                ? employeesById.GetValueOrDefault(managerAssignment.ManagerEmployeeId)
                  ?? db.Employees.SingleOrDefault(item => item.Id == managerAssignment.ManagerEmployeeId)
                : null;
            var values = new object?[]
            {
                employee.EmployeeNumber, employee.PreferredName, employee.DisplayName,
                employee.DateOfBirth?.ToString("yyyy-MM-dd"), employee.Gender, employee.Ethnicity,
                employee.WorkEmail, employee.WorkPhone, employee.PersonalEmail, employee.PersonalPhone,
                employee.WorkLocation, employee.EmploymentStartDate.ToString("yyyy-MM-dd"), employee.EmploymentType,
                employee.EmploymentStatus, employee.EmploymentEndDate?.ToString("yyyy-MM-dd"), employee.InactiveReason,
                position?.Code, position?.Name, node?.Code, node?.Name,
                manager?.EmployeeNumber, manager?.DisplayName
            };
            for (var index = 0; index < values.Length; index++)
                sheet.Cell(row, index + 1).Value = values[index]?.ToString() ?? string.Empty;
            row++;
        }
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        db.Add(new ActivityHistoryEntry(
            Guid.NewGuid(),
            Guid.NewGuid(),
            correlationId,
            context.Revision,
            context.Actor,
            "CAP-REP-001",
            "EmployeeExport",
            context.ScopeVersionId,
            "Exported",
            null,
            DateTimeOffset.UtcNow,
            null,
            JsonSerializer.Serialize(new
            {
                search = term,
                status,
                employeeCount = employees.Count,
                fileFormat = "xlsx"
            })));
        return stream.ToArray();
    }

    public async Task<EmployeeImportResult> ImportAsync(
        byte[] contents,
        string fileName,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("employee.import", envelope);
        if (replay is not null)
            return new(false, fileName, TemplateVersion, 0, 0,
                [new EmployeeImportIssue(0, "File", "File này đã được xử lý trước đó theo Idempotency-Key.")], []);

        var parsed = Parse(contents, fileName);
        if (parsed.Issues.Count > 0)
            return new(false, fileName, parsed.TemplateVersion, parsed.Rows.Count, 0, parsed.Issues, []);

        var context = current.GetRequired();
        var existingNumbers = db.Employees.Select(item => item.EmployeeNumber).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingEmails = db.Employees
            .Select(item => item.WorkEmail)
            .Concat(db.Employees.Select(item => item.PersonalEmail))
            .Where(item => item != null)
            .Select(item => item!.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nodes = (from node in db.OrganizationNodes
                     join scopeNode in db.OrganizationScopeNodes on node.Id equals scopeNode.OrganizationNodeId
                     where scopeNode.ScopeVersionId == context.ScopeVersionId && node.EffectiveTo == null
                     select node)
            .ToList()
            .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        var positions = db.JobPositions
            .Where(item => item.IsActive)
            .ToList()
            .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        var existingEmployees = db.Employees.ToList();
        var existingEmployeesByNumber = existingEmployees.ToDictionary(item => item.EmployeeNumber, StringComparer.OrdinalIgnoreCase);
        var existingEmployeesByLabel = existingEmployees
            .GroupBy(ManagerLabel, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.SingleOrDefault(), StringComparer.OrdinalIgnoreCase);
        var issues = new List<EmployeeImportIssue>();
        var allocatedNumbers = new HashSet<string>(existingNumbers, StringComparer.OrdinalIgnoreCase);
        var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var resolved = new List<ResolvedRow>();

        foreach (var row in parsed.Rows)
        {
            if (row.WorkEmail is not null && (!seenEmails.Add(row.WorkEmail) || existingEmails.Contains(row.WorkEmail)))
                issues.Add(new(row.ExcelRow, "Email công việc", "Email công việc đã tồn tại hoặc bị trùng trong file."));
            if (row.PersonalEmail is not null && (!seenEmails.Add(row.PersonalEmail) || existingEmails.Contains(row.PersonalEmail)))
                issues.Add(new(row.ExcelRow, "Email cá nhân", "Email cá nhân đã tồn tại hoặc bị trùng trong file."));
            var nodeMatches = nodes.GetValueOrDefault(row.OrganizationName) ?? [];
            var node = nodeMatches.Count == 1 ? nodeMatches[0] : null;
            if (node is null)
                issues.Add(new(row.ExcelRow, "Đơn vị tổ chức", nodeMatches.Count == 0
                    ? "Đơn vị không tồn tại, ngoài phạm vi HR hoặc đã ngừng hoạt động."
                    : "Tên đơn vị bị trùng; cần HR xử lý danh mục trước khi import."));

            var positionMatches = positions.GetValueOrDefault(row.PositionName) ?? [];
            var position = positionMatches.Count == 1 ? positionMatches[0] : null;
            if (position is null)
                issues.Add(new(row.ExcelRow, "Chức vụ", positionMatches.Count == 0
                    ? "Chức vụ không tồn tại hoặc đã ngừng áp dụng."
                    : "Tên chức vụ bị trùng; cần HR xử lý danh mục trước khi import."));

            var manager = row.ManagerLabel is not null
                && (existingEmployeesByLabel.TryGetValue(row.ManagerLabel, out var byLabel)
                    || existingEmployeesByNumber.TryGetValue(row.ManagerLabel, out byLabel))
                ? byLabel
                : null;
            if (row.ManagerLabel is not null && manager is null)
                issues.Add(new(row.ExcelRow, "Quản lý trực tiếp", "Quản lý phải được chọn từ danh sách nhân viên Active đã tồn tại."));
            else if (manager is not null && manager.EmploymentStatus != "Active")
                issues.Add(new(row.ExcelRow, "Quản lý trực tiếp", "Quản lý trực tiếp phải đang Active."));

            if (node is not null && position is not null)
                resolved.Add(new(row, node, position, NextEmployeeNumber(allocatedNumbers), manager));
        }

        if (issues.Count > 0)
            return new(false, fileName, parsed.TemplateVersion, parsed.Rows.Count, 0, issues, []);

        var committedIds = new List<Guid>();
        await db.ExecuteInTransactionAsync(async token =>
        {
            foreach (var item in resolved)
            {
                var employee = new EmployeeRecord(
                    Guid.NewGuid(), item.EmployeeNumber, item.Row.DisplayName, item.Position.Name,
                    item.Row.EmploymentType, item.Row.EmploymentStartDate, "Active", item.Node.Id,
                    item.Row.DateOfBirth, item.Row.Gender, item.Row.Ethnicity);
                employee.UpdateFixedFields(
                    item.Row.PreferredName, item.Row.DisplayName, item.Row.WorkEmail, item.Row.WorkPhone,
                    item.Position.Name, item.Row.EmploymentType, item.Row.WorkLocation,
                    item.Row.EmploymentStartDate, "Active", item.Row.DateOfBirth, item.Row.Gender,
                    organizationNodeId: null, profileImageUrl: null, ethnicity: item.Row.Ethnicity,
                    personalEmail: item.Row.PersonalEmail, personalPhone: item.Row.PersonalPhone);
                db.Add(employee);
                db.Add(new EmployeePositionAssignment(Guid.NewGuid(), employee.Id, item.Position.Id,
                    item.Row.EmploymentStartDate, "Phân công chức vụ qua import Excel"));
                db.Add(new EmployeeOrganizationAssignment(Guid.NewGuid(), employee.Id, item.Node.Id,
                    item.Row.EmploymentStartDate, "Phân công đơn vị qua import Excel"));
                if (item.Manager is not null)
                    db.Add(new DirectManagerAssignment(
                        Guid.NewGuid(), employee.Id, item.Manager.Id, item.Row.EmploymentStartDate, 1,
                        "Phân công quản lý trực tiếp qua import Excel"));
                committedIds.Add(employee.Id);
            }
            await Task.CompletedTask;
            if (committedIds.Count > 0)
            {
                var firstId = committedIds[0];
                mutations.RecordCommit(
                    "employee.import", "CAP-REP-001", nameof(EmployeeRecord), firstId,
                    1, "ImportedBatch", envelope,
                    ["employee-directory", "organization-tree"],
                    $"Import Excel {fileName}; số dòng: {resolved.Count}");
                foreach (var id in committedIds.Skip(1))
                    mutations.RecordCommit(
                        $"employee.import:{id}", "CAP-REP-001", nameof(EmployeeRecord), id,
                        1, "Imported", envelope,
                        ["employee-directory", "organization-tree"],
                        $"Import Excel {fileName}");
            }
            return true;
        }, cancellationToken);

        return new(true, fileName, parsed.TemplateVersion, parsed.Rows.Count, resolved.Count, [], committedIds);
    }

    private static ParsedImport Parse(byte[] contents, string fileName)
    {
        if (!fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return new(fileName, TemplateVersion, [], [new(0, "File", "Chỉ hỗ trợ file Excel .xlsx.")]);
        try
        {
            using var workbook = new XLWorkbook(new MemoryStream(contents));
            var sheet = workbook.Worksheet(SheetName);
            var version = sheet.Cell(1, 2).GetString().Trim();
            var headers = Enumerable.Range(1, ImportHeaders.Length)
                .Select(column => sheet.Cell(HeaderRow, column).GetString().Trim())
                .ToArray();
            var issues = new List<EmployeeImportIssue>();
            if (!string.Equals(version, TemplateVersion, StringComparison.Ordinal))
                issues.Add(new(1, "TemplateVersion", "Phiên bản template không được hỗ trợ."));
            for (var index = 0; index < ImportHeaders.Length; index++)
                if (!string.Equals(headers[index], ImportHeaders[index], StringComparison.Ordinal))
                    issues.Add(new(HeaderRow, ImportHeaders[index], "Tên hoặc thứ tự cột không đúng template."));

            var rows = new List<ImportRow>();
            var used = sheet.RangeUsed();
            if (used is null)
                return new(fileName, version, rows, issues);
            foreach (var excelRow in Enumerable.Range(HeaderRow + 1, Math.Max(0, used.RowCount() - HeaderRow)))
            {
                // The template reserves blank rows for hidden lookup formulas. Only
                // rows with at least one user-entered field in the visible import
                // columns are employee records; formula-only rows must be ignored.
                if (Enumerable.Range(1, ImportHeaders.Length)
                    .All(column => string.IsNullOrWhiteSpace(sheet.Cell(excelRow, column).GetString())))
                    continue;
                var row = ParseRow(sheet, excelRow, issues);
                if (row is not null)
                    rows.Add(row);
            }
            if (rows.Count == 0 && issues.Count == 0)
                issues.Add(new(HeaderRow + 1, "Dữ liệu", "File chưa có dòng nhân viên nào."));
            return new(fileName, version, rows, issues);
        }
        catch (Exception)
        {
            return new(fileName, TemplateVersion, [], [new(0, "File", "Không thể đọc file Excel hợp lệ.")]);
        }
    }

    private static ImportRow? ParseRow(IXLWorksheet sheet, int excelRow, List<EmployeeImportIssue> issues)
    {
        var value = (int column) => sheet.Cell(excelRow, column).GetString().Trim();
        var preferredName = value(1);
        var displayName = value(2);
        var dateOfBirth = ParseDate(sheet.Cell(excelRow, 3), excelRow, "Ngày sinh", issues, false);
        var startDate = ParseDate(sheet.Cell(excelRow, 11), excelRow, "Ngày vào làm", issues, true);
        var email = NormalizeOptional(value(6));
        var personalEmail = NormalizeOptional(value(8));
        if (string.IsNullOrWhiteSpace(displayName)) issues.Add(new(excelRow, "Họ và tên", "Không được để trống."));
        if (startDate is null) issues.Add(new(excelRow, "Ngày vào làm", "Phải là ngày hợp lệ."));
        if (string.IsNullOrWhiteSpace(value(12))) issues.Add(new(excelRow, "Loại hình", "Không được để trống."));
        if (string.IsNullOrWhiteSpace(value(13))) issues.Add(new(excelRow, "Chức vụ", "Không được để trống."));
        if (string.IsNullOrWhiteSpace(value(14))) issues.Add(new(excelRow, "Đơn vị tổ chức", "Không được để trống."));
        if (email is not null && (!email.Contains('@') || email.StartsWith('@') || email.EndsWith('@')))
            issues.Add(new(excelRow, "Email công việc", "Email không hợp lệ."));
        if (personalEmail is not null && (!personalEmail.Contains('@') || personalEmail.StartsWith('@') || personalEmail.EndsWith('@')))
            issues.Add(new(excelRow, "Email cá nhân", "Email không hợp lệ."));
        if (issues.Any(issue => issue.Row == excelRow && issue.Field is "Họ và tên" or "Ngày vào làm" or "Loại hình" or "Chức vụ" or "Đơn vị tổ chức"))
            return null;
        return new(
            excelRow, string.IsNullOrWhiteSpace(preferredName) ? displayName : preferredName,
            displayName, dateOfBirth, value(4), value(5), email, NormalizeOptional(value(7)), personalEmail,
            NormalizeOptional(value(9)), NormalizeOptional(value(10)), startDate!.Value, value(12),
            value(13), value(14), NormalizeOptional(value(15)));
    }

    private static DateOnly? ParseDate(IXLCell cell, int row, string field, List<EmployeeImportIssue> issues, bool required)
    {
        if (cell.DataType == XLDataType.DateTime)
            return DateOnly.FromDateTime(cell.GetDateTime());
        var text = cell.GetString().Trim();
        if (DateOnly.TryParseExact(text, ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;
        if (required || !string.IsNullOrWhiteSpace(text))
            issues.Add(new(row, field, "Ngày phải theo định dạng yyyy-MM-dd."));
        return null;
    }

    private static string? NormalizeOptional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddListValidation(
        IXLWorksheet sheet,
        int targetColumn,
        IXLWorksheet lookup,
        int lookupColumn,
        int itemCount)
    {
        if (itemCount == 0)
            return;
        var validation = sheet.Range(
                sheet.Cell(DataStartRow, targetColumn),
                sheet.Cell(MaxImportRows, targetColumn))
            .CreateDataValidation();
        validation.IgnoreBlanks = true;
        validation.InCellDropdown = true;
        validation.List(lookup.Range(
            lookup.Cell(2, lookupColumn),
            lookup.Cell(itemCount + 1, lookupColumn)));
    }

    private static string ManagerLabel(EmployeeRecord employee) =>
        $"{employee.DisplayName} ({employee.EmployeeNumber})";

    private static string NextEmployeeNumber(HashSet<string> allocatedNumbers)
    {
        var next = allocatedNumbers
            .Select(item =>
            {
                var parts = item.Split('-', 2);
                return parts.Length == 2 && parts[0].Equals("NV", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(parts[1], out var number)
                    ? number
                    : 0;
            })
            .DefaultIfEmpty(0)
            .Max() + 1;
        string candidate;
        do
        {
            candidate = $"NV-{next++:000}";
        } while (!allocatedNumbers.Add(candidate));
        return candidate;
    }

    private sealed record ImportRow(
        int ExcelRow, string PreferredName, string DisplayName, DateOnly? DateOfBirth,
        string Gender, string Ethnicity, string? WorkEmail, string? WorkPhone, string? PersonalEmail,
        string? PersonalPhone, string? WorkLocation, DateOnly EmploymentStartDate, string EmploymentType,
        string PositionName, string OrganizationName, string? ManagerLabel);

    private sealed record ResolvedRow(
        ImportRow Row,
        OrganizationNode Node,
        JobPosition Position,
        string EmployeeNumber,
        EmployeeRecord? Manager);
    private sealed record ParsedImport(string FileName, string TemplateVersion, IReadOnlyList<ImportRow> Rows, IReadOnlyList<EmployeeImportIssue> Issues)
    {
        public int TotalRows => Rows.Count;
        public int ValidRows => Rows.Count;
        public bool Committed { get; init; }
    }
}
