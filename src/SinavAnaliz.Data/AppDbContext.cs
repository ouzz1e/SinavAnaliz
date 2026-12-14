using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Kullanici, IdentityRole<int>, int>(options)
{
    public DbSet<Fakulte> Fakulteler => Set<Fakulte>();
    public DbSet<Bolum> Bolumler => Set<Bolum>();
    public DbSet<Donem> Donemler => Set<Donem>();
    public DbSet<Ders> Dersler => Set<Ders>();
    public DbSet<DersAcilis> DersAcilislari => Set<DersAcilis>();
    public DbSet<DersEgitmen> DersEgitmenleri => Set<DersEgitmen>();
    public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
    public DbSet<DersKaydi> DersKayitlari => Set<DersKaydi>();
    public DbSet<OgrenmeCiktisi> OgrenmeCiktilari => Set<OgrenmeCiktisi>();
    public DbSet<Sinav> Sinavlar => Set<Sinav>();
    public DbSet<Soru> Sorular => Set<Soru>();
    public DbSet<CevapAnahtari> CevapAnahtarlari => Set<CevapAnahtari>();
    public DbSet<SoruCiktiEslesme> SoruCiktiEslesmeleri => Set<SoruCiktiEslesme>();
    public DbSet<SinavSonucu> SinavSonuclari => Set<SinavSonucu>();
    public DbSet<SoruPuani> SoruPuanlari => Set<SoruPuani>();
    public DbSet<OptikFormSablonu> OptikFormSablonlari => Set<OptikFormSablonu>();
    public DbSet<NotlandirmaAyari> NotlandirmaAyarlari => Set<NotlandirmaAyari>();
    public DbSet<HarfNotuAraligi> HarfNotuAraliklari => Set<HarfNotuAraligi>();
    public DbSet<YapayZekaAyari> YapayZekaAyarlari => Set<YapayZekaAyari>();
    public DbSet<SifreSifirlamaTalebi> SifreSifirlamaTalepleri => Set<SifreSifirlamaTalebi>();
    public DbSet<AnalizRaporu> AnalizRaporlari => Set<AnalizRaporu>();
    public DbSet<ObisAktarimi> ObisAktarimlari => Set<ObisAktarimi>();
    public DbSet<IslemKaydi> IslemKayitlari => Set<IslemKaydi>();
    public DbSet<NotBileseni> NotBilesenleri => Set<NotBileseni>();
    public DbSet<SoruKitapcigi> SoruKitapciklari => Set<SoruKitapcigi>();
    public DbSet<BilesenPuani> BilesenPuanlari => Set<BilesenPuani>();
    public DbSet<BonusPuani> BonusPuanlari => Set<BonusPuani>();
    public DbSet<NotDegisikligi> NotDegisiklikleri => Set<NotDegisikligi>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Identity tablolarına Türkçe adlar
        b.Entity<Kullanici>().ToTable("Kullanicilar");
        b.Entity<IdentityRole<int>>().ToTable("Roller");
        b.Entity<IdentityUserRole<int>>().ToTable("KullaniciRolleri");
        b.Entity<IdentityUserClaim<int>>().ToTable("KullaniciClaimleri");
        b.Entity<IdentityUserLogin<int>>().ToTable("KullaniciGirisleri");
        b.Entity<IdentityUserToken<int>>().ToTable("KullaniciTokenlari");
        b.Entity<IdentityRoleClaim<int>>().ToTable("RolClaimleri");

        b.Entity<Kullanici>(e =>
        {
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Unvan).HasMaxLength(50);
            e.HasOne(x => x.Bolum).WithMany(x => x.Kullanicilar).HasForeignKey(x => x.BolumId);
        });

        b.Entity<Fakulte>(e => e.Property(x => x.Ad).HasMaxLength(150).IsRequired());

        b.Entity<Bolum>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(150).IsRequired();
            e.Property(x => x.BolognaAdresi).HasMaxLength(200);
            e.HasOne(x => x.Fakulte).WithMany(x => x.Bolumler).HasForeignKey(x => x.FakulteId);
        });

        b.Entity<Donem>(e =>
        {
            e.Property(x => x.AkademikYil).HasMaxLength(9).IsRequired();
            e.HasIndex(x => new { x.AkademikYil, x.Yariyil }).IsUnique();
            e.Ignore(x => x.Ad);
        });

        b.Entity<Ders>(e =>
        {
            e.Property(x => x.Kod).HasMaxLength(20).IsRequired();
            e.Property(x => x.Ad).HasMaxLength(200).IsRequired();
            e.Property(x => x.Dil).HasMaxLength(30);
            e.Property(x => x.BolognaKoordinator).HasMaxLength(150);
            e.HasIndex(x => new { x.BolumId, x.Kod }).IsUnique();
        });

        b.Entity<DersAcilis>(e =>
        {
            e.HasIndex(x => new { x.DersId, x.DonemId }).IsUnique();
            e.HasOne(x => x.Ders).WithMany(x => x.Acilislar).HasForeignKey(x => x.DersId);
            e.HasOne(x => x.Donem).WithMany().HasForeignKey(x => x.DonemId);
        });

        b.Entity<DersEgitmen>(e =>
        {
            e.HasKey(x => new { x.DersAcilisId, x.KullaniciId });
            e.HasOne(x => x.DersAcilis).WithMany(x => x.Egitmenler).HasForeignKey(x => x.DersAcilisId);
        });

        b.Entity<Ogrenci>(e =>
        {
            e.Property(x => x.Numara).HasMaxLength(15).IsRequired();
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Numara).IsUnique();
        });

        b.Entity<DersKaydi>(e =>
        {
            e.HasIndex(x => new { x.DersAcilisId, x.OgrenciId }).IsUnique();
            e.HasOne(x => x.DersAcilis).WithMany(x => x.Kayitlar).HasForeignKey(x => x.DersAcilisId);
            e.HasOne(x => x.Ogrenci).WithMany(x => x.Kayitlar).HasForeignKey(x => x.OgrenciId);
        });

        b.Entity<OgrenmeCiktisi>(e =>
        {
            e.Property(x => x.Aciklama).HasMaxLength(1000).IsRequired();
            e.Ignore(x => x.Kod);
            e.HasOne(x => x.DersAcilis).WithMany(x => x.OgrenmeCiktilari).HasForeignKey(x => x.DersAcilisId);
            e.HasOne(x => x.KaynakCikti).WithMany().HasForeignKey(x => x.KaynakCiktiId);
        });

        b.Entity<Sinav>(e =>
        {
            e.Property(x => x.ToplamPuan).HasPrecision(6, 2);
            e.Property(x => x.DokumanDosyaAdi).HasMaxLength(260);
            e.Property(x => x.RaporBaskanNotu).HasMaxLength(2000);
            e.HasOne(x => x.RaporGonderen).WithMany().HasForeignKey(x => x.RaporGonderenId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.DersAcilisId, x.Tur }).IsUnique();
            e.HasOne(x => x.DersAcilis).WithMany(x => x.Sinavlar).HasForeignKey(x => x.DersAcilisId);
            e.HasOne(x => x.Olusturan).WithMany().HasForeignKey(x => x.OlusturanId);
            e.HasOne(x => x.OptikFormSablonu).WithMany().HasForeignKey(x => x.OptikFormSablonuId);
        });

        b.Entity<Soru>(e =>
        {
            // 100/30 = 3,3333… gibi soru puanları için 4 basamak; öğrencinin toplamı 2 basamağa yuvarlanır.
            e.Property(x => x.MaxPuan).HasPrecision(9, 4);
            e.HasIndex(x => new { x.SinavId, x.No }).IsUnique();
            e.HasOne(x => x.Sinav).WithMany(x => x.Sorular).HasForeignKey(x => x.SinavId);
        });

        b.Entity<CevapAnahtari>(e =>
        {
            e.Property(x => x.Kitapcik).HasMaxLength(2).IsRequired();
            e.Property(x => x.Cevaplar).HasMaxLength(200).IsRequired();
            e.Property(x => x.CokluDogrular).HasMaxLength(500);
            e.Property(x => x.SoruSiralamasi).HasMaxLength(1000);
            e.Property(x => x.SikSiralamasi).HasMaxLength(2000);
            e.HasIndex(x => new { x.SinavId, x.Kitapcik }).IsUnique();
            e.HasOne(x => x.Sinav).WithMany(x => x.CevapAnahtarlari).HasForeignKey(x => x.SinavId);
        });

        b.Entity<SoruCiktiEslesme>(e =>
        {
            e.HasKey(x => new { x.SoruId, x.OgrenmeCiktisiId });
            e.Property(x => x.Gerekce).HasMaxLength(1000);
            e.HasOne(x => x.Soru).WithMany(x => x.Eslesmeler).HasForeignKey(x => x.SoruId);
            e.HasOne(x => x.OgrenmeCiktisi).WithMany(x => x.Eslesmeler).HasForeignKey(x => x.OgrenmeCiktisiId);
        });

        b.Entity<SinavSonucu>(e =>
        {
            e.Property(x => x.HesaplananPuan).HasPrecision(6, 2);
            e.Property(x => x.DuzeltilmisPuan).HasPrecision(6, 2);
            e.Property(x => x.Kitapcik).HasMaxLength(2);
            e.Property(x => x.OptikCevaplar).HasMaxLength(200);
            e.Ignore(x => x.Puan);
            e.HasIndex(x => new { x.SinavId, x.OgrenciId }).IsUnique();
            e.HasOne(x => x.Sinav).WithMany(x => x.Sonuclar).HasForeignKey(x => x.SinavId);
            e.HasOne(x => x.Ogrenci).WithMany().HasForeignKey(x => x.OgrenciId);
        });

        b.Entity<NotDegisikligi>(e =>
        {
            e.Property(x => x.EskiPuan).HasPrecision(6, 2);
            e.Property(x => x.YeniPuan).HasPrecision(6, 2);
            e.Property(x => x.Ayrinti).HasMaxLength(1000);
            e.Property(x => x.Gerekce).HasMaxLength(500);
            e.HasIndex(x => new { x.SinavId, x.Tarih });
        });

        b.Entity<SoruPuani>(e =>
        {
            e.HasKey(x => new { x.SinavSonucuId, x.SoruId });
            e.Property(x => x.Puan).HasPrecision(9, 4);
            e.Property(x => x.Cevap).HasMaxLength(5);
            e.HasOne(x => x.SinavSonucu).WithMany(x => x.SoruPuanlari).HasForeignKey(x => x.SinavSonucuId);
            e.HasOne(x => x.Soru).WithMany().HasForeignKey(x => x.SoruId);
        });

        b.Entity<OptikFormSablonu>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(500);
            e.Property(x => x.CevapAnahtariNumarasi).HasMaxLength(15);
            e.Property(x => x.RedGerekcesi).HasMaxLength(500);
            e.HasOne(x => x.Oneren).WithMany().HasForeignKey(x => x.OnerenId);
            e.HasOne(x => x.Onaylayan).WithMany().HasForeignKey(x => x.OnaylayanId);
        });

        b.Entity<HarfNotuAraligi>(e =>
        {
            e.Property(x => x.Harf).HasMaxLength(2).IsRequired();
            e.Property(x => x.Katsayi).HasPrecision(3, 2);
            e.Property(x => x.Aciklama).HasMaxLength(50);
        });

        b.Entity<YapayZekaAyari>(e =>
        {
            e.Property(x => x.TemelAdres).HasMaxLength(300);
            e.Property(x => x.Model).HasMaxLength(100);
        });

        b.Entity<SifreSifirlamaTalebi>(e =>
        {
            e.Property(x => x.TalepKoduOzeti).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
            e.HasOne(x => x.Onaylayan).WithMany().HasForeignKey(x => x.OnaylayanId);
        });

        b.Entity<AnalizRaporu>(e =>
        {
            e.Property(x => x.Model).HasMaxLength(100);
            e.HasOne(x => x.Sinav).WithMany(x => x.Raporlar).HasForeignKey(x => x.SinavId);
        });

        b.Entity<ObisAktarimi>(e =>
        {
            e.Property(x => x.DosyaAdi).HasMaxLength(260);
            e.HasOne(x => x.DersAcilis).WithMany(x => x.ObisAktarimlari).HasForeignKey(x => x.DersAcilisId);
            e.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId);
        });

        b.Entity<SoruKitapcigi>(e =>
        {
            e.Property(x => x.Kitapcik).HasMaxLength(1);
            e.Property(x => x.DosyaAdi).HasMaxLength(260);
            e.Property(x => x.IcerikTuru).HasMaxLength(100);
            e.HasIndex(x => new { x.SinavId, x.Kitapcik }).IsUnique();
            e.HasOne(x => x.Sinav).WithMany(x => x.SoruKitapciklari).HasForeignKey(x => x.SinavId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<NotBileseni>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.DersAcilis).WithMany(x => x.NotBilesenleri).HasForeignKey(x => x.DersAcilisId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<BilesenPuani>(e =>
        {
            e.HasKey(x => new { x.NotBileseniId, x.OgrenciId });
            e.Property(x => x.Puan).HasPrecision(5, 2);
            e.HasOne(x => x.NotBileseni).WithMany(x => x.Puanlar).HasForeignKey(x => x.NotBileseniId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Ogrenci).WithMany().HasForeignKey(x => x.OgrenciId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<BonusPuani>(e =>
        {
            e.HasKey(x => new { x.DersAcilisId, x.OgrenciId });
            e.Property(x => x.Puan).HasPrecision(5, 2);
            e.Property(x => x.Aciklama).HasMaxLength(200);
            e.HasOne(x => x.DersAcilis).WithMany().HasForeignKey(x => x.DersAcilisId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Ogrenci).WithMany().HasForeignKey(x => x.OgrenciId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<IslemKaydi>(e =>
        {
            e.Property(x => x.Islem).HasMaxLength(100).IsRequired();
            e.Property(x => x.Detay).HasMaxLength(2000);
            e.Property(x => x.EskiDeger).HasMaxLength(2000);
            e.Property(x => x.YeniDeger).HasMaxLength(2000);
            e.HasIndex(x => x.Tarih);
            e.HasIndex(x => x.DersAcilisId);
        });

        SilmeKurallari(b);
        SabitVeriler(b);
    }

    /// <summary>
    /// Yalnızca gerçek sahiplik ilişkilerinde zincirleme silme (cascade) yapılır; geri kalan her ilişki
    /// kısıtlıdır. Böylece SQL Server'ın "çoklu cascade yolu" hatası oluşmaz ve öğrenci, kullanıcı gibi
    /// kayıtlar yanlışlıkla silinip notları kaybolmaz.
    /// </summary>
    private static void SilmeKurallari(ModelBuilder b)
    {
        var sahiplikler = new HashSet<(Type Ana, Type Bagli)>
        {
            (typeof(DersAcilis), typeof(DersEgitmen)),
            (typeof(DersAcilis), typeof(DersKaydi)),
            (typeof(DersAcilis), typeof(OgrenmeCiktisi)),
            (typeof(DersAcilis), typeof(ObisAktarimi)),
            (typeof(Sinav), typeof(Soru)),
            (typeof(Sinav), typeof(CevapAnahtari)),
            (typeof(Sinav), typeof(SinavSonucu)),
            (typeof(Sinav), typeof(AnalizRaporu)),
            (typeof(Sinav), typeof(NotDegisikligi)),
            (typeof(Soru), typeof(SoruCiktiEslesme)),
            (typeof(SinavSonucu), typeof(SoruPuani)),
        };

        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            // Identity'nin kendi tabloları (kullanıcı rolleri vb.) varsayılan davranışını korur.
            if (fk.DeclaringEntityType.ClrType.Namespace == typeof(IdentityUserRole<int>).Namespace)
                continue;

            fk.DeleteBehavior = sahiplikler.Contains((fk.PrincipalEntityType.ClrType, fk.DeclaringEntityType.ClrType))
                ? DeleteBehavior.Cascade
                : DeleteBehavior.Restrict;
        }
    }

    /// <summary>Yönerge Tablo 1 ve Madde 7 varsayılanları. Migration ile veritabanına yazılır.</summary>
    private static void SabitVeriler(ModelBuilder b)
    {
        b.Entity<HarfNotuAraligi>().HasData(
            new HarfNotuAraligi { Id = 1, Harf = "AA", AltSinir = 88, UstSinir = 100, Katsayi = 4.00m, Aciklama = "Mükemmel" },
            new HarfNotuAraligi { Id = 2, Harf = "BA", AltSinir = 80, UstSinir = 87, Katsayi = 3.50m, Aciklama = "Çok İyi" },
            new HarfNotuAraligi { Id = 3, Harf = "BB", AltSinir = 73, UstSinir = 79, Katsayi = 3.00m, Aciklama = "İyi" },
            new HarfNotuAraligi { Id = 4, Harf = "CB", AltSinir = 66, UstSinir = 72, Katsayi = 2.50m, Aciklama = "Orta" },
            new HarfNotuAraligi { Id = 5, Harf = "CC", AltSinir = 60, UstSinir = 65, Katsayi = 2.00m, Aciklama = "Yeterli" },
            new HarfNotuAraligi { Id = 6, Harf = "DC", AltSinir = 50, UstSinir = 59, Katsayi = 1.50m, Aciklama = "Şartlı geçer" },
            new HarfNotuAraligi { Id = 7, Harf = "FF", AltSinir = 0, UstSinir = 49, Katsayi = 0.00m, Aciklama = "Başarısız" });

        b.Entity<NotlandirmaAyari>().HasData(
            new NotlandirmaAyari { Id = 1, VizeYuzdesi = 40, FinalYuzdesi = 60, CiktiBasariEsigi = 60 });

        b.Entity<YapayZekaAyari>().HasData(new YapayZekaAyari { Id = 1 });
    }
}
