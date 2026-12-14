using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollPeriodCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PayrollPeriod",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    AttendancePeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    FinalizedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollPeriod", x => x.Id);
                    table.CheckConstraint("CK_PayrollPeriod_Status", "[Status] IN ('Open','Synchronized','Calculated','UnderReview','Finalized','Superseded')");
                    table.ForeignKey(
                        name: "FK_PayrollPeriod_AttendancePeriod_AttendancePeriodId",
                        column: x => x.AttendancePeriodId,
                        principalSchema: "hrm",
                        principalTable: "AttendancePeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollPeriod_PayrollPeriod_PreviousPeriodId",
                        column: x => x.PreviousPeriodId,
                        principalSchema: "hrm",
                        principalTable: "PayrollPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollEmployeeSnapshot",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompensationProfileVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EmployeeName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EmploymentFraction = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    StandardDays = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    PayableDays = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollEmployeeSnapshot", x => x.Id);
                    table.CheckConstraint("CK_PayrollEmployeeSnapshot_Amount", "[BaseSalary] >= 0 AND [EmploymentFraction] > 0");
                    table.CheckConstraint("CK_PayrollEmployeeSnapshot_Days", "[StandardDays] >= 0 AND [PayableDays] >= 0");
                    table.ForeignKey(
                        name: "FK_PayrollEmployeeSnapshot_CompensationProfileVersion_CompensationProfileVersionId",
                        column: x => x.CompensationProfileVersionId,
                        principalSchema: "hrm",
                        principalTable: "CompensationProfileVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollEmployeeSnapshot_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollEmployeeSnapshot_OrganizationNode_OrganizationNodeId",
                        column: x => x.OrganizationNodeId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollEmployeeSnapshot_PayrollPeriod_PayrollPeriodId",
                        column: x => x.PayrollPeriodId,
                        principalSchema: "hrm",
                        principalTable: "PayrollPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollIssue",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsResolved = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollIssue", x => x.Id);
                    table.CheckConstraint("CK_PayrollIssue_Severity", "[Severity] IN ('HardBlocker','Warning')");
                    table.ForeignKey(
                        name: "FK_PayrollIssue_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollIssue_PayrollPeriod_PayrollPeriodId",
                        column: x => x.PayrollPeriodId,
                        principalSchema: "hrm",
                        principalTable: "PayrollPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollSourceManifest",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CapturedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollSourceManifest", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayrollSourceManifest_PayrollPeriod_PayrollPeriodId",
                        column: x => x.PayrollPeriodId,
                        principalSchema: "hrm",
                        principalTable: "PayrollPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollCalculation",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeSnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Deductions = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CalculatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollCalculation", x => x.Id);
                    table.CheckConstraint("CK_PayrollCalculation_Amounts", "[GrossAmount] >= 0 AND [Deductions] >= 0 AND [NetAmount] >= 0");
                    table.ForeignKey(
                        name: "FK_PayrollCalculation_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollCalculation_PayrollEmployeeSnapshot_EmployeeSnapshotId",
                        column: x => x.EmployeeSnapshotId,
                        principalSchema: "hrm",
                        principalTable: "PayrollEmployeeSnapshot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollCalculation_PayrollPeriod_PayrollPeriodId",
                        column: x => x.PayrollPeriodId,
                        principalSchema: "hrm",
                        principalTable: "PayrollPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollLineItem",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollCalculationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    FormulaVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollLineItem", x => x.Id);
                    table.CheckConstraint("CK_PayrollLineItem_Amount", "[Amount] >= 0");
                    table.ForeignKey(
                        name: "FK_PayrollLineItem_FormulaVersion_FormulaVersionId",
                        column: x => x.FormulaVersionId,
                        principalSchema: "hrm",
                        principalTable: "FormulaVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollLineItem_PayrollCalculation_PayrollCalculationId",
                        column: x => x.PayrollCalculationId,
                        principalSchema: "hrm",
                        principalTable: "PayrollCalculation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayslipVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayrollCalculationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Deductions = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayslipVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayslipVersion_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayslipVersion_PayrollCalculation_PayrollCalculationId",
                        column: x => x.PayrollCalculationId,
                        principalSchema: "hrm",
                        principalTable: "PayrollCalculation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayslipVersion_PayrollPeriod_PayrollPeriodId",
                        column: x => x.PayrollPeriodId,
                        principalSchema: "hrm",
                        principalTable: "PayrollPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollCalculation_EmployeeId",
                schema: "hrm",
                table: "PayrollCalculation",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollCalculation_EmployeeSnapshotId",
                schema: "hrm",
                table: "PayrollCalculation",
                column: "EmployeeSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollCalculation_PayrollPeriodId_EmployeeId",
                schema: "hrm",
                table: "PayrollCalculation",
                columns: new[] { "PayrollPeriodId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollEmployeeSnapshot_CompensationProfileVersionId",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                column: "CompensationProfileVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollEmployeeSnapshot_EmployeeId",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollEmployeeSnapshot_OrganizationNodeId",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                column: "OrganizationNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollEmployeeSnapshot_PayrollPeriodId_EmployeeId",
                schema: "hrm",
                table: "PayrollEmployeeSnapshot",
                columns: new[] { "PayrollPeriodId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollIssue_EmployeeId",
                schema: "hrm",
                table: "PayrollIssue",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollIssue_PayrollPeriodId_IsResolved_Severity",
                schema: "hrm",
                table: "PayrollIssue",
                columns: new[] { "PayrollPeriodId", "IsResolved", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLineItem_FormulaVersionId",
                schema: "hrm",
                table: "PayrollLineItem",
                column: "FormulaVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollLineItem_PayrollCalculationId_ComponentCode",
                schema: "hrm",
                table: "PayrollLineItem",
                columns: new[] { "PayrollCalculationId", "ComponentCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPeriod_AttendancePeriodId",
                schema: "hrm",
                table: "PayrollPeriod",
                column: "AttendancePeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPeriod_PreviousPeriodId",
                schema: "hrm",
                table: "PayrollPeriod",
                column: "PreviousPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPeriod_Year_Month_Revision",
                schema: "hrm",
                table: "PayrollPeriod",
                columns: new[] { "Year", "Month", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollPeriod_Year_Month_Status",
                schema: "hrm",
                table: "PayrollPeriod",
                columns: new[] { "Year", "Month", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollSourceManifest_PayrollPeriodId_SourceType",
                schema: "hrm",
                table: "PayrollSourceManifest",
                columns: new[] { "PayrollPeriodId", "SourceType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayslipVersion_EmployeeId_Year_Month_Revision",
                schema: "hrm",
                table: "PayslipVersion",
                columns: new[] { "EmployeeId", "Year", "Month", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayslipVersion_PayrollCalculationId",
                schema: "hrm",
                table: "PayslipVersion",
                column: "PayrollCalculationId");

            migrationBuilder.CreateIndex(
                name: "IX_PayslipVersion_PayrollPeriodId",
                schema: "hrm",
                table: "PayslipVersion",
                column: "PayrollPeriodId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayrollIssue",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayrollLineItem",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayrollSourceManifest",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayslipVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayrollCalculation",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayrollEmployeeSnapshot",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayrollPeriod",
                schema: "hrm");
        }
    }
}
