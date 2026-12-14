using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SluggersLeague.Data.Migrations
{
    /// <inheritdoc />
    public partial class EditorIdsAreUuids : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // common.users ids are UUID text, not numbers. MariaDB won't change a column's type
            // while a foreign key uses it, so the key comes off and goes back on around the change.
            migrationBuilder.DropForeignKey(name: "fk_games_editors_entered_by_user_id", table: "games");

            migrationBuilder.AlterColumn<string>(
                name: "entered_by_user_id",
                table: "games",
                type: "varchar(36)",
                maxLength: 36,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "user_id",
                table: "editors",
                type: "varchar(36)",
                maxLength: 36,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddForeignKey(name: "fk_games_editors_entered_by_user_id", table: "games",
                column: "entered_by_user_id", principalTable: "editors", principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "fk_games_editors_entered_by_user_id", table: "games");

            migrationBuilder.AlterColumn<int>(
                name: "entered_by_user_id",
                table: "games",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(36)",
                oldMaxLength: 36,
                oldNullable: true)
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<int>(
                name: "user_id",
                table: "editors",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(36)",
                oldMaxLength: 36)
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddForeignKey(name: "fk_games_editors_entered_by_user_id", table: "games",
                column: "entered_by_user_id", principalTable: "editors", principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
