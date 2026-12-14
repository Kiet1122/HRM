using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260817013000_SyncPayrollPermissions")]
public partial class SyncPayrollPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"
DECLARE @codes TABLE(Code nvarchar(100));
INSERT INTO @codes VALUES
(N'payroll.view_summary'),(N'payroll.view_history'),(N'payroll.open'),(N'payroll.synchronize'),
(N'payroll.calculate'),(N'payroll.review'),(N'payroll.finalize'),(N'payroll.reopen');

INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
SELECT NEWID(), c.Code, N'Active', N'CAP-PAY-001', N'core-v1'
FROM @codes c
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] p WHERE p.[CanonicalCode]=c.Code);

INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
SELECT NEWID(), pp.Id, pc.Id
FROM [hrm].[PermissionProfile] pp
CROSS JOIN [hrm].[PermissionCatalogEntry] pc
WHERE pp.Code=N'DEMO-HR' AND pc.CanonicalCode IN (SELECT Code FROM @codes)
AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);

INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
SELECT NEWID(), pp.Id, pc.Id
FROM [hrm].[PermissionProfile] pp
JOIN [hrm].[PermissionCatalogEntry] pc ON pc.CanonicalCode=N'payroll.view_summary'
WHERE pp.Code=N'DEMO-DIRECTOR'
AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);
");

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
