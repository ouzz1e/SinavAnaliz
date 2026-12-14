using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class RollerRaporVeBologna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GenelDegerlendirme",
                table: "Sinavlar",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "GenelDegerlendirmeYapayZeka",
                table: "Sinavlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RaporBaskanNotu",
                table: "Sinavlar",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RaporDurumu",
                table: "Sinavlar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RaporGonderenId",
                table: "Sinavlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RaporGonderimTarihi",
                table: "Sinavlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RaporKararTarihi",
                table: "Sinavlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EnFazlaBonus",
                table: "NotlandirmaAyarlari",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "GuncellemeTarihi",
                table: "NotlandirmaAyarlari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GuncelleyenId",
                table: "NotlandirmaAyarlari",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DersAcilisId",
                table: "IslemKayitlari",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EskiDeger",
                table: "IslemKayitlari",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "YeniDeger",
                table: "IslemKayitlari",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "KapanisTarihi",
                table: "Donemler",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Akts",
                table: "Dersler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BolognaGuncellemeTarihi",
                table: "Dersler",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BolognaKoordinator",
                table: "Dersler",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Dil",
                table: "Dersler",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Sinif",
                table: "Dersler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Yariyil",
                table: "Dersler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Zorunlu",
                table: "Dersler",
                type: "bit",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "NotlandirmaAyarlari",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "EnFazlaBonus", "GuncellemeTarihi", "GuncelleyenId" },
                values: new object[] { 10, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_RaporGonderenId",
                table: "Sinavlar",
                column: "RaporGonderenId");

            migrationBuilder.CreateIndex(
                name: "IX_IslemKayitlari_DersAcilisId",
                table: "IslemKayitlari",
                column: "DersAcilisId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sinavlar_Kullanicilar_RaporGonderenId",
                table: "Sinavlar",
                column: "RaporGonderenId",
                principalTable: "Kullanicilar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sinavlar_Kullanicilar_RaporGonderenId",
                table: "Sinavlar");

            migrationBuilder.DropIndex(
                name: "IX_Sinavlar_RaporGonderenId",
                table: "Sinavlar");

            migrationBuilder.DropIndex(
                name: "IX_IslemKayitlari_DersAcilisId",
                table: "IslemKayitlari");

            migrationBuilder.DropColumn(
                name: "GenelDegerlendirme",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "GenelDegerlendirmeYapayZeka",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "RaporBaskanNotu",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "RaporDurumu",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "RaporGonderenId",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "RaporGonderimTarihi",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "RaporKararTarihi",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "EnFazlaBonus",
                table: "NotlandirmaAyarlari");

            migrationBuilder.DropColumn(
                name: "GuncellemeTarihi",
                table: "NotlandirmaAyarlari");

            migrationBuilder.DropColumn(
                name: "GuncelleyenId",
                table: "NotlandirmaAyarlari");

            migrationBuilder.DropColumn(
                name: "DersAcilisId",
                table: "IslemKayitlari");

            migrationBuilder.DropColumn(
                name: "EskiDeger",
                table: "IslemKayitlari");

            migrationBuilder.DropColumn(
                name: "YeniDeger",
                table: "IslemKayitlari");

            migrationBuilder.DropColumn(
                name: "KapanisTarihi",
                table: "Donemler");

            migrationBuilder.DropColumn(
                name: "Akts",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "BolognaGuncellemeTarihi",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "BolognaKoordinator",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "Dil",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "Sinif",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "Yariyil",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "Zorunlu",
                table: "Dersler");
        }
    }
}
