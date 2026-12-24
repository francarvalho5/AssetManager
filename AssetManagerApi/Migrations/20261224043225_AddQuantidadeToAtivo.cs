using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagerApi.Migrations
{
    /// <inheritdoc />
    public partial class AddQuantidadeToAtivo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Quantidade",
                table: "Ativos",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 1m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Quantidade",
                table: "Ativos");
        }
    }
}
