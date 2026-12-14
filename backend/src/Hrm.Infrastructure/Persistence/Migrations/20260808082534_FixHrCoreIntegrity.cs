using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixHrCoreIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preserve invalid historical manager rows before enforcing referential integrity.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[hrm].[DirectManagerAssignmentQuarantine]', N'U') IS NULL
BEGIN
    CREATE TABLE [hrm].[DirectManagerAssignmentQuarantine] (
        [Id] uniqueidentifier NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [ManagerEmployeeId] uniqueidentifier NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [EffectiveTo] date NULL,
        [IsCurrent] bit NOT NULL,
        [Revision] bigint NOT NULL,
        [ChangeReason] nvarchar(500) NOT NULL,
        [QuarantinedAtUtc] datetimeoffset NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_DirectManagerAssignmentQuarantine] PRIMARY KEY ([Id])
    );
END
INSERT INTO [hrm].[DirectManagerAssignmentQuarantine]
    ([Id], [EmployeeId], [ManagerEmployeeId], [EffectiveFrom], [EffectiveTo], [IsCurrent], [Revision], [ChangeReason], [QuarantinedAtUtc], [Reason])
SELECT d.[Id], d.[EmployeeId], d.[ManagerEmployeeId], d.[EffectiveFrom], d.[EffectiveTo], d.[IsCurrent], d.[Revision], d.[ChangeReason], SYSUTCDATETIME(), N'Tham chiếu nhân viên không tồn tại'
FROM [hrm].[DirectManagerAssignment] d
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[EmployeeRecord] e WHERE e.[Id] = d.[EmployeeId])
   OR NOT EXISTS (SELECT 1 FROM [hrm].[EmployeeRecord] e WHERE e.[Id] = d.[ManagerEmployeeId]);
DELETE d
FROM [hrm].[DirectManagerAssignment] d
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[EmployeeRecord] e WHERE e.[Id] = d.[EmployeeId])
   OR NOT EXISTS (SELECT 1 FROM [hrm].[EmployeeRecord] e WHERE e.[Id] = d.[ManagerEmployeeId]);

;WITH duplicates AS (
    SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [EmployeeId] ORDER BY [Id]) AS [rn]
    FROM [hrm].[FictionalIdentity]
    WHERE [EmployeeId] IS NOT NULL
)
UPDATE i SET [EmployeeId] = NULL, [IsActive] = 0
FROM [hrm].[FictionalIdentity] i
JOIN duplicates d ON d.[Id] = i.[Id]
WHERE d.[rn] > 1;
UPDATE i SET [EmployeeId] = NULL, [IsActive] = 0
FROM [hrm].[FictionalIdentity] i
WHERE i.[EmployeeId] IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM [hrm].[EmployeeRecord] e WHERE e.[Id] = i.[EmployeeId]);

");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "OrganizationNode",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "hrm",
                table: "OrganizationNode",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "system");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "OrganizationNode",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                schema: "hrm",
                table: "OrganizationNode",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "system");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "JobPosition",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "hrm",
                table: "JobPosition",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "system");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "JobPosition",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                schema: "hrm",
                table: "JobPosition",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "system");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "system");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                schema: "hrm",
                table: "EmployeeRecord",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "system");

            migrationBuilder.AddColumn<string>(
                name: "AfterSnapshot",
                schema: "hrm",
                table: "ActivityHistoryEntry",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BeforeSnapshot",
                schema: "hrm",
                table: "ActivityHistoryEntry",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "JobPositionHistory",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Transition = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobPositionHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobPositionHistory_JobPosition_JobPositionId",
                        column: x => x.JobPositionId,
                        principalSchema: "hrm",
                        principalTable: "JobPosition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationStructureAssignment",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationNodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationStructureAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationStructureAssignment_OrganizationNode_OrganizationNodeId",
                        column: x => x.OrganizationNodeId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrganizationStructureAssignment_OrganizationNode_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "hrm",
                        principalTable: "OrganizationNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql(@"
UPDATE [hrm].[OrganizationNode]
SET [CreatedAtUtc] = SYSUTCDATETIME(), [UpdatedAtUtc] = SYSUTCDATETIME(), [CreatedBy] = N'system', [UpdatedBy] = N'system';
UPDATE [hrm].[JobPosition]
SET [CreatedAtUtc] = SYSUTCDATETIME(), [UpdatedAtUtc] = SYSUTCDATETIME(), [CreatedBy] = N'system', [UpdatedBy] = N'system';
UPDATE [hrm].[EmployeeRecord]
SET [CreatedAtUtc] = SYSUTCDATETIME(), [UpdatedAtUtc] = SYSUTCDATETIME(), [CreatedBy] = N'system', [UpdatedBy] = N'system';
INSERT INTO [hrm].[OrganizationStructureAssignment]
    ([Id], [OrganizationNodeId], [ParentId], [EffectiveFrom], [EffectiveTo], [ChangeReason], [Version])
SELECT NEWID(), n.[Id], n.[ParentId], n.[EffectiveFrom], n.[EffectiveTo], N'Khởi tạo lịch sử cấu trúc', 1
FROM [hrm].[OrganizationNode] n
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[OrganizationStructureAssignment] a WHERE a.[OrganizationNodeId] = n.[Id]);
INSERT INTO [hrm].[JobPositionHistory]
    ([Id], [JobPositionId], [Version], [Transition], [Code], [Name], [Description], [IsActive], [Reason], [ChangedAtUtc], [ChangedBy])
SELECT NEWID(), p.[Id], p.[Version], N'Created', p.[Code], p.[Name], p.[Description], p.[IsActive], N'Khởi tạo lịch sử chức vụ', SYSUTCDATETIME(), N'system'
FROM [hrm].[JobPosition] p
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[JobPositionHistory] h WHERE h.[JobPositionId] = p.[Id]);
");

            migrationBuilder.CreateIndex(
                name: "IX_DirectManagerAssignment_ManagerEmployeeId",
                schema: "hrm",
                table: "DirectManagerAssignment",
                column: "ManagerEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobPositionHistory_JobPositionId_Version",
                schema: "hrm",
                table: "JobPositionHistory",
                columns: new[] { "JobPositionId", "Version" });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationStructureAssignment_OrganizationNodeId_EffectiveFrom",
                schema: "hrm",
                table: "OrganizationStructureAssignment",
                columns: new[] { "OrganizationNodeId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationStructureAssignment_ParentId",
                schema: "hrm",
                table: "OrganizationStructureAssignment",
                column: "ParentId");

            migrationBuilder.AddForeignKey(
                name: "FK_DirectManagerAssignment_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "DirectManagerAssignment",
                column: "EmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DirectManagerAssignment_EmployeeRecord_ManagerEmployeeId",
                schema: "hrm",
                table: "DirectManagerAssignment",
                column: "ManagerEmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DirectManagerAssignment_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "DirectManagerAssignment");

            migrationBuilder.DropForeignKey(
                name: "FK_DirectManagerAssignment_EmployeeRecord_ManagerEmployeeId",
                schema: "hrm",
                table: "DirectManagerAssignment");

            migrationBuilder.DropTable(
                name: "JobPositionHistory",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "OrganizationStructureAssignment",
                schema: "hrm");

            migrationBuilder.DropIndex(
                name: "IX_DirectManagerAssignment_ManagerEmployeeId",
                schema: "hrm",
                table: "DirectManagerAssignment");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "OrganizationNode");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                schema: "hrm",
                table: "OrganizationNode");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "OrganizationNode");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                schema: "hrm",
                table: "OrganizationNode");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "JobPosition");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                schema: "hrm",
                table: "JobPosition");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "JobPosition");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                schema: "hrm",
                table: "JobPosition");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropColumn(
                name: "AfterSnapshot",
                schema: "hrm",
                table: "ActivityHistoryEntry");

            migrationBuilder.DropColumn(
                name: "BeforeSnapshot",
                schema: "hrm",
                table: "ActivityHistoryEntry");
        }
    }
}
