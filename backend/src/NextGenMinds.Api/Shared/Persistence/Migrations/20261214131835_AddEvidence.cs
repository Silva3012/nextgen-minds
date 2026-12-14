using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextGenMinds.Api.Shared.Persistence.Migrations;

/// <inheritdoc />
public partial class AddEvidence : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "portfolio");

        migrationBuilder.CreateTable(
            name: "Evidence",
            schema: "portfolio",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                ChildId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                MissionKey = table.Column<string>(type: "text", nullable: false),
                Kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                BlobName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Evidence", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Reflections",
            schema: "portfolio",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                MissionKey = table.Column<string>(type: "text", nullable: false),
                Text = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reflections", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Evidence_AssignmentId_MissionKey",
            schema: "portfolio",
            table: "Evidence",
            columns: ["AssignmentId", "MissionKey"]);

        migrationBuilder.CreateIndex(
            name: "IX_Evidence_FamilyId_ChildId",
            schema: "portfolio",
            table: "Evidence",
            columns: ["FamilyId", "ChildId"]);

        migrationBuilder.CreateIndex(
            name: "IX_Reflections_AssignmentId_MissionKey",
            schema: "portfolio",
            table: "Reflections",
            columns: ["AssignmentId", "MissionKey"],
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Evidence",
            schema: "portfolio");

        migrationBuilder.DropTable(
            name: "Reflections",
            schema: "portfolio");
    }
}
