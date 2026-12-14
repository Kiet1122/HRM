using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PolicyPayrollConditionTree : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PayrollEffectJson",
                schema: "hrm",
                table: "PolicyVersion",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ethnicity",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AppliedPolicyVersionId",
                schema: "hrm",
                table: "PayrollLineItem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PolicyBranchCode",
                schema: "hrm",
                table: "PayrollLineItem",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvaluationTraceJson",
                schema: "hrm",
                table: "PayrollLineItem",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLineItem_AppliedPolicyVersionId",
                schema: "hrm",
                table: "PayrollLineItem",
                column: "AppliedPolicyVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_PayrollLineItem_PolicyVersion_AppliedPolicyVersionId",
                schema: "hrm",
                table: "PayrollLineItem",
                column: "AppliedPolicyVersionId",
                principalSchema: "hrm",
                principalTable: "PolicyVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey("FK_PayrollLineItem_PolicyVersion_AppliedPolicyVersionId", "hrm", "PayrollLineItem");
            migrationBuilder.DropIndex("IX_PayrollLineItem_AppliedPolicyVersionId", "hrm", "PayrollLineItem");
            migrationBuilder.DropColumn("PayrollEffectJson", "hrm", "PolicyVersion");
            migrationBuilder.DropColumn("Ethnicity", "hrm", "PayrollEmployeeSnapshot");
            migrationBuilder.DropColumn("AppliedPolicyVersionId", "hrm", "PayrollLineItem");
            migrationBuilder.DropColumn("PolicyBranchCode", "hrm", "PayrollLineItem");
            migrationBuilder.DropColumn("EvaluationTraceJson", "hrm", "PayrollLineItem");
        }
    }
}
