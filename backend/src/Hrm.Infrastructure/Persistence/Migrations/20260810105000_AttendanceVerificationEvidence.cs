using Microsoft.EntityFrameworkCore.Migrations;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260810105000_AttendanceVerificationEvidence")]
public partial class AttendanceVerificationEvidence : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "WifiVerifiedAtUtc",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "GpsAccuracyMeters",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "decimal(9,2)",
            precision: 9,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "GpsVerifiedAtUtc",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "QrVerifiedAtUtc",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "FaceMatchScore",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "decimal(6,5)",
            precision: 6,
            scale: 5,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "FaceLivenessScore",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "decimal(6,5)",
            precision: 6,
            scale: 5,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "FaceDecisionThreshold",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "decimal(6,5)",
            precision: 6,
            scale: 5,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FaceProviderVersion",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "FaceVerifiedAtUtc",
            schema: "hrm",
            table: "AttendanceVerificationSession",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_AttendancePunch_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            column: "VerificationSessionId");

        migrationBuilder.AddForeignKey(
            name: "FK_AttendancePunch_AttendanceVerificationSession_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            column: "VerificationSessionId",
            principalSchema: "hrm",
            principalTable: "AttendanceVerificationSession",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AttendancePunch_AttendanceVerificationSession_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch");

        migrationBuilder.DropIndex(
            name: "IX_AttendancePunch_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch");

        migrationBuilder.DropColumn(name: "VerificationSessionId", schema: "hrm", table: "AttendancePunch");
        migrationBuilder.DropColumn(name: "WifiVerifiedAtUtc", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "GpsAccuracyMeters", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "GpsVerifiedAtUtc", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "QrVerifiedAtUtc", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "FaceMatchScore", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "FaceLivenessScore", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "FaceDecisionThreshold", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "FaceProviderVersion", schema: "hrm", table: "AttendanceVerificationSession");
        migrationBuilder.DropColumn(name: "FaceVerifiedAtUtc", schema: "hrm", table: "AttendanceVerificationSession");
    }
}
