using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260815053000_SyncFormulaPermissions")]
public partial class SyncFormulaPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [hrm].[FictionalIdentity])
BEGIN
    INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
    SELECT NEWID(),v.Code,N'Active',N'CAP-REP-003',N'core-v1'
    FROM (VALUES
      (N'formula.view'),(N'formula.view_history'),(N'formula.component_create'),(N'formula.create'),
      (N'formula.create_version'),(N'formula.update_draft'),(N'formula.validate'),(N'formula.simulate'),
      (N'formula.approve'),(N'formula.activate'),(N'formula.inactivate'),(N'formula.cancel')) v(Code)
    WHERE NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] p WHERE p.CanonicalCode=v.Code);

    INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
    SELECT NEWID(),pp.Id,pc.Id
    FROM [hrm].[PermissionProfile] pp
    JOIN [hrm].[PermissionCatalogEntry] pc ON pc.CanonicalCode IN (
      N'formula.view',N'formula.view_history',N'formula.component_create',N'formula.create',
      N'formula.create_version',N'formula.update_draft',N'formula.validate',N'formula.simulate',
      N'formula.approve',N'formula.activate',N'formula.inactivate',N'formula.cancel')
    WHERE pp.Code=N'DEMO-HR'
      AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);
END");
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
