using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class BolumBolognaAdresi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BolognaAdresi",
                table: "Bolumler",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BolognaAdresi",
                table: "Bolumler");
        }
    }
}
