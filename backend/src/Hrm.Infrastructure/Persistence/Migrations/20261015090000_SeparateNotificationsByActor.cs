using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hrm.Infrastructure.Persistence.Migrations;

[DbContext(typeof(HrmDbContext))]
[Migration("20261015090000_SeparateNotificationsByActor")]
public sealed class SeparateNotificationsByActor : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AudienceActor", schema: "hrm", table: "Notification",
            type: "nvarchar(16)", maxLength: 16, nullable: false,
            defaultValue: "Employee");
        migrationBuilder.AddColumn<string>(
            name: "AudienceActor", schema: "hrm", table: "NotificationOutboxMessage",
            type: "nvarchar(16)", maxLength: 16, nullable: false,
            defaultValue: "Employee");

        migrationBuilder.Sql(
            """
            UPDATE [hrm].[Notification]
            SET [AudienceActor] = CASE
                WHEN [RouteKey] = N'ApprovalInbox'
                    AND JSON_VALUE([RouteParametersJson], '$.stage') = N'ManagerReview' THEN N'Manager'
                WHEN [RouteKey] = N'ApprovalInbox' THEN N'HR'
                ELSE N'Employee' END;

            UPDATE [hrm].[NotificationOutboxMessage]
            SET [AudienceActor] = CASE
                WHEN [RouteKey] = N'ApprovalInbox'
                    AND JSON_VALUE([RouteParametersJson], '$.stage') = N'ManagerReview' THEN N'Manager'
                WHEN [RouteKey] = N'ApprovalInbox' THEN N'HR'
                ELSE N'Employee' END;
            """);

        migrationBuilder.DropIndex(
            name: "IX_Notification_EventId_RecipientIdentityId_TemplateCode_TemplateVersion",
            schema: "hrm", table: "Notification");
        migrationBuilder.DropIndex(
            name: "IX_Notification_RecipientIdentityId_ArchivedAtUtc_ReadAtUtc_CreatedAtUtc",
            schema: "hrm", table: "Notification");
        migrationBuilder.DropIndex(
            name: "IX_NotificationOutboxMessage_EventId_RecipientEmployeeId_TemplateCode",
            schema: "hrm", table: "NotificationOutboxMessage");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Notification_AudienceActor", schema: "hrm", table: "Notification",
            sql: "[AudienceActor] IN ('Employee','Manager','HR','Director','Admin')");
        migrationBuilder.AddCheckConstraint(
            name: "CK_NotificationOutboxMessage_AudienceActor", schema: "hrm", table: "NotificationOutboxMessage",
            sql: "[AudienceActor] IN ('Employee','Manager','HR','Director','Admin')");
        migrationBuilder.CreateIndex(
            name: "IX_Notification_EventId_RecipientIdentityId_AudienceActor_TemplateCode_TemplateVersion",
            schema: "hrm", table: "Notification",
            columns: new[] { "EventId", "RecipientIdentityId", "AudienceActor", "TemplateCode", "TemplateVersion" },
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_Notification_RecipientIdentityId_AudienceActor_ArchivedAtUtc_ReadAtUtc_CreatedAtUtc",
            schema: "hrm", table: "Notification",
            columns: new[] { "RecipientIdentityId", "AudienceActor", "ArchivedAtUtc", "ReadAtUtc", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(
            name: "IX_NotificationOutboxMessage_EventId_RecipientEmployeeId_AudienceActor_TemplateCode",
            schema: "hrm", table: "NotificationOutboxMessage",
            columns: new[] { "EventId", "RecipientEmployeeId", "AudienceActor", "TemplateCode" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("CK_Notification_AudienceActor", "Notification", "hrm");
        migrationBuilder.DropCheckConstraint("CK_NotificationOutboxMessage_AudienceActor", "NotificationOutboxMessage", "hrm");
        migrationBuilder.DropIndex("IX_Notification_EventId_RecipientIdentityId_AudienceActor_TemplateCode_TemplateVersion", "Notification", "hrm");
        migrationBuilder.DropIndex("IX_Notification_RecipientIdentityId_AudienceActor_ArchivedAtUtc_ReadAtUtc_CreatedAtUtc", "Notification", "hrm");
        migrationBuilder.DropIndex("IX_NotificationOutboxMessage_EventId_RecipientEmployeeId_AudienceActor_TemplateCode", "NotificationOutboxMessage", "hrm");
        migrationBuilder.CreateIndex("IX_Notification_EventId_RecipientIdentityId_TemplateCode_TemplateVersion", "Notification", new[] { "EventId", "RecipientIdentityId", "TemplateCode", "TemplateVersion" }, "hrm", unique: true);
        migrationBuilder.CreateIndex("IX_Notification_RecipientIdentityId_ArchivedAtUtc_ReadAtUtc_CreatedAtUtc", "Notification", new[] { "RecipientIdentityId", "ArchivedAtUtc", "ReadAtUtc", "CreatedAtUtc" }, "hrm");
        migrationBuilder.CreateIndex("IX_NotificationOutboxMessage_EventId_RecipientEmployeeId_TemplateCode", "NotificationOutboxMessage", new[] { "EventId", "RecipientEmployeeId", "TemplateCode" }, "hrm", unique: true);
        migrationBuilder.DropColumn("AudienceActor", "Notification", "hrm");
        migrationBuilder.DropColumn("AudienceActor", "NotificationOutboxMessage", "hrm");
    }
}
