using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignJobPositionDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OrganizationLevel",
                schema: "hrm",
                table: "JobPosition",
                newName: "Description");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "hrm",
                table: "JobPosition",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(80)",
                oldMaxLength: 80);

            migrationBuilder.Sql(@"
;WITH duplicates AS
(
    SELECT Id, ROW_NUMBER() OVER (PARTITION BY Name ORDER BY Code) AS RowNumber
    FROM [hrm].[JobPosition]
)
UPDATE position
SET Name = CONCAT(position.Name, ' (', position.Code, ')')
FROM [hrm].[JobPosition] position
INNER JOIN duplicates duplicate ON duplicate.Id = position.Id
WHERE duplicate.RowNumber > 1;");

            migrationBuilder.CreateIndex(
                name: "IX_JobPosition_Name",
                schema: "hrm",
                table: "JobPosition",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobPosition_Name",
                schema: "hrm",
                table: "JobPosition");

            migrationBuilder.RenameColumn(
                name: "Description",
                schema: "hrm",
                table: "JobPosition",
                newName: "OrganizationLevel");

            migrationBuilder.AlterColumn<string>(
                name: "OrganizationLevel",
                schema: "hrm",
                table: "JobPosition",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);
        }
    }
}
