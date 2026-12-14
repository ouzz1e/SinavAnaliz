using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.YapayZeka;

/// <param name="Dosya">İsteğe eklenecek dosya (ör. soru kitapçığı PDF'i).</param>
public record YapayZekaIstegi(string Sistem, string Istem, byte[]? Dosya = null, string? DosyaTuru = null, bool Json = false)
{
    /// <summary>Birden çok belge (ör. A ve B kitapçığı). PDF dosya olarak, Word belgesi çıkarılmış metin olarak gönderilir.</summary>
    public IReadOnlyList<YapayZekaEki> Ekler { get; init; } = [];
}

/// <param name="Etiket">Belgeden hemen önce yazılan başlık ("A KİTAPÇIĞI:").</param>
/// <param name="Veri">PDF baytları; null ise <paramref name="Metin"/> gönderilir.</param>
public record YapayZekaEki(string Etiket, byte[]? Veri, string? Tur, string? Metin);

/// <summary>
/// Google Gemini ile metin üretimi. Anahtar kaynak kodda tutulmaz: bilgi işlemin yönetim ekranından girdiği anahtar
/// veritabanında ASP.NET Data Protection ile şifreli saklanır; yoksa "YapayZeka:ApiAnahtari" yapılandırmasından
/// (ortam değişkeni / user-secrets) okunur. Servise ulaşılamazsa çağıran hata mesajı alır ve manuel işlem sürer.
/// </summary>
public class YapayZekaServisi(AppDbContext db, HttpClient http, IDataProtectionProvider koruma, IConfiguration ayarlar)
{
    public const string VarsayilanModel = "gemini-3.5-flash-lite";
    private const string Amac = "SinavAnaliz.YapayZekaAnahtari";

    public string Sifrele(string anahtar) => koruma.CreateProtector(Amac).Protect(anahtar);

    private async Task<(string? Anahtar, string Model)> AyarAsync()
    {
        var a = await db.YapayZekaAyarlari.AsNoTracking().FirstOrDefaultAsync();
        var model = string.IsNullOrWhiteSpace(a?.Model) ? ayarlar["YapayZeka:Model"] ?? VarsayilanModel : a!.Model!;
        if (a is { Saglayici: YapayZekaSaglayici.Yok, SifreliApiAnahtari: not null }) return (null, model);   // bilgi işlem kapattı
        if (a?.SifreliApiAnahtari is { } sifreli)
        {
            try { return (koruma.CreateProtector(Amac).Unprotect(sifreli), model); }
            catch (System.Security.Cryptography.CryptographicException) { /* anahtar başka sunucuda şifrelenmiş; yapılandırmaya düş */ }
        }
        var yapilandirma = ayarlar["YapayZeka:ApiAnahtari"];
        return (string.IsNullOrWhiteSpace(yapilandirma) ? null : yapilandirma, model);
    }

    public async Task<bool> HazirMiAsync() => (await AyarAsync()).Anahtar != null;

    public async Task<(string? Metin, string? Hata)> UretAsync(YapayZekaIstegi istek, CancellationToken iptal = default)
    {
        var (anahtar, model) = await AyarAsync();
        if (anahtar == null) return (null, "Yapay zekâ servisi tanımlı değil. Bilgi işlem yöneticisi API anahtarını girene kadar bu işlemi elle yapabilirsiniz.");

        var parcalar = new JsonArray { new JsonObject { ["text"] = istek.Istem } };
        if (istek.Dosya != null)
            parcalar.Add(new JsonObject
            {
                ["inline_data"] = new JsonObject { ["mime_type"] = istek.DosyaTuru ?? "application/pdf", ["data"] = Convert.ToBase64String(istek.Dosya) }
            });
        foreach (var ek in istek.Ekler)
        {
            parcalar.Add(new JsonObject { ["text"] = ek.Etiket });
            parcalar.Add(ek.Veri != null
                ? new JsonObject { ["inline_data"] = new JsonObject { ["mime_type"] = ek.Tur ?? "application/pdf", ["data"] = Convert.ToBase64String(ek.Veri) } }
                : new JsonObject { ["text"] = ek.Metin ?? "" });
        }
        var govde = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray { new JsonObject { ["text"] = istek.Sistem } } },
            ["contents"] = new JsonArray { new JsonObject { ["role"] = "user", ["parts"] = parcalar } },
            ["generationConfig"] = istek.Json
                ? new JsonObject { ["temperature"] = 0.1, ["responseMimeType"] = "application/json" }
                : new JsonObject { ["temperature"] = 0.4 }
        };

        try
        {
            using var mesaj = new HttpRequestMessage(HttpMethod.Post, $"v1beta/models/{Uri.EscapeDataString(model)}:generateContent")
            {
                Content = JsonContent.Create(govde)
            };
            mesaj.Headers.Add("x-goog-api-key", anahtar);
            using var yanit = await http.SendAsync(mesaj, iptal);
            var icerik = await yanit.Content.ReadAsStringAsync(iptal);
            if (!yanit.IsSuccessStatusCode)
                return (null, (int)yanit.StatusCode switch
                {
                    400 or 403 => "Yapay zekâ servisi isteği reddetti (API anahtarı ya da model adı geçersiz olabilir). Bilgi işleme bildirin.",
                    429 => "Yapay zekâ servisinin ücretsiz kotası doldu. Bir süre sonra tekrar deneyin ya da işlemi elle yapın.",
                    _ => $"Yapay zekâ servisi yanıt vermedi ({(int)yanit.StatusCode}). İşlemi elle yapabilirsiniz."
                });

            var kok = JsonNode.Parse(icerik);
            var metin = string.Concat((kok?["candidates"]?[0]?["content"]?["parts"]?.AsArray() ?? [])
                .Select(p => p?["text"]?.GetValue<string>() ?? ""));
            return string.IsNullOrWhiteSpace(metin) ? (null, "Yapay zekâ boş yanıt döndü. Tekrar deneyin ya da elle girin.") : (metin.Trim(), null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return (null, "Yapay zekâ servisine ulaşılamadı. İşlemi elle yapabilirsiniz.");
        }
    }

    /// <summary>Yanıttaki JSON'u ayıklar (model bazen ```json … ``` içine sarar).</summary>
    public static JsonNode? JsonAyikla(string metin)
    {
        var bas = metin.IndexOfAny(['{', '[']);
        var son = Math.Max(metin.LastIndexOf('}'), metin.LastIndexOf(']'));
        if (bas < 0 || son <= bas) return null;
        try { return JsonNode.Parse(metin[bas..(son + 1)]); }
        catch (JsonException) { return null; }
    }
}
