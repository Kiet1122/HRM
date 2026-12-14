using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReportingCatalogCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MetricDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DefinitionVersion = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SourceOwner = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Grain = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Sensitivity = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    MinimumCohort = table.Column<int>(type: "int", nullable: false),
                    CalculationSpec = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetricDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReportDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DefinitionVersion = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SourceOwner = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ColumnsJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FiltersJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RequiredPermission = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Sensitivity = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ExportLimit = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportDefinition", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MetricDefinition_Code_DefinitionVersion",
                schema: "hrm",
                table: "MetricDefinition",
                columns: new[] { "Code", "DefinitionVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReportDefinition_Code_DefinitionVersion",
                schema: "hrm",
                table: "ReportDefinition",
                columns: new[] { "Code", "DefinitionVersion" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO [hrm].[MetricDefinition]
                    ([Id],[Code],[DefinitionVersion],[Name],[SourceOwner],[Grain],[Unit],[Sensitivity],[MinimumCohort],[CalculationSpec],[Status],[Checksum],[Version])
                VALUES
                    (NEWID(),N'ActiveHeadcount',1,N'Nhân sự đang hoạt động',N'Employee',N'Current',N'people',N'Normal',0,N'COUNT employee WHERE EmploymentStatus=Active',N'Published',N'v1-active-headcount',1),
                    (NEWID(),N'AttendancePresenceRate',1,N'Tỷ lệ hiện diện',N'Attendance',N'Month',N'percent',N'Normal',0,N'Present scheduled days / WorkDay scheduled days * 100',N'Published',N'v1-attendance-presence',1),
                    (NEWID(),N'OpenAttendanceExceptions',1,N'Ngoại lệ chấm công đang mở',N'Attendance',N'Current',N'items',N'Normal',0,N'COUNT exception WHERE state != Resolved',N'Published',N'v1-open-attendance-exceptions',1),
                    (NEWID(),N'PendingLeaveRequests',1,N'Đơn nghỉ phép đang chờ',N'Leave',N'Current',N'items',N'Normal',0,N'COUNT pending leave requests',N'Published',N'v1-pending-leave',1),
                    (NEWID(),N'ApprovedOvertimeHours',1,N'Giờ tăng ca đã duyệt',N'Overtime',N'Month',N'hours',N'Sensitive',5,N'SUM approved overtime hours',N'Published',N'v1-approved-overtime',1),
                    (NEWID(),N'PayrollNetCost',1,N'Tổng chi phí thực lĩnh',N'Payroll',N'FinalizedPeriod',N'VND',N'Restricted',5,N'SUM net amount of finalized payroll period',N'Published',N'v1-payroll-net',1),
                    (NEWID(),N'ActiveAccounts',1,N'Tài khoản đang hoạt động',N'IAM',N'Current',N'accounts',N'Technical',0,N'COUNT active and unlocked identities',N'Published',N'v1-active-accounts',1),
                    (NEWID(),N'LockedAccounts',1,N'Tài khoản đang khóa',N'IAM',N'Current',N'accounts',N'Technical',0,N'COUNT locked identities',N'Published',N'v1-locked-accounts',1),
                    (NEWID(),N'PendingNotificationOutbox',1,N'Thông báo chờ gửi',N'Notification',N'Current',N'items',N'Technical',0,N'COUNT pending or failed outbox',N'Published',N'v1-pending-notification',1),
                    (NEWID(),N'OpenWorkflowBlockers',1,N'Workflow đang bị chặn',N'Workflow',N'Current',N'items',N'Technical',0,N'COUNT open workflow blockers',N'Published',N'v1-workflow-blockers',1);

                INSERT INTO [hrm].[ReportDefinition]
                    ([Id],[Code],[DefinitionVersion],[Name],[SourceOwner],[ColumnsJson],[FiltersJson],[RequiredPermission],[Sensitivity],[ExportLimit],[Status],[Checksum],[Version])
                VALUES
                    (NEWID(),N'EMPLOYEE_LIST',1,N'Danh sách nhân viên',N'Employee',N'["employeeNumber","displayName","workEmail","employmentStartDate","employmentStatus"]',N'{"dateRange":false}',N'report.employee_view',N'Personal',5000,N'Published',N'v1-employee-list',1),
                    (NEWID(),N'ATTENDANCE_MONTH',1,N'Báo cáo chấm công',N'Attendance',N'["employeeNumber","displayName","businessDate","dayResult","lateMinutes","earlyLeaveMinutes"]',N'{"dateRange":true,"maxDays":366}',N'report.attendance_view',N'Personal',20000,N'Published',N'v1-attendance-month',1),
                    (NEWID(),N'LEAVE_REQUESTS',1,N'Báo cáo nghỉ phép',N'Leave',N'["employeeNumber","displayName","startDate","endDate","status"]',N'{"dateRange":true,"maxDays":366}',N'report.leave_view',N'Personal',10000,N'Published',N'v1-leave',1),
                    (NEWID(),N'OVERTIME_REQUESTS',1,N'Báo cáo tăng ca',N'Overtime',N'["employeeNumber","displayName","date","hours","status"]',N'{"dateRange":true,"maxDays":366}',N'report.overtime_view',N'Personal',10000,N'Published',N'v1-overtime',1),
                    (NEWID(),N'PAYROLL_SUMMARY',1,N'Tổng hợp tính lương',N'Payroll',N'["year","month","revision","status"]',N'{"finalizedOnly":true}',N'report.payroll_summary',N'Restricted',1000,N'Published',N'v1-payroll-summary',1),
                    (NEWID(),N'PAYROLL_DETAIL',1,N'Chi tiết tính lương',N'Payroll',N'["employeeNumber","displayName","year","month","netAmount"]',N'{"finalizedOnly":true}',N'report.payroll_detail',N'Restricted',10000,N'Published',N'v1-payroll-detail',1);

                INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
                SELECT NEWID(), source.Code, N'Active', N'CAP-REP-004', N'locked-v1'
                FROM (VALUES
                    (N'dashboard.view_self'),(N'dashboard.view_scope'),(N'dashboard.view_company'),(N'dashboard.view_technical'),
                    (N'report.run'),(N'report.employee_view'),(N'report.employee_export'),
                    (N'report.attendance_view'),(N'report.attendance_export'),(N'report.leave_view'),(N'report.leave_export'),
                    (N'report.overtime_view'),(N'report.overtime_export'),(N'report.payroll_summary'),
                    (N'report.payroll_detail'),(N'report.payroll_export'),(N'report.audit_view')
                ) source(Code)
                WHERE NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] target WHERE target.[CanonicalCode]=source.Code);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MetricDefinition",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "ReportDefinition",
                schema: "hrm");
        }
    }
}
