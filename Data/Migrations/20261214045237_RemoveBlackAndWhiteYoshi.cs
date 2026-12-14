using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveBlackAndWhiteYoshi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "characters",
                keyColumn: "id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "characters",
                keyColumn: "id",
                keyValue: 77);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "characters",
                columns: new[] { "id", "is_custom", "name", "speed" },
                values: new object[,]
                {
                    { 8, false, "Black Yoshi", null },
                    { 77, false, "White Yoshi", null }
                });
        }
    }
}
