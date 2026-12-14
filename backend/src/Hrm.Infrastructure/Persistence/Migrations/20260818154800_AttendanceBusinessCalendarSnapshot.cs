using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceBusinessCalendarSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AppliedBusinessCalendarVersionId",
                schema: "hrm",
                table: "AttendancePeriod",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePeriod_AppliedBusinessCalendarVersionId",
                schema: "hrm",
                table: "AttendancePeriod",
                column: "AppliedBusinessCalendarVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendancePeriod_BusinessCalendarVersion_AppliedBusinessCalendarVersionId",
                schema: "hrm",
                table: "AttendancePeriod",
                column: "AppliedBusinessCalendarVersionId",
                principalSchema: "hrm",
                principalTable: "BusinessCalendarVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendancePeriod_BusinessCalendarVersion_AppliedBusinessCalendarVersionId",
                schema: "hrm",
                table: "AttendancePeriod");

            migrationBuilder.DropIndex(
                name: "IX_AttendancePeriod_AppliedBusinessCalendarVersionId",
                schema: "hrm",
                table: "AttendancePeriod");

            migrationBuilder.DropColumn(
                name: "AppliedBusinessCalendarVersionId",
                schema: "hrm",
                table: "AttendancePeriod");
        }
    }
}
