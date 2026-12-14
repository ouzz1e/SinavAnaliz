using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotKuraliAnligi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NotKuraliAnligi",
                table: "DersAcilislari",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotKuraliAnligi",
                table: "DersAcilislari");
        }
    }
}
