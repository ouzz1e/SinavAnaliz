using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotDegisikligiVeYardimci : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Yardimci",
                table: "DersEgitmenleri",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "NotDegisiklikleri",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinavId = table.Column<int>(type: "int", nullable: false),
                    OgrenciId = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EskiPuan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    YeniPuan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    Ayrinti = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Gerekce = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotDegisiklikleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotDegisiklikleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotDegisiklikleri_Ogrenciler_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Ogrenciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotDegisiklikleri_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotDegisiklikleri_KullaniciId",
                table: "NotDegisiklikleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_NotDegisiklikleri_OgrenciId",
                table: "NotDegisiklikleri",
                column: "OgrenciId");

            migrationBuilder.CreateIndex(
                name: "IX_NotDegisiklikleri_SinavId_Tarih",
                table: "NotDegisiklikleri",
                columns: new[] { "SinavId", "Tarih" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotDegisiklikleri");

            migrationBuilder.DropColumn(
                name: "Yardimci",
                table: "DersEgitmenleri");
        }
    }
}
