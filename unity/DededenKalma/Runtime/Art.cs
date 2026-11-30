// Görsel kütüphanesi: Resources/Art altındaki ChatGPT görsellerini yükler, yoksa yer tutucu üretir.
// Aynı doku için tek malzeme (material) paylaşılır → SRP Batcher ile az çizim maliyeti.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DededenKalma
{
    public static class Art
    {
        static Shader _shader;
        static bool _urp;
        static readonly Dictionary<Texture, Material> Materials = new Dictionary<Texture, Material>();
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        static Mesh _quadBottom;

        /// <summary>Kameraya bakan billboard dönüşü (kamera eğimi). CameraRig tarafından ayarlanır.</summary>
        public static Quaternion BillboardRotation = Quaternion.Euler(50f, 0f, 0f);

        public static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        public static readonly int MainTex = Shader.PropertyToID("_MainTex");
        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int Wind = Shader.PropertyToID("_Wind");
        public static readonly int Snow = Shader.PropertyToID("_Snow");
        public static readonly int Flash = Shader.PropertyToID("_Flash");
        public static readonly int Emission = Shader.PropertyToID("_Emission");
        public static readonly int Cutoff = Shader.PropertyToID("_Cutoff");

        public static bool IsUrp => _urp;

        public static void Init()
        {
            _urp = GraphicsSettings.currentRenderPipeline != null;
            _shader = Resources.Load<Shader>("Shaders/DK_SpriteLit");
            if (!_urp || _shader == null || !_shader.isSupported)
            {
                if (_urp) Debug.LogWarning("[DededenKalma] Özel shader desteklenmiyor, yedek shader kullanılıyor.");
                else Debug.LogWarning("[DededenKalma] URP etkin değil. Unity Hub'da 'Universal 3D' şablonuyla proje açın. Yedek shader kullanılıyor.");
                _shader = Shader.Find("Standard");
            }
        }

        static readonly Dictionary<Texture, Material> WindyMaterials = new Dictionary<Texture, Material>();

        public static Material MaterialFor(Texture tex, float wind = 0f)
        {
            var cache = wind > 0f ? WindyMaterials : Materials;
            Material m;
            if (cache.TryGetValue(tex, out m) && m != null) return m;
            m = CreateMaterial(tex, wind);
            cache[tex] = m;
            return m;
        }

        public static Material CreateMaterial(Texture tex, float wind)
        {
            var m = new Material(_shader) { name = "DK_" + (tex != null ? tex.name : "none"), enableInstancing = true };
            if (_shader.name == "Standard")
            {
                m.SetTexture(MainTex, tex);
                m.SetFloat("_Mode", 1f);
                m.SetFloat(Cutoff, 0.5f);
                m.SetFloat("_Glossiness", 0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                m.SetTexture(BaseMap, tex);
                m.SetFloat(Cutoff, 0.5f);
                m.SetFloat(Wind, wind);
            }
            return m;
        }

        /// <summary>Resources/Art/&lt;path&gt; dokusunu yükler; yoksa null.</summary>
        public static Texture2D Load(string path)
        {
            Texture2D t;
            if (Textures.TryGetValue(path, out t)) return t;
            t = Resources.Load<Texture2D>("Art/" + path);
            Textures[path] = t;
            return t;
        }

        /// <summary>Görsel varsa onu, yoksa üretilen yer tutucuyu döndürür ve önbelleğe alır.</summary>
        public static Texture2D LoadOr(string path, System.Func<Texture2D> placeholder)
        {
            var t = Load(path);
            if (t != null) return t;
            t = placeholder();
            Textures[path] = t;
            return t;
        }

        public static void ClearPlaceholder(string path) { Textures.Remove(path); }

        // ---------------------------------------------------------------- Dosya adları
        // Görsel dosya adları README'deki listeyle aynıdır.
        public static string BreedArtName(string breedId)
        {
            switch (breedId)
            {
                case "cow.yerli": return "inek_yerlikara";
                case "cow.dak": return "inek_dak";
                case "cow.jersey": return "inek_jersey";
                case "cow.simental": return "inek_simental";
                case "cow.holstein": return "inek_holstein";
                case "sheep.akkaraman": return "koyun_akkaraman";
                case "sheep.kivircik": return "koyun_kivircik";
                case "sheep.merinos": return "koyun_merinos";
                case "sheep.sakiz": return "koyun_sakiz";
                case "chicken.koy": return "tavuk_koy";
                case "chicken.atak": return "tavuk_ataks";
                case "chicken.lohmann": return "tavuk_lohmann";
                case "chicken.denizli": return "horoz_denizli";
                case "goose.yerli": return "kaz_yerli";
                case "goose.kars": return "kaz_kars";
                case "goose.embden": return "kaz_embden";
                case "goose.toulouse": return "kaz_toulouse";
                case "dog.sokak": return "kopek_sokak";
                case "dog.karabas": return "kopek_karabas";
                case "dog.akbas": return "kopek_akbas";
                case "dog.kangal": return "kopek_kangal";
            }
            return breedId.Replace('.', '_');
        }

        public static readonly string[] BarnArt = { "bina_ahir_harap", "bina_ahir_onarilmis", "bina_ahir_genis", "bina_ahir_modern" };
        public static readonly string[] CoopArt = { "bina_kumes_eski", "bina_kumes_saglam", "bina_kumes_buyuk" };

        // ---------------------------------------------------------------- Yardımcılar
        /// <summary>Dokunun şeffaf olmayan bölgesi (okunabilir değilse tamamı).</summary>
        public static Rect OpaqueRect(Texture2D tex)
        {
            if (tex == null) return new Rect(0, 0, 1, 1);
            if (!tex.isReadable) return new Rect(0, 0, tex.width, tex.height);
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height, minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                    if (px[row + x].a > 24)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            }
            if (maxX < 0) return new Rect(0, 0, w, h);
            return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>
        /// Işın, bir billboard görselinin dolu (şeffaf olmayan) kısmına mı denk geliyor? Dokunma hassasiyeti için:
        /// büyük bina görsellerinin boş köşelerine dokununca bina seçilmesin, karakter oraya yürüsün.
        /// Doku okunamıyorsa true döner.
        /// </summary>
        public static bool HitsOpaque(MeshRenderer r, Ray ray, float threshold = 0.35f)
        {
            if (r == null) return true;
            var mf = r.GetComponent<MeshFilter>();
            var tex = r.sharedMaterial != null ? r.sharedMaterial.GetTexture(IsUrp ? BaseMap : MainTex) as Texture2D : null;
            if (mf == null || mf.sharedMesh == null || tex == null || !tex.isReadable) return true;
            var tr = r.transform;
            var plane = new Plane(tr.rotation * Vector3.back, tr.position);
            float d;
            if (!plane.Raycast(ray, out d)) return false;
            var local = tr.InverseTransformPoint(ray.GetPoint(d));
            var uvs = mf.sharedMesh.uv;
            var v = mf.sharedMesh.vertices;
            if (uvs.Length < 4 || v.Length < 4) return true;
            // Dörtgen: v0 sol-alt, v1 sol-üst, v2 sağ-üst, v3 sağ-alt
            float tx = Mathf.InverseLerp(v[0].x, v[3].x, local.x), ty = Mathf.InverseLerp(v[0].y, v[1].y, local.y);
            if (local.x < Mathf.Min(v[0].x, v[3].x) || local.x > Mathf.Max(v[0].x, v[3].x) || local.y < v[0].y || local.y > v[1].y) return false;
            float u = Mathf.Lerp(uvs[0].x, uvs[3].x, tx), w = Mathf.Lerp(uvs[0].y, uvs[1].y, ty);
            return tex.GetPixelBilinear(u, w).a > threshold;
        }

        /// <summary>Alt-orta pivotlu birim kare (genişlik 1, yükseklik 1).</summary>
        public static Mesh QuadBottom
        {
            get
            {
                if (_quadBottom != null) return _quadBottom;
                var m = new Mesh { name = "DK_QuadBottom" };
                m.vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(-0.5f, 1, 0), new Vector3(0.5f, 1, 0), new Vector3(0.5f, 0, 0) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                m.RecalculateBounds();
                _quadBottom = m;
                return m;
            }
        }

        /// <summary>
        /// Dünyaya kameraya bakan bir görsel yerleştirir. width: dünya birimi genişlik; yükseklik doku oranından gelir.
        /// Şeffaf kenarlar kırpılmaz (görselin altı zemine değmeli); okunabilir dokularda otomatik kırpılır.
        /// </summary>
        public static MeshRenderer Billboard(string name, Texture2D tex, Transform parent, Vector3 pos, float width, float wind = 0f, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = BillboardRotation;
            var r = OpaqueRect(tex);
            float aspect = r.height / Mathf.Max(1f, r.width);
            go.transform.localScale = new Vector3(width, width * aspect, 1f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = CroppedQuad(tex, r);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFor(tex, wind);
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mr;
        }

        static readonly Dictionary<Texture, Mesh> Cropped = new Dictionary<Texture, Mesh>();

        static Mesh CroppedQuad(Texture2D tex, Rect r)
        {
            if (r.x <= 0 && r.y <= 0 && Mathf.Approximately(r.width, tex.width) && Mathf.Approximately(r.height, tex.height)) return QuadBottom;
            Mesh m;
            if (Cropped.TryGetValue(tex, out m)) return m;
            m = new Mesh { name = "DK_Quad_" + tex.name };
            m.vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(-0.5f, 1, 0), new Vector3(0.5f, 1, 0), new Vector3(0.5f, 0, 0) };
            float u0 = r.x / tex.width, u1 = (r.x + r.width) / tex.width, v0 = r.y / tex.height, v1 = (r.y + r.height) / tex.height;
            m.uv = new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            Cropped[tex] = m;
            return m;
        }
    }
}
