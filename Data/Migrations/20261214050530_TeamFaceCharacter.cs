using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class TeamFaceCharacter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "face_character_id",
                table: "teams",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_teams_face_character_id",
                table: "teams",
                column: "face_character_id");

            migrationBuilder.AddForeignKey(
                name: "fk_teams_characters_face_character_id",
                table: "teams",
                column: "face_character_id",
                principalTable: "characters",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_teams_characters_face_character_id",
                table: "teams");

            migrationBuilder.DropIndex(
                name: "ix_teams_face_character_id",
                table: "teams");

            migrationBuilder.DropColumn(
                name: "face_character_id",
                table: "teams");
        }
    }
}
