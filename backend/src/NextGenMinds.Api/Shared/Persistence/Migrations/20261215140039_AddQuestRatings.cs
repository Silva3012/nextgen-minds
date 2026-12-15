using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddQuestRatings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "QuestRatings",
            schema: "quests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                QuestId = table.Column<Guid>(type: "uuid", nullable: false),
                RatedQuestId = table.Column<Guid>(type: "uuid", nullable: false),
                Stars = table.Column<int>(type: "integer", nullable: false),
                Comment = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RatedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestRatings", x => x.Id);
                table.CheckConstraint("CK_QuestRatings_Stars", "\"Stars\" BETWEEN 1 AND 5");
            });

        migrationBuilder.CreateIndex(
            name: "IX_QuestRatings_FamilyId_QuestId",
            schema: "quests",
            table: "QuestRatings",
            columns: ["FamilyId", "QuestId"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_QuestRatings_RatedQuestId",
            schema: "quests",
            table: "QuestRatings",
            column: "RatedQuestId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "QuestRatings",
            schema: "quests");
    }
}
