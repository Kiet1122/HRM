using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260815052000_SyncCalendarPermissions")]
public partial class SyncCalendarPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [hrm].[FictionalIdentity])
BEGIN
    INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
    SELECT NEWID(),v.Code,N'Active',N'CAP-REQ-008',N'core-v1'
    FROM (VALUES
      (N'calendar.view'),(N'calendar.view_history'),(N'calendar.create'),(N'calendar.update_draft'),
      (N'calendar.validate'),(N'calendar.preview_impact'),(N'calendar.publish'),(N'calendar.create_revision'),(N'calendar.view_audit')) v(Code)
    WHERE NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] p WHERE p.CanonicalCode=v.Code);

    INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
    SELECT NEWID(),pp.Id,pc.Id
    FROM [hrm].[PermissionProfile] pp
    JOIN [hrm].[PermissionCatalogEntry] pc ON pc.CanonicalCode IN (N'calendar.view',N'calendar.view_history',N'calendar.create',N'calendar.update_draft',N'calendar.validate',N'calendar.preview_impact',N'calendar.publish',N'calendar.create_revision',N'calendar.view_audit')
    WHERE pp.Code=N'DEMO-HR'
      AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);

    INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
    SELECT NEWID(),pp.Id,pc.Id
    FROM [hrm].[PermissionProfile] pp
    JOIN [hrm].[PermissionCatalogEntry] pc ON pc.CanonicalCode=N'calendar.view'
    WHERE pp.Code IN (N'DEMO-EMPLOYEE',N'DEMO-MANAGER',N'DEMO-DIRECTOR')
      AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);
END");
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
