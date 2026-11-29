// Telefona özel çalışma zamanı ayarları:
// - Zayıf cihazı tanıyıp ilk açılışta 30 FPS ve gölgesiz başlar (ayarlardan değiştirilebilir)
// - Android geri tuşu: açık paneli kapatır; panel yoksa iki kez basınca çıkar
// - Ekran kararmasın diye oyun sırasında uyku süresi sistemde kalır, pil için 30 FPS seçeneği var
using UnityEngine;
#if DK_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DededenKalma
{
    public static class MobileRuntime
    {
        const string FirstRunKey = "dk.firstrun";

        public static bool IsLowEnd =>
            Application.isMobilePlatform && (SystemInfo.systemMemorySize < 3500 || SystemInfo.processorCount <= 4 || SystemInfo.graphicsMemorySize < 1024);

        /// <summary>İlk açılışta cihaza göre varsayılan kalite.</summary>
        public static void FirstRunDefaults()
        {
            if (PlayerPrefs.HasKey(FirstRunKey)) return;
            PlayerPrefs.SetInt(FirstRunKey, 1);
            if (IsLowEnd)
            {
                Settings.TargetFps = 30;
                Settings.Shadows = false;
            }
            PlayerPrefs.Save();
        }

        public static bool BackPressed()
        {
#if DK_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
