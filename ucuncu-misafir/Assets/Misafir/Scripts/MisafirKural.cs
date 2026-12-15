// Üçüncü Misafir - oyun kuralları.
// Bu dosya Unity'ye bağlı değildir: aynı kurallar Unity'de ve otomatik testlerde birebir çalışır.
// Hangi olayda hangi sesin çalacağı burada belirlenir (Sesler kuyruğu). MisafirGame bu kuyruğu çalar.
using System;
using System.Collections.Generic;

public sealed class MisafirKural
{
    // Ses numaraları. 0-8 Resources/M3/s0..s8 dosyalarıdır. 9-13 dosya yoksa kodla üretilir.
    public const int SesOrtam = 0, SesKapi = 1, SesFisilti = 2, SesTel = 3, SesElektrik = 4,
        SesTelefon = 5, SesIhlal = 6, SesOnay = 7, SesKapanis = 8, SesStatik = 9, SesHata = 10,
        SesTik = 11, SesGerilim = 12, SesKalp = 13;
    public const int SesSayisi = 14;

    // Ekranlar
    public const int Menu = 0, Brifing = 1, Oyun = 2, Duraklat = 3, Telefon = 4, Kayip = 5, Basari = 6;

    // Kaybetme türü: ikinci şans sadece panik ve ihlal kayıplarında verilir.
    public const int KayipYok = 0, KayipPanik = 1, KayipIhlal = 2, KayipPuan = 3, KayipHikaye = 4;

    public const float OdaSuresi = 26f, PanikAzalma = 1.45f, GecisSuresi = 0.9f, ZilAraligi = 3.2f;
    public const float EfektSuresi = 1.15f, EfektBekleme = 2.8f, KorkuSuresi = 0.85f, BitisGecikme = 1.3f;

    readonly Func<int, int> rand;
    public readonly List<int> Sesler = new List<int>();

    public int page = Menu, night = 1, room, cam, ghost = -1, mode, score, used = -1, chain, miss, events;
    public int unlock = 1, best, shot = -1, signal, lossKind;
    public float hayaletSure, panic, time, clock, cd, fx, alarm, alarmMax = 9, next, pos, target, width, fade, gecis, pop, zil, bitis;
    public bool found, revived, kaydet;
    public string note = "", ending = "", popText = "";
    string bekleyenSon = "";
    int bekleyenTur;

    public static readonly string[] Names = { "Koridor", "Aynalı salon", "Çamaşırhane", "Kabin" };
    public static readonly string[] Nights = { "İki bilet", "Ters kayıt", "İç hat" };
    public static readonly string[] Props = { "Kapıyı vur", "Fısılda", "Tel gıcırtısı", "Işığı kes" };
    public static readonly string[] Rules = {
        "Duvaklı kadını bul. Onu gördüğün kamerada hattı kes.",
        "Ters kayıt var. Kadını bul, onun karşı hattını kes. 01 ile 03, 02 ile 04 eşleşir.",
        "Kısa zil canlı, çift zil ters kayıt. Ekrandaki hat türüne dikkat et." };
    public static readonly string[] Story = {
        "İki bilet sattım. Askıda üç ıslak palto var.\nSon turu bitir, anahtarı kapının altından at.",
        "Dün gece kabinde yalnızdın. Ses kaydında biri seninle aynı anda nefes alıyor.",
        "Santral 1998'de söküldü. Bu gece içeriden ararlarsa sakın cevap verme." };
    public static readonly string[] Clues = { "Ece kilit sesine irkiliyor.", "Mert aynadan ses geldiğini söylüyor.", "Islak teller başlarının üstünde." };

    public MisafirKural(Func<int, int> rand) { this.rand = rand; }

    // Gece hedefleri. Benzetimle ayarlandı: iyi oynayan biri 1. geceyi ~%95, 2. geceyi ~%70, 3. geceyi ~%40 geçer.
    public static readonly int[] Goals = { 600, 880, 1150 };
    public int Goal => Goals[Math.Max(1, Math.Min(3, night)) - 1];
    public bool Donuk => bitis > 0;
    public bool CanRevive => page == Kayip && !revived && (lossKind == KayipPanik || lossKind == KayipIhlal);
    public int DogruHat => ghost < 0 ? -1 : (ghost + mode * 2) % 4;
    public bool EfektHazir => page == Oyun && !Donuk && cd <= 0 && cam == room && ghost < 0 && gecis <= 0;

    void Ses(int i) { Sesler.Add(i); }
    static float Max(float a, float b) { return a > b ? a : b; }

    public void Begin()
    {
        room = 0; score = 0; panic = 8; chain = 0; miss = 0; time = 0;
        revived = false; lossKind = KayipYok; fade = 0; bitis = 0; pop = 0; shot = -1;
        StartRoom();
        Ses(SesStatik);
    }

    void StartRoom()
    {
        cam = room; clock = 0; ghost = -1; cd = 0; fx = 0; events = 0; used = -1; found = false; signal = 0;
        next = 7 + rand(4); page = Oyun; gecis = GecisSuresi;
        note = Clues[room]; target = 0.32f + rand(37) / 100f; width = 0.115f - 0.012f * night;
    }

    public void Pause() { if (page == Oyun) page = Duraklat; }
    public void Resume() { if (page == Duraklat) page = Oyun; }

    // Oyuncu kamera değiştirir. Otomatik geri dönüşlerde ses çalmaz.
    public bool SetCam(int j)
    {
        if (page != Oyun || Donuk || j == cam || j < 0 || j > 3) return false;
        cam = j;
        if (ghost >= 0 && cam == ghost) found = true;
        Ses(SesStatik);
        return true;
    }

    public void Tick(float dt)
    {
        if (page == Telefon)
        {
            zil -= dt;
            if (zil <= 0) { Ses(SesTelefon); zil = ZilAraligi; }
            return;
        }
        if (page != Oyun) return;
        time += dt; clock += dt;
        cd = Max(0, cd - dt); fx = Max(0, fx - dt); fade = Max(0, fade - dt); gecis = Max(0, gecis - dt); pop = Max(0, pop - dt);
        pos = 0.5f + 0.49f * (float)Math.Sin(clock * (1.65f + night * 0.28f));

        if (Donuk)
        {
            bitis -= dt;
            if (bitis <= 0) { bitis = 0; Bitir(bekleyenSon, bekleyenTur); }
            return;
        }

        if (ghost < 0 && clock >= next && events < night)
        {
            events++; found = false; ghost = (room + 1 + rand(3)) % 4;
            mode = night == 1 ? 0 : night == 2 ? 1 : rand(2);
            alarmMax = 10 - night; alarm = alarmMax; signal = mode; hayaletSure = 0;
            Ses(SesTelefon);
            note = "Giriş sayacı  •  3 kişi. Duvaklıyı bul.";
            if (cam == ghost) found = true;
        }
        if (ghost >= 0)
        {
            alarm -= dt; hayaletSure += dt;
            if (alarm <= 0)
            {
                signal = 0; miss++; ghost = -1; panic += 25; chain = 0; next = clock + 6; fade = KorkuSuresi; cam = room;
                Ses(SesIhlal);
                note = "Kabin kapısında ıslak bir el izi var.";
                if (miss >= 2) { fade = BitisGecikme; Son("İçeri girdi. Vardiya defterindeki son imza senin. Tarih 1998.", KayipIhlal); return; }
            }
            // Çift zil: ters kayıtta ikinci zil hayalet belirdikten 0.75 sn sonra çalar (yanlış kesmeler bunu kaydırmaz).
            else if (signal == 1 && hayaletSure >= 0.75f) { Ses(SesTelefon); signal = 0; }
        }
        else panic = Max(0, panic - dt * PanikAzalma);

        if (panic >= 100) { Son("Ziyaretçiler acil çıkışı kullandı. İçeriden hâlâ iki kişi yardım istiyor.", KayipPanik); return; }

        if (clock >= OdaSuresi && ghost < 0 && events >= night)
        {
            room++;
            if (room < 3) { StartRoom(); Ses(SesOnay); }
            else { page = Telefon; zil = ZilAraligi; Ses(SesTelefon); }
        }
    }

    public bool Effect(int i)
    {
        if (!EfektHazir || i < 0 || i > 3) return false;
        Ses(SesKapi + i);
        shot = i; fx = EfektSuresi; cd = EfektBekleme;
        bool good = Math.Abs(pos - target) <= width;
        bool fresh = used != i;
        chain = good && fresh ? Math.Min(5, chain + 1) : 0;
        int gain = good ? (fresh ? 40 + chain * 8 + (i == room ? 22 : 0) : 12) : 4;
        score += gain; panic += fresh ? (good ? 16 : 9) : 21;
        note = (!fresh ? "Alıştılar" : good ? (i == room ? "Zayıf noktayı buldun" : "Tam zamanında") : "Zamanlama kaçtı") + "   +" + gain;
        popText = "+" + gain; pop = 0.9f;
        used = i; target = 0.2f + rand(61) / 100f;
        if (panic >= 100) Son("Panik sınırı aşıldı. Tur iptal edildi. Çıkışta üç gölge saydın.", KayipPanik);
        return true;
    }

    public void Cut()
    {
        if (page != Oyun || Donuk || ghost < 0) return;
        if (!found) { note = "Önce kameraları tara. Kadını bul."; Ses(SesTik); return; }
        if (cam == DogruHat)
        {
            ghost = -1; signal = 0; next = clock + 4 + rand(3); score += 60; cam = room;
            Ses(SesOnay);
            note = "Hat temiz   +60    /    Gösteriye dön.";
            popText = "+60"; pop = 0.9f;
        }
        else { alarm -= 2; Ses(SesHata); note = "Yanlış hat. İki saniye kaybettin."; }
    }

    // Telefon ekranı: ahizeyi kaldırmak hikâye sonudur.
    public void PickUp() { if (page == Telefon) Bitir("Kendi sesin teşekkür ediyor. Ekranda kabinden çıkışını izliyorsun. Ama hâlâ oturuyorsun.", KayipHikaye); }

    public void Settle()
    {
        if (page != Telefon) return;
        if (score < Goal) { Bitir("Gösteri puanın yetersiz. İki müşteri de ücret iadesi istedi.", KayipPuan); return; }
        if (night >= unlock) unlock = Math.Min(3, night + 1);
        if (score > best) best = score;
        kaydet = true; page = Basari; lossKind = KayipYok;
        Ses(SesOnay);
        ending = night == 3 ? "Kayıt silindi. Sabah ekip odayı boş buldu. Dışarıdaki kamera seni ilk kez canlı gösteriyor."
                            : "İkisi de çıktı. Üçüncü biletin üzerinde yarınki vardiyanın saati yazıyor.";
    }

    // Oyun içinde biten turlar kısa bir sahneden sonra sonuç ekranına geçer, böylece sesler üst üste binmez.
    void Son(string line, int kind)
    {
        bekleyenSon = line; bekleyenTur = kind; bitis = BitisGecikme; ghost = -1; signal = 0;
    }

    void Bitir(string line, int kind)
    {
        ending = line; lossKind = kind; page = Kayip; bitis = 0;
        Ses(SesKapanis);
    }

    // Ödüllü reklam veya reklamsız paket sonrası aynı odadan devam.
    public bool Revive()
    {
        if (!CanRevive) return false;
        revived = true; page = Oyun; panic = 40; if (miss >= 2) miss = 1;
        ghost = -1; next = clock + 5; fade = 0; fx = 0; cd = 0; chain = 0; used = -1; cam = room; bitis = 0;
        gecis = GecisSuresi; lossKind = KayipYok;
        Ses(SesOnay);
        note = "İkinci şans. Hat yeniden bağlandı.";
        return true;
    }

    public void NextOrRetry()
    {
        if (page == Basari && night < 3) night++;
        page = Brifing;
    }
}
