using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BindSourceRequestsToWorkflowEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AppliedWorkflowVersionId",
                schema: "hrm",
                table: "OvertimeRequest",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "AppliedWorkflowVersionId",
                schema: "hrm",
                table: "AttendanceException",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.Sql(
                """
                DECLARE @now datetimeoffset = SYSDATETIMEOFFSET();
                DECLARE @legacyLeaveDefinition uniqueidentifier = 'c0100000-0000-0000-0000-000000000001';
                DECLARE @legacyAttendanceDefinition uniqueidentifier = 'c0100000-0000-0000-0000-000000000002';
                DECLARE @legacyOvertimeDefinition uniqueidentifier = 'c0100000-0000-0000-0000-000000000003';
                DECLARE @legacyAttendanceVersion uniqueidentifier = 'c0200000-0000-0000-0000-000000000002';
                DECLARE @legacyOvertimeVersion uniqueidentifier = 'c0200000-0000-0000-0000-000000000003';

                IF EXISTS (SELECT 1 FROM [hrm].[LeaveWorkflowVersion])
                   AND NOT EXISTS (SELECT 1 FROM [hrm].[WorkflowDefinition] WHERE [Id] = @legacyLeaveDefinition)
                INSERT INTO [hrm].[WorkflowDefinition]
                    ([Id],[Code],[Name],[SourceType],[Description],[ScopeType],[CurrentVersionId],
                     [CreatedAtUtc],[CreatedBy],[UpdatedAtUtc],[UpdatedBy],[Version])
                VALUES
                    (@legacyLeaveDefinition,'WF-LEGACY-LEAVE','Quy trình nghỉ phép lịch sử','Leave',
                     N'Bản tương thích chỉ dùng để bảo toàn snapshot yêu cầu cũ.','Company',NULL,
                     @now,'schema-migration',@now,'schema-migration',0);

                ;WITH legacy AS
                (
                    SELECT [Id],[EffectiveFrom],[EffectiveTo],[IsActive],
                           ROW_NUMBER() OVER (ORDER BY [EffectiveFrom],[Id]) AS [VersionNumber]
                    FROM [hrm].[LeaveWorkflowVersion]
                )
                INSERT INTO [hrm].[WorkflowVersion]
                    ([Id],[WorkflowDefinitionId],[VersionNumber],[EffectiveFrom],[EffectiveTo],
                     [LifecycleStatus],[RouteTemplateCode],[ManagerSlaMinutes],[HrSlaMinutes],
                     [ReminderBeforeMinutes],[AllowRequestInformation],[ChangeReason],[Checksum],
                     [PreviousVersionId],[CreatedAtUtc],[CreatedBy],[UpdatedAtUtc],[UpdatedBy],[Version])
                SELECT legacy.[Id],@legacyLeaveDefinition,legacy.[VersionNumber],legacy.[EffectiveFrom],
                       legacy.[EffectiveTo],'Inactive','LEAVE_MANAGER_HR',480,480,60,1,
                       N'Chuyển đổi snapshot workflow nghỉ phép lịch sử',NULL,NULL,
                       @now,'schema-migration',@now,'schema-migration',0
                FROM legacy
                WHERE NOT EXISTS
                    (SELECT 1 FROM [hrm].[WorkflowVersion] target WHERE target.[Id] = legacy.[Id]);

                INSERT INTO [hrm].[WorkflowStepDefinition]
                    ([Id],[WorkflowVersionId],[StepCode],[Sequence],[ActorResolverType],
                     [AllowedActions],[SlaMinutes],[EscalationTarget])
                SELECT NEWID(), version.[Id],'MANAGER_REVIEW',1,'DirectManager',
                       'Approve,Reject,RequestInformation',480,'DirectorAggregate'
                FROM [hrm].[WorkflowVersion] version
                WHERE version.[WorkflowDefinitionId] = @legacyLeaveDefinition
                  AND NOT EXISTS
                    (SELECT 1 FROM [hrm].[WorkflowStepDefinition] step
                     WHERE step.[WorkflowVersionId] = version.[Id] AND step.[StepCode] = 'MANAGER_REVIEW');

                INSERT INTO [hrm].[WorkflowStepDefinition]
                    ([Id],[WorkflowVersionId],[StepCode],[Sequence],[ActorResolverType],
                     [AllowedActions],[SlaMinutes],[EscalationTarget])
                SELECT NEWID(), version.[Id],'HR_FINAL_REVIEW',2,'HRRole',
                       'Approve,Reject,RequestInformation',480,'DirectorAggregate'
                FROM [hrm].[WorkflowVersion] version
                WHERE version.[WorkflowDefinitionId] = @legacyLeaveDefinition
                  AND NOT EXISTS
                    (SELECT 1 FROM [hrm].[WorkflowStepDefinition] step
                     WHERE step.[WorkflowVersionId] = version.[Id] AND step.[StepCode] = 'HR_FINAL_REVIEW');

                IF EXISTS (SELECT 1 FROM [hrm].[AttendanceException])
                   AND NOT EXISTS (SELECT 1 FROM [hrm].[WorkflowDefinition] WHERE [Id] = @legacyAttendanceDefinition)
                BEGIN
                    INSERT INTO [hrm].[WorkflowDefinition]
                        ([Id],[Code],[Name],[SourceType],[Description],[ScopeType],[CurrentVersionId],
                         [CreatedAtUtc],[CreatedBy],[UpdatedAtUtc],[UpdatedBy],[Version])
                    VALUES
                        (@legacyAttendanceDefinition,'WF-LEGACY-ATTENDANCE',N'Quy trình ngoại lệ chấm công lịch sử',
                         'AttendanceAdjustment',N'Bản tương thích chỉ dùng cho dữ liệu cũ.','Company',NULL,
                         @now,'schema-migration',@now,'schema-migration',0);
                    INSERT INTO [hrm].[WorkflowVersion]
                        ([Id],[WorkflowDefinitionId],[VersionNumber],[EffectiveFrom],[EffectiveTo],
                         [LifecycleStatus],[RouteTemplateCode],[ManagerSlaMinutes],[HrSlaMinutes],
                         [ReminderBeforeMinutes],[AllowRequestInformation],[ChangeReason],[Checksum],
                         [PreviousVersionId],[CreatedAtUtc],[CreatedBy],[UpdatedAtUtc],[UpdatedBy],[Version])
                    VALUES
                        (@legacyAttendanceVersion,@legacyAttendanceDefinition,1,'1900-01-01',NULL,
                         'Inactive','ATTENDANCE_MANAGER_HR',240,480,60,1,
                         N'Chuyển đổi ngoại lệ chấm công lịch sử',NULL,NULL,
                         @now,'schema-migration',@now,'schema-migration',0);
                    INSERT INTO [hrm].[WorkflowStepDefinition]
                        ([Id],[WorkflowVersionId],[StepCode],[Sequence],[ActorResolverType],
                         [AllowedActions],[SlaMinutes],[EscalationTarget])
                    VALUES
                        (NEWID(),@legacyAttendanceVersion,'MANAGER_REVIEW',1,'DirectManager',
                         'Approve,Reject,RequestInformation',240,'DirectorAggregate'),
                        (NEWID(),@legacyAttendanceVersion,'HR_FINAL_REVIEW',2,'HRRole',
                         'Approve,Reject,RequestInformation',480,'DirectorAggregate');
                END;

                IF EXISTS (SELECT 1 FROM [hrm].[OvertimeRequest])
                   AND NOT EXISTS (SELECT 1 FROM [hrm].[WorkflowDefinition] WHERE [Id] = @legacyOvertimeDefinition)
                BEGIN
                    INSERT INTO [hrm].[WorkflowDefinition]
                        ([Id],[Code],[Name],[SourceType],[Description],[ScopeType],[CurrentVersionId],
                         [CreatedAtUtc],[CreatedBy],[UpdatedAtUtc],[UpdatedBy],[Version])
                    VALUES
                        (@legacyOvertimeDefinition,'WF-LEGACY-OVERTIME',N'Quy trình tăng ca lịch sử',
                         'Overtime',N'Bản tương thích chỉ dùng cho dữ liệu cũ.','Company',NULL,
                         @now,'schema-migration',@now,'schema-migration',0);
                    INSERT INTO [hrm].[WorkflowVersion]
                        ([Id],[WorkflowDefinitionId],[VersionNumber],[EffectiveFrom],[EffectiveTo],
                         [LifecycleStatus],[RouteTemplateCode],[ManagerSlaMinutes],[HrSlaMinutes],
                         [ReminderBeforeMinutes],[AllowRequestInformation],[ChangeReason],[Checksum],
                         [PreviousVersionId],[CreatedAtUtc],[CreatedBy],[UpdatedAtUtc],[UpdatedBy],[Version])
                    VALUES
                        (@legacyOvertimeVersion,@legacyOvertimeDefinition,1,'1900-01-01',NULL,
                         'Inactive','OVERTIME_HR',0,480,60,1,
                         N'Chuyển đổi yêu cầu tăng ca lịch sử',NULL,NULL,
                         @now,'schema-migration',@now,'schema-migration',0);
                    INSERT INTO [hrm].[WorkflowStepDefinition]
                        ([Id],[WorkflowVersionId],[StepCode],[Sequence],[ActorResolverType],
                         [AllowedActions],[SlaMinutes],[EscalationTarget])
                    VALUES
                        (NEWID(),@legacyOvertimeVersion,'HR_FINAL_REVIEW',1,'HRRole',
                         'Approve,Reject,RequestInformation',480,'DirectorAggregate');
                END;

                UPDATE [hrm].[AttendanceException]
                SET [AppliedWorkflowVersionId] = @legacyAttendanceVersion
                WHERE [AppliedWorkflowVersionId] = '00000000-0000-0000-0000-000000000000';

                UPDATE [hrm].[OvertimeRequest]
                SET [AppliedWorkflowVersionId] = @legacyOvertimeVersion
                WHERE [AppliedWorkflowVersionId] = '00000000-0000-0000-0000-000000000000';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequest_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "OvertimeRequest",
                column: "AppliedWorkflowVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequest_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "LeaveRequest",
                column: "AppliedWorkflowVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceException_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "AttendanceException",
                column: "AppliedWorkflowVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceException_WorkflowVersion_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "AttendanceException",
                column: "AppliedWorkflowVersionId",
                principalSchema: "hrm",
                principalTable: "WorkflowVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveRequest_WorkflowVersion_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "LeaveRequest",
                column: "AppliedWorkflowVersionId",
                principalSchema: "hrm",
                principalTable: "WorkflowVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OvertimeRequest_WorkflowVersion_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "OvertimeRequest",
                column: "AppliedWorkflowVersionId",
                principalSchema: "hrm",
                principalTable: "WorkflowVersion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceException_WorkflowVersion_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.DropForeignKey(
                name: "FK_LeaveRequest_WorkflowVersion_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "LeaveRequest");

            migrationBuilder.DropForeignKey(
                name: "FK_OvertimeRequest_WorkflowVersion_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "OvertimeRequest");

            migrationBuilder.DropIndex(
                name: "IX_OvertimeRequest_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "OvertimeRequest");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequest_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "LeaveRequest");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceException_AppliedWorkflowVersionId",
                schema: "hrm",
                table: "AttendanceException");

            migrationBuilder.DropColumn(
                name: "AppliedWorkflowVersionId",
                schema: "hrm",
                table: "OvertimeRequest");

            migrationBuilder.DropColumn(
                name: "AppliedWorkflowVersionId",
                schema: "hrm",
                table: "AttendanceException");
        }
    }
}
