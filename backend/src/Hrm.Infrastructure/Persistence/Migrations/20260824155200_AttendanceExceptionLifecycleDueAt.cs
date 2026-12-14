using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceExceptionLifecycleDueAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceException_AttendanceRecordId_ExceptionType",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DueAtUtc",
                schema: "hrm",
                table: "AttendanceException",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "TODATETIMEOFFSET(DATEADD(hour, 24, SYSUTCDATETIME()), '+00:00')");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceException_AttendanceRecordId_ExceptionType",
                schema: "hrm",
                table: "AttendanceException",
                columns: new[] { "AttendanceRecordId", "ExceptionType" },
                unique: true,
                filter: "[ReviewState] IN ('Open','EmployeeSubmitted','Explained','Returned','ManagerConfirmed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceException_AttendanceRecordId_ExceptionType",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.DropColumn(
                name: "DueAtUtc",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceException_AttendanceRecordId_ExceptionType",
                schema: "hrm",
                table: "AttendanceException",
                columns: new[] { "AttendanceRecordId", "ExceptionType" },
                unique: true,
                filter: "[ReviewState] IN ('Open','Explained','ManagerConfirmed')");
        }
    }
}
