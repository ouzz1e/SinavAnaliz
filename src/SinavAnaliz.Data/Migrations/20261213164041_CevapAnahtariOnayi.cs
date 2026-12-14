using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class CevapAnahtariOnayi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AnahtarKaynagi",
                table: "Sinavlar",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AnahtarOnayTarihi",
                table: "Sinavlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AnahtarOnaylayanId",
                table: "Sinavlar",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_AnahtarOnaylayanId",
                table: "Sinavlar",
                column: "AnahtarOnaylayanId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sinavlar_Kullanicilar_AnahtarOnaylayanId",
                table: "Sinavlar",
                column: "AnahtarOnaylayanId",
                principalTable: "Kullanicilar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sinavlar_Kullanicilar_AnahtarOnaylayanId",
                table: "Sinavlar");

            migrationBuilder.DropIndex(
                name: "IX_Sinavlar_AnahtarOnaylayanId",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "AnahtarKaynagi",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "AnahtarOnayTarihi",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "AnahtarOnaylayanId",
                table: "Sinavlar");
        }
    }
}
