using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddChildren : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Children",
            schema: "families",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                DisplayName = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                NormalizedDisplayName = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Avatar = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                AgeBand = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                PinHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Children", x => x.Id);
                table.ForeignKey(
                    name: "FK_Children_Families_FamilyId",
                    column: x => x.FamilyId,
                    principalSchema: "families",
                    principalTable: "Families",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Children_FamilyId_NormalizedDisplayName",
            schema: "families",
            table: "Children",
            columns: new[] { "FamilyId", "NormalizedDisplayName" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Children",
            schema: "families");
    }
}
