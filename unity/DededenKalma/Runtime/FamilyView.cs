// Aile köyde görünür: Zeynep görevine göre evde/ahırda ya da gündelikte (görünmez),
// çocuklar hafta içi 08–15 okulda, diğer saatlerde avluda oynar ya da hafta sonu yardım eder. Gece hepsi içeride.
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public sealed class FamilyView : MonoBehaviour
    {
        sealed class Npc
        {
            public string Id;
            public Puppet Puppet;
            public Transform Root;
            public Vector3 Target;
            public float Wait;
            public float Speed;
            public bool Visible = true;
        }

        Npc[] _npcs;
        GameState _s;
        float _hour = 8f;

        public float Hour { set { _hour = value; } }

        public void Init()
        {
            _npcs = new[] { Make("zeynep", 1.5f), Make("elif", 2.1f), Make("ali", 2.4f) };
        }

        Npc Make(string id, float speed)
        {
            var go = new GameObject("Aile_" + id);
            go.transform.SetParent(transform, false);
            go.transform.position = FarmLayout.House + new Vector3(Random.Range(-2f, 2f), 0, -3f);
            var n = new Npc { Id = id, Root = go.transform, Speed = speed, Target = go.transform.position, Wait = Random.Range(0f, 3f) };
            n.Puppet = Puppet.Create(Rigs.ForCharacter(id), go.transform, id);
            // Dokununca bilgi kartı (kim, ne yapıyor, görevi değiştir)
            var col = n.Puppet.gameObject.AddComponent<BoxCollider>();
            float h = Rigs.CharacterHeight(id);
            col.center = new Vector3(0f, h * 0.5f, 0f);
            col.size = new Vector3(0.9f, h, 0.4f);
            var it = go.AddComponent<Interactable>();
            it.Spot = Spot.Info; it.InfoKey = "family." + id; it.AlphaTest = false;
            n.Puppet.StrideLength = id == "zeynep" ? 0.85f : 0.6f;
            return n;
        }

        public void Sync(GameState s) { _s = s; }

        Rect Zone(Npc n, out bool visible)
        {
            visible = true;
            bool night = _hour >= 20f || _hour < 6.5f;
            if (_s == null || night) { visible = false; return FarmLayout.HouseYard; }
            var d = Calendar.Of(_s.day);
            if (n.Id == "zeynep")
            {
                var t = (WifeTask)_s.wifeTask;
                if (t == WifeTask.Work && _s.today.wifeJobAvailable && _hour < 18f) { visible = false; return FarmLayout.HouseYard; }
                return t == WifeTask.Help ? FarmLayout.BarnYard : FarmLayout.HouseYard;
            }
            bool weekend = Calendar.IsWeekend(d.Weekday);
            if (!weekend && _hour >= 8f && _hour < 15f) { visible = false; return FarmLayout.HouseYard; }
            if (weekend && _s.kidsHelp) return n.Id == "elif" ? FarmLayout.CoopYard : FarmLayout.BarnYard;
            return FarmLayout.HouseYard;
        }

        void Update()
        {
            if (_npcs == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (var n in _npcs)
            {
                bool visible;
                var zone = Zone(n, out visible);
                if (visible != n.Visible)
                {
                    n.Visible = visible;
                    n.Puppet.SetVisible(visible);
                    // Görünmez olunca kapıdan çıkıp girmiş gibi evin önünden başla
                    if (visible) { n.Root.position = FarmLayout.House + new Vector3(0.5f, 0, -2.6f); n.Target = FarmLayout.RandomIn(zone, 0.8f); }
                }
                if (!visible) continue;
                if (!zone.Contains(new Vector2(n.Target.x, n.Target.z))) { n.Target = FarmLayout.RandomIn(zone, 0.8f); n.Wait = 0f; }

                var pos = n.Root.position;
                var to = n.Target - pos; to.y = 0;
                float dist = to.magnitude;
                if (dist > 0.08f && n.Wait <= 0f)
                {
                    var dir = to / dist;
                    n.Root.position = pos + dir * Mathf.Min(dist, n.Speed * dt);
                    if (Mathf.Abs(dir.x) > 0.2f) n.Puppet.SetFacing(dir.x > 0);
                    n.Puppet.Pose = Pose.Walk;
                    n.Puppet.Speed = n.Speed;
                }
                else
                {
                    n.Puppet.Speed = 0f;
                    bool working = n.Id == "zeynep" ? (WifeTask)_s.wifeTask == WifeTask.Help : _s.kidsHelp && Calendar.IsWeekend(Calendar.Of(_s.day).Weekday);
                    n.Puppet.Pose = working ? Pose.Work : Pose.Idle;
                    if (n.Wait <= 0f) n.Wait = Random.Range(2f, 7f);
                    n.Wait -= dt;
                    if (n.Wait <= 0f) { n.Wait = 0f; n.Target = FarmLayout.RandomIn(zone, 0.8f); }
                }
                n.Puppet.Tick(dt);
            }
        }
    }
}
