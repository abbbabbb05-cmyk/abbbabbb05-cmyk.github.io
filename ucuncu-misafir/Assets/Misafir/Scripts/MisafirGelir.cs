// Üçüncü Misafir - reklam ve satın alma.
//
// Paketler kurulmadan da proje hatasız derlenir:
//   MISAFIR_ADMOB : Google Mobile Ads Unity eklentisi kuruluysa Scripting Define Symbols'a ekle.
//   MISAFIR_IAP   : In-App Purchasing (5.x) paketi kuruluysa Scripting Define Symbols'a ekle.
// Editörde paket yoksa reklam ve satın alma "test modu" ile taklit edilir. Telefonda paket yoksa
// reklam ve satın alma düğmeleri gizlenir; oyuncuya bedava ödül verilmez.
//
// Kurallar:
//   * Ödüllü reklam: kaybedince bir kez "İkinci şans". Sadece oyuncu isterse.
//   * Ara reklam: sadece sonuç ekranından çıkarken, en erken 2 turda bir ve en az 120 sn arayla.
//     Oyun sırasında asla reklam açılmaz.
//   * Reklamsız paket (kalıcı): ara reklamları kaldırır, ikinci şansı reklamsız verir.
using System;
using System.Collections.Generic;
using UnityEngine;
#if MISAFIR_ADMOB
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif
#if MISAFIR_IAP
using UnityEngine.Purchasing;
using Unity.Services.Core;
#endif

public sealed class MisafirGelir : MonoBehaviour
{
    // ---- KENDİ KİMLİKLERİNİ BURAYA YAZ ----
    // Şu anki değerler Google'ın resmi TEST kimlikleridir. Yayından önce AdMob panelindeki kendi kimliklerinle değiştir.
    // Kendi reklamını test ederken asla tıklama: hesabın kapatılabilir.
    const string AndroidOdullu = "ca-app-pub-3940256099942544/5224354917";
    const string AndroidAra = "ca-app-pub-3940256099942544/1033173712";
    const string IosOdullu = "ca-app-pub-3940256099942544/1712485313";
    const string IosAra = "ca-app-pub-3940256099942544/4411468910";
    public const string ReklamsizId = "misafir_reklamsiz"; // Google Play ve App Store'da bu kimlikle kalıcı ürün aç

    const float AraReklamAraligi = 120f;
    const int AraReklamTurSayisi = 2;

    readonly Queue<Action> kuyruk = new Queue<Action>();
    readonly object kilit = new object();

    public bool Reklamsiz { get; private set; }
    public bool GizlilikGerekli { get; private set; }
    public string Fiyat { get; private set; } = "";
    public string Bildirim { get; private set; } = "";
    public float BildirimSure { get; private set; }
    public Action<bool> SesKontrol; // true: reklam açıldı, sesi durdur

    // Editör test reklamı
    public bool TestAcik { get; private set; }
    public float TestKalan { get; private set; }
    public string TestTur { get; private set; } = "";
    Action testBitti;

    float sonReklam = -999f;
    int turSayaci;
    bool reklamAcik;

    static bool EditorTest => Application.isEditor;

    void Awake()
    {
        Reklamsiz = PlayerPrefs.GetInt("m3noads") == 1;
#if MISAFIR_ADMOB
        ReklamBaslat();
#endif
#if MISAFIR_IAP
        MagazaBaslat();
#endif
    }

    // Diğer iş parçacıklarından gelen geri çağrılar ana iş parçacığında çalıştırılır.
    void Ana(Action a) { lock (kilit) kuyruk.Enqueue(a); }

    void Update()
    {
        while (true)
        {
            Action a;
            lock (kilit) { if (kuyruk.Count == 0) break; a = kuyruk.Dequeue(); }
            try { a(); } catch (Exception e) { Debug.LogException(e); }
        }
        if (BildirimSure > 0) BildirimSure -= Time.unscaledDeltaTime;
        if (TestAcik)
        {
            TestKalan -= Time.unscaledDeltaTime;
            if (TestKalan <= 0) { TestAcik = false; reklamAcik = false; SesKontrol?.Invoke(false); var b = testBitti; testBitti = null; b?.Invoke(); }
        }
    }

    void Bildir(string s) { Bildirim = s; BildirimSure = 2.6f; }

    void ReklamsizVer()
    {
        if (Reklamsiz) return;
        Reklamsiz = true; PlayerPrefs.SetInt("m3noads", 1); PlayerPrefs.Save();
        Bildir("Reklamsız sürüm açıldı. Teşekkürler!");
    }

    // ================= REKLAM =================
    public bool OdulluDestek
    {
        get
        {
#if MISAFIR_ADMOB
            return true;
#else
            return EditorTest;
#endif
        }
    }

    public bool OdulluHazir
    {
        get
        {
            if (reklamAcik) return false;
#if MISAFIR_ADMOB
            return odullu != null && odullu.CanShowAd();
#else
            return EditorTest;
#endif
        }
    }

    // sonuc(true) = oyuncu ödülü hak etti. Her çağrıda sonuc tam bir kez çağrılır.
    public void OdulluGoster(Action<bool> sonuc)
    {
        if (reklamAcik) return;
        bool verildi = false;
        Action<bool> tek = b => { if (verildi) return; verildi = true; sonuc?.Invoke(b); };
#if MISAFIR_ADMOB
        if (odullu == null || !odullu.CanShowAd()) { Bildir("Reklam henüz hazır değil. Birazdan tekrar dene."); OdulluYukle(); tek(false); return; }
        // Ödül reklam kapanınca verilir: reklam açıkken oyun arkada devam etmez.
        var ad = odullu; odullu = null; bool kazandi = false, kapandi = false; reklamAcik = true;
        ad.OnAdFullScreenContentClosed += () => Ana(() => { kapandi = true; ReklamKapandi(); ad.Destroy(); OdulluYukle(); Gecikmeli(0.5f, () => tek(kazandi)); });
        ad.OnAdFullScreenContentFailed += e => Ana(() => { ReklamKapandi(); ad.Destroy(); OdulluYukle(); Bildir("Reklam açılamadı."); tek(false); });
        SesKontrol?.Invoke(true);
        ad.Show(r => Ana(() => { kazandi = true; if (kapandi) tek(true); }));
#else
        if (!EditorTest) { tek(false); return; }
        TestBaslat("ÖDÜLLÜ TEST REKLAMI", () => tek(true));
#endif
    }

    // Sonuç ekranından çıkarken çağrılır. Uygunsa ara reklam gösterir.
    public void SonucEkranindanCikis()
    {
        turSayaci++;
        if (Reklamsiz || reklamAcik || turSayaci < AraReklamTurSayisi || Time.realtimeSinceStartup - sonReklam < AraReklamAraligi) return;
#if MISAFIR_ADMOB
        if (ara == null || !ara.CanShowAd()) { AraYukle(); return; }
        var ad = ara; ara = null; reklamAcik = true; turSayaci = 0; sonReklam = Time.realtimeSinceStartup;
        ad.OnAdFullScreenContentClosed += () => Ana(() => { ReklamKapandi(); ad.Destroy(); AraYukle(); });
        ad.OnAdFullScreenContentFailed += e => Ana(() => { ReklamKapandi(); ad.Destroy(); AraYukle(); });
        SesKontrol?.Invoke(true);
        ad.Show();
#else
        if (!EditorTest) return;
        turSayaci = 0; sonReklam = Time.realtimeSinceStartup;
        TestBaslat("ARA TEST REKLAMI", null);
#endif
    }

    void ReklamKapandi() { reklamAcik = false; sonReklam = Time.realtimeSinceStartup; SesKontrol?.Invoke(false); }

    void TestBaslat(string tur, Action bitti)
    {
        TestTur = tur; TestKalan = 2f; TestAcik = true; reklamAcik = true; testBitti = bitti;
        SesKontrol?.Invoke(true);
    }

    readonly List<KeyValuePair<float, Action>> gecikenler = new List<KeyValuePair<float, Action>>();
    void Gecikmeli(float sn, Action a) { gecikenler.Add(new KeyValuePair<float, Action>(Time.realtimeSinceStartup + sn, a)); }
    void LateUpdate()
    {
        for (int i = gecikenler.Count - 1; i >= 0; i--)
            if (Time.realtimeSinceStartup >= gecikenler[i].Key) { var a = gecikenler[i].Value; gecikenler.RemoveAt(i); a(); }
    }

    public void GizlilikFormu()
    {
#if MISAFIR_ADMOB
        ConsentForm.ShowPrivacyOptionsForm(h => Ana(() => { if (h != null) Debug.LogWarning("Gizlilik formu: " + h.Message); }));
#endif
    }

#if MISAFIR_ADMOB
    RewardedAd odullu; InterstitialAd ara;
    bool adsBasladi, odulluYukleniyor, araYukleniyor;

    static string OdulluKimlik => Application.platform == RuntimePlatform.IPhonePlayer ? IosOdullu : AndroidOdullu;
    static string AraKimlik => Application.platform == RuntimePlatform.IPhonePlayer ? IosAra : AndroidAra;

    void ReklamBaslat()
    {
        // Avrupa ve benzeri bölgeler için zorunlu izin formu (Google UMP).
        ConsentInformation.Update(new ConsentRequestParameters(), hata => Ana(() =>
        {
            if (hata != null) Debug.LogWarning("İzin bilgisi alınamadı: " + hata.Message);
            ConsentForm.LoadAndShowConsentFormIfRequired(formHata => Ana(() =>
            {
                if (formHata != null) Debug.LogWarning("İzin formu: " + formHata.Message);
                GizlilikGerekli = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
                if (ConsentInformation.CanRequestAds()) ReklamSdkBaslat();
            }));
        }));
        if (ConsentInformation.CanRequestAds()) ReklamSdkBaslat();
    }

    void ReklamSdkBaslat()
    {
        if (adsBasladi) return;
        adsBasladi = true;
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(durum => Ana(() => { OdulluYukle(); if (!Reklamsiz) AraYukle(); }));
    }

    void OdulluYukle()
    {
        if (!adsBasladi || odulluYukleniyor || odullu != null) return;
        odulluYukleniyor = true;
        RewardedAd.Load(OdulluKimlik, new AdRequest(), (ad, hata) => Ana(() =>
        {
            odulluYukleniyor = false;
            if (hata != null || ad == null) { Debug.LogWarning("Ödüllü reklam yüklenemedi: " + (hata != null ? hata.GetMessage() : "")); Gecikmeli(30f, OdulluYukle); return; }
            odullu = ad;
        }));
    }

    void AraYukle()
    {
        if (!adsBasladi || araYukleniyor || ara != null || Reklamsiz) return;
        araYukleniyor = true;
        InterstitialAd.Load(AraKimlik, new AdRequest(), (ad, hata) => Ana(() =>
        {
            araYukleniyor = false;
            if (hata != null || ad == null) { Debug.LogWarning("Ara reklam yüklenemedi: " + (hata != null ? hata.GetMessage() : "")); Gecikmeli(30f, AraYukle); return; }
            ara = ad;
        }));
    }
#endif

    // ================= SATIN ALMA =================
    public bool MagazaDestek
    {
        get
        {
#if MISAFIR_IAP
            return urunHazir;
#else
            return EditorTest;
#endif
        }
    }

    public bool GeriYuklemeDestek => MagazaDestek && (Application.platform == RuntimePlatform.IPhonePlayer || EditorTest);

    public void ReklamsizSatinAl()
    {
        if (Reklamsiz) return;
#if MISAFIR_IAP
        if (magaza == null || !urunHazir) { Bildir("Mağaza hazır değil."); return; }
        if (satinAliniyor) return;
        satinAliniyor = true;
        magaza.PurchaseProduct(ReklamsizId);
#else
        if (EditorTest) ReklamsizVer();
#endif
    }

    public void GeriYukle()
    {
#if MISAFIR_IAP
        if (magaza == null) return;
        magaza.RestoreTransactions((tamam, mesaj) => Ana(() =>
        {
            if (tamam) { magaza.FetchPurchases(); Bildir(Reklamsiz ? "Satın alımlar geri yüklendi." : "Geri yüklenecek satın alım yok."); }
            else Bildir("Geri yükleme başarısız.");
        }));
#else
        if (EditorTest) Bildir("Test: geri yükleme tamam.");
#endif
    }

#if MISAFIR_IAP
    StoreController magaza;
    bool urunHazir, satinAliniyor;

    static bool Iceriyor(Order o)
    {
        if (o == null || o.CartOrdered == null) return false;
        foreach (var k in o.CartOrdered.Items())
            if (k != null && k.Product != null && k.Product.definition != null && k.Product.definition.id == ReklamsizId) return true;
        return false;
    }

    async void MagazaBaslat()
    {
        try { await UnityServices.InitializeAsync(); }
        catch (Exception e) { Debug.LogWarning("Unity Services başlatılamadı: " + e.Message); }
        try
        {
            magaza = UnityIAPServices.StoreController();
            magaza.OnPurchasePending += o => Ana(() =>
            {
                satinAliniyor = false;
                if (Iceriyor(o)) ReklamsizVer();
                magaza.ConfirmPurchase(o);
            });
            magaza.OnPurchaseConfirmed += o => Ana(() => { if (!(o is FailedOrder) && Iceriyor(o)) ReklamsizVer(); });
            magaza.OnPurchaseFailed += f => Ana(() =>
            {
                satinAliniyor = false;
                Bildir(f.FailureReason == PurchaseFailureReason.UserCancelled ? "Satın alma iptal edildi." : "Satın alma tamamlanamadı.");
            });
            magaza.OnPurchaseDeferred += d => Ana(() => { satinAliniyor = false; Bildir("Ödeme onayı bekleniyor."); });
            magaza.OnProductsFetched += liste => Ana(() =>
            {
                var p = magaza.GetProductById(ReklamsizId);
                urunHazir = p != null && p.availableToPurchase;
                if (p != null && p.metadata != null) Fiyat = p.metadata.localizedPriceString;
                magaza.FetchPurchases();
            });
            magaza.OnProductsFetchFailed += h => Ana(() => Debug.LogWarning("Ürünler alınamadı: " + h.FailureReason));
            magaza.OnPurchasesFetched += siparisler => Ana(() =>
            {
                foreach (var c in siparisler.ConfirmedOrders) if (Iceriyor(c)) ReklamsizVer();
                foreach (var p in siparisler.PendingOrders) if (Iceriyor(p)) { ReklamsizVer(); magaza.ConfirmPurchase(p); }
            });
            magaza.OnStoreDisconnected += h => Ana(() => Debug.LogWarning("Mağaza bağlantısı koptu: " + h.message));
            await magaza.Connect();
            magaza.FetchProducts(new List<ProductDefinition> { new ProductDefinition(ReklamsizId, ProductType.NonConsumable) });
        }
        catch (Exception e) { Debug.LogWarning("Mağaza başlatılamadı: " + e.Message); }
    }
#endif
}
