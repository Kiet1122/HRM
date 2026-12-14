using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompensationProfileCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompensationProfile",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompensationProfile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompensationProfile_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompensationProfileVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompensationProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    BaseSalaryAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PayFrequency = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    EmploymentFraction = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    LifecycleStatus = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompensationProfileVersion", x => x.Id);
                    table.CheckConstraint("CK_CompensationProfileVersion_Amount", "[BaseSalaryAmount] >= 0 AND [EmploymentFraction] > 0 AND [EmploymentFraction] <= 1");
                    table.CheckConstraint("CK_CompensationProfileVersion_Date", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.ForeignKey(
                        name: "FK_CompensationProfileVersion_CompensationProfile_CompensationProfileId",
                        column: x => x.CompensationProfileId,
                        principalSchema: "hrm",
                        principalTable: "CompensationProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompensationProfileVersion_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecurringCompensationItem",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompensationProfileVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ValueType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringCompensationItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurringCompensationItem_CompensationProfileVersion_CompensationProfileVersionId",
                        column: x => x.CompensationProfileVersionId,
                        principalSchema: "hrm",
                        principalTable: "CompensationProfileVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompensationProfile_EmployeeId",
                schema: "hrm",
                table: "CompensationProfile",
                column: "EmployeeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompensationProfileVersion_CompensationProfileId_VersionNumber",
                schema: "hrm",
                table: "CompensationProfileVersion",
                columns: new[] { "CompensationProfileId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompensationProfileVersion_EmployeeId_LifecycleStatus_EffectiveFrom_EffectiveTo",
                schema: "hrm",
                table: "CompensationProfileVersion",
                columns: new[] { "EmployeeId", "LifecycleStatus", "EffectiveFrom", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringCompensationItem_CompensationProfileVersionId_ComponentCode",
                schema: "hrm",
                table: "RecurringCompensationItem",
                columns: new[] { "CompensationProfileVersionId", "ComponentCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecurringCompensationItem",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "CompensationProfileVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "CompensationProfile",
                schema: "hrm");
        }
    }
}
