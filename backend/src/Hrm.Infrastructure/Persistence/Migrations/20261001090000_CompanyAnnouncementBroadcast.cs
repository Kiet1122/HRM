using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261001090000_CompanyAnnouncementBroadcast")]
public partial class CompanyAnnouncementBroadcast : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        IF NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry]
                       WHERE [CanonicalCode]=N'notification.broadcast')
            INSERT INTO [hrm].[PermissionCatalogEntry]
                ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
            VALUES (NEWID(),N'notification.broadcast',N'Active',N'CAP-NOT-001',N'core-v1');

        INSERT INTO [hrm].[PermissionProfileEntry]([Id],[ProfileId],[PermissionId])
        SELECT NEWID(),profile.[Id],permission.[Id]
        FROM [hrm].[PermissionProfile] profile
        CROSS JOIN [hrm].[PermissionCatalogEntry] permission
        WHERE profile.[CompatibleActor]=N'HR' AND profile.[Lifecycle]=N'Active'
          AND permission.[CanonicalCode]=N'notification.broadcast'
          AND permission.[Lifecycle]=N'Active'
          AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] entry
                          WHERE entry.[ProfileId]=profile.[Id]
                            AND entry.[PermissionId]=permission.[Id]);

        UPDATE [hrm].[PermissionCatalogEntry]
        SET [Lifecycle]=N'Inactive'
        WHERE [CanonicalCode]=N'notification.archive_self';

        DELETE entry
        FROM [hrm].[PermissionProfileEntry] entry
        INNER JOIN [hrm].[PermissionCatalogEntry] permission
            ON permission.[Id]=entry.[PermissionId]
        WHERE permission.[CanonicalCode]=N'notification.archive_self';

        IF NOT EXISTS (SELECT 1 FROM [hrm].[NotificationTemplate]
                       WHERE [Code]=N'COMPANY_ANNOUNCEMENT' AND [TemplateVersion]=1)
            INSERT INTO [hrm].[NotificationTemplate]
                ([Id],[Code],[TemplateVersion],[EventType],[TitleTemplate],
                 [BodyTemplate],[AllowedVariablesJson],[Status],[Checksum],[Version])
            VALUES
                ('d0100000-0000-0000-0000-000000000004',N'COMPANY_ANNOUNCEMENT',1,
                 N'CompanyAnnouncementSent',N'{title}',N'{body}',N'["title","body"]',
                 N'Published',N'NOT-COMPANY-ANNOUNCEMENT-V1',0);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(
        """
        DELETE FROM [hrm].[PermissionProfileEntry]
        WHERE [PermissionId] IN (SELECT [Id] FROM [hrm].[PermissionCatalogEntry]
                                 WHERE [CanonicalCode]=N'notification.broadcast');
        DELETE FROM [hrm].[PermissionCatalogEntry]
        WHERE [CanonicalCode]=N'notification.broadcast';
        DELETE FROM [hrm].[NotificationTemplate]
        WHERE [Code]=N'COMPANY_ANNOUNCEMENT' AND [TemplateVersion]=1;
        UPDATE [hrm].[PermissionCatalogEntry]
        SET [Lifecycle]=N'Active'
        WHERE [CanonicalCode]=N'notification.archive_self';
        INSERT INTO [hrm].[PermissionProfileEntry]([Id],[ProfileId],[PermissionId])
        SELECT NEWID(),profile.[Id],permission.[Id]
        FROM [hrm].[PermissionProfile] profile
        CROSS JOIN [hrm].[PermissionCatalogEntry] permission
        WHERE profile.[CompatibleActor] IN (N'Employee',N'Manager',N'HR',N'Director',N'Admin')
          AND permission.[CanonicalCode]=N'notification.archive_self'
          AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] entry
                          WHERE entry.[ProfileId]=profile.[Id]
                            AND entry.[PermissionId]=permission.[Id]);
        """);
}
