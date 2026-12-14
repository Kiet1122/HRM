using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261119110000_RepairAdminDashboardPermissionSync")]
public partial class RepairAdminDashboardPermissionSync : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] WHERE [CanonicalCode] = N'dashboard.view_technical')
BEGIN
    INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
    SELECT NEWID(), profile.[Id], permission.[Id]
    FROM [hrm].[PermissionProfile] profile
    CROSS JOIN [hrm].[PermissionCatalogEntry] permission
    WHERE profile.[CompatibleActor] = N'Admin'
      AND profile.[Lifecycle] = N'Active'
      AND permission.[CanonicalCode] = N'dashboard.view_technical'
      AND permission.[Lifecycle] = N'Active'
      AND NOT EXISTS (
          SELECT 1
          FROM [hrm].[PermissionProfileEntry] entry
          WHERE entry.[ProfileId] = profile.[Id]
            AND entry.[PermissionId] = permission.[Id]);
END");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Permission synchronization is intentionally non-destructive.
    }
}
