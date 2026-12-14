using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Hesap;

/// <summary>
/// Şifremi unuttum akışı:
///  1) Kullanıcı e-postasını girer → sistem bir talep kodu üretir ve ekranda gösterir.
///  2) Bölüm başkanı talebi onaylar (bölümü olmayan veya kendisi bölüm başkanı olan kullanıcıların
///     taleplerini sistem yöneticisi onaylar).
///  3) Kullanıcı e-posta + talep koduyla gelip yeni şifresini KENDİSİ belirler.
/// Şifre hiçbir aşamada başka biri tarafından görülmez veya üretilmez.
/// </summary>
public class SifreSifirlamaServisi(AppDbContext db, UserManager<Kullanici> kullanicilar, IslemKaydiServisi islemKaydi, YetkiServisi yetki)
{
    public static readonly TimeSpan TalepGecerlilikSuresi = TimeSpan.FromDays(7);

    // Karışmaması için 0/O, 1/I gibi karakterler yok.
    private const string KodKarakterleri = "ABCDEFGHJKLMNPRSTUVYZ23456789";

    /// <summary>
    /// Talep oluşturur ve kullanıcıya gösterilecek kodu döner. E-posta kayıtlı olmasa da aynı şekilde
    /// kod döner; böylece dışarıdan hangi e-postaların kayıtlı olduğu anlaşılamaz.
    /// </summary>
    public async Task<string> TalepOlusturAsync(string eposta)
    {
        var kod = KodUret();
        var kullanici = await kullanicilar.FindByEmailAsync(eposta.Trim());
        if (kullanici is not { Aktif: true }) return kod;

        // Aynı kullanıcının bekleyen eski talepleri geçersiz olur.
        var eskiler = await db.SifreSifirlamaTalepleri
            .Where(t => t.KullaniciId == kullanici.Id && t.Durum == OnayDurumu.Beklemede).ToListAsync();
        foreach (var t in eskiler)
        {
            t.Durum = OnayDurumu.Reddedildi;
            t.KararTarihi = DateTime.Now;
        }

        db.SifreSifirlamaTalepleri.Add(new SifreSifirlamaTalebi
        {
            KullaniciId = kullanici.Id,
            TalepKoduOzeti = Ozet(kod)
        });
        islemKaydi.Ekle(kullanici.Id, "Şifre sıfırlama talebi");
        await db.SaveChangesAsync();
        return kod;
    }

    /// <summary>Onaylayanın karar verebileceği talepler.</summary>
    /// <summary>
    /// Kullanıcının karar verebileceği talepler: yönetebildiği kullanıcılarınki (bölüm başkanı → bölümündeki öğretim
    /// elemanları, dekan → fakültesindeki bölüm başkanları ve öğretim elemanları, bilgi işlem → dekan ve yönetici hesapları).
    /// </summary>
    public IQueryable<SifreSifirlamaTalebi> YetkiliOlduguTalepler(YonetimKapsami k)
    {
        var kisiler = yetki.YonetebildigiKullanicilar(k).Select(u => u.Id);
        return db.SifreSifirlamaTalepleri.Where(t => kisiler.Contains(t.KullaniciId));
    }

    public async Task<IslemSonucu> KararVerAsync(int talepId, bool onay, YonetimKapsami k)
    {
        var onaylayanId = k.KullaniciId;
        var talep = await YetkiliOlduguTalepler(k).FirstOrDefaultAsync(t => t.Id == talepId);
        if (talep == null) return IslemSonucu.Hata("Talep bulunamadı veya bu talep için yetkiniz yok.");
        if (talep.Durum != OnayDurumu.Beklemede) return IslemSonucu.Hata("Bu talep için daha önce karar verilmiş.");

        talep.Durum = onay ? OnayDurumu.Onaylandi : OnayDurumu.Reddedildi;
        talep.OnaylayanId = onaylayanId;
        talep.KararTarihi = DateTime.Now;
        islemKaydi.Ekle(onaylayanId, onay ? "Şifre talebi onaylandı" : "Şifre talebi reddedildi", $"Talep #{talep.Id}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(onay ? "Talep onaylandı. Kullanıcı yeni şifresini belirleyebilir." : "Talep reddedildi.");
    }

    /// <summary>Onaylı talebin koduyla kullanıcı yeni şifresini belirler.</summary>
    public async Task<IslemSonucu> YeniSifreBelirleAsync(string eposta, string kod, string yeniSifre)
    {
        var kullanici = await kullanicilar.FindByEmailAsync(eposta.Trim());
        if (kullanici is not { Aktif: true }) return IslemSonucu.Hata("E-posta veya talep kodu hatalı.");

        var ozet = Ozet(kod.Trim().ToUpperInvariant());
        var talep = await db.SifreSifirlamaTalepleri
            .Where(t => t.KullaniciId == kullanici.Id && t.TalepKoduOzeti == ozet)
            .OrderByDescending(t => t.TalepTarihi)
            .FirstOrDefaultAsync();

        if (talep == null) return IslemSonucu.Hata("E-posta veya talep kodu hatalı.");
        if (talep.KullanimTarihi != null) return IslemSonucu.Hata("Bu talep kodu daha önce kullanılmış.");
        if (talep.Durum == OnayDurumu.Beklemede) return IslemSonucu.Hata("Talebiniz henüz bölüm başkanı tarafından onaylanmadı.");
        if (talep.Durum == OnayDurumu.Reddedildi) return IslemSonucu.Hata("Talebiniz reddedildi. Yeni bir talep oluşturabilirsiniz.");
        if (DateTime.Now - talep.TalepTarihi > TalepGecerlilikSuresi) return IslemSonucu.Hata("Talebin süresi dolmuş. Yeni bir talep oluşturun.");

        var token = await kullanicilar.GeneratePasswordResetTokenAsync(kullanici);
        var sonuc = await kullanicilar.ResetPasswordAsync(kullanici, token, yeniSifre);
        if (!sonuc.Succeeded) return IslemSonucu.Hata(string.Join(" ", sonuc.Errors.Select(e => e.Description)));

        talep.KullanimTarihi = DateTime.Now;
        kullanici.SifreDegistirmeli = false;
        kullanici.GeciciSifreSonTarihi = null;
        await kullanicilar.SetLockoutEndDateAsync(kullanici, null);
        await kullanicilar.ResetAccessFailedCountAsync(kullanici);
        await kullanicilar.UpdateAsync(kullanici);
        islemKaydi.Ekle(kullanici.Id, "Şifre sıfırlandı (talep ile)");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz.");
    }

    private static string KodUret() =>
        string.Create(8, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = KodKarakterleri[RandomNumberGenerator.GetInt32(KodKarakterleri.Length)];
        });

    private static string Ozet(string kod) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(kod)));
}
