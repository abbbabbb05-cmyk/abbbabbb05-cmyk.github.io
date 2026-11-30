// Köy dünyasını kurar: zemin, binalar, çitler, ağaçlar, araçlar. Duruma göre (ahır seviyesi, araçlar, mevsim) günceller.
using System.Collections.Generic;
using DededenKalma.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace DededenKalma
{
    /// <summary>Dokunulabilir yer. Oyuncu Approach noktasına yürür, sonra ilgili menü açılır.</summary>
    public sealed class Interactable : MonoBehaviour
    {
        public Spot Spot;
        public string InfoKey;          // Spot.Info için: info.<anahtar>.title / .desc
        public bool AlphaTest = true;   // görselin boş kısmına dokunulunca seçilmesin
        public Vector3 Approach;
        public MeshRenderer Renderer;
    }

    public sealed class WorldView : MonoBehaviour
    {
        MeshRenderer _ground, _barn, _coop, _tractor, _trailer, _pickup, _moto, _silo, _fieldCrop;
        readonly List<Material> _snowMats = new List<Material>();
        readonly List<MeshRenderer> _windy = new List<MeshRenderer>();
        readonly Dictionary<Spot, Interactable> _spots = new Dictionary<Spot, Interactable>();
        int _barnLevel = -1, _coopLevel = -1;
        float _snow, _snowTarget;
        Material _groundMat;
        MeshRenderer _lampHouse, _lampBarn;

        public Interactable Get(Spot s) { Interactable i; return _spots.TryGetValue(s, out i) ? i : null; }

        public void Build()
        {
            BuildGround();
            var t = transform;

            // Binalar
            var house = Art.Billboard("Ev", Art.LoadOr("Buildings/bina_ev", Placeholders.House), t, FarmLayout.House, 11f);
            Register(house, Spot.House, FarmLayout.House + new Vector3(0.5f, 0, -2.6f));
            _barn = Art.Billboard("Ahir", Barn(0), t, FarmLayout.Barn, 10f);
            Register(_barn, Spot.Barn, FarmLayout.Barn + new Vector3(0, 0, -2.4f));
            _coop = Art.Billboard("Kumes", Coop(0), t, FarmLayout.Coop, 5.2f);
            Register(_coop, Spot.Coop, FarmLayout.Coop + new Vector3(0, 0, -2f));
            var shed = Art.Billboard("Depo", Art.LoadOr("Buildings/bina_depo", Placeholders.Shed), t, FarmLayout.Shed, 5f);
            Register(shed, Spot.Shed, FarmLayout.Shed + new Vector3(0, 0, -2f));
            var dog = Art.Billboard("Kulube", Art.LoadOr("Buildings/bina_kulube", Placeholders.DogHouse), t, FarmLayout.DogHouse, 1.8f);
            Register(dog, Spot.DogHouse, FarmLayout.DogHouse + new Vector3(0, 0, -1.4f));
            Info(Art.Billboard("Kuyu", Art.LoadOr("Props/kuyu", Placeholders.Well), t, FarmLayout.Well, 2.2f), "well");
            var sign = Art.Billboard("KoyYolu", Art.LoadOr("Props/tabela", Placeholders.Sign), t, FarmLayout.RoadSign, 1.6f);
            Register(sign, Spot.Road, FarmLayout.RoadSign + new Vector3(-1.6f, 0, 0.4f), new Vector3(3f, 2.4f, 1f));
            var gate = Art.Billboard("OtlakKapisi", Art.LoadOr("Props/cit", Placeholders.Fence), t, FarmLayout.PastureGate, 3f);
            Register(gate, Spot.Pasture, FarmLayout.PastureGate + new Vector3(0.5f, 0, -1.6f), new Vector3(1f, 2.5f, 1f));

            // Avlu objeleri
            Info(Art.Billboard("Yalak", Art.LoadOr("Props/yalak", Placeholders.Trough), t, FarmLayout.Trough, 2.6f), "trough");
            Info(Art.Billboard("Saman", Art.LoadOr("Props/saman", Placeholders.Haystack), t, FarmLayout.Haystack, 3.4f), "hay");
            Info(Art.Billboard("Bidonlar", Art.LoadOr("Props/bidon", Placeholders.MilkCans), t, FarmLayout.MilkCans, 1.5f), "cans");
            var wood = Art.Load("Props/odun");
            if (wood != null) Info(Art.Billboard("Odun", wood, t, new Vector3(-8.8f, 0, 11.6f), 3f), "wood");
            var manure = Art.Load("Props/gubre");
            if (manure != null) Info(Art.Billboard("Gubre", manure, t, new Vector3(-24.6f, 0, 3.2f), 3f), "manure");

            // Çitler (ön ve arka sıralar; billboard olduğu için yan kenarlarda yalnızca direkler)
            Fences(FarmLayout.BarnYard);
            Fences(FarmLayout.CoopYard);
            Fences(FarmLayout.Pasture);

            // Ağaçlar
            var poplar = Art.LoadOr("Props/kavak", Placeholders.Poplar);
            for (float x = -38f; x <= 38f; x += 5.5f)
            {
                if (Mathf.Abs(x - 2f) < 3f) continue;
                Info(Tree(poplar, new Vector3(x + Random.Range(-0.8f, 0.8f), 0, FarmLayout.RoadZ - 3.5f + Random.Range(-0.6f, 0.6f)), Random.Range(2.4f, 3f)), "poplar");
            }
            for (float z = 0f; z <= 32f; z += 6f) Info(Tree(poplar, new Vector3(-36f + Random.Range(-1f, 1f), 0, z), Random.Range(2.4f, 3f)), "poplar");
            var walnut = Art.LoadOr("Props/ceviz", Placeholders.Walnut);
            Info(Tree(walnut, new Vector3(6.5f, 0, 16.5f), 8f), "walnut");
            Info(Tree(walnut, new Vector3(-26f, 0, -6f), 7f), "walnut");
            Info(Tree(walnut, new Vector3(30f, 0, -4f), 7.5f), "walnut");
            var bush = Art.LoadOr("Props/cali", Placeholders.Bush);
            foreach (var b in new[] { new Vector3(-6f, 0, 6f), new Vector3(17.5f, 0, 9f), new Vector3(-25f, 0, 14f), new Vector3(24f, 0, 2f), new Vector3(-2f, 0, -9f), new Vector3(14f, 0, -9f) })
                Info(Tree(bush, b, Random.Range(1.6f, 2.4f), 0.4f), "bush");

            // Araçlar ve ekinler (sahip olunca görünür)
            _tractor = Art.Billboard("Traktor", Art.LoadOr("Props/traktor", Placeholders.Tractor), t, FarmLayout.TractorSpot, 3.4f);
            var trailerTex = Art.Load("Props/romork");
            if (trailerTex != null) _trailer = Art.Billboard("Romork", trailerTex, t, FarmLayout.TractorSpot + new Vector3(-3.8f, 0, 0.5f), 3.4f);
            _pickup = Art.Billboard("Pikap", Art.LoadOr("Props/pikap", Placeholders.Pickup), t, FarmLayout.PickupSpot, 4.4f);
            _moto = Art.Billboard("Motosiklet", Art.LoadOr("Props/motor", Placeholders.Moto), t, FarmLayout.MotoSpot, 2f);
            _silo = Art.Billboard("Silo", Art.LoadOr("Buildings/bina_silo", () => Placeholders.Well()), t, FarmLayout.Shed + new Vector3(-4.2f, 0, 0.6f), 2.4f);
            Info(_tractor, "tractor");
            if (_trailer != null) Info(_trailer, "tractor");
            Info(_pickup, "pickup");
            Info(_moto, "moto");
            Info(_silo, "silo");
            _fieldCrop = Art.Billboard("Ekin", Art.LoadOr("Props/ekin", Placeholders.Haystack), t, FarmLayout.FieldCenter(), 4f);
            Register(_fieldCrop, Spot.Field, FarmLayout.FieldCenter() + new Vector3(0, 0, -2f));

            // Gece lambaları
            _lampHouse = Lamp(FarmLayout.House + new Vector3(1.7f, 2.2f, -0.6f));
            _lampBarn = Lamp(FarmLayout.Barn + new Vector3(0f, 3.4f, -0.6f));
        }

        Texture2D Barn(int level) => Art.LoadOr("Buildings/" + Art.BarnArt[level], () => Placeholders.Barn(level));
        Texture2D Coop(int level) => Art.LoadOr("Buildings/" + Art.CoopArt[level], () => Placeholders.Coop(level));

        void Register(MeshRenderer r, Spot spot, Vector3 approach, Vector3? colliderScale = null)
        {
            var it = r.gameObject.AddComponent<Interactable>();
            it.Spot = spot; it.Approach = approach; it.Renderer = r; it.AlphaTest = colliderScale == null;
            var col = r.gameObject.AddComponent<BoxCollider>();
            var cs = colliderScale ?? Vector3.one;
            col.center = new Vector3(0f, 0.5f * cs.y, 0f);
            col.size = new Vector3(0.9f * cs.x, 0.95f * cs.y, 0.3f);
            _spots[spot] = it;
        }

        MeshRenderer Tree(Texture2D tex, Vector3 pos, float width, float wind = 1f)
        {
            var r = Art.Billboard("Agac", tex, transform, pos, width, wind);
            _windy.Add(r);
            if (!_snowMats.Contains(r.sharedMaterial)) _snowMats.Add(r.sharedMaterial);
            return r;
        }

        /// <summary>Bilgi veren dokunulabilir obje (ağaç, yalak, kuyu, araç...). Oyuncu yanına yürür, bilgi kartı açılır.</summary>
        void Info(MeshRenderer r, string key)
        {
            if (r == null) return;
            var it = r.gameObject.AddComponent<Interactable>();
            it.Spot = Spot.Info; it.InfoKey = key; it.Renderer = r;
            var p = r.transform.position;
            it.Approach = p + new Vector3(p.x > FarmLayout.PlayerSpawn.x ? -1.2f : 1.2f, 0f, -1.4f);
            var col = r.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(1f, 1f, 0.3f);
        }

        void Fences(Rect r)
        {
            var tex = Art.LoadOr("Props/cit", Placeholders.Fence);
            const float seg = 2.4f; // çit görseli ~0,54 en-boy oranlı → ~1,3 m yükseklik
            foreach (float z in new[] { r.yMin, r.yMax })
                for (float x = r.xMin + seg * 0.5f; x < r.xMax; x += seg)
                    Info(Art.Billboard("Cit", tex, transform, new Vector3(x, 0, z), seg + 0.05f, 0f, true), "fence");
        }

        MeshRenderer Lamp(Vector3 pos)
        {
            // ChatGPT fener görseli varsa o, yoksa basit bir ışık halesi. Geceleri emisyonla parlar.
            var art = Art.Load("Props/lamba");
            Texture2D tex;
            if (art != null) tex = art;
            else
            {
                var p = new Paint(64, 64);
                p.Circle(32, 32, 14, new Color(1f, 0.85f, 0.5f), 0f, 0f);
                for (int i = 0; i < 3; i++) p.Circle(32, 32, 18 + i * 6, new Color(1f, 0.8f, 0.4f, 0.18f), 0f, 0f);
                tex = p.ToTexture("PH_lamp");
            }
            var r = Art.Billboard("Lamba", tex, transform, pos, art != null ? 0.75f : 0.9f, 0f, false);
            var m = Art.CreateMaterial(tex, 0f);
            m.SetFloat(Art.Cutoff, art != null ? 0.5f : 0.1f);
            r.sharedMaterial = m;
            r.enabled = art != null; // gerçek fener gündüz de görünür, yer tutucu hale yalnızca gece
            _lampIsArt = art != null;
            return r;
        }

        bool _lampIsArt;
        bool _groundTextured;
        int _tintSeason = -1;

        void BuildGround()
        {
            var go = new GameObject("Zemin");
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            var m = new Mesh { name = "DK_Ground" };
            var grass = Art.Load("Ground/cimen");
            var dirt = Art.Load("Ground/toprak");
            var stone = Art.Load("Ground/tas_yol");
            var shader = Art.IsUrp ? Resources.Load<Shader>("Shaders/DK_Ground") : null;
            bool textured = grass != null && dirt != null && shader != null && shader.isSupported;
            // Dokulu zemin ufka kadar uzanır (kamera kenara gidince boşluk görünmez); maske yalnızca çiftliği kapsar.
            float x0 = FarmLayout.GroundOrigin.x, z0 = FarmLayout.GroundOrigin.y, s = FarmLayout.GroundSize;
            if (textured) { x0 = -130f; z0 = -120f; s = 260f; }
            m.vertices = new[] { new Vector3(x0, 0, z0), new Vector3(x0, 0, z0 + s), new Vector3(x0 + s, 0, z0 + s), new Vector3(x0 + s, 0, z0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            mf.sharedMesh = m;
            _ground = go.AddComponent<MeshRenderer>();
            _ground.shadowCastingMode = ShadowCastingMode.Off;
            _ground.receiveShadows = true;

            // Gerçek zemin dokuları varsa: dokuları tekrar eden, maskeyle karıştıran zemin shader'ı
            if (textured)
            {
                _groundMat = new Material(shader) { name = "DK_Ground" };
                _groundMat.SetTexture("_Grass", grass);
                _groundMat.SetTexture("_Dirt", dirt);
                _groundMat.SetTexture("_Stone", stone != null ? stone : dirt);
                _groundMat.SetTexture("_Mask", GroundMask(256));
                _groundMat.SetFloat("_Tile", 7f);
                _groundMat.SetVector("_MaskRect", new Vector4(FarmLayout.GroundOrigin.x, FarmLayout.GroundOrigin.y, FarmLayout.GroundSize, 0f));
                _groundTextured = true;
            }
            else
            {
                var tex = Placeholders.Ground(640, FarmLayout.GroundSize, FarmLayout.GroundOrigin,
                    p => Mathf.Max(FarmLayout.DirtMask(p), FarmLayout.FieldMask(p) * 0.9f), FarmLayout.PastureMask, grass, dirt);
                _groundMat = Art.CreateMaterial(tex, 0f);
            }
            _ground.sharedMaterial = _groundMat;
            _snowMats.Add(_groundMat);
            // Zemin dokunuşları için düzlem çarpıştırıcısı yerine matematiksel düzlem kullanılır (Plane.Raycast).
        }

        /// <summary>Zemin maskesi: R toprak avlu, G taş yol (köy yolu ve eve giden patika), B otlak/tarla.</summary>
        static Texture2D GroundMask(int size)
        {
            var px = new Color32[size * size];
            float k = FarmLayout.GroundSize / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var w = new Vector2(FarmLayout.GroundOrigin.x + (x + 0.5f) * k, FarmLayout.GroundOrigin.y + (y + 0.5f) * k);
                    float road = FarmLayout.RoadMask(w);
                    float dirt = Mathf.Max(FarmLayout.DirtMask(w) - road, FarmLayout.FieldMask(w) * 0.9f);
                    float past = Mathf.Max(FarmLayout.PastureMask(w), FarmLayout.FieldMask(w) * 0.5f);
                    px[y * size + x] = new Color32((byte)(Mathf.Clamp01(dirt) * 255), (byte)(Mathf.Clamp01(road) * 255), (byte)(Mathf.Clamp01(past) * 255), 255);
                }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = "DK_GroundMask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>Oyun durumuna göre görselleri günceller (seviye değişince doku değişir).</summary>
        public void Refresh(GameState s)
        {
            if (_barnLevel != s.barnLevel)
            {
                _barnLevel = s.barnLevel;
                var tex = Barn(s.barnLevel);
                _barn.sharedMaterial = Art.MaterialFor(tex);
                float w = 10f + s.barnLevel * 1.6f;
                var r = Art.OpaqueRect(tex);
                _barn.transform.localScale = new Vector3(w, w * r.height / Mathf.Max(1f, r.width), 1f);
            }
            if (_coopLevel != s.coopLevel)
            {
                _coopLevel = s.coopLevel;
                var tex = Coop(s.coopLevel);
                _coop.sharedMaterial = Art.MaterialFor(tex);
                float w = 5.2f + s.coopLevel * 1.2f;
                var r = Art.OpaqueRect(tex);
                _coop.transform.localScale = new Vector3(w, w * r.height / Mathf.Max(1f, r.width), 1f);
            }
            _tractor.gameObject.SetActive(s.HasVehicle("tractor"));
            if (_trailer != null) _trailer.gameObject.SetActive(s.HasVehicle("tractor"));
            _pickup.gameObject.SetActive(s.HasVehicle("pickup"));
            _moto.gameObject.SetActive(s.HasVehicle("moto"));
            _silo.gameObject.SetActive(s.HasEquipment("silo"));
            _fieldCrop.gameObject.SetActive(s.HasVehicle("tractor"));
            var season = Calendar.SeasonOf(Calendar.Of(s.day).Month);
            _snowTarget = season == Season.Winter ? 0.85f : 0f;
            if (_groundTextured && _tintSeason != (int)season)
            {
                // Mevsime göre ot rengi: ilkbahar taze yeşil, yaz sarımsı yeşil, sonbahar kuru, kış soluk
                _tintSeason = (int)season;
                Color tint = season == Season.Spring ? new Color(0.6f, 1.02f, 0.62f) : season == Season.Summer ? new Color(0.78f, 1.0f, 0.68f)
                           : season == Season.Autumn ? new Color(1f, 0.95f, 0.88f) : new Color(0.85f, 0.88f, 0.86f);
                _groundMat.SetColor("_GrassTint", tint);
            }
        }

        public void SetNight(float night)
        {
            bool on = night > 0.5f;
            if (!_lampIsArt && _lampHouse.enabled != on) { _lampHouse.enabled = on; _lampBarn.enabled = on; }
            float e = on ? 2.2f * night : 0f;
            if (!Mathf.Approximately(e, _lampEmission))
            {
                _lampEmission = e;
                _lampHouse.sharedMaterial.SetFloat(Art.Emission, e);
                _lampBarn.sharedMaterial.SetFloat(Art.Emission, e);
            }
        }

        float _lampEmission = -1f;

        void Update()
        {
            if (Mathf.Abs(_snow - _snowTarget) > 0.001f)
            {
                _snow = Mathf.MoveTowards(_snow, _snowTarget, Time.deltaTime * 0.25f);
                foreach (var m in _snowMats) if (m != null) m.SetFloat(Art.Snow, _snow);
            }
        }

        public void SnapSnow() { _snow = _snowTarget; foreach (var m in _snowMats) if (m != null) m.SetFloat(Art.Snow, _snow); }
    }
}
