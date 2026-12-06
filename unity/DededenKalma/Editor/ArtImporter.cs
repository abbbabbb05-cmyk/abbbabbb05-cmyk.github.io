// Resources/Art altına konan görsellerin içe aktarma ayarlarını otomatik yapar:
// şeffaflık, kesik (cutout) kenarlarının uzakta incelmemesi için mipmap kapsama koruması,
// mobil için uygun boyut ve sıkıştırma. Böylece ChatGPT görselini klasöre atmanız yeterli.
using UnityEditor;
using UnityEngine;

namespace DededenKalma.EditorTools
{
    public sealed class ArtImporter : AssetPostprocessor
    {
        const string ArtRoot = "/DededenKalma/Resources/Art/";

        void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains(ArtRoot)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = !path.Contains("/Art/UI/");
            ti.mipMapsPreserveCoverage = true;
            ti.alphaTestReferenceValue = 0.5f;
            ti.wrapMode = path.Contains("/Art/Ground/") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 2;
            ti.npotScale = TextureImporterNPOTScale.None;
            // Hayvan/karakter/zemin görselleri okunabilir olmalı: şeffaf kenar kırpma ve zemin karışımı için.
            ti.isReadable = path.Contains("/Art/Animals/") || path.Contains("/Art/Characters/") || path.Contains("/Art/Ground/") || path.Contains("/Art/Buildings/") || path.Contains("/Art/Props/");
            ti.maxTextureSize = path.Contains("/Art/UI/") ? 1024 : 2048;
            ti.textureCompression = TextureImporterCompression.Compressed;

            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = ti.maxTextureSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(android);

            var ios = ti.GetPlatformTextureSettings("iPhone");
            ios.overridden = true;
            ios.maxTextureSize = ti.maxTextureSize;
            ios.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(ios);
        }
    }

    public static class DededenKalmaMenu
    {
        [MenuItem("Dededen Kalma/Kayıt klasörünü aç")]
        static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        [MenuItem("Dededen Kalma/Oyunu sıfırla (yeni oyun)", false, 0)]
        static void ResetGame()
        {
            if (!EditorUtility.DisplayDialog("Dededen Kalma", "Oyun sıfırlansın mı? Bütün ilerleme silinir.", "Sıfırla", "Vazgeç")) return;
            if (Application.isPlaying && GameApp.Instance != null)
            {
                GameApp.Instance.NewGame();   // oyun açıkken anında yeni oyun
                Debug.Log("[DededenKalma] Oyun sıfırlandı.");
                return;
            }
            SaveSystem.Delete();
            PlayerPrefs.DeleteKey("dk.firstrun");
            Debug.Log("[DededenKalma] Kayıt silindi. Play'e basınca yeni oyun başlar.");
        }

        [MenuItem("Dededen Kalma/Görselleri yeniden içe aktar")]
        static void ReimportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/DededenKalma/Resources/Art" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            Debug.Log("[DededenKalma] Görseller yeniden içe aktarıldı.");
        }
    }
}
