using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowPayrollResynchronization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollSourceManifest_PayrollPeriodId_SourceType",
                schema: "hrm",
                table: "PayrollSourceManifest");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollSourceManifest_PayrollPeriodId_SourceType_Checksum",
                schema: "hrm",
                table: "PayrollSourceManifest",
                columns: new[] { "PayrollPeriodId", "SourceType", "Checksum" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayrollSourceManifest_PayrollPeriodId_SourceType_Checksum",
                schema: "hrm",
                table: "PayrollSourceManifest");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollSourceManifest_PayrollPeriodId_SourceType",
                schema: "hrm",
                table: "PayrollSourceManifest",
                columns: new[] { "PayrollPeriodId", "SourceType" },
                unique: true);
        }
    }
}
