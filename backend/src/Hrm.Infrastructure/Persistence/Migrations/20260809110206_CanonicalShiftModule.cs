using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CanonicalShiftModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkShift",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkShift", x => x.Id);
                    table.CheckConstraint("CK_WorkShift_Status", "[Status] IN ('Active','Inactive')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkShift_Code",
                schema: "hrm",
                table: "WorkShift",
                column: "Code",
                unique: true);

            migrationBuilder.CreateTable(
                name: "BlockShiftSchedule",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlockShiftSchedule", x => x.Id);
                    table.CheckConstraint("CK_BlockShiftSchedule_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.CheckConstraint("CK_BlockShiftSchedule_Status", "[Status] IN ('Active','Inactive')");
                    table.ForeignKey(
                        name: "FK_BlockShiftSchedule_OrganizationNode_OrganizationNodeId",
                        column: x => x.OrganizationNodeId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkShiftVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkShiftId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    StartLocalTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndLocalTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndDayOffset = table.Column<byte>(type: "tinyint", nullable: false),
                    BreakStartLocalTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    BreakStartDayOffset = table.Column<byte>(type: "tinyint", nullable: true),
                    BreakEndLocalTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    BreakEndDayOffset = table.Column<byte>(type: "tinyint", nullable: true),
                    StandardHours = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkShiftVersion", x => x.Id);
                    table.CheckConstraint("CK_WorkShiftVersion_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.CheckConstraint("CK_WorkShiftVersion_DayOffset", "[EndDayOffset] IN (0,1) AND ([BreakStartDayOffset] IS NULL OR [BreakStartDayOffset] IN (0,1)) AND ([BreakEndDayOffset] IS NULL OR [BreakEndDayOffset] IN (0,1))");
                    table.CheckConstraint("CK_WorkShiftVersion_Duration", "[StandardHours] > 0 AND [StandardHours] <= 16");
                    table.ForeignKey(
                        name: "FK_WorkShiftVersion_WorkShift_WorkShiftId",
                        column: x => x.WorkShiftId,
                        principalSchema: "hrm",
                        principalTable: "WorkShift",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BlockShiftScheduleDay",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockShiftScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    DayType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ShiftVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlockShiftScheduleDay", x => x.Id);
                    table.CheckConstraint("CK_BlockShiftScheduleDay_DayOfWeek", "[DayOfWeek] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_BlockShiftScheduleDay_Type", "([DayType] = 'WorkDay' AND [ShiftVersionId] IS NOT NULL) OR ([DayType] = 'DayOff' AND [ShiftVersionId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_BlockShiftScheduleDay_BlockShiftSchedule_BlockShiftScheduleId",
                        column: x => x.BlockShiftScheduleId,
                        principalSchema: "hrm",
                        principalTable: "BlockShiftSchedule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BlockShiftScheduleDay_WorkShiftVersion_ShiftVersionId",
                        column: x => x.ShiftVersionId,
                        principalSchema: "hrm",
                        principalTable: "WorkShiftVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BlockShiftSchedule_OrganizationNodeId_EffectiveFrom",
                schema: "hrm",
                table: "BlockShiftSchedule",
                columns: new[] { "OrganizationNodeId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BlockShiftScheduleDay_BlockShiftScheduleId_DayOfWeek",
                schema: "hrm",
                table: "BlockShiftScheduleDay",
                columns: new[] { "BlockShiftScheduleId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BlockShiftScheduleDay_ShiftVersionId",
                schema: "hrm",
                table: "BlockShiftScheduleDay",
                column: "ShiftVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkShiftVersion_WorkShiftId_EffectiveFrom",
                schema: "hrm",
                table: "WorkShiftVersion",
                columns: new[] { "WorkShiftId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkShiftVersion_WorkShiftId_VersionNumber",
                schema: "hrm",
                table: "WorkShiftVersion",
                columns: new[] { "WorkShiftId", "VersionNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BlockShiftScheduleDay",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "BlockShiftSchedule",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkShiftVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkShift",
                schema: "hrm");
        }
    }
}
