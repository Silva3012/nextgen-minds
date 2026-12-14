using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddMissionProgress : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CompletedAt",
            schema: "missions",
            table: "QuestAssignments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "MissionProgress",
            schema: "missions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                MissionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MissionProgress", x => x.Id);
                table.ForeignKey(
                    name: "FK_MissionProgress_QuestAssignments_AssignmentId",
                    column: x => x.AssignmentId,
                    principalSchema: "missions",
                    principalTable: "QuestAssignments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MissionProgress_AssignmentId_MissionKey",
            schema: "missions",
            table: "MissionProgress",
            columns: ["AssignmentId", "MissionKey"],
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MissionProgress",
            schema: "missions");

        migrationBuilder.DropColumn(
            name: "CompletedAt",
            schema: "missions",
            table: "QuestAssignments");
    }
}
