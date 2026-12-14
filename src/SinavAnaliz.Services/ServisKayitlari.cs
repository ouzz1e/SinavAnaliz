using Microsoft.Extensions.DependencyInjection;
using SinavAnaliz.Services.Analiz;
using SinavAnaliz.Services.Bologna;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Hesap;
using SinavAnaliz.Services.Sinavlar;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Services.Yonetim;

namespace SinavAnaliz.Services;

public static class ServisKayitlari
{
    /// <summary>İş katmanı servislerini DI kabına ekler. Program.cs bunu tek satırla çağırır.</summary>
    public static IServiceCollection AddSinavAnalizServisleri(this IServiceCollection services)
    {
        services.AddScoped<IslemKaydiServisi>();
        services.AddScoped<YetkiServisi>();
        services.AddScoped<SifreSifirlamaServisi>();
        services.AddScoped<KullaniciYonetimServisi>();
        services.AddScoped<KurumServisi>();
        services.AddScoped<DersServisi>();
        services.AddScoped<SinifListesiServisi>();
        services.AddScoped<OptikFormServisi>();
        services.AddScoped<SinavServisi>();
        services.AddScoped<AcikUcluServisi>();
        services.AddScoped<OgrenmeCiktisiServisi>();
        services.AddScoped<AnalizServisi>();
        services.AddScoped<DonemSonuServisi>();
        services.AddScoped<BolognaAktarimServisi>(); // BolognaServisi (HttpClient) web katmanında kaydedilir
        services.AddScoped<BolognaDersAktarimServisi>();
        services.AddScoped<BolognaHesapServisi>();
        services.AddScoped<SinavAnaliz.Services.Analiz.RaporServisi>();
        services.AddScoped<SinavAnaliz.Services.Analiz.NotBileseniServisi>();
        services.AddScoped<SinavAnaliz.Services.YapayZeka.KitapcikOnerici>();
        services.AddScoped<SinavAnaliz.Services.Yonetim.NotKurallariServisi>();
        services.AddScoped<SinavAnaliz.Services.Yetki.IslemKaydiSorgusu>();
        return services;
    }
}
