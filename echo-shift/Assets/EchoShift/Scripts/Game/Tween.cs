// ECHO SHIFT - Küçük, bağımlılıksız tween sistemi (DOTween gerekmez).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.Game
{
    public enum Ease { Linear, OutQuad, InQuad, OutBack, OutElastic, InOutSine, OutCubic }

    public sealed class Tween : MonoBehaviour
    {
        sealed class Item
        {
            public object Owner;
            public float Delay, Duration, T;
            public Ease Ease;
            public Action<float> Step;
            public Action Done;
            public bool Unscaled;
        }

        static Tween _inst;
        readonly List<Item> _items = new List<Item>();
        readonly List<Item> _adding = new List<Item>();

        static Tween Inst
        {
            get
            {
                if (_inst == null)
                {
                    var go = new GameObject("[Tween]");
                    DontDestroyOnLoad(go);
                    _inst = go.AddComponent<Tween>();
                }
                return _inst;
            }
        }

        /// <summary>owner: aynı owner'a ait eski tweenleri iptal etmek için (null olabilir).</summary>
        public static void Run(object owner, float duration, Ease ease, Action<float> step, Action done = null,
                               float delay = 0f, bool unscaled = true)
        {
            var it = new Item { Owner = owner, Duration = Mathf.Max(0.0001f, duration), Ease = ease, Step = step, Done = done, Delay = delay, Unscaled = unscaled };
            Inst._adding.Add(it);
        }

        public static void Kill(object owner)
        {
            if (_inst == null || owner == null) return;
            _inst._items.RemoveAll(i => i.Owner == owner);
            _inst._adding.RemoveAll(i => i.Owner == owner);
        }

        public static void Delay(object owner, float seconds, Action done)
        {
            Run(owner, seconds, Ease.Linear, null, done);
        }

        void Update()
        {
            if (_adding.Count > 0) { _items.AddRange(_adding); _adding.Clear(); }
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (i >= _items.Count) continue;
                var it = _items[i];
                float dt = it.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                if (it.Delay > 0f) { it.Delay -= dt; continue; }
                it.T += dt;
                float k = Mathf.Clamp01(it.T / it.Duration);
                try
                {
                    if (it.Step != null) it.Step(Apply(it.Ease, k));
                }
                catch (Exception e) { Debug.LogException(e); k = 1f; }
                if (k >= 1f)
                {
                    _items.Remove(it);
                    if (it.Done != null)
                    {
                        try { it.Done(); } catch (Exception e) { Debug.LogException(e); }
                    }
                }
            }
        }

        public static float Apply(Ease e, float t)
        {
            switch (e)
            {
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InQuad: return t * t;
                case Ease.OutCubic: { float u = 1f - t; return 1f - u * u * u; }
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1f; float u = t - 1f; return 1f + c3 * u * u * u + c1 * u * u; }
                case Ease.OutElastic:
                    if (t <= 0f || t >= 1f) return t;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
            }
            return t;
        }
    }
}
