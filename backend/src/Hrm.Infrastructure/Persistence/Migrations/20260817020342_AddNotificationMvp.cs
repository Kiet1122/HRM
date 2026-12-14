using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationMvp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notification",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientIdentityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TemplateVersion = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    RouteKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RouteParametersJson = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReadAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notification", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notification_FictionalIdentity_RecipientIdentityId",
                        column: x => x.RecipientIdentityId,
                        principalSchema: "hrm",
                        principalTable: "FictionalIdentity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationOutboxMessage",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    VariablesJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    RouteKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RouteParametersJson = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastFailureCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationOutboxMessage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationOutboxMessage_EmployeeRecord_RecipientEmployeeId",
                        column: x => x.RecipientEmployeeId,
                        principalSchema: "hrm",
                        principalTable: "EmployeeRecord",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationTemplate",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TemplateVersion = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TitleTemplate = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    BodyTemplate = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AllowedVariablesJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationTemplate", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NotificationDelivery",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NotificationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastFailureCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    DeliveredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationDelivery", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationDelivery_Notification_NotificationId",
                        column: x => x.NotificationId,
                        principalSchema: "hrm",
                        principalTable: "Notification",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationDeadLetter",
                schema: "hrm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OutboxMessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FailureCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RetriedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationDeadLetter", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationDeadLetter_NotificationOutboxMessage_OutboxMessageId",
                        column: x => x.OutboxMessageId,
                        principalSchema: "hrm",
                        principalTable: "NotificationOutboxMessage",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notification_EventId_RecipientIdentityId_TemplateCode_TemplateVersion",
                schema: "hrm",
                table: "Notification",
                columns: new[] { "EventId", "RecipientIdentityId", "TemplateCode", "TemplateVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notification_RecipientIdentityId_ArchivedAtUtc_ReadAtUtc_CreatedAtUtc",
                schema: "hrm",
                table: "Notification",
                columns: new[] { "RecipientIdentityId", "ArchivedAtUtc", "ReadAtUtc", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDeadLetter_OutboxMessageId",
                schema: "hrm",
                table: "NotificationDeadLetter",
                column: "OutboxMessageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDelivery_NotificationId_Channel",
                schema: "hrm",
                table: "NotificationDelivery",
                columns: new[] { "NotificationId", "Channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutboxMessage_EventId_RecipientEmployeeId_TemplateCode",
                schema: "hrm",
                table: "NotificationOutboxMessage",
                columns: new[] { "EventId", "RecipientEmployeeId", "TemplateCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutboxMessage_RecipientEmployeeId",
                schema: "hrm",
                table: "NotificationOutboxMessage",
                column: "RecipientEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutboxMessage_Status_NextAttemptAtUtc",
                schema: "hrm",
                table: "NotificationOutboxMessage",
                columns: new[] { "Status", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationTemplate_Code_TemplateVersion",
                schema: "hrm",
                table: "NotificationTemplate",
                columns: new[] { "Code", "TemplateVersion" },
                unique: true);

            migrationBuilder.Sql(
                """
                INSERT INTO [hrm].[NotificationTemplate]
                    ([Id],[Code],[TemplateVersion],[EventType],[TitleTemplate],
                     [BodyTemplate],[AllowedVariablesJson],[Status],[Checksum],[Version])
                VALUES
                    ('d0100000-0000-0000-0000-000000000001','APPROVAL_TASK_ASSIGNED',1,
                     'ApprovalTaskAssigned',N'Có yêu cầu cần xử lý',
                     N'Bạn có {sourceLabel} đang chờ xử lý.',N'["sourceLabel"]',
                     'Published','NOT-MVP-APPROVAL-V1',0),
                    ('d0100000-0000-0000-0000-000000000002','SOURCE_INFORMATION_REQUIRED',1,
                     'InformationRequired',N'Yêu cầu cần bổ sung thông tin',
                     N'{sourceLabel} cần được bổ sung trước khi tiếp tục.',N'["sourceLabel"]',
                     'Published','NOT-MVP-INFORMATION-V1',0),
                    ('d0100000-0000-0000-0000-000000000003','SOURCE_STATUS_UPDATED',1,
                     'SourceStatusUpdated',N'Trạng thái yêu cầu đã thay đổi',
                     N'{sourceLabel} đã được cập nhật trạng thái.',N'["sourceLabel"]',
                     'Published','NOT-MVP-STATUS-V1',0);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationDeadLetter",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "NotificationDelivery",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "NotificationTemplate",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "NotificationOutboxMessage",
                schema: "hrm");

            migrationBuilder.DropTable(
                name: "Notification",
                schema: "hrm");
        }
    }
}
