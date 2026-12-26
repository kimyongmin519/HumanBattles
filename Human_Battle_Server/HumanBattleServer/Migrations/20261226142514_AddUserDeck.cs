using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HumanBattleServer.Migrations
{
    /// <inheritdoc />
    public partial class AddUserDeck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DeckRevision",
                table: "Users",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.CreateTable(
                name: "UserDeckSlots",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    UnitDefinitionId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserDeckSlots", x => new { x.UserId, x.Position });
                    table.CheckConstraint("CK_UserDeckSlots_Position", "`Position` BETWEEN 0 AND 2");
                    table.ForeignKey(
                        name: "FK_UserDeckSlots_UnitDefinitions_UnitDefinitionId",
                        column: x => x.UnitDefinitionId,
                        principalTable: "UnitDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserDeckSlots_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_UserDeckSlots_UnitDefinitionId",
                table: "UserDeckSlots",
                column: "UnitDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_UserDeckSlots_UserId_UnitDefinitionId",
                table: "UserDeckSlots",
                columns: new[] { "UserId", "UnitDefinitionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserDeckSlots");

            migrationBuilder.DropColumn(
                name: "DeckRevision",
                table: "Users");
        }
    }
}
