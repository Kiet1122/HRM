using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCoreSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hrm");

            migrationBuilder.CreateTable(
                name: "AccessContextAssignment",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScopeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ValidFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ValidToUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccessContextAssignment", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivityHistoryEntry",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ActorContextRevision = table.Column<long>(type: "bigint", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CapabilityId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    AggregateType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    AggregateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Transition = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SafeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityHistoryEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceAdjustment",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttendanceRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousCheckInAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PreviousCheckOutAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CorrectedCheckInAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CorrectedCheckOutAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ActorContextRevision = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActivityHistoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAdjustment", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceException",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttendanceRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExceptionType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Explanation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewState = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceException", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendancePeriod",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScopeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    AppliedWorkPolicyVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClosedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReopenedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReopenReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePeriod", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecord",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CheckInAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CheckOutAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    State = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecord", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DirectManagerAssignment",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ManagerEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DirectManagerAssignment", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeRecord",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PreferredName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    WorkEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    WorkPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    JobTitle = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    EmploymentType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    WorkLocation = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    EmploymentStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EmploymentStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeRecord", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FictionalIdentity",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayReference = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FictionalIdentity", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IdempotencyRecord",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    KeyHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ResponseStatus = table.Column<short>(type: "smallint", nullable: false),
                    ResponseReference = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecord", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveBalance",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    AvailableQuantity = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveBalance", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveBalanceLedger",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveBalanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceDecisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    EffectType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveBalanceLedger", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveRequest",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    PrivateReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AppliedLeavePolicyVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppliedWorkflowVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResolvedManagerAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveRequest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationNode",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DescriptiveLevel = table.Column<short>(type: "smallint", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationNode", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationNode_OrganizationNode_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationScopeVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    Lifecycle = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationScopeVersion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionCatalogEntry",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanonicalCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Lifecycle = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CapabilityId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CatalogVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionCatalogEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionProfile",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ProfileVersion = table.Column<int>(type: "int", nullable: false),
                    CompatibleActor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Lifecycle = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionProfile", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveDecision",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ActorContextRevision = table.Column<long>(type: "bigint", nullable: false),
                    ManagerAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActivityHistoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveDecision", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LeaveDecision_LeaveRequest_LeaveRequestId",
                        column: x => x.LeaveRequestId,
                        principalSchema: "hrm",
                        principalTable: "LeaveRequest",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationScopeNode",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScopeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InclusionType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationScopeNode", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationScopeNode_OrganizationScopeVersion_ScopeVersionId",
                        column: x => x.ScopeVersionId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationScopeVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PermissionProfileEntry",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionProfileEntry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PermissionProfileEntry_PermissionProfile_ProfileId",
                        column: x => x.ProfileId,
                        principalSchema: "hrm",
                        principalTable: "PermissionProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccessContextAssignment_IdentityId_IsActive",
                schema: "hrm",
                table: "AccessContextAssignment",
                columns: new[] { "IdentityId", "IsActive" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AccessContextAssignment_IdentityId_Revision",
                schema: "hrm",
                table: "AccessContextAssignment",
                columns: new[] { "IdentityId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityHistoryEntry_OperationId",
                schema: "hrm",
                table: "ActivityHistoryEntry",
                column: "OperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePeriod_ScopeVersionId_StartDate_EndDate",
                schema: "hrm",
                table: "AttendancePeriod",
                columns: new[] { "ScopeVersionId", "StartDate", "EndDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_EmployeeId_BusinessDate",
                schema: "hrm",
                table: "AttendanceRecord",
                columns: new[] { "EmployeeId", "BusinessDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DirectManagerAssignment_EmployeeId_IsCurrent",
                schema: "hrm",
                table: "DirectManagerAssignment",
                columns: new[] { "EmployeeId", "IsCurrent" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_DirectManagerAssignment_EmployeeId_Revision",
                schema: "hrm",
                table: "DirectManagerAssignment",
                columns: new[] { "EmployeeId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeRecord_EmployeeNumber",
                schema: "hrm",
                table: "EmployeeRecord",
                column: "EmployeeNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IdempotencyRecord_IdentityId_OperationCode_KeyHash",
                schema: "hrm",
                table: "IdempotencyRecord",
                columns: new[] { "IdentityId", "OperationCode", "KeyHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalance_EmployeeId_LeaveType",
                schema: "hrm",
                table: "LeaveBalance",
                columns: new[] { "EmployeeId", "LeaveType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalanceLedger_LeaveRequestId_EffectType",
                schema: "hrm",
                table: "LeaveBalanceLedger",
                columns: new[] { "LeaveRequestId", "EffectType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveDecision_LeaveRequestId",
                schema: "hrm",
                table: "LeaveDecision",
                column: "LeaveRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationNode_Code",
                schema: "hrm",
                table: "OrganizationNode",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationNode_ParentId",
                schema: "hrm",
                table: "OrganizationNode",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationScopeNode_ScopeVersionId_OrganizationNodeId",
                schema: "hrm",
                table: "OrganizationScopeNode",
                columns: new[] { "ScopeVersionId", "OrganizationNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationScopeVersion_Code_Revision",
                schema: "hrm",
                table: "OrganizationScopeVersion",
                columns: new[] { "Code", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionCatalogEntry_CanonicalCode",
                schema: "hrm",
                table: "PermissionCatalogEntry",
                column: "CanonicalCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionProfile_Code_ProfileVersion",
                schema: "hrm",
                table: "PermissionProfile",
                columns: new[] { "Code", "ProfileVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionProfileEntry_ProfileId_PermissionId",
                schema: "hrm",
                table: "PermissionProfileEntry",
                columns: new[] { "ProfileId", "PermissionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccessContextAssignment",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "ActivityHistoryEntry",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AttendanceAdjustment",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AttendanceException",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AttendancePeriod",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AttendanceRecord",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "DirectManagerAssignment",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "EmployeeRecord",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "FictionalIdentity",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "IdempotencyRecord",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "LeaveBalance",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "LeaveBalanceLedger",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "LeaveDecision",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "OrganizationNode",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "OrganizationScopeNode",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PermissionCatalogEntry",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PermissionProfileEntry",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "LeaveRequest",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "OrganizationScopeVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PermissionProfile",
                schema: "hrm");
        }
    }
}
