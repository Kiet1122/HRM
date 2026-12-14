using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

/// <summary>
/// Grants the reporting and AI capabilities already present in the catalog to
/// every active HR permission profile.  Earlier migrations introduced the
/// catalog entries but did not upgrade existing HR profiles, which caused the
/// UI to render routes that consistently returned HTTP 403.
/// </summary>
public partial class SyncHrReportingAndAiPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            WITH RequiredPermission (CanonicalCode) AS (
                SELECT [CanonicalCode] FROM (VALUES
                    (N'dashboard.view_scope'),
                    (N'report.run'),
                    (N'report.employee_view'),
                    (N'report.employee_export'),
                    (N'report.attendance_view'),
                    (N'report.attendance_export'),
                    (N'report.leave_view'),
                    (N'report.leave_export'),
                    (N'report.overtime_view'),
                    (N'report.overtime_export'),
                    (N'report.payroll_summary'),
                    (N'report.payroll_detail'),
                    (N'report.payroll_export'),
                    (N'report.audit_view'),
                    (N'ai.catalog_view'),
                    (N'ai.assistant_use'),
                    (N'ai.analysis_run'),
                    (N'ai.insight_view_scope'),
                    (N'ai.insight_review'),
                    (N'ai.model_manage'),
                    (N'ai.audit_view')
                ) source([CanonicalCode])
            )
            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] profile
            INNER JOIN RequiredPermission required ON 1 = 1
            INNER JOIN [hrm].[PermissionCatalogEntry] permission
                ON permission.[CanonicalCode] = required.[CanonicalCode]
                AND permission.[Lifecycle] = N'Active'
            WHERE profile.[CompatibleActor] = N'HR'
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
            INNER JOIN [hrm].[PermissionProfile] profile ON profile.[Id] = entry.[ProfileId]
            INNER JOIN [hrm].[PermissionCatalogEntry] permission ON permission.[Id] = entry.[PermissionId]
            WHERE profile.[CompatibleActor] = N'HR'
              AND permission.[CanonicalCode] IN (
                  N'dashboard.view_scope', N'report.run', N'report.employee_view', N'report.employee_export',
                  N'report.attendance_view', N'report.attendance_export', N'report.leave_view', N'report.leave_export',
                  N'report.overtime_view', N'report.overtime_export', N'report.payroll_summary', N'report.payroll_detail',
                  N'report.payroll_export', N'report.audit_view', N'ai.catalog_view', N'ai.assistant_use',
                  N'ai.analysis_run', N'ai.insight_view_scope', N'ai.insight_review', N'ai.model_manage', N'ai.audit_view'
              );
            """);
    }
}
