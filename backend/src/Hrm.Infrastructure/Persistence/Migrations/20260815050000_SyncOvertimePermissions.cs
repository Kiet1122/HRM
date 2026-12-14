using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Hrm.Infrastructure.Persistence;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20260815050000_SyncOvertimePermissions")]
public partial class SyncOvertimePermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [hrm].[FictionalIdentity])
BEGIN
INSERT INTO [hrm].[PermissionCatalogEntry] ([Id],[CanonicalCode],[Lifecycle],[CapabilityId],[CatalogVersion])
SELECT v.Id,v.Code,1,N'CAP-REQ-005',N'core-v1'
FROM (VALUES
 (CONVERT(uniqueidentifier,'fb0d05c3-940a-369c-da8e-21bf15c1ab10'),N'overtime.view_scope'),
 (CONVERT(uniqueidentifier,'a1475ef7-9879-93cf-0387-a8c70bc81237'),N'overtime.create_for_report'),
 (CONVERT(uniqueidentifier,'0f2a1554-1af9-6f24-ab75-fa07c75d9222'),N'overtime.submit'),
 (CONVERT(uniqueidentifier,'9c749261-6d7b-84f0-42cb-28a2e74cde20'),N'overtime.approve_hr'),
 (CONVERT(uniqueidentifier,'5190c0c9-fb31-c312-adc4-3a6406e07602'),N'overtime.view_history'),
 (CONVERT(uniqueidentifier,'1ccad097-ea51-6088-bb6d-f3a850c7e001'),N'overtime.add_information')
) v(Id,Code)
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[PermissionCatalogEntry] p WHERE p.CanonicalCode=v.Code);

INSERT INTO [hrm].[PermissionProfileEntry] ([Id],[ProfileId],[PermissionId])
SELECT v.EntryId,v.ProfileId,p.Id
FROM (VALUES
 (CONVERT(uniqueidentifier,'a8bae721-6b1c-d169-26d7-494451c6ff32'),CONVERT(uniqueidentifier,'a8c553a6-abea-0293-dde9-c61fda222425'),N'overtime.view_scope'),
 (CONVERT(uniqueidentifier,'108dac74-4ad9-838f-0a41-3f98124a0194'),CONVERT(uniqueidentifier,'a8c553a6-abea-0293-dde9-c61fda222425'),N'overtime.create_for_report'),
 (CONVERT(uniqueidentifier,'9ee2c261-d185-4c06-24b6-adc6ba868c09'),CONVERT(uniqueidentifier,'a8c553a6-abea-0293-dde9-c61fda222425'),N'overtime.submit'),
 (CONVERT(uniqueidentifier,'3b00bd5c-8639-b599-4b2e-3c8dd50ae2c2'),CONVERT(uniqueidentifier,'a8c553a6-abea-0293-dde9-c61fda222425'),N'overtime.view_history'),
 (CONVERT(uniqueidentifier,'94a4fe5f-c6a5-6096-eea5-ce245f71d57a'),CONVERT(uniqueidentifier,'6077b9a6-bafa-3eb1-6fff-49124fd9181a'),N'overtime.view_scope'),
 (CONVERT(uniqueidentifier,'6cbcced6-140d-642a-22a2-2b24285a27dd'),CONVERT(uniqueidentifier,'6077b9a6-bafa-3eb1-6fff-49124fd9181a'),N'overtime.approve_hr'),
 (CONVERT(uniqueidentifier,'794826cc-0520-bb47-0fe4-35aae98117cd'),CONVERT(uniqueidentifier,'6077b9a6-bafa-3eb1-6fff-49124fd9181a'),N'overtime.view_history'),
 (CONVERT(uniqueidentifier,'12306860-43b1-0786-6d4d-7dbf163c2fb5'),CONVERT(uniqueidentifier,'6077b9a6-bafa-3eb1-6fff-49124fd9181a'),N'overtime.add_information')
) v(EntryId,ProfileId,Code)
JOIN [hrm].[PermissionProfile] profile ON profile.Id=v.ProfileId
JOIN [hrm].[PermissionCatalogEntry] p ON p.CanonicalCode=v.Code
WHERE NOT EXISTS (SELECT 1 FROM [hrm].[PermissionProfileEntry] e WHERE e.ProfileId=v.ProfileId AND e.PermissionId=p.Id);
END");
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
