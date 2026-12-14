"""
Geliştirme ve sunum için örnek dosyalar üretir (gerçek öğrenci verisi DEĞİLDİR):

  docs/ornek-dosyalar/BMU201_vize_optik.txt          Optik okuyucu çıktısı (UTF-8, gerçek okuyucu formatı)
  docs/ornek-dosyalar/BMU201_butunleme_optik.txt     Bütünleme optik dosyası
  docs/ornek-dosyalar/BMU201_sinif_listesi_NO.xlsx   OBİS normal öğretim listesi
  docs/ornek-dosyalar/BMU201_sinif_listesi_IO.xlsx   OBİS ikinci öğretim listesi

Çalıştırma:  python tools/ornek_dosya_uret.py
Aynı tohumla (seed) her seferinde aynı dosyalar üretilir.

Optik satır düzeni, hocanın verdiği gerçek okuyucu çıktısıyla aynıdır (hoca_optik_ornegi.txt), 0 tabanlı:
  [0-8] numara  [9-17] boş  [18] sınav türü (anahtarda boş)  [19] boş  [20] kitapçık
  [21-40] ad soyad  [41] boş  [42-141] cevaplar (100)
Sınıf listesi, hocanın verdiği OBİS listesiyle aynı düzendedir: OGRENCINO | ADSOYAD | SINAVNOTU
"""
import random
from pathlib import Path

from openpyxl import Workbook

KOK = Path(__file__).resolve().parent.parent / "docs" / "ornek-dosyalar"
SORU = 25
SIKLAR = "ABCDE"

ADLAR = ["Ahmet", "Ayşe", "Mehmet", "Zeynep", "Mustafa", "Elif", "Emre", "Büşra", "Burak", "Şeyma",
         "Oğuz", "İrem", "Çağrı", "Gizem", "Hüseyin", "Merve", "Yusuf", "Ece", "Furkan", "Özge",
         "Kaan", "Sena", "Tuğba", "Ömer", "Selin", "Berk", "Nur", "İsmail", "Dilara", "Ufuk"]
SOYADLAR = ["Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Öztürk", "Aydın", "Özdemir", "Arslan",
            "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özkan", "Şimşek", "Polat",
            "Erdoğan", "Güneş", "Akın", "Bulut", "Tekin", "Aksoy", "Uçar", "Ateş", "Karaca", "Işık"]

# Soru zorlukları (doğru yapılma olasılığına eklenen etki). 11-15 bilinçli olarak zor:
# ileride bu soruları ölçen öğrenme çıktısı "yetersiz" çıkmalı.
ZORLUK = [0.25, 0.2, 0.15, 0.1, 0.1, 0.05, 0.05, 0.0, 0.0, 0.0,
          -0.35, -0.35, -0.3, -0.3, -0.25, 0.0, 0.05, 0.05, -0.05, -0.1,
          0.1, 0.0, -0.1, -0.15, 0.15]


def main() -> None:
    rnd = random.Random(2026)
    KOK.mkdir(parents=True, exist_ok=True)

    anahtar_a = "".join(rnd.choice(SIKLAR) for _ in range(SORU))
    # B kitapçığı: A'daki sorular ters sırada → B'nin i. sorusu A'nın (SORU-i). sorusu
    anahtar_b = anahtar_a[::-1]

    ogrenciler = []
    for i in range(32):
        ogretim = "NO" if i < 22 else "IO"
        numara = f"22110{'30' if ogretim == 'NO' else '35'}{i + 1:02d}"
        ad = f"{rnd.choice(ADLAR)} {rnd.choice(SOYADLAR)}"
        ogrenciler.append({"numara": numara, "ad": ad, "ogretim": ogretim, "yetenek": rnd.uniform(0.2, 0.85)})

    girmeyen = ogrenciler[5]["numara"]          # listede var, sınava girmedi
    hatali_kodlayan = ogrenciler[12]["numara"]  # optik formda numarasını bir hane yanlış kodladı

    satirlar = [satir("000000000", " ", "", "A", anahtar_a),
                satir("000000000", " ", "", "B", anahtar_b)]

    for o in ogrenciler:
        if o["numara"] == girmeyen:
            continue
        kitapcik = rnd.choice("AB")
        cevaplar_a = []
        for q in range(SORU):
            r = rnd.random()
            if r < 0.06:
                cevaplar_a.append(" ")                      # boş
            elif r < o["yetenek"] + ZORLUK[q] + 0.06:
                cevaplar_a.append(anahtar_a[q])             # doğru
            else:
                yanlislar = [s for s in SIKLAR if s != anahtar_a[q]]
                # 12. soruda öğrencilerin çoğu aynı çeldiriciye düşsün (çeldirici analizi için)
                cevaplar_a.append(yanlislar[0] if q == 11 and rnd.random() < 0.7 else rnd.choice(yanlislar))
        cevaplar = "".join(cevaplar_a) if kitapcik == "A" else "".join(cevaplar_a)[::-1]

        numara = o["numara"]
        if numara == hatali_kodlayan:
            numara = numara[:4] + ("1" if numara[4] != "1" else "2") + numara[5:]
        satirlar.append(satir(numara, "1", turkce_buyuk(o["ad"]), kitapcik, cevaplar))

    dosya_yaz(KOK / "BMU201_vize_optik.txt", satirlar)

    for ogretim in ("NO", "IO"):
        liste_yaz(KOK / f"BMU201_sinif_listesi_{ogretim}.xlsx", [o for o in ogrenciler if o["ogretim"] == ogretim])

    but_anahtari = butunleme_yaz(ogrenciler)

    print(f"Üretildi: {KOK}")
    print(f"  Vize A anahtarı: {anahtar_a}")
    print(f"  Sınava girmeyen: {girmeyen}, numarayı hatalı kodlayan: {hatali_kodlayan}")
    print(f"  Bütünleme A anahtarı: {but_anahtari}, {len(BUTUNLEME_GIRENLER)} öğrenci")


# Demo veritabanında dönem sonunda FF veya DC alan öğrenciler bütünlemeye girer.
# (FF alanlardan 221103006 ve 221103531 bütünlemeye de gelmedi; bu yüzden listede yoklar.)
BUTUNLEME_GIRENLER = [
    "221103007", "221103532", "221103010", "221103021", "221103020", "221103011", "221103523",
    "221103005", "221103015", "221103012", "221103528", "221103014", "221103004", "221103524",
]


def butunleme_yaz(ogrenciler: list) -> str:
    """Bütünleme optik dosyası: sınav türü hanesi 3, yeni anahtar, A/B kitapçığı (B = A'nın ters sırası)."""
    rnd = random.Random(2027)  # vizeden ayrı tohum: vize dosyaları değişmesin
    anahtar_a = "".join(rnd.choice(SIKLAR) for _ in range(SORU))
    anahtar_b = anahtar_a[::-1]
    ad = {o["numara"]: o["ad"] for o in ogrenciler}

    satirlar = [satir("000000000", " ", "", "A", anahtar_a),
                satir("000000000", " ", "", "B", anahtar_b)]
    for numara in BUTUNLEME_GIRENLER:
        yetenek = rnd.uniform(0.45, 0.8)  # bütünlemeye çalışarak gelmişler
        kitapcik = rnd.choice("AB")
        cevaplar_a = "".join(
            " " if (r := rnd.random()) < 0.05
            else anahtar_a[q] if r < yetenek + ZORLUK[q] * 0.5 + 0.05
            else rnd.choice([s for s in SIKLAR if s != anahtar_a[q]])
            for q in range(SORU))
        cevaplar = cevaplar_a if kitapcik == "A" else cevaplar_a[::-1]
        satirlar.append(satir(numara, "3", turkce_buyuk(ad[numara]), kitapcik, cevaplar))

    dosya_yaz(KOK / "BMU201_butunleme_optik.txt", satirlar)
    return anahtar_a


def satir(numara: str, tur: str, ad: str, kitapcik: str, cevaplar: str) -> str:
    """Gerçek okuyucu gibi: alanlar arasında boşluklar, cevap alanı 100 karaktere tamamlanır."""
    return (f"{numara:<9}"[:9] + " " * 9 + tur + " " + kitapcik + f"{ad:<20}"[:20] + " "
            + f"{cevaplar:<100}"[:100])


def dosya_yaz(yol: Path, satirlar: list) -> None:
    """Gerçek okuyucu çıktısı gibi: UTF-8 (BOM'suz), CRLF, son satırın sonundaki boşluklar kırpılmış."""
    satirlar = satirlar[:-1] + [satirlar[-1].rstrip()]
    yol.write_bytes("\r\n".join(satirlar).encode("utf-8"))


def turkce_buyuk(s: str) -> str:
    return s.replace("i", "İ").replace("ı", "I").upper()


def liste_yaz(yol: Path, ogrenciler: list) -> None:
    """Hocanın verdiği OBİS listesiyle aynı: OGRENCINO (sayı) | ADSOYAD | SINAVNOTU (boş)."""
    wb = Workbook()
    ws = wb.active
    ws.title = "Sayfa1"
    ws.append(["OGRENCINO", "ADSOYAD", "SINAVNOTU"])
    for o in sorted(ogrenciler, key=lambda o: o["numara"]):
        ws.append([int(o["numara"]), turkce_buyuk(o["ad"]), None])
    for sutun, genislik in zip("ABC", (12, 24, 11)):
        ws.column_dimensions[sutun].width = genislik
    wb.save(yol)


if __name__ == "__main__":
    main()
