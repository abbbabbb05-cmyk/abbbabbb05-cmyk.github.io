// Oyuncu karakteri: dokunulan yere yürür, binaların etrafından dolaşır, iş yaparken çalışma animasyonu oynatır.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DededenKalma
{
    public sealed class PlayerAvatar : MonoBehaviour
    {
        public const float WalkSpeed = 5.2f;   // mobilde beklemesin
        Puppet _puppet;
        readonly List<Vector3> _path = new List<Vector3>(4);
        Action _onArrive;
        float _workTimer;
        Action _onWorkDone;
        Transform _marker;
        float _markerT;

        public bool Busy => _workTimer > 0f;
        public bool Moving => _path.Count > 0;

        public void Init(Vector3 pos)
        {
            transform.position = pos;
            _puppet = Puppet.Create(Rigs.ForCharacter("baba"), transform, "Baba");
            _puppet.StrideLength = 0.9f;
            BuildMarker();
        }

        void BuildMarker()
        {
            var p = new Paint(96, 96);
            p.Circle(48, 48, 40, new Color(1f, 1f, 1f, 0.9f), 0f, 0f);
            p.Circle(48, 48, 30, new Color(0, 0, 0, 0), 0f, 0f);
            for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(48, 48));
                    p.Px[y * 96 + x] = d < 40 && d > 31 ? new Color(1f, 0.97f, 0.85f, Mathf.Clamp01(Mathf.Min(40 - d, d - 31))) : new Color(1, 1, 1, 0);
                }
            var tex = p.ToTexture("PH_marker");
            var go = new GameObject("Hedef");
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Art.QuadBottom;
            var mr = go.AddComponent<MeshRenderer>();
            var m = Art.CreateMaterial(tex, 0f);
            m.SetFloat(Art.Cutoff, 0.3f);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _marker = go.transform;
            _marker.gameObject.SetActive(false);
        }

        /// <summary>Hedefe yürür; varınca onArrive çağrılır. Bina tabanlarının etrafından dolaşır.</summary>
        public void WalkTo(Vector3 target, Action onArrive)
        {
            if (Busy) return;
            target.y = 0f;
            target.x = Mathf.Clamp(target.x, FarmLayout.GroundOrigin.x + 2f, FarmLayout.GroundOrigin.x + FarmLayout.GroundSize - 2f);
            target.z = Mathf.Clamp(target.z, FarmLayout.GroundOrigin.y + 2f, FarmLayout.GroundOrigin.y + FarmLayout.GroundSize - 2f);
            target = PushOutOfObstacles(target);
            _path.Clear();
            BuildPath(transform.position, target, 0);
            _path.Add(target);
            _onArrive = onArrive;
            _marker.position = target + new Vector3(0, 0.03f, -0.5f);
            _marker.localScale = Vector3.one;
            _marker.gameObject.SetActive(true);
            _markerT = 0f;
        }

        public void Stop() { _path.Clear(); _onArrive = null; }

        public void Teleport(Vector3 p) { _path.Clear(); transform.position = p; }

        /// <summary>Çalışma animasyonu (ör. sağım, temizlik). Süre bitince onDone.</summary>
        public void Work(float seconds, Action onDone)
        {
            _path.Clear();
            _workTimer = seconds;
            _onWorkDone = onDone;
        }

        public void Face(Vector3 worldPoint) { if (Mathf.Abs(worldPoint.x - transform.position.x) > 0.05f) _puppet.SetFacing(worldPoint.x > transform.position.x); }

        static Vector3 PushOutOfObstacles(Vector3 p)
        {
            foreach (var r in FarmLayout.Obstacles)
            {
                if (!r.Contains(new Vector2(p.x, p.z))) continue;
                // En yakın kenara (çoğunlukla ön kenar) it
                float dl = p.x - r.xMin, dr = r.xMax - p.x, db = p.z - r.yMin, dt = r.yMax - p.z;
                float m = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(db, dt));
                if (m == db) p.z = r.yMin - 0.4f; else if (m == dt) p.z = r.yMax + 0.4f; else if (m == dl) p.x = r.xMin - 0.4f; else p.x = r.xMax + 0.4f;
            }
            return p;
        }

        void BuildPath(Vector3 from, Vector3 to, int depth)
        {
            if (depth > 3) return;
            foreach (var r0 in FarmLayout.Obstacles)
            {
                var r = new Rect(r0.x - 0.5f, r0.y - 0.5f, r0.width + 1f, r0.height + 1f);
                if (!SegmentHitsRect(FarmLayout.XZ(from), FarmLayout.XZ(to), r)) continue;
                // En kısa dolanma köşesini seç
                var corners = new[] { new Vector2(r.xMin - 0.3f, r.yMin - 0.3f), new Vector2(r.xMax + 0.3f, r.yMin - 0.3f), new Vector2(r.xMin - 0.3f, r.yMax + 0.3f), new Vector2(r.xMax + 0.3f, r.yMax + 0.3f) };
                Vector2 best = corners[0]; float bestCost = float.MaxValue;
                foreach (var c in corners)
                {
                    if (SegmentHitsRect(FarmLayout.XZ(from), c, new Rect(r.x + 0.2f, r.y + 0.2f, r.width - 0.4f, r.height - 0.4f))) continue;
                    float cost = Vector2.Distance(FarmLayout.XZ(from), c) + Vector2.Distance(c, FarmLayout.XZ(to));
                    if (cost < bestCost) { bestCost = cost; best = c; }
                }
                var wp = FarmLayout.ToWorld(best);
                BuildPath(from, wp, depth + 1);
                _path.Add(wp);
                BuildPath(wp, to, depth + 1);
                return;
            }
        }

        static bool SegmentHitsRect(Vector2 a, Vector2 b, Rect r)
        {
            // Liang–Barsky kırpma
            float t0 = 0f, t1 = 1f;
            float dx = b.x - a.x, dy = b.y - a.y;
            float[] p = { -dx, dx, -dy, dy };
            float[] q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(p[i]) < 1e-6f) { if (q[i] < 0) return false; continue; }
                float t = q[i] / p[i];
                if (p[i] < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            return t0 <= t1;
        }

        public void Tick(float dt)
        {
            if (_marker.gameObject.activeSelf)
            {
                _markerT += dt;
                float s = 1f + Mathf.Sin(_markerT * 6f) * 0.08f;
                _marker.localScale = new Vector3(s, s, s);
            }

            if (_workTimer > 0f)
            {
                _workTimer -= dt;
                _puppet.Pose = Pose.Work;
                _puppet.Speed = 0f;
                if (_workTimer <= 0f)
                {
                    _workTimer = 0f;
                    _puppet.Pose = Pose.Idle;
                    var cb = _onWorkDone; _onWorkDone = null;
                    cb?.Invoke();
                }
            }
            else if (_path.Count > 0)
            {
                var target = _path[0];
                var pos = transform.position;
                var to = target - pos;
                to.y = 0f;
                float step = WalkSpeed * dt;
                if (to.magnitude <= step)
                {
                    transform.position = target;
                    _path.RemoveAt(0);
                    if (_path.Count == 0)
                    {
                        _marker.gameObject.SetActive(false);
                        _puppet.Pose = Pose.Idle; _puppet.Speed = 0f;
                        var cb = _onArrive; _onArrive = null;
                        cb?.Invoke();
                    }
                }
                else
                {
                    var dir = to.normalized;
                    transform.position = pos + dir * step;
                    if (Mathf.Abs(dir.x) > 0.15f) _puppet.SetFacing(dir.x > 0);
                    _puppet.Pose = Pose.Walk;
                    _puppet.Speed = WalkSpeed;
                }
            }
            else { _puppet.Pose = Pose.Idle; _puppet.Speed = 0f; }
            _puppet.Tick(dt);
        }
    }
}
