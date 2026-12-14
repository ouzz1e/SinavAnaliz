using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotBilesenleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FinalGrupIciAgirlik",
                table: "DersAcilislari",
                type: "int",
                nullable: false,
                defaultValue: 100);

            migrationBuilder.AddColumn<int>(
                name: "VizeGrupIciAgirlik",
                table: "DersAcilislari",
                type: "int",
                nullable: false,
                defaultValue: 100);

            migrationBuilder.CreateTable(
                name: "BonusPuanlari",
                columns: table => new
                {
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    OgrenciId = table.Column<int>(type: "int", nullable: false),
                    Puan = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BonusPuanlari", x => new { x.DersAcilisId, x.OgrenciId });
                    table.ForeignKey(
                        name: "FK_BonusPuanlari_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BonusPuanlari_Ogrenciler_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Ogrenciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotBilesenleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    Grup = table.Column<int>(type: "int", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Agirlik = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotBilesenleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotBilesenleri_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BilesenPuanlari",
                columns: table => new
                {
                    NotBileseniId = table.Column<int>(type: "int", nullable: false),
                    OgrenciId = table.Column<int>(type: "int", nullable: false),
                    Puan = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BilesenPuanlari", x => new { x.NotBileseniId, x.OgrenciId });
                    table.ForeignKey(
                        name: "FK_BilesenPuanlari_NotBilesenleri_NotBileseniId",
                        column: x => x.NotBileseniId,
                        principalTable: "NotBilesenleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BilesenPuanlari_Ogrenciler_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Ogrenciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BilesenPuanlari_OgrenciId",
                table: "BilesenPuanlari",
                column: "OgrenciId");

            migrationBuilder.CreateIndex(
                name: "IX_BonusPuanlari_OgrenciId",
                table: "BonusPuanlari",
                column: "OgrenciId");

            migrationBuilder.CreateIndex(
                name: "IX_NotBilesenleri_DersAcilisId",
                table: "NotBilesenleri",
                column: "DersAcilisId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BilesenPuanlari");

            migrationBuilder.DropTable(
                name: "BonusPuanlari");

            migrationBuilder.DropTable(
                name: "NotBilesenleri");

            migrationBuilder.DropColumn(
                name: "FinalGrupIciAgirlik",
                table: "DersAcilislari");

            migrationBuilder.DropColumn(
                name: "VizeGrupIciAgirlik",
                table: "DersAcilislari");
        }
    }
}
