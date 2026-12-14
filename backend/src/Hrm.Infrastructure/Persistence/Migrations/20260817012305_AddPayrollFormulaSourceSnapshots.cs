using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollFormulaSourceSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "OvertimeMinutes",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidLeaveDays",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OvertimeMinutes",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot");

            migrationBuilder.DropColumn(
                name: "PaidLeaveDays",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot");
        }
    }
}
