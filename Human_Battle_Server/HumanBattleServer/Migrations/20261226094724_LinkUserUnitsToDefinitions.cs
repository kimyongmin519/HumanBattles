using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HumanBattleServer.Migrations
{
    /// <inheritdoc />
    public partial class LinkUserUnitsToDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_UserUnits_UnitDefinitionId",
                table: "UserUnits",
                column: "UnitDefinitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserUnits_UnitDefinitions_UnitDefinitionId",
                table: "UserUnits",
                column: "UnitDefinitionId",
                principalTable: "UnitDefinitions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserUnits_UnitDefinitions_UnitDefinitionId",
                table: "UserUnits");

            migrationBuilder.DropIndex(
                name: "IX_UserUnits_UnitDefinitionId",
                table: "UserUnits");
        }
    }
}
