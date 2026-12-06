// Sürünün dünyadaki görünümü: her hayvan için bir kukla, gezinme yapay zekâsı, durum baloncukları.
// Tek Update döngüsü; hayvan sayısı yüzleri bulsa da hafif kalır.
using System.Collections.Generic;
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public sealed class AnimalTag : MonoBehaviour { public int Id; }

    public sealed class HerdView : MonoBehaviour
    {
        sealed class Agent
        {
            public int Id;
            public Species Sp;
            public Transform Root;
            public Puppet Puppet;
            public Vector3 Target;
            public float Wait;
            public float Speed;
            public bool Moving;
            public MeshRenderer Bubble;
            public string BubbleKind = "";
            public float Scale = 1f;
            public bool Hidden;
            public float GatherUntil;
            public Vector3 GatherPoint;
        }

        readonly Dictionary<int, Agent> _agents = new Dictionary<int, Agent>();
        readonly List<int> _remove = new List<int>();
        readonly Dictionary<string, Texture2D> _bubbles = new Dictionary<string, Texture2D>();
        GameState _s;
        float _hour = 8f;
        int _highlight = -1;

        public float Hour { set { _hour = value; } }

        public void Sync(GameState s)
        {
            _s = s;
            var seen = new HashSet<int>();
            foreach (var a in s.animals)
            {
                seen.Add(a.id);
                Agent ag;
                if (!_agents.TryGetValue(a.id, out ag)) { ag = Spawn(a); _agents[a.id] = ag; }
                // Yavrular büyüdükçe ölçek artar
                var sp = Defs.Sp(a.Sp);
                float scale = sp.AdultAge > 0 ? Mathf.Lerp(0.5f, 1f, Mathf.Clamp01((float)a.age / sp.AdultAge)) : 1f;
                if (!Mathf.Approximately(scale, ag.Scale)) { ag.Scale = scale; ag.Root.localScale = new Vector3(scale, scale, scale); }
                SetBubble(ag, a.IsSick ? "sick" : a.hunger > 0 ? "hungry" : "");
            }
            _remove.Clear();
            foreach (var kv in _agents) if (!seen.Contains(kv.Key)) _remove.Add(kv.Key);
            foreach (var id in _remove) { Destroy(_agents[id].Root.gameObject); _agents.Remove(id); }
        }

        Agent Spawn(AnimalState a)
        {
            var go = new GameObject(a.Sp + "_" + a.id);
            go.transform.SetParent(transform, false);
            var ag = new Agent { Id = a.id, Sp = a.Sp, Root = go.transform };
            ag.Puppet = Puppet.Create(Rigs.ForBreed(a.breed), go.transform, "kukla");
            ag.Puppet.SetFacing(Random.value > 0.5f);
            ag.Puppet.StrideLength = a.Sp == Species.Cow ? 1.3f : a.Sp == Species.Chicken ? 0.25f : a.Sp == Species.Goose ? 0.4f : 0.8f;
            ag.Speed = a.Sp == Species.Cow ? 0.9f : a.Sp == Species.Sheep ? 1.1f : a.Sp == Species.Chicken ? 1.3f : a.Sp == Species.Goose ? 1.0f : 2.2f;
            go.transform.position = Home(a.Sp);
            ag.Target = go.transform.position;
            ag.Wait = Random.Range(0f, 3f);
            // Dokunma için çarpıştırıcı (kameraya bakan kutu)
            // Kukla nesnesi kameraya bakar; çarpıştırıcı onun yerel ekseninde doğru hizalanır.
            var size = ColliderSize(a.Sp);
            var col = ag.Puppet.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y * 0.5f, 0f);
            col.size = new Vector3(size.x, size.y, 0.5f);
            go.AddComponent<AnimalTag>().Id = a.id;
            return ag;
        }

        static Vector2 ColliderSize(Species s)
        {
            switch (s)
            {
                case Species.Cow: return new Vector2(2.6f, 1.7f);
                case Species.Sheep: return new Vector2(1.6f, 1.2f);
                case Species.Chicken: return new Vector2(0.8f, 0.7f);
                case Species.Goose: return new Vector2(1.2f, 1f);
                default: return new Vector2(1.4f, 1.1f);
            }
        }

        Rect Zone(Species sp)
        {
            bool grazing = _s != null && _s.today.grazed && Calendar.GrazingOpen(Calendar.Of(_s.day).Month) && _hour >= 7.5f && _hour < 18.5f;
            switch (sp)
            {
                case Species.Cow:
                case Species.Sheep: return grazing ? FarmLayout.Pasture : FarmLayout.BarnYard;
                case Species.Chicken:
                case Species.Goose: return FarmLayout.CoopYard;
                default: return FarmLayout.HouseYard;
            }
        }

        static Vector3 Home(Species sp)
        {
            switch (sp)
            {
                case Species.Cow:
                case Species.Sheep: return FarmLayout.RandomIn(FarmLayout.BarnYard, 1.5f);
                case Species.Chicken:
                case Species.Goose: return FarmLayout.RandomIn(FarmLayout.CoopYard, 1f);
                default: return FarmLayout.DogHouse + new Vector3(Random.Range(-1.5f, 1.5f), 0, -1.6f);
            }
        }

        static Vector3 NightSpot(Species sp)
        {
            switch (sp)
            {
                case Species.Cow:
                case Species.Sheep: return FarmLayout.Barn + new Vector3(Random.Range(-2.5f, 2.5f), 0, -1.2f);
                case Species.Chicken:
                case Species.Goose: return FarmLayout.Coop + new Vector3(Random.Range(-0.6f, 0.6f), 0, -0.9f);
                default: return FarmLayout.DogHouse + new Vector3(Random.Range(-0.4f, 0.4f), 0, -1f);
            }
        }

        /// <summary>Belli türdeki hayvanları bir noktada toplar (yemlemede yalağa gelirler).</summary>
        public void Gather(Vector3 point, float seconds, bool ruminants, bool poultry)
        {
            foreach (var ag in _agents.Values)
            {
                bool r = ag.Sp == Species.Cow || ag.Sp == Species.Sheep;
                bool p = ag.Sp == Species.Chicken || ag.Sp == Species.Goose;
                if ((r && ruminants) || (p && poultry))
                {
                    ag.GatherUntil = Time.time + seconds;
                    ag.GatherPoint = point + new Vector3(Random.Range(-2.2f, 2.2f), 0, Random.Range(-1.5f, -0.3f));
                    ag.Target = ag.GatherPoint;
                    ag.Wait = 0f;
                }
            }
        }

        public void Highlight(int id)
        {
            if (_highlight == id) return;
            Agent ag;
            if (_highlight >= 0 && _agents.TryGetValue(_highlight, out ag)) ag.Puppet.SetHighlight(0f);
            _highlight = id;
            if (id >= 0 && _agents.TryGetValue(id, out ag)) ag.Puppet.SetHighlight(1f);
        }

        public Vector3? PositionOf(int id) { Agent ag; return _agents.TryGetValue(id, out ag) ? ag.Root.position : (Vector3?)null; }

        /// <summary>Gece geçişinden sonra hayvanları doğru yerlere ışınlar.</summary>
        public void Scatter()
        {
            foreach (var ag in _agents.Values)
            {
                ag.Root.position = FarmLayout.RandomIn(Zone(ag.Sp), 1f);
                ag.Target = ag.Root.position;
                ag.Wait = Random.Range(0f, 2f);
            }
        }

        void SetBubble(Agent ag, string kind)
        {
            if (ag.BubbleKind == kind) return;
            ag.BubbleKind = kind;
            if (string.IsNullOrEmpty(kind)) { if (ag.Bubble != null) ag.Bubble.gameObject.SetActive(false); return; }
            Texture2D tex;
            if (!_bubbles.TryGetValue(kind, out tex)) { tex = Art.LoadOr("UI/balon_" + kind, () => Placeholders.Bubble(kind)); _bubbles[kind] = tex; }
            if (ag.Bubble == null)
            {
                float h = ColliderSize(ag.Sp).y + 0.25f;
                ag.Bubble = Art.Billboard("Balon", tex, ag.Root, ag.Root.position + Art.BillboardRotation * new Vector3(0f, h, -0.15f), 0.55f, 0f, false);
            }
            ag.Bubble.sharedMaterial = Art.MaterialFor(tex);
            ag.Bubble.gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool night = _hour >= 20.2f || _hour < 6f;
            float t = Time.time;
            foreach (var ag in _agents.Values)
            {
                var pos = ag.Root.position;
                bool gathering = ag.GatherUntil > t;
                if (night && !gathering)
                {
                    if (ag.Wait > -1f) { ag.Target = NightSpot(ag.Sp); ag.Wait = -2f; }
                }
                else if (ag.Wait == -2f) { ag.Wait = 0f; ag.Target = FarmLayout.RandomIn(Zone(ag.Sp), 1f); }

                var to = ag.Target - pos; to.y = 0f;
                float dist = to.magnitude;
                float speed = ag.Speed * (night ? 0.8f : 1f);
                if (dist > 0.08f && (ag.Wait <= 0f || ag.Wait == -2f))
                {
                    var dir = to / dist;
                    pos += dir * Mathf.Min(dist, speed * dt);
                    ag.Root.position = pos;
                    if (Mathf.Abs(dir.x) > 0.2f) ag.Puppet.SetFacing(dir.x > 0f);
                    ag.Puppet.Pose = Pose.Walk;
                    ag.Puppet.Speed = speed;
                    ag.Moving = true;
                }
                else
                {
                    if (ag.Moving) { ag.Moving = false; if (ag.Wait != -2f) ag.Wait = Random.Range(3f, 9f); }
                    ag.Puppet.Speed = 0f;
                    bool canGraze = ag.Sp != Species.Dog;
                    if (night) ag.Puppet.Pose = ag.Sp == Species.Dog ? Pose.Sleep : Pose.Idle;
                    else ag.Puppet.Pose = canGraze && (gathering || (ag.Id + (int)(t * 0.2f)) % 3 != 0) ? Pose.Graze : Pose.Idle;
                    if (ag.Wait > 0f)
                    {
                        ag.Wait -= dt;
                        if (ag.Wait <= 0f) { ag.Wait = 0f; ag.Target = gathering ? ag.GatherPoint : FarmLayout.RandomIn(Zone(ag.Sp), 1f); }
                    }
                }
                // Gece kanatlılar kümese girer (gizlenir)
                bool hide = night && (ag.Sp == Species.Chicken || ag.Sp == Species.Goose) && dist < 0.3f;
                if (hide != ag.Hidden) { ag.Hidden = hide; ag.Puppet.SetVisible(!hide); }
                ag.Puppet.Tick(dt);
            }
        }
    }
}
