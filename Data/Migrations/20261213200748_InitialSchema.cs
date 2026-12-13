using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "characters",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    speed = table.Column<int>(type: "int", nullable: true),
                    is_custom = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_characters", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "editors",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    role = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_editors", x => x.user_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "fields",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fields", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "owners",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_owners", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "seasons",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    number = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    innings_per_game = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_seasons", x => x.id);
                    table.CheckConstraint("ck_seasons_innings_positive", "innings_per_game > 0");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "character_aliases",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    character_id = table.Column<int>(type: "int", nullable: false),
                    alias = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_character_aliases", x => x.id);
                    table.ForeignKey(
                        name: "fk_character_aliases_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "teams",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    owner_id = table.Column<int>(type: "int", nullable: true),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    division = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    league = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    home_field_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_teams", x => x.id);
                    table.ForeignKey(
                        name: "fk_teams_fields_home_field_id",
                        column: x => x.home_field_id,
                        principalTable: "fields",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_teams_owners_owner_id",
                        column: x => x.owner_id,
                        principalTable: "owners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_teams_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "games",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    week = table.Column<int>(type: "int", nullable: true),
                    stage = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    playoff_round = table.Column<string>(type: "varchar(25)", maxLength: 25, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    series_game_number = table.Column<int>(type: "int", nullable: true),
                    home_team_id = table.Column<int>(type: "int", nullable: false),
                    away_team_id = table.Column<int>(type: "int", nullable: false),
                    field_id = table.Column<int>(type: "int", nullable: true),
                    time_of_day = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    played_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    entered_by_user_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_games", x => x.id);
                    table.CheckConstraint("ck_games_playoff_fields", "(stage = 'Playoffs') = (playoff_round IS NOT NULL) AND (stage = 'Playoffs') = (series_game_number IS NOT NULL)");
                    table.CheckConstraint("ck_games_series_game_number", "series_game_number BETWEEN 1 AND 3");
                    table.CheckConstraint("ck_games_two_teams", "home_team_id <> away_team_id");
                    table.ForeignKey(
                        name: "fk_games_editors_entered_by_user_id",
                        column: x => x.entered_by_user_id,
                        principalTable: "editors",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_games_fields_field_id",
                        column: x => x.field_id,
                        principalTable: "fields",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_games_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_games_teams_away_team_id",
                        column: x => x.away_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_games_teams_home_team_id",
                        column: x => x.home_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "roster_moves",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    character_id = table.Column<int>(type: "int", nullable: false),
                    type = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    from_team_id = table.Column<int>(type: "int", nullable: true),
                    to_team_id = table.Column<int>(type: "int", nullable: true),
                    week = table.Column<int>(type: "int", nullable: true),
                    date = table.Column<DateOnly>(type: "date", nullable: true),
                    draft_round = table.Column<int>(type: "int", nullable: true),
                    draft_pick = table.Column<int>(type: "int", nullable: true),
                    trade_group_id = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roster_moves", x => x.id);
                    table.CheckConstraint("ck_roster_moves_draft_fields", "(type = 'Draft') = (draft_round IS NOT NULL)");
                    table.CheckConstraint("ck_roster_moves_has_a_team", "from_team_id IS NOT NULL OR to_team_id IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_roster_moves_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_roster_moves_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_roster_moves_teams_from_team_id",
                        column: x => x.from_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_roster_moves_teams_to_team_id",
                        column: x => x.to_team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "stat_lines",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    game_id = table.Column<int>(type: "int", nullable: true),
                    season_id = table.Column<int>(type: "int", nullable: false),
                    team_id = table.Column<int>(type: "int", nullable: false),
                    character_id = table.Column<int>(type: "int", nullable: false),
                    position = table.Column<string>(type: "varchar(2)", maxLength: 2, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_season_summary = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    at_bats = table.Column<int>(type: "int", nullable: false),
                    hits = table.Column<int>(type: "int", nullable: false),
                    doubles = table.Column<int>(type: "int", nullable: false),
                    triples = table.Column<int>(type: "int", nullable: false),
                    home_runs = table.Column<int>(type: "int", nullable: false),
                    runs = table.Column<int>(type: "int", nullable: false),
                    runs_batted_in = table.Column<int>(type: "int", nullable: false),
                    walks = table.Column<int>(type: "int", nullable: false),
                    strikeouts = table.Column<int>(type: "int", nullable: false),
                    grounded_into_double_plays = table.Column<int>(type: "int", nullable: false),
                    outs_pitched = table.Column<int>(type: "int", nullable: false),
                    earned_runs = table.Column<int>(type: "int", nullable: false),
                    walks_hits_allowed = table.Column<int>(type: "int", nullable: false),
                    pitching_strikeouts = table.Column<int>(type: "int", nullable: false),
                    is_winning_pitcher = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_losing_pitcher = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    double_plays = table.Column<int>(type: "int", nullable: false),
                    triple_plays = table.Column<int>(type: "int", nullable: false),
                    errors = table.Column<int>(type: "int", nullable: false),
                    buddy_jumps = table.Column<int>(type: "int", nullable: false),
                    assists = table.Column<int>(type: "int", nullable: false),
                    item_errors = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stat_lines", x => x.id);
                    table.CheckConstraint("ck_stat_lines_hits", "hits <= at_bats AND doubles + triples + home_runs <= hits");
                    table.CheckConstraint("ck_stat_lines_not_negative", "at_bats >= 0 AND hits >= 0 AND doubles >= 0 AND triples >= 0 AND home_runs >= 0 AND runs >= 0 AND runs_batted_in >= 0 AND walks >= 0 AND strikeouts >= 0 AND grounded_into_double_plays >= 0 AND outs_pitched >= 0 AND earned_runs >= 0 AND walks_hits_allowed >= 0 AND pitching_strikeouts >= 0 AND double_plays >= 0 AND triple_plays >= 0 AND errors >= 0 AND buddy_jumps >= 0 AND assists >= 0 AND item_errors >= 0");
                    table.CheckConstraint("ck_stat_lines_one_decision", "NOT (is_winning_pitcher AND is_losing_pitcher)");
                    table.CheckConstraint("ck_stat_lines_position", "position IN ('P','SP','C','1B','2B','3B','SS','LF','CF','RF')");
                    table.CheckConstraint("ck_stat_lines_summary_has_no_game", "(game_id IS NULL) = is_season_summary");
                    table.ForeignKey(
                        name: "fk_stat_lines_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stat_lines_games_game_id",
                        column: x => x.game_id,
                        principalTable: "games",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stat_lines_seasons_season_id",
                        column: x => x.season_id,
                        principalTable: "seasons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stat_lines_teams_team_id",
                        column: x => x.team_id,
                        principalTable: "teams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "characters",
                columns: new[] { "id", "is_custom", "name", "speed" },
                values: new object[,]
                {
                    { 1, false, "Baby Daisy", 60 },
                    { 2, false, "Baby DK", 40 },
                    { 3, false, "Baby Luigi", 80 },
                    { 4, false, "Baby Mario", 80 },
                    { 5, false, "Baby Peach", 60 },
                    { 6, false, "Birdo", 50 },
                    { 7, false, "Black Mii", null },
                    { 8, false, "Black Yoshi", null },
                    { 9, false, "Blooper", 50 },
                    { 10, false, "Blue Dry Bones", 50 },
                    { 11, false, "Blue Kritter", 35 },
                    { 12, false, "Blue Magikoopa", 20 },
                    { 13, false, "Blue Mii", 60 },
                    { 14, false, "Blue Noki", 70 },
                    { 15, false, "Blue Pianta", 20 },
                    { 16, false, "Blue Shy Guy", 45 },
                    { 17, false, "Blue Toad", 70 },
                    { 18, false, "Blue Yoshi", 80 },
                    { 19, false, "Boo", 44 },
                    { 20, false, "Boomerang Bro", 30 },
                    { 21, false, "Bowser", 29 },
                    { 22, false, "Bowser Jr.", 70 },
                    { 23, false, "Brown Kritter", 40 },
                    { 24, false, "Brown Mii", null },
                    { 25, false, "Daisy", 50 },
                    { 26, false, "Dark Bones", 50 },
                    { 27, false, "Diddy Kong", 65 },
                    { 28, false, "Dixie Kong", 72 },
                    { 29, false, "Donkey Kong", 20 },
                    { 30, false, "Dry Bones", 50 },
                    { 31, false, "Fire Bro", 30 },
                    { 32, false, "Funky Kong", 30 },
                    { 33, false, "Goomba", 40 },
                    { 34, false, "Green Dry Bones", 57 },
                    { 35, false, "Green Koopa", 64 },
                    { 36, false, "Green Magikoopa", 25 },
                    { 37, false, "Green Mii", 60 },
                    { 38, false, "Green Noki", 70 },
                    { 39, false, "Green Parakoopa", 52 },
                    { 40, false, "Green Shy Guy", 55 },
                    { 41, false, "Green Toad", 70 },
                    { 42, false, "Grey Shy Guy", 45 },
                    { 43, false, "Hammer Bro", 30 },
                    { 44, false, "King Boo", 40 },
                    { 45, false, "King K. Rool", 10 },
                    { 46, false, "Kritter", 35 },
                    { 47, false, "Light Blue Mii", null },
                    { 48, false, "Light Blue Yoshi", 80 },
                    { 49, false, "Light Green Mii", null },
                    { 50, false, "Luigi", 70 },
                    { 51, false, "Mario", 70 },
                    { 52, false, "Monty Mole", 70 },
                    { 53, false, "Orange Mii", null },
                    { 54, false, "Paragoomba", 50 },
                    { 55, false, "Peach", 50 },
                    { 56, false, "Petey Piranha", 20 },
                    { 57, false, "Pink Mii", null },
                    { 58, false, "Pink Yoshi", 85 },
                    { 59, false, "Purple Mii", 60 },
                    { 60, false, "Purple Toad", 70 },
                    { 61, false, "Red Koopa", 64 },
                    { 62, false, "Red Kritter", 35 },
                    { 63, false, "Red Magikoopa", 14 },
                    { 64, false, "Red Mii", null },
                    { 65, false, "Red Noki", 70 },
                    { 66, false, "Red Parakoopa", 52 },
                    { 67, false, "Red Pianta", 20 },
                    { 68, false, "Red Toad", 70 },
                    { 69, false, "Red Yoshi", 80 },
                    { 70, false, "Shy Guy", 45 },
                    { 71, false, "Tiny Kong", 55 },
                    { 72, false, "Toadette", 80 },
                    { 73, false, "Toadsworth", 35 },
                    { 74, false, "Waluigi", 50 },
                    { 75, false, "Wario", 40 },
                    { 76, false, "White Mii", null },
                    { 77, false, "White Yoshi", null },
                    { 78, false, "Wiggler", 75 },
                    { 79, false, "Yellow Magikoopa", 20 },
                    { 80, false, "Yellow Mii", 60 },
                    { 81, false, "Yellow Pianta", 25 },
                    { 82, false, "Yellow Shy Guy", 55 },
                    { 83, false, "Yellow Toad", 70 },
                    { 84, false, "Yellow Yoshi", 75 },
                    { 85, false, "Yoshi", 90 }
                });

            migrationBuilder.InsertData(
                table: "fields",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Mario Stadium" },
                    { 2, "Peach Ice Garden" },
                    { 3, "Daisy Cruiser" },
                    { 4, "Yoshi Park" },
                    { 5, "Wario City" },
                    { 6, "DK Jungle" }
                });

            migrationBuilder.InsertData(
                table: "owners",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Bear" },
                    { 2, "Beau" },
                    { 3, "Brett" },
                    { 4, "Caleb" },
                    { 5, "Griffin" },
                    { 6, "Isaiah" },
                    { 7, "Jack" },
                    { 8, "Masyn" },
                    { 9, "Riley" },
                    { 10, "Ryan" }
                });

            migrationBuilder.InsertData(
                table: "seasons",
                columns: new[] { "id", "innings_per_game", "number", "status" },
                values: new object[,]
                {
                    { 1, 7, 1, "Complete" },
                    { 2, 7, 2, "Complete" },
                    { 3, 7, 3, "Drafting" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_character_aliases_alias",
                table: "character_aliases",
                column: "alias",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_character_aliases_character_id",
                table: "character_aliases",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "ix_characters_name",
                table: "characters",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_fields_name",
                table: "fields",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_games_away_team_id",
                table: "games",
                column: "away_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_games_entered_by_user_id",
                table: "games",
                column: "entered_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_games_field_id",
                table: "games",
                column: "field_id");

            migrationBuilder.CreateIndex(
                name: "ix_games_home_team_id",
                table: "games",
                column: "home_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_games_season_id_week",
                table: "games",
                columns: new[] { "season_id", "week" });

            migrationBuilder.CreateIndex(
                name: "ix_owners_name",
                table: "owners",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roster_moves_character_id",
                table: "roster_moves",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "ix_roster_moves_from_team_id",
                table: "roster_moves",
                column: "from_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_roster_moves_season_id_character_id",
                table: "roster_moves",
                columns: new[] { "season_id", "character_id" });

            migrationBuilder.CreateIndex(
                name: "ix_roster_moves_to_team_id",
                table: "roster_moves",
                column: "to_team_id");

            migrationBuilder.CreateIndex(
                name: "ix_seasons_number",
                table: "seasons",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stat_lines_character_id_season_id",
                table: "stat_lines",
                columns: new[] { "character_id", "season_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stat_lines_game_id_character_id",
                table: "stat_lines",
                columns: new[] { "game_id", "character_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stat_lines_season_id",
                table: "stat_lines",
                column: "season_id");

            migrationBuilder.CreateIndex(
                name: "ix_stat_lines_team_id_season_id",
                table: "stat_lines",
                columns: new[] { "team_id", "season_id" });

            migrationBuilder.CreateIndex(
                name: "ix_teams_home_field_id",
                table: "teams",
                column: "home_field_id");

            migrationBuilder.CreateIndex(
                name: "ix_teams_owner_id",
                table: "teams",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_teams_season_id_name",
                table: "teams",
                columns: new[] { "season_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "character_aliases");

            migrationBuilder.DropTable(
                name: "roster_moves");

            migrationBuilder.DropTable(
                name: "stat_lines");

            migrationBuilder.DropTable(
                name: "characters");

            migrationBuilder.DropTable(
                name: "games");

            migrationBuilder.DropTable(
                name: "editors");

            migrationBuilder.DropTable(
                name: "teams");

            migrationBuilder.DropTable(
                name: "fields");

            migrationBuilder.DropTable(
                name: "owners");

            migrationBuilder.DropTable(
                name: "seasons");
        }
    }
}
