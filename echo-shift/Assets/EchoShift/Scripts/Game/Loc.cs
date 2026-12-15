// ECHO SHIFT - Türkçe / İngilizce metinler.
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.Game
{
    public static class Loc
    {
        public static bool Tr { get; private set; }

        public static void Init()
        {
            string l = SaveSystem.Data.Lang;
            if (string.IsNullOrEmpty(l)) Tr = Application.systemLanguage == SystemLanguage.Turkish;
            else Tr = l == "tr";
        }

        public static void Set(bool tr)
        {
            Tr = tr;
            SaveSystem.Data.Lang = tr ? "tr" : "en";
            SaveSystem.Save();
        }

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "play", new[] { "OYNA", "PLAY" } },
            { "tagline", new[] { "Çaldığın her saniye, yeni bir sen.", "Every second you steal is a new you." } },
            { "levels", new[] { "BÖLÜMLER", "LEVELS" } },
            { "settings", new[] { "AYARLAR", "SETTINGS" } },
            { "shop", new[] { "MAĞAZA", "SHOP" } },
            { "back", new[] { "GERİ", "BACK" } },
            { "sound", new[] { "Ses efektleri", "Sound effects" } },
            { "music", new[] { "Müzik", "Music" } },
            { "haptics", new[] { "Titreşim", "Vibration" } },
            { "language", new[] { "Dil", "Language" } },
            { "on", new[] { "AÇIK", "ON" } },
            { "off", new[] { "KAPALI", "OFF" } },
            { "privacy", new[] { "Gizlilik seçenekleri", "Privacy options" } },
            { "restore", new[] { "Satın alımları geri yükle", "Restore purchases" } },
            { "round", new[] { "HAYAT", "LIFE" } },
            { "future", new[] { "GELECEK", "FUTURE" } },
            { "sec", new[] { "sn", "s" } },
            { "echo", new[] { "YANKI", "ECHO" } },
            { "undo", new[] { "GERİ AL", "UNDO" } },
            { "retry", new[] { "TEKRAR", "RETRY" } },
            { "hint", new[] { "İPUCU", "HINT" } },
            { "tapToStart", new[] { "Başlamak için bir kareye dokun", "Tap a tile to begin" } },
            { "paradox", new[] { "PARADOKS!", "PARADOX!" } },
            { "paradoxSub", new[] { "Geçmişini bozdun. Hayat geri sarılıyor...", "You broke your past. Rewinding life..." } },
            { "fell", new[] { "DÜŞTÜN!", "YOU FELL!" } },
            { "outOfTime", new[] { "ZAMAN TÜKENDİ", "OUT OF TIME" } },
            { "outOfTimeSub", new[] { "Yeni bir hayat için önce zaman çal.", "Steal time first to earn a new life." } },
            { "secondChance", new[] { "+5 SN  (Reklam)", "+5 SEC  (Ad)" } },
            { "secondChanceFree", new[] { "+5 SN", "+5 SEC" } },
            { "restartLevel", new[] { "BÖLÜMÜ BAŞTAN", "RESTART LEVEL" } },
            { "restartLife", new[] { "HAYATI TEKRARLA", "RETRY LIFE" } },
            { "complete", new[] { "BÖLÜM TAMAM!", "LEVEL CLEAR!" } },
            { "next", new[] { "SONRAKİ", "NEXT" } },
            { "replay", new[] { "TEKRAR İZLE", "WATCH REPLAY" } },
            { "menu", new[] { "MENÜ", "MENU" } },
            { "paused", new[] { "DURAKLATILDI", "PAUSED" } },
            { "resume", new[] { "DEVAM", "RESUME" } },
            { "hintAd", new[] { "İpucu için kısa bir reklam izle?", "Watch a short ad for a hint?" } },
            { "watch", new[] { "İZLE", "WATCH" } },
            { "cancel", new[] { "VAZGEÇ", "CANCEL" } },
            { "adNotReady", new[] { "Reklam hazır değil, biraz sonra dene.", "Ad not ready, try again soon." } },
            { "noAds", new[] { "Reklamları Kaldır", "Remove Ads" } },
            { "noAdsDesc", new[] { "Geçiş reklamı yok. İpucu ve +5 sn reklamsız.", "No interstitials. Hints and +5s without ads." } },
            { "supporter", new[] { "Zaman Ustası Paketi", "Time Master Pack" } },
            { "supporterDesc", new[] { "Reklamsız + 3 özel kostüm + geliştiriciye destek.", "Ad-free + 3 exclusive skins + support the dev." } },
            { "owned", new[] { "SAHİPSİN", "OWNED" } },
            { "shopSoon", new[] { "Mağaza bu sürümde kapalı.", "Store is disabled in this build." } },
            { "thanks", new[] { "Teşekkürler!", "Thank you!" } },
            { "stars", new[] { "Yıldız", "Stars" } },
            { "skins", new[] { "KOSTÜMLER", "SKINS" } },
            { "locked", new[] { "KİLİTLİ", "LOCKED" } },
            { "starsNeeded", new[] { "{0} yıldız gerekli", "{0} stars needed" } },
            { "lifeLeft", new[] { "Yankı hakkı", "Echoes left" } },
            { "demoEnd", new[] { "Prototip bitti! Yeni dünyalar yakında.", "Prototype complete! New worlds soon." } },
        };

        public static string Get(string key)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            return Tr ? v[0] : v[1];
        }

        public static string F(string key, object a) { return string.Format(Get(key), a); }
    }
}
