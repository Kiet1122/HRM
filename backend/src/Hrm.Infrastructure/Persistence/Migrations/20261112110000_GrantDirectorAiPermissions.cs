using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261112110000_GrantDirectorAiPermissions")]
public partial class GrantDirectorAiPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            WITH RequiredPermission (CanonicalCode) AS (
                SELECT [CanonicalCode] FROM (VALUES
                    (N'ai.catalog_view'),
                    (N'ai.assistant_use'),
                    (N'ai.analysis_run'),
                    (N'ai.insight_view_scope'),
                    (N'ai.insight_review')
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
                  SELECT 1 FROM [hrm].[PermissionProfileEntry] currentEntry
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
            WHERE profile.[CompatibleActor] = N'Director'
              AND permission.[CanonicalCode] IN (
                N'ai.catalog_view', N'ai.assistant_use', N'ai.analysis_run',
                N'ai.insight_view_scope', N'ai.insight_review'
              );
            """);
    }
}
