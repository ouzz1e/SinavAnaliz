using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SinavAnaliz.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlkSema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Donemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AkademikYil = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    Yariyil = table.Column<int>(type: "int", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Donemler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Fakulteler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fakulteler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HarfNotuAraliklari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Harf = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    AltSinir = table.Column<int>(type: "int", nullable: false),
                    UstSinir = table.Column<int>(type: "int", nullable: false),
                    Katsayi = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HarfNotuAraliklari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IslemKayitlari",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciId = table.Column<int>(type: "int", nullable: true),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Islem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Detay = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IslemKayitlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NotlandirmaAyarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VizeYuzdesi = table.Column<int>(type: "int", nullable: false),
                    FinalYuzdesi = table.Column<int>(type: "int", nullable: false),
                    CiktiBasariEsigi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotlandirmaAyarlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ogrenciler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numara = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    AdSoyad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ogrenciler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roller", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "YapayZekaAyarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Saglayici = table.Column<int>(type: "int", nullable: false),
                    TemelAdres = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SifreliApiAnahtari = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YapayZekaAyarlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Bolumler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FakulteId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bolumler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bolumler_Fakulteler_FakulteId",
                        column: x => x.FakulteId,
                        principalTable: "Fakulteler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RolClaimleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolClaimleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RolClaimleri_Roller_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dersler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BolumId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dersler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dersler_Bolumler_BolumId",
                        column: x => x.BolumId,
                        principalTable: "Bolumler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdSoyad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Unvan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BolumId = table.Column<int>(type: "int", nullable: true),
                    SifreDegistirmeli = table.Column<bool>(type: "bit", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kullanicilar_Bolumler_BolumId",
                        column: x => x.BolumId,
                        principalTable: "Bolumler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DersAcilislari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersId = table.Column<int>(type: "int", nullable: false),
                    DonemId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersAcilislari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DersAcilislari_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DersAcilislari_Donemler_DonemId",
                        column: x => x.DonemId,
                        principalTable: "Donemler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciClaimleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciClaimleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KullaniciClaimleri_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciGirisleri",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciGirisleri", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_KullaniciGirisleri_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciRolleri",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciRolleri", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_KullaniciRolleri_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KullaniciRolleri_Roller_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciTokenlari",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciTokenlari", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_KullaniciTokenlari_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OptikFormSablonlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NumaraBaslangic = table.Column<int>(type: "int", nullable: false),
                    NumaraUzunluk = table.Column<int>(type: "int", nullable: false),
                    SinavTuruBaslangic = table.Column<int>(type: "int", nullable: false),
                    SinavTuruUzunluk = table.Column<int>(type: "int", nullable: false),
                    AdSoyadBaslangic = table.Column<int>(type: "int", nullable: false),
                    AdSoyadUzunluk = table.Column<int>(type: "int", nullable: false),
                    KitapcikBaslangic = table.Column<int>(type: "int", nullable: false),
                    KitapcikUzunluk = table.Column<int>(type: "int", nullable: false),
                    CevapBaslangic = table.Column<int>(type: "int", nullable: false),
                    CevapUzunluk = table.Column<int>(type: "int", nullable: false),
                    CevapAnahtariNumarasi = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    OnayDurumu = table.Column<int>(type: "int", nullable: false),
                    Yururlukte = table.Column<bool>(type: "bit", nullable: false),
                    OnerenId = table.Column<int>(type: "int", nullable: false),
                    OneriTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OnaylayanId = table.Column<int>(type: "int", nullable: true),
                    OnayTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RedGerekcesi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OptikFormSablonlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OptikFormSablonlari_Kullanicilar_OnaylayanId",
                        column: x => x.OnaylayanId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OptikFormSablonlari_Kullanicilar_OnerenId",
                        column: x => x.OnerenId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SifreSifirlamaTalepleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    TalepKoduOzeti = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TalepTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    OnaylayanId = table.Column<int>(type: "int", nullable: true),
                    KararTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KullanimTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SifreSifirlamaTalepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SifreSifirlamaTalepleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SifreSifirlamaTalepleri_Kullanicilar_OnaylayanId",
                        column: x => x.OnaylayanId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DersEgitmenleri",
                columns: table => new
                {
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersEgitmenleri", x => new { x.DersAcilisId, x.KullaniciId });
                    table.ForeignKey(
                        name: "FK_DersEgitmenleri_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DersEgitmenleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DersKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    OgrenciId = table.Column<int>(type: "int", nullable: false),
                    OgretimTuru = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DersKayitlari_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DersKayitlari_Ogrenciler_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Ogrenciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ObisAktarimlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    NotlarJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObisAktarimlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ObisAktarimlari_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ObisAktarimlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OgrenmeCiktilari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    SiraNo = table.Column<int>(type: "int", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    KaynakCiktiId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OgrenmeCiktilari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OgrenmeCiktilari_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OgrenmeCiktilari_OgrenmeCiktilari_KaynakCiktiId",
                        column: x => x.KaynakCiktiId,
                        principalTable: "OgrenmeCiktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sinavlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersAcilisId = table.Column<int>(type: "int", nullable: false),
                    Tur = table.Column<int>(type: "int", nullable: false),
                    SoruTipi = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "date", nullable: true),
                    SoruSayisi = table.Column<int>(type: "int", nullable: false),
                    KitapcikSayisi = table.Column<int>(type: "int", nullable: false),
                    ToplamPuan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    OptikFormSablonuId = table.Column<int>(type: "int", nullable: true),
                    DokumanDosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    DokumanMetni = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OptikDosyaIcerigi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OlusturanId = table.Column<int>(type: "int", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sinavlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sinavlar_DersAcilislari_DersAcilisId",
                        column: x => x.DersAcilisId,
                        principalTable: "DersAcilislari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sinavlar_Kullanicilar_OlusturanId",
                        column: x => x.OlusturanId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sinavlar_OptikFormSablonlari_OptikFormSablonuId",
                        column: x => x.OptikFormSablonuId,
                        principalTable: "OptikFormSablonlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AnalizRaporlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinavId = table.Column<int>(type: "int", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Yorum = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Saglayici = table.Column<int>(type: "int", nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OgretimElemaniNotu = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalizRaporlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnalizRaporlari_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CevapAnahtarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinavId = table.Column<int>(type: "int", nullable: false),
                    Kitapcik = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Cevaplar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CokluDogrular = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SoruSiralamasi = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CevapAnahtarlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CevapAnahtarlari_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SinavSonuclari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinavId = table.Column<int>(type: "int", nullable: false),
                    OgrenciId = table.Column<int>(type: "int", nullable: false),
                    Kitapcik = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    OptikCevaplar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Girmedi = table.Column<bool>(type: "bit", nullable: false),
                    HesaplananPuan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    DuzeltilmisPuan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SinavSonuclari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SinavSonuclari_Ogrenciler_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Ogrenciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SinavSonuclari_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sorular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinavId = table.Column<int>(type: "int", nullable: false),
                    No = table.Column<int>(type: "int", nullable: false),
                    Metin = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MaxPuan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Iptal = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sorular", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sorular_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SoruCiktiEslesmeleri",
                columns: table => new
                {
                    SoruId = table.Column<int>(type: "int", nullable: false),
                    OgrenmeCiktisiId = table.Column<int>(type: "int", nullable: false),
                    Kaynak = table.Column<int>(type: "int", nullable: false),
                    Gerekce = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoruCiktiEslesmeleri", x => new { x.SoruId, x.OgrenmeCiktisiId });
                    table.ForeignKey(
                        name: "FK_SoruCiktiEslesmeleri_OgrenmeCiktilari_OgrenmeCiktisiId",
                        column: x => x.OgrenmeCiktisiId,
                        principalTable: "OgrenmeCiktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SoruCiktiEslesmeleri_Sorular_SoruId",
                        column: x => x.SoruId,
                        principalTable: "Sorular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SoruPuanlari",
                columns: table => new
                {
                    SinavSonucuId = table.Column<int>(type: "int", nullable: false),
                    SoruId = table.Column<int>(type: "int", nullable: false),
                    Puan = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Cevap = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoruPuanlari", x => new { x.SinavSonucuId, x.SoruId });
                    table.ForeignKey(
                        name: "FK_SoruPuanlari_SinavSonuclari_SinavSonucuId",
                        column: x => x.SinavSonucuId,
                        principalTable: "SinavSonuclari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SoruPuanlari_Sorular_SoruId",
                        column: x => x.SoruId,
                        principalTable: "Sorular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "HarfNotuAraliklari",
                columns: new[] { "Id", "Aciklama", "AltSinir", "Harf", "Katsayi", "UstSinir" },
                values: new object[,]
                {
                    { 1, "Mükemmel", 88, "AA", 4.00m, 100 },
                    { 2, "Çok İyi", 80, "BA", 3.50m, 87 },
                    { 3, "İyi", 73, "BB", 3.00m, 79 },
                    { 4, "Orta", 66, "CB", 2.50m, 72 },
                    { 5, "Yeterli", 60, "CC", 2.00m, 65 },
                    { 6, "Şartlı geçer", 50, "DC", 1.50m, 59 },
                    { 7, "Başarısız", 0, "FF", 0.00m, 49 }
                });

            migrationBuilder.InsertData(
                table: "NotlandirmaAyarlari",
                columns: new[] { "Id", "CiktiBasariEsigi", "FinalYuzdesi", "VizeYuzdesi" },
                values: new object[] { 1, 60, 60, 40 });

            migrationBuilder.InsertData(
                table: "YapayZekaAyarlari",
                columns: new[] { "Id", "GuncellemeTarihi", "Model", "Saglayici", "SifreliApiAnahtari", "TemelAdres" },
                values: new object[] { 1, null, null, 0, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_AnalizRaporlari_SinavId",
                table: "AnalizRaporlari",
                column: "SinavId");

            migrationBuilder.CreateIndex(
                name: "IX_Bolumler_FakulteId",
                table: "Bolumler",
                column: "FakulteId");

            migrationBuilder.CreateIndex(
                name: "IX_CevapAnahtarlari_SinavId_Kitapcik",
                table: "CevapAnahtarlari",
                columns: new[] { "SinavId", "Kitapcik" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DersAcilislari_DersId_DonemId",
                table: "DersAcilislari",
                columns: new[] { "DersId", "DonemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DersAcilislari_DonemId",
                table: "DersAcilislari",
                column: "DonemId");

            migrationBuilder.CreateIndex(
                name: "IX_DersEgitmenleri_KullaniciId",
                table: "DersEgitmenleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_DersKayitlari_DersAcilisId_OgrenciId",
                table: "DersKayitlari",
                columns: new[] { "DersAcilisId", "OgrenciId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DersKayitlari_OgrenciId",
                table: "DersKayitlari",
                column: "OgrenciId");

            migrationBuilder.CreateIndex(
                name: "IX_Dersler_BolumId_Kod",
                table: "Dersler",
                columns: new[] { "BolumId", "Kod" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Donemler_AkademikYil_Yariyil",
                table: "Donemler",
                columns: new[] { "AkademikYil", "Yariyil" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IslemKayitlari_Tarih",
                table: "IslemKayitlari",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciClaimleri_UserId",
                table: "KullaniciClaimleri",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciGirisleri_UserId",
                table: "KullaniciGirisleri",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "Kullanicilar",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_BolumId",
                table: "Kullanicilar",
                column: "BolumId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Kullanicilar",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciRolleri_RoleId",
                table: "KullaniciRolleri",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ObisAktarimlari_DersAcilisId",
                table: "ObisAktarimlari",
                column: "DersAcilisId");

            migrationBuilder.CreateIndex(
                name: "IX_ObisAktarimlari_KullaniciId",
                table: "ObisAktarimlari",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_Numara",
                table: "Ogrenciler",
                column: "Numara",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OgrenmeCiktilari_DersAcilisId",
                table: "OgrenmeCiktilari",
                column: "DersAcilisId");

            migrationBuilder.CreateIndex(
                name: "IX_OgrenmeCiktilari_KaynakCiktiId",
                table: "OgrenmeCiktilari",
                column: "KaynakCiktiId");

            migrationBuilder.CreateIndex(
                name: "IX_OptikFormSablonlari_OnaylayanId",
                table: "OptikFormSablonlari",
                column: "OnaylayanId");

            migrationBuilder.CreateIndex(
                name: "IX_OptikFormSablonlari_OnerenId",
                table: "OptikFormSablonlari",
                column: "OnerenId");

            migrationBuilder.CreateIndex(
                name: "IX_RolClaimleri_RoleId",
                table: "RolClaimleri",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "Roller",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SifreSifirlamaTalepleri_KullaniciId",
                table: "SifreSifirlamaTalepleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_SifreSifirlamaTalepleri_OnaylayanId",
                table: "SifreSifirlamaTalepleri",
                column: "OnaylayanId");

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_DersAcilisId_Tur",
                table: "Sinavlar",
                columns: new[] { "DersAcilisId", "Tur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_OlusturanId",
                table: "Sinavlar",
                column: "OlusturanId");

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_OptikFormSablonuId",
                table: "Sinavlar",
                column: "OptikFormSablonuId");

            migrationBuilder.CreateIndex(
                name: "IX_SinavSonuclari_OgrenciId",
                table: "SinavSonuclari",
                column: "OgrenciId");

            migrationBuilder.CreateIndex(
                name: "IX_SinavSonuclari_SinavId_OgrenciId",
                table: "SinavSonuclari",
                columns: new[] { "SinavId", "OgrenciId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SoruCiktiEslesmeleri_OgrenmeCiktisiId",
                table: "SoruCiktiEslesmeleri",
                column: "OgrenmeCiktisiId");

            migrationBuilder.CreateIndex(
                name: "IX_Sorular_SinavId_No",
                table: "Sorular",
                columns: new[] { "SinavId", "No" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SoruPuanlari_SoruId",
                table: "SoruPuanlari",
                column: "SoruId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalizRaporlari");

            migrationBuilder.DropTable(
                name: "CevapAnahtarlari");

            migrationBuilder.DropTable(
                name: "DersEgitmenleri");

            migrationBuilder.DropTable(
                name: "DersKayitlari");

            migrationBuilder.DropTable(
                name: "HarfNotuAraliklari");

            migrationBuilder.DropTable(
                name: "IslemKayitlari");

            migrationBuilder.DropTable(
                name: "KullaniciClaimleri");

            migrationBuilder.DropTable(
                name: "KullaniciGirisleri");

            migrationBuilder.DropTable(
                name: "KullaniciRolleri");

            migrationBuilder.DropTable(
                name: "KullaniciTokenlari");

            migrationBuilder.DropTable(
                name: "NotlandirmaAyarlari");

            migrationBuilder.DropTable(
                name: "ObisAktarimlari");

            migrationBuilder.DropTable(
                name: "RolClaimleri");

            migrationBuilder.DropTable(
                name: "SifreSifirlamaTalepleri");

            migrationBuilder.DropTable(
                name: "SoruCiktiEslesmeleri");

            migrationBuilder.DropTable(
                name: "SoruPuanlari");

            migrationBuilder.DropTable(
                name: "YapayZekaAyarlari");

            migrationBuilder.DropTable(
                name: "Roller");

            migrationBuilder.DropTable(
                name: "OgrenmeCiktilari");

            migrationBuilder.DropTable(
                name: "SinavSonuclari");

            migrationBuilder.DropTable(
                name: "Sorular");

            migrationBuilder.DropTable(
                name: "Ogrenciler");

            migrationBuilder.DropTable(
                name: "Sinavlar");

            migrationBuilder.DropTable(
                name: "DersAcilislari");

            migrationBuilder.DropTable(
                name: "OptikFormSablonlari");

            migrationBuilder.DropTable(
                name: "Dersler");

            migrationBuilder.DropTable(
                name: "Donemler");

            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropTable(
                name: "Bolumler");

            migrationBuilder.DropTable(
                name: "Fakulteler");
        }
    }
}
