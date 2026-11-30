// Tek tıkla mobil yayın ayarları: menü "Dededen Kalma/Mobil ayarlarını uygula".
// Android: IL2CPP + ARM64 (Google Play şartı), min API 24, yatay ekran. iOS: yatay ekran, min iOS 13.
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace DededenKalma.EditorTools
{
    public static class MobileSetup
    {
        public const string PackageId = "com.dededenkalma.oyun";

        [MenuItem("Dededen Kalma/Mobil ayarlarını uygula")]
        public static void Apply()
        {
            PlayerSettings.productName = "Dededen Kalma";
            PlayerSettings.companyName = "Dededen Kalma";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;

#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, PackageId);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            EditorUserBuildSettings.buildAppBundle = true; // Google Play .aab ister

            // Uygulama simgesi (ChatGPT'den gelen 1024x1024 görsel)
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DededenKalma/Store/uygulama_simgesi.png");
            if (icon != null)
            {
#if UNITY_2021_2_OR_NEWER
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#else
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
#endif
            }

            Debug.Log("[DededenKalma] Mobil ayarlar uygulandı. Paket adı: " + PackageId + " (değiştirmek için Player Settings).");
        }
    }
}
