// ECHO SHIFT - Reklam sistemi.
//
// KURULUM (detay: docs/KURULUM.md):
//  1) Google Mobile Ads Unity eklentisini kur.
//  2) Player Settings > Scripting Define Symbols: ECHO_ADMOB ekle.
//  3) Aşağıdaki gerçek reklam birimi ID'lerini yayından önce doldur. Geliştirirken TEST ID'leri kullanılır.
//
// YERLEŞİM KURALLARI AdPolicy içinde. Banner YOK (bulmaca oyununda alan kaplar, az kazandırır).
using System;
using UnityEngine;
#if ECHO_ADMOB
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace EchoShift.Services
{
    public static class AdIds
    {
        // Gerçek ID'ler (AdMob panelinden). Boş kalırsa test ID'leri kullanılır.
        public const string AndroidRewarded = "";
        public const string AndroidInterstitial = "";
        public const string IosRewarded = "";
        public const string IosInterstitial = "";

        // Google'ın resmi test birimleri
        const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        const string TestAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        const string TestIosRewarded = "ca-app-pub-3940256099942544/1712485313";
        const string TestIosInterstitial = "ca-app-pub-3940256099942544/4411468910";

        static bool UseTest { get { return Debug.isDebugBuild; } }

        public static string Rewarded
        {
            get
            {
#if UNITY_IOS
                return UseTest || IosRewarded == "" ? TestIosRewarded : IosRewarded;
#else
                return UseTest || AndroidRewarded == "" ? TestAndroidRewarded : AndroidRewarded;
#endif
            }
        }

        public static string Interstitial
        {
            get
            {
#if UNITY_IOS
                return UseTest || IosInterstitial == "" ? TestIosInterstitial : IosInterstitial;
#else
                return UseTest || AndroidInterstitial == "" ? TestAndroidInterstitial : AndroidInterstitial;
#endif
            }
        }
    }

    public interface IAdService
    {
        void Init(Action done);
        bool RewardedReady { get; }
        bool InterstitialReady { get; }
        /// <summary>onResult(true) sadece kullanıcı ödülü hak ettiyse. Her zaman ana thread'de çağrılır.</summary>
        void ShowRewarded(Action<bool> onResult);
        void ShowInterstitial(Action onClosed);
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions();
    }

    /// <summary>Reklam yerleşim kuralları. Sayılar BAŞLANGIÇ değerleridir; AdMob verisine göre ayarla.</summary>
    public static class AdPolicy
    {
        public const int FirstInterstitialAfterLevel = 4;   // ilk 4 bölüm reklamsız (öğrenme)
        public const int LevelsBetweenInterstitials = 2;    // en az 2 bölümde bir
        public const float MinSecondsBetween = 150f;        // iki geçiş reklamı arası en az 2.5 dk
        public const float QuietAfterRewarded = 90f;        // ödüllü izlediyse 90 sn geçiş yok
        public const float MinSessionSeconds = 180f;        // oturumun ilk 3 dk'sı geçiş yok

        static float _lastInterstitial = -9999f;
        static float _lastRewarded = -9999f;

        public static void MarkRewarded() { _lastRewarded = Time.realtimeSinceStartup; }

        /// <summary>SADECE "Sonraki bölüm"e basınca sorulur. Kayıp/tekrar anında asla.</summary>
        public static bool ShouldShowInterstitial(int completedLevel, bool adsRemoved, int levelsSince)
        {
            if (adsRemoved) return false;
            float now = Time.realtimeSinceStartup;
            if (completedLevel < FirstInterstitialAfterLevel) return false;
            if (levelsSince < LevelsBetweenInterstitials) return false;
            if (now < MinSessionSeconds) return false;
            if (now - _lastInterstitial < MinSecondsBetween) return false;
            if (now - _lastRewarded < QuietAfterRewarded) return false;
            return true;
        }

        public static void MarkInterstitial() { _lastInterstitial = Time.realtimeSinceStartup; }
    }

    public static class Ads
    {
        public static IAdService Service { get; private set; }

        public static void Create(MonoBehaviour host)
        {
#if ECHO_ADMOB && !UNITY_EDITOR
            Service = new AdMobService();
#else
            Service = new SimulatedAdService(host);
#endif
        }
    }

    /// <summary>Editörde ve AdMob kurulmadan: sahte reklam (1.2 sn sonra ödül). Yayın derlemesinde ödüllü buton "hazır değil" olur.</summary>
    public sealed class SimulatedAdService : IAdService
    {
        readonly MonoBehaviour _host;
        public SimulatedAdService(MonoBehaviour host) { _host = host; }
        bool Enabled { get { return Application.isEditor || Debug.isDebugBuild; } }
        public void Init(Action done) { if (done != null) done(); }
        public bool RewardedReady { get { return Enabled; } }
        public bool InterstitialReady { get { return Enabled; } }
        public bool PrivacyOptionsRequired { get { return false; } }
        public void ShowPrivacyOptions() { }

        public void ShowRewarded(Action<bool> onResult)
        {
            Debug.Log("[EchoShift] (Sahte) ödüllü reklam gösteriliyor");
            _host.StartCoroutine(Wait(1.2f, () => { if (onResult != null) onResult(Enabled); }));
        }

        public void ShowInterstitial(Action onClosed)
        {
            Debug.Log("[EchoShift] (Sahte) geçiş reklamı gösteriliyor");
            _host.StartCoroutine(Wait(0.8f, onClosed));
        }

        static System.Collections.IEnumerator Wait(float s, Action a)
        {
            yield return new WaitForSecondsRealtime(s);
            if (a != null) a();
        }
    }

#if ECHO_ADMOB
    /// <summary>Google Mobile Ads (v9+) + UMP onay formu (GDPR ve iOS ATT açıklaması AdMob panelinden).</summary>
    public sealed class AdMobService : IAdService
    {
        RewardedAd _rewarded;
        InterstitialAd _interstitial;
        bool _ready;
        int _rewardRetry, _interRetry;

        public void Init(Action done)
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            var request = new ConsentRequestParameters();
            ConsentInformation.Update(request, updateError =>
            {
                if (updateError != null) Debug.LogWarning("[EchoShift] UMP: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("[EchoShift] UMP form: " + formError.Message);
                    if (ConsentInformation.CanRequestAds()) StartSdk(done);
                    else if (done != null) done();
                });
            });
        }

        void StartSdk(Action done)
        {
            if (_ready) { if (done != null) done(); return; }
            MobileAds.Initialize(status =>
            {
                _ready = true;
                LoadRewarded();
                LoadInterstitial();
                if (done != null) done();
            });
        }

        public bool PrivacyOptionsRequired
        {
            get { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
        }

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(err =>
            {
                if (err != null) Debug.LogWarning("[EchoShift] Gizlilik formu: " + err.Message);
                if (ConsentInformation.CanRequestAds()) StartSdk(null);
            });
        }

        public bool RewardedReady { get { return _rewarded != null && _rewarded.CanShowAd(); } }
        public bool InterstitialReady { get { return _interstitial != null && _interstitial.CanShowAd(); } }

        void LoadRewarded()
        {
            if (!_ready) return;
            if (_rewarded != null) { _rewarded.Destroy(); _rewarded = null; }
            RewardedAd.Load(AdIds.Rewarded, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    _rewardRetry++;
                    float wait = Mathf.Min(64f, Mathf.Pow(2f, _rewardRetry));
                    EchoShift.Game.App.Instance.Later(wait, LoadRewarded);
                    return;
                }
                _rewardRetry = 0;
                _rewarded = ad;
            });
        }

        void LoadInterstitial()
        {
            if (!_ready) return;
            if (_interstitial != null) { _interstitial.Destroy(); _interstitial = null; }
            InterstitialAd.Load(AdIds.Interstitial, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    _interRetry++;
                    float wait = Mathf.Min(64f, Mathf.Pow(2f, _interRetry));
                    EchoShift.Game.App.Instance.Later(wait, LoadInterstitial);
                    return;
                }
                _interRetry = 0;
                _interstitial = ad;
            });
        }

        public void ShowRewarded(Action<bool> onResult)
        {
            if (!RewardedReady) { if (onResult != null) onResult(false); return; }
            bool earned = false;
            var ad = _rewarded;
            _rewarded = null;
            ad.OnAdFullScreenContentClosed += () =>
            {
                ad.Destroy();
                LoadRewarded();
                if (onResult != null) onResult(earned);
            };
            ad.OnAdFullScreenContentFailed += err =>
            {
                ad.Destroy();
                LoadRewarded();
                if (onResult != null) onResult(false);
            };
            ad.Show(reward => { earned = true; });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!InterstitialReady) { if (onClosed != null) onClosed(); return; }
            var ad = _interstitial;
            _interstitial = null;
            ad.OnAdFullScreenContentClosed += () => { ad.Destroy(); LoadInterstitial(); if (onClosed != null) onClosed(); };
            ad.OnAdFullScreenContentFailed += err => { ad.Destroy(); LoadInterstitial(); if (onClosed != null) onClosed(); };
            ad.Show();
        }
    }
#endif
}
