// Kukla (puppet) iskelet tanımları.
// Bir RigDef, tek bir doku (atlas) üzerindeki parçaları ve bunların birbirine göre konumlarını tanımlar.
// Üç kaynak desteklenir:
//  1) ChatGPT'den gelen parça sayfası + JSON tanımı  (Resources/Art/Animals/<ad>_rigdef.json)
//  2) ChatGPT'den gelen tek parça tam görsel           (Resources/Art/Animals/<ad>.png) → nefes/sallanma animasyonu
//  3) Kodla çizilmiş yer tutucu                         (görsel henüz yoksa)
using System;
using System.Collections.Generic;
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    [Serializable]
    public sealed class RigPart
    {
        public string name = "";
        public string parent = "";   // boşsa köke bağlı
        public string role = "";     // body, head, neck, tail, ear, leg_fn, leg_ff, leg_bn, leg_bf, leg_n, leg_f, arm_n, arm_f, wing
        public float x, y, w, h;     // doku içindeki dikdörtgen (piksel, sol-alt köşe orijin)
        public float px, py;         // pivot (dikdörtgen içinde, piksel)
        public float ox, oy;         // pivotun ebeveyn pivotuna göre konumu (piksel, rig uzayı)
        public int order;            // çizim sırası (büyük = öne)
    }

    [Serializable]
    public sealed class RigDef
    {
        public string texture = "";
        public float ppu = 100f;     // piksel / dünya birimi
        public List<RigPart> parts = new List<RigPart>();
        [NonSerialized] public Texture2D Tex;
        [NonSerialized] public Mesh[] Meshes;
        [NonSerialized] public string Id;

        public void BuildMeshes()
        {
            Meshes = new Mesh[parts.Count];
            float tw = Tex.width, th = Tex.height;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                var m = new Mesh { name = Id + "_" + p.name };
                float x0 = -p.px / ppu, x1 = (p.w - p.px) / ppu, y0 = -p.py / ppu, y1 = (p.h - p.py) / ppu;
                m.vertices = new[] { new Vector3(x0, y0, 0), new Vector3(x0, y1, 0), new Vector3(x1, y1, 0), new Vector3(x1, y0, 0) };
                float u0 = p.x / tw, u1 = (p.x + p.w) / tw, v0 = p.y / th, v1 = (p.y + p.h) / th;
                m.uv = new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
                m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                m.RecalculateBounds();
                m.UploadMeshData(true);
                Meshes[i] = m;
            }
        }
    }

    /// <summary>Kanatlı, büyükbaş, köpek ve insan iskeletlerini sağlar; aynı ırk için tek atlas ve mesh seti paylaşılır.</summary>
    public static class Rigs
    {
        static readonly Dictionary<string, RigDef> Cache = new Dictionary<string, RigDef>();

        // Türlere göre hedef yükseklik (metre ~ dünya birimi), tek görsel kullanıldığında ölçek için.
        public static float TargetHeight(Species s)
        {
            switch (s)
            {
                case Species.Cow: return 1.45f;
                case Species.Sheep: return 0.95f;
                case Species.Chicken: return 0.45f;
                case Species.Goose: return 0.75f;
                default: return 0.8f;
            }
        }

        public static RigDef ForBreed(string breedId)
        {
            RigDef r;
            if (Cache.TryGetValue(breedId, out r)) return r;
            string art = Art.BreedArtName(breedId);
            r = LoadArtRig("Art/Animals/" + art) ?? LoadSingleSprite("Art/Animals/" + art, TargetHeight(Defs.Breed(breedId).Species)) ?? Placeholders.AnimalRig(breedId);
            r.Id = breedId;
            r.BuildMeshes();
            Cache[breedId] = r;
            return r;
        }

        public static RigDef ForCharacter(string id)
        {
            RigDef r;
            if (Cache.TryGetValue("char." + id, out r)) return r;
            r = LoadArtRig("Art/Characters/" + id) ?? LoadCharacterSprite("Art/Characters/" + id, CharacterHeight(id)) ?? Placeholders.HumanRig(id);
            r.Id = "char." + id;
            r.BuildMeshes();
            Cache["char." + id] = r;
            return r;
        }

        /// <summary>Karakter boyları (metre): baba 1,78, Zeynep 1,65, Elif (11) 1,45, Ali (8) 1,28, Hasan Amca 1,70.</summary>
        public static float CharacterHeight(string id)
        {
            switch (id)
            {
                case "zeynep": return 1.65f;
                case "elif": return 1.45f;
                case "ali": return 1.28f;
                case "hasan_amca": return 1.7f;
                default: return 1.78f;
            }
        }

        static RigDef LoadArtRig(string path)
        {
            var json = Resources.Load<TextAsset>(path + "_rigdef");
            if (json == null) return null;
            try
            {
                var def = JsonUtility.FromJson<RigDef>(json.text);
                def.Tex = Resources.Load<Texture2D>(string.IsNullOrEmpty(def.texture) ? path + "_parca" : def.texture);
                if (def.Tex == null || def.parts == null || def.parts.Count == 0) return null;
                return def;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DededenKalma] Rig okunamadı: " + path + " — " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Yandan görünen tek parça karakter görselini kalçanın biraz altından keser: üst gövde + iki bacak.
        /// Bacaklar kalçadan sırayla salınır (yürüme), üst gövde nefes alır ve iş yaparken öne eğilir.
        /// Ellerin bacak parçasına girmemesi için kesim boyun %44'ünde yapılır.
        /// </summary>
        static RigDef LoadCharacterSprite(string path, float targetHeight)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            if (!tex.isReadable) return LoadSingleSprite(path, targetHeight);
            var r = Art.OpaqueRect(tex);
            float legsH = Mathf.Round(r.height * 0.44f);
            float bodyY = r.y + Mathf.Round(r.height * 0.40f);
            float bodyH = r.y + r.height - bodyY;
            // Kesim satırında opak piksellerin ortası = kalça ekseni
            int row = Mathf.Clamp((int)(r.y + legsH - 2), 0, tex.height - 1);
            var line = tex.GetPixels32();
            int minX = int.MaxValue, maxX = -1;
            for (int x = (int)r.x; x < (int)(r.x + r.width); x++)
                if (line[row * tex.width + x].a > 64) { if (x < minX) minX = x; if (x > maxX) maxX = x; }
            float hipX = maxX >= 0 ? (minX + maxX) * 0.5f : r.x + r.width * 0.5f;
            float hipY = r.y + legsH * 0.95f;                 // tekstür içindeki kalça yüksekliği
            float rootX = r.x + r.width * 0.5f;               // kuklanın orta ekseni
            var def = new RigDef { texture = path, Tex = tex, ppu = r.height / targetHeight };
            var legF = new RigPart { name = "leg_f", role = "leg_f", x = r.x, y = r.y, w = r.width, h = legsH, px = hipX - r.x, py = hipY - r.y, ox = hipX - rootX - 6f, oy = hipY - r.y + 2f, order = 0 };
            var legN = new RigPart { name = "leg_n", role = "leg_n", x = r.x, y = r.y, w = r.width, h = legsH, px = hipX - r.x, py = hipY - r.y, ox = hipX - rootX, oy = hipY - r.y, order = 1 };
            var body = new RigPart { name = "body", role = "body", x = r.x, y = bodyY, w = r.width, h = bodyH, px = hipX - r.x, py = 0, ox = hipX - rootX, oy = bodyY - r.y, order = 2 };
            def.parts.Add(legF);
            def.parts.Add(legN);
            def.parts.Add(body);
            return def;
        }

        /// <summary>Tek parça görselden gövde rolünde tek parçalı rig. Görsel okunabilirse şeffaf kenarlar kırpılır.</summary>
        static RigDef LoadSingleSprite(string path, float targetHeight)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            var rect = Art.OpaqueRect(tex);
            var def = new RigDef { texture = path, Tex = tex, ppu = rect.height / targetHeight };
            def.parts.Add(new RigPart
            {
                name = "body", role = "body_single",
                x = rect.x, y = rect.y, w = rect.width, h = rect.height,
                px = rect.width * 0.5f, py = 0, ox = 0, oy = 0, order = 0
            });
            return def;
        }
    }
}
