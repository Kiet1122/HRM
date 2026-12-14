using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TypedPolicyParameterValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ValueBoolean",
                schema: "hrm",
                table: "PolicyParameter",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ValueDate",
                schema: "hrm",
                table: "PolicyParameter",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValueDecimal",
                schema: "hrm",
                table: "PolicyParameter",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ValueText",
                schema: "hrm",
                table: "PolicyParameter",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ValueBoolean",
                schema: "hrm",
                table: "PolicyParameter");

            migrationBuilder.DropColumn(
                name: "ValueDate",
                schema: "hrm",
                table: "PolicyParameter");

            migrationBuilder.DropColumn(
                name: "ValueDecimal",
                schema: "hrm",
                table: "PolicyParameter");

            migrationBuilder.DropColumn(
                name: "ValueText",
                schema: "hrm",
                table: "PolicyParameter");
        }
    }
}
