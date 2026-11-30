// Tek tıkla mobil yayın ayarları: menü "Dededen Kalma/Mobil ayarlarını uygula".
// Android: IL2CPP + ARM64 (Google Play şartı), min API 24, yatay ekran. iOS: yatay ekran, min iOS 13.
using UnityEditor;
using System.IO;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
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

            EnsureBootScene();
            Debug.Log("[DededenKalma] Mobil ayarlar uygulandı. Paket adı: " + PackageId + " (değiştirmek için Player Settings).");
        }
    
        const string ScenePath = "Assets/DededenKalma/Oyun.unity";

        /// <summary>Oyun kendini koddan kurar; derleme için içinde kamera olmayan boş bir sahne yeterli.</summary>
        static void EnsureBootScene()
        {
            if (!File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Telefona doğrudan kurulacak APK üretir (Masaüstü/DededenKalma.apk).</summary>
        [MenuItem("Dededen Kalma/Telefon için APK oluştur", false, 20)]
        public static void BuildApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUtility.DisplayDialog("Dededen Kalma", "Önce platform Android'e geçirilecek (birkaç dakika sürebilir).", "Tamam", "Vazgeç")) return;
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            Apply();
            EditorUserBuildSettings.buildAppBundle = false;
            string path = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "DededenKalma.apk");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = path, target = BuildTarget.Android, options = BuildOptions.None
            });
            EditorUserBuildSettings.buildAppBundle = true;
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[DededenKalma] APK hazır: " + path);
                EditorUtility.RevealInFinder(path);
            }
            else Debug.LogError("[DededenKalma] APK oluşturulamadı: " + report.summary.result + " (Console'daki kırmızı hatalara bak)");
        }
    }
}
