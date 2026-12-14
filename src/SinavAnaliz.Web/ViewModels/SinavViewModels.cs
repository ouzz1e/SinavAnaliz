using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Web.ViewModels;

/// <summary>Sihirbazın her adımında üstte görünen bilgi ve adım göstergesi.</summary>
public class SinavBasligiVM
{
    public int SinavId { get; set; }
    public int AcilisId { get; set; }
    public string DersKodu { get; set; } = "";
    public string DersAdi { get; set; } = "";
    public SinavTuru Tur { get; set; }
    public SoruTipi SoruTipi { get; set; }
    public SinavDurumu Durum { get; set; }

    /// <summary>Şu an gösterilen adımın eylem adı (boş = özet sayfası).</summary>
    public string AktifEylem { get; set; } = "";

    /// <summary>Henüz veri girilmediyse tip (çoktan seçmeli ↔ açık uçlu) değiştirilebilir.</summary>
    public bool TipDegistirilebilir { get; set; }

    public string TurAdi => Tur switch { SinavTuru.Vize => "Vize", SinavTuru.Final => "Final", _ => "Bütünleme" };

    public IReadOnlyList<SinavAdimi> Adimlar => AdimlariGetir(SoruTipi);

    public static IReadOnlyList<SinavAdimi> AdimlariGetir(SoruTipi tip) =>
        tip == SoruTipi.CoktanSecmeli ? CoktanSecmeliAdimlari : AcikUcluAdimlari;

    /// <summary>Her adım, sınav en az <see cref="SinavAdimi.GerekenDurum"/> durumuna geldiğinde açılır.</summary>
    public static readonly SinavAdimi[] CoktanSecmeliAdimlari =
    [
        new(1, "Optik dosyası", "Dosya", SinavDurumu.Taslak),
        new(2, "Cevap anahtarı", "Anahtar", SinavDurumu.CevapAnahtari),
        new(3, "Eşleştirme", "Eslestirme", SinavDurumu.Eslestirme),
        new(4, "Puanlar", "Puanlar", SinavDurumu.Puanlar),
        new(5, "Öğrenme çıktıları", "Ciktilar", SinavDurumu.OgrenmeCiktilari),
    ];

    public static readonly SinavAdimi[] AcikUcluAdimlari =
    [
        new(1, "Sorular", "Sorular", SinavDurumu.Taslak),
        new(2, "Puan girişi", "PuanGirisi", SinavDurumu.Puanlar),
        new(3, "Öğrenme çıktıları", "Ciktilar", SinavDurumu.OgrenmeCiktilari),
    ];
}

public record SinavAdimi(int No, string Ad, string Eylem, SinavDurumu GerekenDurum);

public class DosyaAdimiVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    /// <summary>Yeni yüklenecek dosyanın okunacağı format: yürürlükteki.</summary>
    public string? SablonAdi { get; set; }
    /// <summary>Mevcut dosyanın yüklendiği format; yürürlükteki ile aynıysa null.</summary>
    public string? YukluSablonAdi { get; set; }
    public OptikOkumaSonucu? Okuma { get; set; }
    public bool SonucVar { get; set; }
}

public class AnahtarAdimiVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public int SoruSayisi { get; set; }
    public string? IptalSorular { get; set; }
    public List<KitapcikGirdisi> Kitapciklar { get; set; } = [];

    /// <summary>Optik dosyasındaki cevap anahtarı satırları (kitapçık → cevaplar).</summary>
    public Dictionary<string, string> OptiktekiAnahtarlar { get; set; } = [];
    public bool OptiktenDolduruldu { get; set; }

    /// <summary>Yüklenen soru kitapçığı belgeleri.</summary>
    public List<KitapcikBelgesiVM> Belgeler { get; set; } = [];
    public bool YapayZekaHazir { get; set; }

    /// <summary>Form yapay zekâ önerisiyle dolduruldu (henüz kaydedilmedi).</summary>
    public bool YapayZekaOnerisi { get; set; }
    public List<string> YapayZekaNotlari { get; set; } = [];

    /// <summary>Belgeden okunan soru metinleri; kaydedilince sorulara yazılır.</summary>
    public List<string?> SoruMetinleri { get; set; } = [];

    /// <summary>Anahtarın kaynağı; form elle düzeltilirse "· elle düzeltildi" eklenir.</summary>
    public string? Kaynak { get; set; }
    public bool Onaylandi { get; set; }

    /// <summary>Kayıtlı anahtarın onay bilgisi (gösterim için).</summary>
    public string? OnayBilgisi { get; set; }
}

public record KitapcikBelgesiVM(string Kitapcik, string DosyaAdi, DateTime YuklemeTarihi, long Boyut);

public class EslestirmeSecimiVM
{
    public int SatirNo { get; set; }
    public int? OgrenciId { get; set; }
    public string? Kitapcik { get; set; }
}

public class EslestirmeAdimiVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public EslesmeSonucu Sonuc { get; set; } = new([], []);
    public List<ListeOgrencisi> Liste { get; set; } = [];
    public List<string> Kitapciklar { get; set; } = [];

    /// <summary>Daha önce kaydedilmiş eşleştirme (satır no → öğrenci), sayfa tekrar açıldığında seçimleri korumak için.</summary>
    public Dictionary<int, int> KayitliSecimler { get; set; } = [];

    public bool KitapcikGecersiz(string? kitapcik) =>
        SinavServisi.KitapcikCoz(kitapcik, Kitapciklar.ToHashSet()) == null;
}

public class PuanSatiriVM
{
    public int SonucId { get; set; }
    public string Numara { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string? Kitapcik { get; set; }
    public bool Girmedi { get; set; }
    public int Dogru { get; set; }
    public int Yanlis { get; set; }
    public int Bos { get; set; }
    public decimal Hesaplanan { get; set; }
    public decimal? Duzeltilmis { get; set; }
    public decimal Puan => Girmedi ? 0 : Duzeltilmis ?? Hesaplanan;
}

public class PuanlarVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public bool CoktanSecmeli => Baslik.SoruTipi == SoruTipi.CoktanSecmeli;
    public List<PuanSatiriVM> Satirlar { get; set; } = [];
    public int SoruSayisi { get; set; }
    public decimal SoruPuani { get; set; }
    public bool Yazabilir { get; set; }

    /// <summary>Sonradan yapılan not değişiklikleri (en yeni önce).</summary>
    public List<NotDegisikligiSatiri> Degisiklikler { get; set; } = [];

    public List<PuanSatiriVM> Katilanlar => Satirlar.Where(s => !s.Girmedi).ToList();
    public decimal? Ortalama => Katilanlar.Count > 0 ? Katilanlar.Average(s => s.Puan) : null; // ekranda yuvarlanır; önce 2 basamağa yuvarlamak 60,645 → 60,65 → 60,7 hatası verir
    public decimal? EnDusuk => Katilanlar.Count > 0 ? Katilanlar.Min(s => s.Puan) : null;
    public decimal? EnYuksek => Katilanlar.Count > 0 ? Katilanlar.Max(s => s.Puan) : null;
}

public record NotDegisikligiSatiri(
    DateTime Tarih, string Numara, string AdSoyad, decimal? Eski, decimal? Yeni, string? Ayrinti, string Gerekce, string Yapan);

public class SinavKartiVM
{
    public RaporDurumu RaporDurumu { get; set; }
    public int Id { get; set; }
    public SinavTuru Tur { get; set; }
    public SoruTipi SoruTipi { get; set; }
    public SinavDurumu Durum { get; set; }
    public int Katilan { get; set; }
    public decimal? Ortalama { get; set; }
}

// ---------- Açık uçlu ----------

public class SorularAdimiVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public List<decimal> Puanlar { get; set; } = [];
    public bool PuanGirilmis { get; set; }
    public List<KitapcikBelgesiVM> Belgeler { get; set; } = [];
}

public class PuanGirisSatiriVM
{
    public int OgrenciId { get; set; }
    public string Numara { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public bool Girmedi { get; set; }
    public Dictionary<int, decimal?> Puanlar { get; set; } = [];
}

public class PuanGirisiVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public List<(int No, decimal MaxPuan)> Sorular { get; set; } = [];
    public List<PuanGirisSatiriVM> Satirlar { get; set; } = [];
}

/// <summary>Puan girişi formundan gelen bir satır. Puanlar metin olarak alınır (virgül/nokta ikisi de kabul).</summary>
public class PuanGirisFormVM
{
    public int OgrenciId { get; set; }
    public bool Girmedi { get; set; }
    public Dictionary<int, string?> P { get; set; } = [];
}

// ---------- Öğrenme çıktıları ----------

public class CiktiSatiriVM
{
    public int Id { get; set; }
    public int SiraNo { get; set; }
    public string Aciklama { get; set; } = "";
    /// <summary>Kullanımdan kaldırıldı: eski eşleşmeleri durur, yeni eşleştirmede seçilemez.</summary>
    public bool Kaldirildi { get; set; }
    /// <summary>Soru eşleşmesi ya da sonraki döneme kopyası var: silinemez, yalnızca kaldırılabilir.</summary>
    public bool Kullaniliyor { get; set; }
    public string Kod => $"ÖÇ{SiraNo}";
}

public class CiktiSorusuVM
{
    public int No { get; set; }
    public decimal MaxPuan { get; set; }
    public bool Iptal { get; set; }
    public string? Metin { get; set; }
    public HashSet<int> SeciliCiktilar { get; set; } = [];
}

public class CiktilarAdimiVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public List<CiktiSatiriVM> Ciktilar { get; set; } = [];
    public List<CiktiSorusuVM> Sorular { get; set; } = [];
    public SinavAnaliz.Services.Sinavlar.OncekiDonemCiktilari? OncekiDonem { get; set; }
    public bool YapayZekaHazir { get; set; }
    /// <summary>Kutular yapay zekâ önerisiyle işaretlendi (henüz kaydedilmedi).</summary>
    public bool YapayZekaOnerisi { get; set; }
    public List<string> YapayZekaNotlari { get; set; } = [];
}

// ---------- Analiz ve dönem sonu ----------

/// <summary>Öğrenci incelemesi: bir öğrencinin her sorudaki cevabı (A kitapçığı numarası ve şık harfiyle) ve puanı.</summary>
public record SoruCevabiVM(int No, string? Cevap, decimal Puan);

public class OgrenciCevaplariVM
{
    public string Numara { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string? Kitapcik { get; set; }
    public bool Girmedi { get; set; }
    public decimal Puan { get; set; }
    public bool Duzeltildi { get; set; }
    public List<SoruCevabiVM> Sorular { get; set; } = [];
}

public class SinavAnaliziVM
{
    public SinavBasligiVM Baslik { get; set; } = new();
    public SinavAnaliz.Services.Analiz.SinavAnalizi Analiz { get; set; } = null!;
    public List<OgrenciCevaplariVM> OgrenciCevaplari { get; set; } = [];

    /// <summary>Yüklenmiş soru kitapçıkları (harf, dosya adı); raporu gören herkes açabilir.</summary>
    public List<(string Kitapcik, string DosyaAdi)> Kitapciklar { get; set; } = [];

    // Rapor ve bölüm başkanlığına gönderim
    public RaporDurumu RaporDurumu { get; set; }
    public DateTime? RaporGonderimTarihi { get; set; }
    public string? RaporBaskanNotu { get; set; }
    public string? GenelDegerlendirme { get; set; }
    public bool GenelDegerlendirmeYapayZeka { get; set; }
    /// <summary>Dersin öğretim elemanı: değerlendirmeyi yazar, raporu gönderir.</summary>
    public bool Yazabilir { get; set; }
    /// <summary>Dersin bölüm başkanı: gönderilen raporu inceler ya da revizyon ister.</summary>
    public bool Inceleyebilir { get; set; }
    public bool YapayZekaHazir { get; set; }
}

public class DonemSonuVM
{
    public int AcilisId { get; set; }
    public string DersKodu { get; set; } = "";
    public string DersAdi { get; set; } = "";
    public string DonemAdi { get; set; } = "";
    public SinavAnaliz.Services.Analiz.DonemSonuTablosu Tablo { get; set; } = new();
    /// <summary>Dersin eğitmeni (kesinleşmiş derste de OBİS dosyası alabilir).</summary>
    public bool Yazabilir { get; set; }
    public bool KilitAcabilir { get; set; }
    public DateTime? KesinlesmeTarihi { get; set; }
    public int? IndirilecekAktarimId { get; set; }
}

public class GelenRaporVM
{
    public int SinavId { get; set; }
    public int AcilisId { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Donem { get; set; } = "";
    public SinavTuru Tur { get; set; }
    public RaporDurumu Durum { get; set; }
    public DateTime? GonderimTarihi { get; set; }
    public string? Gonderen { get; set; }
    public string? Not { get; set; }
}

public class RaporVM
{
    public int SinavId { get; set; }
    public int AcilisId { get; set; }
    public string DersKodu { get; set; } = "";
    public string DersAdi { get; set; } = "";
    public string Donem { get; set; } = "";
    public SinavTuru Tur { get; set; }
    public SoruTipi SoruTipi { get; set; }
    public RaporDurumu RaporDurumu { get; set; }
    public DateTime? GonderimTarihi { get; set; }
    public string? GenelDegerlendirme { get; set; }
    public bool YapayZeka { get; set; }
    public string? BaskanNotu { get; set; }
    public string? AnahtarKaynagi { get; set; }
    public string? AnahtarOnaylayan { get; set; }
    public DateTime? AnahtarOnayTarihi { get; set; }
    public List<string> Egitmenler { get; set; } = [];
    public SinavAnaliz.Services.Analiz.SinavAnalizi Analiz { get; set; } = null!;
    public int Ust { get; set; }
    public int Orta { get; set; }
    public int Alt { get; set; }
    public List<SinavAnaliz.Services.Analiz.OrnekKagitGrubu> OrnekKagitlar { get; set; } = [];
}

public class BilesenOgrenciVM
{
    public int OgrenciId { get; set; }
    public string Numara { get; set; } = "";
    public string AdSoyad { get; set; } = "";
}

public class NotBilesenleriVM
{
    public int AcilisId { get; set; }
    public string DersKodu { get; set; } = "";
    public string DersAdi { get; set; } = "";
    public SinavAnaliz.Services.Analiz.BilesenYapisi Yapi { get; set; } = null!;
    /// <summary>"bilesenId_ogrenciId" → puan</summary>
    public Dictionary<string, decimal> Puanlar { get; set; } = [];
    public Dictionary<int, decimal> Bonuslar { get; set; } = [];
    public List<BilesenOgrenciVM> Ogrenciler { get; set; } = [];
    public bool Yazabilir { get; set; }
}
