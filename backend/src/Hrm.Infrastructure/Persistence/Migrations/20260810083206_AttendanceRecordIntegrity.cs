using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

/// <summary>
/// Compatibility marker for the migration that was applied to the development database
/// while the attendance integrity migration was being prepared. The actual schema work
/// is performed by AttendanceRecordIntegrityV2 immediately after this marker.
/// </summary>
public partial class AttendanceRecordIntegrity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
