// Basit, kenar yumuşatmalı (anti-aliased) yazılım çizicisi.
// Görseller gelene kadar yer tutucu dokuları üretmek için kullanılır; yalnızca açılışta bir kez çalışır.
using UnityEngine;

namespace DededenKalma
{
    public sealed class Paint
    {
        public readonly int W, H;
        public readonly Color[] Px;

        public Paint(int w, int h)
        {
            W = w; H = h;
            Px = new Color[w * h];
        }

        public void Fill(Color c) { for (int i = 0; i < Px.Length; i++) Px[i] = c; }

        public void Blend(int x, int y, Color c, float a)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H || a <= 0f) return;
            a *= c.a;
            if (a <= 0f) return;
            int i = y * W + x;
            Color d = Px[i];
            float oa = a + d.a * (1f - a);
            if (oa <= 1e-5f) { Px[i] = new Color(0, 0, 0, 0); return; }
            Px[i] = new Color(
                (c.r * a + d.r * d.a * (1f - a)) / oa,
                (c.g * a + d.g * d.a * (1f - a)) / oa,
                (c.b * a + d.b * d.a * (1f - a)) / oa,
                oa);
        }

        /// <summary>Gölgelendirilmiş elips. shade: üst kısım aydınlık, alt kısım koyu. outline: kenar çizgisi kalınlığı (px).</summary>
        public void Ellipse(float cx, float cy, float rx, float ry, Color c, float shade = 0.22f, float outline = 1.6f, float rot = 0f)
        {
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            float r = Mathf.Max(rx, ry);
            int x0 = Mathf.FloorToInt(cx - r - 2), x1 = Mathf.CeilToInt(cx + r + 2);
            int y0 = Mathf.FloorToInt(cy - r - 2), y1 = Mathf.CeilToInt(cy + r + 2);
            float minR = Mathf.Min(rx, ry);
            Color dark = Darken(c, 0.45f);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float lx = dx * cs + dy * sn, ly = -dx * sn + dy * cs;
                    float d = Mathf.Sqrt((lx / rx) * (lx / rx) + (ly / ry) * (ly / ry));
                    float edge = (1f - d) * minR;
                    float a = Mathf.Clamp01(edge + 0.5f);
                    if (a <= 0) continue;
                    float light = 1f + shade * (ly / ry) * 0.9f - shade * 0.25f * (lx / rx);
                    Color col = Mul(c, light);
                    if (outline > 0 && edge < outline) col = Color.Lerp(dark, col, Mathf.Clamp01(edge / outline));
                    Blend(x, y, col, a);
                }
        }

        public void Circle(float cx, float cy, float r, Color c, float shade = 0.22f, float outline = 1.4f) => Ellipse(cx, cy, r, r, c, shade, outline);

        /// <summary>Yuvarlatılmış dikdörtgen (eksene hizalı). gradient: üstten alta aydınlıktan koyuya.</summary>
        public void RoundRect(float x, float y, float w, float h, float radius, Color c, float gradient = 0.18f, float outline = 1.6f)
        {
            Color dark = Darken(c, 0.45f);
            radius = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            for (int py = Mathf.FloorToInt(y) - 1; py <= Mathf.CeilToInt(y + h) + 1; py++)
                for (int px = Mathf.FloorToInt(x) - 1; px <= Mathf.CeilToInt(x + w) + 1; px++)
                {
                    float fx = px + 0.5f, fy = py + 0.5f;
                    float qx = Mathf.Abs(fx - (x + w * 0.5f)) - (w * 0.5f - radius);
                    float qy = Mathf.Abs(fy - (y + h * 0.5f)) - (h * 0.5f - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                    float a = Mathf.Clamp01(0.5f - outside);
                    if (a <= 0) continue;
                    float t = (fy - y) / Mathf.Max(1, h);
                    Color col = Mul(c, 1f - gradient * 0.5f + gradient * t);
                    if (outline > 0 && -outside < outline) col = Color.Lerp(dark, col, Mathf.Clamp01(-outside / outline));
                    Blend(px, py, col, a);
                }
        }

        public void Rect(float x, float y, float w, float h, Color c) => RoundRect(x, y, w, h, 0, c, 0, 0);

        /// <summary>Dışbükey veya içbükey çokgen; 4x4 örnekleme ile yumuşatılır.</summary>
        public void Polygon(Vector2[] pts, Color c, float gradient = 0.15f)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                            if (Inside(pts, x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) hits++;
                    if (hits == 0) continue;
                    float t = (y - minY) / Mathf.Max(1, maxY - minY);
                    Blend(x, y, Mul(c, 1f - gradient * 0.5f + gradient * t), hits / 16f);
                }
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    inside = !inside;
            return inside;
        }

        /// <summary>Kalın çizgi (yuvarlak uçlu).</summary>
        public void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            float r = width * 0.5f;
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 1), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 1), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 1);
            Vector2 ab = b - a;
            float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float d = (p - (a + ab * t)).magnitude;
                    Blend(x, y, c, Mathf.Clamp01(r - d + 0.5f));
                }
        }

        /// <summary>Hafif doku gürültüsü ekler (boyalı his için).</summary>
        public void Grain(float amount, int seed)
        {
            uint s = (uint)seed * 747796405u + 2891336453u;
            for (int i = 0; i < Px.Length; i++)
            {
                if (Px[i].a <= 0) continue;
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                float n = ((s & 0xFFFF) / 65535f - 0.5f) * amount;
                var c = Px[i];
                Px[i] = new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), c.a);
            }
        }

        public Texture2D ToTexture(string name, bool mipmaps = true, FilterMode filter = FilterMode.Bilinear, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            // Kenarlarda koyu hale (dark fringe) oluşmasın diye şeffaf piksellerin rengini komşulardan doldur.
            BleedEdges();
            var t = new Texture2D(W, H, TextureFormat.RGBA32, mipmaps) { name = name, filterMode = filter, wrapMode = wrap, anisoLevel = 2 };
            t.SetPixels(Px);
            t.Apply(mipmaps, true);
            return t;
        }

        void BleedEdges()
        {
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (Px[i].a > 0.01f) continue;
                        float r = 0, g = 0, b = 0; int n = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                            if ((uint)nx >= (uint)W || (uint)ny >= (uint)H) continue;
                            var c = Px[ny * W + nx];
                            if (c.a > 0.01f) { r += c.r; g += c.g; b += c.b; n++; }
                        }
                        if (n > 0) Px[i] = new Color(r / n, g / n, b / n, 0f);
                    }
        }

        public static Color Mul(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        public static Color Darken(Color c, float k) => Mul(c, 1f - k);
        public static Color Hex(string hex) { Color c; return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta; }
    }
}
