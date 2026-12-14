using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260815051000_FixOvertimePermissionLifecycle")]
public partial class FixOvertimePermissionLifecycle : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"UPDATE [hrm].[PermissionCatalogEntry]
SET [Lifecycle]=N'Active'
WHERE [CanonicalCode] IN (N'overtime.view_scope',N'overtime.create_for_report',N'overtime.submit',N'overtime.approve_hr',N'overtime.view_history',N'overtime.add_information');");
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
