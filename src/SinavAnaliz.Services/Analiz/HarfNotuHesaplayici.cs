namespace SinavAnaliz.Services.Analiz;

/// <summary>Bir sınavdaki durum: null = bu sınav yapılmadı/girilmedi, Girmedi = sınava girmedi.</summary>
public record SinavPuani(decimal Puan, bool Girmedi);

public record HarfAraligi(string Harf, int Alt, int Ust, decimal Katsayi);

public record DonemNotu(int? Hbn, string Harf, string? Aciklama);

/// <summary>Sınav dışındaki bir not bileşeni (proje, ödev, kısa sınav): grup içi ağırlığı (%) ve öğrencinin puanı (0–100).</summary>
public record BilesenNotu(int Agirlik, decimal Puan);

/// <summary>Dersin grup yapısı. Bileşen yoksa sınavın grup içi ağırlığı %100'dür ve hesap yönergedeki ile aynıdır.</summary>
public record GrupAgirliklari(int VizeGrupIci = 100, int FinalGrupIci = 100)
{
    public static readonly GrupAgirliklari Varsayilan = new();
}

/// <summary>
/// Dönem sonu başarı notu (Selçuk Üni. Ölçme ve Değerlendirme Esasları Yönergesi):
///   HBN = Vize × vize% + (Final veya Bütünleme) × final%           (Madde 7)
///   Bütünlemeye giren öğrencide bütünleme notu finalin yerine geçer.
///   Final/bütünlemeye girmeyen öğrenci 0 puan ve FF alır.            (Madde 12)
///   Küsurat en yakın tam sayıya yuvarlanır (0,50 yukarı).            (Madde 14)
///   Harf notu Tablo 1'deki mutlak aralıklardan bulunur.
/// </summary>
public static class HarfNotuHesaplayici
{
    public static DonemNotu Hesapla(SinavPuani? vize, SinavPuani? final, SinavPuani? butunleme,
        int vizeYuzdesi, int finalYuzdesi, IReadOnlyList<HarfAraligi> araliklar) =>
        Hesapla(vize, final, butunleme, vizeYuzdesi, finalYuzdesi, araliklar, GrupAgirliklari.Varsayilan, [], [], 0);

    /// <summary>
    /// Bileşenli hesap (hocanın 7. maddesi): önce her grubun puanı kendi içindeki ağırlıklarla bulunur
    /// (ör. ara sınav grubu = sınav %70 + proje %20 + kısa sınav %10), sonra grup dekanlığın belirlediği oranla
    /// (%40 / %60) başarı notuna yansır. Bonus en son ayrı bir ek puan olarak eklenir; not 100'ü geçemez.
    /// </summary>
    public static DonemNotu Hesapla(SinavPuani? vize, SinavPuani? final, SinavPuani? butunleme,
        int vizeYuzdesi, int finalYuzdesi, IReadOnlyList<HarfAraligi> araliklar,
        GrupAgirliklari gruplar, IReadOnlyList<BilesenNotu> araDiger, IReadOnlyList<BilesenNotu> finalDiger, decimal bonus)
    {
        var sonSinav = butunleme is { Girmedi: false } ? butunleme
                     : final is { Girmedi: false } ? final
                     : null;
        if (sonSinav == null)
            return new DonemNotu(0, "FF", final == null && butunleme == null ? "Final notu yok" : "Final/bütünlemeye girmedi");

        var vizePuani = vize is { Girmedi: false } ? vize.Puan : 0;
        var araGrup = (vizePuani * gruplar.VizeGrupIci + araDiger.Sum(b => b.Agirlik * b.Puan)) / 100m;
        var finalGrup = (sonSinav.Puan * gruplar.FinalGrupIci + finalDiger.Sum(b => b.Agirlik * b.Puan)) / 100m;
        var hbn = (int)Math.Round(araGrup * vizeYuzdesi / 100m + finalGrup * finalYuzdesi / 100m + bonus, MidpointRounding.AwayFromZero);
        hbn = Math.Clamp(hbn, 0, 100);

        var harf = araliklar.FirstOrDefault(a => hbn >= a.Alt && hbn <= a.Ust)?.Harf ?? "FF";
        var aciklama = sonSinav == butunleme ? "Bütünleme notu kullanıldı" : null;
        if (vize is { Girmedi: true } || vize == null) aciklama = string.Join("; ", new[] { aciklama, "Vize 0 alındı" }.Where(x => x != null));
        if (bonus > 0) aciklama = string.Join("; ", new[] { aciklama, $"+{bonus:0.##} bonus" }.Where(x => x != null));
        return new DonemNotu(hbn, harf, aciklama);
    }
}
