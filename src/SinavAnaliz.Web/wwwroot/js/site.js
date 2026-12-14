// Sınav Değerlendirme ve Analiz Sistemi ortak betikleri

// <input data-liste-filtre="#id"> : yazılan metne göre listedeki <li>'leri veya tablodaki satırları süzer.
document.querySelectorAll('[data-liste-filtre]').forEach(kutu => {
    const hedef = document.querySelector(kutu.dataset.listeFiltre);
    if (!hedef) return;
    const ogeler = () => hedef.querySelectorAll(hedef.tagName === 'TABLE' ? 'tbody tr' : 'li');
    kutu.addEventListener('input', () => {
        const aranan = kutu.value.toLocaleLowerCase('tr-TR').trim();
        ogeler().forEach(o => {
            o.hidden = aranan !== '' && !o.textContent.toLocaleLowerCase('tr-TR').includes(aranan);
        });
    });
});

// Form hizası: aynı görsel satırdaki sütunların ilk etiketleri eşit yükseklikte olsun; etiketlerden biri iki satıra
// kayınca yandaki kutu yukarıda kalmasın. Altındaki açıklama/hata satırları hizayı etkilemez.
(() => {
    const esitle = () => {
        document.querySelectorAll('.row').forEach(satir => {
            const etiketler = [...satir.children]
                .map(s => s.firstElementChild)
                .filter(e => e && e.classList.contains('form-label'));
            if (etiketler.length < 2) return;
            etiketler.forEach(e => e.style.minHeight = '');
            const gruplar = new Map();
            etiketler.forEach(e => {
                const ust = Math.round(e.parentElement.getBoundingClientRect().top);   // sütunun üstü: etiketin satır içi kayması etkilemez
                (gruplar.get(ust) ?? gruplar.set(ust, []).get(ust)).push(e);
            });
            gruplar.forEach(g => {
                if (g.length < 2) return;
                const en = Math.max(...g.map(e => e.offsetHeight));
                g.forEach(e => { if (e.offsetHeight < en) e.style.minHeight = en + 'px'; });
            });
        });
    };
    addEventListener('DOMContentLoaded', esitle);
    let bekle;
    addEventListener('resize', () => { clearTimeout(bekle); bekle = setTimeout(esitle, 100); });
})();
