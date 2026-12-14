using System.Text;

namespace SinavAnaliz.Services.Analiz;

/// <summary>
/// Sınavın genel değerlendirmesi için taslak: yapay zekâya verilecek istem ve yapay zekâ yokken kullanılan kural tabanlı
/// metin. Her ikisi de yalnızca başlangıç önerisidir; öğretim elemanı düzenler ya da tamamen kendisi yazar.
/// </summary>
public static class GenelDegerlendirmeTaslagi
{
    public const string Sistem =
        "Sen bir üniversitede ölçme ve değerlendirme uzmanısın. Öğretim elemanının sınav analizini yorumlamasına yardım ediyorsun. " +
        "Yalnızca verilen sayılara dayan, uydurma bilgi ekleme, öğrenci adı kullanma. Kısa, resmî ve anlaşılır Türkçe yaz. " +
        "Karar vermek öğretim elemanının işidir; sen yalnızca gözlem ve öneri sun.";

    public static string Istem(SinavAnalizi a, string ders, string sinav)
    {
        var g = a.Genel;
        var s = new StringBuilder();
        s.AppendLine($"Ders: {ders}. Sınav: {sinav}.");
        s.AppendLine($"Katılan {g.Katilan}, girmeyen {g.Girmeyen}. Ortalama {g.Ortalama:0.0}, medyan {g.Medyan:0.0}, standart sapma {g.StdSapma:0.0}, en düşük {g.EnDusuk:0.#}, en yüksek {g.EnYuksek:0.#}.");
        s.AppendLine("Soru analizi (no: güçlük p, ayırt edicilik D, ölçtüğü çıktılar):");
        var kod = a.Ciktilar.ToDictionary(c => c.Id, c => c.Kod);
        foreach (var q in a.Sorular.Where(q => !q.Iptal))
            s.AppendLine($"- S{q.No}: p={q.Guclik:0.00} ({q.GuclukYorumu}), D={(q.AyirtEdicilik?.ToString("0.00") ?? "—")}, çıktılar: {string.Join(",", q.CiktiIdleri.Select(i => kod.GetValueOrDefault(i, "?")))}");
        s.AppendLine($"Öğrenme çıktıları (sağlandı eşiği %{a.Esik}):");
        foreach (var c in a.Ciktilar)
            s.AppendLine($"- {c.Kod} \"{c.Aciklama}\": başarı {(c.Basari?.ToString("0.#") ?? "ölçülmedi")}%{(c.Saglandi == false ? " (sağlanmadı)" : "")}");
        if (a.Bulgular.Count > 0) s.AppendLine("Sistemin otomatik bulguları: " + string.Join(" | ", a.Bulgular));
        s.AppendLine();
        s.AppendLine("Şu beş başlıkla, her biri 2-4 cümlelik düz metin bir genel değerlendirme yaz (madde imi kullanma, başlıkları aynen yaz):");
        s.AppendLine("Genel başarı durumu / Öğrencilerin zorlandığı konular / Başarılı olunan öğrenme çıktıları / Eksik kalan kazanımlar / Öğretim sürecine yönelik iyileştirme önerileri");
        return s.ToString();
    }

    /// <summary>Yapay zekâ kullanılamadığında aynı başlıklarla sayılardan üretilen taslak.</summary>
    public static string KuralTabanli(SinavAnalizi a)
    {
        var g = a.Genel;
        var gecerli = a.Sorular.Where(q => !q.Iptal).ToList();
        var zor = gecerli.Where(q => q.Guclik < 0.4m).Select(q => $"S{q.No}").ToList();
        var dusukD = gecerli.Where(q => q.AyirtEdicilik is < 0.2m).Select(q => $"S{q.No}").ToList();
        var saglanan = a.Ciktilar.Where(c => c.Saglandi == true).ToList();
        var eksik = a.Ciktilar.Where(c => c.Saglandi == false).ToList();
        var s = new StringBuilder();

        s.AppendLine("Genel başarı durumu");
        s.AppendLine($"Sınava {g.Katilan} öğrenci katıldı; ortalama {g.Ortalama:0.0}, medyan {g.Medyan:0.0} ve standart sapma {g.StdSapma:0.0} oldu. " +
                     (g.Ortalama >= 60 ? "Sınıfın genel başarısı yeterli düzeydedir." : g.Ortalama >= 45 ? "Sınıfın genel başarısı orta düzeydedir." : "Sınıfın genel başarısı düşüktür."));
        s.AppendLine();
        s.AppendLine("Öğrencilerin zorlandığı konular");
        s.AppendLine(zor.Count > 0
            ? $"{string.Join(", ", zor)} numaralı sorular zor bulundu (doğru/başarı oranı %40'ın altında). Bu soruların ölçtüğü konular gözden geçirilmelidir."
            : "Güçlük indeksi %40'ın altında kalan soru yok.");
        if (dusukD.Count > 0) s.AppendLine($"{string.Join(", ", dusukD)} numaralı soruların ayırt ediciliği düşük; soru ifadesi ve cevap anahtarı kontrol edilmelidir.");
        s.AppendLine();
        s.AppendLine("Başarılı olunan öğrenme çıktıları");
        s.AppendLine(saglanan.Count > 0 ? string.Join(", ", saglanan.Select(c => $"{c.Kod} (%{c.Basari:0.#})")) + $" %{a.Esik} eşiğini geçti." : "Eşiği geçen öğrenme çıktısı yok.");
        s.AppendLine();
        s.AppendLine("Eksik kalan kazanımlar");
        s.AppendLine(eksik.Count > 0 ? string.Join(", ", eksik.Select(c => $"{c.Kod} (%{c.Basari:0.#})")) + " eşiğin altında kaldı." : "Eşiğin altında kalan öğrenme çıktısı yok.");
        s.AppendLine();
        s.AppendLine("Öğretim sürecine yönelik iyileştirme önerileri");
        s.AppendLine(eksik.Count > 0
            ? $"{string.Join(", ", eksik.Select(c => c.Kod))} ile ilgili konular için ek uygulama ve örnek çözüm yapılması, bir sonraki değerlendirmede bu çıktıların yeniden ölçülmesi önerilir."
            : "Mevcut öğretim yaklaşımı sürdürülebilir; zor bulunan sorular için ek alıştırma verilebilir.");
        return s.ToString().Trim();
    }
}
