using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Services.Analiz;

/// <summary>Bir sınavın verisini veritabanından okuyup <see cref="SinavAnalizHesaplayici"/>'ya verir.</summary>
public class AnalizServisi(AppDbContext db)
{

    public async Task<SinavAnalizi?> SinavAnaliziAsync(int sinavId)
    {
        var sinav = await db.Sinavlar.AsNoTracking()
            .Include(s => s.Sorular).ThenInclude(s => s.Eslesmeler)
            .Include(s => s.CevapAnahtarlari)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null || !SinavServisi.SonuclarHazir(sinav)) return null;

        // Doğru şık A kitapçığına göre; kitapçıklar yalnızca soru sırasını değiştiriyorsa şık harfleri ortaktır.
        var aAnahtari = sinav.CevapAnahtarlari.FirstOrDefault(a => a.Kitapcik == "A")?.Cevaplar;
        var sorular = sinav.Sorular.OrderBy(s => s.No).Select(s => new AnalizSorusu(
            s.No, s.MaxPuan, s.Iptal,
            aAnahtari != null && s.No <= aAnahtari.Length ? aAnahtari[s.No - 1].ToString() : null,
            s.Eslesmeler.Select(e => e.OgrenmeCiktisiId).ToList())).ToList();

        var sonuclar = await db.SinavSonuclari.AsNoTracking()
            .Where(r => r.SinavId == sinavId)
            .Select(r => new
            {
                r.OgrenciId, r.Girmedi, r.HesaplananPuan, r.DuzeltilmisPuan,
                Puanlar = r.SoruPuanlari.Select(p => new { p.Soru.No, p.Puan, p.Cevap }).ToList()
            })
            .ToListAsync();

        var katilanlar = sonuclar.Where(r => !r.Girmedi).Select(r => new AnalizOgrencisi(
            r.OgrenciId,
            r.DuzeltilmisPuan ?? r.HesaplananPuan,
            r.Puanlar.ToDictionary(p => p.No, p => (p.Puan, p.Cevap)))).ToList();

        var ciktilar = await db.OgrenmeCiktilari.AsNoTracking()
            .Where(c => c.DersAcilisId == sinav.DersAcilisId && (c.KaldirilmaTarihi == null || c.Eslesmeler.Any(e => e.Soru.SinavId == sinav.Id)))
            .OrderBy(c => c.SiraNo)
            .Select(c => new AnalizCiktisi(c.Id, "ÖÇ" + c.SiraNo, c.Aciklama))
            .ToListAsync();

        return SinavAnalizHesaplayici.Hesapla(sorular, katilanlar, sonuclar.Count(r => r.Girmedi), ciktilar,
            (await NotKurallari.DersIcinAsync(db, sinav.DersAcilisId)).CiktiBasariEsigi, sinav.SoruTipi == SoruTipi.CoktanSecmeli);
    }
}
