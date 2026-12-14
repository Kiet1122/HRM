using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceRecordDefaultsCleanup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DECLARE @constraint sysname;
DECLARE @sql nvarchar(max);
DECLARE defaults_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT d.name
    FROM sys.default_constraints d
    INNER JOIN sys.columns c
        ON c.object_id = d.parent_object_id AND c.column_id = d.parent_column_id
    WHERE d.parent_object_id = OBJECT_ID(N'[hrm].[AttendanceRecord]')
      AND c.name IN (N'AttendancePolicyVersionId', N'CreatedAtUtc', N'DayResult', N'EarlyLeaveMinutes', N'LateMinutes', N'OrganizationAssignmentId', N'ScheduledAttendanceDayId', N'UpdatedAtUtc');
OPEN defaults_cursor;
FETCH NEXT FROM defaults_cursor INTO @constraint;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'ALTER TABLE [hrm].[AttendanceRecord] DROP CONSTRAINT [' + REPLACE(@constraint, N']', N']]') + N']';
    EXEC sp_executesql @sql;
    FETCH NEXT FROM defaults_cursor INTO @constraint;
END;
CLOSE defaults_cursor;
DEALLOCATE defaults_cursor;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
