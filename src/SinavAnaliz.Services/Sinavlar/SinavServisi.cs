using System.Text;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Dosya;

namespace SinavAnaliz.Services.Sinavlar;

public class KitapcikGirdisi
{
    public string Kitapcik { get; set; } = "A";
    public string Cevaplar { get; set; } = "";
    public string? CokluDogrular { get; set; }

    /// <summary>Bu kitapçıktaki soruların A kitapçığındaki karşılıkları ("25,24,..."). A için boş.</summary>
    public string? Siralama { get; set; }

    /// <summary>Şık sırası A'dan farklı sorular: "3:BACDE; 7:CABED" (bu kitapçığın soru no : şıkların A'daki harfleri). A için boş.</summary>
    public string? SikSiralamasi { get; set; }
}

public class CevapAnahtariGirdisi
{
    public int SoruSayisi { get; set; }
    public string? IptalSorular { get; set; }
    public List<KitapcikGirdisi> Kitapciklar { get; set; } = [];

    /// <summary>Kitapçık belgesinden çıkarılan soru metinleri (A numarasıyla, 0. eleman 1. soru); boşsa dokunulmaz.</summary>
    public List<string?> SoruMetinleri { get; set; } = [];

    /// <summary>Anahtarın kaynağı (raporda gösterilir).</summary>
    public string? Kaynak { get; set; }

    /// <summary>Öğretim elemanı anahtarı kontrol edip onayladı mı? Onaysız kayıt yapılmaz.</summary>
    public bool Onaylandi { get; set; }
}

/// <summary>Eşleştirme adımında bir optik satırı için hocanın kararı.</summary>
public record EslestirmeSecimi(int SatirNo, int? OgrenciId, string? Kitapcik);

/// <summary>
/// Sınav girişi sihirbazının iş kuralları:
///   1) Optik dosyası → 2) Cevap anahtarı → 3) Öğrenci eşleştirme → 4) Puanlar → 5) Öğrenme çıktıları
/// Önceki bir adım değişirse sonraki adımların verisi tutarlı kalacak şekilde yeniden hesaplanır.
/// </summary>
public class SinavServisi(AppDbContext db, OptikFormServisi optikFormlar, IslemKaydiServisi islemKaydi)
{
    public const decimal ToplamPuan = 100;

    // ---------- Oluşturma ----------

    public async Task<(IslemSonucu Sonuc, int? SinavId)> OlusturAsync(int acilisId, SinavTuru tur, SoruTipi tip, int yapanId)
    {
        if (await db.Sinavlar.AnyAsync(s => s.DersAcilisId == acilisId && s.Tur == tur))
            return (IslemSonucu.Hata($"Bu derste {TurAdi(tur)} sınavı zaten var."), null);
        if (!await db.DersKayitlari.AnyAsync(k => k.DersAcilisId == acilisId))
            return (IslemSonucu.Hata("Önce sınıf listesini yükleyin."), null);

        var sinav = new Sinav { DersAcilisId = acilisId, Tur = tur, SoruTipi = tip, OlusturanId = yapanId, ToplamPuan = ToplamPuan };
        db.Sinavlar.Add(sinav);
        islemKaydi.Ekle(yapanId, "Sınav girişi başladı", $"Açılış #{acilisId}, {tur}, {tip}");
        await db.SaveChangesAsync();
        return (IslemSonucu.Tamam(), sinav.Id);
    }

    public async Task<IslemSonucu> SilAsync(int sinavId, int yapanId)
    {
        var sinav = await db.Sinavlar.FindAsync(sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        db.Sinavlar.Remove(sinav);
        islemKaydi.Ekle(yapanId, "Sınav silindi", $"Sınav #{sinavId} ({sinav.Tur})");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{TurAdi(sinav.Tur)} sınavı silindi.");
    }

    /// <summary>
    /// Henüz hiç veri girilmemiş sınavın tipi değiştirilebilir (çoktan seçmeli ↔ açık uçlu).
    /// Optik dosyası yüklendiyse veya sorular kaydedildiyse sınav Taslak'tan çıkmıştır; o zaman silinip yeniden başlatılmalı.
    /// </summary>
    public static bool TipDegistirilebilir(Sinav s) => s.Durum == SinavDurumu.Taslak && s.OptikDosyaIcerigi == null;

    public async Task<IslemSonucu> TipDegistirAsync(int sinavId, int yapanId)
    {
        var sinav = await db.Sinavlar.FindAsync(sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        if (!TipDegistirilebilir(sinav)
            || await db.Sorular.AnyAsync(s => s.SinavId == sinavId)
            || await db.SinavSonuclari.AnyAsync(s => s.SinavId == sinavId))
            return IslemSonucu.Hata("Bu sınava veri girilmiş; tipi değiştirilemez. Gerekirse sınavı silip yeniden başlatın.");

        sinav.SoruTipi = sinav.SoruTipi == SoruTipi.CoktanSecmeli ? SoruTipi.AcikUclu : SoruTipi.CoktanSecmeli;
        sinav.GuncellemeTarihi = DateTime.Now;
        islemKaydi.Ekle(yapanId, "Sınav tipi değiştirildi", $"Sınav #{sinavId} → {sinav.SoruTipi}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"Sınav tipi {(sinav.SoruTipi == SoruTipi.CoktanSecmeli ? "çoktan seçmeli" : "açık uçlu")} olarak değiştirildi.");
    }

    // ---------- 1) Optik dosyası ----------

    public async Task<(IslemSonucu Sonuc, OptikOkumaSonucu? Okuma)> OptikYukleAsync(int sinavId, byte[] icerik, int yapanId)
    {
        var sinav = await db.Sinavlar.Include(s => s.Sonuclar).FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null) return (IslemSonucu.Hata("Sınav bulunamadı."), null);

        var sablon = await optikFormlar.YururluktekiAsync();
        if (sablon == null) return (IslemSonucu.Hata("Yürürlükte bir optik form şablonu yok. Dekanlığa başvurun."), null);

        var okuma = OptikDosyaOkuyucu.Oku(icerik, sablon);
        if (okuma.Ogrenciler.Count == 0)
            return (IslemSonucu.Hata("Dosyada öğrenci satırı bulunamadı. Doğru dosyayı ve formatı kontrol edin."), okuma);

        // Optik dosya değişirse eski eşleştirme ve puanlar geçersizdir.
        db.SinavSonuclari.RemoveRange(sinav.Sonuclar);

        // Metin olarak (UTF-8) saklanır; Türkçe karakterler yükleme anında doğru çözülmüş olur.
        sinav.OptikDosyaIcerigi = OptikDosyaOkuyucu.MetneCevir(icerik).Metin;
        sinav.OptikFormSablonuId = sablon.Id;
        sinav.Durum = SinavDurumu.CevapAnahtari;
        sinav.GuncellemeTarihi = DateTime.Now;

        islemKaydi.Ekle(yapanId, "Optik dosyası yüklendi", $"Sınav #{sinavId}: {okuma.Ogrenciler.Count} öğrenci, {okuma.CevapAnahtarlari.Count} anahtar satırı");
        await db.SaveChangesAsync();

        var mesaj = $"{okuma.Ogrenciler.Count} öğrenci satırı okundu";
        if (okuma.CevapAnahtarlari.Count > 0) mesaj += $", {okuma.CevapAnahtarlari.Count} cevap anahtarı satırı bulundu";
        var farkliTur = okuma.Ogrenciler.Count(o => o.SinavTuru != null && o.SinavTuru != sinav.Tur);
        if (farkliTur > 0) mesaj += $". Dikkat: {farkliTur} satırda sınav türü {TurAdi(sinav.Tur)} değil";
        return (IslemSonucu.Tamam(mesaj + "."), okuma);
    }

    /// <summary>Sınava kayıtlı optik dosyasını, yüklendiği andaki formatla yeniden okur.</summary>
    public async Task<OptikOkumaSonucu?> OptikOkuAsync(Sinav sinav)
    {
        if (sinav.OptikDosyaIcerigi == null || sinav.OptikFormSablonuId == null) return null;
        var sablon = await db.OptikFormSablonlari.AsNoTracking().FirstAsync(s => s.Id == sinav.OptikFormSablonuId);
        return OptikDosyaOkuyucu.Oku(Encoding.UTF8.GetBytes(sinav.OptikDosyaIcerigi), sablon);
    }

    // ---------- 2) Cevap anahtarı ----------

    /// <summary>Yönerge 5/3: test (çoktan seçmeli) sınavında en az 25 soru; uyarıdır, kaydı engellemez.</summary>
    public const int EnAzTestSorusu = 25;

    public async Task<IslemSonucu> CevapAnahtariKaydetAsync(int sinavId, CevapAnahtariGirdisi g, int yapanId)
    {
        var sinav = await SinavYukleAsync(sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");

        if (!g.Onaylandi) return IslemSonucu.Hata("Cevap anahtarını kontrol edip \"Kontrol ettim, onaylıyorum\" kutusunu işaretleyin; onaylanmamış anahtarla değerlendirme yapılmaz.");
        if (g.SoruSayisi is < 1 or > 200) return IslemSonucu.Hata("Soru sayısı 1 ile 200 arasında olmalı.");
        if (g.Kitapciklar.Count is < 1 or > 4) return IslemSonucu.Hata("Kitapçık sayısı 1 ile 4 arasında olmalı.");

        var (iptaller, iptalHatasi) = PuanlamaHesaplayici.NumaralariCoz(g.IptalSorular, g.SoruSayisi);
        if (iptalHatasi != null) return IslemSonucu.Hata(iptalHatasi);

        var anahtarlar = new List<CevapAnahtari>();
        foreach (var k in g.Kitapciklar)
        {
            var cevaplar = (k.Cevaplar ?? "").ToUpperInvariant().Replace(" ", "");
            if (cevaplar.Length != g.SoruSayisi)
                return IslemSonucu.Hata($"{k.Kitapcik} kitapçığı: {g.SoruSayisi} cevap olmalı, {cevaplar.Length} girildi.");
            var gecersiz = cevaplar.Select((c, i) => (c, i)).FirstOrDefault(x => !PuanlamaHesaplayici.Siklar.Contains(x.c));
            if (gecersiz != default)
                return IslemSonucu.Hata($"{k.Kitapcik} kitapçığı {gecersiz.i + 1}. soru: \"{gecersiz.c}\" geçerli bir şık değil (A–E).");

            var (coklu, cokluHatasi) = PuanlamaHesaplayici.CokluDogrulariCoz(k.CokluDogrular, g.SoruSayisi);
            if (cokluHatasi != null) return IslemSonucu.Hata($"{k.Kitapcik} kitapçığı: {cokluHatasi}");

            if (k.Kitapcik != "A" && string.IsNullOrWhiteSpace(k.Siralama))
                return IslemSonucu.Hata($"{k.Kitapcik} kitapçığı: soruların A kitapçığındaki karşılıkları girilmedi.");
            var (siralama, siraHatasi) = k.Kitapcik == "A" ? (null, null) : PuanlamaHesaplayici.SiralamayiCoz(k.Siralama, g.SoruSayisi);
            if (siraHatasi != null) return IslemSonucu.Hata($"{k.Kitapcik} kitapçığı: {siraHatasi}");
            var (sikSirasi, sikHatasi) = k.Kitapcik == "A" ? ([], null) : PuanlamaHesaplayici.SikSiralamasiniCoz(k.SikSiralamasi, g.SoruSayisi);
            if (sikHatasi != null) return IslemSonucu.Hata($"{k.Kitapcik} kitapçığı: {sikHatasi}");

            anahtarlar.Add(new CevapAnahtari
            {
                Kitapcik = k.Kitapcik,
                Cevaplar = cevaplar,
                CokluDogrular = coklu.Count > 0 ? PuanlamaHesaplayici.CokluDogrulariYaz(coklu) : null,
                SoruSiralamasi = siralama == null ? null : string.Join(",", siralama),
                SikSiralamasi = sikSirasi.Count > 0 ? PuanlamaHesaplayici.SikSiralamasiniYaz(sikSirasi) : null
            });
        }

        // Sorular numarasıyla korunur: metinleri ve öğrenme çıktısı eşleşmeleri kaybolmasın.
        var soruPuani = ToplamPuan / g.SoruSayisi;
        var mevcut = sinav.Sorular.ToDictionary(s => s.No);
        for (var no = 1; no <= g.SoruSayisi; no++)
        {
            if (!mevcut.TryGetValue(no, out var soru))
            {
                soru = new Soru { No = no };
                sinav.Sorular.Add(soru);
            }
            soru.MaxPuan = soruPuani;
            soru.Iptal = iptaller.Contains(no);
            if (no <= g.SoruMetinleri.Count && !string.IsNullOrWhiteSpace(g.SoruMetinleri[no - 1]))
                soru.Metin = g.SoruMetinleri[no - 1]!.Trim()[..Math.Min(g.SoruMetinleri[no - 1]!.Trim().Length, 2000)];
        }
        foreach (var fazla in sinav.Sorular.Where(s => s.No > g.SoruSayisi).ToList())
        {
            db.SoruPuanlari.RemoveRange(db.SoruPuanlari.Where(p => p.SoruId == fazla.Id));
            sinav.Sorular.Remove(fazla);
        }

        db.CevapAnahtarlari.RemoveRange(sinav.CevapAnahtarlari);
        foreach (var a in anahtarlar) sinav.CevapAnahtarlari.Add(a);
        sinav.SoruSayisi = g.SoruSayisi;
        sinav.KitapcikSayisi = anahtarlar.Count;
        sinav.AnahtarKaynagi = string.IsNullOrWhiteSpace(g.Kaynak) ? "Elle giriş" : g.Kaynak.Trim()[..Math.Min(g.Kaynak.Trim().Length, 100)];
        sinav.AnahtarOnaylayanId = yapanId;
        sinav.AnahtarOnayTarihi = DateTime.Now;
        if (sinav.Durum < SinavDurumu.Eslestirme) sinav.Durum = SinavDurumu.Eslestirme;
        sinav.GuncellemeTarihi = DateTime.Now;
        await db.SaveChangesAsync();

        // Anahtar değiştiyse ve öğrenciler zaten eşleştirilmişse puanlar hemen yeniden hesaplanır.
        var yenidenPuanlandi = false;
        if (sinav.Sonuclar.Count > 0)
        {
            foreach (var s in sinav.Sonuclar) s.DuzeltilmisPuan = null; // eski anahtara göre yapılmış düzeltmeler geçersiz
            await PuanlaAsync(sinav);
            yenidenPuanlandi = true;
        }

        islemKaydi.Ekle(yapanId, "Cevap anahtarı onaylandı", $"Sınav #{sinavId}: {g.SoruSayisi} soru, {anahtarlar.Count} kitapçık, iptal: {string.Join(",", iptaller)}; kaynak: {sinav.AnahtarKaynagi}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam((yenidenPuanlandi
            ? "Cevap anahtarı kaydedildi ve puanlar yeniden hesaplandı (elle yapılan düzeltmeler sıfırlandı)."
            : "Cevap anahtarı kaydedildi.")
            + (g.SoruSayisi < EnAzTestSorusu ? $" Not: Ölçme ve Değerlendirme Yönergesi Madde 5(3)'e göre test sınavında en az {EnAzTestSorusu} soru olmalı." : ""));
    }

    // ---------- 3) Eşleştirme ----------

    public async Task<EslesmeSonucu?> EslestirmeHazirlaAsync(Sinav sinav)
    {
        var okuma = await OptikOkuAsync(sinav);
        if (okuma == null) return null;
        return OgrenciEslestirici.Eslestir(okuma.Ogrenciler, await ListeAsync(sinav.DersAcilisId));
    }

    public Task<List<ListeOgrencisi>> ListeAsync(int acilisId) =>
        db.DersKayitlari.AsNoTracking()
            .Where(k => k.DersAcilisId == acilisId)
            .OrderBy(k => k.Ogrenci.Numara)
            .Select(k => new ListeOgrencisi(k.OgrenciId, k.Ogrenci.Numara, k.Ogrenci.AdSoyad))
            .ToListAsync();

    public async Task<IslemSonucu> EslestirmeKaydetAsync(int sinavId, IReadOnlyList<EslestirmeSecimi> secimler, int yapanId)
    {
        var sinav = await SinavYukleAsync(sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        if (sinav.CevapAnahtarlari.Count == 0) return IslemSonucu.Hata("Önce cevap anahtarını kaydedin.");

        var okuma = await OptikOkuAsync(sinav);
        if (okuma == null) return IslemSonucu.Hata("Önce optik dosyasını yükleyin.");

        var liste = (await ListeAsync(sinav.DersAcilisId)).ToDictionary(o => o.OgrenciId);
        var satirlar = okuma.Ogrenciler.ToDictionary(s => s.SatirNo);
        var kitapciklar = sinav.CevapAnahtarlari.Select(a => a.Kitapcik).ToHashSet();

        var secilen = new Dictionary<int, (OptikSatir Satir, string Kitapcik)>();
        foreach (var s in secimler.Where(s => s.OgrenciId != null))
        {
            if (!satirlar.TryGetValue(s.SatirNo, out var satir)) return IslemSonucu.Hata($"{s.SatirNo}. satır optik dosyada yok.");
            if (!liste.TryGetValue(s.OgrenciId!.Value, out var ogr)) return IslemSonucu.Hata("Seçilen öğrenci bu dersin listesinde değil.");
            if (secilen.ContainsKey(ogr.OgrenciId))
                return IslemSonucu.Hata($"{ogr.Numara} {ogr.AdSoyad} birden fazla optik satırına eşleştirilmiş.");

            var kitapcik = KitapcikCoz(s.Kitapcik ?? satir.Kitapcik, kitapciklar);
            if (kitapcik == null)
                return IslemSonucu.Hata($"{ogr.Numara} {ogr.AdSoyad}: kitapçık türü okunamadı; listeden seçin.");
            secilen[ogr.OgrenciId] = (satir, kitapcik);
        }

        // Aynı öğrenci aynı cevaplarla kaldıysa elle yapılmış puan düzeltmesi korunur.
        var eskiler = sinav.Sonuclar.ToDictionary(s => s.OgrenciId);
        db.SinavSonuclari.RemoveRange(sinav.Sonuclar);
        sinav.Sonuclar.Clear();

        foreach (var ogr in liste.Values)
        {
            var sonuc = new SinavSonucu { OgrenciId = ogr.OgrenciId };
            if (secilen.TryGetValue(ogr.OgrenciId, out var x))
            {
                sonuc.Kitapcik = x.Kitapcik;
                sonuc.OptikCevaplar = x.Satir.Cevaplar;
                sonuc.OptikSatirNo = x.Satir.SatirNo;
                if (eskiler.TryGetValue(ogr.OgrenciId, out var eski) && eski.OptikCevaplar == x.Satir.Cevaplar && eski.Kitapcik == x.Kitapcik)
                    sonuc.DuzeltilmisPuan = eski.DuzeltilmisPuan;
            }
            else
            {
                sonuc.Girmedi = true;
            }
            sinav.Sonuclar.Add(sonuc);
        }

        await db.SaveChangesAsync();
        await PuanlaAsync(sinav);
        if (sinav.Durum < SinavDurumu.Puanlar) sinav.Durum = SinavDurumu.Puanlar;
        sinav.GuncellemeTarihi = DateTime.Now;

        var girmeyen = liste.Count - secilen.Count;
        var yoksayilan = okuma.Ogrenciler.Count - secilen.Count;
        islemKaydi.Ekle(yapanId, "Öğrenciler eşleştirildi", $"Sınav #{sinavId}: {secilen.Count} katılan, {girmeyen} girmedi, {yoksayilan} satır yok sayıldı");
        await db.SaveChangesAsync();

        var mesaj = $"{secilen.Count} öğrenci eşleştirildi ve puanlandı, {girmeyen} öğrenci sınava girmedi olarak işaretlendi.";
        if (yoksayilan > 0) mesaj += $" {yoksayilan} optik satırı yok sayıldı.";
        return IslemSonucu.Tamam(mesaj);
    }

    /// <summary>Okunan kitapçık geçerliyse onu, tek kitapçık varsa onu, aksi halde null döner.</summary>
    public static string? KitapcikCoz(string? okunan, IReadOnlySet<string> kitapciklar)
    {
        var k = okunan?.Trim().ToUpperInvariant();
        if (k != null && kitapciklar.Contains(k)) return k;
        return kitapciklar.Count == 1 ? kitapciklar.First() : null;
    }

    // ---------- 4) Puanlar ----------

    /// <summary>Tüm katılan öğrencilerin soru puanlarını cevap anahtarına göre yeniden hesaplar (SaveChanges çağıranındır).</summary>
    public async Task PuanlaAsync(Sinav sinav)
    {
        var sorular = sinav.Sorular.OrderBy(s => s.No).ToList();
        var soruBilgileri = sorular.Select(s => new SoruBilgisi(s.No, s.MaxPuan, s.Iptal)).ToList();
        var soruIdleri = sorular.ToDictionary(s => s.No, s => s.Id);
        var anahtarlar = sinav.CevapAnahtarlari.ToDictionary(a => a.Kitapcik, a => new KitapcikAnahtari(
            a.Kitapcik,
            a.Cevaplar,
            PuanlamaHesaplayici.CokluDogrulariCoz(a.CokluDogrular, a.Cevaplar.Length).Sonuc,
            PuanlamaHesaplayici.SiralamayiCoz(a.SoruSiralamasi, a.Cevaplar.Length).Sonuc,
            PuanlamaHesaplayici.SikSiralamasiniCoz(a.SikSiralamasi, a.Cevaplar.Length).Sonuc));

        var sonucIdleri = sinav.Sonuclar.Select(s => s.Id).Where(id => id != 0).ToList();
        await db.SoruPuanlari.Where(p => sonucIdleri.Contains(p.SinavSonucuId)).ExecuteDeleteAsync();

        foreach (var sonuc in sinav.Sonuclar)
        {
            sonuc.SoruPuanlari.Clear();
            if (sonuc.Girmedi || sonuc.Kitapcik == null || !anahtarlar.TryGetValue(sonuc.Kitapcik, out var anahtar))
            {
                sonuc.HesaplananPuan = 0;
                continue;
            }

            var p = PuanlamaHesaplayici.Puanla(soruBilgileri, anahtar, sonuc.OptikCevaplar);
            sonuc.HesaplananPuan = p.Toplam;
            foreach (var s in p.Sorular)
                sonuc.SoruPuanlari.Add(new SoruPuani { SoruId = soruIdleri[s.SoruNo], Puan = s.Puan, Cevap = s.Cevap });
        }
    }

    /// <summary>
    /// Hocanın itiraz vb. için yaptığı elle puan düzeltmeleri. null → hesaplanan puan geçerli.
    /// Her düzeltme gerekçesiyle <see cref="NotDegisikligi"/> olarak saklanır (Yönerge 3).
    /// </summary>
    public async Task<IslemSonucu> PuanDuzeltmeleriKaydetAsync(int sinavId, IReadOnlyDictionary<int, decimal?> duzeltmeler, int yapanId, string? gerekce = null)
    {
        var sinav = await db.Sinavlar.Include(s => s.Sonuclar).ThenInclude(s => s.Ogrenci).FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");

        var degisen = new List<string>();
        var kayitlar = new List<NotDegisikligi>();
        foreach (var sonuc in sinav.Sonuclar.Where(s => duzeltmeler.ContainsKey(s.Id)))
        {
            var yeni = duzeltmeler[sonuc.Id];
            if (yeni is < 0 || yeni > sinav.ToplamPuan)
                return IslemSonucu.Hata($"{sonuc.Ogrenci.Numara}: puan 0 ile {sinav.ToplamPuan:0} arasında olmalı.");
            if (sonuc.Girmedi && yeni != null)
                return IslemSonucu.Hata($"{sonuc.Ogrenci.Numara} sınava girmedi; puan verilemez.");
            if (yeni == sonuc.HesaplananPuan) yeni = null;

            if (yeni != sonuc.DuzeltilmisPuan)
            {
                degisen.Add($"{sonuc.Ogrenci.Numara}: {sonuc.DuzeltilmisPuan?.ToString() ?? "—"} → {yeni?.ToString() ?? "—"}");
                kayitlar.Add(new NotDegisikligi
                {
                    SinavId = sinavId, OgrenciId = sonuc.OgrenciId, KullaniciId = yapanId,
                    EskiPuan = sonuc.Puan, YeniPuan = yeni ?? sonuc.HesaplananPuan,
                    Ayrinti = yeni == null ? "Elle düzeltme kaldırıldı" : "Elle düzeltme"
                });
                sonuc.DuzeltilmisPuan = yeni;
            }
        }

        if (kayitlar.Count > 0)
        {
            if (string.IsNullOrWhiteSpace(gerekce))
                return IslemSonucu.Hata("Puan düzeltmesi yaptınız; değişikliğin gerekçesini yazın (ör. sınav itirazı).");
            foreach (var k in kayitlar) k.Gerekce = gerekce.Trim();
            db.NotDegisiklikleri.AddRange(kayitlar);
        }

        if (sinav.Durum < SinavDurumu.OgrenmeCiktilari) sinav.Durum = SinavDurumu.OgrenmeCiktilari;
        sinav.GuncellemeTarihi = DateTime.Now;
        if (degisen.Count > 0) islemKaydi.Ekle(yapanId, "Puan düzeltildi", $"Sınav #{sinavId}: " + string.Join("; ", degisen));
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(degisen.Count > 0 ? $"Puanlar kaydedildi ({degisen.Count} düzeltme)." : "Puanlar kaydedildi.");
    }

    // ---------- Yardımcılar ----------

    private Task<Sinav?> SinavYukleAsync(int sinavId) =>
        db.Sinavlar
            .Include(s => s.Sorular)
            .Include(s => s.CevapAnahtarlari)
            .Include(s => s.Sonuclar)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == sinavId);

    /// <summary>Puanlar oluştu mu? (Çoktan seçmeli: eşleştirme sonrası, açık uçlu: puan girişi sonrası.)</summary>
    public static bool SonuclarHazir(Sinav s) =>
        s.Durum >= (s.SoruTipi == SoruTipi.CoktanSecmeli ? SinavDurumu.Puanlar : SinavDurumu.OgrenmeCiktilari);

    public static string TurAdi(SinavTuru tur) => tur switch
    {
        SinavTuru.Vize => "vize",
        SinavTuru.Final => "final",
        _ => "bütünleme"
    };
}
