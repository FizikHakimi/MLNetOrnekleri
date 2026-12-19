const alanlar = [
    { ad: "haftalikCalismaSaati", etiket: "Haftalık çalışma", birim: "saat", min: 0, max: 30, adim: 0.5, deger: 8 },
    { ad: "devamsizlikYuzdesi", etiket: "Devamsızlık", birim: "%", min: 0, max: 40, adim: 1, deger: 8 },
    { ad: "vizeNotu", etiket: "Vize notu", birim: "", min: 0, max: 100, adim: 1, deger: 50 },
    { ad: "odevOrtalamasi", etiket: "Ödev ortalaması", birim: "", min: 0, max: 100, adim: 1, deger: 55 },
    { ad: "uykuSaati", etiket: "Günlük uyku", birim: "saat", min: 4, max: 10, adim: 0.5, deger: 7 },
    { ad: "gunlukSosyalMedya", etiket: "Günlük sosyal medya", birim: "saat", min: 0, max: 10, adim: 0.5, deger: 3 }
];

const ornekler = {
    caliskan: { haftalikCalismaSaati: 18, devamsizlikYuzdesi: 2, vizeNotu: 78, odevOrtalamasi: 90, uykuSaati: 7.5, gunlukSosyalMedya: 1.5 },
    ortalama: { haftalikCalismaSaati: 8, devamsizlikYuzdesi: 8, vizeNotu: 50, odevOrtalamasi: 55, uykuSaati: 7, gunlukSosyalMedya: 3 },
    riskli: { haftalikCalismaSaati: 2, devamsizlikYuzdesi: 25, vizeNotu: 30, odevOrtalamasi: 35, uykuSaati: 5, gunlukSosyalMedya: 6 }
};

const sayi = (deger, basamak = 1) => deger.toLocaleString("tr-TR", { minimumFractionDigits: basamak, maximumFractionDigits: basamak });

function alanlariOlustur() {
    const kap = document.getElementById("alanlar");
    for (const alan of alanlar) {
        const satir = document.createElement("div");
        satir.className = "alan";
        satir.innerHTML = `
            <div class="alan-ust">
                <label for="${alan.ad}">${alan.etiket}</label>
                <output id="${alan.ad}Deger" for="${alan.ad}"></output>
            </div>
            <input type="range" id="${alan.ad}" min="${alan.min}" max="${alan.max}" step="${alan.adim}" value="${alan.deger}">
            <div class="alan-sinir"><span>${alan.min}</span><span>${alan.max}</span></div>`;
        kap.appendChild(satir);
        satir.querySelector("input").addEventListener("input", () => {
            degeriGoster(alan);
            tahminiZamanla();
        });
        degeriGoster(alan);
    }
}

function degeriGoster(alan) {
    const deger = Number(document.getElementById(alan.ad).value);
    const metin = alan.adim < 1 ? sayi(deger) : deger;
    document.getElementById(alan.ad + "Deger").textContent = alan.birim === "%" ? "%" + metin : `${metin} ${alan.birim}`.trim();
}

function ogrenciBilgisi() {
    const ogrenci = {};
    for (const alan of alanlar) ogrenci[alan.ad] = Number(document.getElementById(alan.ad).value);
    return ogrenci;
}

async function tahminAl(ogrenci) {
    const cevap = await fetch("/api/tahmin", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(ogrenci)
    });
    return cevap.json();
}

let zamanlayici;
function tahminiZamanla() {
    clearTimeout(zamanlayici);
    zamanlayici = setTimeout(tahminEt, 150);
}

let oncekiDurum = null;
async function tahminEt() {
    const ogrenci = ogrenciBilgisi();
    const sonuc = await tahminAl(ogrenci);

    document.getElementById("finalNotu").textContent = Math.round(sonuc.finalNotu);
    document.getElementById("ortalama").textContent = sayi(sonuc.ortalama);
    document.getElementById("harfNotu").textContent = sonuc.harfNotu;

    const damga = document.getElementById("damga");
    damga.hidden = false;
    damga.textContent = sonuc.gecti ? "GEÇTİ" : "KALDI";
    damga.className = "damga " + (sonuc.gecti ? "gecti" : "kaldi");

    if (oncekiDurum !== sonuc.gecti) daireyiCiz();
    oncekiDurum = sonuc.gecti;

    await onerileriGoster(ogrenci, sonuc.finalNotu);
}

function daireyiCiz() {
    const daire = document.getElementById("daire");
    daire.classList.remove("ciz");
    void daire.getBoundingClientRect();
    daire.classList.add("ciz");
}

async function onerileriGoster(ogrenci, mevcutFinal) {
    const denemeler = [];
    if (ogrenci.haftalikCalismaSaati <= 25)
        denemeler.push({ metin: "Haftada 5 saat daha çalışırsan", degisiklik: { haftalikCalismaSaati: ogrenci.haftalikCalismaSaati + 5 } });
    if (ogrenci.devamsizlikYuzdesi > 0)
        denemeler.push({ metin: "Derslere hiç devamsızlık yapmazsan", degisiklik: { devamsizlikYuzdesi: 0 } });
    if (Math.abs(ogrenci.uykuSaati - 7.5) >= 1)
        denemeler.push({ metin: "Günde 7,5 saat uyursan", degisiklik: { uykuSaati: 7.5 } });
    if (ogrenci.gunlukSosyalMedya >= 2)
        denemeler.push({ metin: "Sosyal medyayı günde 2 saat azaltırsan", degisiklik: { gunlukSosyalMedya: ogrenci.gunlukSosyalMedya - 2 } });
    if (ogrenci.odevOrtalamasi <= 80)
        denemeler.push({ metin: "Ödev ortalamanı 20 puan artırırsan", degisiklik: { odevOrtalamasi: ogrenci.odevOrtalamasi + 20 } });

    const sonuclar = await Promise.all(denemeler.map(async d => {
        const yeni = await tahminAl({ ...ogrenci, ...d.degisiklik });
        return { metin: d.metin, final: yeni.finalNotu, artis: yeni.finalNotu - mevcutFinal };
    }));

    const liste = document.getElementById("oneriler");
    liste.innerHTML = "";
    const faydali = sonuclar.filter(s => s.artis >= 1).sort((a, b) => b.artis - a.artis);

    if (faydali.length === 0) {
        liste.innerHTML = `<li class="bos">Bu değerlerle notu belirgin şekilde artıracak bir değişiklik bulunamadı.</li>`;
        return;
    }

    for (const s of faydali) {
        const satir = document.createElement("li");
        satir.innerHTML = `<span>${s.metin}</span><span class="artis">final ${Math.round(s.final)} (+${sayi(s.artis)})</span>`;
        liste.appendChild(satir);
    }
}

function ornekYukle(ad) {
    const ornek = ornekler[ad];
    for (const alan of alanlar) {
        document.getElementById(alan.ad).value = ornek[alan.ad];
        degeriGoster(alan);
    }
    oncekiDurum = null;
    tahminEt();
}

async function modelBilgisiniGoster() {
    const bilgi = await (await fetch("/api/model")).json();
    const secilen = bilgi.algoritmalar.find(a => a.secildi);

    document.getElementById("modelOzet").textContent =
        `Model: ${bilgi.algoritma}, R² ${sayi(secilen.r2, 2)}, ${bilgi.egitimSayisi} öğrenciyle eğitildi`;

    const toplam = bilgi.faktorler.reduce((t, f) => t + f.etki, 0);
    const enBuyuk = Math.max(...bilgi.faktorler.map(f => f.etki));
    document.getElementById("etkiler").innerHTML = bilgi.faktorler.map(f => `
        <li>
            <span>${f.faktor}</span>
            <span class="cubuk"><span style="width:${(f.etki / enBuyuk) * 100}%"></span></span>
            <span class="yuzde">%${Math.round((f.etki / toplam) * 100)}</span>
        </li>`).join("");

    document.getElementById("algoritmalar").innerHTML = bilgi.algoritmalar.map(a => `
        <tr class="${a.secildi ? "secili" : ""}">
            <td>${a.ad}${a.secildi ? '<span class="rozet">seçildi</span>' : ""}</td>
            <td>${sayi(a.r2, 3)}</td>
            <td>±${sayi(a.ortalamaHata)} puan</td>
        </tr>`).join("");

    document.getElementById("isabetAciklama").textContent =
        `Model eğitimde hiç görmediği ${bilgi.testSayisi} öğrencinin final notunu tahmin etti. Her nokta bir öğrenci. Noktalar kesikli çizgiye ne kadar yakınsa tahmin o kadar doğrudur. Ortalama hata ±${sayi(secilen.ortalamaHata)} puan.`;

    grafikCiz(bilgi.testNoktalari);
}

function grafikCiz(noktalar) {
    const svg = document.getElementById("grafik");
    const sol = 64, sag = 1060, ust = 16, alt = 320;
    const x = v => sol + (v / 100) * (sag - sol);
    const y = v => alt - (v / 100) * (alt - ust);

    let icerik = "";
    for (let v = 0; v <= 100; v += 20) {
        icerik += `<line class="izgara" x1="${x(0)}" x2="${x(100)}" y1="${y(v)}" y2="${y(v)}"/>`;
        icerik += `<line class="izgara" x1="${x(v)}" x2="${x(v)}" y1="${y(0)}" y2="${y(100)}"/>`;
        icerik += `<text x="${sol - 10}" y="${y(v) + 4}" text-anchor="end">${v}</text>`;
        icerik += `<text x="${x(v)}" y="${alt + 20}" text-anchor="middle">${v}</text>`;
    }
    icerik += `<line class="eksen" x1="${sol}" x2="${sag}" y1="${alt}" y2="${alt}"/>`;
    icerik += `<line class="eksen" x1="${sol}" x2="${sol}" y1="${ust}" y2="${alt}"/>`;
    icerik += `<line class="ideal" x1="${x(0)}" y1="${y(0)}" x2="${x(100)}" y2="${y(100)}"/>`;
    for (const n of noktalar)
        icerik += `<circle cx="${x(n.gercek)}" cy="${y(Math.max(0, Math.min(100, n.tahmin)))}" r="4"/>`;
    icerik += `<text x="${(sol + sag) / 2}" y="${alt + 42}" text-anchor="middle">Gerçek final notu</text>`;
    icerik += `<text x="16" y="${(ust + alt) / 2}" text-anchor="middle" transform="rotate(-90 16 ${(ust + alt) / 2})">Tahmin edilen final notu</text>`;
    svg.innerHTML = icerik;
}

document.querySelectorAll("[data-ornek]").forEach(b => b.addEventListener("click", () => ornekYukle(b.dataset.ornek)));
alanlariOlustur();
modelBilgisiniGoster();
tahminEt();
