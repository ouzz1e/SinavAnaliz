using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Sinavlar;
using SinavAnaliz.Services.Yonetim;

namespace SinavAnaliz.Services.Bologna;

public enum AktarimDurumu { Yeni, Guncel, Degisti }

/// <param name="Degisenler">Katalogdaki dersle farklı alanlar: "Ad: X → Y" gibi.</param>
/// <param name="AcilisVar">Seçili dönemde ders zaten açılmış mı.</param>
/// <param name="EgitmenId">Bologna koordinatörüyle adı eşleşen öğretim elemanı (öneri).</param>
public record BolognaDersSatiri(BolognaPlanDersi Plan, int? DersId, AktarimDurumu Durum, List<string> Degisenler,
    bool AcilisVar, int? EgitmenId, string? EgitmenAdi);

public record BolognaDersAktarimSonucu(int Eklenen, int Guncellenen, int Acilan, int EgitmenAtanan, int CiktiAktarilan, List<string> Sorunlar);

/// <summary>
/// Bölüm başkanlığının derslerini Bologna ders planından aktarması: ders kataloğu (kod, ad, sınıf, yarıyıl, tür, AKTS,
/// dil, koordinatör) eklenir ya da güncellenir; istenirse dersler seçili dönemde açılır, koordinatörü sistemde kayıtlı
/// öğretim elemanıyla adından eşleşirse sorumlu atanır ve öğrenme çıktıları getirilir. Eşleşmeyen dersin öğretim elemanını
/// bölüm başkanı sonra "Dönemlik dersler" ekranından atar.
/// </summary>
public class BolognaDersAktarimServisi(AppDbContext db, BolognaServisi bologna, DersServisi dersler,
    OgrenmeCiktisiServisi ciktilar, IslemKaydiServisi islemKaydi)
{
    public async Task<(List<BolognaDersSatiri>? Satirlar, string? Hata)> OnizleAsync(int bolumId, int donemId, CancellationToken iptal = default)
    {
        var adres = await db.Bolumler.Where(b => b.Id == bolumId).Select(b => b.BolognaAdresi).FirstOrDefaultAsync(iptal);
        if (adres == null) return (null, "Bölümün Bologna adresi tanımlı değil. Dekanlık Yönetim → Fakülte ve bölümler ekranından ekleyebilir.");

        var (plan, hata) = await bologna.DersPlaniGetirAsync(adres, iptal);
        if (plan == null) return (null, hata);

        var katalog = await db.Dersler.AsNoTracking().Where(d => d.BolumId == bolumId).ToListAsync(iptal);
        var kodla = katalog.ToDictionary(d => d.Kod, StringComparer.OrdinalIgnoreCase);
        var acik = (await db.DersAcilislari.Where(a => a.DonemId == donemId && a.Ders.BolumId == bolumId).Select(a => a.Ders.Kod).ToListAsync(iptal))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var egitmenler = await EgitmenSozluguAsync();

        return (plan.Select(p =>
        {
            kodla.TryGetValue(p.Kod, out var d);
            var degisen = d == null ? [] : Farklar(d, p);
            var eslesen = p.Koordinator != null && egitmenler.TryGetValue(AdAnahtari(p.Koordinator), out var e) ? e : default;
            return new BolognaDersSatiri(p, d?.Id, d == null ? AktarimDurumu.Yeni : degisen.Count > 0 ? AktarimDurumu.Degisti : AktarimDurumu.Guncel,
                degisen, acik.Contains(p.Kod), eslesen.Id == 0 ? null : eslesen.Id, eslesen.Ad);
        }).ToList(), null);
    }

    public async Task<BolognaDersAktarimSonucu> AktarAsync(int bolumId, int donemId, IReadOnlyCollection<string> kodlar, bool donemdeAc,
        int yapanId, CancellationToken iptal = default)
    {
        var sonuc = new BolognaDersAktarimSonucu(0, 0, 0, 0, 0, []);
        var (satirlar, hata) = await OnizleAsync(bolumId, donemId, iptal);
        if (satirlar == null) { sonuc.Sorunlar.Add(hata!); return sonuc; }

        var secilen = kodlar.ToHashSet(StringComparer.OrdinalIgnoreCase);
        int eklenen = 0, guncellenen = 0, acilan = 0, atanan = 0, cikti = 0;
        foreach (var s in satirlar.Where(s => secilen.Contains(s.Plan.Kod)))
        {
            var ders = s.DersId is int id ? await db.Dersler.FirstAsync(d => d.Id == id, iptal) : null;
            if (ders == null)
            {
                ders = new Ders { BolumId = bolumId, Kod = DersServisi.DersKoduDuzenle(s.Plan.Kod) };
                db.Dersler.Add(ders);
                eklenen++;
            }
            else if (s.Durum == AktarimDurumu.Degisti) guncellenen++;
            Uygula(ders, s.Plan);
            await db.SaveChangesAsync(iptal);

            if (!donemdeAc || s.AcilisVar) continue;
            var acilis = new DersAcilis { DersId = ders.Id, DonemId = donemId };
            if (s.EgitmenId is int egitmen) { acilis.Egitmenler.Add(new DersEgitmen { KullaniciId = egitmen }); atanan++; }
            db.DersAcilislari.Add(acilis);
            await db.SaveChangesAsync(iptal);
            acilan++;

            // Yeni açılan dersin öğrenme çıktıları da Bologna'dan gelir.
            var adres = (await db.Bolumler.FindAsync([bolumId], iptal))!.BolognaAdresi!;
            var (ayrinti, ayrintiHatasi) = await bologna.DersGetirAsync(adres, ders.Kod, iptal);
            if (ayrinti == null) sonuc.Sorunlar.Add($"{ders.Kod}: öğrenme çıktıları getirilemedi ({ayrintiHatasi})");
            else if (ayrinti.Ciktilar.Count > 0) cikti += await ciktilar.BolognaCiktilariniEkleAsync(acilis.Id, ayrinti.Ciktilar, yapanId);
        }

        islemKaydi.Ekle(yapanId, "Bologna'dan ders aktarıldı",
            $"Bölüm #{bolumId}, dönem #{donemId}: {eklenen} yeni, {guncellenen} güncellenen, {acilan} açılan ders, {atanan} öğretim elemanı ataması");
        await db.SaveChangesAsync(iptal);
        return sonuc with { Eklenen = eklenen, Guncellenen = guncellenen, Acilan = acilan, EgitmenAtanan = atanan, CiktiAktarilan = cikti };
    }

    private static void Uygula(Ders d, BolognaPlanDersi p)
    {
        d.Ad = BuyukHarfDuzelt(p.Ad);
        d.Sinif = p.Sinif;
        d.Yariyil = p.Bahar switch { true => Yariyil.Bahar, false => Yariyil.Guz, null => d.Yariyil };
        d.Zorunlu = p.Zorunlu;
        d.Akts = p.Akts;
        d.Dil = p.Dil;
        d.BolognaKoordinator = p.Koordinator;
        d.BolognaGuncellemeTarihi = DateTime.Now;
    }

    private static List<string> Farklar(Ders d, BolognaPlanDersi p)
    {
        var f = new List<string>();
        if (!string.Equals(d.Ad, BuyukHarfDuzelt(p.Ad), StringComparison.CurrentCultureIgnoreCase)) f.Add($"Ad: {d.Ad} → {BuyukHarfDuzelt(p.Ad)}");
        if (d.Akts != p.Akts) f.Add($"AKTS: {d.Akts?.ToString() ?? "—"} → {p.Akts?.ToString() ?? "—"}");
        if (d.Zorunlu != p.Zorunlu) f.Add($"Tür: {(p.Zorunlu ? "zorunlu" : "seçmeli")}");
        if (d.Sinif != p.Sinif) f.Add($"Sınıf: {d.Sinif?.ToString() ?? "—"} → {p.Sinif?.ToString() ?? "—"}");
        if (p.Bahar != null && d.Yariyil != (p.Bahar.Value ? Yariyil.Bahar : Yariyil.Guz)) f.Add($"Yarıyıl: {(p.Bahar.Value ? "bahar" : "güz")}");
        if (!string.Equals(d.BolognaKoordinator, p.Koordinator, StringComparison.CurrentCultureIgnoreCase)) f.Add($"Koordinatör: {p.Koordinator ?? "—"}");
        return f;
    }

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Bologna adları büyük harfle yazar ("VERİ YAPILARI"); katalogda "Veri Yapıları" gibi görünsün.</summary>
    public static string BuyukHarfDuzelt(string ad)
    {
        if (ad.Any(char.IsLower)) return ad.Trim();
        var kucukKalanlar = new HashSet<string> { "ve", "ile", "için", "de", "da" };
        var kelimeler = ad.Trim().ToLower(Tr).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', kelimeler.Select((k, i) => i > 0 && kucukKalanlar.Contains(k) ? k
            : k.Length <= 3 && k.All(c => !"aeıioöuü".Contains(c)) ? k.ToUpper(Tr)   // "II", "CAD" gibi kısaltmalar
            : char.ToUpper(k[0], Tr) + k[1..]));
    }

    /// <summary>Unvanlar ve harf farkları atılmış ad: "Dr. Öğr. Üyesi Sema Servi" = "SEMA SERVİ".</summary>
    public static string AdAnahtari(string ad)
    {
        string[] unvanlar = ["PROF.", "DOÇ.", "DR.", "ÖĞR.", "ÜYESİ", "GÖR.", "ARŞ.", "ÖĞRETİM", "GÖREVLİSİ", "ELEMANI", "UZM."];
        return string.Join(' ', ad.ToUpper(Tr).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(k => !unvanlar.Contains(k)));
    }

    private async Task<Dictionary<string, (int Id, string Ad)>> EgitmenSozluguAsync()
    {
        var adaylar = await dersler.EgitmenAdaylari().Select(u => new { u.Id, u.AdSoyad, u.Unvan }).ToListAsync();
        return adaylar.GroupBy(u => AdAnahtari(u.AdSoyad))
            .Where(g => g.Count() == 1)   // aynı adlı iki kişi varsa öneri yapılmaz
            .ToDictionary(g => g.Key, g => (g.First().Id, (g.First().Unvan != null ? g.First().Unvan + " " : "") + g.First().AdSoyad));
    }
}
