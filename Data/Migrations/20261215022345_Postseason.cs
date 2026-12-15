using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class Postseason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "award_votes",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    award = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    character_id = table.Column<int>(type: "int", nullable: false),
                    team_id = table.Column<int>(type: "int", nullable: true),
                    place = table.Column<int>(type: "int", nullable: false),
                    points = table.Column<int>(type: "int", nullable: false),
                    first_place_votes = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_award_votes", x => x.id);
                    table.CheckConstraint("ck_award_votes_numbers", "place >= 1 AND points >= 0 AND (first_place_votes IS NULL OR first_place_votes >= 0)");
                    table.ForeignKey(
                        name: "fk_award_votes_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_award_votes_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_award_votes_teams_team_id",
                        column: x => x.team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "playoff_series",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    round = table.Column<string>(type: "varchar(25)", maxLength: 25, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    division = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    higher_seed_team_id = table.Column<int>(type: "int", nullable: false),
                    lower_seed_team_id = table.Column<int>(type: "int", nullable: false),
                    winner_team_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_playoff_series", x => x.id);
                    table.CheckConstraint("ck_playoff_series_division", "(round = 'Championship') = (division IS NULL)");
                    table.CheckConstraint("ck_playoff_series_two_teams", "higher_seed_team_id <> lower_seed_team_id");
                    table.CheckConstraint("ck_playoff_series_winner", "winner_team_id IS NULL OR winner_team_id IN (higher_seed_team_id, lower_seed_team_id)");
                    table.ForeignKey(
                        name: "fk_playoff_series_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_playoff_series_teams_higher_seed_team_id",
                        column: x => x.higher_seed_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_playoff_series_teams_lower_seed_team_id",
                        column: x => x.lower_seed_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_playoff_series_teams_winner_team_id",
                        column: x => x.winner_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_award_votes_character_id",
                table: "award_votes",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "ix_award_votes_season_id_award_character_id",
                table: "award_votes",
                columns: new[] { "season_id", "award", "character_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_award_votes_team_id",
                table: "award_votes",
                column: "team_id");

            migrationBuilder.CreateIndex(
                name: "ix_playoff_series_higher_seed_team_id",
                table: "playoff_series",
                column: "higher_seed_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_playoff_series_lower_seed_team_id",
                table: "playoff_series",
                column: "lower_seed_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_playoff_series_season_id_round_division",
                table: "playoff_series",
                columns: new[] { "season_id", "round", "division" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_playoff_series_winner_team_id",
                table: "playoff_series",
                column: "winner_team_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "award_votes");

            migrationBuilder.DropTable(
                name: "playoff_series");
        }
    }
}
