using System.Globalization;
using Microsoft.AspNetCore.Identity;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Web.Altyapi;

/// <summary>
/// Uzunluk ve rakam kuralına ek olarak tahmin edilebilir şifreleri reddeder: yaygın şifreler, ardışık ya da tekrar eden
/// karakterler, kurum / sistem adı ve kullanıcının kendi e-postası ya da adı. Geçici şifre, ilk giriş ve sıfırlama
/// sonrası değişim dahil bütün şifre belirleme işlemlerinde çalışır.
/// </summary>
public class TahminEdilebilirSifreDogrulayici : IPasswordValidator<Kullanici>
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly HashSet<string> Yaygin = new(StringComparer.Ordinal)
    {
        "12345678", "123456789", "1234567890", "87654321", "11111111", "00000000", "12341234", "11223344", "1q2w3e4r", "1qaz2wsx",
        "password", "password1", "passw0rd", "qwerty12", "qwerty123", "qwertyui", "asdfgh12", "zxcvbn12", "abc12345", "abcd1234",
        "iloveyou", "letmein1", "welcome1", "admin123", "admin1234", "root1234", "test1234", "deneme12", "deneme123", "sifre123",
        "şifre123", "parola12", "parola123", "galatasaray", "fenerbahce", "besiktas", "trabzonspor", "türkiye1", "turkiye1",
        "ankara06", "istanbul34", "konya42", "selcuk42", "sinav123", "ogrenci1", "öğrenci1", "hoca1234", "qwe12345", "asd12345"
    };

    private static readonly string[] YasakParcalar = ["selcuk", "selçuk", "sifre", "şifre", "parola", "password", "sinav", "sınav", "analiz", "qwerty", "123456", "abcdef"];

    public Task<IdentityResult> ValidateAsync(UserManager<Kullanici> manager, Kullanici user, string? password)
    {
        if (string.IsNullOrEmpty(password)) return Task.FromResult(IdentityResult.Success);
        var s = password.ToLower(Tr);
        var hatalar = new List<IdentityError>();
        void Hata(string kod, string mesaj) => hatalar.Add(new IdentityError { Code = kod, Description = mesaj });

        if (Yaygin.Contains(s) || YasakParcalar.Any(s.Contains))
            Hata("YayginSifre", "Bu şifre çok yaygın ya da kolay tahmin edilir (ör. 12345678, sifre123, selcuk42). Başka bir şifre seçin.");
        if (s.Distinct().Count() <= 3)
            Hata("TekrarliSifre", "Şifre en az 4 farklı karakter içermeli.");
        if (Ardisik(s))
            Hata("ArdisikSifre", "Şifre art arda gelen 5 karakter (ör. 12345, abcde) içermemeli.");

        var eposta = (user.Email ?? user.UserName ?? "").ToLower(Tr).Split('@')[0];
        var parcalar = eposta.Split('.', '_', '-').Concat((user.AdSoyad ?? "").ToLower(Tr).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(p => p.Length >= 3);
        if (parcalar.Any(s.Contains))
            Hata("KisiselSifre", "Şifre adınızı, soyadınızı ya da e-posta adresinizi içermemeli.");

        return Task.FromResult(hatalar.Count == 0 ? IdentityResult.Success : IdentityResult.Failed([.. hatalar]));
    }

    private static bool Ardisik(string s)
    {
        for (var i = 0; i + 4 < s.Length; i++)
        {
            var artan = true; var azalan = true;
            for (var j = i; j < i + 4; j++)
            {
                artan &= s[j + 1] == s[j] + 1;
                azalan &= s[j + 1] == s[j] - 1;
            }
            if (artan || azalan) return true;
        }
        return false;
    }
}
