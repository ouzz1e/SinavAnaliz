using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services.Yetki;

namespace SinavAnaliz.Services.Yonetim;

public class KullaniciFormu
{
    public int? Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public string Eposta { get; set; } = "";
    public int? BolumId { get; set; }
    public List<string> Roller { get; set; } = [];
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Kullanıcı ekleme, düzenleme ve geçici şifre verme. Her işlem yapanın <see cref="YonetimKapsami"/>'na göre süzülür:
/// bilgi işlem dekan/yönetici hesaplarını, dekan fakültesindeki bölüm başkanı ve öğretim elemanlarını, bölüm başkanı
/// bölümündeki öğretim elemanlarını yönetir.
/// </summary>
public class KullaniciYonetimServisi(AppDbContext db, UserManager<Kullanici> kullanicilar, IslemKaydiServisi islemKaydi, YetkiServisi yetki)
{
    /// <summary>
    /// Geçici şifrenin geçerli olduğu süre: kullanıcı bu süre içinde ilk girişini yapıp kendi şifresini belirlemeli.
    /// Bir ay: yoğun dönemde birkaç hafta sonra bakan kullanıcı dışarıda kalmasın, kullanılmayan şifre de süresiz açık kalmasın.
    /// </summary>
    public static readonly TimeSpan GeciciSifreSuresi = TimeSpan.FromDays(30);

    /// <summary>Yeni kullanıcı oluşturur. Başarılıysa kullanıcıya iletilecek geçici şifreyi döner.</summary>
    public async Task<(IslemSonucu Sonuc, string? GeciciSifre)> OlusturAsync(KullaniciFormu f, YonetimKapsami k)
    {
        var yapanId = k.KullaniciId;
        if (k.BolumBaskani && !k.Dekan && !k.BilgiIslem) f.BolumId = k.BolumId;
        var hata = await DogrulaAsync(f, k);
        if (hata != null) return (IslemSonucu.Hata(hata), null);

        var kullanici = new Kullanici
        {
            UserName = f.Eposta.Trim(),
            Email = f.Eposta.Trim(),
            EmailConfirmed = true,
            AdSoyad = f.AdSoyad.Trim(),
            Unvan = string.IsNullOrWhiteSpace(f.Unvan) ? null : f.Unvan.Trim(),
            BolumId = f.BolumId,
            Aktif = true,
            SifreDegistirmeli = true,
            GeciciSifreSonTarihi = DateTime.Now.Add(GeciciSifreSuresi)
        };

        var geciciSifre = GeciciSifreUret();
        var sonuc = await kullanicilar.CreateAsync(kullanici, geciciSifre);
        if (!sonuc.Succeeded) return (IslemSonucu.Hata(string.Join(" ", sonuc.Errors.Select(e => e.Description))), null);

        await kullanicilar.AddToRolesAsync(kullanici, f.Roller);
        islemKaydi.Ekle(yapanId, "Kullanıcı oluşturuldu", $"{kullanici.Email} ({string.Join(", ", f.Roller)})");
        var devir = await BaskanligiDevretAsync(kullanici, yapanId);
        await db.SaveChangesAsync();
        return (IslemSonucu.Tamam($"{kullanici.AdSoyad} eklendi.{devir}"), geciciSifre);
    }

    public async Task<IslemSonucu> GuncelleAsync(KullaniciFormu f, YonetimKapsami k)
    {
        var yapanId = k.KullaniciId;
        if (!await yetki.YonetebildigiKullanicilar(k).AnyAsync(u => u.Id == f.Id))
            return IslemSonucu.Hata("Bu kullanıcıyı yönetme yetkiniz yok.");
        var kullanici = await kullanicilar.FindByIdAsync(f.Id.ToString()!);
        if (kullanici == null) return IslemSonucu.Hata("Kullanıcı bulunamadı.");

        // Yapanın veremeyeceği roller (ör. bölüm başkanı için "Dekan") olduğu gibi korunur.
        var oncekiRoller = await kullanicilar.GetRolesAsync(kullanici);
        f.Roller = oncekiRoller.Except(k.AtanabilirRoller).Union(f.Roller.Intersect(k.AtanabilirRoller)).ToList();
        if (k.BolumBaskani && !k.Dekan && !k.BilgiIslem) f.BolumId = k.BolumId;

        var hata = await DogrulaAsync(f, k);
        if (hata != null) return IslemSonucu.Hata(hata);

        kullanici.AdSoyad = f.AdSoyad.Trim();
        kullanici.Unvan = string.IsNullOrWhiteSpace(f.Unvan) ? null : f.Unvan.Trim();
        kullanici.BolumId = f.BolumId;
        if (!string.Equals(kullanici.Email, f.Eposta.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            kullanici.Email = f.Eposta.Trim();
            kullanici.UserName = f.Eposta.Trim();
        }

        var pasifeAlindi = kullanici.Aktif && !f.Aktif;
        kullanici.Aktif = f.Aktif;

        var sonuc = await kullanicilar.UpdateAsync(kullanici);
        if (!sonuc.Succeeded) return IslemSonucu.Hata(string.Join(" ", sonuc.Errors.Select(e => e.Description)));

        var mevcutRoller = await kullanicilar.GetRolesAsync(kullanici);
        await kullanicilar.RemoveFromRolesAsync(kullanici, mevcutRoller.Except(f.Roller));
        await kullanicilar.AddToRolesAsync(kullanici, f.Roller.Except(mevcutRoller));

        // Pasife alınan veya rolü değişen kullanıcının açık oturumu geçersiz olsun.
        if (pasifeAlindi || !mevcutRoller.ToHashSet().SetEquals(f.Roller))
            await kullanicilar.UpdateSecurityStampAsync(kullanici);

        islemKaydi.Ekle(yapanId, "Kullanıcı güncellendi", $"{kullanici.Email} ({string.Join(", ", f.Roller)}){(f.Aktif ? "" : " — pasif")}");
        var devir = kullanici.Aktif ? await BaskanligiDevretAsync(kullanici, yapanId) : "";
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{kullanici.AdSoyad} güncellendi.{devir}");
    }

    /// <summary>
    /// Her bölümün tek bölüm başkanı olur: kullanıcı bölüm başkanıysa aynı bölümdeki önceki başkanın başkanlık rolü
    /// alınır (öğretim elemanı rolü ve dersleri kalır). Kullanıcıya gösterilecek ek mesajı döner.
    /// </summary>
    private async Task<string> BaskanligiDevretAsync(Kullanici yeni, int yapanId)
    {
        if (yeni.BolumId == null || !await kullanicilar.IsInRoleAsync(yeni, Roller.BolumBaskani)) return "";
        var oncekiler = (await kullanicilar.GetUsersInRoleAsync(Roller.BolumBaskani))
            .Where(u => u.Id != yeni.Id && u.BolumId == yeni.BolumId).ToList();
        foreach (var eski in oncekiler)
        {
            await kullanicilar.RemoveFromRoleAsync(eski, Roller.BolumBaskani);
            await kullanicilar.UpdateSecurityStampAsync(eski);   // açık oturumu yeni yetkilerle yenilensin
            islemKaydi.Ekle(yapanId, "Bölüm başkanlığı devredildi", $"{eski.Email} → {yeni.Email}");
        }
        return oncekiler.Count == 0 ? "" : $" Bölüm başkanlığı {string.Join(", ", oncekiler.Select(u => u.AdSoyad))} adlı kullanıcıdan devredildi.";
    }

    /// <summary>Kullanıcıya yeni geçici şifre verir; ilk girişte değiştirmesi gerekir.</summary>
    public async Task<(IslemSonucu Sonuc, string? GeciciSifre)> GeciciSifreVerAsync(int kullaniciId, YonetimKapsami k)
    {
        var yapanId = k.KullaniciId;
        if (!await yetki.YonetebildigiKullanicilar(k).AnyAsync(u => u.Id == kullaniciId))
            return (IslemSonucu.Hata("Bu kullanıcının şifresini sıfırlama yetkiniz yok."), null);
        var kullanici = await kullanicilar.FindByIdAsync(kullaniciId.ToString());
        if (kullanici == null) return (IslemSonucu.Hata("Kullanıcı bulunamadı."), null);
        if (kullanici.Id == yapanId) return (IslemSonucu.Hata("Kendi şifrenizi 'Şifre değiştir' ekranından değiştirin."), null);

        var geciciSifre = GeciciSifreUret();
        var token = await kullanicilar.GeneratePasswordResetTokenAsync(kullanici);
        var sonuc = await kullanicilar.ResetPasswordAsync(kullanici, token, geciciSifre);
        if (!sonuc.Succeeded) return (IslemSonucu.Hata(string.Join(" ", sonuc.Errors.Select(e => e.Description))), null);

        kullanici.SifreDegistirmeli = true;
        kullanici.GeciciSifreSonTarihi = DateTime.Now.Add(GeciciSifreSuresi);
        await kullanicilar.SetLockoutEndDateAsync(kullanici, null);
        await kullanicilar.UpdateAsync(kullanici);
        islemKaydi.Ekle(yapanId, "Geçici şifre verildi", kullanici.Email);
        await db.SaveChangesAsync();
        return (IslemSonucu.Tamam($"{kullanici.AdSoyad} için geçici şifre oluşturuldu."), geciciSifre);
    }

    private async Task<string?> DogrulaAsync(KullaniciFormu f, YonetimKapsami k)
    {
        var yapanId = k.KullaniciId;
        if (f.Roller.Count == 0) return "En az bir rol seçin.";
        if (f.Roller.Any(r => !Roller.Tumu.Contains(r))) return "Geçersiz rol.";
        if (f.Id == null && f.Roller.Any(r => !k.AtanabilirRoller.Contains(r)))
            return "Bu rolü verme yetkiniz yok.";
        if (f.BolumId != null && !await yetki.YonetebildigiBolumler(k).AnyAsync(b => b.Id == f.BolumId))
            return "Bu bölüme kullanıcı ekleme yetkiniz yok.";

        var sadeceYonetici = f.Roller.All(r => r == Roller.SistemYoneticisi);
        if (!sadeceYonetici && f.BolumId == null)
            return "Öğretim elemanı, bölüm başkanı ve dekan için bölüm seçilmelidir (dekanın fakültesi bölümünden bulunur).";
        if (f.BolumId != null && !await db.Bolumler.AnyAsync(b => b.Id == f.BolumId))
            return "Seçilen bölüm bulunamadı.";

        if (f.Id == yapanId)
        {
            if (!f.Aktif) return "Kendi hesabınızı pasife alamazsınız.";
            if (!f.Roller.Contains(Roller.SistemYoneticisi)) return "Kendi bilgi işlem yöneticisi rolünüzü kaldıramazsınız.";
        }

        var eposta = f.Eposta.Trim().ToUpperInvariant();
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == eposta && u.Id != f.Id))
            return "Bu e-posta adresiyle kayıtlı başka bir kullanıcı var.";

        return null;
    }

    /// <summary>Okunması kolay geçici şifre: 4 harf + 4 rakam (karışan harfler yok). Örn: "kmtz4827".</summary>
    public static string GeciciSifreUret()
    {
        const string harfler = "abcdefghjkmnprstuvyz";
        Span<char> s = stackalloc char[8];
        for (var i = 0; i < 4; i++) s[i] = harfler[RandomNumberGenerator.GetInt32(harfler.Length)];
        for (var i = 4; i < 8; i++) s[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        return new string(s);
    }
}
