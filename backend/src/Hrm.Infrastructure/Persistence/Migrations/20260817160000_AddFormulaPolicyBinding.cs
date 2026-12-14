using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

public partial class AddFormulaPolicyBinding : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "PolicyVersionId",
            schema: "hrm",
            table: "FormulaVersion",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_FormulaVersion_PolicyVersionId",
            schema: "hrm",
            table: "FormulaVersion",
            column: "PolicyVersionId");

        migrationBuilder.AddForeignKey(
            name: "FK_FormulaVersion_PolicyVersion_PolicyVersionId",
            schema: "hrm",
            table: "FormulaVersion",
            column: "PolicyVersionId",
            principalSchema: "hrm",
            principalTable: "PolicyVersion",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_FormulaVersion_PolicyVersion_PolicyVersionId",
            schema: "hrm",
            table: "FormulaVersion");

        migrationBuilder.DropIndex(
            name: "IX_FormulaVersion_PolicyVersionId",
            schema: "hrm",
            table: "FormulaVersion");

        migrationBuilder.DropColumn(
            name: "PolicyVersionId",
            schema: "hrm",
            table: "FormulaVersion");
    }
}
