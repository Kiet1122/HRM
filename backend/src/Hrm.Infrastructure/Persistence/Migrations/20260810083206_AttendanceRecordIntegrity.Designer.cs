using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260810083206_AttendanceRecordIntegrity")]
partial class AttendanceRecordIntegrity
{
}
