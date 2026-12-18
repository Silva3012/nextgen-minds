using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddUsageEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "QuestRequestId",
            schema: "insights",
            table: "AiCallLogs",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "UsageEvents",
            schema: "insights",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                ChildId = table.Column<Guid>(type: "uuid", nullable: true),
                Kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UsageEvents", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiCallLogs_QuestRequestId",
            schema: "insights",
            table: "AiCallLogs",
            column: "QuestRequestId");

        migrationBuilder.CreateIndex(
            name: "IX_UsageEvents_FamilyId_OccurredAt",
            schema: "insights",
            table: "UsageEvents",
            columns: ["FamilyId", "OccurredAt"]);

        migrationBuilder.CreateIndex(
            name: "IX_UsageEvents_Kind_OccurredAt",
            schema: "insights",
            table: "UsageEvents",
            columns: ["Kind", "OccurredAt"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UsageEvents",
            schema: "insights");

        migrationBuilder.DropIndex(
            name: "IX_AiCallLogs_QuestRequestId",
            schema: "insights",
            table: "AiCallLogs");

        migrationBuilder.DropColumn(
            name: "QuestRequestId",
            schema: "insights",
            table: "AiCallLogs");
    }
}
