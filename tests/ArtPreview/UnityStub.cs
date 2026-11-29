// Taklit UnityEngine: yalnızca Paint/Placeholders/FarmLayout'un ihtiyaç duyduğu kadar.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color magenta => new Color(1, 0, 1, 1);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect(a, b, c - a, d - b);
        public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height;
        public Vector2 center => new Vector2(x + width / 2, y + height / 2);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
    }
    public static class Random { static System.Random r = new System.Random(1); public static float Range(float a, float b) => a + (float)r.NextDouble() * (b - a); }
    public static class Mathf
    {
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Max(float a, float b, float c) => Math.Max(a, Math.Max(b, c));
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Abs(float v) => Math.Abs(v);
        public static float Floor(float v) => (float)Math.Floor(v);
        public static int FloorToInt(float v) => (int)Math.Floor(v);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public const float PI = (float)Math.PI;
        // Klasik Perlin gürültüsü (Unity'ninkine benzer aralık: ~0..1)
        static readonly int[] P = Perm();
        static int[] Perm() { var p = new int[512]; var r = new System.Random(0); var b = new int[256]; for (int i = 0; i < 256; i++) b[i] = i; for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); (b[i], b[j]) = (b[j], b[i]); } for (int i = 0; i < 512; i++) p[i] = b[i & 255]; return p; }
        static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
        static float Grad(int h, float x, float y) { switch (h & 3) { case 0: return x + y; case 1: return -x + y; case 2: return x - y; default: return -x - y; } }
        public static float PerlinNoise(float x, float y)
        {
            int xi = (int)Math.Floor(x) & 255, yi = (int)Math.Floor(y) & 255; float xf = x - (float)Math.Floor(x), yf = y - (float)Math.Floor(y);
            float u = Fade(xf), v = Fade(yf);
            int aa = P[P[xi] + yi], ab = P[P[xi] + yi + 1], ba = P[P[xi + 1] + yi], bb = P[P[xi + 1] + yi + 1];
            float x1 = Lerp(Grad(aa, xf, yf), Grad(ba, xf - 1, yf), u), x2 = Lerp(Grad(ab, xf, yf - 1), Grad(bb, xf - 1, yf - 1), u);
            return Clamp01((Lerp(x1, x2, v) + 1) / 2);
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c)
        {
            c = default; s = s.TrimStart('#'); if (s.Length == 3) s = $"{s[0]}{s[0]}{s[1]}{s[1]}{s[2]}{s[2]}"; if (s.Length != 6) return false;
            c = new Color(Convert.ToInt32(s.Substring(0, 2), 16) / 255f, Convert.ToInt32(s.Substring(2, 2), 16) / 255f, Convert.ToInt32(s.Substring(4, 2), 16) / 255f, 1); return true;
        }
    }
    public enum TextureFormat { RGBA32 }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public class Texture2D
    {
        public string name; public FilterMode filterMode; public TextureWrapMode wrapMode; public int anisoLevel; public int width, height; public Color[] px; public bool isReadable => true;
        public Texture2D(int w, int h, TextureFormat f, bool mip) { width = w; height = h; px = new Color[w * h]; }
        public void SetPixels(Color[] c) { px = (Color[])c.Clone(); }
        public Color[] GetPixels() => px;
        public void Apply(bool a, bool b) { }
    }
}
namespace DededenKalma
{
    [Serializable] public sealed class RigPart { public string name = "", parent = "", role = ""; public float x, y, w, h, px, py, ox, oy; public int order; }
    [Serializable] public sealed class RigDef { public string texture = ""; public float ppu = 100f; public List<RigPart> parts = new List<RigPart>(); public UnityEngine.Texture2D Tex; }
}
