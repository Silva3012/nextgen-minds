using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddQuestAssignmentsAndSentAt : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "missions");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "SentAt",
            schema: "quests",
            table: "Quests",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "QuestAssignments",
            schema: "missions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                QuestId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestAssignments", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Quests_FamilyId_Status",
            schema: "quests",
            table: "Quests",
            columns: ["FamilyId", "Status"]);

        migrationBuilder.CreateIndex(
            name: "IX_QuestAssignments_FamilyId_ChildId",
            schema: "missions",
            table: "QuestAssignments",
            columns: ["FamilyId", "ChildId"]);

        migrationBuilder.CreateIndex(
            name: "IX_QuestAssignments_QuestId",
            schema: "missions",
            table: "QuestAssignments",
            column: "QuestId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "QuestAssignments",
            schema: "missions");

        migrationBuilder.DropIndex(
            name: "IX_Quests_FamilyId_Status",
            schema: "quests",
            table: "Quests");

        migrationBuilder.DropColumn(
            name: "SentAt",
            schema: "quests",
            table: "Quests");
    }
}
