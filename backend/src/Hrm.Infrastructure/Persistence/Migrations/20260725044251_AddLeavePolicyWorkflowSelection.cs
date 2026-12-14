using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLeavePolicyWorkflowSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LeavePolicyVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScopeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    MaximumQuantityPerRequest = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeavePolicyVersion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveWorkflowVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScopeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RouteCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveWorkflowVersion", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LeavePolicyVersion_ScopeVersionId_LeaveType_EffectiveFrom_IsActive",
                schema: "hrm",
                table: "LeavePolicyVersion",
                columns: new[] { "ScopeVersionId", "LeaveType", "EffectiveFrom", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveWorkflowVersion_ScopeVersionId_EffectiveFrom_IsActive",
                schema: "hrm",
                table: "LeaveWorkflowVersion",
                columns: new[] { "ScopeVersionId", "EffectiveFrom", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LeavePolicyVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "LeaveWorkflowVersion",
                schema: "hrm");
        }
    }
}
