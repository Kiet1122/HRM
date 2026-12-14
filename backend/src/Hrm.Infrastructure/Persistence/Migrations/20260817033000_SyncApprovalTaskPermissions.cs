using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;
[DbContext(typeof(HrmDbContext))]
[Migration("20260817033000_SyncApprovalTaskPermissions")]
public partial class SyncApprovalTaskPermissions : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql(@"
DECLARE @codes TABLE(Code nvarchar(100)); INSERT INTO @codes VALUES
(N'approval.view_inbox'),(N'approval.view_scope'),(N'approval.view_history'),(N'approval.view_escalation'),(N'approval.send_reminder');
INSERT INTO [hrm].[PermissionCatalogEntry]([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
SELECT NEWID(),c.Code,N'Active',N'CAP-REP-004',N'core-v1' FROM @codes c WHERE NOT EXISTS(SELECT 1 FROM [hrm].[PermissionCatalogEntry]p WHERE p.CanonicalCode=c.Code);
INSERT INTO [hrm].[PermissionProfileEntry]([Id],[ProfileId],[PermissionId])
SELECT NEWID(),pp.Id,pc.Id FROM [hrm].[PermissionProfile]pp CROSS JOIN [hrm].[PermissionCatalogEntry]pc WHERE
((pp.Code=N'DEMO-HR' AND pc.CanonicalCode IN(N'approval.view_inbox',N'approval.view_scope',N'approval.view_history')) OR
 (pp.Code=N'DEMO-MANAGER' AND pc.CanonicalCode IN(N'approval.view_inbox',N'approval.view_scope',N'approval.view_history')) OR
 (pp.Code=N'DEMO-DIRECTOR' AND pc.CanonicalCode IN(N'approval.view_escalation',N'approval.send_reminder')))
AND NOT EXISTS(SELECT 1 FROM [hrm].[PermissionProfileEntry]e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);");
    protected override void Down(MigrationBuilder m){}
}
