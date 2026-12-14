using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261020100000_AddIamAuditAndAccessContextForeignKeys")]
public sealed class AddIamAuditAndAccessContextForeignKeys : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF EXISTS (SELECT 1 FROM [hrm].[AccessContextAssignment] child LEFT JOIN [hrm].[FictionalIdentity] parent ON parent.[Id] = child.[IdentityId] WHERE parent.[Id] IS NULL)
                THROW 51001, 'IAM migration stopped: AccessContextAssignment contains an unknown IdentityId.', 1;
            IF EXISTS (SELECT 1 FROM [hrm].[AccessContextAssignment] child LEFT JOIN [hrm].[PermissionProfile] parent ON parent.[Id] = child.[ProfileId] WHERE parent.[Id] IS NULL)
                THROW 51002, 'IAM migration stopped: AccessContextAssignment contains an unknown ProfileId.', 1;
            IF EXISTS (SELECT 1 FROM [hrm].[AccessContextAssignment] child LEFT JOIN [hrm].[OrganizationNode] parent ON parent.[Id] = child.[OrganizationNodeId] WHERE parent.[Id] IS NULL)
                THROW 51003, 'IAM migration stopped: AccessContextAssignment contains an unknown OrganizationNodeId.', 1;
            IF EXISTS (SELECT 1 FROM [hrm].[AccessContextAssignment] child LEFT JOIN [hrm].[OrganizationScopeVersion] parent ON parent.[Id] = child.[ScopeVersionId] WHERE parent.[Id] IS NULL)
                THROW 51004, 'IAM migration stopped: AccessContextAssignment contains an unknown ScopeVersionId.', 1;
            IF EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] child LEFT JOIN [hrm].[PermissionCatalogEntry] parent ON parent.[Id] = child.[PermissionId] WHERE parent.[Id] IS NULL)
                THROW 51005, 'IAM migration stopped: PermissionProfileEntry contains an unknown PermissionId.', 1;

            IF NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] WHERE [CanonicalCode] = N'iam.audit_view')
                INSERT INTO [hrm].[PermissionCatalogEntry] ([Id], [CanonicalCode], [Lifecycle], [CapabilityId], [CatalogVersion])
                VALUES (NEWID(), N'iam.audit_view', N'Active', N'CAP-REQ-010', N'core-v1');

            INSERT INTO [hrm].[PermissionProfileEntry] ([Id], [ProfileId], [PermissionId])
            SELECT NEWID(), profile.[Id], permission.[Id]
            FROM [hrm].[PermissionProfile] profile
            CROSS JOIN [hrm].[PermissionCatalogEntry] permission
            WHERE profile.[CompatibleActor] = N'Admin'
              AND profile.[Lifecycle] = N'Active'
              AND permission.[CanonicalCode] = N'iam.audit_view'
              AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] entry
                              WHERE entry.[ProfileId] = profile.[Id] AND entry.[PermissionId] = permission.[Id]);
            """);

        migrationBuilder.CreateIndex(
            name: "IX_AccessContextAssignment_ProfileId",
            schema: "hrm", table: "AccessContextAssignment", column: "ProfileId");
        migrationBuilder.CreateIndex(
            name: "IX_AccessContextAssignment_OrganizationNodeId",
            schema: "hrm", table: "AccessContextAssignment", column: "OrganizationNodeId");
        migrationBuilder.CreateIndex(
            name: "IX_AccessContextAssignment_ScopeVersionId",
            schema: "hrm", table: "AccessContextAssignment", column: "ScopeVersionId");
        migrationBuilder.CreateIndex(
            name: "IX_PermissionProfileEntry_PermissionId",
            schema: "hrm", table: "PermissionProfileEntry", column: "PermissionId");

        migrationBuilder.AddForeignKey(
            name: "FK_AccessContextAssignment_FictionalIdentity_IdentityId",
            schema: "hrm", table: "AccessContextAssignment", column: "IdentityId",
            principalSchema: "hrm", principalTable: "FictionalIdentity", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_AccessContextAssignment_PermissionProfile_ProfileId",
            schema: "hrm", table: "AccessContextAssignment", column: "ProfileId",
            principalSchema: "hrm", principalTable: "PermissionProfile", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_AccessContextAssignment_OrganizationNode_OrganizationNodeId",
            schema: "hrm", table: "AccessContextAssignment", column: "OrganizationNodeId",
            principalSchema: "hrm", principalTable: "OrganizationNode", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_AccessContextAssignment_OrganizationScopeVersion_ScopeVersionId",
            schema: "hrm", table: "AccessContextAssignment", column: "ScopeVersionId",
            principalSchema: "hrm", principalTable: "OrganizationScopeVersion", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_PermissionProfileEntry_PermissionCatalogEntry_PermissionId",
            schema: "hrm", table: "PermissionProfileEntry", column: "PermissionId",
            principalSchema: "hrm", principalTable: "PermissionCatalogEntry", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_AccessContextAssignment_FictionalIdentity_IdentityId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropForeignKey("FK_AccessContextAssignment_PermissionProfile_ProfileId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropForeignKey("FK_AccessContextAssignment_OrganizationNode_OrganizationNodeId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropForeignKey("FK_AccessContextAssignment_OrganizationScopeVersion_ScopeVersionId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropForeignKey("FK_PermissionProfileEntry_PermissionCatalogEntry_PermissionId", "PermissionProfileEntry", "hrm");
        migrationBuilder.DropIndex("IX_AccessContextAssignment_ProfileId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropIndex("IX_AccessContextAssignment_OrganizationNodeId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropIndex("IX_AccessContextAssignment_ScopeVersionId", "AccessContextAssignment", "hrm");
        migrationBuilder.DropIndex("IX_PermissionProfileEntry_PermissionId", "PermissionProfileEntry", "hrm");
        migrationBuilder.Sql(
            """
            DELETE entry
            FROM [hrm].[PermissionProfileEntry] entry
            INNER JOIN [hrm].[PermissionCatalogEntry] permission ON permission.[Id] = entry.[PermissionId]
            INNER JOIN [hrm].[PermissionProfile] profile ON profile.[Id] = entry.[ProfileId]
            WHERE permission.[CanonicalCode] = N'iam.audit_view' AND profile.[CompatibleActor] = N'Admin';
            DELETE permission FROM [hrm].[PermissionCatalogEntry] permission
            WHERE permission.[CanonicalCode] = N'iam.audit_view'
              AND NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] entry WHERE entry.[PermissionId] = permission.[Id]);
            """);
    }
}
