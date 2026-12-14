using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

/// <summary>
/// Brings existing Manager permission profiles in line with the canonical
/// Manager reporting contract. This is data-only and safe to run repeatedly.
/// </summary>
[DbContext(typeof(HrmDbContext))]
[Migration("20261106100000_GrantManagerReportingPermissions")]
public partial class GrantManagerReportingPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            WITH RequiredPermission (CanonicalCode) AS (
                SELECT [CanonicalCode] FROM (VALUES
                    (N'dashboard.view_scope'),
                    (N'report.run'),
                    (N'report.employee_view'),
                    (N'report.attendance_view'),
                    (N'report.leave_view'),
                    (N'report.overtime_view')
                ) source([CanonicalCode])
            )
            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] profile
            INNER JOIN RequiredPermission required ON 1 = 1
            INNER JOIN [hrm].[PermissionCatalogEntry] permission
                ON permission.[CanonicalCode] = required.[CanonicalCode]
                AND permission.[Lifecycle] = N'Active'
            WHERE profile.[CompatibleActor] = N'Manager'
              AND profile.[Lifecycle] = N'Active'
              AND NOT EXISTS (
                  SELECT 1
                  FROM [hrm].[PermissionProfileEntry] currentEntry
                  WHERE currentEntry.[ProfileId] = profile.[Id]
                    AND currentEntry.[PermissionId] = permission.[Id]
              );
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
            WHERE profile.[CompatibleActor] = N'Manager'
              AND permission.[CanonicalCode] IN (
                  N'dashboard.view_scope', N'report.run', N'report.employee_view',
                  N'report.attendance_view', N'report.leave_view', N'report.overtime_view'
              );
            """);
    }
}
