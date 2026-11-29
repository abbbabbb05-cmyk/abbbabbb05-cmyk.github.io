// Kayıt: Application.persistentDataPath/kayit.json. Önce geçici dosyaya yazılır, sonra yerine taşınır
// (yazma sırasında uygulama kapanırsa kayıt bozulmaz). Bir önceki kayıt .bak olarak tutulur.
using System;
using System.IO;
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public static class SaveSystem
    {
        static string Dir => Application.persistentDataPath;
        static string MainPath => Path.Combine(Dir, "kayit.json");
        static string BackupPath => Path.Combine(Dir, "kayit.bak");
        static string TempPath => Path.Combine(Dir, "kayit.tmp");

        public static bool Exists => File.Exists(MainPath) || File.Exists(BackupPath);

        public static GameState Load()
        {
            var s = TryRead(MainPath) ?? TryRead(BackupPath);
            if (s != null) new Simulation(s).Repair();
            return s;
        }

        static GameState TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var s = JsonUtility.FromJson<GameState>(json);
                if (s == null || s.day < 1) return null;
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DededenKalma] Kayıt okunamadı (" + Path.GetFileName(path) + "): " + e.Message);
                return null;
            }
        }

        public static bool Save(GameState s)
        {
            try
            {
                var json = JsonUtility.ToJson(s);
                File.WriteAllText(TempPath, json);
                if (File.Exists(MainPath))
                {
                    if (File.Exists(BackupPath)) File.Delete(BackupPath);
                    File.Move(MainPath, BackupPath);
                }
                File.Move(TempPath, MainPath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DededenKalma] Kayıt yazılamadı: " + e.Message);
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(MainPath)) File.Delete(MainPath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                if (File.Exists(TempPath)) File.Delete(TempPath);
            }
            catch (Exception e) { Debug.LogWarning("[DededenKalma] Kayıt silinemedi: " + e.Message); }
        }
    }

    /// <summary>Oyuncu ayarları (PlayerPrefs).</summary>
    public static class Settings
    {
        const string LangKey = "dk.lang", FpsKey = "dk.fps", ShadowKey = "dk.shadows";

        public static Lang Language
        {
            get
            {
                if (PlayerPrefs.HasKey(LangKey)) return (Lang)Mathf.Clamp(PlayerPrefs.GetInt(LangKey), 0, 1);
                return Application.systemLanguage == SystemLanguage.Turkish ? Lang.Tr : Lang.En;
            }
            set { PlayerPrefs.SetInt(LangKey, (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Kare hızı hedefi: 30 (pil dostu) veya 60 (akıcı).</summary>
        public static int TargetFps
        {
            get => PlayerPrefs.GetInt(FpsKey, 60) == 30 ? 30 : 60;
            set { PlayerPrefs.SetInt(FpsKey, value == 30 ? 30 : 60); PlayerPrefs.Save(); Apply(); }
        }

        public static bool Shadows
        {
            get => PlayerPrefs.GetInt(ShadowKey, 1) == 1;
            set { PlayerPrefs.SetInt(ShadowKey, value ? 1 : 0); PlayerPrefs.Save(); Apply(); }
        }

        public static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
#if UNITY_2023_1_OR_NEWER
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
#else
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>())
#endif
                if (l.type == LightType.Directional) l.shadows = Shadows ? LightShadows.Soft : LightShadows.None;
        }
    }
}
