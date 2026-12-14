using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class CharacterRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "character_ratings",
                columns: table => new
                {
                    character_id = table.Column<int>(type: "int", nullable: false),
                    @class = table.Column<string>(name: "class", type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    captain = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    bats = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    throws = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ability = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    trajectory = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    slap_contact = table.Column<int>(type: "int", nullable: false),
                    charge_contact = table.Column<int>(type: "int", nullable: false),
                    slap_power = table.Column<int>(type: "int", nullable: false),
                    charge_power = table.Column<int>(type: "int", nullable: false),
                    bunting = table.Column<int>(type: "int", nullable: false),
                    speed = table.Column<int>(type: "int", nullable: false),
                    throw_speed = table.Column<int>(type: "int", nullable: false),
                    fielding = table.Column<int>(type: "int", nullable: false),
                    fastball_speed = table.Column<int>(type: "int", nullable: false),
                    curveball_speed = table.Column<int>(type: "int", nullable: false),
                    curve = table.Column<int>(type: "int", nullable: false),
                    stamina = table.Column<int>(type: "int", nullable: false),
                    weight = table.Column<int>(type: "int", nullable: false),
                    hitbox_width = table.Column<int>(type: "int", nullable: false),
                    hitbox_height = table.Column<int>(type: "int", nullable: false),
                    star_swing = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    star_pitch = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    chemistry_family = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    good_chemistry = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    bad_chemistry = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_character_ratings", x => x.character_id);
                    table.ForeignKey(
                        name: "fk_character_ratings_characters_character_id",
                        column: x => x.character_id,
                        principalTable: "characters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "character_ratings");
        }
    }
}
