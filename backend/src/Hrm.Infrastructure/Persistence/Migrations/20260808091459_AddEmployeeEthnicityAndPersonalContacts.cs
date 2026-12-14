using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeEthnicityAndPersonalContacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Ethnicity",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalEmail",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalPhone",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Ethnicity",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "PersonalEmail",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "PersonalPhone",
                schema: "hrm",
                table: "EmployeeRecord");
        }
    }
}
