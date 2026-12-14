using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261018090000_AddAccountAdministrationPermissions")]
public sealed class AddAccountAdministrationPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] WHERE [CanonicalCode] = N'account.reset_password')
                INSERT INTO [hrm].[PermissionCatalogEntry] ([Id], [CanonicalCode], [Lifecycle], [CapabilityId], [CatalogVersion])
                VALUES (NEWID(), N'account.reset_password', N'Active', N'CAP-REQ-001', N'core-v1');

            IF NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] WHERE [CanonicalCode] = N'permission_catalog.view')
                INSERT INTO [hrm].[PermissionCatalogEntry] ([Id], [CanonicalCode], [Lifecycle], [CapabilityId], [CatalogVersion])
                VALUES (NEWID(), N'permission_catalog.view', N'Active', N'CAP-REQ-001', N'core-v1');

            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] AS profile
            CROSS JOIN [hrm].[PermissionCatalogEntry] AS permission
            WHERE profile.[CompatibleActor] = N'Admin'
              AND profile.[Lifecycle] = N'Active'
              AND permission.[CanonicalCode] IN (N'account.reset_password', N'permission_catalog.view')
              AND NOT EXISTS (
                  SELECT 1 FROM [hrm].[PermissionProfileEntry] AS existing
                  WHERE existing.[ProfileId] = profile.[Id]
                    AND existing.[PermissionId] = permission.[Id]);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DELETE entry
            FROM [hrm].[PermissionProfileEntry] AS entry
            INNER JOIN [hrm].[PermissionCatalogEntry] AS permission
                ON permission.[Id] = entry.[PermissionId]
            INNER JOIN [hrm].[PermissionProfile] AS profile
                ON profile.[Id] = entry.[ProfileId]
            WHERE profile.[CompatibleActor] = N'Admin'
              AND permission.[CanonicalCode] IN (N'account.reset_password', N'permission_catalog.view');

            DELETE permission
            FROM [hrm].[PermissionCatalogEntry] AS permission
            WHERE permission.[CanonicalCode] IN (N'account.reset_password', N'permission_catalog.view')
              AND NOT EXISTS (
                  SELECT 1 FROM [hrm].[PermissionProfileEntry] AS entry
                  WHERE entry.[PermissionId] = permission.[Id]);
            """);
    }
}
