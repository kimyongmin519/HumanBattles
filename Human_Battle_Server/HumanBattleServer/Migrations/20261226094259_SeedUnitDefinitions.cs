using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HumanBattleServer.Migrations
{
    /// <inheritdoc />
    public partial class SeedUnitDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UnitDefinitions",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "복서" },
                    { 2, "카우보이" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "UnitDefinitions",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "UnitDefinitions",
                keyColumn: "Id",
                keyValue: 2);
        }
    }
}
