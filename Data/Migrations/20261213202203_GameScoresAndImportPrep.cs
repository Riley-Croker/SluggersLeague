using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class GameScoresAndImportPrep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_roster_moves_draft_fields",
                table: "roster_moves");

            migrationBuilder.AddColumn<int>(
                name: "away_score",
                table: "games",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "home_score",
                table: "games",
                type: "int",
                nullable: true);

            migrationBuilder.InsertData(
                table: "character_aliases",
                columns: new[] { "id", "alias", "character_id" },
                values: new object[,]
                {
                    { 1, "Bowser Junior", 22 },
                    { 2, "Bowser Jr", 22 },
                    { 3, "DK", 29 },
                    { 4, "Petey Pirhana", 56 },
                    { 5, "Blue Noki", 14 },
                    { 6, "Red Shy Guy", 70 },
                    { 7, "Red Toad", 68 }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_roster_moves_draft_fields",
                table: "roster_moves",
                sql: "type = 'Draft' OR (draft_round IS NULL AND draft_pick IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_games_score",
                table: "games",
                sql: "(home_score IS NULL) = (away_score IS NULL) AND (home_score IS NULL OR (home_score >= 0 AND away_score >= 0 AND home_score <> away_score))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_roster_moves_draft_fields",
                table: "roster_moves");

            migrationBuilder.DropCheckConstraint(
                name: "ck_games_score",
                table: "games");

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "character_aliases",
                keyColumn: "id",
                keyValue: 7);

            migrationBuilder.DropColumn(
                name: "away_score",
                table: "games");

            migrationBuilder.DropColumn(
                name: "home_score",
                table: "games");

            migrationBuilder.AddCheckConstraint(
                name: "ck_roster_moves_draft_fields",
                table: "roster_moves",
                sql: "(type = 'Draft') = (draft_round IS NOT NULL)");
        }
    }
}
