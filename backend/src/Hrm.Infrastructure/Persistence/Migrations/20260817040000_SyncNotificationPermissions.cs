using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260817040000_SyncNotificationPermissions")]
public partial class SyncNotificationPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DECLARE @codes TABLE(Code nvarchar(100));
        INSERT INTO @codes VALUES
        (N'notification.view_self'),(N'notification.mark_self'),
        (N'notification.archive_self'),(N'notification.delivery_view'),
        (N'notification.delivery_retry');
        INSERT INTO [hrm].[PermissionCatalogEntry]
            ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
        SELECT NEWID(),c.Code,N'Active',N'CAP-NOT-001',N'core-v1'
        FROM @codes c
        WHERE NOT EXISTS
            (SELECT 1 FROM [hrm].[PermissionCatalogEntry] p WHERE p.CanonicalCode=c.Code);

        INSERT INTO [hrm].[PermissionProfileEntry]([Id],[ProfileId],[PermissionId])
        SELECT NEWID(),profile.Id,permission.Id
        FROM [hrm].[PermissionProfile] profile
        CROSS JOIN [hrm].[PermissionCatalogEntry] permission
        WHERE permission.CanonicalCode IN
                (N'notification.view_self',N'notification.mark_self',N'notification.archive_self')
          AND NOT EXISTS
                (SELECT 1 FROM [hrm].[PermissionProfileEntry] entry
                 WHERE entry.ProfileId=profile.Id AND entry.PermissionId=permission.Id);

        INSERT INTO [hrm].[PermissionProfileEntry]([Id],[ProfileId],[PermissionId])
        SELECT NEWID(),profile.Id,permission.Id
        FROM [hrm].[PermissionProfile] profile
        CROSS JOIN [hrm].[PermissionCatalogEntry] permission
        WHERE profile.Code=N'DEMO-ADMIN'
          AND permission.CanonicalCode IN
                (N'notification.delivery_view',N'notification.delivery_retry')
          AND NOT EXISTS
                (SELECT 1 FROM [hrm].[PermissionProfileEntry] entry
                 WHERE entry.ProfileId=profile.Id AND entry.PermissionId=permission.Id);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
