using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;
[DbContext(typeof(HrmDbContext))]
[Migration("20260817030000_SyncWorkflowPermissions")]
public partial class SyncWorkflowPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql(@"
DECLARE @codes TABLE(Code nvarchar(100)); INSERT INTO @codes VALUES
(N'workflow.view'),(N'workflow.view_history'),(N'workflow.create'),(N'workflow.create_version'),
(N'workflow.update_draft'),(N'workflow.validate'),(N'workflow.simulate'),(N'workflow.approve'),
(N'workflow.activate'),(N'workflow.inactivate'),(N'workflow.view_instances'),(N'workflow.reconcile'),(N'workflow.view_audit');
INSERT INTO [hrm].[PermissionCatalogEntry]([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
SELECT NEWID(),c.Code,N'Active',N'CAP-REP-004',N'core-v1' FROM @codes c WHERE NOT EXISTS(SELECT 1 FROM [hrm].[PermissionCatalogEntry]p WHERE p.CanonicalCode=c.Code);
INSERT INTO [hrm].[PermissionProfileEntry]([Id],[ProfileId],[PermissionId])
SELECT NEWID(),pp.Id,pc.Id FROM [hrm].[PermissionProfile]pp CROSS JOIN [hrm].[PermissionCatalogEntry]pc
WHERE pp.Code=N'DEMO-HR' AND pc.CanonicalCode IN(SELECT Code FROM @codes)
AND NOT EXISTS(SELECT 1 FROM [hrm].[PermissionProfileEntry]e WHERE e.ProfileId=pp.Id AND e.PermissionId=pc.Id);");
    protected override void Down(MigrationBuilder migrationBuilder){}
}
