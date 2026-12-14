using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Tests;

public class VeritabaniModeliTestleri
{
    // Model oluşturmak için veritabanına bağlanmak gerekmez.
    private static AppDbContext YeniBaglam() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=.;Database=Test").Options);

    [Fact]
    public void ZincirlemeSilme_YalnizcaSahiplikIliskilerindeVar()
    {
        using var db = YeniBaglam();

        var cascade = db.Model.GetEntityTypes()
            .Where(e => e.ClrType.Namespace == typeof(Sinav).Namespace)
            .SelectMany(e => e.GetForeignKeys())
            .Where(fk => fk.DeleteBehavior == DeleteBehavior.Cascade)
            .Select(fk => $"{fk.PrincipalEntityType.ClrType.Name}->{fk.DeclaringEntityType.ClrType.Name}")
            .OrderBy(x => x)
            .ToList();

        Assert.Equal(
        [
            "DersAcilis->DersEgitmen", "DersAcilis->DersKaydi", "DersAcilis->ObisAktarimi", "DersAcilis->OgrenmeCiktisi",
            "Sinav->AnalizRaporu", "Sinav->CevapAnahtari", "Sinav->NotDegisikligi", "Sinav->SinavSonucu", "Sinav->Soru",
            "SinavSonucu->SoruPuani", "Soru->SoruCiktiEslesme"
        ], cascade);
    }

    [Fact]
    public void OgrenciSilinemez_NotlariVarsaKorunur()
    {
        using var db = YeniBaglam();
        var fk = db.Model.FindEntityType(typeof(SinavSonucu))!.GetForeignKeys()
            .Single(f => f.PrincipalEntityType.ClrType == typeof(Ogrenci));

        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public void HarfNotuTablosu_YonergeTablo1IleAyni_VeBoslukBirakmaz()
    {
        using var db = YeniBaglam();
        // Seed (HasData) verisi yalnızca tasarım-zamanı modelinde tutulur.
        var araliklar = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(HarfNotuAraligi))!.GetSeedData()
            .Select(d => (Harf: (string)d["Harf"]!, Alt: (int)d["AltSinir"]!, Ust: (int)d["UstSinir"]!))
            .OrderBy(a => a.Alt)
            .ToList();

        Assert.Equal(["FF", "DC", "CC", "CB", "BB", "BA", "AA"], araliklar.Select(a => a.Harf));
        Assert.Equal(0, araliklar[0].Alt);
        Assert.Equal(100, araliklar[^1].Ust);
        for (var i = 1; i < araliklar.Count; i++)
            Assert.Equal(araliklar[i - 1].Ust + 1, araliklar[i].Alt); // 0..100 arası her tam sayı tek bir harfe düşer
    }
}
