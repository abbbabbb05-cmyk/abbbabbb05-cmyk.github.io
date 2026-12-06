// Çiftlik haritasının yerleşimi (dünya birimi ≈ metre). X sağa, Z ileri (ekranda yukarı).
using UnityEngine;

namespace DededenKalma
{
    public static class FarmLayout
    {
        // Zemin karesi
        public static readonly Vector2 GroundOrigin = new Vector2(-42f, -26f);
        public const float GroundSize = 84f;

        // Kamera sınırları (odak noktası)
        public static readonly Rect CameraBounds = Rect.MinMaxRect(-30f, -16f, 30f, 30f);

        // Binalar (taban orta noktası)
        public static readonly Vector3 House = new Vector3(0f, 0f, 9f);
        public static readonly Vector3 Barn = new Vector3(-15f, 0f, 7f);
        public static readonly Vector3 Coop = new Vector3(12.5f, 0f, 6f);
        public static readonly Vector3 Shed = new Vector3(-5.5f, 0f, 14f);
        public static readonly Vector3 DogHouse = new Vector3(5.5f, 0f, 3.5f);
        public static readonly Vector3 Well = new Vector3(7.5f, 0f, 11f);
        public static readonly Vector3 RoadSign = new Vector3(3.5f, 0f, -12.2f);
        public static readonly Vector3 PastureGate = new Vector3(-11f, 0f, 15.5f);
        public static readonly Vector3 Trough = new Vector3(-14f, 0f, -1.5f);
        public static readonly Vector3 Haystack = new Vector3(-23f, 0f, 9f);
        public static readonly Vector3 MilkCans = new Vector3(-8.6f, 0f, 3.6f);
        public static readonly Vector3 PlayerSpawn = new Vector3(1.5f, 0f, 3.5f);
        public static readonly Vector3 TractorSpot = new Vector3(22f, 0f, 9.5f);
        public static readonly Vector3 PickupSpot = new Vector3(9f, 0f, -10.5f);
        public static readonly Vector3 MotoSpot = new Vector3(4.2f, 0f, 6.2f);

        // Bölgeler
        public static readonly Rect BarnYard = Rect.MinMaxRect(-22f, -8f, -7f, 2.5f);
        public static readonly Rect CoopYard = Rect.MinMaxRect(7.5f, -6f, 17f, 2.5f);
        public static readonly Rect Pasture = Rect.MinMaxRect(-32f, 17f, -11f, 31f);
        public static readonly Rect HouseYard = Rect.MinMaxRect(-5f, -4f, 7f, 6f);
        public static readonly Rect Field = Rect.MinMaxRect(18f, 12f, 33f, 27f);
        public const float RoadZ = -14.5f;
        public const float RoadHalfWidth = 1.8f;

        // Yürünemeyen bina tabanları (oyuncu bunların etrafından dolaşır)
        public static readonly Rect[] Obstacles =
        {
            Rect.MinMaxRect(-5.5f, 8.2f, 5.5f, 11f),     // ev
            Rect.MinMaxRect(-21f, 6.2f, -9f, 9f),        // ahır
            Rect.MinMaxRect(9.5f, 5.3f, 15.5f, 7.5f),    // kümes
            Rect.MinMaxRect(-8f, 13.4f, -3f, 15f),       // depo
        };

        public static Vector3 FieldCenter() => new Vector3(Field.center.x, 0f, Field.center.y);

        public static Vector3 ToWorld(Vector2 xz) => new Vector3(xz.x, 0f, xz.y);
        public static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        public static Vector3 RandomIn(Rect r, float margin = 0.6f) =>
            new Vector3(Random.Range(r.xMin + margin, r.xMax - margin), 0f, Random.Range(r.yMin + margin, r.yMax - margin));

        static float SmoothRect(Vector2 p, Rect r, float soft)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return 1f - Mathf.Clamp01(d / soft);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b, float width)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            float d = (p - (a + ab * t)).magnitude;
            return 1f - Mathf.Clamp01((d - width * 0.5f) / 1.2f);
        }

        /// <summary>0..1 toprak (avlu ve patika) yoğunluğu.</summary>
        public static float DirtMask(Vector2 p)
        {
            float m = 0f;
            m = Mathf.Max(m, SmoothRect(p, BarnYard, 1.8f));
            m = Mathf.Max(m, SmoothRect(p, CoopYard, 1.4f) * 0.9f);
            m = Mathf.Max(m, SmoothRect(p, HouseYard, 2.2f) * 0.85f);
            m = Mathf.Max(m, 1f - Mathf.Clamp01((Mathf.Abs(p.y - RoadZ) - RoadHalfWidth) / 1.0f));
            m = Mathf.Max(m, Segment(p, new Vector2(2f, RoadZ), new Vector2(1.5f, 4f), 2.2f));
            m = Mathf.Max(m, Segment(p, new Vector2(-3f, 4f), new Vector2(-10f, 15f), 1.8f) * 0.85f);
            m = Mathf.Max(m, Segment(p, new Vector2(4f, 2f), new Vector2(10f, 2.5f), 1.6f) * 0.8f);
            return m;
        }

        /// <summary>0..1 taş yol: köy yolu ve evden yola inen patika.</summary>
        public static float RoadMask(Vector2 p)
        {
            float m = 1f - Mathf.Clamp01((Mathf.Abs(p.y - RoadZ) - RoadHalfWidth) / 0.8f);
            return Mathf.Max(m, Segment(p, new Vector2(2f, RoadZ), new Vector2(1.5f, 4f), 1.8f));
        }

        public static float PastureMask(Vector2 p) => SmoothRect(p, Pasture, 2.5f);
        public static float FieldMask(Vector2 p) => SmoothRect(p, Field, 0.8f);
    }
}
