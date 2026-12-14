using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace Hrm.Infrastructure.Persistence.Migrations;
[DbContext(typeof(HrmDbContext))]
[Migration("20260815092000_SyncCompensationPermissions")]
public partial class SyncCompensationPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [hrm].[FictionalIdentity])
BEGIN
 INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
 SELECT NEWID(),v.Code,N'Active',N'CAP-REP-003',N'core-v1' FROM (VALUES(N'compensation.view'),(N'compensation.create'),(N'compensation.validate'),(N'compensation.activate'),(N'compensation.cancel'))v(Code) WHERE NOT EXISTS(SELECT 1 FROM [hrm].[PermissionCatalogEntry]p WHERE p.CanonicalCode=v.Code);
 INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
 SELECT NEWID(),pp.Id,pc.Id FROM [hrm].[PermissionProfile]pp JOIN [hrm].[PermissionCatalogEntry]pc ON pc.CanonicalCode IN(N'compensation.view',N'compensation.create',N'compensation.validate',N'compensation.activate',N'compensation.cancel') WHERE pp.Code=N'DEMO-HR' AND NOT EXISTS(SELECT 1 FROM [hrm].[PermissionProfileEntry]e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);
END");
    protected override void Down(MigrationBuilder migrationBuilder) { }
}
