using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class CiktiKullanimdanKaldirma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "KaldirilmaTarihi",
                table: "OgrenmeCiktilari",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KaldirilmaTarihi",
                table: "OgrenmeCiktilari");
        }
    }
}
