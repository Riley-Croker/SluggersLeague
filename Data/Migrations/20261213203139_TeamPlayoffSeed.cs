using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class TeamPlayoffSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "playoff_seed",
                table: "teams",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_teams_playoff_seed",
                table: "teams",
                sql: "playoff_seed >= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_teams_playoff_seed",
                table: "teams");

            migrationBuilder.DropColumn(
                name: "playoff_seed",
                table: "teams");
        }
    }
}
