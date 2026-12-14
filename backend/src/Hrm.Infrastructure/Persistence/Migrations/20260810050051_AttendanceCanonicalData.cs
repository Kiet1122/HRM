using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceCanonicalData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyOrganizationNodeId",
                schema: "hrm",
                table: "AttendancePeriod",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ScheduledAttendanceDay",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ShiftVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AttendancePolicyVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpectedStartAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExpectedEndAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DayType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Result = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduledAttendanceDay", x => x.Id);
                    table.CheckConstraint("CK_ScheduledAttendanceDay_DateRange", "[ExpectedEndAtUtc] IS NULL OR [ExpectedStartAtUtc] IS NULL OR [ExpectedEndAtUtc] > [ExpectedStartAtUtc]");
                    table.ForeignKey(
                        name: "FK_ScheduledAttendanceDay_AttendancePeriod_PeriodId",
                        column: x => x.PeriodId,
                        principalSchema: "hrm",
                        principalTable: "AttendancePeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduledAttendanceDay_EmployeeOrganizationAssignment_OrganizationAssignmentId",
                        column: x => x.OrganizationAssignmentId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeOrganizationAssignment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduledAttendanceDay_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduledAttendanceDay_PolicyVersion_AttendancePolicyVersionId",
                        column: x => x.AttendancePolicyVersionId,
                        principalSchema: "hrm",
                        principalTable: "PolicyVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduledAttendanceDay_WorkShiftVersion_ShiftVersionId",
                        column: x => x.ShiftVersionId,
                        principalSchema: "hrm",
                        principalTable: "WorkShiftVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePeriod_CompanyOrganizationNodeId_StartDate",
                schema: "hrm",
                table: "AttendancePeriod",
                columns: new[] { "CompanyOrganizationNodeId", "StartDate" },
                unique: true,
                filter: "[CompanyOrganizationNodeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledAttendanceDay_AttendancePolicyVersionId",
                schema: "hrm",
                table: "ScheduledAttendanceDay",
                column: "AttendancePolicyVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledAttendanceDay_EmployeeId_BusinessDate",
                schema: "hrm",
                table: "ScheduledAttendanceDay",
                columns: new[] { "EmployeeId", "BusinessDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledAttendanceDay_OrganizationAssignmentId",
                schema: "hrm",
                table: "ScheduledAttendanceDay",
                column: "OrganizationAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledAttendanceDay_PeriodId_EmployeeId_BusinessDate",
                schema: "hrm",
                table: "ScheduledAttendanceDay",
                columns: new[] { "PeriodId", "EmployeeId", "BusinessDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduledAttendanceDay_ShiftVersionId",
                schema: "hrm",
                table: "ScheduledAttendanceDay",
                column: "ShiftVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendancePeriod_OrganizationNode_CompanyOrganizationNodeId",
                schema: "hrm",
                table: "AttendancePeriod",
                column: "CompanyOrganizationNodeId",
                principalSchema: "hrm",
                principalTable: "OrganizationNode",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendancePeriod_OrganizationNode_CompanyOrganizationNodeId",
                schema: "hrm",
                table: "AttendancePeriod");

            migrationBuilder.DropTable(
                name: "ScheduledAttendanceDay",
                schema: "hrm");

            migrationBuilder.DropIndex(
                name: "IX_AttendancePeriod_CompanyOrganizationNodeId_StartDate",
                schema: "hrm",
                table: "AttendancePeriod");

            migrationBuilder.DropColumn(
                name: "CompanyOrganizationNodeId",
                schema: "hrm",
                table: "AttendancePeriod");
        }
    }
}
