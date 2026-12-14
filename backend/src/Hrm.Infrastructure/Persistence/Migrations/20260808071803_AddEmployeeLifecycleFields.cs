using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeLifecycleFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "EmploymentEndDate",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InactiveReason",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeRecord_WorkEmail",
                schema: "hrm",
                table: "EmployeeRecord",
                column: "WorkEmail",
                unique: true,
                filter: "[WorkEmail] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeeRecord_WorkEmail",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "EmploymentEndDate",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "InactiveReason",
                schema: "hrm",
                table: "EmployeeRecord");
        }
    }
}
