using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace Hrm.Infrastructure.Persistence.Migrations;
[DbContext(typeof(HrmDbContext))]
[Migration("20260815093000_SyncCompensationReadPermissions")]
public partial class SyncCompensationReadPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [hrm].[FictionalIdentity])
BEGIN
 INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
 SELECT NEWID(),v.Code,N'Active',N'CAP-REP-003',N'core-v1' FROM (VALUES(N'compensation.view_self'),(N'compensation.view_history'))v(Code) WHERE NOT EXISTS(SELECT 1 FROM [hrm].[PermissionCatalogEntry]p WHERE p.CanonicalCode=v.Code);
 INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
 SELECT NEWID(),pp.Id,pc.Id FROM [hrm].[PermissionProfile]pp JOIN [hrm].[PermissionCatalogEntry]pc ON pc.CanonicalCode=N'compensation.view_self' WHERE pp.Code=N'DEMO-EMPLOYEE' AND NOT EXISTS(SELECT 1 FROM [hrm].[PermissionProfileEntry]e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);
 INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
 SELECT NEWID(),pp.Id,pc.Id FROM [hrm].[PermissionProfile]pp JOIN [hrm].[PermissionCatalogEntry]pc ON pc.CanonicalCode=N'compensation.view_history' WHERE pp.Code=N'DEMO-HR' AND NOT EXISTS(SELECT 1 FROM [hrm].[PermissionProfileEntry]e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);
END");
    protected override void Down(MigrationBuilder migrationBuilder) { }
}
