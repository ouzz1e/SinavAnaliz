using Microsoft.AspNetCore.DataProtection;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Data.Seed;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services;
using SinavAnaliz.Web.Altyapi;

var builder = WebApplication.CreateBuilder(args);

// --- Veritabanı ---
// Birden fazla liste yüklenen sorgular (ör. ders sayfası: eğitmenler + sınavlar + çıktılar + öğrenciler)
// tek dev JOIN yerine ayrı sorgularla çekilir. Tek sorguda satırlar çarpılıyor ve büyük bir sıralama belleği
// isteniyordu; makinede RAM azken SQL Server bu belleği veremeyip 25 sn bekletiyordu.
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Varsayilan"),
        sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// --- Kimlik ve roller ---
builder.Services
    .AddIdentity<Kullanici, IdentityRole<int>>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddPasswordValidator<TahminEdilebilirSifreDogrulayici>()
    .AddClaimsPrincipalFactory<KullaniciClaimFabrikasi>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.Cookie.Name = "SinavAnaliz.Oturum";
});

// --- MVC: varsayılan olarak her sayfa giriş ister; serbest sayfalar [AllowAnonymous] ile açılır ---
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
    o.Filters.Add<SifreDegistirmeZorunluFiltresi>();
});

// Razor, Türkçe karakterleri (ş, ğ, ı…) &#x...; biçimine çevirmesin
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddSinavAnalizServisleri();
// Giriş ve şifre sıfırlama: aynı IP'den 5 dakikada en fazla 10 istek (kaba kuvvet denemesine karşı; hesap kilidine ek).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("giris", http => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
    o.OnRejected = async (ctx, iptal) =>
    {
        ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("Çok fazla deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin.", iptal);
    };
});
// Bologna sitesine ulaşılamazsa (ör. yurt dışındaki sunucudan) kullanılacak kayıtlı sayfa kopyaları.
SinavAnaliz.Services.Bologna.BolognaServisi.KopyaKlasoru = Path.Combine(builder.Environment.ContentRootPath, "BolognaKopya");
// Selçuk Bologna sisteminden ders bilgisi çekmek için (öğrenme çıktıları). Kısa zaman aşımı: site yanıt vermezse sayfa beklemesin.
builder.Services.AddHttpClient<SinavAnaliz.Services.Bologna.BolognaServisi>(c =>
{
    c.BaseAddress = new Uri(SinavAnaliz.Services.Bologna.BolognaServisi.SiteAdresi);
    c.Timeout = TimeSpan.FromSeconds(20);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("SinavAnaliz/1.0");
});
// Yapay zekâ (Google Gemini). PDF okuma ve metin üretimi uzun sürebilir.
builder.Services.AddHttpClient<SinavAnaliz.Services.YapayZeka.YapayZekaServisi>(c =>
{
    c.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    c.Timeout = TimeSpan.FromSeconds(120);
});
// API anahtarı gibi gizli ayarları şifreleyen anahtarlar uygulama klasöründe saklanır (sunucu yeniden başlasa da çözülebilsin).
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "anahtarlar")))
    .SetApplicationName("SinavAnaliz");
builder.Services.AddScoped<VeriTohumlayici>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<DonemBaglami>();

var app = builder.Build();

// --- Türkçe kültür (tarih, ondalık ayırıcı, sıralama) ---
var tr = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(tr),
    SupportedCultures = [tr],
    SupportedUICultures = [tr]
});

// --- Veritabanını güncelle ve temel kayıtları oluştur ---
using (var scope = app.Services.CreateScope())
{
    var ayarlar = builder.Configuration.GetSection("Tohum").Get<TohumAyarlari>() ?? new TohumAyarlari();
    await scope.ServiceProvider.GetRequiredService<VeriTohumlayici>().CalistirAsync(ayarlar);
    await SinavAnaliz.Services.Analiz.NotKurallari.EksikleriSabitleAsync(scope.ServiceProvider.GetRequiredService<SinavAnaliz.Data.AppDbContext>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Hata");
    app.UseHsts();
}

app.UseHttpsRedirection();
// Güvenlik başlıkları: içerik türü tahmini kapalı, sayfa başka sitede çerçeve içinde açılamaz, adres bilgisi dışarı sızmaz.
app.Use(async (ctx, sonraki) =>
{
    var b = ctx.Response.Headers;
    b["X-Content-Type-Options"] = "nosniff";
    b["X-Frame-Options"] = "DENY";
    b["Referrer-Policy"] = "strict-origin-when-cross-origin";
    b["Content-Security-Policy"] = "frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
    await sonraki();
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "alanlar",
        pattern: "{area:exists}/{controller=Ana}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Pano}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
