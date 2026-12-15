// ECHO SHIFT - Uygulama içi satın alma.
//
// ÜRÜNLER (Google Play Console + App Store Connect'te AYNI ID ile oluştur):
//   com.numangames.echoshift.noads      Kalıcı (non-consumable)  önerilen: 2,99 $
//   com.numangames.echoshift.supporter  Kalıcı (non-consumable)  önerilen: 4,99 $  (reklamsız + 3 kostüm)
//
// KURULUM: Package Manager > In-App Purchasing 4.12.x  +  Scripting Define Symbols: ECHO_IAP
// Kurulmadan: editörde satın alma simüle edilir, yayın derlemesinde mağaza "kapalı" görünür.
using System;
using UnityEngine;
#if ECHO_IAP
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace EchoShift.Services
{
    public static class ProductIds
    {
        public const string NoAds = "com.numangames.echoshift.noads";
        public const string Supporter = "com.numangames.echoshift.supporter";
    }

    public static class Purchases
    {
        public static event Action<string> OnPurchased;   // ürün id
        public static bool Available { get; private set; }

#if ECHO_IAP && !UNITY_EDITOR
        static IapStore _store;
#endif

        public static void Init()
        {
#if ECHO_IAP && !UNITY_EDITOR
            _store = new IapStore();
            _store.Init();
#else
            Available = Application.isEditor;
#endif
        }

        public static string Price(string id, string fallback)
        {
#if ECHO_IAP && !UNITY_EDITOR
            if (_store != null) { var p = _store.Price(id); if (!string.IsNullOrEmpty(p)) return p; }
#endif
            return fallback;
        }

        public static void Buy(string id, Action<bool> done)
        {
#if ECHO_IAP && !UNITY_EDITOR
            if (_store == null || !Available) { if (done != null) done(false); return; }
            _store.Buy(id, done);
#else
            if (!Application.isEditor) { if (done != null) done(false); return; }
            Debug.Log("[EchoShift] (Editör) satın alındı: " + id);
            Grant(id);
            if (done != null) done(true);
#endif
        }

        public static void Restore(Action<bool> done)
        {
#if ECHO_IAP && !UNITY_EDITOR
            if (_store == null) { if (done != null) done(false); return; }
            _store.Restore(done);
#else
            if (done != null) done(Application.isEditor);
#endif
        }

        internal static void SetAvailable(bool v) { Available = v; }

        internal static void Grant(string id)
        {
            var d = EchoShift.Game.SaveSystem.Data;
            if (id == ProductIds.NoAds) d.NoAds = true;
            else if (id == ProductIds.Supporter) { d.Supporter = true; d.NoAds = true; }
            EchoShift.Game.SaveSystem.Save();
            if (OnPurchased != null) OnPurchased(id);
        }
    }

#if ECHO_IAP
    /// <summary>Unity IAP 4.x (IDetailedStoreListener).</summary>
    sealed class IapStore : IDetailedStoreListener
    {
        IStoreController _controller;
        IExtensionProvider _ext;
        Action<bool> _pending;

        public void Init()
        {
            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            builder.AddProduct(ProductIds.NoAds, ProductType.NonConsumable);
            builder.AddProduct(ProductIds.Supporter, ProductType.NonConsumable);
            UnityPurchasing.Initialize(this, builder);
        }

        public string Price(string id)
        {
            if (_controller == null) return null;
            var p = _controller.products.WithID(id);
            return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : null;
        }

        public void Buy(string id, Action<bool> done)
        {
            if (_controller == null) { if (done != null) done(false); return; }
            _pending = done;
            _controller.InitiatePurchase(id);
        }

        public void Restore(Action<bool> done)
        {
            if (_ext == null) { if (done != null) done(false); return; }
#if UNITY_IOS
            _ext.GetExtension<IAppleExtensions>().RestoreTransactions((ok, msg) => { if (done != null) done(ok); });
#else
            // Google Play kalıcı ürünleri başlatmada otomatik geri yükler (ProcessPurchase tekrar çağrılır).
            if (done != null) done(true);
#endif
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _controller = controller;
            _ext = extensions;
            Purchases.SetAvailable(true);
            foreach (var p in controller.products.all)
                if (p.hasReceipt) Purchases.Grant(p.definition.id);
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogWarning("[EchoShift] IAP başlatılamadı: " + error);
            Purchases.SetAvailable(false);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogWarning("[EchoShift] IAP başlatılamadı: " + error + " " + message);
            Purchases.SetAvailable(false);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            Purchases.Grant(e.purchasedProduct.definition.id);
            var cb = _pending; _pending = null;
            if (cb != null) cb(true);
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            var cb = _pending; _pending = null;
            if (cb != null) cb(false);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            var cb = _pending; _pending = null;
            if (cb != null) cb(false);
        }
    }
#endif
}
