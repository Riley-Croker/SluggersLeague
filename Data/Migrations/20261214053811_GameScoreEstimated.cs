using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class GameScoreEstimated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_score_estimated",
                table: "games",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_score_estimated",
                table: "games");
        }
    }
}
