using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class SoruKitapciklari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SikSiralamasi",
                table: "CevapAnahtarlari",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SoruKitapciklari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinavId = table.Column<int>(type: "int", nullable: false),
                    Kitapcik = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    IcerikTuru = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icerik = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Metin = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    YuklemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    YukleyenId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoruKitapciklari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SoruKitapciklari_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SoruKitapciklari_SinavId_Kitapcik",
                table: "SoruKitapciklari",
                columns: new[] { "SinavId", "Kitapcik" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SoruKitapciklari");

            migrationBuilder.DropColumn(
                name: "SikSiralamasi",
                table: "CevapAnahtarlari");
        }
    }
}
