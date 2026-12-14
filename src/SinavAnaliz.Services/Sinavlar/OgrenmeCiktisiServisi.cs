using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Sinavlar;

public record OncekiDonemCiktilari(int AcilisId, string DonemAdi, List<string> Ciktilar);

/// <param name="CiktiId">Mevcut çıktı; null = Bologna'dan eklenecek.</param>
/// <param name="EskiNo">Şu anki numarası (eklenecekte null).</param>
/// <param name="Bologna">Bologna'da var mı (yoksa hocanın eklediği çıktıdır, sona kalır).</param>
public record BolognaSiraSatiri(int? CiktiId, string Aciklama, int? EskiNo, int YeniNo, bool Bologna);

/// <summary>
/// Dersin dönemlik öğrenme çıktıları. Her yıl aynen kopyalanabilir, düzenlenebilir veya yenisi eklenebilir
/// (toplantı notu: seçim hocada). Kopyalanan çıktı kaynağını hatırlar; yıllar arası karşılaştırma bunu kullanır.
/// </summary>
public class OgrenmeCiktisiServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    public const int EnUzunAciklama = 1000;

    /// <summary>Her satır bir çıktı olarak eklenir (Bologna'dan kopyala-yapıştır için). Baştaki "ÖÇ1:", "1." gibi önekler atılır.</summary>
    public async Task<IslemSonucu> EkleAsync(int acilisId, string metin, int yapanId)
    {
        var satirlar = SatirlaraAyir(metin);
        if (satirlar.Count == 0) return IslemSonucu.Hata("Çıktı açıklaması yazın.");
        if (satirlar.Any(s => s.Length > EnUzunAciklama)) return IslemSonucu.Hata($"Bir çıktı en fazla {EnUzunAciklama} karakter olabilir.");

        var sonSira = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == acilisId).MaxAsync(c => (int?)c.SiraNo) ?? 0;
        foreach (var s in satirlar)
            db.OgrenmeCiktilari.Add(new OgrenmeCiktisi { DersAcilisId = acilisId, SiraNo = ++sonSira, Aciklama = s });

        islemKaydi.Ekle(yapanId, "Öğrenme çıktısı eklendi", $"Açılış #{acilisId}: {satirlar.Count} çıktı");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(satirlar.Count == 1 ? "Öğrenme çıktısı eklendi." : $"{satirlar.Count} öğrenme çıktısı eklendi.");
    }

    /// <summary>
    /// Bologna'dan çekilen çıktıları ekler. Mevcut çıktılara dokunmaz (sorularla eşleşmeleri olabilir); metni
    /// zaten tanımlı olan çıktıyı tekrar eklemez. Eklenen çıktı sayısını döner.
    /// </summary>
    public async Task<int> BolognaCiktilariniEkleAsync(int acilisId, IReadOnlyList<string> ciktilar, int yapanId)
    {
        var mevcut = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == acilisId).ToListAsync();
        var varOlanlar = mevcut.Select(c => Karsilastirma(c.Aciklama)).ToHashSet();
        var sonSira = mevcut.Select(c => c.SiraNo).DefaultIfEmpty(0).Max();

        var eklenecekler = ciktilar.Select(c => OnekiAt(c.Trim()))
            .Where(c => c.Length > 0 && varOlanlar.Add(Karsilastirma(c)))
            .Select(c => c.Length > EnUzunAciklama ? c[..EnUzunAciklama] : c)
            .ToList();
        if (eklenecekler.Count == 0) return 0;

        foreach (var c in eklenecekler)
            db.OgrenmeCiktilari.Add(new OgrenmeCiktisi { DersAcilisId = acilisId, SiraNo = ++sonSira, Aciklama = c });
        islemKaydi.Ekle(yapanId, "Öğrenme çıktısı Bologna'dan aktarıldı", $"Açılış #{acilisId}: {eklenecekler.Count} çıktı");
        await db.SaveChangesAsync();
        return eklenecekler.Count;
    }

    /// <summary>Bologna'daki ve sistemdeki aynı çıktıyı tanımak için: büyük/küçük harf ve boşluk farkı yok sayılır.</summary>
    public static string Karsilastirma(string aciklama) =>
        string.Join(' ', aciklama.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLower(new System.Globalization.CultureInfo("tr-TR")).TrimEnd('.');

    public async Task<IslemSonucu> GuncelleAsync(int ciktiId, string aciklama, int yapanId)
    {
        var cikti = await db.OgrenmeCiktilari.FindAsync(ciktiId);
        if (cikti == null) return IslemSonucu.Hata("Çıktı bulunamadı.");
        aciklama = OnekiAt(aciklama.Trim());
        if (aciklama.Length == 0) return IslemSonucu.Hata("Açıklama boş olamaz.");
        if (aciklama.Length > EnUzunAciklama) return IslemSonucu.Hata($"En fazla {EnUzunAciklama} karakter.");

        if (aciklama == cikti.Aciklama) return IslemSonucu.Tamam("Değişiklik yok.");

        // Eski metin işlem kaydında kalır: rapor verildikten sonra ne değiştiği izlenebilsin.
        var eski = cikti.Aciklama;
        cikti.Aciklama = aciklama;
        islemKaydi.Ekle(yapanId, "Öğrenme çıktısı güncellendi", $"#{ciktiId} {cikti.Kod}", cikti.DersAcilisId, eski, aciklama);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{cikti.Kod} güncellendi.");
    }

    /// <summary>
    /// Kullanımdaki çıktıları verilen sıraya dizer (sürükle-bırak). Yeni numaralar, kullanımdaki çıktıların şu anki
    /// numaralarından sırayla dağıtılır; kullanımdan kaldırılanların numarası değişmez. Soru eşleşmeleri çıktıya bağlı
    /// olduğu için onunla gider.
    /// </summary>
    public async Task<IslemSonucu> SiralaAsync(int acilisId, IReadOnlyList<int> ciktiIdleri, int yapanId)
    {
        var aktifler = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == acilisId && c.KaldirilmaTarihi == null).ToListAsync();
        if (ciktiIdleri.Count != aktifler.Count || !aktifler.Select(c => c.Id).ToHashSet().SetEquals(ciktiIdleri))
            return IslemSonucu.Hata("Çıktı listesi değişmiş; sayfayı yenileyip tekrar deneyin.");

        var numaralar = aktifler.Select(c => c.SiraNo).Order().ToList();
        var ile = aktifler.ToDictionary(c => c.Id);
        var degisenler = new List<string>();
        for (var i = 0; i < ciktiIdleri.Count; i++)
        {
            var c = ile[ciktiIdleri[i]];
            if (c.SiraNo == numaralar[i]) continue;
            degisenler.Add($"ÖÇ{c.SiraNo}→ÖÇ{numaralar[i]}");
            c.SiraNo = numaralar[i];
        }
        if (degisenler.Count == 0) return IslemSonucu.Tamam("Sıra değişmedi.");

        islemKaydi.Ekle(yapanId, "Öğrenme çıktısı sırası değişti", $"Açılış #{acilisId}: {string.Join(", ", degisenler)}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Sıralama kaydedildi.");
    }

    /// <summary>
    /// "Bologna'dan getir" önizlemesi: Bologna'daki sıraya göre dersin yeni çıktı listesi. Bologna'da olan mevcut
    /// çıktılar Bologna sırasını alır, eksikler kendi yerlerine eklenir, Bologna'da olmayan (hocanın eklediği)
    /// çıktılar sona kalır. Kullanımdan kaldırılanlara dokunulmaz.
    /// </summary>
    public async Task<List<BolognaSiraSatiri>> BolognaPlaniAsync(int acilisId, IReadOnlyList<string> bolognaCiktilari)
    {
        var mevcut = await db.OgrenmeCiktilari.AsNoTracking().Where(c => c.DersAcilisId == acilisId).OrderBy(c => c.SiraNo).ToListAsync();
        var aktifler = mevcut.Where(c => c.KaldirilmaTarihi == null).ToList();
        var anahtarla = aktifler.GroupBy(c => Karsilastirma(c.Aciklama)).ToDictionary(g => g.Key, g => g.First());
        var kaldirilanlar = mevcut.Where(c => c.KaldirilmaTarihi != null).Select(c => Karsilastirma(c.Aciklama)).ToHashSet();

        var plan = new List<BolognaSiraSatiri>();
        var gorulen = new HashSet<string>();
        foreach (var ham in bolognaCiktilari)
        {
            var metin = OnekiAt(ham.Trim());
            if (metin.Length == 0 || !gorulen.Add(Karsilastirma(metin)) || kaldirilanlar.Contains(Karsilastirma(metin))) continue;
            plan.Add(anahtarla.TryGetValue(Karsilastirma(metin), out var c)
                ? new BolognaSiraSatiri(c.Id, c.Aciklama, c.SiraNo, 0, true)
                : new BolognaSiraSatiri(null, metin.Length > EnUzunAciklama ? metin[..EnUzunAciklama] : metin, null, 0, true));
        }
        var plandakiler = plan.Where(x => x.CiktiId != null).Select(x => x.CiktiId).ToHashSet();
        plan.AddRange(aktifler.Where(c => !plandakiler.Contains(c.Id)).Select(c => new BolognaSiraSatiri(c.Id, c.Aciklama, c.SiraNo, 0, false)));

        // Numaralar: kullanımdakilerin şu anki numaraları + eklenecekler için en büyük numaradan sonrası
        var enBuyuk = mevcut.Select(c => c.SiraNo).DefaultIfEmpty(0).Max();
        var numaralar = aktifler.Select(c => c.SiraNo)
            .Concat(Enumerable.Range(enBuyuk + 1, plan.Count(x => x.CiktiId == null))).Order().ToList();
        return plan.Select((x, i) => x with { YeniNo = numaralar[i] }).ToList();
    }

    /// <summary>Önizlemedeki planı uygular: eksik çıktıları ekler, mevcutları Bologna sırasına dizer.</summary>
    public async Task<(int Eklenen, int SirasiDegisen)> BolognaPlaniniUygulaAsync(int acilisId, IReadOnlyList<string> bolognaCiktilari, int yapanId)
    {
        var plan = await BolognaPlaniAsync(acilisId, bolognaCiktilari);
        var ile = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == acilisId && c.KaldirilmaTarihi == null).ToDictionaryAsync(c => c.Id);
        int eklenen = 0, degisen = 0;
        foreach (var x in plan)
        {
            if (x.CiktiId == null)
            {
                db.OgrenmeCiktilari.Add(new OgrenmeCiktisi { DersAcilisId = acilisId, SiraNo = x.YeniNo, Aciklama = x.Aciklama });
                eklenen++;
            }
            else if (ile[x.CiktiId.Value].SiraNo != x.YeniNo)
            {
                ile[x.CiktiId.Value].SiraNo = x.YeniNo;
                degisen++;
            }
        }
        if (eklenen + degisen == 0) return (0, 0);

        islemKaydi.Ekle(yapanId, "Öğrenme çıktısı Bologna'dan aktarıldı",
            $"Açılış #{acilisId}: {eklenen} çıktı eklendi, {degisen} çıktının sırası Bologna'ya göre değişti");
        await db.SaveChangesAsync();
        return (eklenen, degisen);
    }

    /// <summary>
    /// Hiçbir soruyla eşleşmemiş çıktıyı siler; kalan çıktılar 1'den yeniden numaralanır.
    /// Sınavlarda kullanılan çıktı silinmez, kullanımdan kaldırılır (geçmiş analizler bozulmasın diye).
    /// </summary>
    public async Task<IslemSonucu> SilAsync(int ciktiId, int yapanId)
    {
        var cikti = await db.OgrenmeCiktilari.FindAsync(ciktiId);
        if (cikti == null) return IslemSonucu.Hata("Çıktı bulunamadı.");
        if (await db.SoruCiktiEslesmeleri.AnyAsync(e => e.OgrenmeCiktisiId == ciktiId))
            return IslemSonucu.Hata($"{cikti.Kod} sınav sorularıyla eşleşmiş; silinemez. Kullanımdan kaldırabilirsiniz.");
        if (await db.OgrenmeCiktilari.AnyAsync(c => c.KaynakCiktiId == ciktiId))
            return IslemSonucu.Hata($"{cikti.Kod} sonraki döneme kopyalanmış; silinemez. Kullanımdan kaldırabilirsiniz.");

        db.OgrenmeCiktilari.Remove(cikti);
        await db.SaveChangesAsync();

        var kalanlar = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == cikti.DersAcilisId).OrderBy(c => c.SiraNo).ToListAsync();
        for (var i = 0; i < kalanlar.Count; i++) kalanlar[i].SiraNo = i + 1;

        islemKaydi.Ekle(yapanId, "Öğrenme çıktısı silindi", $"#{ciktiId} {cikti.Kod}", cikti.DersAcilisId, cikti.Aciklama);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Çıktı silindi.");
    }

    /// <summary>Çıktıyı kullanımdan kaldırır ya da geri alır. Eşleşmeler ve numarası değişmez.</summary>
    public async Task<IslemSonucu> KullanimdanKaldirAsync(int ciktiId, bool kaldir, int yapanId)
    {
        var cikti = await db.OgrenmeCiktilari.FindAsync(ciktiId);
        if (cikti == null) return IslemSonucu.Hata("Çıktı bulunamadı.");
        if ((cikti.KaldirilmaTarihi != null) == kaldir)
            return IslemSonucu.Hata(kaldir ? $"{cikti.Kod} zaten kullanımdan kaldırılmış." : $"{cikti.Kod} zaten kullanımda.");

        cikti.KaldirilmaTarihi = kaldir ? DateTime.Now : null;
        islemKaydi.Ekle(yapanId, kaldir ? "Öğrenme çıktısı kullanımdan kaldırıldı" : "Öğrenme çıktısı yeniden kullanıma alındı", $"#{ciktiId} {cikti.Kod}", cikti.DersAcilisId);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(kaldir
            ? $"{cikti.Kod} kullanımdan kaldırıldı. Kullanıldığı sınavların analizleri aynen kalır; yeni eşleştirmede görünmez."
            : $"{cikti.Kod} yeniden kullanımda.");
    }

    /// <summary>Aynı dersin bu dönemden önceki, öğrenme çıktısı tanımlanmış en yakın açılışı.</summary>
    public async Task<OncekiDonemCiktilari?> OncekiDonemAsync(int acilisId)
    {
        var acilis = await db.DersAcilislari.Include(a => a.Donem).AsNoTracking().FirstOrDefaultAsync(a => a.Id == acilisId);
        if (acilis == null) return null;

        var onceki = await db.DersAcilislari.AsNoTracking()
            .Where(a => a.DersId == acilis.DersId && a.Id != acilisId && a.OgrenmeCiktilari.Any(c => c.KaldirilmaTarihi == null))
            .Where(a => string.Compare(a.Donem.AkademikYil, acilis.Donem.AkademikYil) < 0
                        || (a.Donem.AkademikYil == acilis.Donem.AkademikYil && a.Donem.Yariyil < acilis.Donem.Yariyil))
            .OrderByDescending(a => a.Donem.AkademikYil).ThenByDescending(a => a.Donem.Yariyil)
            .Select(a => new
            {
                a.Id,
                a.Donem.AkademikYil,
                a.Donem.Yariyil,
                Ciktilar = a.OgrenmeCiktilari.Where(c => c.KaldirilmaTarihi == null).OrderBy(c => c.SiraNo).Select(c => c.Aciklama).ToList()
            })
            .FirstOrDefaultAsync();

        return onceki == null ? null : new OncekiDonemCiktilari(onceki.Id,
            $"{onceki.AkademikYil} {(onceki.Yariyil == Yariyil.Guz ? "Güz" : onceki.Yariyil == Yariyil.Bahar ? "Bahar" : "Yaz")}",
            onceki.Ciktilar);
    }

    /// <summary>Önceki dönemin çıktılarını bu döneme kopyalar (yalnızca bu dönemde henüz çıktı yoksa).</summary>
    public async Task<IslemSonucu> OncekiDonemdenKopyalaAsync(int acilisId, int yapanId)
    {
        if (await db.OgrenmeCiktilari.AnyAsync(c => c.DersAcilisId == acilisId))
            return IslemSonucu.Hata("Bu dönemde zaten öğrenme çıktısı var. Kopyalama yalnızca boş listeye yapılır.");

        var onceki = await OncekiDonemAsync(acilisId);
        if (onceki == null) return IslemSonucu.Hata("Önceki dönemlerde bu ders için öğrenme çıktısı bulunamadı.");

        // Kullanımdan kaldırılanlar kopyalanmaz; kalanlar 1'den numaralanır.
        var kaynaklar = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == onceki.AcilisId && c.KaldirilmaTarihi == null).OrderBy(c => c.SiraNo).ToListAsync();
        var sira = 0;
        foreach (var k in kaynaklar)
            db.OgrenmeCiktilari.Add(new OgrenmeCiktisi { DersAcilisId = acilisId, SiraNo = ++sira, Aciklama = k.Aciklama, KaynakCiktiId = k.Id });

        islemKaydi.Ekle(yapanId, "Öğrenme çıktıları kopyalandı", $"Açılış #{onceki.AcilisId} → #{acilisId}: {kaynaklar.Count}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{onceki.DonemAdi} döneminden {kaynaklar.Count} öğrenme çıktısı kopyalandı. Gerekirse düzenleyin.");
    }

    // ---------- Soru–çıktı eşleştirmesi (sihirbazın son adımı) ----------

    /// <summary>
    /// Sınavın tüm soru–çıktı eşleşmelerini verilenle değiştirir. Önceden yapay zekâ önerisiyle gelmiş ve
    /// hâlâ seçili olan eşleşmenin kaynağı ve gerekçesi korunur.
    /// </summary>
    public async Task<IslemSonucu> SoruEslesmeleriniKaydetAsync(int sinavId, IReadOnlyDictionary<int, IReadOnlyCollection<int>> soruNoCiktilar, int yapanId)
    {
        var sinav = await db.Sinavlar.Include(s => s.Sorular).ThenInclude(s => s.Eslesmeler).FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");

        // Kullanımdan kaldırılan çıktı yalnızca bu sınavda zaten eşleşmişse kalabilir; yeni eşleşmede seçilemez.
        var gecerliCiktilar = await db.OgrenmeCiktilari
            .Where(c => c.DersAcilisId == sinav.DersAcilisId && (c.KaldirilmaTarihi == null || c.Eslesmeler.Any(e => e.Soru.SinavId == sinavId)))
            .Select(c => new { c.Id, Kaldirildi = c.KaldirilmaTarihi != null }).ToListAsync();
        if (gecerliCiktilar.Count == 0) return IslemSonucu.Hata("Önce dersin öğrenme çıktılarını tanımlayın.");
        var kaldirilanlar = gecerliCiktilar.Where(c => c.Kaldirildi).Select(c => c.Id).ToHashSet();
        var kullanimdakiler = gecerliCiktilar.Where(c => !c.Kaldirildi).Select(c => c.Id).ToList();

        foreach (var soru in sinav.Sorular)
        {
            var yeni = soruNoCiktilar.TryGetValue(soru.No, out var c)
                ? c.Where(id => kullanimdakiler.Contains(id) || (kaldirilanlar.Contains(id) && soru.Eslesmeler.Any(e => e.OgrenmeCiktisiId == id))).ToHashSet()
                : [];
            foreach (var eski in soru.Eslesmeler.Where(e => !yeni.Contains(e.OgrenmeCiktisiId)).ToList())
                soru.Eslesmeler.Remove(eski);
            foreach (var ciktiId in yeni.Where(id => soru.Eslesmeler.All(e => e.OgrenmeCiktisiId != id)))
                soru.Eslesmeler.Add(new SoruCiktiEslesme { OgrenmeCiktisiId = ciktiId, Kaynak = EslesmeKaynagi.Manuel });
        }

        var bosSorular = sinav.Sorular.Where(s => !s.Iptal && s.Eslesmeler.Count == 0).Select(s => s.No).OrderBy(n => n).ToList();
        var olculmeyen = kullanimdakiler.Count(id => !sinav.Sorular.Any(s => s.Eslesmeler.Any(e => e.OgrenmeCiktisiId == id)));

        sinav.Durum = SinavDurumu.Tamamlandi;
        sinav.GuncellemeTarihi = DateTime.Now;
        islemKaydi.Ekle(yapanId, "Soru–çıktı eşleştirmesi kaydedildi", $"Sınav #{sinavId}");
        await db.SaveChangesAsync();

        var mesaj = "Soru–öğrenme çıktısı eşleştirmesi kaydedildi.";
        if (bosSorular.Count > 0) mesaj += $" Hiçbir çıktıya bağlanmayan soru: {string.Join(", ", bosSorular)}.";
        if (olculmeyen > 0) mesaj += $" Bu sınavda ölçülmeyen {olculmeyen} çıktı var.";
        return IslemSonucu.Tamam(mesaj);
    }

    // ---------- Yardımcılar ----------

    public static List<string> SatirlaraAyir(string? metin) =>
        (metin ?? "").Split('\n')
            .Select(s => OnekiAt(s.Trim()))
            .Where(s => s.Length > 0)
            .ToList();

    /// <summary>"ÖÇ1: Tanımlar", "1. Tanımlar", "1) Tanımlar", "- Tanımlar" → "Tanımlar"</summary>
    public static string OnekiAt(string s)
    {
        var m = System.Text.RegularExpressions.Regex.Match(s, @"^\s*(?:(?:ÖÇ|ÖK|OC|LO)\s*\d+\s*[:.\-)]?|\d+\s*[.)\-:]|[-•*])\s*",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        return (m.Success ? s[m.Length..] : s).Trim();
    }
}
