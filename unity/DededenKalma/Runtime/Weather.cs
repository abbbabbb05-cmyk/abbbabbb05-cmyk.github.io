// Hava efektleri: kışın kar, sonbahar/ilkbaharda ara sıra yağmur. Parçacıklar kamerayı izler (ucuz).
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public sealed class Weather : MonoBehaviour
    {
        ParticleSystem _snow, _rain;
        Transform _cam;

        public void Init(Transform cam)
        {
            _cam = cam;
            _snow = Make("Kar", new Color(1f, 1f, 1f, 0.9f), 0.06f, 0.14f, 1.2f, 2.2f, 220);
            _rain = Make("Yagmur", new Color(0.75f, 0.82f, 0.95f, 0.55f), 0.025f, 0.04f, 14f, 18f, 500);
            var rr = _rain.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.Stretch;
            rr.lengthScale = 6f;
        }

        ParticleSystem Make(string name, Color c, float sizeMin, float sizeMax, float speedMin, float speedMax, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = c;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = max / 5f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(46f, 30f, 1f);
            var noise = ps.noise;
            noise.enabled = speedMax < 5f;
            noise.strength = 0.4f;
            noise.frequency = 0.3f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default"));
            mat.color = c;
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        public void Set(Season season, int day)
        {
            // Gün numarasına bağlı sabit "rastgele" hava: aynı gün hep aynı hava.
            uint h = (uint)day * 2654435761u;
            float roll = (h >> 8) / 16777216f;
            bool snow = season == Season.Winter && roll < 0.55f;
            bool rain = !snow && (season == Season.Spring || season == Season.Autumn) && roll < 0.22f;
            Toggle(_snow, snow);
            Toggle(_rain, rain);
        }

        static void Toggle(ParticleSystem ps, bool on)
        {
            if (on && !ps.isPlaying) ps.Play();
            else if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void LateUpdate()
        {
            if (_cam == null) return;
            var p = _cam.position + _cam.forward * 18f;
            p.y = 16f;
            transform.position = p;
        }
    }
}
