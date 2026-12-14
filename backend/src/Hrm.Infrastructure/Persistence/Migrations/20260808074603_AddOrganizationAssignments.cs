using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeOrganizationAssignment",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeOrganizationAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeOrganizationAssignment_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeOrganizationAssignment_OrganizationNode_OrganizationNodeId",
                        column: x => x.OrganizationNodeId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationLeaderAssignment",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaderRole = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationLeaderAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationLeaderAssignment_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrganizationLeaderAssignment_OrganizationNode_OrganizationNodeId",
                        column: x => x.OrganizationNodeId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeOrganizationAssignment_EmployeeId_EffectiveFrom",
                schema: "hrm",
                table: "EmployeeOrganizationAssignment",
                columns: new[] { "EmployeeId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeOrganizationAssignment_OrganizationNodeId",
                schema: "hrm",
                table: "EmployeeOrganizationAssignment",
                column: "OrganizationNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationLeaderAssignment_EmployeeId",
                schema: "hrm",
                table: "OrganizationLeaderAssignment",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationLeaderAssignment_OrganizationNodeId_LeaderRole_EffectiveFrom",
                schema: "hrm",
                table: "OrganizationLeaderAssignment",
                columns: new[] { "OrganizationNodeId", "LeaderRole", "EffectiveFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeOrganizationAssignment",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "OrganizationLeaderAssignment",
                schema: "hrm");
        }
    }
}
