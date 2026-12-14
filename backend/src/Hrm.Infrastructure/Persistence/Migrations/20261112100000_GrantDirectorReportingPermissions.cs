using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

/// <summary>
/// Aligns existing Director permission profiles with the strategic dashboard
/// and aggregate reporting contract. This data-only migration is idempotent.
/// </summary>
[DbContext(typeof(HrmDbContext))]
[Migration("20261112100000_GrantDirectorReportingPermissions")]
public partial class GrantDirectorReportingPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            WITH RequiredPermission (CanonicalCode) AS (
                SELECT [CanonicalCode] FROM (VALUES
                    (N'dashboard.view_company'),
                    (N'report.run'),
                    (N'report.attendance_view'),
                    (N'report.leave_view'),
                    (N'report.overtime_view'),
                    (N'report.payroll_summary'),
                    (N'approval.view_escalation'),
                    (N'approval.send_reminder')
                ) source([CanonicalCode])
            )
            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] profile
            INNER JOIN RequiredPermission required ON 1 = 1
            INNER JOIN [hrm].[PermissionCatalogEntry] permission
                ON permission.[CanonicalCode] = required.[CanonicalCode]
                AND permission.[Lifecycle] = N'Active'
            WHERE profile.[CompatibleActor] = N'Director'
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
            WHERE profile.[CompatibleActor] = N'Director'
              AND permission.[CanonicalCode] IN (
                  N'dashboard.view_company', N'report.run',
                  N'report.attendance_view', N'report.leave_view',
                  N'report.overtime_view', N'report.payroll_summary',
                  N'approval.view_escalation', N'approval.send_reminder'
              );
            """);
    }
}
