using Hrm.Application.Access;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Api.Endpoints;

public static class SelfServiceEndpoints
{
    public static RouteGroupBuilder MapSelfServiceEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/payroll/me/payslips", async (
                ICurrentAccessContext current, HrmDbContext db, int? year, int? pageSize,
                CancellationToken cancellationToken) =>
        {
            var employeeId = current.GetRequired().EmployeeId
                ?? throw new InvalidOperationException("Employee context is required.");
            var take = Math.Clamp(pageSize ?? 50, 1, 100);
            var query = db.PayslipVersionsSet.AsNoTracking()
                .Where(item => item.EmployeeId == employeeId);
            if (year is not null) query = query.Where(item => item.Year == year);
            var versions = await query.OrderByDescending(item => item.Year)
                .ThenByDescending(item => item.Month).ThenByDescending(item => item.Revision)
                .Select(item => new
                {
                    id = item.Id,
                    employeeId = item.EmployeeId,
                    year = item.Year,
                    month = item.Month,
                    periodStart = new DateOnly(item.Year, item.Month, 1),
                    periodEnd = new DateOnly(item.Year, item.Month, 1).AddMonths(1).AddDays(-1),
                    grossAmount = item.GrossAmount,
                    deductions = item.Deductions,
                    netAmount = item.NetAmount,
                    status = "Published",
                    publishedAtUtc = item.PublishedAtUtc,
                    version = item.Revision
                }).ToListAsync(cancellationToken);
            var items = versions.GroupBy(item => new { item.employeeId, item.year, item.month })
                .Select(group => group.OrderByDescending(item => item.version).First()).Take(take).ToList();
            return Results.Ok(new { items, hasMore = false });
        }).RequireAuthorization(CanonicalPermissions.PayslipViewSelf);

        api.MapGet("/payroll/me/payslips/{payslipId:guid}", async (
                Guid payslipId, ICurrentAccessContext current, HrmDbContext db,
                CancellationToken cancellationToken) =>
        {
            var employeeId = current.GetRequired().EmployeeId
                ?? throw new InvalidOperationException("Employee context is required.");
            var item = await db.PayslipVersionsSet.AsNoTracking()
                .Where(value => value.Id == payslipId && value.EmployeeId == employeeId)
                .Select(value => new
                {
                    id = value.Id, employeeId = value.EmployeeId, year = value.Year,
                    month = value.Month, periodStart = new DateOnly(value.Year, value.Month, 1), periodEnd = new DateOnly(value.Year, value.Month, 1).AddMonths(1).AddDays(-1),
                    grossAmount = value.GrossAmount, deductions = value.Deductions,
                    netAmount = value.NetAmount, status = "Published",
                    publishedAtUtc = value.PublishedAtUtc, version = value.Revision,
                    calculationId = value.PayrollCalculationId
                }).SingleOrDefaultAsync(cancellationToken);
            if (item is null) return Results.NotFound();

            var lineItems = await db.PayrollLineItemsSet.AsNoTracking()
                .Where(line => line.PayrollCalculationId == item.calculationId)
                .OrderBy(line => line.DisplayOrder)
                .ToListAsync(cancellationToken);
            var policyVersionIds = lineItems
                .Where(line => line.AppliedPolicyVersionId.HasValue)
                .Select(line => line.AppliedPolicyVersionId!.Value)
                .Distinct()
                .ToList();
            var policyLookup = (from version in db.PolicyVersionsSet.AsNoTracking()
                                join policy in db.PoliciesSet.AsNoTracking() on version.PolicyId equals policy.Id
                                where policyVersionIds.Contains(version.Id)
                                select new { version.Id, policy.Code, policy.Name, version.VersionNumber })
                .ToDictionary(value => value.Id);
            var detailLines = lineItems.Select(line => new
            {
                line.Id,
                line.ComponentCode,
                line.DisplayName,
                line.Category,
                line.Amount,
                line.DisplayOrder,
                line.AppliedPolicyVersionId,
                line.PolicyBranchCode,
                policy = line.AppliedPolicyVersionId is Guid policyVersionId
                    && policyLookup.TryGetValue(policyVersionId, out var policy)
                        ? new { id = policy.Id, policy.Code, policy.Name, versionNumber = policy.VersionNumber }
                        : null
            }).ToList();

            return Results.Ok(new
            {
                item.id, item.employeeId, item.year, item.month, item.periodStart, item.periodEnd,
                item.grossAmount, item.deductions, item.netAmount, item.status, item.publishedAtUtc,
                version = item.version,
                lineItems = detailLines
            });
        }).RequireAuthorization(CanonicalPermissions.PayslipViewSelf);

        return api;
    }
}
