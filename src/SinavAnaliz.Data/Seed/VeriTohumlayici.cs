using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Data.Seed;

/// <summary>Bir demo/ilk kurulum kullanıcısının bilgileri (appsettings'ten okunur).</summary>
public class TohumKullanici
{
    public string Eposta { get; set; } = "";
    public string Sifre { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public string[] Roller { get; set; } = [];

    /// <summary>Hesabın bağlı olduğu bölümün adı (canlı kurulum). Boşsa ilk bölüm; Bilgi İşlem hesabı bölümsüzdür.</summary>
    public string? Bolum { get; set; }
}

public class TohumAyarlari
{
    /// <summary>true ise örnek fakülte, bölüm, dönem, ders ve kullanıcılar oluşturulur (yalnızca geliştirme).</summary>
    public bool DemoVeri { get; set; }
    public List<TohumKullanici> Kullanicilar { get; set; } = [];

    /// <summary>Canlı kurulumda oluşturulacak fakülte ve bölümleri (demo kapalıyken). Sonrası Dekanlık ekranından yönetilir.</summary>
    public string? Fakulte { get; set; }
    public List<TohumBolum> Bolumler { get; set; } = [];
}

public class TohumBolum
{
    public string Ad { get; set; } = "";
    public string? BolognaAdresi { get; set; }
}

/// <summary>
/// Uygulama açılırken veritabanını migration'larla günceller ve eksik temel kayıtları ekler.
/// Tekrar tekrar çalıştırılabilir: var olan kaydı yeniden eklemez.
/// </summary>
public class VeriTohumlayici(
    AppDbContext db,
    UserManager<Kullanici> kullanicilar,
    RoleManager<IdentityRole<int>> roller)
{
    public async Task CalistirAsync(TohumAyarlari ayarlar)
    {
        await db.Database.MigrateAsync();

        foreach (var rol in Roller.Tumu)
            if (!await roller.RoleExistsAsync(rol))
                await roller.CreateAsync(new IdentityRole<int>(rol));

        Bolum? bolum = null;
        if (ayarlar.DemoVeri)
            bolum = await DemoKurumAsync();
        else if (!string.IsNullOrWhiteSpace(ayarlar.Fakulte))
            bolum = await KurumAsync(ayarlar.Fakulte, ayarlar.Bolumler);

        foreach (var k in ayarlar.Kullanicilar)
            await KullaniciEkleAsync(k, bolum, ayarlar.DemoVeri);

        await VarsayilanOptikSablonAsync();

        if (ayarlar.DemoVeri && bolum != null)
            await DemoDersAsync(bolum);
    }

    private async Task<Bolum> DemoKurumAsync()
    {
        var bolum = await db.Bolumler.OrderBy(b => b.Id).FirstOrDefaultAsync();
        if (bolum != null) return bolum;

        var fakulte = new Fakulte { Ad = "Teknoloji Fakültesi" };
        bolum = new Bolum { Ad = "Bilgisayar Mühendisliği", Fakulte = fakulte, BolognaAdresi = "teknoloji_fakultesi-bilgisayar_muhendisligi" };
        db.Bolumler.Add(bolum);

        if (!await db.Donemler.AnyAsync())
        {
            db.Donemler.AddRange(
                new Donem { AkademikYil = "2025-2026", Yariyil = Yariyil.Guz },
                new Donem { AkademikYil = "2025-2026", Yariyil = Yariyil.Bahar },
                new Donem { AkademikYil = "2026-2027", Yariyil = Yariyil.Guz, Aktif = true });
        }

        await db.SaveChangesAsync();
        return bolum;
    }

    /// <summary>Canlı kurulum: yalnızca kurum yapısı. Dönem, ders, öğrenci yoktur; dönemleri Dekanlık açar, dersleri bölüm Bologna'dan aktarır.</summary>
    private async Task<Bolum?> KurumAsync(string fakulteAdi, List<TohumBolum> bolumler)
    {
        var fakulte = await db.Fakulteler.FirstOrDefaultAsync(f => f.Ad == fakulteAdi);
        if (fakulte == null) db.Fakulteler.Add(fakulte = new Fakulte { Ad = fakulteAdi });
        foreach (var b in bolumler.Where(b => !string.IsNullOrWhiteSpace(b.Ad)))
            if (!await db.Bolumler.AnyAsync(x => x.Ad == b.Ad && x.Fakulte.Ad == fakulteAdi))
                db.Bolumler.Add(new Bolum { Ad = b.Ad, BolognaAdresi = b.BolognaAdresi, Fakulte = fakulte });
        await db.SaveChangesAsync();
        return await db.Bolumler.Where(b => b.FakulteId == fakulte.Id).OrderBy(b => b.Id).FirstOrDefaultAsync();
    }

    private async Task KullaniciEkleAsync(TohumKullanici t, Bolum? bolum, bool demo)
    {
        if (await kullanicilar.FindByEmailAsync(t.Eposta) != null) return;
        if (string.IsNullOrEmpty(t.Sifre))
        {
            if (!demo)
                throw new InvalidOperationException(
                    $"İlk hesabın şifresi tanımlı değil ({t.Eposta}). Şifreler dosyada tutulmaz; canlıda " +
                    "\"Tohum__Kullanicilar__<sıra>__Sifre\" ortam değişkeniyle verin.");
            // Yerel demo: şifre user-secrets'ta verilmemişse rastgele üretilir ve yalnızca konsola bir kez yazılır.
            t.Sifre = RastgeleSifre();
            Console.WriteLine($"[Demo hesap] {t.Eposta}  sifre: {t.Sifre}");
        }

        var kullanici = new Kullanici
        {
            UserName = t.Eposta,
            Email = t.Eposta,
            EmailConfirmed = true,
            AdSoyad = t.AdSoyad,
            Unvan = t.Unvan,
            BolumId = t.Roller.Contains(Roller.SistemYoneticisi) ? null
                : t.Bolum != null ? (await db.Bolumler.FirstOrDefaultAsync(b => b.Ad == t.Bolum))?.Id ?? bolum?.Id
                : bolum?.Id,
            // Demo hesaplar (yalnızca yerel) doğrudan kullanılabilir; canlıdaki ilk hesapların şifresi geçicidir ve
            // ilk girişte değiştirilmek zorundadır.
            SifreDegistirmeli = !demo
        };

        // Canlıda şifre kuralları (uzunluk, tahmin edilemezlik) uygulanır; yerel demo hesaplarda uygulanmaz.
        IdentityResult sonuc;
        if (demo)
        {
            kullanici.PasswordHash = kullanicilar.PasswordHasher.HashPassword(kullanici, t.Sifre);
            sonuc = await kullanicilar.CreateAsync(kullanici);
        }
        else sonuc = await kullanicilar.CreateAsync(kullanici, t.Sifre);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(
                $"Tohum kullanıcı oluşturulamadı ({t.Eposta}): " + string.Join("; ", sonuc.Errors.Select(e => e.Description)));

        await kullanicilar.AddToRolesAsync(kullanici, t.Roller);
    }

    private static string RastgeleSifre()
    {
        const string harfler = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        return "Demo-" + System.Security.Cryptography.RandomNumberGenerator.GetString(harfler, 8) + "7";
    }

    private const string GercekFormatAdi = "Selçuk optik formatı";

    private async Task VarsayilanOptikSablonAsync()
    {
        // Optik ana şablon Dekanlığın işidir; dekan hesabı varsa şablon onun adına kaydedilir.
        var dekan = (await kullanicilar.GetUsersInRoleAsync(Roller.Dekan)).FirstOrDefault();
        var bilgiIslem = await kullanicilar.GetUsersInRoleAsync(Roller.SistemYoneticisi);
        var yonetici = dekan ?? bilgiIslem.FirstOrDefault();
        if (yonetici == null) return;

        var mevcut = await db.OptikFormSablonlari.FirstOrDefaultAsync(s => s.Ad == GercekFormatAdi);
        if (mevcut != null)
        {
            // Önceki kurulumlarda Bilgi İşlem adına kaydedilmiş başlangıç şablonunu Dekanlığa aktar.
            if (dekan != null && bilgiIslem.Any(k => k.Id == mevcut.OnerenId))
            {
                mevcut.OnerenId = dekan.Id;
                if (mevcut.OnaylayanId != null) mevcut.OnaylayanId = dekan.Id;
                await db.SaveChangesAsync();
            }
            return;
        }

        // Hocanın verdiği gerçek optik okuyucu çıktısına göre (varsayılanlar OptikFormSablonu'nda).
        // Daha önce toplantı notlarındaki tahmini "Varsayılan format" yürürlükteyse onun yerine geçer;
        // dekanlığın onayladığı başka bir format yürürlükteyse ona dokunulmaz (yeni format onaylı ama pasif eklenir).
        var yururlukteki = await db.OptikFormSablonlari.FirstOrDefaultAsync(s => s.Yururlukte);
        var yururlugeAl = yururlukteki == null || yururlukteki.Ad == "Varsayılan format";
        if (yururlukteki != null && yururlugeAl) yururlukteki.Yururlukte = false;

        db.OptikFormSablonlari.Add(new OptikFormSablonu
        {
            Ad = GercekFormatAdi,
            Aciklama = "9 hane numara, 9 boşluk, 1 hane sınav türü, 1 boşluk, 1 kitapçık, 20 karakter ad soyad, 1 boşluk, 100 cevap",
            OnerenId = yonetici.Id,
            OnaylayanId = yonetici.Id,
            OnayDurumu = OnayDurumu.Onaylandi,
            OnayTarihi = DateTime.Now,
            Yururlukte = yururlugeAl
        });
        await db.SaveChangesAsync();
    }

    private async Task DemoDersAsync(Bolum bolum)
    {
        if (await db.Dersler.AnyAsync()) return;

        var donem = await db.Donemler.FirstAsync(d => d.Aktif);
        var baskanlar = (await kullanicilar.GetUsersInRoleAsync(Roller.BolumBaskani)).Select(k => k.Id).ToHashSet();
        var egitmenler = (await kullanicilar.GetUsersInRoleAsync(Roller.OgretimElemani)).Where(k => k.BolumId == bolum.Id).ToList();
        var hoca = egitmenler.FirstOrDefault(k => !baskanlar.Contains(k.Id));
        var baskan = egitmenler.FirstOrDefault(k => baskanlar.Contains(k.Id));

        // Demo: bir ders öğretim elemanının, bir ders bölüm başkanının. Böylece rol bazlı görünürlük denenebilir.
        // Kodlar Bologna'daki gerçek kodlardır; öğrenme çıktıları oradan çekilebilir.
        var dersler = new (Ders Ders, Kullanici? Egitmen)[]
        {
            (new Ders { Kod = "3301354", Ad = "Veri Yapıları ve Uygulamaları", Bolum = bolum }, hoca),
            (new Ders { Kod = "3301454", Ad = "Veritabanı Yönetim Sistemleri", Bolum = bolum }, baskan),
        };

        foreach (var (ders, egitmen) in dersler)
        {
            var acilis = new DersAcilis { Ders = ders, DonemId = donem.Id };
            if (egitmen != null)
                acilis.Egitmenler.Add(new DersEgitmen { KullaniciId = egitmen.Id });
            db.DersAcilislari.Add(acilis);
        }

        await db.SaveChangesAsync();
    }
}
