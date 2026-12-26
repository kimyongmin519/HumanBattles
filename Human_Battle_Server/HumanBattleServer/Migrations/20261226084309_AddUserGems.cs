using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HumanBattleServer.Migrations
{
    /// <inheritdoc />
    public partial class AddUserGems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Gems",
                table: "Users",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Gems",
                table: "Users");
        }
    }
}
