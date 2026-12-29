// Sayfanın saatini, zamanlayıcılarını ve kare döngüsünü ortak bir sanal saate bağlar.
// Hız 1x iken ve hiç değiştirilmemişken gerçek değerler aynen geçer.
(() => {
  if (window.__oyunHizlandirici) return;
  // Reklam çerçevelerine dokunma: reklam süresi hızlanırsa geçersiz gösterim sayılır.
  if (/(^|\.)(doubleclick\.net|googlesyndication\.com|googleadservices\.com|imasdk\.googleapis\.com)$/.test(location.hostname)) return;
  Object.defineProperty(window, '__oyunHizlandirici', { value: true });

  const GercekDate = Date;
  const gercekDateNow = Date.now.bind(Date);
  const perfNow = Performance.prototype.now;
  const gercekNow = () => perfNow.call(performance);
  const nTimeout = window.setTimeout.bind(window);
  const nClearTimeout = window.clearTimeout.bind(window);
  const nInterval = window.setInterval.bind(window);
  const nClearInterval = window.clearInterval.bind(window);
  const nRaf = window.requestAnimationFrame.bind(window);
  const ANAHTAR = '__oyunHizlandiriciKayma';

  // ---- Sanal saat ----
  let hiz = 1;
  let tabanGercek = 0;
  let tabanSanal = 0;
  let kullanildi = false;
  let tarihKaymasi = 0; // "ileri sar" ile eklenen süre (yalnızca Date'i etkiler)
  let araAn = null; // aynı karede birden çok adım çalışırken adımın anı
  let sonOkunan = 0;

  // Sayfa yenilenince kayıtlı oyun "gelecekte" kalmasın diye kayma sekme boyunca korunur.
  try {
    const eski = Number(sessionStorage.getItem(ANAHTAR));
    if (eski) { tarihKaymasi = eski; kullanildi = true; }
  } catch {}

  const sanal = (g = gercekNow()) => tabanSanal + (g - tabanGercek) * hiz;
  const simdi = () => {
    const deger = araAn === null ? sanal() : araAn;
    if (deger > sonOkunan) sonOkunan = deger;
    return sonOkunan;
  };
  const tarihSimdi = () => kullanildi
    ? Math.floor(gercekDateNow() + (simdi() - gercekNow()) + tarihKaymasi)
    : gercekDateNow();

  Performance.prototype.now = function now() {
    return this === performance ? simdi() : perfNow.call(this);
  };
  GercekDate.now = function now() { return tarihSimdi(); };
  window.Date = new Proxy(GercekDate, {
    construct: (hedef, arg, yeni) => Reflect.construct(hedef, arg.length ? arg : [tarihSimdi()], yeni),
    apply: () => new GercekDate(tarihSimdi()).toString(),
  });
  GercekDate.prototype.constructor = window.Date;

  // ---- Zamanlayıcılar ----
  const kayitlar = new Map();
  let siradakiId = 1e6;
  let calisanVade = null;

  // setTimeout'un 4 ms alt sınırına takılmadan "hemen" çalıştırmak için.
  const kanal = new MessageChannel();
  const hemen = [];
  kanal.port1.onmessage = () => {
    const [kayit, jeton] = hemen.shift();
    if (kayit.jeton === jeton) atesle(kayit);
  };

  function sok(kayit) {
    kayit.jeton++;
    if (kayit.yerliAralik) nClearInterval(kayit.tutamac);
    else if (kayit.tutamac) nClearTimeout(kayit.tutamac);
    kayit.tutamac = 0;
    kayit.yerliAralik = false;
  }

  function kur(kayit, taze) {
    sok(kayit);
    if (hiz === 1 && taze) {
      kayit.yerliAralik = kayit.tekrar;
      kayit.tutamac = (kayit.tekrar ? nInterval : nTimeout)(() => atesle(kayit), kayit.sure);
      return;
    }
    const kalan = (kayit.vade - sanal()) / hiz;
    if (kalan <= 0 && hiz > 1) {
      hemen.push([kayit, kayit.jeton]);
      kanal.port2.postMessage(0);
    } else {
      kayit.tutamac = nTimeout(() => atesle(kayit), Math.max(0, kalan));
    }
  }

  function calistir(kayit) {
    const onceki = calisanVade;
    calisanVade = kayit.vade;
    try { kayit.fn.apply(window, kayit.arg); }
    catch (hata) { reportError(hata); }
    finally { calisanVade = onceki; }
  }

  function atesle(kayit) {
    if (!kayitlar.has(kayit.id)) return;
    if (!kayit.tekrar) {
      kayitlar.delete(kayit.id);
      calistir(kayit);
      return;
    }
    if (kayit.yerliAralik) {
      kayit.vade = sanal() + kayit.sure;
      calistir(kayit);
      return;
    }
    // Hızlıyken ya da ileri sarıldıysa birikmiş turları tek seferde kapat (en çok 8 ms).
    const adim = Math.max(kayit.sure, 4);
    const son = gercekNow() + 8;
    do {
      calistir(kayit);
      kayit.vade += adim;
    } while (kayitlar.has(kayit.id) && (hiz > 1 || kayit.telafi) &&
             kayit.vade <= sanal() && gercekNow() < son);
    if (!kayitlar.has(kayit.id)) return;
    if (kayit.vade > sanal()) kayit.telafi = false;
    else if (!kayit.telafi) kayit.vade = sanal() + adim;
    kur(kayit, !kayit.telafi);
  }

  function ekle(fn, sure, arg, tekrar) {
    if (typeof fn !== 'function') {
      const kod = String(fn);
      fn = () => (0, eval)(kod);
    }
    sure = Math.max(0, sure | 0);
    let taban = sanal();
    if (hiz > 1 && calisanVade !== null) {
      // Zincirleme setTimeout döngüleri gecikmeyi biriktirmesin.
      sure = Math.max(sure, 4);
      taban = Math.max(calisanVade, taban - 100 * hiz);
    }
    const kayit = { id: siradakiId++, fn, arg, sure, tekrar, vade: taban + sure,
                    tutamac: 0, jeton: 0, yerliAralik: false, telafi: false };
    kayitlar.set(kayit.id, kayit);
    kur(kayit, true);
    return kayit.id;
  }

  function sil(id) {
    const kayit = kayitlar.get(Number(id));
    if (!kayit) return nClearTimeout(id);
    sok(kayit);
    kayitlar.delete(kayit.id);
  }

  window.setTimeout = function setTimeout(fn, sure, ...arg) { return ekle(fn, sure, arg, false); };
  window.setInterval = function setInterval(fn, sure, ...arg) { return ekle(fn, sure, arg, true); };
  window.clearTimeout = function clearTimeout(id) { sil(id); };
  window.clearInterval = function clearInterval(id) { sil(id); };

  // ---- Kare döngüsü ----
  // 3x'te her gerçek karede oyunun 3 karesi çalışır: hem kare sayan hem süre ölçen oyunlar hızlanır.
  let kuyruk = new Map();
  let kareId = 1;
  let pompaKurulu = false;
  let birikim = 0;
  let sonKare = null;

  function pompaKur() {
    if (!pompaKurulu) { pompaKurulu = true; nRaf(pompa); }
  }

  function kareCalistir(an) {
    const bu = kuyruk;
    kuyruk = new Map();
    calisanKare = bu;
    for (const [id, fn] of bu) {
      bu.delete(id);
      try { fn.call(window, an); } catch (hata) { reportError(hata); }
    }
    calisanKare = null;
  }
  let calisanKare = null;

  function pompa(an) {
    pompaKurulu = false;
    const bitis = Math.max(sanal(an), tabanSanal);
    if (hiz === 1) {
      birikim = 0;
      kareCalistir(bitis);
    } else {
      birikim += hiz;
      const adet = Math.floor(birikim);
      birikim -= adet;
      if (!adet) { pompaKur(); return; }
      const baslangic = sonKare === null ? bitis - 16.7 * hiz : Math.min(sonKare, bitis);
      const son = gercekNow() + 14; // yavaş cihazda kareyi kilitleme
      for (let i = 1; i <= adet && kuyruk.size; i++) {
        const sonuncu = i === adet || gercekNow() > son;
        const adimAni = sonuncu ? bitis : baslangic + (bitis - baslangic) * i / adet;
        araAn = adimAni;
        try { kareCalistir(adimAni); } finally { araAn = null; }
        if (sonuncu) break;
      }
    }
    sonKare = kuyruk.size ? bitis : null;
    if (kuyruk.size) pompaKur();
  }

  window.requestAnimationFrame = function requestAnimationFrame(fn) {
    if (typeof fn !== 'function') throw new TypeError('requestAnimationFrame: callback is not a function');
    const id = kareId++;
    kuyruk.set(id, fn);
    pompaKur();
    return id;
  };
  window.cancelAnimationFrame = function cancelAnimationFrame(id) {
    kuyruk.delete(id);
    calisanKare?.delete(id);
  };

  // ---- CSS animasyonları ----
  const asilHiz = new WeakMap();
  let cssSayaci = 0;
  function cssUygula() {
    for (const a of document.getAnimations?.() ?? []) {
      if (!asilHiz.has(a)) asilHiz.set(a, a.playbackRate);
      const hedef = asilHiz.get(a) * hiz;
      if (a.playbackRate !== hedef) a.playbackRate = hedef;
    }
  }

  // ---- Komutlar ----
  function hizAyarla(yeni) {
    if (!(yeni >= 0.1 && yeni <= 20) || yeni === hiz) return;
    const g = gercekNow();
    tabanSanal = sanal(g);
    tabanGercek = g;
    hiz = yeni;
    kullanildi = true;
    birikim = 0;
    for (const kayit of kayitlar.values()) kur(kayit, false);
    nClearInterval(cssSayaci);
    cssUygula();
    if (hiz !== 1) cssSayaci = nInterval(cssUygula, 250);
  }

  function ileriSar(ms) {
    if (!(ms > 0)) return;
    kullanildi = true;
    tarihKaymasi += ms;
    // Kısa zamanlayıcılar oyun döngüsüdür; yalnızca bekleme sayaçları ileri alınır.
    for (const kayit of kayitlar.values()) {
      if (kayit.sure < 1000) continue;
      kayit.vade -= ms;
      kayit.telafi = kayit.tekrar;
      kur(kayit, false);
    }
  }

  function komutAl(metin) {
    let komut;
    try { komut = JSON.parse(metin); } catch { return; }
    if (komut.hiz) hizAyarla(komut.hiz);
    if (komut.ileri) ileriSar(komut.ileri);
  }
  window.addEventListener('oyun-hizlandirici', (olay) => komutAl(olay.detail));

  // Android uygulaması bu nesneyi her çerçeveye ekler; güncel hız cevap olarak gelir.
  const kopru = window.hizKoprusu;
  if (kopru) {
    kopru.onmessage = (olay) => komutAl(olay.data);
    kopru.postMessage('hazir');
  }

  window.addEventListener('pagehide', () => {
    if (!kullanildi) return;
    try { sessionStorage.setItem(ANAHTAR, String(Math.round(sanal() - gercekNow() + tarihKaymasi))); } catch {}
  });
})();
