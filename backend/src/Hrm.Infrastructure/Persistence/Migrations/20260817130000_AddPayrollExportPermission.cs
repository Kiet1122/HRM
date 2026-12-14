using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

public partial class AddPayrollExportPermission : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] WHERE [CanonicalCode] = N'payroll.export')
                INSERT INTO [hrm].[PermissionCatalogEntry] ([Id], [CanonicalCode], [CapabilityId], [Lifecycle], [CatalogVersion])
                VALUES (NEWID(), N'payroll.export', N'CAP-PAY-007', N'Active', N'core-v1');

            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] profile
            CROSS JOIN [hrm].[PermissionCatalogEntry] permission
            WHERE profile.[CompatibleActor] = N'HR'
              AND profile.[Lifecycle] = N'Active'
              AND permission.[CanonicalCode] = N'payroll.export'
              AND NOT EXISTS (
                  SELECT 1 FROM [hrm].[PermissionProfileEntry] existing
                  WHERE existing.[ProfileId] = profile.[Id] AND existing.[PermissionId] = permission.[Id]
              );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DELETE entry
            FROM [hrm].[PermissionProfileEntry] entry
            INNER JOIN [hrm].[PermissionCatalogEntry] permission ON permission.[Id] = entry.[PermissionId]
            WHERE permission.[CanonicalCode] = N'payroll.export';
            DELETE FROM [hrm].[PermissionCatalogEntry] WHERE [CanonicalCode] = N'payroll.export';
            """);
    }
}
