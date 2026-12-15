using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class Lineups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lineup_spots",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    team_id = table.Column<int>(type: "int", nullable: false),
                    batting_order = table.Column<int>(type: "int", nullable: false),
                    position = table.Column<string>(type: "varchar(2)", maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    character_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lineup_spots", x => x.id);
                    table.CheckConstraint("ck_lineup_spots_order", "batting_order BETWEEN 1 AND 9");
                    table.CheckConstraint("ck_lineup_spots_position", "position IN ('P','C','1B','2B','3B','SS','LF','CF','RF')");
                    table.ForeignKey(
                        name: "fk_lineup_spots_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lineup_spots_teams_team_id",
                        column: x => x.team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_lineup_spots_character_id",
                table: "lineup_spots",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "ix_lineup_spots_team_id_batting_order",
                table: "lineup_spots",
                columns: new[] { "team_id", "batting_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lineup_spots_team_id_character_id",
                table: "lineup_spots",
                columns: new[] { "team_id", "character_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lineup_spots_team_id_position",
                table: "lineup_spots",
                columns: new[] { "team_id", "position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lineup_spots");
        }
    }
}
