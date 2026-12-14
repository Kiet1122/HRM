using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceRecordIntegrityV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AttendancePolicyVersionId",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "DayResult",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "EarlyLeaveMinutes",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LateMinutes",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationAssignmentId",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ScheduledAttendanceDayId",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ShiftVersionId",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "AttendanceRecord",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.Sql(@"
DECLARE @policyId uniqueidentifier = (
    SELECT TOP (1) Id
    FROM hrm.PolicyVersion
    WHERE TemplateCode LIKE 'ATT-%'
      AND LifecycleStatus IN ('Active', 'Published', 'Approved')
    ORDER BY EffectiveFrom DESC, VersionNumber DESC);
DECLARE @shiftId uniqueidentifier = (
    SELECT TOP (1) Id
    FROM hrm.WorkShiftVersion
    WHERE Status = 'Active'
    ORDER BY EffectiveFrom DESC, VersionNumber DESC);

IF EXISTS (SELECT 1 FROM hrm.AttendanceRecord)
BEGIN
    IF @policyId IS NULL
        THROW 51001, 'Cannot backfill AttendanceRecord: no active attendance policy version exists.', 1;
    IF @shiftId IS NULL
        THROW 51002, 'Cannot backfill AttendanceRecord: no active work shift version exists.', 1;

    UPDATE ar
    SET ar.OrganizationAssignmentId = oa.Id,
        ar.AttendancePolicyVersionId = @policyId,
        ar.ShiftVersionId = @shiftId,
        ar.DayResult = CASE WHEN ar.State = 'CheckedOut' THEN 'Present' WHEN ar.State = 'Adjusted' THEN 'Adjusted' ELSE 'Pending' END,
        ar.CreatedAtUtc = SYSUTCDATETIME(),
        ar.UpdatedAtUtc = SYSUTCDATETIME()
    FROM hrm.AttendanceRecord ar
    OUTER APPLY (
        SELECT TOP (1) assignment.Id
        FROM hrm.EmployeeOrganizationAssignment assignment
        WHERE assignment.EmployeeId = ar.EmployeeId
          AND assignment.EffectiveFrom <= ar.BusinessDate
          AND (assignment.EffectiveTo IS NULL OR assignment.EffectiveTo >= ar.BusinessDate)
        ORDER BY assignment.EffectiveFrom DESC, assignment.Id
    ) oa
    WHERE ar.OrganizationAssignmentId = '00000000-0000-0000-0000-000000000000';

    IF EXISTS (SELECT 1 FROM hrm.AttendanceRecord WHERE OrganizationAssignmentId = '00000000-0000-0000-0000-000000000000')
        THROW 51003, 'Cannot backfill AttendanceRecord: an employee has no historical organization assignment.', 1;

    INSERT INTO hrm.ScheduledAttendanceDay
        (Id, PeriodId, EmployeeId, BusinessDate, ShiftVersionId, AttendancePolicyVersionId,
         OrganizationAssignmentId, ExpectedStartAtUtc, ExpectedEndAtUtc, DayType, Result, Version)
    SELECT NEWID(), ar.PeriodId, ar.EmployeeId, ar.BusinessDate, ar.ShiftVersionId,
           ar.AttendancePolicyVersionId, ar.OrganizationAssignmentId, NULL, NULL,
           'WorkDay', CASE WHEN ar.DayResult = 'Present' THEN 'Present' ELSE 'Pending' END, 1
    FROM hrm.AttendanceRecord ar
    WHERE ar.ScheduledAttendanceDayId = '00000000-0000-0000-0000-000000000000';

    UPDATE ar
    SET ar.ScheduledAttendanceDayId = dayRow.Id
    FROM hrm.AttendanceRecord ar
    INNER JOIN hrm.ScheduledAttendanceDay dayRow
        ON dayRow.PeriodId = ar.PeriodId
       AND dayRow.EmployeeId = ar.EmployeeId
       AND dayRow.BusinessDate = ar.BusinessDate
    WHERE ar.ScheduledAttendanceDayId = '00000000-0000-0000-0000-000000000000';
END;
");

            migrationBuilder.Sql(@"
DECLARE @column sysname;
DECLARE @constraint sysname;
DECLARE @sql nvarchar(max);
DECLARE defaults_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT c.name, d.name
    FROM sys.default_constraints d
    INNER JOIN sys.columns c
        ON c.object_id = d.parent_object_id AND c.column_id = d.parent_column_id
    WHERE d.parent_object_id = OBJECT_ID(N'[hrm].[AttendanceRecord]')
      AND c.name IN (N'AttendancePolicyVersionId', N'CreatedAtUtc', N'DayResult', N'EarlyLeaveMinutes', N'LateMinutes', N'OrganizationAssignmentId', N'ScheduledAttendanceDayId', N'UpdatedAtUtc');
OPEN defaults_cursor;
FETCH NEXT FROM defaults_cursor INTO @column, @constraint;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'ALTER TABLE [hrm].[AttendanceRecord] DROP CONSTRAINT [' + REPLACE(@constraint, N']', N']]') + N']';
    EXEC sp_executesql @sql;
    FETCH NEXT FROM defaults_cursor INTO @column, @constraint;
END;
CLOSE defaults_cursor;
DEALLOCATE defaults_cursor;
");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_AttendancePolicyVersionId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "AttendancePolicyVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_OrganizationAssignmentId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "OrganizationAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_PeriodId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "PeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_ScheduledAttendanceDayId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "ScheduledAttendanceDayId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_ShiftVersionId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "ShiftVersionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AttendanceRecord_Chronology",
                schema: "hrm",
                table: "AttendanceRecord",
                sql: "[CheckOutAtUtc] IS NULL OR [CheckInAtUtc] IS NULL OR [CheckOutAtUtc] > [CheckInAtUtc]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AttendanceRecord_Minutes",
                schema: "hrm",
                table: "AttendanceRecord",
                sql: "[LateMinutes] >= 0 AND [EarlyLeaveMinutes] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceException_AttendanceRecordId_ExceptionType",
                schema: "hrm",
                table: "AttendanceException",
                columns: new[] { "AttendanceRecordId", "ExceptionType" },
                unique: true,
                filter: "[ReviewState] IN ('Open','Explained','ManagerConfirmed')");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAdjustment_AttendanceRecordId",
                schema: "hrm",
                table: "AttendanceAdjustment",
                column: "AttendanceRecordId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceAdjustment_AttendanceRecord_AttendanceRecordId",
                schema: "hrm",
                table: "AttendanceAdjustment",
                column: "AttendanceRecordId",
                principalSchema: "hrm",
                principalTable: "AttendanceRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceException_AttendanceRecord_AttendanceRecordId",
                schema: "hrm",
                table: "AttendanceException",
                column: "AttendanceRecordId",
                principalSchema: "hrm",
                principalTable: "AttendanceRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceExceptionDecision_AttendanceException_AttendanceExceptionId",
                schema: "hrm",
                table: "AttendanceExceptionDecision",
                column: "AttendanceExceptionId",
                principalSchema: "hrm",
                principalTable: "AttendanceException",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendancePunch_AttendanceRecord_AttendanceRecordId",
                schema: "hrm",
                table: "AttendancePunch",
                column: "AttendanceRecordId",
                principalSchema: "hrm",
                principalTable: "AttendanceRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendancePunch_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "AttendancePunch",
                column: "EmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecord_AttendancePeriod_PeriodId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "PeriodId",
                principalSchema: "hrm",
                principalTable: "AttendancePeriod",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecord_EmployeeOrganizationAssignment_OrganizationAssignmentId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "OrganizationAssignmentId",
                principalSchema: "hrm",
                principalTable: "EmployeeOrganizationAssignment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecord_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "EmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecord_PolicyVersion_AttendancePolicyVersionId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "AttendancePolicyVersionId",
                principalSchema: "hrm",
                principalTable: "PolicyVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecord_ScheduledAttendanceDay_ScheduledAttendanceDayId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "ScheduledAttendanceDayId",
                principalSchema: "hrm",
                principalTable: "ScheduledAttendanceDay",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecord_WorkShiftVersion_ShiftVersionId",
                schema: "hrm",
                table: "AttendanceRecord",
                column: "ShiftVersionId",
                principalSchema: "hrm",
                principalTable: "WorkShiftVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceAdjustment_AttendanceRecord_AttendanceRecordId",
                schema: "hrm",
                table: "AttendanceAdjustment");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceException_AttendanceRecord_AttendanceRecordId",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceExceptionDecision_AttendanceException_AttendanceExceptionId",
                schema: "hrm",
                table: "AttendanceExceptionDecision");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendancePunch_AttendanceRecord_AttendanceRecordId",
                schema: "hrm",
                table: "AttendancePunch");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendancePunch_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "AttendancePunch");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecord_AttendancePeriod_PeriodId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecord_EmployeeOrganizationAssignment_OrganizationAssignmentId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecord_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecord_PolicyVersion_AttendancePolicyVersionId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecord_ScheduledAttendanceDay_ScheduledAttendanceDayId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecord_WorkShiftVersion_ShiftVersionId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecord_AttendancePolicyVersionId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecord_OrganizationAssignmentId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecord_PeriodId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecord_ScheduledAttendanceDayId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecord_ShiftVersionId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AttendanceRecord_Chronology",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AttendanceRecord_Minutes",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceException_AttendanceRecordId_ExceptionType",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceAdjustment_AttendanceRecordId",
                schema: "hrm",
                table: "AttendanceAdjustment");

            migrationBuilder.DropColumn(
                name: "AttendancePolicyVersionId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "DayResult",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "EarlyLeaveMinutes",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "LateMinutes",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "OrganizationAssignmentId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "ScheduledAttendanceDayId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "ShiftVersionId",
                schema: "hrm",
                table: "AttendanceRecord");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "AttendanceRecord");
        }
    }
}
