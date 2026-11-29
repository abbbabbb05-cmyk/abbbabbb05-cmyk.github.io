// Gece-gündüz ve mevsim ışığı. Saat, harcanan enerjiye göre ilerler (06:00 → 21:00).
// Güneşin açısı, rengi, ortam ışığı ve sis buna göre yumuşakça değişir.
using DededenKalma.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace DededenKalma
{
    public sealed class DayNight : MonoBehaviour
    {
        Light _sun;
        float _hour = 6f, _hourTarget = 6f;
        Season _season;
        static readonly int AmbientId = Shader.PropertyToID("_DK_Ambient");
        static readonly int SnowColorId = Shader.PropertyToID("_DK_SnowColor");

        public float Hour => _hour;
        public float Night { get; private set; }

        public void Init()
        {
#if UNITY_2023_1_OR_NEWER
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
#else
            foreach (var l in FindObjectsOfType<Light>())
#endif
                if (l.type == LightType.Directional) { _sun = l; break; }
            if (_sun == null)
            {
                var go = new GameObject("Gunes");
                _sun = go.AddComponent<Light>();
                _sun.type = LightType.Directional;
            }
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.85f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 140f;
            Shader.SetGlobalColor(SnowColorId, new Color(0.93f, 0.95f, 1f, 1f));
        }

        /// <summary>Enerjiye göre hedef saat: 06:00'da başlar, enerji bitince 21:00.</summary>
        public static float HourFor(GameState s) => 6f + 15f * (1f - (float)s.energy / Mathf.Max(1, s.energyMax));

        public void SetTarget(float hour, Season season, bool snap = false)
        {
            _hourTarget = hour;
            _season = season;
            if (snap) _hour = hour;
            Apply();
        }

        void Update()
        {
            if (Mathf.Abs(_hour - _hourTarget) > 0.001f)
            {
                _hour = Mathf.MoveTowards(_hour, _hourTarget, Time.deltaTime * 1.2f);
                Apply();
            }
        }

        void Apply()
        {
            // 0 = gün doğumu (06), 1 = gün batımı (20.5)
            float t = Mathf.InverseLerp(6f, 20.5f, _hour);
            float elev = Mathf.Sin(t * Mathf.PI);                       // 0..1..0
            float altitude = Mathf.Lerp(8f, _season == Season.Winter ? 38f : _season == Season.Summer ? 62f : 50f, elev);
            // Güneş güneyde: ışık kuzeye (+Z) doğru gelir, görseller önden aydınlanır, gölgeler arkaya düşer.
            // Sabah ışık batıya (-X), akşam doğuya (+X) akar.
            float azimuth = Mathf.Lerp(-70f, 70f, t);
            _sun.transform.rotation = Quaternion.Euler(altitude, azimuth, 0f);

            float dusk = 1f - Mathf.Clamp01(elev * 2.2f);                 // sabah/akşam yoğunluğu
            Night = Mathf.Clamp01((_hour - 19.2f) / 1.6f);
            Color noon = _season == Season.Winter ? new Color(0.96f, 0.97f, 1f) : new Color(1f, 0.96f, 0.88f);
            Color golden = new Color(1f, 0.68f, 0.42f);
            Color nightC = new Color(0.45f, 0.55f, 0.85f);
            Color sun = Color.Lerp(noon, golden, dusk * 0.85f);
            sun = Color.Lerp(sun, nightC, Night);
            _sun.color = sun;
            _sun.intensity = Mathf.Lerp(1.25f, 0.35f, Mathf.Max(dusk * 0.5f, Night));
            _sun.shadowStrength = Mathf.Lerp(0.85f, 0.4f, Night);

            Color amb = _season == Season.Winter ? new Color(0.56f, 0.6f, 0.68f) : _season == Season.Autumn ? new Color(0.55f, 0.52f, 0.48f) : new Color(0.52f, 0.55f, 0.58f);
            amb = Color.Lerp(amb, new Color(0.6f, 0.48f, 0.45f), dusk * 0.35f);
            amb = Color.Lerp(amb, new Color(0.16f, 0.2f, 0.34f), Night);
            Shader.SetGlobalColor(AmbientId, new Color(amb.r, amb.g, amb.b, 1f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = amb;

            Color fog = Color.Lerp(new Color(0.78f, 0.84f, 0.88f), new Color(0.95f, 0.75f, 0.6f), dusk * 0.6f);
            if (_season == Season.Winter) fog = Color.Lerp(fog, new Color(0.88f, 0.9f, 0.94f), 0.5f);
            fog = Color.Lerp(fog, new Color(0.08f, 0.1f, 0.18f), Night);
            RenderSettings.fogColor = fog;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = fog;
            }
        }
    }
}
