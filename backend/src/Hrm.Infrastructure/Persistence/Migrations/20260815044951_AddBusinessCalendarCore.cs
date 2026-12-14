using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessCalendarCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BusinessCalendar",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessCalendar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BusinessCalendarVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessCalendarId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<short>(type: "smallint", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    PreviousVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DefaultWorkingWeekJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PublishedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessCalendarVersion", x => x.Id);
                    table.CheckConstraint("CK_BusinessCalendarVersion_Year", "[Year] BETWEEN 2000 AND 2100");
                    table.ForeignKey(
                        name: "FK_BusinessCalendarVersion_BusinessCalendarVersion_PreviousVersionId",
                        column: x => x.PreviousVersionId,
                        principalSchema: "hrm",
                        principalTable: "BusinessCalendarVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BusinessCalendarVersion_BusinessCalendar_BusinessCalendarId",
                        column: x => x.BusinessCalendarId,
                        principalSchema: "hrm",
                        principalTable: "BusinessCalendar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CalendarDayOverride",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CalendarVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DayType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsPaidDayOff = table.Column<bool>(type: "bit", nullable: false),
                    MakeupForDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsRemoved = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalendarDayOverride", x => x.Id);
                    table.CheckConstraint("CK_CalendarDayOverride_Makeup", "[DayType] <> 'MakeupWorkingDay' OR [MakeupForDate] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_CalendarDayOverride_BusinessCalendarVersion_CalendarVersionId",
                        column: x => x.CalendarVersionId,
                        principalSchema: "hrm",
                        principalTable: "BusinessCalendarVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessCalendar_Code",
                schema: "hrm",
                table: "BusinessCalendar",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessCalendarVersion_BusinessCalendarId_Year_Status",
                schema: "hrm",
                table: "BusinessCalendarVersion",
                columns: new[] { "BusinessCalendarId", "Year", "Status" },
                unique: true,
                filter: "[Status] = 'Published'");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessCalendarVersion_BusinessCalendarId_Year_VersionNumber",
                schema: "hrm",
                table: "BusinessCalendarVersion",
                columns: new[] { "BusinessCalendarId", "Year", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessCalendarVersion_PreviousVersionId",
                schema: "hrm",
                table: "BusinessCalendarVersion",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_CalendarDayOverride_CalendarVersionId_BusinessDate",
                schema: "hrm",
                table: "CalendarDayOverride",
                columns: new[] { "CalendarVersionId", "BusinessDate" },
                unique: true,
                filter: "[IsRemoved] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CalendarDayOverride",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "BusinessCalendarVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "BusinessCalendar",
                schema: "hrm");
        }
    }
}
