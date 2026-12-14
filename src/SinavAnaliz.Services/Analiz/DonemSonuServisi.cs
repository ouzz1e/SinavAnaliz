using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Services.Analiz;

public record DonemSonuSatiri(
    int OgrenciId, string Numara, string AdSoyad, OgretimTuru OgretimTuru,
    SinavPuani? Vize, SinavPuani? Final, SinavPuani? Butunleme,
    int? Hbn, string Harf, string? Aciklama)
{
    /// <summary>Sınav dışı bileşen puanları (bileşen Id → puan) ve bonus.</summary>
    public Dictionary<int, decimal> Bilesenler { get; init; } = [];
    public decimal Bonus { get; init; }
}

/// <summary>OBİS'e aktarılan bir öğrencinin notu (anlık görüntü olarak JSON'da saklanır).</summary>
public record AktarilanNot(string Numara, string AdSoyad, decimal? Vize, decimal? Final, decimal? Butunleme, int? Hbn, string Harf);

public class DonemSonuTablosu
{
    public bool Hazir { get; set; }
    public string? EksikMesaji { get; set; }
    public int VizeYuzdesi { get; set; }
    public int FinalYuzdesi { get; set; }
    public List<DonemSonuSatiri> Satirlar { get; set; } = [];
    public List<HarfAraligi> Araliklar { get; set; } = [];

    /// <summary>Dersin bileşen yapısı (proje, ödev, kısa sınav ve grup içi ağırlıklar).</summary>
    public BilesenYapisi? Yapi { get; set; }

    public ObisAktarimi? SonAktarim { get; set; }

    /// <summary>Son OBİS aktarımından sonra notu değişen öğrenciler (numara → "eski → yeni").</summary>
    public Dictionary<string, string> AktarimdanSonraDegisenler { get; set; } = [];

    public bool ButunlemeVar { get; set; }

    public Dictionary<string, int> HarfDagilimi =>
        Araliklar.Select(a => a.Harf).ToDictionary(h => h, h => Satirlar.Count(s => s.Harf == h));
}

/// <summary>
/// Dönem sonu: vize + final/bütünleme puanlarından başarı notu ve harf notu; OBİS'e aktarım.
/// Aktarım anı kaydedilir; sonradan sistemde yapılan değişiklik OBİS'i etkilemez, yalnızca uyarı gösterilir.
/// </summary>
public class DonemSonuServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    public async Task<DonemSonuTablosu> HesaplaAsync(int acilisId)
    {
        var ayar = await NotKurallari.DersIcinAsync(db, acilisId);
        var tablo = new DonemSonuTablosu
        {
            VizeYuzdesi = ayar.VizeYuzdesi,
            FinalYuzdesi = ayar.FinalYuzdesi,
            Araliklar = ayar.Araliklar,
            SonAktarim = await db.ObisAktarimlari.AsNoTracking().Include(a => a.Kullanici)
                .Where(a => a.DersAcilisId == acilisId).OrderByDescending(a => a.Tarih).FirstOrDefaultAsync()
        };

        var sinavlar = await db.Sinavlar.AsNoTracking().Where(s => s.DersAcilisId == acilisId).ToListAsync();
        var hazir = sinavlar.Where(SinavServisi.SonuclarHazir).ToDictionary(s => s.Tur);
        if (!hazir.ContainsKey(SinavTuru.Vize) || !(hazir.ContainsKey(SinavTuru.Final) || hazir.ContainsKey(SinavTuru.Butunleme)))
        {
            tablo.EksikMesaji = "Dönem sonu notu için vize ve final (veya bütünleme) sınavlarının puanları girilmiş olmalı.";
            return tablo;
        }
        var yapi = await new NotBileseniServisi(db, islemKaydi).YapiAsync(acilisId);
        tablo.Yapi = yapi;
        if (!yapi.Gecerli)
        {
            tablo.EksikMesaji = $"Değerlendirme bileşenlerinin grup içi ağırlıkları %100 etmiyor (ara sınav grubu %{yapi.AraToplam}, yarıyıl sonu grubu %{yapi.FinalToplam}). Bileşenler ekranından düzeltin.";
            return tablo;
        }
        tablo.Hazir = true;
        tablo.ButunlemeVar = hazir.ContainsKey(SinavTuru.Butunleme);

        var sinavIdleri = hazir.Values.ToDictionary(s => s.Id, s => s.Tur);
        var puanlar = await db.SinavSonuclari.AsNoTracking()
            .Where(r => sinavIdleri.Keys.Contains(r.SinavId))
            .Select(r => new { r.SinavId, r.OgrenciId, r.Girmedi, Puan = r.DuzeltilmisPuan ?? r.HesaplananPuan })
            .ToListAsync();
        var puanTablosu = puanlar.ToDictionary(p => (sinavIdleri[p.SinavId], p.OgrenciId), p => new SinavPuani(p.Girmedi ? 0 : p.Puan, p.Girmedi));

        var ogrenciler = await db.DersKayitlari.AsNoTracking().Where(k => k.DersAcilisId == acilisId)
            .OrderBy(k => k.Ogrenci.Numara)
            .Select(k => new { k.OgrenciId, k.Ogrenci.Numara, k.Ogrenci.AdSoyad, k.OgretimTuru })
            .ToListAsync();

        var bilesenIdleri = yapi.Bilesenler.Select(x => x.Id).ToList();
        var bilesenPuanlari = (await db.BilesenPuanlari.AsNoTracking().Where(p => bilesenIdleri.Contains(p.NotBileseniId)).ToListAsync())
            .ToDictionary(p => (p.NotBileseniId, p.OgrenciId), p => p.Puan);
        var bonuslar = await db.BonusPuanlari.AsNoTracking().Where(p => p.DersAcilisId == acilisId).ToDictionaryAsync(p => p.OgrenciId, p => p.Puan);
        var gruplar = new GrupAgirliklari(yapi.VizeGrupIci, yapi.FinalGrupIci);

        foreach (var o in ogrenciler)
        {
            var v = puanTablosu.GetValueOrDefault((SinavTuru.Vize, o.OgrenciId));
            var f = puanTablosu.GetValueOrDefault((SinavTuru.Final, o.OgrenciId));
            var b = puanTablosu.GetValueOrDefault((SinavTuru.Butunleme, o.OgrenciId));
            var puanlari = yapi.Bilesenler.ToDictionary(x => x.Id, x => bilesenPuanlari.GetValueOrDefault((x.Id, o.OgrenciId)));
            var araDiger = yapi.Bilesenler.Where(x => x.Grup == DegerlendirmeGrubu.AraSinav).Select(x => new BilesenNotu(x.Agirlik, puanlari[x.Id])).ToList();
            var finalDiger = yapi.Bilesenler.Where(x => x.Grup == DegerlendirmeGrubu.Final).Select(x => new BilesenNotu(x.Agirlik, puanlari[x.Id])).ToList();
            var bonus = Math.Min(bonuslar.GetValueOrDefault(o.OgrenciId), yapi.EnFazlaBonus);
            var not = HarfNotuHesaplayici.Hesapla(v, f, b, ayar.VizeYuzdesi, ayar.FinalYuzdesi, tablo.Araliklar, gruplar, araDiger, finalDiger, bonus);
            tablo.Satirlar.Add(new DonemSonuSatiri(o.OgrenciId, o.Numara, o.AdSoyad, o.OgretimTuru, v, f, b, not.Hbn, not.Harf, not.Aciklama)
            {
                Bilesenler = puanlari,
                Bonus = bonus
            });
        }

        if (tablo.SonAktarim != null)
        {
            var eski = JsonSerializer.Deserialize<List<AktarilanNot>>(tablo.SonAktarim.NotlarJson)!.ToDictionary(n => n.Numara);
            foreach (var s in tablo.Satirlar)
            {
                if (!eski.TryGetValue(s.Numara, out var e))
                    tablo.AktarimdanSonraDegisenler[s.Numara] = "aktarımda yoktu";
                else if (e.Hbn != s.Hbn || e.Harf != s.Harf)
                    tablo.AktarimdanSonraDegisenler[s.Numara] = $"{e.Hbn} {e.Harf} → {s.Hbn} {s.Harf}";
            }
        }
        return tablo;
    }

    /// <summary>O anki notların anlık görüntüsünü kaydeder ve aktarım kaydının Id'sini döner.</summary>
    public async Task<(IslemSonucu Sonuc, int? AktarimId)> ObisAktarAsync(int acilisId, int yapanId)
    {
        var tablo = await HesaplaAsync(acilisId);
        if (!tablo.Hazir) return (IslemSonucu.Hata(tablo.EksikMesaji!), null);

        var ders = await db.DersAcilislari.AsNoTracking().Where(a => a.Id == acilisId)
            .Select(a => new { a.Ders.Kod, a.Donem.AkademikYil, a.Donem.Yariyil }).FirstAsync();
        var notlar = tablo.Satirlar.Select(s => new AktarilanNot(
            s.Numara, s.AdSoyad,
            s.Vize is { Girmedi: false } ? s.Vize.Puan : null,
            s.Final is { Girmedi: false } ? s.Final.Puan : null,
            s.Butunleme is { Girmedi: false } ? s.Butunleme.Puan : null,
            s.Hbn, s.Harf)).ToList();

        var aktarim = new ObisAktarimi
        {
            DersAcilisId = acilisId,
            KullaniciId = yapanId,
            DosyaAdi = $"{ders.Kod}_{ders.AkademikYil}_{ders.Yariyil}_OBIS_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
            NotlarJson = JsonSerializer.Serialize(notlar)
        };
        db.ObisAktarimlari.Add(aktarim);
        islemKaydi.Ekle(yapanId, "OBİS'e aktarım", $"Açılış #{acilisId}: {notlar.Count} öğrenci");
        await db.SaveChangesAsync();
        return (IslemSonucu.Tamam($"Notlar OBİS aktarımı için kaydedildi ({notlar.Count} öğrenci). Dosya indiriliyor."), aktarim.Id);
    }

    /// <summary>Dönem sonunu kesinleştirir: ders açılışı salt okunur olur. Notlar hesaplanabilir durumda olmalı.</summary>
    public async Task<IslemSonucu> KesinlestirAsync(int acilisId, int yapanId)
    {
        var acilis = await db.DersAcilislari.FindAsync(acilisId);
        if (acilis == null) return IslemSonucu.Hata("Ders bulunamadı.");
        if (acilis.KesinlesmeTarihi != null) return IslemSonucu.Hata("Ders zaten kesinleştirilmiş.");

        var tablo = await HesaplaAsync(acilisId);
        if (!tablo.Hazir) return IslemSonucu.Hata("Kesinleştirmek için dönem sonu notları hazır olmalı. " + tablo.EksikMesaji);

        acilis.KesinlesmeTarihi = DateTime.Now;
        await NotKurallari.SabitleAsync(db, [acilis]);
        islemKaydi.Ekle(yapanId, "Dönem sonu kesinleştirildi", $"Açılış #{acilisId}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Dönem sonu kesinleştirildi. Öğrenme çıktıları, eşleştirmeler, sınavlar ve puanlar artık değiştirilemez.");
    }

    /// <summary>Kesinleşmiş dersin kilidini açar (bölüm başkanı). Gerekçe işlem kaydına yazılır.</summary>
    public async Task<IslemSonucu> KilidiAcAsync(int acilisId, string? gerekce, int yapanId)
    {
        gerekce = gerekce?.Trim();
        if (string.IsNullOrEmpty(gerekce)) return IslemSonucu.Hata("Kilidi açmak için gerekçe yazın.");
        var acilis = await db.DersAcilislari.FindAsync(acilisId);
        if (acilis == null) return IslemSonucu.Hata("Ders bulunamadı.");
        if (acilis.KesinlesmeTarihi == null) return IslemSonucu.Hata("Ders kesinleştirilmemiş.");

        acilis.KesinlesmeTarihi = null;
        islemKaydi.Ekle(yapanId, "Dönem sonu kilidi açıldı", $"Açılış #{acilisId}: {gerekce}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Kilit açıldı; ders yeniden düzenlenebilir. Düzeltmeden sonra yeniden kesinleştirilmeli.");
    }

    /// <summary>Kaydedilmiş aktarımdan Excel üretir; dosya her zaman aktarım anındaki notları içerir.</summary>
    public static byte[] ObisExceli(ObisAktarimi aktarim, string baslik)
    {
        var notlar = JsonSerializer.Deserialize<List<AktarilanNot>>(aktarim.NotlarJson)!;
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Notlar");
        s.Cell(1, 1).Value = baslik;
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(2, 1).Value = $"Aktarım: {aktarim.Tarih:dd.MM.yyyy HH:mm}";

        string[] basliklar = ["Öğrenci No", "Ad Soyad", "Vize", "Final", "Bütünleme", "Başarı Notu", "Harf Notu"];
        for (var i = 0; i < basliklar.Length; i++) s.Cell(4, i + 1).Value = basliklar[i];
        s.Range(4, 1, 4, basliklar.Length).Style.Font.Bold = true;

        for (var r = 0; r < notlar.Count; r++)
        {
            var n = notlar[r];
            var satir = 5 + r;
            s.Cell(satir, 1).SetValue(n.Numara);
            s.Cell(satir, 2).Value = n.AdSoyad;
            if (n.Vize != null) s.Cell(satir, 3).Value = n.Vize.Value;
            if (n.Final != null) s.Cell(satir, 4).Value = n.Final.Value;
            if (n.Butunleme != null) s.Cell(satir, 5).Value = n.Butunleme.Value;
            if (n.Hbn != null) s.Cell(satir, 6).Value = n.Hbn.Value;
            s.Cell(satir, 7).Value = n.Harf;
        }
        s.Columns().AdjustToContents();
        s.SheetView.FreezeRows(4);

        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }
}
