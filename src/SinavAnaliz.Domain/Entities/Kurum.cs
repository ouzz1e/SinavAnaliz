using Microsoft.AspNetCore.Identity;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Domain.Entities;

public class Fakulte
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    public ICollection<Bolum> Bolumler { get; set; } = [];
}

public class Bolum
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    /// <summary>
    /// Bölümün Selçuk Bologna sistemindeki adresi, ör. "teknoloji_fakultesi-bilgisayar_muhendisligi"
    /// (bolognayeni.selcuk.edu.tr/&lt;adres&gt;/dersler). Doluysa derslerin öğrenme çıktıları oradan çekilebilir.
    /// </summary>
    public string? BolognaAdresi { get; set; }

    public int FakulteId { get; set; }
    public Fakulte Fakulte { get; set; } = null!;

    public ICollection<Ders> Dersler { get; set; } = [];
    public ICollection<Kullanici> Kullanicilar { get; set; } = [];
}

/// <summary>Sisteme giriş yapan personel. Roller Identity üzerinden atanır.</summary>
public class Kullanici : IdentityUser<int>
{
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }

    /// <summary>Öğretim elemanı ve bölüm başkanı için bölüm; dekan için fakültesi bölüm üzerinden bulunur.</summary>
    public int? BolumId { get; set; }
    public Bolum? Bolum { get; set; }

    /// <summary>İlk girişte veya yönetici tarafından şifre verildiğinde true olur.</summary>
    public bool SifreDegistirmeli { get; set; } = true;

    /// <summary>
    /// Yöneticinin verdiği geçici şifrenin son geçerlilik zamanı; bu süre içinde giriş yapıp kendi şifresini belirlemeyen
    /// kullanıcı o şifreyle giremez, yeni geçici şifre ister. Kullanıcı kendi şifresini belirleyince null olur.
    /// Kurulumdaki başlangıç hesaplarında da null'dır (süresiz).
    /// </summary>
    public DateTime? GeciciSifreSonTarihi { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public string GorunenAd => string.IsNullOrWhiteSpace(Unvan) ? AdSoyad : $"{Unvan} {AdSoyad}";
}

public class Donem
{
    public int Id { get; set; }

    /// <summary>Örn. "2026-2027"</summary>
    public string AkademikYil { get; set; } = "";
    public Yariyil Yariyil { get; set; }

    /// <summary>Varsayılan olarak açılan dönem. Yalnızca bir dönem aktif olur.</summary>
    public bool Aktif { get; set; }

    /// <summary>Dekanlık dönemi kapattı (arşivledi): dönemin bütün dersleri salt okunur olur. Yeniden açılabilir.</summary>
    public DateTime? KapanisTarihi { get; set; }

    public string Ad => $"{AkademikYil} {(Yariyil == Yariyil.Guz ? "Güz" : Yariyil == Yariyil.Bahar ? "Bahar" : "Yaz")}";
}
