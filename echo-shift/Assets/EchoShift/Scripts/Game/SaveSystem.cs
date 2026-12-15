// ECHO SHIFT - Otomatik kayıt (PlayerPrefs + JSON). İnternet gerekmez.
using System;
using UnityEngine;

namespace EchoShift.Game
{
    [Serializable]
    public sealed class SaveData
    {
        public int Version = 1;
        public int Unlocked = 1;                 // açık olan en yüksek bölüm
        public int[] Stars = new int[64];
        public bool Sfx = true, Music = true, Haptics = true;
        public string Lang = "";                 // "" => cihaz dili
        public bool NoAds;                       // "Reklamları Kaldır" satın alındı
        public bool Supporter;                   // "Zaman Ustası Paketi" satın alındı
        public int FreeHintsLeft = 3;            // ilk 3 ipucu reklamsız
        public int Skin;                         // seçili kostüm
        public int LevelsSinceInterstitial;
        public long FirstLaunchUnix;
    }

    public static class SaveSystem
    {
        const string Key = "echoshift.save.v1";
        public static SaveData Data { get; private set; }

        public static void Load()
        {
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                Data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EchoShift] Kayıt okunamadı, sıfırlanıyor: " + e.Message);
                Data = null;
            }
            if (Data == null) Data = new SaveData();
            if (Data.Stars == null || Data.Stars.Length < 64)
            {
                var s = new int[64];
                if (Data.Stars != null) Array.Copy(Data.Stars, s, Mathf.Min(Data.Stars.Length, 64));
                Data.Stars = s;
            }
            if (Data.FirstLaunchUnix == 0) { Data.FirstLaunchUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); Save(); }
        }

        public static void Save()
        {
            if (Data == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static int TotalStars()
        {
            int t = 0;
            foreach (var s in Data.Stars) t += s;
            return t;
        }

        public static bool AdsRemoved { get { return Data.NoAds || Data.Supporter; } }
    }
}
