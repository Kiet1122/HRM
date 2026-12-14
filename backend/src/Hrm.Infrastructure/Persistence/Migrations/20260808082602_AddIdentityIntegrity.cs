using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentityIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_FictionalIdentity_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity",
                column: "EmployeeId",
                unique: true,
                filter: "[EmployeeId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_FictionalIdentity_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity",
                column: "EmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FictionalIdentity_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropIndex(
                name: "IX_FictionalIdentity_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity");
        }
    }
}
