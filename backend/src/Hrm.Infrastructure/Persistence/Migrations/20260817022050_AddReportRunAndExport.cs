using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReportRunAndExport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReportRun",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequesterIdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccessContextRevision = table.Column<long>(type: "bigint", nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FiltersJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FilterHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RowCount = table.Column<int>(type: "int", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SourceAsOf = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportRun", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportRun_FictionalIdentity_RequesterIdentityId",
                        column: x => x.RequesterIdentityId,
                        principalSchema: "hrm",
                        principalTable: "FictionalIdentity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportRun_ReportDefinition_ReportDefinitionId",
                        column: x => x.ReportDefinitionId,
                        principalSchema: "hrm",
                        principalTable: "ReportDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportExportFile",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportRunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequesterIdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Format = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DownloadCount = table.Column<int>(type: "int", nullable: false),
                    DownloadedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportExportFile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportExportFile_FictionalIdentity_RequesterIdentityId",
                        column: x => x.RequesterIdentityId,
                        principalSchema: "hrm",
                        principalTable: "FictionalIdentity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportExportFile_ReportRun_ReportRunId",
                        column: x => x.ReportRunId,
                        principalSchema: "hrm",
                        principalTable: "ReportRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReportExportFile_ReportRunId",
                schema: "hrm",
                table: "ReportExportFile",
                column: "ReportRunId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportExportFile_RequesterIdentityId_CreatedAtUtc",
                schema: "hrm",
                table: "ReportExportFile",
                columns: new[] { "RequesterIdentityId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportRun_ReportDefinitionId",
                schema: "hrm",
                table: "ReportRun",
                column: "ReportDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportRun_RequesterIdentityId_StartedAtUtc",
                schema: "hrm",
                table: "ReportRun",
                columns: new[] { "RequesterIdentityId", "StartedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReportExportFile",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "ReportRun",
                schema: "hrm");
        }
    }
}
