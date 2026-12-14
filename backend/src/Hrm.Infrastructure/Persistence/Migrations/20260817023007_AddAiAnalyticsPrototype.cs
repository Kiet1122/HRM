using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiAnalyticsPrototype : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiModelVersion",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ModelVersion = table.Column<int>(type: "int", nullable: false),
                    ModelClass = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    FeatureSchemaVersion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Threshold = table.Column<decimal>(type: "decimal(8,6)", precision: 8, scale: 6, nullable: false),
                    Contamination = table.Column<decimal>(type: "decimal(8,6)", precision: 8, scale: 6, nullable: false),
                    EvalDatasetVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EvalMetricsJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ArtifactHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiModelVersion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiUseCaseDefinition",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DefinitionVersion = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ModelClass = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MinimumCohort = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiUseCaseDefinition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiAnalysisRun",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UseCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModelVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequesterIdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccessContextRevision = table.Column<long>(type: "bigint", nullable: false),
                    Scope = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    From = table.Column<DateOnly>(type: "date", nullable: false),
                    To = table.Column<DateOnly>(type: "date", nullable: false),
                    InputSnapshotHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceWatermarksJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FailureCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiAnalysisRun", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiAnalysisRun_AiModelVersion_ModelVersionId",
                        column: x => x.ModelVersionId,
                        principalSchema: "hrm",
                        principalTable: "AiModelVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AiAnalysisRun_AiUseCaseDefinition_UseCaseId",
                        column: x => x.UseCaseId,
                        principalSchema: "hrm",
                        principalTable: "AiUseCaseDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AiAnalysisRun_FictionalIdentity_RequesterIdentityId",
                        column: x => x.RequesterIdentityId,
                        principalSchema: "hrm",
                        principalTable: "FictionalIdentity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AiInsight",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    EvidenceJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Score = table.Column<decimal>(type: "decimal(8,6)", precision: 8, scale: 6, nullable: false),
                    Confidence = table.Column<decimal>(type: "decimal(8,6)", precision: 8, scale: 6, nullable: false),
                    Limitations = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    AsOf = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiInsight", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiInsight_AiAnalysisRun_RunId",
                        column: x => x.RunId,
                        principalSchema: "hrm",
                        principalTable: "AiAnalysisRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AiInsight_EmployeeRecord_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AiReviewFeedback",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InsightId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewerIdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ReasonCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiReviewFeedback", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiReviewFeedback_AiInsight_InsightId",
                        column: x => x.InsightId,
                        principalSchema: "hrm",
                        principalTable: "AiInsight",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AiReviewFeedback_FictionalIdentity_ReviewerIdentityId",
                        column: x => x.ReviewerIdentityId,
                        principalSchema: "hrm",
                        principalTable: "FictionalIdentity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiAnalysisRun_ModelVersionId",
                schema: "hrm",
                table: "AiAnalysisRun",
                column: "ModelVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AiAnalysisRun_RequesterIdentityId_StartedAtUtc",
                schema: "hrm",
                table: "AiAnalysisRun",
                columns: new[] { "RequesterIdentityId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiAnalysisRun_UseCaseId",
                schema: "hrm",
                table: "AiAnalysisRun",
                column: "UseCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_AiInsight_EmployeeId",
                schema: "hrm",
                table: "AiInsight",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_AiInsight_RunId_Score",
                schema: "hrm",
                table: "AiInsight",
                columns: new[] { "RunId", "Score" });

            migrationBuilder.CreateIndex(
                name: "IX_AiModelVersion_Code_ModelVersion",
                schema: "hrm",
                table: "AiModelVersion",
                columns: new[] { "Code", "ModelVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiReviewFeedback_InsightId_ReviewedAtUtc",
                schema: "hrm",
                table: "AiReviewFeedback",
                columns: new[] { "InsightId", "ReviewedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiReviewFeedback_ReviewerIdentityId",
                schema: "hrm",
                table: "AiReviewFeedback",
                column: "ReviewerIdentityId");

            migrationBuilder.CreateIndex(
                name: "IX_AiUseCaseDefinition_Code_DefinitionVersion",
                schema: "hrm",
                table: "AiUseCaseDefinition",
                columns: new[] { "Code", "DefinitionVersion" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO [hrm].[AiUseCaseDefinition] ([Id],[Code],[DefinitionVersion],[Purpose],[ModelClass],[MinimumCohort],[Status],[Checksum],[Version])
                VALUES (NEWID(),N'ATTENDANCE_OT_ANOMALY',1,N'Phát hiện tín hiệu bất thường chấm công và tăng ca để HR ưu tiên kiểm tra.',N'IsolationForest',5,N'Approved',N'ai-use-case-v1',1);
                INSERT INTO [hrm].[AiModelVersion] ([Id],[Code],[ModelVersion],[ModelClass],[FeatureSchemaVersion],[Threshold],[Contamination],[EvalDatasetVersion],[EvalMetricsJson],[Status],[ArtifactHash],[Version])
                VALUES (NEWID(),N'IF-ATTENDANCE-OT',1,N'IsolationForest',N'attendance-ot-features-v1',0.55,0.20,N'fixed-eval-v1',N'{"reproducible":true,"seed":20260817,"trees":64}',N'Active',N'if-attendance-ot-v1',1);
                INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
                SELECT NEWID(),source.Code,N'Active',N'CAP-AI-001',N'locked-v1' FROM (VALUES
                    (N'ai.catalog_view'),(N'ai.assistant_use'),(N'ai.analysis_run'),(N'ai.insight_view_scope'),(N'ai.insight_review'),(N'ai.model_manage'),(N'ai.audit_view')
                ) source(Code) WHERE NOT EXISTS(SELECT 1 FROM [hrm].[PermissionCatalogEntry] target WHERE target.[CanonicalCode]=source.Code);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiReviewFeedback",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AiInsight",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AiAnalysisRun",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AiModelVersion",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "AiUseCaseDefinition",
                schema: "hrm");
        }
    }
}
