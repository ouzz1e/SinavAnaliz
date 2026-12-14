// Tanıtım turu (/Tanitim, giriş gerektirmez). Sayfadaki örnek ekranlar ([data-ekran]) arasında adım adım ilerler;
// her adımda bir bölümü vurgular ve açıklar. Ekranlardaki veriler görünümde yazılı örneklerdir.
(() => {
    if (!document.body.hasAttribute('data-tanitim')) return;

    // Üst çubukta görünen örnek kullanıcı, ekranın hangi role ait olduğunu gösterir.
    const KULLANICILAR = {
        hoca: { ad: 'Dr. Öğr. Üyesi Ali Örnek', bas: 'AÖ', menu: ['Dersler'], aktif: 'Dersler' },
        baskan: { ad: 'Doç. Dr. Ayşe Örnek (Bölüm Başkanlığı)', bas: 'AÖ', menu: ['Dersler', 'Yönetim'], aktif: 'Yönetim' },
        dekan: { ad: 'Prof. Dr. Mehmet Örnek (Dekanlık)', bas: 'MÖ', menu: ['Dersler', 'Yönetim'], aktif: 'Yönetim' },
        yonetici: { ad: 'Bilgi İşlem Yöneticisi', bas: 'Bİ', menu: ['Yönetim'], aktif: 'Yönetim' }
    };

    const BOLUMLER = ['Ders hazırlığı', 'Sınav girişi', 'Sonuç ve analiz', 'Dönem sonu', 'Roller'];

    // ekran: gösterilecek örnek ekran · hedef: vurgulanacak öğe (yoksa kart ortada) · bolum: BOLUMLER sırası
    const ADIMLAR = [
        {
            bolum: 0, ekran: 'pano', baslik: 'Sınav Değerlendirme ve Analiz Sistemi\'ne hoş geldiniz',
            metin: 'Öğretim elemanı sınıf listesini ve optik okuyucu dosyasını yükler; sistem puanlar, her soruyu dersin ' +
                'öğrenme çıktılarıyla ilişkilendirir, öğrencilerin hangi çıktıda yetersiz kaldığını gösterir ve OBİS\'e ' +
                'yüklenecek notları hazırlar.<br><br>Bu tur bir dersin <strong>dönem başından dönem sonuna</strong> izlediği ' +
                'yolu, ardından diğer rollerin ekranlarını gösterir. Ekranlardaki bütün veriler örnektir.' +
                '<span class="tur-ipucu">← → tuşlarıyla ilerleyebilir, Esc ile turu kapatabilirsiniz.</span>'
        },
        {
            bolum: 0, ekran: 'pano', hedef: '#t-ders-karti', baslik: 'Derslerim',
            metin: 'Öğretim elemanı girişte yalnızca kendi derslerini görür. Her kartta vize, final ve bütünlemenin girilip ' +
                'girilmediği ve öğrenci sayısı yer alır. Üstteki seçiciden geçmiş dönemler açılır.'
        },
        {
            bolum: 0, ekran: 'ders', hedef: '#t-sinavlar', baslik: 'Ders sayfası: sınavlar',
            metin: 'Vize, final ve bütünleme ayrı ayrı girilir. Her sınav <strong>çoktan seçmeli</strong> (optik okuyucu) ya da ' +
                '<strong>açık uçlu</strong> (soru bazında puan) olarak başlatılır; yarım kalan giriş kaldığı yerden devam eder.'
        },
        {
            bolum: 0, ekran: 'ders', hedef: '#t-bilesenler', baslik: 'Not bileşenleri ve bonus',
            metin: 'Proje, ödev ve kısa sınav dekanlığın %40 / %60 dağılımını bozmaz: her biri <strong>ara sınav ya da yarıyıl ' +
                'sonu grubunun içinde</strong> ağırlıklandırılır. Örnekte ara sınav grubu vize %70 + proje %20 + kısa sınav %10; ' +
                'önce grup puanı bulunur, sonra başarı notuna %40 yansır. Grup içi toplam %100 değilse kaydedilmez. Bonus en son ' +
                'ayrı ek puan olarak eklenir, dekanlığın sınırını ve 100\'ü aşamaz.'
        },
        {
            bolum: 0, ekran: 'ders', hedef: '#t-ciktilar', baslik: 'Öğrenme çıktıları',
            metin: 'Bütün analizler dersin öğrenme çıktılarına göre yapılır. Çıktılar <strong>Bologna\'dan getirilir</strong>, ' +
                'geçen dönemden tek tıkla kopyalanır ya da satır satır yapıştırılır. Sırası oklarla değiştirilir; sınavda ' +
                'kullanılmış bir çıktı silinmez, <strong>kullanımdan kaldırılır</strong> ve eski analizler bozulmaz.'
        },
        {
            bolum: 0, ekran: 'bologna', hedef: '#t-bologna-ciktilar', baslik: 'Bologna\'dan otomatik aktarım',
            metin: '"Bologna\'dan getir" düğmesi dersin Selçuk Bologna sayfasını okur: AKTS, koordinatör, değerlendirme ' +
                'sistemi ve öğrenim çıktıları. Hoca önizlemeyi görüp onaylayınca çıktılar derse eklenir.' +
                '<span class="tur-ipucu">Derste zaten olan çıktılar tekrar eklenmez, hocanın düzenledikleri değişmez.</span>'
        },
        {
            bolum: 0, ekran: 'ders', hedef: '#t-sinif-listesi', baslik: 'Sınıf listesi',
            metin: 'OBİS\'ten indirilen Excel listesi normal ve ikinci öğretim için ayrı yüklenir; sütun sırası önemli değildir. ' +
                'Liste yeniden yüklenince yeni öğrenciler eklenir, notu girilmiş öğrenci asla silinmez.'
        },
        {
            bolum: 0, ekran: 'ders', hedef: '#t-ders-ekibi', baslik: 'Yardımcı öğretim elemanı',
            metin: 'Dersin sorumlusu, sınav girişinde yardım edecek bir öğretim elemanına yetki verir. Yardımcı aynı işlemleri ' +
                'yapar ama başka yardımcı atayamaz; yetki yeni döneme taşınmaz.'
        },
        {
            bolum: 1, ekran: 'optik', hedef: '.adim-gostergesi', baslik: 'Çoktan seçmeli sınav: 5 adım',
            metin: 'Sınav girişi bir sihirbazdır. Her adım kaydedilir; önceki bir adıma dönüp düzeltince sonraki adımlar ' +
                'kendiliğinden yeniden hesaplanır.'
        },
        {
            bolum: 1, ekran: 'optik', hedef: '#t-optik-yukle', baslik: '1 · Optik dosyası',
            metin: 'Optik okuyucunun ürettiği .txt dosyası yüklenir. Satır düzeni koda gömülü değildir; dekanlığın yürürlüğe koyduğu ' +
                '<strong>optik form formatına</strong> göre okunur. Format değişirse program değişmez.'
        },
        {
            bolum: 1, ekran: 'optik', hedef: '#t-optik-sonuc', baslik: 'Okuma sonucu',
            metin: 'Kaç öğrenci ve kaç cevap anahtarı satırı okunduğu gösterilir. Okuyucunun okuyamadığı haneler uyarı olarak ' +
                'çıkar; bu öğrenciler bir sonraki adımlarda doğru kişiyle eşleştirilir.'
        },
        {
            bolum: 1, ekran: 'anahtar', hedef: '#t-kitapcik-yukle', baslik: '2 · Soru kitapçıkları',
            metin: 'Her kitapçığın soruları PDF, Word ya da taranmış görsel (JPG/PNG) olarak yüklenir. Kitapçıklar raporla ' +
                'birlikte saklanır; bölüm başkanı da açabilir. Yüklendiyse yapay zekâ cevap anahtarını, soru metinlerini ve ' +
                'kitapçıklar arası eşlemeyi <strong>önerir</strong>; öneri kaydedilmez.'
        },
        {
            bolum: 1, ekran: 'anahtar', hedef: '#t-kitapcik-A', baslik: 'Cevap anahtarı',
            metin: 'Anahtar üç yolla oluşur: optik dosyadaki anahtar satırından <strong>otomatik</strong>, yazarak ya da şıklara ' +
                'tıklayarak <strong>elle</strong>, ya da kitapçıktan <strong>yapay zekâ önerisiyle</strong>. Hangi yolla gelirse ' +
                'gelsin önce bu formda gösterilir. İptal edilen soruda herkes tam puan alır.'
        },
        {
            bolum: 1, ekran: 'anahtar', hedef: '#t-b-esleme', baslik: 'B kitapçığı eşlemesi',
            metin: 'Analiz tek soru numaralandırmasıyla (A) yapılır; bu yüzden her A sorusunun B\'de kaçıncı soru olduğu girilir. ' +
                'Sistem bunu tahmin etmez: karşılıklar tablodan seçilir (listede yalnızca doğru şıkkı aynı sorular çıkar), sınav programının eşleme tablosu Excel\'den yapıştırılır ' +
                'ya da "Aynı sıra" / "Ters sıra" seçilir. Şıkların sırası da karıştırıldıysa her soru için şık sırası yazılır; ' +
                'kitapçıklar yüklendiyse soru ve şık eşlemesini yapay zekâ önerir, son kararı hoca verir. Aynı soru analizde bir kez sayılır.'
        },
        {
            bolum: 1, ekran: 'anahtar', hedef: '#t-anahtar-onay', baslik: 'Anahtarın onayı',
            metin: '"Kontrol ettim, onaylıyorum" işaretlenmeden anahtar kaydedilmez ve değerlendirme başlamaz; sunucu da ' +
                'onaysız anahtarı reddeder. Anahtarda bir şey değişirse onay kalkar. Anahtarın kaynağı (optik / elle / yapay zekâ), ' +
                'onaylayan ve zaman saklanır ve raporda yazılır.'
        },
        {
            bolum: 1, ekran: 'eslestirme', hedef: '#t-eslestirme-sayac', baslik: '3 · Öğrenci eşleştirme',
            metin: 'Optikteki numaralar sınıf listesiyle eşleştirilir. Birebir eşleşenler otomatik geçer; optikte olmayan ' +
                'öğrenci "sınava girmedi" sayılır.'
        },
        {
            bolum: 1, ekran: 'eslestirme', hedef: '#t-eslestirme-kontrol', baslik: 'Hatalı kodlanmış numaralar',
            metin: 'Numarasını yanlış kodlayan ya da okuyucunun okuyamadığı öğrenci için en yakın numara ve ad benzerliğiyle ' +
                '<strong>öneri</strong> yapılır. Öneri, hoca onaylamadan birleştirilmez.'
        },
        {
            bolum: 1, ekran: 'puanlar', hedef: '#t-puanlar', baslik: '4 · Puanlar',
            metin: 'Her öğrencinin doğru, yanlış, boş sayısı ve puanı; her kitapçık kendi anahtarıyla puanlanır. İtiraz ' +
                'olursa puan "Düzeltilmiş puan" sütunundan değiştirilir.'
        },
        {
            bolum: 1, ekran: 'puanlar', hedef: '#t-gerekce', baslik: 'Gerekçeli not değişikliği',
            metin: 'Elle yapılan her düzeltme bir <strong>gerekçe</strong> ister. Eski ve yeni puan, değiştiren kişi ve tarih ' +
                'kayıt altına alınır.'
        },
        {
            bolum: 1, ekran: 'ciktilar', hedef: '#t-matris', baslik: '5 · Soru – öğrenme çıktısı eşleşmesi',
            metin: 'Her soru bir ya da birkaç öğrenme çıktısıyla eşleştirilir; "ÖÇ3: 11-18" gibi hızlı giriş de yapılabilir. ' +
                'Bu adımla sınav tamamlanır.'
        },
        {
            bolum: 1, ekran: 'acikuclu', hedef: '#t-excel', baslik: 'Açık uçlu sınav',
            metin: 'Sorular adımında soru kitapçığı yüklenir ve soruların puan değerleri belirlenir (yönergeye göre en az 5 soru, ' +
                'soru başına en fazla 30 puan). Öğrencilerin soru bazında puanları Excel şablonuyla yüklenir ya da ekrandan ' +
                'girilir. Analizler çoktan seçmeli sınavdakiyle aynıdır.'
        },
        {
            bolum: 2, ekran: 'sonuclar', hedef: '#t-sonuclar', baslik: 'Sınav sonuçları',
            metin: 'Öğrencilerin puanları. <strong>OBİS not dosyası</strong> OBİS\'e doğrudan yüklenecek düzende ' +
                '(OGRENCINO, ADSOYAD, SINAVNOTU) iner; sınava girmeyenin hücresi boş kalır.'
        },
        {
            bolum: 2, ekran: 'sonuclar', hedef: '#t-not-degisiklikleri', baslik: 'Not değişiklikleri',
            metin: 'Kim, ne zaman, hangi öğrencinin notunu neden değiştirdi: denetim için saklanır ve sonuç sayfasında görünür.'
        },
        {
            bolum: 2, ekran: 'analiz', hedef: '#t-istatistik', baslik: 'Sınav analizi',
            metin: 'Katılım, ortalama, medyan, standart sapma ve puan aralığı. Analiz için ayrı bir işlem gerekmez; ' +
                'puanlar girildiği anda hazırdır.'
        },
        {
            bolum: 2, ekran: 'analiz', hedef: '#t-bulgular', baslik: 'Öne çıkanlar',
            metin: 'Sistem sonucu cümleyle özetler: yetersiz kalan öğrenme çıktıları, çok zor ya da ayırt etmeyen sorular ve ' +
                'öğrencileri yanıltan çeldiriciler.'
        },
        {
            bolum: 2, ekran: 'analiz', hedef: '#t-rapor', baslik: 'Sınav raporu ve gönderim',
            metin: 'Hoca sınavın <strong>genel değerlendirmesini</strong> yazar: yapay zekâ taslak önerebilir, hoca düzenler ya da ' +
                'tamamen kendisi yazar. Rapora alınacak <strong>yüksek / orta / düşük</strong> örnek kâğıt sayısını seçer; rapor ' +
                'PDF, örnek kâğıtlar Excel olarak iner. Hazır olunca <strong>Bölüm Başkanlığına Gönder</strong>ir; o ana kadar ' +
                'rapor taslaktır ve başkan göremez.<span class="tur-ipucu">Gönderilen raporun sınavı değiştirilemez; düzeltme ' +
                'için önce rapor geri çekilir.</span>'
        },
        {
            bolum: 2, ekran: 'analiz', hedef: '#t-oc-basarisi', baslik: 'Öğrenme çıktısı başarısı',
            metin: 'Her çıktının başarı yüzdesi; eşiğin altında kalan çıktı <strong>yetersiz</strong> sayılır. Yönergenin ' +
                'istediği "öğrenciler hangi çıktıda başarısız" sorusunun cevabı budur.'
        },
        {
            bolum: 2, ekran: 'analiz', hedef: '#t-soru-analizi', baslik: 'Soru analizi',
            metin: 'Her sorunun güçlüğü (p), ayırt ediciliği (D: üst %27 − alt %27) ve şık dağılımı. Gözden geçirilmesi ' +
                'gereken sorular uyarı işaretiyle gösterilir.'
        },
        {
            bolum: 3, ekran: 'donemsonu', hedef: '#t-hesaplama', baslik: 'Dönem sonu notları',
            metin: 'Başarı notu vize ve final (ya da bütünleme) notlarından hesaplanır. Bütünlemeye giren öğrencide bütünleme ' +
                'notu finalin yerine geçer; harf notları yönergedeki tabloya göre verilir.'
        },
        {
            bolum: 3, ekran: 'donemsonu', hedef: '#t-donem-tablosu', baslik: 'Öğrenci notları',
            metin: 'Her öğrencinin vize, final, bütünleme, başarı notu ve harf notu tek tabloda. Harf notu dağılımı ' +
                'grafikle de gösterilir.'
        },
        {
            bolum: 3, ekran: 'donemsonu', hedef: '#t-obis-aktar', baslik: 'OBİS\'e aktarım',
            metin: 'Notlar OBİS\'e yüklenecek Excel dosyası olarak iner ve o anki hâli saklanır. Aktarımdan sonra bir not ' +
                'değişirse sistem uyarır.'
        },
        {
            bolum: 3, ekran: 'donemsonu', hedef: '#t-kesinlestir', baslik: 'Dönemi kesinleştirme',
            metin: 'Dönem bitince ders <strong>kesinleştirilir</strong>: öğrenme çıktıları, eşleştirmeler, sınavlar ve puanlar ' +
                'kilitlenir; verilen raporlar sonradan değişmez. Düzeltme gerekirse kilidi bölüm başkanı gerekçe yazarak açar. ' +
                'Geçmiş dönemlerin dersleri zaten kendiliğinden salt okunurdur.'
        },
        {
            bolum: 4, ekran: 'onay', hedef: '#t-bologna-ders', baslik: 'Bölüm başkanlığı: dersler Bologna\'dan',
            metin: 'Bölüm başkanı bölümünün derslerini <strong>Bologna ders planından</strong> aktarır: kod, ad, yarıyıl, tür, AKTS ' +
                've öğrenme çıktıları gelir. Bologna\'da değişen dersler işaretlenir. Dersi dönemde açar ve öğretim elemanını atar; ' +
                'yalnızca kendi bölümünü yönetebilir. Öğretim elemanı hesapları da Bologna\'daki koordinatörlerden <strong>toplu</strong> açılabilir.' +
                '<span class="tur-ipucu">Yeni hesaba geçici şifre verilir (30 gün geçerli); kullanıcı ilk girişte kendi şifresini belirlemek zorundadır.</span>'
        },
        {
            bolum: 4, ekran: 'onay', hedef: '#t-gelen-raporlar', baslik: 'Bölüm başkanlığı: gelen raporlar',
            metin: 'Rapor durumları: <strong>Taslak → Gönderildi → İncelendi</strong> ya da <strong>Revizyon istendi</strong>. ' +
                'Taslak rapor bölüm başkanınca görülmez. Bölüm başkanı raporu inceler ya da notuyla revizyon ister; not hocanın ' +
                'ekranına düşer, hoca düzeltip yeniden gönderir.'
        },
        {
            bolum: 4, ekran: 'optikform', hedef: '#t-dekanlik', baslik: 'Dekanlık',
            metin: 'Dekanlık dönemleri açar, kapatır ve arşivler; bölüm başkanlarını atar; harf notu aralıklarını, grup ' +
                'katkılarını, ÖÇ eşiğini, bonus sınırını ve <strong>optik form ana şablonunu</strong> belirler. Bu kurallar ' +
                'fakültedeki bütün bölümlere uygulanır.'
        },
        {
            bolum: 4, ekran: 'kayitlar', hedef: '#t-islem-kayitlari', baslik: 'İşlem kayıtları',
            metin: 'Önemli her işlem kim, ne zaman, hangi derste, önceki ve yeni değeriyle kaydedilir; giriş denemeleri de. ' +
                'Yardımcı öğretim elemanının işlemleri kendi adıyla görünür. Dekanlık fakültenin, bölüm başkanı bölümünün, ' +
                'öğretim elemanı kendisinin ve yardımcısının kayıtlarını görür; süzülür ve Excel olarak indirilir.'
        },
        {
            bolum: 4, ekran: 'yonetim', hedef: '#t-yapay-zeka', baslik: 'Bilgi İşlem',
            metin: 'Bilgi işlem yöneticisi dekanlık hesaplarını açar, yönetici şifrelerini sıfırlar ve yapay zekâ servisinin ' +
                'anahtarını girer. Anahtar şifreli saklanır, kaynak kodda bulunmaz. Akademik verilere (ders, not, rapor) erişimi yoktur.'
        },
        {
            bolum: 4, ekran: 'pano', baslik: 'Tur bitti',
            metin: 'Sınav Değerlendirme ve Analiz Sistemi; optik okumadan dönem sonu notuna kadar sınav sürecini tek yerde toplar, her sınavı ' +
                'öğrenme çıktılarıyla ölçer ve yapılan her değişikliği kayıt altında tutar.<br><br>Üstteki bölümlerden ' +
                'istediğiniz kısma dönebilir ya da giriş ekranından sisteme girebilirsiniz.'
        }
    ];

    const girisAdresi = document.querySelector('.tanitim-seridi a[href]')?.getAttribute('href') ?? '/';
    let simdiki = -1, karanlik, perde, isik, kart, hedef, boyGozcusu;

    // ---------- Bölüm düğmeleri ----------
    const bolumKutusu = document.querySelector('[data-bolumler]');
    BOLUMLER.forEach((ad, i) => {
        const b = Object.assign(document.createElement('button'), { type: 'button', className: 'btn btn-sm btn-outline-light', textContent: `${i + 1} · ${ad}` });
        b.addEventListener('click', () => goster(ADIMLAR.findIndex(a => a.bolum === i)));
        bolumKutusu.append(b);
    });
    document.querySelector('[data-tur-baslat]').addEventListener('click', () => goster(0));

    // ---------- Ekran ve örnek kullanıcı ----------
    function ekraniAc(ad) {
        let degisti = false;
        document.querySelectorAll('[data-ekran]').forEach(e => {
            const acik = e.dataset.ekran === ad;
            if (acik && e.hidden) degisti = true;
            e.hidden = !acik;
            if (acik) kullaniciyiGoster(KULLANICILAR[e.dataset.kullanici]);
        });
        if (degisti) scrollTo({ top: 0, behavior: 'instant' });
    }

    function kullaniciyiGoster(k) {
        document.querySelector('[data-sahte-kullanici]').textContent = k.ad;
        document.querySelector('[data-sahte-bas-harf]').textContent = k.bas;
        document.querySelector('[data-sahte-menu]').replaceChildren(...k.menu.map(m =>
            Object.assign(document.createElement('a'), { textContent: m, className: m === k.aktif ? 'active' : '' })));
    }

    // ---------- Tur ----------
    function goster(i) {
        if (i < 0 || i >= ADIMLAR.length) return;
        simdiki = i;
        const adim = ADIMLAR[i];
        ekraniAc(adim.ekran);
        bolumKutusu.querySelectorAll('button').forEach((b, j) => b.classList.toggle('active', j === adim.bolum));
        ogeler();
        hedef = adim.hedef ? document.querySelector(adim.hedef) : null;
        ciz(adim);
    }

    function ogeler() {
        if (kart) return;
        karanlik = Object.assign(document.createElement('div'), { className: 'tur-karanlik' });
        perde = Object.assign(document.createElement('div'), { className: 'tur-perde' });
        isik = Object.assign(document.createElement('div'), { className: 'tur-isik' });
        kart = Object.assign(document.createElement('div'), { className: 'tur-kart' });
        kart.setAttribute('role', 'dialog');
        kart.setAttribute('aria-live', 'polite');
        document.body.append(karanlik, isik, perde, kart);
        boyGozcusu = new ResizeObserver(() => konumla());
        boyGozcusu.observe(document.body);
        addEventListener('resize', konumla);
        addEventListener('scroll', konumla, { passive: true });
    }

    function kapat() {
        [karanlik, perde, isik, kart].forEach(e => e?.remove());
        boyGozcusu?.disconnect();
        karanlik = perde = isik = kart = hedef = boyGozcusu = null;
        removeEventListener('resize', konumla);
        removeEventListener('scroll', konumla);
        simdiki = -1;
    }

    addEventListener('keydown', e => {
        if (simdiki < 0) return;
        if (e.key === 'Escape') kapat();
        else if (e.key === 'ArrowRight') { e.preventDefault(); goster(simdiki + 1); }
        else if (e.key === 'ArrowLeft') { e.preventDefault(); goster(simdiki - 1); }
    });

    function ciz(adim) {
        const son = simdiki === ADIMLAR.length - 1;
        kart.innerHTML = `
            <div class="tur-ust"><span>${BOLUMLER[adim.bolum]} · ${simdiki + 1} / ${ADIMLAR.length}</span>
                <button type="button" class="btn-close" aria-label="Turu kapat" data-tur-kapat></button></div>
            <div class="tur-ilerleme"><span style="width:${(100 * (simdiki + 1) / ADIMLAR.length).toFixed(1)}%"></span></div>
            <h3 class="tur-baslik"></h3>
            <div class="tur-metin">${adim.metin}</div>
            <div class="tur-dugmeler">
                ${son
                    ? `<button type="button" class="btn btn-sm btn-link text-body-secondary me-auto" data-tur-bastan>Baştan başlat</button>
                       <a class="btn btn-sm btn-primary" href="${girisAdresi}">Giriş ekranına dön</a>`
                    : `<button type="button" class="btn btn-sm btn-link text-body-secondary me-auto" data-tur-kapat>Turu kapat</button>
                       <button type="button" class="btn btn-sm btn-outline-secondary" data-tur-geri ${simdiki === 0 ? 'disabled' : ''}>Geri</button>
                       <button type="button" class="btn btn-sm btn-primary" data-tur-ileri>İleri</button>`}
            </div>`;
        kart.querySelector('.tur-baslik').textContent = adim.baslik;
        kart.querySelectorAll('[data-tur-kapat]').forEach(b => b.addEventListener('click', kapat));
        kart.querySelector('[data-tur-geri]')?.addEventListener('click', () => goster(simdiki - 1));
        kart.querySelector('[data-tur-ileri]')?.addEventListener('click', () => goster(simdiki + 1));
        kart.querySelector('[data-tur-bastan]')?.addEventListener('click', () => goster(0));

        isik.hidden = !hedef;
        karanlik.style.clipPath = '';
        if (hedef) {
            // Bölüm ve kart ekrana birlikte sığıyorsa ikisini birlikte ortala (kart bölümün altına düşer);
            // sığmıyorsa bölümün başını göster.
            const r = hedef.getBoundingClientRect(), toplam = r.height + kart.offsetHeight + 36;
            const istenen = toplam <= innerHeight ? (innerHeight - toplam) / 2 + 8 : 80;
            scrollBy({ top: r.top - istenen, behavior: 'instant' });
        }
        requestAnimationFrame(konumla);
        (kart.querySelector('[data-tur-ileri]') ?? kart.querySelector('a'))?.focus({ preventScroll: true });
    }

    function konumla() {
        if (!kart) return;
        const bosluk = 12, kw = kart.offsetWidth, kh = kart.offsetHeight;
        if (!hedef) {
            Object.assign(kart.style, { left: `${(innerWidth - kw) / 2}px`, top: `${Math.max(bosluk, (innerHeight - kh) / 2)}px` });
            return;
        }

        const r = hedef.getBoundingClientRect(), pay = 8;
        const x = r.left - pay, w = r.width + 2 * pay;
        const y = Math.max(r.top - pay, 4), h = Math.max(Math.min(r.bottom + pay, innerHeight - 4) - y, 0);
        Object.assign(isik.style, { left: `${x}px`, top: `${y}px`, width: `${w}px`, height: `${h}px` });
        karanlik.style.clipPath = `path(evenodd, "M0 0H${innerWidth}V${innerHeight}H0Z M${x} ${y}H${x + w}V${y + h}H${x}Z")`;

        const yatay = Math.min(Math.max(r.left, bosluk), innerWidth - kw - bosluk);
        const dikey = Math.min(Math.max(r.top, bosluk), innerHeight - kh - bosluk);
        let left, top;
        if (r.bottom + pay + bosluk + kh <= innerHeight) [left, top] = [yatay, r.bottom + pay + bosluk];           // altında
        else if (r.top - pay - bosluk - kh >= 0) [left, top] = [yatay, r.top - pay - bosluk - kh];                // üstünde
        else if (r.right + pay + bosluk + kw <= innerWidth) [left, top] = [r.right + pay + bosluk, dikey];         // sağında
        else if (r.left - pay - bosluk - kw >= 0) [left, top] = [r.left - pay - bosluk - kw, dikey];              // solunda
        else [left, top] = [innerWidth - kw - bosluk, innerHeight - kh - bosluk];                                  // sığmıyor: sağ alt köşe
        Object.assign(kart.style, { left: `${left}px`, top: `${top}px` });
    }

    // Sayfa açılınca tur kendiliğinden başlar.
    if (document.readyState === 'complete') goster(0); else addEventListener('load', () => goster(0), { once: true });
})();
