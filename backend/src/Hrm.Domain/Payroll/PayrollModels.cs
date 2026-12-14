using Hrm.Domain.Common;

namespace Hrm.Domain.Payroll;

public sealed class PayslipRecord : VersionedEntity
{
    private PayslipRecord() { }

    public PayslipRecord(Guid id, Guid employeeId, int year, int month,
        DateOnly periodStart, DateOnly periodEnd, decimal grossAmount,
        decimal deductions, decimal netAmount, string status, DateTimeOffset publishedAtUtc)
    {
        Id = id;
        EmployeeId = employeeId;
        Year = year;
        Month = month;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        GrossAmount = grossAmount;
        Deductions = deductions;
        NetAmount = netAmount;
        Status = status;
        PublishedAtUtc = publishedAtUtc;
    }

    public Guid EmployeeId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public DateOnly PeriodStart { get; private set; }
    public DateOnly PeriodEnd { get; private set; }
    public decimal GrossAmount { get; private set; }
    public decimal Deductions { get; private set; }
    public decimal NetAmount { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTimeOffset PublishedAtUtc { get; private set; }
}
