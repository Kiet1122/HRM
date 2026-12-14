using Microsoft.EntityFrameworkCore.Migrations;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260815042000_OvertimeApprovalContractIntegrity")]
public partial class OvertimeApprovalContractIntegrity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddCheckConstraint(
            name: "CK_OvertimeRequest_Status",
            schema: "hrm",
            table: "OvertimeRequest",
            sql: "[Status] IN ('Submitted','InformationRequired','Approved','Rejected')");

        migrationBuilder.AddForeignKey(
            name: "FK_OvertimeRequest_EmployeeRecord_RequesterId",
            schema: "hrm",
            table: "OvertimeRequest",
            column: "RequesterId",
            principalSchema: "hrm",
            principalTable: "EmployeeRecord",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_OvertimeRequest_EmployeeRecord_RequesterId",
            schema: "hrm",
            table: "OvertimeRequest");
        migrationBuilder.DropCheckConstraint(
            name: "CK_OvertimeRequest_Status",
            schema: "hrm",
            table: "OvertimeRequest");
    }
}
