using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddQuestLibraryCopies : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ApprovedAt",
            schema: "quests",
            table: "Quests",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "LibrarySourceQuestId",
            schema: "quests",
            table: "Quests",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Quests_ChildId_LibrarySourceQuestId",
            schema: "quests",
            table: "Quests",
            columns: ["ChildId", "LibrarySourceQuestId"],
            unique: true,
            filter: "\"LibrarySourceQuestId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Quests_Status",
            schema: "quests",
            table: "Quests",
            column: "Status");

        // Status is stored as text. Quests approved before this column existed get the best date we have.
        migrationBuilder.Sql(
            "UPDATE quests.\"Quests\" SET \"ApprovedAt\" = COALESCE(\"SentAt\", \"CreatedAt\") WHERE \"Status\" = 'Approved';");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Quests_ChildId_LibrarySourceQuestId",
            schema: "quests",
            table: "Quests");

        migrationBuilder.DropIndex(
            name: "IX_Quests_Status",
            schema: "quests",
            table: "Quests");

        migrationBuilder.DropColumn(
            name: "ApprovedAt",
            schema: "quests",
            table: "Quests");

        migrationBuilder.DropColumn(
            name: "LibrarySourceQuestId",
            schema: "quests",
            table: "Quests");
    }
}
