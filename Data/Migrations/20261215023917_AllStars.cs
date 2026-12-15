using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class AllStars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "all_stars",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    division = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    position = table.Column<string>(type: "varchar(2)", maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    character_id = table.Column<int>(type: "int", nullable: false),
                    team_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_all_stars", x => x.id);
                    table.CheckConstraint("ck_all_stars_position", "position IN ('P','C','1B','2B','3B','SS','LF','CF','RF')");
                    table.ForeignKey(
                        name: "fk_all_stars_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_all_stars_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_all_stars_teams_team_id",
                        column: x => x.team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_all_stars_character_id",
                table: "all_stars",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "ix_all_stars_season_id_character_id",
                table: "all_stars",
                columns: new[] { "season_id", "character_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_all_stars_season_id_division_position",
                table: "all_stars",
                columns: new[] { "season_id", "division", "position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_all_stars_team_id",
                table: "all_stars",
                column: "team_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "all_stars");
        }
    }
}
