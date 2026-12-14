using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Globalization;
using Hrm.Application.Access;
using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Attendance;
using Hrm.Domain.Access;
using Hrm.Domain.History;
using Hrm.Domain.Payroll;
using Hrm.Domain.Policy;
using ClosedXML.Excel;

namespace Hrm.Application.Payroll;

public sealed record OpenPayrollPeriodCommand(int Year, int Month);
public sealed record PayrollActionCommand(string Reason);
public sealed record PayrollExportCommand(string Format);
public sealed record PayrollExportResult(string FileName, string ContentType, byte[] Content);

public sealed class PayrollUseCases(IHrmDbContext db, MutationSupport mutations, ICurrentAccessContext current)
{
    public object List() => new { items = db.PayrollPeriods.OrderByDescending(x => x.Year).ThenByDescending(x => x.Month).ThenByDescending(x => x.Revision).Select(ToSummary).ToList() };

    public object Get(Guid id)
    {
        var period = Find(id);
        var issues = db.PayrollIssues.Where(x => x.PayrollPeriodId == id).ToList();
        return new
        {
            period = ToSummary(period),
            employees = db.PayrollEmployeeSnapshots.Count(x => x.PayrollPeriodId == id),
            calculations = db.PayrollCalculations.Count(x => x.PayrollPeriodId == id),
            hardBlockers = issues.Count(x => !x.IsResolved && x.Severity == PayrollIssueSeverity.HardBlocker),
            warnings = issues.Count(x => !x.IsResolved && x.Severity == PayrollIssueSeverity.Warning),
            manifests = db.PayrollSourceManifests.Where(x => x.PayrollPeriodId == id).ToList()
        };
    }

    public object Employees(Guid id) => new
    {
        items = (from snapshot in db.PayrollEmployeeSnapshots.Where(x => x.PayrollPeriodId == id)
                 join calculation in db.PayrollCalculations.Where(x => x.PayrollPeriodId == id)
                    on snapshot.Id equals calculation.EmployeeSnapshotId into calculations
                 from calculation in calculations.DefaultIfEmpty()
                 orderby snapshot.EmployeeNumber
                 select new { snapshot.Id, snapshot.EmployeeId, snapshot.EmployeeNumber, snapshot.EmployeeName,
                     snapshot.OrganizationNodeId, snapshot.StandardDays, snapshot.PayableDays, snapshot.BaseSalary,
                     grossAmount = calculation == null ? (decimal?)null : calculation.GrossAmount,
                     deductions = calculation == null ? (decimal?)null : calculation.Deductions,
                     netAmount = calculation == null ? (decimal?)null : calculation.NetAmount }).ToList()
    };

    public object EmployeeDetail(Guid id, Guid employeeId)
    {
        var snapshot = db.PayrollEmployeeSnapshots.SingleOrDefault(x => x.PayrollPeriodId == id && x.EmployeeId == employeeId)
            ?? throw new UseCaseException(FailureKind.Unavailable, "PAYROLL_EMPLOYEE_NOT_FOUND", "Không tìm thấy nhân viên trong kỳ lương.");
        var calculation = db.PayrollCalculations.SingleOrDefault(x => x.PayrollPeriodId == id && x.EmployeeId == employeeId);
        var lineItems = calculation is null
            ? new List<PayrollLineItem>()
            : db.PayrollLineItems.Where(x => x.PayrollCalculationId == calculation.Id).OrderBy(x => x.DisplayOrder).ToList();
        var policyVersionIds = lineItems.Where(x => x.AppliedPolicyVersionId.HasValue).Select(x => x.AppliedPolicyVersionId!.Value).Distinct().ToList();
        var policyLookup = (from version in db.PolicyVersions
                            join policy in db.Policies on version.PolicyId equals policy.Id
                            where policyVersionIds.Contains(version.Id)
                            select new { version.Id, policy.Code, policy.Name, version.VersionNumber, Status = version.LifecycleStatus })
            .ToDictionary(x => x.Id);
        var lineItemResults = lineItems.Select(item =>
        {
            object? policy = null;
            if (item.AppliedPolicyVersionId is Guid policyVersionId && policyLookup.TryGetValue(policyVersionId, out var policyInfo))
                policy = policyInfo;
            return new
            {
                item.Id,
                item.ComponentCode,
                item.DisplayName,
                item.Category,
                item.Amount,
                item.DisplayOrder,
                item.FormulaVersionId,
                item.AppliedPolicyVersionId,
                item.PolicyBranchCode,
                item.EvaluationTraceJson,
                policy
            };
        }).ToList();
        return new { snapshot, calculation, lineItems = lineItemResults, issues = db.PayrollIssues.Where(x => x.PayrollPeriodId == id && x.EmployeeId == employeeId).ToList() };
    }

    public object Issues(Guid id) => new { items = db.PayrollIssues.Where(x => x.PayrollPeriodId == id).OrderBy(x => x.IsResolved).ThenBy(x => x.Severity).ToList() };
    public object History(Guid id) => new { items = db.ActivityHistory.Where(x => x.AggregateType == nameof(PayrollPeriod) && x.AggregateId == id).OrderByDescending(x => x.OccurredAtUtc).Take(200).ToList() };

    public async Task<PayrollExportResult> ExportAsync(Guid id, PayrollExportCommand command, CancellationToken ct)
    {
        var access = current.GetRequired();
        if (access.Actor != ActorType.HR || !access.Permissions.Contains(CanonicalPermissions.PayrollExport))
            throw new UseCaseException(FailureKind.Unavailable, "PAYROLL_EXPORT_FORBIDDEN", "Chỉ HR Payroll được xuất phiếu lương.");

        var period = Find(id);
        if (period.Status != PayrollPeriodLifecycle.Finalized)
            throw new UseCaseException(FailureKind.Conflict, "PAYROLL_EXPORT_REQUIRES_FINALIZED", "Chỉ kỳ lương đã Finalized mới được xuất phiếu lương.");

        var format = command.Format.Trim().ToUpperInvariant();
        if (format is not ("XLSX" or "PDF"))
            throw new UseCaseException(FailureKind.Validation, "PAYROLL_EXPORT_FORMAT_INVALID", "Định dạng xuất chỉ hỗ trợ XLSX hoặc PDF.");

        var rows = BuildExportRows(id);
        var content = format == "XLSX" ? BuildPayrollWorkbook(period, rows) : BuildPayrollPdf(period, rows);
        var now = DateTimeOffset.UtcNow;
        db.Add(new ActivityHistoryEntry(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid().ToString("N"), access.Revision,
            access.Actor, CanonicalPermissions.PayrollExport, nameof(PayrollPeriod), period.Id,
            "PayrollExported", $"format={format}; employees={rows.Count}", now,
            null, JsonSerializer.Serialize(new { period.Year, period.Month, period.Revision, format, employeeCount = rows.Count })));
        await db.SaveChangesAsync(ct);

        return new PayrollExportResult(
            $"phieu-luong-{period.Year}-{period.Month:00}-r{period.Revision}.{format.ToLowerInvariant()}",
            format == "XLSX"
                ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                : "application/pdf",
            content);
    }

    public async Task<PayrollExportResult> ExportEmployeeAsync(Guid id, Guid employeeId, PayrollExportCommand command, CancellationToken ct)
    {
        var access = current.GetRequired();
        if (access.Actor != ActorType.HR || !access.Permissions.Contains(CanonicalPermissions.PayrollExport))
            throw new UseCaseException(FailureKind.Unavailable, "PAYROLL_EXPORT_FORBIDDEN", "Chỉ HR Payroll được xuất phiếu lương.");

        var period = Find(id);
        if (period.Status != PayrollPeriodLifecycle.Finalized)
            throw new UseCaseException(FailureKind.Conflict, "PAYROLL_EXPORT_REQUIRES_FINALIZED", "Chỉ kỳ lương đã Finalized mới được xuất phiếu lương.");

        var format = command.Format.Trim().ToUpperInvariant();
        if (format is not ("XLSX" or "PDF"))
            throw new UseCaseException(FailureKind.Validation, "PAYROLL_EXPORT_FORMAT_INVALID", "Định dạng xuất chỉ hỗ trợ XLSX hoặc PDF.");

        var row = BuildExportRows(id).SingleOrDefault(x => x.Snapshot.EmployeeId == employeeId)
            ?? throw new UseCaseException(FailureKind.Conflict, "PAYSLIP_NOT_FOUND", "Không tìm thấy phiếu lương của nhân viên trong kỳ đã chốt.");
        var content = format == "XLSX" ? BuildPayrollWorkbook(period, [row]) : BuildPayrollPdf(period, [row]);
        var now = DateTimeOffset.UtcNow;
        db.Add(new ActivityHistoryEntry(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid().ToString("N"), access.Revision,
            access.Actor, CanonicalPermissions.PayrollExport, nameof(PayrollPeriod), period.Id,
            "PayslipExported", $"format={format}; employee={row.Snapshot.EmployeeNumber}", now,
            null, JsonSerializer.Serialize(new { period.Year, period.Month, period.Revision, format, employeeId, employeeNumber = row.Snapshot.EmployeeNumber })));
        await db.SaveChangesAsync(ct);

        return new PayrollExportResult(
            $"phieu-luong-{row.Snapshot.EmployeeNumber}-{period.Year}-{period.Month:00}-r{period.Revision}.{format.ToLowerInvariant()}",
            format == "XLSX"
                ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                : "application/pdf",
            content);
    }

    public async Task<object> OpenAsync(OpenPayrollPeriodCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var replay = mutations.FindReplay("payroll.open", envelope);
        if (replay?.ResponseReference is Guid existingId) return Get(existingId);
        var start = new DateOnly(command.Year, command.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        if (db.PayrollPeriods.Any(x => x.Year == command.Year && x.Month == command.Month && x.Status != PayrollPeriodLifecycle.Superseded))
            throw new UseCaseException(FailureKind.Conflict, "PAYROLL_PERIOD_EXISTS", "Tháng này đã có kỳ lương đang sử dụng.");
        var attendance = db.AttendancePeriods.SingleOrDefault(x => x.StartDate == start && x.EndDate == end && x.Status == AttendancePeriodStatus.Closed)
            ?? throw new UseCaseException(FailureKind.Conflict, "PAYROLL_ATTENDANCE_NOT_CLOSED", "Chỉ được mở kỳ lương khi kỳ công cùng tháng đã Closed.");
        var now = DateTimeOffset.UtcNow;
        var period = new PayrollPeriod(Guid.NewGuid(), command.Year, command.Month, 1, attendance.Id, now, Actor());
        db.Add(period);
        mutations.RecordCommit("payroll.open", "CAP-PAY-001", nameof(PayrollPeriod), period.Id, period.Version, "PayrollPeriodOpened", envelope, [$"payroll-period:{period.Id}", $"attendance-period:{attendance.Id}"], "Mở kỳ lương.");
        await db.SaveChangesAsync(ct);
        return Get(period.Id);
    }

    public async Task<object> SynchronizeAsync(Guid id, CommandEnvelope envelope, CancellationToken ct)
    {
        var period = Find(id); Match(period, envelope);
        if (period.Status is not (PayrollPeriodLifecycle.Open or PayrollPeriodLifecycle.Synchronized))
            throw new UseCaseException(FailureKind.Conflict, "PAYROLL_PERIOD_STATE_INVALID", "Chỉ kỳ Open/Synchronized mới được đồng bộ nguồn.");
        var attendance = db.AttendancePeriods.Single(x => x.Id == period.AttendancePeriodId);
        if (attendance.Status != AttendancePeriodStatus.Closed)
            throw new UseCaseException(FailureKind.Conflict, "PAYROLL_ATTENDANCE_NOT_CLOSED", "Kỳ công nguồn không còn ở trạng thái Closed.");

        var now = DateTimeOffset.UtcNow;
        if (period.Status == PayrollPeriodLifecycle.Synchronized)
            foreach (var issue in db.PayrollIssues.Where(x => x.PayrollPeriodId == id && !x.IsResolved).ToList()) issue.Resolve();
        var employees = db.Employees.Where(x => x.EmploymentStartDate <= period.PeriodEnd && (x.EmploymentEndDate == null || x.EmploymentEndDate >= period.PeriodStart)).ToList();
        foreach (var employee in employees)
        {
            if (db.PayrollEmployeeSnapshots.Any(x => x.PayrollPeriodId == id && x.EmployeeId == employee.Id)) continue;
            var compensation = db.CompensationProfileVersions.Where(x => x.EmployeeId == employee.Id && x.LifecycleStatus == CompensationLifecycle.Active && x.EffectiveFrom <= period.PeriodEnd && (x.EffectiveTo == null || x.EffectiveTo >= period.PeriodStart)).OrderByDescending(x => x.EffectiveFrom).FirstOrDefault();
            if (compensation is null)
            {
                db.Add(new PayrollIssue(Guid.NewGuid(), period.Id, employee.Id, "COMPENSATION_PROFILE_REQUIRED", $"{employee.EmployeeNumber} chưa có hồ sơ lương Active trong kỳ.", PayrollIssueSeverity.HardBlocker, now));
                continue;
            }
            var days = db.ScheduledAttendanceDays.Where(x => x.PeriodId == attendance.Id && x.EmployeeId == employee.Id).ToList();
            if (days.Count == 0)
            {
                db.Add(new PayrollIssue(Guid.NewGuid(), period.Id, employee.Id, "ATTENDANCE_SCHEDULE_REQUIRED", $"{employee.EmployeeNumber} chưa có lịch cần công trong kỳ.", PayrollIssueSeverity.HardBlocker, now));
                continue;
            }
            var records = db.AttendanceRecords.Where(x => x.PeriodId == attendance.Id && x.EmployeeId == employee.Id).ToList();
            var paidNonWork = days.Count(x => x.DayType is ScheduledAttendanceDayType.Holiday or ScheduledAttendanceDayType.ApprovedLeave);
            var standardDays = days.Count(x => x.DayType is ScheduledAttendanceDayType.WorkDay or ScheduledAttendanceDayType.Holiday or ScheduledAttendanceDayType.ApprovedLeave);
            var payableDays = records.Count(x => x.DayResult is AttendanceDayResult.Present or AttendanceDayResult.Adjusted) + paidNonWork;
            var paidLeaveDays = db.LeaveRequests.Where(x => x.EmployeeId == employee.Id && x.Status == Hrm.Domain.Leave.LeaveRequestStatus.Approved && x.StartDate <= period.PeriodEnd && x.EndDate >= period.PeriodStart).Sum(x => (decimal?)x.Quantity) ?? 0;
            var overtimeMinutes = (db.OvertimeRequests.Where(x => x.RequesterId == employee.Id && x.Status == OvertimeRequestStatus.Approved && x.Date >= period.PeriodStart && x.Date <= period.PeriodEnd).Sum(x => (decimal?)x.Hours) ?? 0) * 60m;
            db.Add(new PayrollEmployeeSnapshot(Guid.NewGuid(), period.Id, employee.Id, compensation.Id, employee.EmployeeNumber, employee.DisplayName, employee.OrganizationNodeId, employee.Ethnicity, compensation.BaseSalaryAmount, compensation.EmploymentFraction, standardDays, payableDays, paidLeaveDays, overtimeMinutes));
        }
        AddManifest(period.Id, "Attendance", attendance.Id.ToString(), $"{attendance.Id}|{attendance.Version}|{attendance.ClosedAtUtc}", now);
        AddManifest(period.Id, "Compensation", period.Id.ToString(), string.Join('|', db.CompensationProfileVersions.Where(x => x.LifecycleStatus == CompensationLifecycle.Active).Select(x => $"{x.Id}:{x.Version}")), now);
        AddManifest(period.Id, "Leave", period.Id.ToString(), string.Join('|', db.LeaveRequests.Where(x => x.Status == Hrm.Domain.Leave.LeaveRequestStatus.Approved && x.StartDate <= period.PeriodEnd && x.EndDate >= period.PeriodStart).Select(x => $"{x.Id}:{x.Version}")), now);
        AddManifest(period.Id, "Overtime", period.Id.ToString(), string.Join('|', db.OvertimeRequests.Where(x => x.Status == OvertimeRequestStatus.Approved && x.Date >= period.PeriodStart && x.Date <= period.PeriodEnd).Select(x => $"{x.Id}:{x.Version}")), now);
        AddManifest(period.Id, "Formula", period.Id.ToString(), string.Join('|', db.FormulaVersions.Where(x => x.LifecycleStatus == FormulaLifecycle.Active && x.EffectiveFrom <= period.PeriodEnd && (x.EffectiveTo == null || x.EffectiveTo >= period.PeriodStart)).Select(x => $"{x.Id}:{x.Version}")), now);
        if (period.Status == PayrollPeriodLifecycle.Open) period.MarkSynchronized(now, Actor()); else period.RefreshSynchronization(now, Actor());
        mutations.RecordCommit("payroll.synchronize", "CAP-PAY-002", nameof(PayrollPeriod), period.Id, period.Version, "PayrollSourcesSynchronized", envelope, [$"payroll-period:{period.Id}"], "Đồng bộ snapshot nguồn.");
        await db.SaveChangesAsync(ct);
        return Get(id);
    }

    public async Task<object> CalculateAsync(Guid id, CommandEnvelope envelope, CancellationToken ct)
    {
        var period = Find(id); Match(period, envelope); EnsureNoBlockers(id);
        if (period.Status != PayrollPeriodLifecycle.Synchronized)
            throw new UseCaseException(FailureKind.Conflict, "PAYROLL_PERIOD_STATE_INVALID", "Kỳ lương phải được đồng bộ trước khi tính.");
        var now = DateTimeOffset.UtcNow;
        var pendingCalculations = new List<PayrollCalculation>();
        var pendingLineItems = new List<PayrollLineItem>();
        var createdBlocker = false;
        foreach (var snapshot in db.PayrollEmployeeSnapshots.Where(x => x.PayrollPeriodId == id).ToList())
        {
            var basePay = snapshot.StandardDays == 0 ? 0 : decimal.Round(snapshot.BaseSalary * snapshot.EmploymentFraction * snapshot.PayableDays / snapshot.StandardDays, 0, MidpointRounding.AwayFromZero);
            var draftItems = new List<(string Code,string Name,string Category,decimal Amount,int Order,Guid? Formula,Guid? Policy,string? Branch,string? Trace)> { ("BASE_SALARY", "Lương cơ bản theo ngày công", "Earning", basePay, 0, null, null, null, null) };
            // A Policy output is the authoritative source for the same payroll
            // component. Legacy recurring compensation/formula rows remain a
            // fallback for components that have no active Policy output.
            var policyItems = EvaluatePolicyEffects(period, snapshot, basePay, now, id);
            var policyOutputCodes = policyItems
                .Select(item => item.Code)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var recurring = db.RecurringCompensationItems.Where(x => x.CompensationProfileVersionId == snapshot.CompensationProfileVersionId).ToList();
            foreach (var item in recurring)
            {
                if (policyOutputCodes.Contains(item.ComponentCode)) continue;
                var component = db.PayrollComponentDefinitions.Single(x => x.Code == item.ComponentCode);
                var amount = item.ValueType switch { "Money" => item.Value, "Percent" => basePay * item.Value / 100m, "Factor" => basePay * item.Value, _ => item.Value };
                draftItems.Add((item.ComponentCode, item.DisplayName, component.Category, decimal.Round(amount, 0, MidpointRounding.AwayFromZero), component.DisplayOrder, null, null, null, null));
            }
            foreach (var policyItem in policyItems)
            {
                if (draftItems.Any(x => x.Code.Equals(policyItem.Code, StringComparison.OrdinalIgnoreCase)))
                {
                    createdBlocker = true;
                    db.Add(new PayrollIssue(Guid.NewGuid(), id, snapshot.EmployeeId, "PAYROLL_POLICY_OUTPUT_DUPLICATE", $"{snapshot.EmployeeNumber}: output chính sách {policyItem.Code} bị trùng.", PayrollIssueSeverity.HardBlocker, now));
                    continue;
                }
                draftItems.Add((policyItem.Code, policyItem.Name, policyItem.Category, policyItem.Amount, policyItem.Order, null, policyItem.PolicyVersionId, policyItem.BranchCode, policyItem.Trace));
            }
            // A formula is executable only while both the formula version and
            // the policy version it implements are active for this payroll
            // period. This prevents a legacy formula from bypassing a policy
            // that has been suspended or superseded.
            var formulaVersions = (from formulaVersion in db.FormulaVersions
                                   join policyVersion in db.PolicyVersions on formulaVersion.PolicyVersionId equals policyVersion.Id
                                   where formulaVersion.LifecycleStatus == FormulaLifecycle.Active
                                       && policyVersion.LifecycleStatus == PolicyLifecycle.Active
                                       && formulaVersion.EffectiveFrom <= period.PeriodEnd
                                       && (formulaVersion.EffectiveTo == null || formulaVersion.EffectiveTo >= period.PeriodStart)
                                       && policyVersion.EffectiveFrom <= period.PeriodEnd
                                       && (policyVersion.EffectiveTo == null || policyVersion.EffectiveTo >= period.PeriodStart)
                                   select formulaVersion).ToList();
            foreach (var formulaVersion in formulaVersions)
            {
                var definition = db.FormulaDefinitions.Single(x => x.Id == formulaVersion.FormulaDefinitionId);
                var component = db.PayrollComponentDefinitions.Single(x => x.Id == definition.PayrollComponentDefinitionId);
                if (policyOutputCodes.Contains(component.Code) || draftItems.Any(x => x.Code == component.Code)) continue;
                var inputs = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
                {
                    ["BASE_SALARY"] = snapshot.BaseSalary * snapshot.EmploymentFraction,
                    ["PAYABLE_DAYS"] = snapshot.PayableDays,
                    ["STANDARD_WORKING_DAYS"] = snapshot.StandardDays,
                    ["PAID_LEAVE_DAYS"] = snapshot.PaidLeaveDays,
                    ["UNPAID_LEAVE_DAYS"] = 0,
                    ["OVERTIME_WEEKDAY_MINUTES"] = snapshot.OvertimeMinutes
                };
                foreach (var binding in db.FormulaVariableBindings.Where(x => x.FormulaVersionId == formulaVersion.Id).ToList())
                    if (!inputs.ContainsKey(binding.VariableCode) && binding.DefaultValueJson is not null && decimal.TryParse(binding.DefaultValueJson.Trim('"'), out var defaultValue)) inputs[binding.VariableCode] = defaultValue;
                try
                {
                    var amount = Evaluate(formulaVersion, inputs);
                    draftItems.Add((component.Code, component.Name, component.Category, decimal.Round(amount, 0, MidpointRounding.AwayFromZero), component.DisplayOrder, formulaVersion.Id, null, null, null));
                }
                catch (UseCaseException exception)
                {
                    createdBlocker = true;
                    db.Add(new PayrollIssue(Guid.NewGuid(), id, snapshot.EmployeeId, exception.Code, $"{snapshot.EmployeeNumber}: {exception.Message}", PayrollIssueSeverity.HardBlocker, now));
                }
            }
            var gross = draftItems.Where(x => !IsDeduction(x.Category)).Sum(x => x.Amount);
            var deductions = draftItems.Where(x => IsDeduction(x.Category)).Sum(x => x.Amount);
            if (gross - deductions < 0)
            {
                createdBlocker = true;
                db.Add(new PayrollIssue(Guid.NewGuid(), id, snapshot.EmployeeId, "PAYROLL_NET_NEGATIVE", $"Lương thực nhận của {snapshot.EmployeeNumber} bị âm.", PayrollIssueSeverity.HardBlocker, now));
                continue;
            }
            var calculation = new PayrollCalculation(Guid.NewGuid(), id, snapshot.Id, snapshot.EmployeeId, gross, deductions, now);
            pendingCalculations.Add(calculation);
            foreach (var item in draftItems) pendingLineItems.Add(new PayrollLineItem(Guid.NewGuid(), calculation.Id, item.Code, item.Name, item.Category, item.Amount, item.Order, item.Formula, item.Policy, item.Branch, item.Trace));
        }
        if (createdBlocker || db.PayrollIssues.Any(x => x.PayrollPeriodId == id && !x.IsResolved && x.Severity == PayrollIssueSeverity.HardBlocker))
        { await db.SaveChangesAsync(ct); throw new UseCaseException(FailureKind.Conflict, "PAYROLL_HARD_BLOCKER", "Có lỗi chặn cứng; chưa thể hoàn tất tính lương."); }
        foreach (var calculation in pendingCalculations) db.Add(calculation);
        foreach (var lineItem in pendingLineItems) db.Add(lineItem);
        period.MarkCalculated(now, Actor());
        mutations.RecordCommit("payroll.calculate", "CAP-PAY-003", nameof(PayrollPeriod), period.Id, period.Version, "PayrollCalculated", envelope, [$"payroll-period:{period.Id}"], "Tính lương từ snapshot.");
        await db.SaveChangesAsync(ct);
        return Get(id);
    }

    public async Task<object> StartReviewAsync(Guid id, CommandEnvelope envelope, CancellationToken ct)
    { var p=Find(id);Match(p,envelope);EnsureNoBlockers(id);p.StartReview(DateTimeOffset.UtcNow,Actor());mutations.RecordCommit("payroll.review","CAP-PAY-004",nameof(PayrollPeriod),p.Id,p.Version,"PayrollReviewStarted",envelope,[$"payroll-period:{p.Id}"],"Bắt đầu đối soát.");await db.SaveChangesAsync(ct);return Get(id); }

    public async Task<object> FinalizeAsync(Guid id, PayrollActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var p=Find(id);Match(p,envelope);EnsureNoBlockers(id);if(string.IsNullOrWhiteSpace(command.Reason))throw new UseCaseException(FailureKind.Validation,"REASON_REQUIRED","Phải nhập lý do chốt kỳ lương.");var now=DateTimeOffset.UtcNow;
        foreach(var c in db.PayrollCalculations.Where(x=>x.PayrollPeriodId==id).ToList())
        {
            db.Add(new PayslipVersion(Guid.NewGuid(),p.Id,c.Id,c.EmployeeId,p.Year,p.Month,p.Revision,c.GrossAmount,c.Deductions,c.NetAmount,now));
            if(p.Revision==1&&!db.PayslipRecords.Any(x=>x.EmployeeId==c.EmployeeId&&x.Year==p.Year&&x.Month==p.Month))
                db.Add(new PayslipRecord(Guid.NewGuid(),c.EmployeeId,p.Year,p.Month,p.PeriodStart,p.PeriodEnd,c.GrossAmount,c.Deductions,c.NetAmount,"Published",now));
        }
        p.FinalizePeriod(now,Actor());mutations.RecordCommit("payroll.finalize","CAP-PAY-005",nameof(PayrollPeriod),p.Id,p.Version,"PayrollFinalized",envelope,[$"payroll-period:{p.Id}"],command.Reason);await db.SaveChangesAsync(ct);return Get(id);
    }

    public async Task<object> ReopenAsync(Guid id, PayrollActionCommand command, CommandEnvelope envelope, CancellationToken ct)
    {
        var p=Find(id);Match(p,envelope);if(p.Status!=PayrollPeriodLifecycle.Finalized)throw new UseCaseException(FailureKind.Conflict,"PAYROLL_PERIOD_STATE_INVALID","Chỉ kỳ Finalized mới được mở lại.");if(string.IsNullOrWhiteSpace(command.Reason))throw new UseCaseException(FailureKind.Validation,"REASON_REQUIRED","Phải nhập lý do mở lại.");var now=DateTimeOffset.UtcNow;var revision=new PayrollPeriod(Guid.NewGuid(),p.Year,p.Month,p.Revision+1,p.AttendancePeriodId,now,Actor(),p.Id);p.Supersede(now,Actor());db.Add(revision);mutations.RecordCommit("payroll.reopen","CAP-PAY-006",nameof(PayrollPeriod),revision.Id,revision.Version,"PayrollReopened",envelope,[$"payroll-period:{revision.Id}",$"payroll-previous:{p.Id}"],command.Reason);await db.SaveChangesAsync(ct);return Get(revision.Id);
    }

    private PayrollPeriod Find(Guid id)=>db.PayrollPeriods.SingleOrDefault(x=>x.Id==id)??throw new UseCaseException(FailureKind.Unavailable,"PAYROLL_PERIOD_NOT_FOUND","Không tìm thấy kỳ lương.");
    private static object ToSummary(PayrollPeriod x)=>new{x.Id,x.Year,x.Month,x.Revision,x.PeriodStart,x.PeriodEnd,x.Status,x.AttendancePeriodId,x.PreviousPeriodId,x.FinalizedAtUtc,x.Version};
    private void Match(PayrollPeriod p,CommandEnvelope e)=>Guard.ExpectedVersion(e.ExpectedVersion??throw new UseCaseException(FailureKind.Validation,"IF_MATCH_REQUIRED","Phải gửi If-Match chứa phiên bản kỳ lương."),p.Version);
    private void EnsureNoBlockers(Guid id){if(db.PayrollIssues.Any(x=>x.PayrollPeriodId==id&&!x.IsResolved&&x.Severity==PayrollIssueSeverity.HardBlocker))throw new UseCaseException(FailureKind.Conflict,"PAYROLL_HARD_BLOCKER","Kỳ lương còn lỗi chặn cứng.");}
    private string Actor()=>current.GetRequired().Actor.ToString();
    private void AddManifest(Guid periodId,string type,string reference,string raw,DateTimeOffset now){var checksum=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));if(!db.PayrollSourceManifests.Any(x=>x.PayrollPeriodId==periodId&&x.SourceType==type&&x.Checksum==checksum))db.Add(new PayrollSourceManifest(Guid.NewGuid(),periodId,type,reference,checksum,now));}
    private static bool IsDeduction(string category)=>category.Equals("Deduction",StringComparison.OrdinalIgnoreCase)||category.Equals("KhauTru",StringComparison.OrdinalIgnoreCase);

    private IReadOnlyList<PolicyEffectItem> EvaluatePolicyEffects(PayrollPeriod period, PayrollEmployeeSnapshot snapshot, decimal basePay, DateTimeOffset now, Guid payrollPeriodId)
    {
        var versions = db.PolicyVersions
            .Where(x => x.LifecycleStatus == PolicyLifecycle.Active
                && x.PayrollEffectJson != null
                && x.EffectiveFrom <= period.PeriodEnd
                && (x.EffectiveTo == null || x.EffectiveTo >= period.PeriodStart))
            .OrderBy(x => x.VersionNumber)
            .ToList();
        var results = new List<PolicyEffectItem>();
        foreach (var version in versions)
        {
            try
            {
                using var document = JsonDocument.Parse(version.PayrollEffectJson!);
                var root = document.RootElement;
                var outputCode = root.GetProperty("outputCode").GetString()!.Trim().ToUpperInvariant();
                var displayName = root.GetProperty("displayName").GetString()!.Trim();
                var category = root.GetProperty("category").GetString()!;
                var mode = root.GetProperty("mode").GetString()!;
                var baseVariable = root.GetProperty("baseVariableCode").GetString()!;
                var baseValue = baseVariable.Equals("PAYABLE_DAYS", StringComparison.OrdinalIgnoreCase) ? snapshot.PayableDays : basePay;
                var branches = root.GetProperty("branches").EnumerateArray().Select((branch, index) => (branch, index))
                    .OrderByDescending(item => item.branch.GetProperty("conditions").GetArrayLength())
                    .ThenBy(item => item.index)
                    .ToList();
                JsonElement? selected = null;
                foreach (var (branch, _) in branches)
                    if (Matches(branch.GetProperty("conditions"), snapshot)) { selected = branch; break; }
                var selectedValue = selected is JsonElement selectedBranch
                    ? selectedBranch.GetProperty("value").GetDecimal()
                    : root.GetProperty("defaultValue").GetDecimal();
                var amount = mode switch
                {
                    "Money" => selectedValue,
                    "Percent" => baseValue * selectedValue / 100m,
                    "Factor" => baseValue * selectedValue,
                    _ => throw new UseCaseException(FailureKind.Validation, "POLICY_PAYROLL_MODE_INVALID", $"Kiểu tác động {mode} không hợp lệ.")
                };
                amount = decimal.Round(Math.Max(0m, amount), 0, MidpointRounding.AwayFromZero);
                if (amount == 0m) continue;
                var branchCode = selected is JsonElement selectedBranchForCode
                    ? selectedBranchForCode.GetProperty("code").GetString() ?? "DEFAULT"
                    : "DEFAULT";
                var trace = JsonSerializer.Serialize(new
                {
                    schemaVersion = 1,
                    policyVersionId = version.Id,
                    policyType = db.Policies.Where(x => x.Id == version.PolicyId).Select(x => x.PolicyType).SingleOrDefault(),
                    outputCode,
                    branchCode,
                    matched = selected.HasValue,
                    mode,
                    baseVariable,
                    baseValue,
                    configuredValue = selectedValue,
                    amount,
                    evaluatedAtUtc = now,
                    payrollPeriodId
                });
                results.Add(new PolicyEffectItem(outputCode, displayName, category, amount, version.Id, branchCode, trace, results.Count + 1));
            }
            catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                db.Add(new PayrollIssue(Guid.NewGuid(), payrollPeriodId, snapshot.EmployeeId, "POLICY_PAYROLL_EFFECT_INVALID", $"{snapshot.EmployeeNumber}: cấu hình chính sách không hợp lệ; kỳ lương bị chặn để kiểm tra.", PayrollIssueSeverity.HardBlocker, now));
            }
        }
        return results;
    }

    private static bool Matches(JsonElement conditions, PayrollEmployeeSnapshot snapshot)
    {
        foreach (var condition in conditions.EnumerateArray())
        {
            var field = condition.GetProperty("field").GetString();
            var expected = condition.GetProperty("value").GetString();
            var actual = field switch
            {
                "OrganizationNodeId" => snapshot.OrganizationNodeId.ToString(),
                "Ethnicity" => snapshot.Ethnicity,
                _ => null
            };
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    private sealed record PolicyEffectItem(string Code, string Name, string Category, decimal Amount,
        Guid PolicyVersionId, string BranchCode, string Trace, int Order);

    private List<PayrollExportRow> BuildExportRows(Guid periodId)
    {
        var calculations = db.PayrollCalculations.Where(x => x.PayrollPeriodId == periodId).ToList();
        var snapshots = db.PayrollEmployeeSnapshots.Where(x => x.PayrollPeriodId == periodId).ToDictionary(x => x.EmployeeId);
        return calculations.OrderBy(x => snapshots[x.EmployeeId].EmployeeNumber).Select(calculation => new PayrollExportRow(
            snapshots[calculation.EmployeeId], calculation,
            db.PayrollLineItems.Where(x => x.PayrollCalculationId == calculation.Id).OrderBy(x => x.DisplayOrder).ToList())).ToList();
    }

    private static byte[] BuildPayrollWorkbook(PayrollPeriod period, IReadOnlyList<PayrollExportRow> rows)
    {
        using var workbook = new XLWorkbook();
        var summary = workbook.Worksheets.Add("TongHop");
        var headers = new[] { "Mã nhân viên", "Họ tên", "Kỳ lương", "Ngày công trả", "Ngày công chuẩn", "Lương cơ bản", "Tổng thu nhập", "Khấu trừ", "Thực nhận" };
        WriteHeaders(summary, headers);
        var rowIndex = 2;
        foreach (var item in rows)
        {
            var values = new object?[] { item.Snapshot.EmployeeNumber, item.Snapshot.EmployeeName, $"{period.Month:00}/{period.Year}", item.Snapshot.PayableDays, item.Snapshot.StandardDays, item.Snapshot.BaseSalary, item.Calculation.GrossAmount, item.Calculation.Deductions, item.Calculation.NetAmount };
            for (var index = 0; index < values.Length; index++) summary.Cell(rowIndex, index + 1).Value = values[index]?.ToString() ?? string.Empty;
            rowIndex++;
        }
        summary.SheetView.FreezeRows(1);
        summary.Columns().AdjustToContents();

        var details = workbook.Worksheets.Add("ChiTiet");
        WriteHeaders(details, new[] { "Mã nhân viên", "Họ tên", "Mã khoản", "Nội dung", "Loại", "Số tiền" });
        rowIndex = 2;
        foreach (var item in rows)
            foreach (var line in item.LineItems)
            {
                var values = new object?[] { item.Snapshot.EmployeeNumber, item.Snapshot.EmployeeName, line.ComponentCode, line.DisplayName, line.Category, line.Amount };
                for (var index = 0; index < values.Length; index++) details.Cell(rowIndex, index + 1).Value = values[index]?.ToString() ?? string.Empty;
                rowIndex++;
            }
        details.SheetView.FreezeRows(1);
        details.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteHeaders(IXLWorksheet worksheet, IReadOnlyList<string> headers)
    {
        for (var index = 0; index < headers.Count; index++)
        {
            var cell = worksheet.Cell(1, index + 1);
            cell.Value = headers[index];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightBlue;
        }
    }

    private static byte[] BuildPayrollPdf(PayrollPeriod period, IReadOnlyList<PayrollExportRow> rows)
    {
        List<List<string>> pages = rows.Count == 0 ? [new List<string> { "Khong co phieu luong trong ky." }] : rows.Select(item =>
        {
            var lines = new List<string>
            {
                $"PHIEU LUONG THANG {period.Month:00}/{period.Year}",
                $"Nhan vien: {item.Snapshot.EmployeeNumber} - {item.Snapshot.EmployeeName}",
                $"Ngay cong: {item.Snapshot.PayableDays}/{item.Snapshot.StandardDays}",
                "",
                "KHOAN MUC                       SO TIEN"
            };
            lines.AddRange(item.LineItems.Select(line => $"{line.ComponentCode} - {line.DisplayName}: {line.Amount.ToString("N0", CultureInfo.InvariantCulture)} VND"));
            lines.Add("");
            lines.Add($"Tong thu nhap: {item.Calculation.GrossAmount.ToString("N0", CultureInfo.InvariantCulture)} VND");
            lines.Add($"Khau tru: {item.Calculation.Deductions.ToString("N0", CultureInfo.InvariantCulture)} VND");
            lines.Add($"THUC NHAN: {item.Calculation.NetAmount.ToString("N0", CultureInfo.InvariantCulture)} VND");
            return lines;
        }).ToList();

        var objects = new List<string>();
        var pageObjectNumbers = new List<int>();
        var contentObjectNumbers = new List<int>();
        var nextObject = 3;
        foreach (var _ in pages)
        {
            pageObjectNumbers.Add(nextObject++);
            contentObjectNumbers.Add(nextObject++);
        }
        var fontObjectNumber = nextObject;
        objects.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objects.Add($"<< /Type /Pages /Kids [{string.Join(' ', pageObjectNumbers.Select(number => $"{number} 0 R"))}] /Count {pages.Count} >>");
        for (var index = 0; index < pages.Count; index++)
        {
            var content = new StringBuilder("BT /F1 11 Tf 50 790 Td ");
            foreach (var line in pages[index])
            {
                content.Append('(').Append(PdfText(line)).Append(") Tj 0 -18 Td ");
            }
            content.Append("ET");
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {fontObjectNumber} 0 R >> >> /Contents {contentObjectNumbers[index]} 0 R >>");
            objects.Add($"<< /Length {Encoding.ASCII.GetByteCount(content.ToString())} >>\nstream\n{content}\nendstream");
        }
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");

        using var output = new MemoryStream();
        WriteAscii(output, "%PDF-1.4\n%âãÏÓ\n");
        var offsets = new List<long> { 0 };
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(output.Position);
            WriteAscii(output, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }
        var xref = output.Position;
        WriteAscii(output, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        for (var index = 1; index < offsets.Count; index++) WriteAscii(output, $"{offsets[index]:0000000000} 00000 n \n");
        WriteAscii(output, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
        return output.ToArray();
    }

    private static string PdfText(string value)
    {
        var normalized = value.Replace('Đ', 'D').Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        foreach (var character in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && character is >= ' ' and <= '~') builder.Append(character);
        return builder.ToString().Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }

    private static void WriteAscii(Stream stream, string value) => stream.Write(Encoding.ASCII.GetBytes(value));

    private sealed record PayrollExportRow(PayrollEmployeeSnapshot Snapshot, PayrollCalculation Calculation, IReadOnlyList<PayrollLineItem> LineItems);
    private static decimal Evaluate(FormulaVersion version, IReadOnlyDictionary<string,decimal> inputs)
    {
        using var json=JsonDocument.Parse(version.ExpressionTreeJson);var root=json.RootElement;var constant=root.GetProperty("constant").GetDecimal();
        decimal Read(string name)=>inputs.TryGetValue(name,out var value)?value:throw new UseCaseException(FailureKind.Validation,"FORMULA_INPUT_REQUIRED",$"Thiếu đầu vào công thức {name}.");
        string Variable(string name)=>root.TryGetProperty(name,out var node)&&node.ValueKind!=JsonValueKind.Null?node.GetString()??string.Empty:string.Empty;
        var result=version.TemplateCode switch { "FIXED_AMOUNT"=>constant, "MULTIPLY"=>constant*Read(Variable("primary")), "PRORATE_BY_DAYS"=>Read(Variable("primary"))*Read(Variable("secondary"))/(Read("STANDARD_WORKING_DAYS") is var divisor&&divisor!=0?divisor:throw new UseCaseException(FailureKind.Validation,"FORMULA_DIVIDE_BY_ZERO","Ngày công chuẩn bằng 0.")), _=>throw new UseCaseException(FailureKind.Validation,"FORMULA_TEMPLATE_INVALID","Template công thức không hợp lệ.") };
        if(version.NegativePolicy=="ClampZero"&&result<0)return 0;if(version.NegativePolicy=="Error"&&result<0)throw new UseCaseException(FailureKind.Validation,"FORMULA_NEGATIVE_VALUE","Công thức tạo giá trị âm.");return result;
    }
}
