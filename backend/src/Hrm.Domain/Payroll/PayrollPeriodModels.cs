using Hrm.Domain.Common;

namespace Hrm.Domain.Payroll;

public static class PayrollPeriodLifecycle
{
    public const string Open = "Open";
    public const string Synchronized = "Synchronized";
    public const string Calculated = "Calculated";
    public const string UnderReview = "UnderReview";
    public const string Finalized = "Finalized";
    public const string Superseded = "Superseded";
}

public static class PayrollIssueSeverity
{
    public const string HardBlocker = "HardBlocker";
    public const string Warning = "Warning";
}

public sealed class PayrollPeriod : VersionedEntity
{
    private PayrollPeriod() { }

    public PayrollPeriod(Guid id, int year, int month, int revision, Guid attendancePeriodId,
        DateTimeOffset now, string actor, Guid? previousPeriodId = null)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12 || revision < 1)
            throw new DomainRuleException("PAYROLL_PERIOD_INVALID", "Kỳ lương không hợp lệ.");
        Id = id;
        Year = year;
        Month = month;
        Revision = revision;
        PeriodStart = new DateOnly(year, month, 1);
        PeriodEnd = PeriodStart.AddMonths(1).AddDays(-1);
        AttendancePeriodId = attendancePeriodId;
        PreviousPeriodId = previousPeriodId;
        Status = PayrollPeriodLifecycle.Open;
        CreatedAtUtc = UpdatedAtUtc = now;
        CreatedBy = UpdatedBy = actor;
    }

    public int Year { get; private set; }
    public int Month { get; private set; }
    public int Revision { get; private set; }
    public DateOnly PeriodStart { get; private set; }
    public DateOnly PeriodEnd { get; private set; }
    public Guid AttendancePeriodId { get; private set; }
    public Guid? PreviousPeriodId { get; private set; }
    public string Status { get; private set; } = PayrollPeriodLifecycle.Open;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;
    public DateTimeOffset? FinalizedAtUtc { get; private set; }

    public void MarkSynchronized(DateTimeOffset now, string actor) => Transition(PayrollPeriodLifecycle.Open, PayrollPeriodLifecycle.Synchronized, now, actor);
    public void RefreshSynchronization(DateTimeOffset now, string actor)
    {
        if (Status != PayrollPeriodLifecycle.Synchronized)
            throw new DomainRuleException("PAYROLL_PERIOD_STATE_INVALID", "Chỉ kỳ Synchronized mới được đồng bộ lại.");
        UpdatedAtUtc = now; UpdatedBy = actor; Touch();
    }
    public void MarkCalculated(DateTimeOffset now, string actor) => Transition(PayrollPeriodLifecycle.Synchronized, PayrollPeriodLifecycle.Calculated, now, actor);
    public void StartReview(DateTimeOffset now, string actor) => Transition(PayrollPeriodLifecycle.Calculated, PayrollPeriodLifecycle.UnderReview, now, actor);
    public void FinalizePeriod(DateTimeOffset now, string actor)
    {
        Transition(PayrollPeriodLifecycle.UnderReview, PayrollPeriodLifecycle.Finalized, now, actor);
        FinalizedAtUtc = now;
    }
    public void Supersede(DateTimeOffset now, string actor) => Transition(PayrollPeriodLifecycle.Finalized, PayrollPeriodLifecycle.Superseded, now, actor);

    private void Transition(string expected, string next, DateTimeOffset now, string actor)
    {
        if (Status != expected)
            throw new DomainRuleException("PAYROLL_PERIOD_STATE_INVALID", $"Kỳ lương phải ở trạng thái {expected}.");
        Status = next;
        UpdatedAtUtc = now;
        UpdatedBy = actor;
        Touch();
    }
}

public sealed class PayrollSourceManifest : Entity
{
    private PayrollSourceManifest() { }
    public PayrollSourceManifest(Guid id, Guid payrollPeriodId, string sourceType, string sourceReference,
        string checksum, DateTimeOffset capturedAtUtc)
    {
        Id = id; PayrollPeriodId = payrollPeriodId; SourceType = Required(sourceType, 40);
        SourceReference = Required(sourceReference, 160); Checksum = Required(checksum, 128);
        CapturedAtUtc = capturedAtUtc;
    }
    public Guid PayrollPeriodId { get; private set; }
    public string SourceType { get; private set; } = string.Empty;
    public string SourceReference { get; private set; } = string.Empty;
    public string Checksum { get; private set; } = string.Empty;
    public DateTimeOffset CapturedAtUtc { get; private set; }
    private static string Required(string value, int max) => string.IsNullOrWhiteSpace(value) || value.Trim().Length > max
        ? throw new DomainRuleException("PAYROLL_SOURCE_INVALID", "Nguồn tính lương không hợp lệ.") : value.Trim();
}

public sealed class PayrollEmployeeSnapshot : Entity
{
    private PayrollEmployeeSnapshot() { }
    public PayrollEmployeeSnapshot(Guid id, Guid payrollPeriodId, Guid employeeId,
        Guid compensationProfileVersionId, string employeeNumber, string employeeName,
        Guid organizationNodeId, string? ethnicity, decimal baseSalary, decimal employmentFraction,
        decimal standardDays, decimal payableDays, decimal paidLeaveDays, decimal overtimeMinutes)
    {
        if (baseSalary < 0 || employmentFraction <= 0 || standardDays < 0 || payableDays < 0)
            throw new DomainRuleException("PAYROLL_SNAPSHOT_INVALID", "Snapshot nhân viên không hợp lệ.");
        Id=id;PayrollPeriodId=payrollPeriodId;EmployeeId=employeeId;CompensationProfileVersionId=compensationProfileVersionId;
        EmployeeNumber=employeeNumber;EmployeeName=employeeName;OrganizationNodeId=organizationNodeId;Ethnicity=ethnicity;
        BaseSalary=baseSalary;EmploymentFraction=employmentFraction;StandardDays=standardDays;PayableDays=payableDays;PaidLeaveDays=paidLeaveDays;OvertimeMinutes=overtimeMinutes;
    }
    public Guid PayrollPeriodId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid CompensationProfileVersionId { get; private set; }
    public string EmployeeNumber { get; private set; } = string.Empty;
    public string EmployeeName { get; private set; } = string.Empty;
    public Guid OrganizationNodeId { get; private set; }
    public string? Ethnicity { get; private set; }
    public decimal BaseSalary { get; private set; }
    public decimal EmploymentFraction { get; private set; }
    public decimal StandardDays { get; private set; }
    public decimal PayableDays { get; private set; }
    public decimal PaidLeaveDays { get; private set; }
    public decimal OvertimeMinutes { get; private set; }
}

public sealed class PayrollCalculation : VersionedEntity
{
    private PayrollCalculation() { }
    public PayrollCalculation(Guid id, Guid payrollPeriodId, Guid employeeSnapshotId, Guid employeeId,
        decimal gross, decimal deductions, DateTimeOffset now)
    {
        if (gross < 0 || deductions < 0 || gross - deductions < 0)
            throw new DomainRuleException("PAYROLL_NET_NEGATIVE", "Lương thực nhận không được âm.");
        Id=id;PayrollPeriodId=payrollPeriodId;EmployeeSnapshotId=employeeSnapshotId;EmployeeId=employeeId;
        GrossAmount=gross;Deductions=deductions;NetAmount=gross-deductions;CalculatedAtUtc=now;
    }
    public Guid PayrollPeriodId { get; private set; }
    public Guid EmployeeSnapshotId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public decimal GrossAmount { get; private set; }
    public decimal Deductions { get; private set; }
    public decimal NetAmount { get; private set; }
    public DateTimeOffset CalculatedAtUtc { get; private set; }
}

public sealed class PayrollLineItem : Entity
{
    private PayrollLineItem() { }
    public PayrollLineItem(Guid id, Guid calculationId, string componentCode, string displayName,
        string category, decimal amount, int displayOrder, Guid? formulaVersionId = null,
        Guid? appliedPolicyVersionId = null, string? policyBranchCode = null, string? evaluationTraceJson = null)
    {
        if (amount < 0) throw new DomainRuleException("PAYROLL_LINE_INVALID", "Giá trị dòng lương không được âm.");
        Id=id;PayrollCalculationId=calculationId;ComponentCode=componentCode;DisplayName=displayName;
        Category=category;Amount=amount;DisplayOrder=displayOrder;FormulaVersionId=formulaVersionId;
        AppliedPolicyVersionId=appliedPolicyVersionId;PolicyBranchCode=policyBranchCode;EvaluationTraceJson=evaluationTraceJson;
    }
    public Guid PayrollCalculationId { get; private set; }
    public string ComponentCode { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public int DisplayOrder { get; private set; }
    public Guid? FormulaVersionId { get; private set; }
    public Guid? AppliedPolicyVersionId { get; private set; }
    public string? PolicyBranchCode { get; private set; }
    public string? EvaluationTraceJson { get; private set; }
}

public sealed class PayrollIssue : Entity
{
    private PayrollIssue() { }
    public PayrollIssue(Guid id, Guid payrollPeriodId, Guid? employeeId, string code, string message,
        string severity, DateTimeOffset now)
    { Id=id;PayrollPeriodId=payrollPeriodId;EmployeeId=employeeId;Code=code;Message=message;Severity=severity;CreatedAtUtc=now; }
    public Guid PayrollPeriodId { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string Severity { get; private set; } = PayrollIssueSeverity.HardBlocker;
    public bool IsResolved { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public void Resolve() => IsResolved = true;
}

public sealed class PayslipVersion : Entity
{
    private PayslipVersion() { }
    public PayslipVersion(Guid id, Guid payrollPeriodId, Guid calculationId, Guid employeeId,
        int year, int month, int revision, decimal gross, decimal deductions, decimal net,
        DateTimeOffset publishedAtUtc)
    { Id=id;PayrollPeriodId=payrollPeriodId;PayrollCalculationId=calculationId;EmployeeId=employeeId;Year=year;Month=month;Revision=revision;GrossAmount=gross;Deductions=deductions;NetAmount=net;PublishedAtUtc=publishedAtUtc; }
    public Guid PayrollPeriodId { get; private set; }
    public Guid PayrollCalculationId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public int Revision { get; private set; }
    public decimal GrossAmount { get; private set; }
    public decimal Deductions { get; private set; }
    public decimal NetAmount { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }
}
