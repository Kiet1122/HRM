using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260812120000_RequireAttendanceVerificationForPunch")]
public partial class RequireAttendanceVerificationForPunch : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AttendancePunch_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch");

        migrationBuilder.AlterColumn<Guid>(
            name: "VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            type: "uniqueidentifier",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_AttendancePunch_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            column: "VerificationSessionId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AttendancePunch_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch");

        migrationBuilder.AlterColumn<Guid>(
            name: "VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            type: "uniqueidentifier",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier");

        migrationBuilder.CreateIndex(
            name: "IX_AttendancePunch_VerificationSessionId",
            schema: "hrm",
            table: "AttendancePunch",
            column: "VerificationSessionId");
    }
}
