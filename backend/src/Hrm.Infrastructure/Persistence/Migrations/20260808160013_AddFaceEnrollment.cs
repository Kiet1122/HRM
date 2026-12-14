using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFaceEnrollment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FaceEnrolledAtUtc",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FaceEnrollmentReference",
                schema: "hrm",
                table: "FictionalIdentity",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FictionalIdentity_FaceEnrollmentReference",
                schema: "hrm",
                table: "FictionalIdentity",
                column: "FaceEnrollmentReference",
                unique: true,
                filter: "[FaceEnrollmentReference] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FictionalIdentity_FaceEnrollmentReference",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "FaceEnrolledAtUtc",
                schema: "hrm",
                table: "FictionalIdentity");

            migrationBuilder.DropColumn(
                name: "FaceEnrollmentReference",
                schema: "hrm",
                table: "FictionalIdentity");
        }
    }
}
