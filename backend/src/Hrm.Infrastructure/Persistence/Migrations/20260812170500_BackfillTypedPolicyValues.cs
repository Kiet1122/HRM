using Microsoft.EntityFrameworkCore.Migrations;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260812170500_BackfillTypedPolicyValues")]
public partial class BackfillTypedPolicyValues : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
UPDATE [hrm].[PolicyParameter]
SET [ValueDecimal] = TRY_CONVERT(decimal(18,4), REPLACE([ValueJson], CHAR(34), ''))
WHERE [DataType] = 'decimal' AND [ValueDecimal] IS NULL;

UPDATE [hrm].[PolicyParameter]
SET [ValueBoolean] = CASE LOWER(REPLACE([ValueJson], CHAR(34), ''))
    WHEN 'true' THEN 1
    WHEN 'false' THEN 0
    ELSE NULL
END
WHERE [DataType] = 'boolean' AND [ValueBoolean] IS NULL;

UPDATE [hrm].[PolicyParameter]
SET [ValueDate] = TRY_CONVERT(date, REPLACE([ValueJson], CHAR(34), ''))
WHERE [DataType] = 'date' AND [ValueDate] IS NULL;

UPDATE [hrm].[PolicyParameter]
SET [ValueText] = CASE
    WHEN LEFT([ValueJson], 1) = CHAR(34) AND RIGHT([ValueJson], 1) = CHAR(34)
        THEN SUBSTRING([ValueJson], 2, LEN([ValueJson]) - 2)
    ELSE [ValueJson]
END
WHERE [DataType] IN ('enum', 'text') AND [ValueText] IS NULL;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
UPDATE [hrm].[PolicyParameter]
SET [ValueDecimal] = NULL, [ValueBoolean] = NULL, [ValueDate] = NULL, [ValueText] = NULL;");
    }
}
