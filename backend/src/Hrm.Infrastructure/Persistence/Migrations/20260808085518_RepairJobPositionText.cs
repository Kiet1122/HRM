using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RepairJobPositionText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE hrm.JobPosition SET Description = N'Đơn vị' WHERE Description = N'??n v?';");
            migrationBuilder.Sql("UPDATE hrm.JobPosition SET Description = N'Toàn công ty' WHERE Description = N'To?n c?ng ty';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE hrm.JobPosition SET Description = N'??n v?' WHERE Description = N'Đơn vị';");
            migrationBuilder.Sql("UPDATE hrm.JobPosition SET Description = N'To?n c?ng ty' WHERE Description = N'Toàn công ty';");
        }
    }
}
