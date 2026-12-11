using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddQuestRequestsAndAiCallLogs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "insights");

        migrationBuilder.EnsureSchema(
            name: "quests");

        migrationBuilder.CreateTable(
            name: "AiCallLogs",
            schema: "insights",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Purpose = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                PromptVersion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                InputTokens = table.Column<long>(type: "bigint", nullable: false),
                OutputTokens = table.Column<long>(type: "bigint", nullable: false),
                CostUsd = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                LatencyMs = table.Column<long>(type: "bigint", nullable: false),
                Outcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                RejectionCodes = table.Column<string[]>(type: "text[]", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiCallLogs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "QuestRequests",
            schema: "quests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                Interests = table.Column<string[]>(type: "text[]", nullable: false),
                NoticedText = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                UsedFreeText = table.Column<bool>(type: "boolean", nullable: false),
                Sessions = table.Column<int>(type: "integer", nullable: false),
                MinutesPerSession = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                FailureCode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                QuestId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestRequests", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Quests",
            schema: "quests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                QuestRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                AgeBand = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                Interests = table.Column<string[]>(type: "text[]", nullable: false),
                SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                Content = table.Column<string>(type: "jsonb", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Quests", x => x.Id);
                table.ForeignKey(
                    name: "FK_Quests_QuestRequests_QuestRequestId",
                    column: x => x.QuestRequestId,
                    principalSchema: "quests",
                    principalTable: "QuestRequests",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiCallLogs_CreatedAt",
            schema: "insights",
            table: "AiCallLogs",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_QuestRequests_ChildId_CreatedAt",
            schema: "quests",
            table: "QuestRequests",
            columns: ["ChildId", "CreatedAt"]);

        migrationBuilder.CreateIndex(
            name: "IX_QuestRequests_Status",
            schema: "quests",
            table: "QuestRequests",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Quests_FamilyId_ChildId",
            schema: "quests",
            table: "Quests",
            columns: ["FamilyId", "ChildId"]);

        migrationBuilder.CreateIndex(
            name: "IX_Quests_QuestRequestId",
            schema: "quests",
            table: "Quests",
            column: "QuestRequestId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiCallLogs",
            schema: "insights");

        migrationBuilder.DropTable(
            name: "Quests",
            schema: "quests");

        migrationBuilder.DropTable(
            name: "QuestRequests",
            schema: "quests");
    }
}
