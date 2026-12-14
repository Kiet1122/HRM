using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

public partial class ExpandPolicyTypes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("ALTER TABLE [hrm].[Policy] DROP CONSTRAINT [CK_Policy_Type];");
        migrationBuilder.Sql("ALTER TABLE [hrm].[Policy] ADD CONSTRAINT [CK_Policy_Type] CHECK ([PolicyType] IN ('Attendance','Leave','Overtime','Salary','Bonus','Allowance','Deduction','Insurance','Benefit','Tax')); ");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("ALTER TABLE [hrm].[Policy] DROP CONSTRAINT [CK_Policy_Type];");
        migrationBuilder.Sql("ALTER TABLE [hrm].[Policy] ADD CONSTRAINT [CK_Policy_Type] CHECK ([PolicyType] IN ('Attendance','Leave','Overtime')); ");
    }
}
