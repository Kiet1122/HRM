using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFormulaCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PayrollComponentDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    OutputUnit = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    PayslipVisible = table.Column<bool>(type: "bit", nullable: false),
                    LifecycleStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollComponentDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FormulaDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    PayrollComponentDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormulaDefinition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FormulaDefinition_PayrollComponentDefinition_PayrollComponentDefinitionId",
                        column: x => x.PayrollComponentDefinitionId,
                        principalSchema: "hrm",
                        principalTable: "PayrollComponentDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FormulaVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FormulaDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    TemplateCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpressionTreeJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OutputUnit = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    NegativePolicy = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    OperationBudget = table.Column<int>(type: "int", nullable: false),
                    LifecycleStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TreeChecksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormulaVersion", x => x.Id);
                    table.CheckConstraint("CK_FormulaVersion_Budget", "[OperationBudget] BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_FormulaVersion_DateRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.ForeignKey(
                        name: "FK_FormulaVersion_FormulaDefinition_FormulaDefinitionId",
                        column: x => x.FormulaDefinitionId,
                        principalSchema: "hrm",
                        principalTable: "FormulaDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FormulaVariableBinding",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FormulaVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VariableCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    DefaultValueJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormulaVariableBinding", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FormulaVariableBinding_FormulaVersion_FormulaVersionId",
                        column: x => x.FormulaVersionId,
                        principalSchema: "hrm",
                        principalTable: "FormulaVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FormulaDefinition_Code",
                schema: "hrm",
                table: "FormulaDefinition",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormulaDefinition_PayrollComponentDefinitionId_RuleKey",
                schema: "hrm",
                table: "FormulaDefinition",
                columns: new[] { "PayrollComponentDefinitionId", "RuleKey" });

            migrationBuilder.CreateIndex(
                name: "IX_FormulaVariableBinding_FormulaVersionId_VariableCode",
                schema: "hrm",
                table: "FormulaVariableBinding",
                columns: new[] { "FormulaVersionId", "VariableCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormulaVersion_FormulaDefinitionId_VersionNumber",
                schema: "hrm",
                table: "FormulaVersion",
                columns: new[] { "FormulaDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormulaVersion_LifecycleStatus_EffectiveFrom_EffectiveTo",
                schema: "hrm",
                table: "FormulaVersion",
                columns: new[] { "LifecycleStatus", "EffectiveFrom", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollComponentDefinition_Code",
                schema: "hrm",
                table: "PayrollComponentDefinition",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FormulaVariableBinding",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "FormulaVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "FormulaDefinition",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "PayrollComponentDefinition",
                schema: "hrm");
        }
    }
}
