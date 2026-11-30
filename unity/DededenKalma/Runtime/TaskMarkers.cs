// İş işaretleri: bugün bir binada yapılacak iş varsa binanın üstünde, o işin simgesiyle zıplayan bir balon.
// Ahır: sağım / yem / temizlik, kümes: yem / temizlik, otlak: otlatma, köy yolu: pazar / gündelik,
// yem deposu: yem azaldı, ev: yapacak iş kalmadı → uyu. Ayarlardaki "İpuçları" kapatılırsa gizlenir.
using System.Collections.Generic;
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public sealed class TaskMarkers : MonoBehaviour
    {
        sealed class Marker
        {
            public Transform Root;
            public MeshRenderer Icon;
            public Vector3 Base;
            public float Phase;
        }

        readonly Dictionary<Spot, Marker> _markers = new Dictionary<Spot, Marker>();
        WorldView _world;
        Texture2D _bubble;
        float _t;

        public void Init(WorldView world)
        {
            _world = world;
            var p = new Paint(128, 150);
            var white = new Color(0.99f, 0.98f, 0.95f);
            var edge = new Color(0.86f, 0.62f, 0.12f);
            p.Circle(64, 86, 60, edge, 0f, 0f);
            p.Polygon(new[] { new Vector2(46, 36), new Vector2(64, 2), new Vector2(82, 36) }, edge, 0f);
            p.Circle(64, 86, 53, white, 0.08f, 0f);
            p.Polygon(new[] { new Vector2(52, 40), new Vector2(64, 14), new Vector2(76, 40) }, white, 0f);
            _bubble = p.ToTexture("PH_marker_bubble");
        }

        Marker Get(Spot spot)
        {
            Marker m;
            if (_markers.TryGetValue(spot, out m)) return m;
            var target = _world.Get(spot);
            if (target == null) return null;
            m = new Marker { Phase = _markers.Count * 0.9f };
            var go = new GameObject("Isaret_" + spot);
            go.transform.SetParent(transform, false);
            m.Root = go.transform;
            float h = target.Renderer != null ? target.Renderer.bounds.max.y : 3f;
            m.Base = target.transform.position + new Vector3(0f, h + 0.35f, -0.2f);
            go.transform.position = m.Base;
            Art.Billboard("Balon", _bubble, go.transform, m.Base, 1.25f, 0f, false);
            // Simge balonun önünde (kameraya doğru) ve ortasında
            m.Icon = Art.Billboard("Simge", Texture2D.whiteTexture, go.transform, m.Base + Art.BillboardRotation * new Vector3(0f, 0.45f, -0.02f), 0.78f, 0f, false);
            _markers[spot] = m;
            return m;
        }

        void Show(Spot spot, string icon)
        {
            var m = Get(spot);
            if (m == null) return;
            var tex = Art.Load("UI/" + icon);
            if (tex == null) { m.Root.gameObject.SetActive(false); return; }
            var r = Art.OpaqueRect(tex);
            float w = 0.78f, hgt = w * r.height / Mathf.Max(1f, r.width);
            if (hgt > 0.78f) { w *= 0.78f / hgt; hgt = 0.78f; }
            m.Icon.sharedMaterial = Art.MaterialFor(tex);
            m.Icon.transform.localScale = new Vector3(w, hgt, 1f);
            // Alt pivotlu olduğu için kısa simgeleri balonun ortasına it
            m.Icon.transform.position = m.Root.position + Art.BillboardRotation * new Vector3(0f, 0.45f + (0.78f - hgt) * 0.5f, -0.02f);
            m.Root.gameObject.SetActive(true);
        }

        void Hide(Spot spot) { Marker m; if (_markers.TryGetValue(spot, out m)) m.Root.gameObject.SetActive(false); }

        bool Can(Simulation sim, FarmTask t) => sim.TaskBlocker(t) == null;

        /// <summary>Durum değişince hangi binada hangi işaretin görüneceğini hesaplar.</summary>
        public void Refresh(Simulation sim, bool enabled)
        {
            var s = sim.S;
            foreach (var key in new[] { Spot.Barn, Spot.Coop, Spot.Pasture, Spot.Road, Spot.Shed, Spot.House }) Hide(key);
            if (!enabled || s.gameOver) return;

            bool feedAtBarn = sim.HasRuminants() || sim.Count(Species.Dog) > 0;
            int poultry = sim.Count(Species.Chicken) + sim.Count(Species.Goose);
            bool any = false;

            if (Can(sim, FarmTask.Milk)) { Show(Spot.Barn, "ikon_milk"); any = true; }
            else if (feedAtBarn && Can(sim, FarmTask.Feed)) { Show(Spot.Barn, "ikon_feed"); any = true; }
            else if (Can(sim, FarmTask.CleanBarn) && s.hygBarn < 60 && sim.HasRuminants()) { Show(Spot.Barn, "ikon_pitchfork"); any = true; }

            if (!feedAtBarn && poultry > 0 && Can(sim, FarmTask.Feed)) { Show(Spot.Coop, "ikon_feed"); any = true; }
            else if (poultry > 0 && Can(sim, FarmTask.CleanCoop) && s.hygCoop < 60) { Show(Spot.Coop, "ikon_pitchfork"); any = true; }

            if (Can(sim, FarmTask.Graze)) { Show(Spot.Pasture, "ikon_hay"); any = true; }

            if (sim.MarketBlocker() == null && (sim.Count(Species.Cow) == 0 ? s.money >= sim.BuyPrice(Defs.Breed("cow.yerli"), false) + sim.TransportFee(Species.Cow) : true))
            { Show(Spot.Road, "ikon_market"); any = true; }
            else if (Can(sim, FarmTask.DayJob)) { Show(Spot.Road, "ikon_money"); any = true; }

            if (s.animals.Count > 0 && sim.FeedDaysLeft() < 3 && s.money > 300) { Show(Spot.Shed, "ikon_feed"); any = true; }

            if (!any) Show(Spot.House, "ikon_bed");
        }

        void Update()
        {
            _t += Time.deltaTime;
            foreach (var m in _markers.Values)
            {
                if (!m.Root.gameObject.activeSelf) continue;
                float y = Mathf.Abs(Mathf.Sin(_t * 2.6f + m.Phase)) * 0.25f;
                m.Root.position = m.Base + new Vector3(0f, y, 0f);
            }
        }
    }
}
