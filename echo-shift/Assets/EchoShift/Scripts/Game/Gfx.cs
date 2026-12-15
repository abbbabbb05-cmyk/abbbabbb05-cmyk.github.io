// ECHO SHIFT - Prosedürel grafikler + palet.
// Her sprite kodla üretilir; böylece proje hiçbir hazır görsele bağlı olmadan çalışır.
// ChatGPT'den gelen görseli Assets/Resources/EchoShift/Sprites/<isim>.png olarak koyarsan
// (tik, tik_echo, tree_alive, tree_dead, floor, wall, portal ...) prosedürel çizimin yerine
// otomatik olarak onu kullanır. Liste: docs/GORSEL_PROMPTLARI.md
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.Game
{
    public static class Palette
    {
        public static readonly Color BgTop = Hex(0x141A3D);
        public static readonly Color BgBottom = Hex(0x070917);
        public static readonly Color Floor = Hex(0x232B5C);
        public static readonly Color FloorEdge = Hex(0x2F3A78);
        public static readonly Color Wall = Hex(0x0B0E26);
        public static readonly Color WallTop = Hex(0x151A40);
        public static readonly Color Player = Hex(0xFFE6B0);     // kum rengi "Tik"
        public static readonly Color PlayerGlow = Hex(0xFFC24D);
        public static readonly Color Text = Hex(0xF3F0FF);
        public static readonly Color TextDim = Hex(0x9AA3D6);
        public static readonly Color Gold = Hex(0xFFC93C);
        public static readonly Color Danger = Hex(0xFF4D6D);
        public static readonly Color TimeEnergy = Hex(0x7CF6FF);
        public static readonly Color Leaf = Hex(0x5BE38A);
        public static readonly Color LeafDead = Hex(0x7A6248);
        public static readonly Color Bark = Hex(0x8A5A3B);
        public static readonly Color Petal = Hex(0xFF8AD8);
        public static readonly Color Wood = Hex(0xC08A55);
        public static readonly Color Metal = Hex(0x8C9BD9);
        public static readonly Color Rust = Hex(0x9A5634);
        public static readonly Color Rhythm = Hex(0x3FE0C5);
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.2f, 0.94f);
        public static readonly Color Button = Hex(0x3B47A8);
        public static readonly Color ButtonHot = Hex(0xFF9F43);

        public static readonly Color[] Echo =
        {
            Hex(0xFF6FB5), // pembe
            Hex(0x6FD3FF), // mavi
            Hex(0xB7F35C), // lime
            Hex(0xB48CFF), // mor
        };

        public static readonly Color[] Group = { Hex(0x48E5FF), Hex(0xFF5CC8), Hex(0xFFD84D) };

        public static Color Hex(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        public static Color WithA(Color c, float a) { c.a = a; return c; }
    }

    public static class Gfx
    {
        const int Size = 128;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Temel şekiller (circle, tile, glow...) - her zaman prosedürel.</summary>
        public static Sprite Get(string name)
        {
            Sprite s;
            if (Cache.TryGetValue(name, out s) && s != null) return s;
            s = Make(name);
            Cache[name] = s;
            return s;
        }

        static readonly Dictionary<string, Sprite> CustomCache = new Dictionary<string, Sprite>();

        /// <summary>Sadece ChatGPT/özel görsel varsa döner (tree_alive, tik, floor...). Yoksa null.</summary>
        public static Sprite Custom(string name)
        {
            Sprite s;
            if (CustomCache.TryGetValue(name, out s)) return s;
            s = Resources.Load<Sprite>("EchoShift/Sprites/" + name);
            if (s == null)
            {
                // PNG "Default" tipinde içe aktarıldıysa da çalışsın
                var tex = Resources.Load<Texture2D>("EchoShift/Sprites/" + name);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(tex.width, tex.height));
            }
            CustomCache[name] = s;
            return s;
        }

        static Sprite Make(string name)
        {
            switch (name)
            {
                case "circle": return Build(name, (x, y) => Circle(x, y, 0.96f));
                case "ring": return Build(name, (x, y) => Mathf.Min(Circle(x, y, 0.96f), 1f - Circle(x, y, 0.74f)));
                case "ringthin": return Build(name, (x, y) => Mathf.Min(Circle(x, y, 0.96f), 1f - Circle(x, y, 0.86f)));
                case "glow": return Build(name, (x, y) => { float d = Mathf.Sqrt(x * x + y * y); float v = Mathf.Clamp01(1f - d); return v * v; });
                case "square": return Build(name, (x, y) => RoundRect(x, y, 0.98f, 0.98f, 0.02f));
                case "tile": return Build(name, (x, y) => RoundRect(x, y, 0.94f, 0.94f, 0.22f));
                case "rounded": return Build(name, (x, y) => RoundRect(x, y, 0.98f, 0.98f, 0.45f));
                case "pill": return BuildWide(name, (x, y) => RoundRect(x, y, 0.99f, 0.96f, 0.96f));
                case "star": return Build(name, Star);
                case "diamond": return Build(name, (x, y) => Mathf.Clamp01((0.9f - (Mathf.Abs(x) + Mathf.Abs(y))) * 40f));
                case "triangle": return Build(name, (x, y) => Mathf.Clamp01(Mathf.Min((0.8f - y) * 40f, (y + 0.8f - Mathf.Abs(x) * 2f) * 20f)));
                case "gear": return Build(name, Gear);
                case "spark": return Build(name, (x, y) => { float a = Mathf.Abs(x) * Mathf.Abs(y); float d = Mathf.Sqrt(x * x + y * y); return Mathf.Clamp01((0.06f - a) * 30f) * Mathf.Clamp01(1f - d); });
                case "vignette": return Build(name, (x, y) => { float d = Mathf.Sqrt(x * x + y * y); return Mathf.Clamp01((d - 0.55f) * 1.6f); });
                case "gradient": return BuildGradient(name);
            }
            Debug.LogWarning("[EchoShift] Bilinmeyen sprite: " + name);
            return Build(name, (x, y) => RoundRect(x, y, 0.9f, 0.9f, 0.1f));
        }

        delegate float Shape(float x, float y);

        static Sprite Build(string name, Shape f) { return BuildSized(name, Size, Size, f); }

        // Hap (buton) şekli: 3:1 en-boy, x -3..3, y -1..1
        static Sprite BuildWide(string name, Shape unused) { return BuildSized(name, Size * 3, Size, (x, y) => RoundRectWide(x * 3f, y)); }

        static Sprite BuildSized(string name, int w, int h, Shape f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) / w * 2f - 1f;
                    float y = (j + 0.5f) / h * 2f - 1f;
                    float a = Mathf.Clamp01(f(x, y));
                    px[j * w + i] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
            s.name = name;
            return s;
        }

        static Sprite BuildGradient(string name)
        {
            var tex = new Texture2D(4, 64, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int j = 0; j < 64; j++)
            {
                var c = Color.Lerp(Palette.BgBottom, Palette.BgTop, j / 63f);
                for (int i = 0; i < 4; i++) tex.SetPixel(i, j, c);
            }
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 4);
            s.name = name;
            return s;
        }

        // --- şekil fonksiyonları (anti-aliased) ---
        static float Circle(float x, float y, float r)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01((r - d) * Size * 0.5f);
        }

        static float RoundRect(float x, float y, float hw, float hh, float rad)
        {
            float qx = Mathf.Abs(x) - (hw - rad), qy = Mathf.Abs(y) - (hh - rad);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
            return Mathf.Clamp01(-d * Size * 0.5f);
        }

        static float RoundRectWide(float x, float y)
        {
            // x: -3..3, y: -1..1 ; uçları tam yuvarlak hap
            float hx = 2.97f - 0.96f;
            float qx = Mathf.Max(Mathf.Abs(x) - hx, 0f);
            float d = Mathf.Sqrt(qx * qx + y * y) - 0.96f;
            return Mathf.Clamp01(-d * Size * 0.5f);
        }

        static float Star(float x, float y)
        {
            float ang = Mathf.Atan2(y, x) + Mathf.PI / 2f;
            float r = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Cos(5f * ang);
            float edge = Mathf.Lerp(0.45f, 0.95f, (k + 1f) * 0.5f);
            return Mathf.Clamp01((edge - r) * 30f);
        }

        static float Gear(float x, float y)
        {
            float ang = Mathf.Atan2(y, x);
            float r = Mathf.Sqrt(x * x + y * y);
            float teeth = Mathf.Cos(ang * 8f) > 0.2f ? 0.95f : 0.78f;
            float outer = Mathf.Clamp01((teeth - r) * 40f);
            float hole = Mathf.Clamp01((r - 0.32f) * 40f);
            return Mathf.Min(outer, hole);
        }
    }

    /// <summary>Kolay sprite oluşturucu.</summary>
    public static class Spr
    {
        public static SpriteRenderer Make(string name, Transform parent, string sprite, Color color, int order,
                                          float scale = 1f, float x = 0f, float y = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Gfx.Get(sprite);
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Özel (boyutu bilinmeyen) görseli verilen dünya boyutuna sığdırır.</summary>
        public static SpriteRenderer Fit(string name, Transform parent, Sprite sprite, Color color, int order,
                                         float size, float x = 0f, float y = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            var b = sprite.bounds.size;
            float k = size / Mathf.Max(0.0001f, Mathf.Max(b.x, b.y));
            go.transform.localScale = new Vector3(k, k, 1f);
            return sr;
        }
    }
}
