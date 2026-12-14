namespace SinavAnaliz.Services;

/// <summary>Servis işlemlerinin sonucu: başarılı mı, kullanıcıya gösterilecek mesaj ne.</summary>
public record IslemSonucu(bool Basarili, string Mesaj)
{
    public static IslemSonucu Tamam(string mesaj = "") => new(true, mesaj);
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}
