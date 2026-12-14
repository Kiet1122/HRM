using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CoreAccountScopeAndDatabaseConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FictionalIdentity_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.AddColumn<bool>(
                name: "IsLocked",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastLoginAtUtc",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LockedAtUtc",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LockedReason",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PasswordChangedAtUtc",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserName",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrganizationNode_TypeDepth",
                schema: "hrm",
                table: "OrganizationNode",
                sql: "[NodeType] IN ('Company','Division','Department','Team','Group') AND [DescriptiveLevel] BETWEEN 0 AND 4");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationLeaderAssignment_OrganizationNodeId_LeaderRole",
                schema: "hrm",
                table: "OrganizationLeaderAssignment",
                columns: new[] { "OrganizationNodeId", "LeaderRole" },
                unique: true,
                filter: "[EffectiveTo] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrganizationLeaderAssignment_RoleDate",
                schema: "hrm",
                table: "OrganizationLeaderAssignment",
                sql: "[LeaderRole] IN ('Leader','Deputy') AND ([EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom])");

            migrationBuilder.CreateIndex(
                name: "IX_FictionalIdentity_UserName",
                schema: "hrm",
                table: "FictionalIdentity",
                column: "UserName",
                unique: true,
                filter: "[UserName] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FictionalIdentity_ProvisionedFields",
                schema: "hrm",
                table: "FictionalIdentity",
                sql: "[UserName] IS NULL OR ([EmployeeId] IS NOT NULL AND [PasswordHash] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeRecord_OrganizationNodeId",
                schema: "hrm",
                table: "EmployeeRecord",
                column: "OrganizationNodeId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmployeeRecord_StatusDate",
                schema: "hrm",
                table: "EmployeeRecord",
                sql: "[EmploymentStatus] IN ('Active','Inactive') AND ([EmploymentEndDate] IS NULL OR [EmploymentEndDate] >= [EmploymentStartDate])");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePositionAssignment_EmployeeId",
                schema: "hrm",
                table: "EmployeePositionAssignment",
                column: "EmployeeId",
                unique: true,
                filter: "[EffectiveTo] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmployeePositionAssignment_DateRange",
                schema: "hrm",
                table: "EmployeePositionAssignment",
                sql: "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmployeeOrganizationAssignment_DateRange",
                schema: "hrm",
                table: "EmployeeOrganizationAssignment",
                sql: "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DirectManagerAssignment_NotSelf",
                schema: "hrm",
                table: "DirectManagerAssignment",
                sql: "[EmployeeId] <> [ManagerEmployeeId]");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeRecord_OrganizationNode_OrganizationNodeId",
                schema: "hrm",
                table: "EmployeeRecord",
                column: "OrganizationNodeId",
                principalSchema: "hrm",
                principalTable: "OrganizationNode",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FictionalIdentity_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity",
                column: "EmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeRecord_OrganizationNode_OrganizationNodeId",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropForeignKey(
                name: "FK_FictionalIdentity_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrganizationNode_TypeDepth",
                schema: "hrm",
                table: "OrganizationNode");

            migrationBuilder.DropIndex(
                name: "IX_OrganizationLeaderAssignment_OrganizationNodeId_LeaderRole",
                schema: "hrm",
                table: "OrganizationLeaderAssignment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrganizationLeaderAssignment_RoleDate",
                schema: "hrm",
                table: "OrganizationLeaderAssignment");

            migrationBuilder.DropIndex(
                name: "IX_FictionalIdentity_UserName",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FictionalIdentity_ProvisionedFields",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeRecord_OrganizationNodeId",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmployeeRecord_StatusDate",
                schema: "hrm",
                table: "EmployeeRecord");

            migrationBuilder.DropIndex(
                name: "IX_EmployeePositionAssignment_EmployeeId",
                schema: "hrm",
                table: "EmployeePositionAssignment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmployeePositionAssignment_DateRange",
                schema: "hrm",
                table: "EmployeePositionAssignment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmployeeOrganizationAssignment_DateRange",
                schema: "hrm",
                table: "EmployeeOrganizationAssignment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DirectManagerAssignment_NotSelf",
                schema: "hrm",
                table: "DirectManagerAssignment");

            migrationBuilder.DropColumn(
                name: "IsLocked",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "LastLoginAtUtc",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "LockedAtUtc",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "LockedReason",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "PasswordChangedAtUtc",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "UserName",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.AddForeignKey(
                name: "FK_FictionalIdentity_EmployeeRecord_EmployeeId",
                schema: "hrm",
                table: "FictionalIdentity",
                column: "EmployeeId",
                principalSchema: "hrm",
                principalTable: "EmployeeRecord",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
