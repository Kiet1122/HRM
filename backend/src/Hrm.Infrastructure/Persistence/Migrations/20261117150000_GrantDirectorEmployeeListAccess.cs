using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261117150000_GrantDirectorEmployeeListAccess")]
public partial class GrantDirectorEmployeeListAccess : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] profile
            INNER JOIN [hrm].[PermissionCatalogEntry] permission
                ON permission.[CanonicalCode] = N'employee.view_scope'
                AND permission.[Lifecycle] = N'Active'
            WHERE profile.[CompatibleActor] = N'Director'
              AND profile.[Lifecycle] = N'Active'
              AND NOT EXISTS (
                  SELECT 1 FROM [hrm].[PermissionProfileEntry] currentEntry
                  WHERE currentEntry.[ProfileId] = profile.[Id]
                    AND currentEntry.[PermissionId] = permission.[Id]
              );
            """);
        migrationBuilder.Sql("""
            UPDATE [hrm].[ReportDefinition]
            SET [ColumnsJson] = N'["year","month","revision","employeeCount","grossAmount","deductions","netAmount","status"]'
            WHERE [Code] = N'PAYROLL_SUMMARY';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DELETE entry
            FROM [hrm].[PermissionProfileEntry] entry
            INNER JOIN [hrm].[PermissionProfile] profile
                ON profile.[Id] = entry.[ProfileId]
            INNER JOIN [hrm].[PermissionCatalogEntry] permission
                ON permission.[Id] = entry.[PermissionId]
            WHERE profile.[CompatibleActor] = N'Director'
              AND permission.[CanonicalCode] = N'employee.view_scope';
            """);
        migrationBuilder.Sql("""
            UPDATE [hrm].[ReportDefinition]
            SET [ColumnsJson] = N'["year","month","revision","status"]'
            WHERE [Code] = N'PAYROLL_SUMMARY';
            """);
    }
}
