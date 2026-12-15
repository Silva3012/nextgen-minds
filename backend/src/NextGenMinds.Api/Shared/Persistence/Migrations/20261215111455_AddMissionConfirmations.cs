using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMissionConfirmations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MissionConfirmations",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    MissionKey = table.Column<string>(type: "text", nullable: false),
                    Pillar = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConfirmedByUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MissionConfirmations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MissionConfirmations_AssignmentId_MissionKey",
                schema: "portfolio",
                table: "MissionConfirmations",
                columns: new[] { "AssignmentId", "MissionKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MissionConfirmations_FamilyId_ChildId",
                schema: "portfolio",
                table: "MissionConfirmations",
                columns: new[] { "FamilyId", "ChildId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MissionConfirmations",
                schema: "portfolio");
        }
    }
}
