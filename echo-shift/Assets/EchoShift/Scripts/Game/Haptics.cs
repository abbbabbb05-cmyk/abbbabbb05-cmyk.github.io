// ECHO SHIFT - Titreşim. Android'de kısa ve ölçülü (ms), iOS'ta sadece önemli anlarda.
using UnityEngine;

namespace EchoShift.Game
{
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static bool _init;

        static AndroidJavaObject Vibrator
        {
            get
            {
                if (_init) return _vibrator;
                _init = true;
                try
                {
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                catch (System.Exception e) { Debug.LogWarning("[EchoShift] Titreşim yok: " + e.Message); }
                return _vibrator;
            }
        }

        // Unity'nin VIBRATE iznini manifest'e eklemesi için Handheld.Vibrate kodda bulunmalı.
        public static void FullBuzz() { Handheld.Vibrate(); }
#endif

        /// <summary>light: 12ms, medium: 25ms, heavy: 45ms</summary>
        public static void Pulse(int ms)
        {
            if (SaveSystem.Data == null || !SaveSystem.Data.Haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { if (Vibrator != null) Vibrator.Call("vibrate", (long)ms); }
            catch (System.Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            if (ms >= 40) Handheld.Vibrate(); // iOS'ta tek titreşim tipi var: sadece güçlü anlarda
#endif
        }

        public static void Light() { Pulse(12); }
        public static void Medium() { Pulse(25); }
        public static void Heavy() { Pulse(45); }
    }
}
