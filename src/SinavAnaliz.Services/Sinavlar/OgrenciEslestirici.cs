using System.Globalization;
using SinavAnaliz.Services.Dosya;

namespace SinavAnaliz.Services.Sinavlar;

public record ListeOgrencisi(int OgrenciId, string Numara, string AdSoyad);

public enum EslesmeTuru { Kesin, Oneri, Eslesmedi }

public record EslesmeSatiri(OptikSatir Satir, EslesmeTuru Tur, ListeOgrencisi? Ogrenci, string? Gerekce);

public record EslesmeSonucu(List<EslesmeSatiri> Satirlar, List<ListeOgrencisi> OptigiOlmayanlar)
{
    public int Kesin => Satirlar.Count(s => s.Tur == EslesmeTuru.Kesin);
    public int Oneri => Satirlar.Count(s => s.Tur == EslesmeTuru.Oneri);
    public int Eslesmeyen => Satirlar.Count(s => s.Tur == EslesmeTuru.Eslesmedi);
}

/// <summary>
/// Optik satırlarını sınıf listesindeki öğrencilerle eşleştirir.
///  1) Numara birebir aynıysa kesin eşleşme.
///  2) Değilse: numarası tek hane farklı (veya iki komşu hanesi yer değiştirmiş) ve adı benzeyen,
///     ya da adı birebir aynı olan tek bir öğrenci varsa öneri — hoca onaylar.
///  3) Kalanlar eşleşmedi; hoca elle seçer veya yok sayar.
/// Listede olup optikte olmayanlar sınava girmemiş sayılır.
/// </summary>
public static class OgrenciEslestirici
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static EslesmeSonucu Eslestir(IReadOnlyList<OptikSatir> optik, IReadOnlyList<ListeOgrencisi> liste)
    {
        var numaraIle = liste.GroupBy(o => o.Numara).ToDictionary(g => g.Key, g => g.First());
        var kullanilan = new HashSet<int>();
        var satirlar = new EslesmeSatiri?[optik.Count];

        // 1) Kesin eşleşmeler (önce hepsi, ki öneriler kesinlerin öğrencisini çalmasın)
        for (var i = 0; i < optik.Count; i++)
        {
            if (numaraIle.TryGetValue(optik[i].Numara, out var o) && kullanilan.Add(o.OgrenciId))
                satirlar[i] = new EslesmeSatiri(optik[i], EslesmeTuru.Kesin, o, null);
        }

        // 2) Öneriler
        for (var i = 0; i < optik.Count; i++)
        {
            if (satirlar[i] != null) continue;
            var s = optik[i];

            if (numaraIle.ContainsKey(s.Numara))
            {
                satirlar[i] = new EslesmeSatiri(s, EslesmeTuru.Eslesmedi, null, "Bu numara optik dosyada birden fazla kez var.");
                continue;
            }

            var adayler = liste.Where(o => !kullanilan.Contains(o.OgrenciId))
                .Select(o => (Ogrenci: o, Fark: NumaraFarki(s.Numara, o.Numara), Ad: AdBenzerligi(s.AdSoyad, o.AdSoyad)))
                .Where(x => (x.Fark <= 1 && x.Ad >= 0.6) || x.Ad >= 0.999)
                .OrderBy(x => x.Fark).ThenByDescending(x => x.Ad)
                .ToList();

            if (adayler.Count == 1 || (adayler.Count > 1 && adayler[0].Ad >= 0.999 && adayler[1].Ad < 0.999))
            {
                var a = adayler[0];
                kullanilan.Add(a.Ogrenci.OgrenciId);
                var gerekce = a.Fark <= 1
                    ? $"Numara {(a.Fark == 0 ? "aynı" : "tek hane farklı")}, ad benzer"
                    : "Ad soyad aynı, numara farklı kodlanmış";
                satirlar[i] = new EslesmeSatiri(s, EslesmeTuru.Oneri, a.Ogrenci, gerekce);
            }
            else
            {
                satirlar[i] = new EslesmeSatiri(s, EslesmeTuru.Eslesmedi, null,
                    adayler.Count > 1 ? "Birden fazla olası öğrenci var" : "Sınıf listesinde karşılığı bulunamadı");
            }
        }

        var optigiOlmayan = liste.Where(o => !kullanilan.Contains(o.OgrenciId)).ToList();
        return new EslesmeSonucu(satirlar.Select(s => s!).ToList(), optigiOlmayan);
    }

    /// <summary>Farklı hane sayısı; komşu iki hanenin yer değiştirmesi 1 fark sayılır. Uzunluk farklıysa büyük değer.</summary>
    public static int NumaraFarki(string a, string b)
    {
        if (a.Length != b.Length) return 99;
        var farklar = Enumerable.Range(0, a.Length).Where(i => a[i] != b[i]).ToList();
        if (farklar.Count == 2 && farklar[1] == farklar[0] + 1 && a[farklar[0]] == b[farklar[1]] && a[farklar[1]] == b[farklar[0]])
            return 1;
        return farklar.Count;
    }

    /// <summary>0–1 arası benzerlik. Optik formdaki ad kesilmiş olabileceği için listedeki ad aynı uzunluğa kırpılır.</summary>
    public static double AdBenzerligi(string optikAd, string listeAd)
    {
        var x = Normalize(optikAd);
        var y = Normalize(listeAd);
        if (x.Length == 0 || y.Length == 0) return 0;
        if (y.Length > x.Length) y = y[..x.Length];
        var mesafe = Levenshtein(x, y);
        return 1.0 - (double)mesafe / Math.Max(x.Length, y.Length);
    }

    private static string Normalize(string s) =>
        new(s.ToUpper(Tr).Where(char.IsLetter).ToArray());

    private static int Levenshtein(string a, string b)
    {
        var onceki = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var simdiki = new int[b.Length + 1];
            simdiki[0] = i;
            for (var j = 1; j <= b.Length; j++)
                simdiki[j] = Math.Min(Math.Min(simdiki[j - 1] + 1, onceki[j] + 1), onceki[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            onceki = simdiki;
        }
        return onceki[b.Length];
    }
}
