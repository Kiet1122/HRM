using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationNodeType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NodeType",
                schema: "hrm",
                table: "OrganizationNode",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
UPDATE [hrm].[OrganizationNode]
SET NodeType = CASE DescriptiveLevel
    WHEN 0 THEN 'Company'
    WHEN 1 THEN 'Division'
    WHEN 2 THEN 'Department'
    WHEN 3 THEN 'Team'
    ELSE 'Group'
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NodeType",
                schema: "hrm",
                table: "OrganizationNode");
        }
    }
}
