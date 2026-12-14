"""
Bologna sitesinin kayıtlı kopyasını oluşturur / yeniler.

Selçuk Bologna sunucusu yurt dışındaki veya bulut barındırma adreslerinden gelen bağlantıları reddedebilir.
Bu durumda canlı uygulama, src/SinavAnaliz.Web/BolognaKopya klasöründeki kopyadan okur (BolognaServisi.KopyaKlasoru).
Betik Türkiye'deki bir bilgisayarda çalıştırılır; her sayfa, uygulamanın istediği tam adresin SHA-256 özetinin
ilk 32 hanesi + ".html.gz" adıyla gzip'li kaydedilir.

Kullanım:
    python tools/bologna_kopya_kaydet.py [bologna_adresi ...]
    örn. python tools/bologna_kopya_kaydet.py teknoloji_fakultesi-bilgisayar_muhendisligi

Adres verilmezse Teknoloji Fakültesi'nin lisans programları kaydedilir.
"""
import concurrent.futures as cf
import gzip
import hashlib
import os
import re
import sys
import urllib.request

ESKI = "https://bologna.selcuk.edu.tr/"
KLASOR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "SinavAnaliz.Web", "BolognaKopya")
VARSAYILAN = [
    "teknoloji_fakultesi-bilgisayar_muhendisligi",
    "teknoloji_fakultesi-elektrik_elektronik_muhendisligi",
    "teknoloji_fakultesi-makine_muhendisligi",
    "teknoloji_fakultesi-mekatronik_muhendisligi",
    "teknoloji_fakultesi-metalurji_ve_malzeme_muhendisligi",
]


def eski_program_adresi(adres: str) -> str:
    """BolognaServisi.EskiProgramAdresi ile aynı dönüşüm."""
    p = adres.split("-", 1)
    if len(p) < 2:
        return adres
    fakulte = p[0][: -len("_fakultesi")] if p[0].endswith("_fakultesi") else p[0]
    return f"{fakulte}-{p[1]}-{p[1]}-lisans"


def dosya_adi(adres: str) -> str:
    return hashlib.sha256(adres.encode("utf-8")).hexdigest()[:32] + ".html.gz"


def indir(adres: str) -> bytes | None:
    for _ in range(3):
        try:
            istek = urllib.request.Request(adres, headers={"User-Agent": "SinavAnaliz/1.0"})
            with urllib.request.urlopen(istek, timeout=60) as yanit:
                icerik = yanit.read()
            with open(os.path.join(KLASOR, dosya_adi(adres)), "wb") as f:
                f.write(gzip.compress(icerik, 9))
            return icerik
        except Exception:
            pass
    print("  BAŞARISIZ:", adres)
    return None


def main() -> None:
    os.makedirs(KLASOR, exist_ok=True)
    for adres in sys.argv[1:] or VARSAYILAN:
        program = eski_program_adresi(adres)
        plan = indir(f"{ESKI}tr/dersler/{program}")
        if plan is None:
            continue
        anahtarlar = sorted(set(re.findall(r"sDgetir\('(\d+)'\)", plan.decode("utf-8", "ignore"))))
        adresler = [f"{ESKI}Home/IDersAyrinti?id={a}&lang=tr&programId={program}" for a in anahtarlar]
        with cf.ThreadPoolExecutor(4) as havuz:
            basarili = sum(1 for x in havuz.map(indir, adresler) if x)
        print(f"{adres}: {basarili}/{len(adresler)} ders sayfası")


if __name__ == "__main__":
    main()
