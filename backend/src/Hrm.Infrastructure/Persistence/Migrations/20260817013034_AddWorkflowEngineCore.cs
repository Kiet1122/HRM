using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowEngineCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApprovalTask",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceVersion = table.Column<long>(type: "bigint", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TaskStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequesterEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssigneeEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequiredPermission = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ScopeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalTask", x => x.Id);
                    table.CheckConstraint("CK_ApprovalTask_Status", "[TaskStatus] IN ('Open','WaitingForRequester','Completed','Cancelled','Expired')");
                    table.ForeignKey(
                        name: "FK_ApprovalTask_EmployeeRecord_AssigneeEmployeeId",
                        column: x => x.AssigneeEmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApprovalTask_EmployeeRecord_RequesterEmployeeId",
                        column: x => x.RequesterEmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApprovalTask_OrganizationScopeVersion_ScopeVersionId",
                        column: x => x.ScopeVersionId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationScopeVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ScopeType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    CurrentVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    LifecycleStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    RouteTemplateCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ManagerSlaMinutes = table.Column<int>(type: "int", nullable: false),
                    HrSlaMinutes = table.Column<int>(type: "int", nullable: false),
                    ReminderBeforeMinutes = table.Column<int>(type: "int", nullable: false),
                    AllowRequestInformation = table.Column<bool>(type: "bit", nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    PreviousVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowVersion", x => x.Id);
                    table.CheckConstraint("CK_WorkflowVersion_Date", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.CheckConstraint("CK_WorkflowVersion_Lifecycle", "[LifecycleStatus] IN ('Draft','Validated','Approved','Active','Inactive','Expired','Cancelled')");
                    table.ForeignKey(
                        name: "FK_WorkflowVersion_WorkflowDefinition_WorkflowDefinitionId",
                        column: x => x.WorkflowDefinitionId,
                        principalSchema: "hrm",
                        principalTable: "WorkflowDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowVersion_WorkflowVersion_PreviousVersionId",
                        column: x => x.PreviousVersionId,
                        principalSchema: "hrm",
                        principalTable: "WorkflowVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowInstance",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrentStepCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RuntimeStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    SourceVersionAtStart = table.Column<long>(type: "bigint", nullable: false),
                    SourceVersionLastSync = table.Column<long>(type: "bigint", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowInstance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowInstance_WorkflowVersion_WorkflowVersionId",
                        column: x => x.WorkflowVersionId,
                        principalSchema: "hrm",
                        principalTable: "WorkflowVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowStepDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StepCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ActorResolverType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    AllowedActions = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SlaMinutes = table.Column<int>(type: "int", nullable: false),
                    EscalationTarget = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowStepDefinition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowStepDefinition_WorkflowVersion_WorkflowVersionId",
                        column: x => x.WorkflowVersionId,
                        principalSchema: "hrm",
                        principalTable: "WorkflowVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowTransition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    FromStep = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ToStep = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceDecisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EffectKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowTransition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowTransition_WorkflowInstance_WorkflowInstanceId",
                        column: x => x.WorkflowInstanceId,
                        principalSchema: "hrm",
                        principalTable: "WorkflowInstance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTask_AssigneeEmployeeId",
                schema: "hrm",
                table: "ApprovalTask",
                column: "AssigneeEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTask_RequesterEmployeeId",
                schema: "hrm",
                table: "ApprovalTask",
                column: "RequesterEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTask_ScopeVersionId",
                schema: "hrm",
                table: "ApprovalTask",
                column: "ScopeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTask_SourceType_SourceId_Stage",
                schema: "hrm",
                table: "ApprovalTask",
                columns: new[] { "SourceType", "SourceId", "Stage" },
                unique: true,
                filter: "[TaskStatus] IN ('Open','WaitingForRequester')");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDefinition_Code",
                schema: "hrm",
                table: "WorkflowDefinition",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDefinition_SourceType",
                schema: "hrm",
                table: "WorkflowDefinition",
                column: "SourceType");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstance_SourceType_SourceId",
                schema: "hrm",
                table: "WorkflowInstance",
                columns: new[] { "SourceType", "SourceId" },
                unique: true,
                filter: "[RuntimeStatus] IN ('Running','Blocked')");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstance_WorkflowVersionId",
                schema: "hrm",
                table: "WorkflowInstance",
                column: "WorkflowVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepDefinition_WorkflowVersionId_Sequence",
                schema: "hrm",
                table: "WorkflowStepDefinition",
                columns: new[] { "WorkflowVersionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTransition_EffectKey",
                schema: "hrm",
                table: "WorkflowTransition",
                column: "EffectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTransition_WorkflowInstanceId_Sequence",
                schema: "hrm",
                table: "WorkflowTransition",
                columns: new[] { "WorkflowInstanceId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowVersion_LifecycleStatus_EffectiveFrom_EffectiveTo",
                schema: "hrm",
                table: "WorkflowVersion",
                columns: new[] { "LifecycleStatus", "EffectiveFrom", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowVersion_PreviousVersionId",
                schema: "hrm",
                table: "WorkflowVersion",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowVersion_WorkflowDefinitionId_VersionNumber",
                schema: "hrm",
                table: "WorkflowVersion",
                columns: new[] { "WorkflowDefinitionId", "VersionNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApprovalTask",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkflowStepDefinition",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkflowTransition",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkflowInstance",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkflowVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "WorkflowDefinition",
                schema: "hrm");
        }
    }
}
