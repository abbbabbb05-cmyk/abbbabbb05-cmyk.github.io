// Üçüncü Misafir - Unity sunum katmanı: çizim, animasyon, ses ve kayıt.
// Kurallar MisafirKural.cs içindedir. Sahneye elle bir şey eklemeye gerek yok: oyun açılışta kendini kurar.
using System.Collections.Generic;
using UnityEngine;

public sealed class MisafirGame : MonoBehaviour
{
    const float W = 400, H = 800;
    readonly Texture2D[] art = new Texture2D[3];
    MisafirKural k;
    MisafirSes ses;
    MisafirGelir gelir;
    Vector2 tap; bool pressed;
    bool mute, low, reklamSesKapali;
    int sonCam = -1, sonPage = -1;
    float statik, ringSarsinti, t;
    readonly Dictionary<string, Color> renkler = new Dictionary<string, Color>();
    readonly Dictionary<long, GUIStyle> stiller = new Dictionary<long, GUIStyle>();
    readonly System.Random gorselRnd = new System.Random(7);

    const string Ivory = "F1EADB", Gold = "F4BB76", Mint = "87DCC9", Red = "FF796B", Dim = "A1B6B4", Bg = "090F11";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<MisafirGame>() != null) return; // iki kez kurulmasın
        var go = new GameObject("Ucuncu Misafir");
        DontDestroyOnLoad(go);
        go.AddComponent<MisafirGelir>();
        go.AddComponent<MisafirGame>();
    }

    void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 60;
        if (Camera.main == null)
        {
            var c = gameObject.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0;
        }
        if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

        art[0] = Resources.Load<Texture2D>("M3/rooms");
        art[1] = Resources.Load<Texture2D>("M3/cast");
        art[2] = Resources.Load<Texture2D>("M3/cover");
        for (int i = 0; i < 3; i++)
            if (art[i] == null) Debug.LogError("Üçüncü Misafir: Resources/M3 içinde " + (i == 0 ? "rooms" : i == 1 ? "cast" : "cover") + ".png bulunamadı.");
            else { art[i].wrapMode = TextureWrapMode.Clamp; art[i].filterMode = FilterMode.Bilinear; }

        k = new MisafirKural(n => Random.Range(0, n));
        k.unlock = Mathf.Clamp(PlayerPrefs.GetInt("m3night", 1), 1, 3);
        k.night = k.unlock;
        k.best = PlayerPrefs.GetInt("m3best", 0);
        mute = PlayerPrefs.GetInt("m3mute") == 1;
        low = PlayerPrefs.GetInt("m3low") == 1;

        ses = new MisafirSes(gameObject);
        ses.Mute = mute;
        gelir = GetComponent<MisafirGelir>();
        if (gelir == null) gelir = gameObject.AddComponent<MisafirGelir>();
        gelir.SesKontrol = acik => { reklamSesKapali = acik; ses.Duraklat(acik); };
    }

    void Kaydet()
    {
        PlayerPrefs.SetInt("m3night", k.unlock); PlayerPrefs.SetInt("m3best", k.best);
        PlayerPrefs.SetInt("m3mute", mute ? 1 : 0); PlayerPrefs.SetInt("m3low", low ? 1 : 0);
        PlayerPrefs.Save();
        ses.Mute = mute;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        t = Time.unscaledTime;
        if (!gelir.TestAcik && !reklamSesKapali) k.Tick(dt);

        // Kural katmanındaki her olay sırasıyla ve tek tek çalınır.
        for (int i = 0; i < k.Sesler.Count; i++) ses.Cal(k.Sesler[i]);
        k.Sesler.Clear();

        if (k.kaydet) { k.kaydet = false; Kaydet(); }

        // Kamera değişti: parazit animasyonu (sesi kural katmanı verir).
        if (k.page == MisafirKural.Oyun && sonCam >= 0 && k.cam != sonCam) statik = 0.22f;
        sonCam = k.cam;
        if (k.page != sonPage)
        {
            if (k.page == MisafirKural.Kayip && k.lossKind == MisafirKural.KayipPanik) Titret();
            sonPage = k.page;
        }
        if (k.page == MisafirKural.Telefon && k.zil > MisafirKural.ZilAraligi - 0.05f) ringSarsinti = 0.5f;
        statik = Mathf.Max(0, statik - dt);
        ringSarsinti = Mathf.Max(0, ringSarsinti - dt);
        if (k.fade >= MisafirKural.KorkuSuresi - 0.02f && k.page == MisafirKural.Oyun) Titret();

        // Döngü seslerinin seviyesi oyunun durumuna göre yumuşakça değişir.
        bool oyunda = k.page == MisafirKural.Oyun && !k.Donuk;
        float gerilim = oyunda && k.ghost >= 0 ? 0.4f + 0.6f * (1 - Mathf.Clamp01(k.alarm / k.alarmMax)) : 0;
        float kalp = oyunda && k.panic > 70 ? Mathf.Clamp01((k.panic - 70) / 25f) : 0;
        float ortam = k.page == MisafirKural.Duraklat ? 0.35f : k.page == MisafirKural.Menu ? 0.8f : 1f;
        if (k.Donuk) ortam = 0.4f;
        ses.Guncelle(dt, ortam, gerilim, kalp, 1f + Mathf.Clamp01((k.panic - 70) / 30f) * 0.45f);
    }

    bool titredi;
    void Titret()
    {
        if (low || titredi) return;
        titredi = true;
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
        Invoke(nameof(TitremeSifirla), 0.5f);
    }
    void TitremeSifirla() { titredi = false; }

    void OnApplicationPause(bool paused) { if (paused) k.Pause(); }
    void OnApplicationFocus(bool focus) { if (!focus && !gelir.TestAcik && !reklamSesKapali) k.Pause(); }

    // ---------------- Çizim yardımcıları ----------------
    void OnGUI()
    {
        Rect a = Screen.safeArea;
        float z = Mathf.Min(a.width / W, a.height / H);
        if (z <= 0) return;
        var e = Event.current;
        if (e.type != EventType.Repaint && e.type != EventType.MouseDown) return;
        Vector2 origin = new Vector2(a.center.x - W / 2 * z, Screen.height - a.center.y - H / 2 * z);
        GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        tap = (e.mousePosition - origin) / z;
        pressed = e.type == EventType.MouseDown && tap.x >= 0 && tap.x <= W && tap.y >= 0 && tap.y <= H;
        if (e.type == EventType.MouseDown && !pressed) return;
        if (gelir.TestAcik) pressed = false; // test reklamı açıkken arkadaki düğmeler çalışmaz
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(z, z, 1));
        GUI.BeginClip(new Rect(0, 0, W, H));
        Draw();
        GUI.EndClip();
        GUI.matrix = Matrix4x4.identity;
        if (pressed) e.Use();
    }

    Color Col(string s, float al = 1)
    {
        Color c;
        if (!renkler.TryGetValue(s, out c)) { ColorUtility.TryParseHtmlString("#" + s, out c); renkler[s] = c; }
        c.a = al; return c;
    }

    void Box(float x, float y, float w, float h, string c, float al = 1)
    {
        if (al <= 0.001f) return;
        GUI.color = Col(c, al); GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
    }

    static Rect Uv(int id)
    {
        if (id < 4) return new Rect(id % 2 * 0.5f, 0.5f - id / 2 * 0.5f, 0.5f, 0.5f); // 0 koridor, 1 salon, 2 çamaşırhane, 3 kabin
        if (id < 7) return new Rect((id - 4) / 3f, 0, 1 / 3f, 1);                       // 4 Ece, 5 Mert, 6 duvaklı kadın
        return new Rect(0, 0, 1, 1);                                                      // 7 kapak
    }

    void Pic(int id, float x, float y, float w, float h, float al, Rect? uv = null)
    {
        var tex = art[id < 4 ? 0 : id < 7 ? 1 : 2];
        if (tex == null || al <= 0.001f) return;
        GUI.color = new Color(1, 1, 1, al);
        GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), tex, uv ?? Uv(id));
        GUI.color = Color.white;
    }

    // Kapak görselinden yavaş yakınlaşan (Ken Burns) kesit.
    void Kapak(float x, float y, float w, float h, float zoom, float al)
    {
        // Kapak 2:3. Hedef oranına göre ortadan kırp, sonra yakınlaştır.
        float hedef = w / h, kapak = 1024f / 1536f;
        float uw = 1, uh = 1;
        if (hedef > kapak) uh = kapak / hedef; else uw = hedef / kapak;
        uw /= zoom; uh /= zoom;
        Pic(7, x, y, w, h, al, new Rect(0.5f - uw / 2 + (1 - 1 / zoom) * 0.08f, 0.5f - uh / 2 + (1 - 1 / zoom) * 0.05f, uw, uh));
    }

    void Shade(float x, float y, float w, float h) { for (int j = 0; j < 40; j++) Box(x, y + j * h / 40, w, h / 40 + 1, Bg, j / 39f); }
    void Scan() { for (int j = 55; j < 321; j += 4) Box(0, j, W, 1, "000000", 0.16f); }

    GUIStyle Style(int n, string c, TextAnchor an = TextAnchor.UpperLeft, bool wrap = false)
    {
        long key = ((long)n << 40) ^ ((long)c.GetHashCode() << 8) ^ ((long)an << 1) ^ (wrap ? 1L : 0L);
        GUIStyle st;
        if (!stiller.TryGetValue(key, out st))
        {
            st = new GUIStyle(GUI.skin.label) { fontSize = n, padding = new RectOffset(), alignment = an, wordWrap = wrap, richText = false };
            st.normal.textColor = Col(c);
            stiller[key] = st;
        }
        return st;
    }

    void Txt(string v, float x, float y, int n, string c, float al = 1)
    {
        if (al < 1) GUI.color = new Color(1, 1, 1, al);
        GUI.Label(new Rect(x, y, W - x, n * 1.5f), v, Style(n, c));
        GUI.color = Color.white;
    }
    void Wrap(string v, float x, float y, int n, string c, float h = 110) { GUI.Label(new Rect(x, y, W - 2 * x, h), v, Style(n, c, TextAnchor.UpperLeft, true)); }

    // b: 0 normal, 1 altın, 2 seçili, 3 kırmızı, 4 pasif
    // tik: kendi sesi olan düğmelerde (kamera, efekt, hat kesme...) arayüz tıkı çalmaz, sesler üst üste binmez.
    bool Btn(float x, float y, float w, float h, string v, int b, int fs = 15, bool tik = true)
    {
        var r = new Rect(x, y, w, h);
        Box(x, y, w, h, b == 1 ? "EBBC80" : b == 2 ? "214842" : b == 3 ? "A62E28" : b == 4 ? "10191C" : "172529");
        GUI.Label(r, v, Style(fs, b == 1 ? "091317" : b == 4 ? "738180" : "F3EDE5", TextAnchor.MiddleCenter));
        if (pressed && r.Contains(tap))
        {
            pressed = false;
            if (tik && b != 4) ses.Cal(MisafirKural.SesTik);
            return true;
        }
        return false;
    }

    static int Floor(float a) { return Mathf.FloorToInt(a); }

    // ---------------- Ekranlar ----------------
    void Draw()
    {
        Box(0, 0, W, H, Bg);
        switch (k.page)
        {
            case MisafirKural.Menu: DrawMenu(); break;
            case MisafirKural.Oyun: DrawOyun(); break;
            case MisafirKural.Telefon: DrawTelefon(); break;
            default: DrawBilgi(); break;
        }
        DrawUstKatman();
    }

    void DrawMenu()
    {
        float zoom = low ? 1.02f : 1.04f + 0.04f * Mathf.Sin(t * 0.12f);
        Kapak(0, 0, W, 600, zoom, 1);
        Shade(0, 335, W, 265);
        Txt("N U M A N    G A M E S     /     0 1", 22, 32, 12, Ivory);

        // Mağaza ve gizlilik (sağ üst / sol üst)
        if (gelir.Reklamsiz) Txt("Reklamsız sürüm", 270, 64, 12, Mint);
        else if (gelir.MagazaDestek && Btn(236, 58, 146, 34, "Reklamsız" + (gelir.Fiyat != "" ? "  •  " + gelir.Fiyat : ""), 0, 13)) gelir.ReklamsizSatinAl();
        if (gelir.GeriYuklemeDestek && Btn(236, 98, 146, 28, "Satın alımı geri yükle", 4, 11)) gelir.GeriYukle();
        if (gelir.GizlilikGerekli && Btn(20, 58, 110, 28, "Gizlilik", 4, 12)) gelir.GizlilikFormu();

        // Başlık: ara ara titreyen floresan etkisi
        float flick = 1;
        if (!low) { float p = Mathf.PerlinNoise(t * 3.1f, 0.5f); if (p > 0.78f) flick = 0.35f + 0.65f * Mathf.PerlinNoise(t * 40, 2); }
        Txt("ÜÇÜNCÜ", 20, 400, 49, Ivory);
        Txt("MİSAFİR", 20, 450, 51, Ivory, flick);
        Txt("ANKARA     /     03.17     •     KORKU EVİ", 22, 518, 14, Gold);
        Txt("VARDİYA SEÇ    /    REKOR  " + k.best, 20, 573, 13, Dim);
        for (int i = 1; i <= 3; i++)
        {
            bool kilitli = i > k.unlock;
            if (Btn(20 + (i - 1) * 122, 605, 116, 54, kilitli ? "Kilitli" : "Gece 0" + i, kilitli ? 4 : i == k.night ? 2 : 0) && !kilitli) k.night = i;
        }
        if (Btn(20, 673, 360, 55, MisafirKural.Nights[k.night - 1] + "   /   Başla", 1)) k.page = MisafirKural.Brifing;
        Settings();
    }

    void DrawBilgi()
    {
        bool kayip = k.page == MisafirKural.Kayip;
        if (kayip) { Kapak(0, 0, W, 600, low ? 1.05f : 1.05f + 0.03f * Mathf.Sin(t * 0.2f), 1); }
        else Pic(3, 0, 0, W, 267, 1);
        Shade(0, 150, W, kayip ? 450 : 117);
        if (kayip) Box(0, 270, W, 530, Bg);
        Txt("GECE 0" + k.night + "    /    " + MisafirKural.Nights[k.night - 1], 20, 284, 15, Gold);

        if (k.page == MisafirKural.Brifing)
        {
            Txt("Devir teslim", 20, 321, 32, Ivory);
            Wrap(MisafirKural.Story[k.night - 1], 20, 376, 17, Ivory, 84);
            Wrap("İbre sarıdayken bir efekt seç. Efektleri değiştir, arada bekle. Panik 100 olursa tur biter. Üç odada " + k.Goal + " puan topla.", 20, 464, 16, Dim, 100);
            Wrap(MisafirKural.Rules[k.night - 1] + " İki ihlalde kaybedersin.", 20, 568, 16, Mint, 116);
            if (Btn(20, 689, 360, 52, "Turu aç", 1, 15, false)) k.Begin();
            if (Btn(20, 750, 360, 40, "Ana menü", 0)) k.page = MisafirKural.Menu;
            return;
        }
        if (k.page == MisafirKural.Duraklat)
        {
            Txt("Kayıt durdu", 20, 330, 31, Ivory);
            Wrap(MisafirKural.Rules[k.night - 1], 20, 400, 17, Mint);
            if (Btn(20, 605, 360, 56, "Devam et", 1)) k.Resume();
            if (Btn(20, 671, 360, 42, "Ana menü", 0)) k.page = MisafirKural.Menu;
            Settings();
            return;
        }

        // Sonuç ekranı (kayıp veya başarı)
        Txt(kayip ? "Kayıt kesildi" : k.night == 3 ? "Gün doğdu" : "Vardiya tamam", 20, 330, 31, kayip ? Red : Mint);
        Wrap(k.ending, 20, 401, 18, Ivory, 130);
        Txt("PUAN   " + k.score + " / " + k.Goal + "      İHLAL   " + k.miss, 20, 545, 16, Gold);

        if (k.CanRevive)
        {
            if (gelir.Reklamsiz)
            {
                if (Btn(20, 582, 360, 54, "İkinci şans  •  Reklamsız", 2, 15, false)) k.Revive();
            }
            else if (gelir.OdulluDestek)
            {
                bool hazir = gelir.OdulluHazir;
                if (Btn(20, 582, 360, 54, hazir ? "Reklam izle  •  İkinci şans" : "Reklam yükleniyor...", hazir ? 2 : 4) && hazir)
                    gelir.OdulluGoster(odul => { if (odul) k.Revive(); });
            }
        }
        bool sonraki = k.page == MisafirKural.Basari && k.night < 3;
        if (Btn(20, 648, 360, 57, sonraki ? "Sonraki gece" : "Tekrar oyna", 1)) { k.NextOrRetry(); gelir.SonucEkranindanCikis(); }
        if (Btn(20, 746, 360, 42, "Ana menü", 0)) { k.page = MisafirKural.Menu; gelir.SonucEkranindanCikis(); }
    }

    void DrawTelefon()
    {
        Pic(3, 0, 0, W, 267, 1);
        Shade(0, 150, W, 117);
        // Kabindeki kırmızı lamba zil ile yanıp söner.
        float zilAni = Mathf.Clamp01((k.zil - (MisafirKural.ZilAraligi - 0.9f)) / 0.9f);
        Box(0, 54, W, 213, "FF2A1A", (low ? 0.08f : 0.18f) * zilAni);
        float sx = !low && ringSarsinti > 0 ? Mathf.Sin(t * 70) * 2.5f * ringSarsinti * 2 : 0;
        Txt("GECE 0" + k.night + "    /    " + MisafirKural.Nights[k.night - 1], 20, 284, 15, Gold);
        Txt("Dahili  0 4", 20 + sx, 332, 32, Red);
        Wrap("İki ziyaretçi de çıkışta. Kabindeki telefon çalıyor. Arayan numara senin masan.", 20, 403, 19, Ivory);
        Wrap("Telesekreterde kendi sesin var.\n“Beni burada bırakma.”", 20, 502, 17, Dim, 80);
        if (Btn(20, 600, 360, 54, "Ahizeyi kaldır", 0, 15, false)) k.PickUp();
        if (Btn(20, 666, 360, 54, "Fişi çek ve defteri kapat", 1, 15, false)) k.Settle();
    }

    void DrawOyun()
    {
        Txt("GECE 0" + k.night + "    /    ODA 0" + (k.room + 1), 18, 18, 14, Gold);
        Txt(k.score + " / " + k.Goal, 190, 17, 16, Ivory);
        if (Btn(318, 8, 68, 36, "Dur", 0)) { k.Pause(); return; }

        DrawKamera();

        // Kamera düğmeleri
        for (int j = 0; j < 4; j++)
            if (Btn(12 + j * 95, 332, 91, 50, "0" + (j + 1) + (k.room == j ? "  •" : ""), k.cam == j ? 2 : 0, 15, false)) k.SetCam(j);

        Txt(MisafirKural.Names[k.cam] + "   /   " + (k.cam == k.room ? "Ziyaretçiler" : "İzleme"), 20, 397, 16, Ivory);
        Txt("İHLAL  " + k.miss + "/2", 293, 398, 13, k.miss > 0 ? Red : Dim);
        string panikRenk = k.panic > 75 ? Red : Mint;
        Txt("PANİK   " + Mathf.Min(100, Floor(k.panic)) + "%", 20, 434, 14, panikRenk);
        Txt("SERİ   x" + k.chain, 303, 434, 14, Gold);
        Bar(458, k.panic / 100f, panikRenk);
        Wrap(k.note, 20, 482, 16, Ivory, 56);

        if (k.ghost >= 0)
        {
            string tur = k.mode == 0 ? "CANLI" : "TERS KAYIT";
            float nabiz = low ? 1 : 0.75f + 0.25f * Mathf.Sin(t * 9);
            Txt(tur + "     /     " + Floor(k.alarm + 0.99f) + " sn", 20, 548, 21, Red, nabiz);
            Bar(588, k.alarm / k.alarmMax, Red);
            Wrap(k.mode == 0 ? "Kadının göründüğü hattı kes." : "Kadını bul. Karşı hattı kes. 01 ↔ 03, 02 ↔ 04", 20, 614, 16, Mint, 60);
            if (Btn(20, 698, 360, 66, k.found ? "0" + (k.cam + 1) + "   /   Hattı kes" : "Kameraları tara", k.found ? 3 : 4, 15, false)) k.Cut();
        }
        else if (k.cam != k.room)
        {
            if (Btn(20, 628, 360, 64, "0" + (k.room + 1) + "   /   Ziyaretçilere dön", 1, 15, false)) k.SetCam(k.room);
        }
        else
        {
            bool hazir = k.EfektHazir;
            Txt(hazir ? "SARI ALANDA TETİKLE" : "DÜZENEK HAZIRLANIYOR", 20, 544, 13, hazir ? Gold : Dim);
            bool icinde = Mathf.Abs(k.pos - k.target) <= k.width;
            Box(20, 578, 360, 8, "324140");
            Box(20 + 360 * (k.target - k.width), 578, 720 * k.width, 8, icinde && hazir ? "FFE2AE" : Gold);
            // Hazırlanma süresi: ibrenin altında dolan ince çizgi
            if (k.cd > 0) Box(20, 590, 360 * (1 - k.cd / MisafirKural.EfektBekleme), 2, Dim);
            float ibreH = icinde && hazir && !low ? 28 : 24;
            Box(18 + 360 * k.pos, 582 - ibreH / 2, 4, ibreH, Ivory);
            for (int q = 0; q < 4; q++)
                if (Btn(20 + 184 * (q % 2), 615 + 74 * (q / 2), 176, 63, MisafirKural.Props[q], !hazir ? 4 : q == k.used ? 0 : 2, 15, false)) k.Effect(q);
            Txt("KAMERA   •   Ziyaretçilerin bulunduğu oda", 20, 770, 12, Dim);
        }

        // Tur bitiyor: bütün ekran kararır, sonra sonuç ekranı gelir.
        if (k.Donuk)
        {
            float a = 1 - Mathf.Clamp01(k.bitis / MisafirKural.BitisGecikme);
            Box(0, 0, W, H, "000000", a * 0.85f);
        }
    }

    void Bar(float y, float v, string color) { Box(20, y, 360, 5, "283535"); Box(20, y, 360 * Mathf.Clamp01(v), 5, color); }

    // Kamera görüntüsü ve tüm animasyonlar
    void DrawKamera()
    {
        const float top = 54, kh = 267;
        Pic(k.cam, 0, top, W, kh, 1);

        if (k.cam == k.room) DrawZiyaretciler();
        if (k.ghost >= 0 && k.cam == k.ghost) DrawHayalet();

        // Efekt örtüleri: zarfı yumuşak, ani kesilme yok.
        if (k.fx > 0 && k.cam == k.room)
        {
            float u = k.fx / MisafirKural.EfektSuresi;           // 1 -> 0
            float zarf = Mathf.Sin(Mathf.Clamp01(1 - u) * Mathf.PI); // 0 -> 1 -> 0
            if (k.shot == 3)
            {
                // Işık kesme: önce titreşim, sonra karanlık, sonra ışık geri gelir.
                float a;
                if (k.fx > MisafirKural.EfektSuresi - 0.18f) a = low ? 0.6f : (Floor(t * 28) % 2 == 0 ? 0.86f : 0.25f);
                else if (k.fx < 0.3f) a = 0.86f * k.fx / 0.3f;
                else a = 0.86f;
                Box(0, top, W, kh, "020407", a);
            }
            else if (k.shot == 1) Box(0, top, W, kh, "183E43", 0.3f * zarf);
            else if (k.shot == 2) Box(0, top, W, kh, "6E2A16", 0.22f * zarf);
            else Box(0, top, W, kh, "9E351C", 0.26f * zarf);
        }

        if (!low) Scan();

        // Kamera değişim paraziti
        if (statik > 0)
        {
            float s = statik / 0.22f;
            Box(0, top, W, kh, "7C8A88", (low ? 0.25f : 0.35f) * s);
            if (!low)
                for (int j = 0; j < 14; j++)
                {
                    float y = top + (float)gorselRnd.NextDouble() * kh;
                    Box(0, y, W, 2 + (float)gorselRnd.NextDouble() * 6, "D8E2E0", (float)gorselRnd.NextDouble() * 0.5f * s);
                }
        }

        // İhlal: korku anı (kapak yüzüne yaklaşan kesit) ve kırmızı parlama
        if (k.fade > 0)
        {
            float u = Mathf.Clamp01(k.fade / MisafirKural.KorkuSuresi);
            if (!low)
            {
                // Kapak 1024x1536. Kesit, kamera alanının oranını (400x267) korur: yüz bozulmaz.
                float zoom = 1 + (1 - u) * 0.25f;                // yavaşça yaklaşır
                float uw = 0.75f / zoom;
                float uh = uw * 1024f / (1536f * (W / kh));
                float cx = Mathf.Min(0.66f, 1 - uw / 2), cy = Mathf.Clamp(0.70f, uh / 2, 1 - uh / 2);
                float sx = Mathf.Sin(t * 60) * 4 * u, sy = Mathf.Cos(t * 53) * 3 * u;
                Pic(7, sx, top + sy, W, kh, Mathf.Clamp01(u * 1.2f), new Rect(cx - uw / 2, cy - uh / 2, uw, uh));
            }
            Box(0, top, W, kh, "B0140C", (low ? 0.3f : 0.35f) * u);
        }

        // Hayalet varken kırmızı nabız çerçevesi
        if (k.ghost >= 0)
        {
            float a = low ? 0.6f : 0.45f + 0.4f * Mathf.Sin(t * 8);
            Box(0, top, W, 3, "FF3B2E", a); Box(0, top + kh - 3, W, 3, "FF3B2E", a);
            Box(0, top, 3, kh, "FF3B2E", a); Box(W - 3, top, 3, kh, "FF3B2E", a);
        }

        // Yüksek panik: kalp atışıyla kenar kızarması
        if (k.panic > 75 && !k.Donuk)
        {
            float atim = low ? 0.5f : Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * Mathf.PI * 2 * (1.1f + (k.panic - 75) / 50f))), 6);
            float a = 0.22f * atim * Mathf.Clamp01((k.panic - 75) / 20f);
            Box(0, top, 22, kh, "C0120A", a); Box(W - 22, top, 22, kh, "C0120A", a);
        }

        // REC kutusu ve yanıp sönen kayıt noktası
        Box(10, 64, 125, 26, "0B1317");
        if (low || Floor(t * 1.6f) % 2 == 0) Box(17, 73, 8, 8, Red);
        Txt("REC  /  0" + (k.cam + 1), 31, 68, 14, Red);
        if (k.ghost >= 0 && k.cam == k.ghost && k.mode == 1) Txt("TERS", 140, 68, 14, Red);
        Txt("TUR   " + Mathf.Max(0, Floor(MisafirKural.OdaSuresi) - Floor(k.clock)) + " sn", 299, 67, 14, Ivory);

        // Puan kazanınca yükselen yazı
        if (k.pop > 0)
        {
            float u = k.pop / 0.9f;
            Txt(k.popText, 316, 96 - (1 - u) * 22, 22, Gold, Mathf.Clamp01(u * 1.6f));
        }

        // Oda geçişi: karartma ve oda adı
        if (k.gecis > 0)
        {
            float a = Mathf.Clamp01(k.gecis / (MisafirKural.GecisSuresi * 0.5f));
            Box(0, top, W, kh, "000000", a);
            Txt("ODA 0" + (k.room + 1) + "  /  " + MisafirKural.Names[k.room], 20, top + kh / 2 - 12, 18, Ivory, a);
        }
    }

    void DrawZiyaretciler()
    {
        // Ece (4) ve Mert (5). Boşta nefes alır, efektte türüne göre tepki verir.
        float u = k.fx > 0 ? k.fx / MisafirKural.EfektSuresi : 0;
        float zarf = k.fx > 0 ? Mathf.Sin(Mathf.Clamp01(1 - u) * Mathf.PI) : 0;
        for (int p = 0; p < 2; p++)
        {
            int id = 4 + p;
            float x = p == 0 ? 39 : 249, y = p == 0 ? 114 : 101, w = p == 0 ? 99 : 104, h = p == 0 ? 198 : 208;
            float dx = 0, dy = 0, sy = 1;
            if (!low)
            {
                float faz = p * 1.7f;
                sy = 1 + 0.012f * Mathf.Sin(t * 2.1f + faz);       // nefes
                dx = 1.2f * Mathf.Sin(t * 0.9f + faz);              // hafif sallanma
                if (k.fx > 0)
                {
                    float yon = p == 0 ? -1 : 1;
                    switch (k.shot)
                    {
                        case 0: dy -= 12 * zarf; dx += yon * 6 * zarf + Mathf.Sin(t * 60) * 3 * zarf; break; // kapı: sıçrama
                        case 1: dx += Mathf.Sin(t * 45 + faz) * 2.2f * zarf; dx -= yon * 5 * zarf; break;   // fısıltı: ürperip birbirine yaklaşma
                        case 2: sy -= 0.08f * zarf; dx += Mathf.Sin(t * 30) * 1.5f * zarf; break;          // tel: başın üstünden ses, eğilme
                        default: dx += Mathf.Sin(t * 50 + faz) * 2.5f * zarf; break;                         // ışık: karanlıkta titreme
                    }
                }
            }
            float hh = h * sy;
            Pic(id, x + dx, y + dy + (h - hh), w, hh, 1);
        }
    }

    void DrawHayalet()
    {
        float gecen = k.alarmMax - k.alarm;
        float h = Mathf.Clamp(135 + gecen * 10, 135, 225);
        float w = h * 0.5f;
        float x = k.cam == 3 ? 268 : k.cam == 1 ? 135 : 160;
        float al = 0.86f * Mathf.Clamp01(gecen / 0.5f); // belirerek gelir
        float gx = 0;
        if (!low)
        {
            al *= 0.78f + 0.22f * Mathf.PerlinNoise(t * 6, 1.3f);
            if (Mathf.PerlinNoise(t * 4, 7.7f) > 0.72f) gx = (Mathf.PerlinNoise(t * 50, 3) - 0.5f) * 14;
        }
        Pic(6, x + gx, 294 - h, w, h, al);
        if (gx != 0) Pic(6, x - gx * 0.6f, 294 - h, w, h, al * 0.25f); // kayma izi
    }

    void DrawUstKatman()
    {
        // Bildirim (satın alma vb.)
        if (gelir.BildirimSure > 0)
        {
            float a = Mathf.Clamp01(gelir.BildirimSure / 0.4f);
            Box(20, 720, 360, 40, "0B1317", 0.92f * a);
            GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(20, 720, 360, 40), gelir.Bildirim, Style(14, Ivory, TextAnchor.MiddleCenter));
            GUI.color = Color.white;
        }
        // Editör test reklamı
        if (gelir.TestAcik)
        {
            Box(0, 0, W, H, "000000", 0.96f);
            GUI.Label(new Rect(0, 330, W, 40), gelir.TestTur, Style(20, Gold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0, 380, W, 30), Mathf.CeilToInt(gelir.TestKalan) + " sn  •  Sadece editörde görünür", Style(14, Dim, TextAnchor.MiddleCenter));
        }
    }

    void Settings()
    {
        if (Btn(20, 745, 174, 42, mute ? "Ses kapalı" : "Ses açık", 0)) { mute = !mute; Kaydet(); }
        if (Btn(204, 745, 176, 42, low ? "Az hareket" : "Tam efekt", 0)) { low = !low; Kaydet(); }
    }
}
