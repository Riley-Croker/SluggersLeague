using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameDefaultColorCharacters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "characters",
                keyColumn: "id",
                keyValue: 14,
                column: "name",
                value: "Noki");

            migrationBuilder.UpdateData(
                table: "characters",
                keyColumn: "id",
                keyValue: 68,
                column: "name",
                value: "Toad");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "characters",
                keyColumn: "id",
                keyValue: 14,
                column: "name",
                value: "Blue Noki");

            migrationBuilder.UpdateData(
                table: "characters",
                keyColumn: "id",
                keyValue: 68,
                column: "name",
                value: "Red Toad");
        }
    }
}
