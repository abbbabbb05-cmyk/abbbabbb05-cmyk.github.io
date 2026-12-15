// ECHO SHIFT - Tahtanın görüntüsü ve tüm oyun içi animasyonlar.
// Simülasyon tik tabanlı (0.25 sn); görüntü tikler arasında yumuşak geçiş yapar.
using System.Collections.Generic;
using EchoShift.Core;
using UnityEngine;

namespace EchoShift.Game
{
    public sealed class BoardView
    {
        public Transform Root;
        Simulation _sim;
        Board _board;
        float _yOffset;

        readonly List<ObjView> _objs = new List<ObjView>();
        readonly List<ActorView> _actors = new List<ActorView>();
        readonly Dictionary<int, SpriteRenderer> _rhythm = new Dictionary<int, SpriteRenderer>();
        readonly List<DoorView> _doors = new List<DoorView>();
        Transform _staticLayer, _dynLayer, _fxLayer;
        Transform _portal, _golden;
        SpriteRenderer _goldenSr, _goldenGlow;
        float _time;

        // ---------------- kurulum ----------------

        public void Build(Transform parent, Simulation sim, float yOffset)
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            _sim = sim; _board = sim.Board; _yOffset = yOffset;
            Root = new GameObject("Board").transform;
            Root.SetParent(parent, false);
            _staticLayer = new GameObject("Static").transform; _staticLayer.SetParent(Root, false);
            _dynLayer = new GameObject("Dynamic").transform; _dynLayer.SetParent(Root, false);
            _fxLayer = new GameObject("Fx").transform; _fxLayer.SetParent(Root, false);
            _objs.Clear(); _actors.Clear(); _rhythm.Clear(); _doors.Clear();

            for (int r = 0; r < _board.Rows; r++)
                for (int c = 0; c < _board.Cols; c++)
                    BuildTile(r, c);

            foreach (var o in _board.Objects) _objs.Add(new ObjView(this, o));
            RebuildActors();
            SyncAll(true);
        }

        /// <summary>Replay vb. için başka bir simülasyona bağlan (aynı haritayla).</summary>
        public void Bind(Simulation sim)
        {
            _sim = sim;
            for (int i = 0; i < _objs.Count; i++) _objs[i].Data = sim.Board.Objects[i];
            RebuildActors();
            SyncAll(true);
        }

        public Vector3 TilePos(int r, int c)
        {
            return new Vector3(c - (_board.Cols - 1) * 0.5f, (_board.Rows - 1) * 0.5f - r + _yOffset, 0f);
        }

        public bool WorldToTile(Vector2 w, out int r, out int c)
        {
            float fx = w.x + (_board.Cols - 1) * 0.5f;
            float fy = (_board.Rows - 1) * 0.5f + _yOffset - w.y;
            c = Mathf.RoundToInt(fx); r = Mathf.RoundToInt(fy);
            return r >= 0 && c >= 0 && r < _board.Rows && c < _board.Cols;
        }

        void BuildTile(int r, int c)
        {
            var t = _board.Tiles[r, c];
            var p = TilePos(r, c);
            bool checker = (r + c) % 2 == 0;
            Color floor = checker ? Palette.Floor : Color.Lerp(Palette.Floor, Palette.FloorEdge, 0.25f);
            if (t != Tile.Wall && t != Tile.Void && t != Tile.Rhythm && Gfx.Custom("floor") != null)
            {
                Spr.Fit("FloorArt", _staticLayer, Gfx.Custom("floor"), checker ? Color.white : new Color(0.93f, 0.93f, 1f), 1, 1.0f, p.x, p.y);
                floor = new Color(0, 0, 0, 0);
            }
            switch (t)
            {
                case Tile.Wall:
                    if (NeighborWalkable(r, c) && Gfx.Custom("wall") != null)
                        Spr.Fit("Wall", _staticLayer, Gfx.Custom("wall"), Color.white, 1, 1.02f, p.x, p.y);
                    else if (NeighborWalkable(r, c))
                    {
                        Spr.Make("Wall", _staticLayer, "tile", Palette.Wall, 1, 1.02f, p.x, p.y);
                        Spr.Make("WallTop", _staticLayer, "tile", Palette.WallTop, 2, 0.86f, p.x, p.y + 0.06f);
                    }
                    break;
                case Tile.Floor:
                    Spr.Make("Floor", _staticLayer, "tile", floor, 1, 1f, p.x, p.y);
                    break;
                case Tile.Void:
                    break; // arka plandaki yıldızlar görünür
                case Tile.Plate:
                {
                    Spr.Make("Floor", _staticLayer, "tile", floor, 1, 1f, p.x, p.y);
                    var col = Palette.Group[_board.Group[r, c] - 'a'];
                    Spr.Make("Plate", _staticLayer, "rounded", Palette.WithA(col, 0.35f), 3, 0.62f, p.x, p.y);
                    Spr.Make("PlateRing", _staticLayer, "ringthin", col, 4, 0.7f, p.x, p.y);
                    break;
                }
                case Tile.Door:
                {
                    Spr.Make("Floor", _staticLayer, "tile", floor, 1, 1f, p.x, p.y);
                    _doors.Add(new DoorView(this, r, c, _board.Group[r, c] - 'a'));
                    break;
                }
                case Tile.Exit:
                {
                    Spr.Make("Floor", _staticLayer, "tile", floor, 1, 1f, p.x, p.y);
                    var portal = new GameObject("Portal").transform;
                    portal.SetParent(_staticLayer, false);
                    portal.localPosition = p;
                    Spr.Make("Glow", portal, "glow", Palette.WithA(Palette.TimeEnergy, 0.55f), 3, 1.6f);
                    if (Gfx.Custom("portal") != null)
                    {
                        Spr.Fit("Ring1", portal, Gfx.Custom("portal"), Color.white, 4, 1.05f);
                        Spr.Make("Ring2", portal, "ringthin", Palette.WithA(Palette.Gold, 0.6f), 5, 0.6f);
                    }
                    else
                    {
                        Spr.Make("Ring1", portal, "gear", Palette.TimeEnergy, 4, 0.8f);
                        Spr.Make("Ring2", portal, "ring", Palette.Gold, 5, 0.5f);
                    }
                    Spr.Make("Core", portal, "circle", Color.white, 6, 0.22f);
                    _portal = portal;
                    break;
                }
                case Tile.Rhythm:
                {
                    var sr = Spr.Make("Rhythm", _staticLayer, "tile", Palette.Rhythm, 2, 0.9f, p.x, p.y);
                    _rhythm[r * _board.Cols + c] = sr;
                    break;
                }
            }
            if (r == _board.GoldenR && c == _board.GoldenC)
            {
                _golden = new GameObject("Golden").transform;
                _golden.SetParent(_dynLayer, false);
                _golden.localPosition = p;
                _goldenGlow = Spr.Make("Glow", _golden, "glow", Palette.WithA(Palette.Gold, 0.5f), 8, 1.1f);
                _goldenSr = Gfx.Custom("golden") != null
                    ? Spr.Fit("Star", _golden, Gfx.Custom("golden"), Color.white, 9, 0.6f)
                    : Spr.Make("Star", _golden, "star", Palette.Gold, 9, 0.5f);
            }
        }

        bool NeighborWalkable(int r, int c)
        {
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    int nr = r + dr, nc = c + dc;
                    if (_board.InBounds(nr, nc) && _board.Tiles[nr, nc] != Tile.Wall) return true;
                }
            return false;
        }

        void RebuildActors()
        {
            foreach (var a in _actors) a.Destroy();
            _actors.Clear();
            for (int i = 0; i < _sim.Actors.Count; i++)
                _actors.Add(new ActorView(this, _dynLayer, _sim.Actors[i].IsEcho ? i : -1));
        }

        // ---------------- güncelleme ----------------

        /// <summary>Tur yeniden başladığında: geri sarma efektiyle her şeyi baştaki hâle getir.</summary>
        public void OnRoundStart(bool rewindFx)
        {
            RebuildActors();
            SyncAll(true);
            if (rewindFx)
            {
                var sp = TilePos(_board.StartR, _board.StartC);
                Burst(sp, Palette.TimeEnergy, 14, 2.2f);
                RingPulse(sp, Palette.TimeEnergy, 3.5f, 0.5f);
            }
        }

        void SyncAll(bool instant)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                var a = _sim.Actors[i];
                _actors[i].SetTile(TilePos(a.R, a.C), TilePos(a.R, a.C));
            }
            foreach (var o in _objs) o.Sync(instant);
            foreach (var d in _doors) d.Set(_sim.DoorOpen[d.Group], instant);
            if (_golden != null) _golden.gameObject.SetActive(!_sim.GoldenTaken);
        }

        /// <summary>Bir tikin olaylarını görsele dönüştürür.</summary>
        public void OnTick(List<GameEvent> events)
        {
            for (int i = 0; i < _actors.Count && i < _sim.Actors.Count; i++)
            {
                var a = _sim.Actors[i];
                _actors[i].SetTile(_actors[i].Target, TilePos(a.R, a.C));
            }
            foreach (var e in events)
            {
                switch (e.Type)
                {
                    case EvType.Moved:
                        if (e.Actor >= 0 && e.Actor < _actors.Count)
                        {
                            _actors[e.Actor].Hop(TilePos(e.FromR, e.FromC), TilePos(e.R, e.C));
                            if (!_sim.Actors[e.Actor].IsEcho) AudioManager.I.Play("step", 0.5f, 1f, true);
                        }
                        break;
                    case EvType.Stole:
                        _objs[e.Obj].Sync(false);
                        Flow(TilePos(e.R, e.C), ActorPos(e.Actor), Palette.TimeEnergy);
                        if (!_sim.Actors[e.Actor].IsEcho)
                        {
                            FloatText(TilePos(e.R, e.C) + Vector3.up * 0.3f, "+" + e.Value, Palette.TimeEnergy);
                            AudioManager.I.Play("steal");
                            Haptics.Light();
                        }
                        else AudioManager.I.Play("steal", 0.35f, 1.15f);
                        break;
                    case EvType.Gave:
                        _objs[e.Obj].Sync(false);
                        Flow(ActorPos(e.Actor), TilePos(e.R, e.C), Palette.Gold);
                        if (!_sim.Actors[e.Actor].IsEcho)
                        {
                            FloatText(TilePos(e.R, e.C) + Vector3.up * 0.3f, "-" + e.Value, Palette.Gold);
                            Haptics.Light();
                        }
                        AudioManager.I.Play("give", _sim.Actors[e.Actor].IsEcho ? 0.35f : 1f);
                        break;
                    case EvType.DoorOpened:
                    case EvType.DoorClosed:
                        foreach (var d in _doors) if (d.Group == e.Value) d.Set(e.Type == EvType.DoorOpened, false);
                        AudioManager.I.Play("door", 0.6f, e.Type == EvType.DoorOpened ? 1.1f : 0.9f);
                        break;
                    case EvType.GoldenTaken:
                        if (_golden != null)
                        {
                            Burst(_golden.localPosition, Palette.Gold, 16, 2.5f);
                            FloatText(_golden.localPosition + Vector3.up * 0.4f, "★", Palette.Gold);
                            _golden.gameObject.SetActive(false);
                        }
                        AudioManager.I.Play("golden");
                        Haptics.Medium();
                        break;
                    case EvType.Paradox:
                        if (e.Actor >= 0 && e.Actor < _actors.Count) _actors[e.Actor].Break(e.Reason == ParadoxReason.Fell);
                        break;
                    case EvType.PlayerFell:
                        if (e.Actor >= 0 && e.Actor < _actors.Count) _actors[e.Actor].Break(true);
                        break;
                    case EvType.RhythmShown:
                        AudioManager.I.Play("tick", 0.18f, e.Value == 0 ? 1.3f : 0.8f);
                        break;
                    case EvType.Bump:
                        AudioManager.I.Play("bump", 0.5f);
                        break;
                }
            }
        }

        Vector3 ActorPos(int i)
        {
            if (i >= 0 && i < _sim.Actors.Count) return TilePos(_sim.Actors[i].R, _sim.Actors[i].C);
            return Vector3.zero;
        }

        /// <summary>Her kare: tikler arası yumuşak geçiş (k = 0..1), canlı animasyonlar.</summary>
        public void Frame(float k, float dt, float timeLeftFrac)
        {
            _time += dt;
            for (int i = 0; i < _actors.Count; i++) _actors[i].Frame(k, _time, i);
            foreach (var o in _objs) o.Frame(_time);
            if (_portal != null)
            {
                _portal.GetChild(1).localRotation = Quaternion.Euler(0, 0, _time * 60f);
                _portal.GetChild(2).localRotation = Quaternion.Euler(0, 0, -_time * 140f);
                float s = 1f + 0.08f * Mathf.Sin(_time * 3f);
                _portal.GetChild(0).localScale = Vector3.one * 1.6f * s;
            }
            if (_golden != null && _golden.gameObject.activeSelf)
            {
                _goldenSr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_time * 2f) * 15f);
                _goldenSr.transform.localPosition = new Vector3(0, 0.06f * Mathf.Sin(_time * 3f), 0);
                _goldenGlow.transform.localScale = Vector3.one * (1.0f + 0.15f * Mathf.Sin(_time * 4f));
            }
            // ritim karoları: görünür / görünmez + kaybolmadan önce titreme uyarısı
            foreach (var kv in _rhythm)
            {
                int r = kv.Key / _board.Cols, c = kv.Key % _board.Cols;
                bool vis = _sim.RhythmVisible(r, c);
                int clockInHalf = _sim.MachineClock % Rules.RhythmHalfPeriod;
                bool warn = vis && _sim.MachineAlive && clockInHalf == Rules.RhythmHalfPeriod - 1;
                float targetA = vis ? (warn ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(_time * 30f)) : 1f) : 0.08f;
                var col = kv.Value.color;
                col.a = Mathf.MoveTowards(col.a, targetA, dt * 8f);
                kv.Value.color = col;
                float sc = vis ? 0.9f : 0.6f;
                kv.Value.transform.localScale = Vector3.one * Mathf.MoveTowards(kv.Value.transform.localScale.x, sc, dt * 3f);
            }
        }

        public Vector3 PlayerWorld()
        {
            return _actors.Count > 0 ? _actors[_actors.Count - 1].Tr.position : Vector3.zero;
        }

        public void WinFx()
        {
            if (_actors.Count == 0) return;
            var a = _actors[_actors.Count - 1];
            var t = a.Tr;
            var start = t.localScale;
            Tween.Run(t, 0.6f, Ease.InQuad, k =>
            {
                if (t == null) return;
                t.localScale = start * (1f - k);
                t.localRotation = Quaternion.Euler(0, 0, k * 720f);
            });
            if (_portal != null) { Burst(_portal.localPosition, Palette.Gold, 24, 3f); RingPulse(_portal.localPosition, Palette.Gold, 4f, 0.7f); }
        }

        public void HighlightTile(int r, int c, Color col)
        {
            var p = TilePos(r, c);
            for (int i = 0; i < 3; i++) RingPulseDelayed(p, col, 1.6f, 0.7f, i * 0.45f);
        }

        // ---------------- efektler ----------------

        public void Flow(Vector3 from, Vector3 to, Color col)
        {
            for (int i = 0; i < 10; i++)
            {
                var sr = Spr.Make("Flow", _fxLayer, "glow", col, 30, 0.35f, from.x, from.y);
                var t = sr.transform;
                float delay = i * 0.03f;
                Vector3 mid = (from + to) * 0.5f + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 1.0f), 0f);
                Tween.Run(t, 0.42f, Ease.InOutSine, k =>
                {
                    if (t == null) return;
                    Vector3 a = Vector3.Lerp(from, mid, k), b = Vector3.Lerp(mid, to, k);
                    t.localPosition = Vector3.Lerp(a, b, k);
                    t.localScale = Vector3.one * Mathf.Lerp(0.45f, 0.15f, k);
                }, () => { if (t != null) Object.Destroy(t.gameObject); }, delay);
            }
        }

        public void Burst(Vector3 at, Color col, int count, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = Spr.Make("Spark", _fxLayer, i % 2 == 0 ? "spark" : "glow", col, 31, 0.3f, at.x, at.y);
                var t = sr.transform;
                float ang = i / (float)count * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                var dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * Random.Range(0.5f, 1f) * radius;
                Tween.Run(t, 0.6f, Ease.OutCubic, k =>
                {
                    if (t == null) return;
                    t.localPosition = at + dir * k;
                    sr.color = Palette.WithA(col, 1f - k);
                    t.localRotation = Quaternion.Euler(0, 0, k * 180f);
                }, () => { if (t != null) Object.Destroy(t.gameObject); });
            }
        }

        public void RingPulse(Vector3 at, Color col, float size, float dur)
        {
            RingPulseDelayed(at, col, size, dur, 0f);
        }

        void RingPulseDelayed(Vector3 at, Color col, float size, float dur, float delay)
        {
            var sr = Spr.Make("Ring", _fxLayer, "ringthin", Palette.WithA(col, 0f), 29, 0.1f, at.x, at.y);
            var t = sr.transform;
            Tween.Run(t, dur, Ease.OutCubic, k =>
            {
                if (t == null) return;
                t.localScale = Vector3.one * Mathf.Lerp(0.2f, size, k);
                sr.color = Palette.WithA(col, 1f - k);
            }, () => { if (t != null) Object.Destroy(t.gameObject); }, delay);
        }

        public void FloatText(Vector3 at, string text, Color col)
        {
            var tm = Ui.Label(_fxLayer, text, 0.55f, col, 40, at.x, at.y);
            var t = tm.transform;
            Tween.Run(t, 0.9f, Ease.OutCubic, k =>
            {
                if (t == null) return;
                t.localPosition = at + Vector3.up * (0.9f * k);
                tm.color = Palette.WithA(col, k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
                t.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.5f, 1.2f, k / 0.15f) : Mathf.Lerp(1.2f, 1f, (k - 0.15f) / 0.85f));
            }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        public void Destroy()
        {
            foreach (var a in _actors) a.Destroy();
            if (Root != null) Object.Destroy(Root.gameObject);
            Root = null;
        }

        // =====================================================================
        // Aktör: "Tik" (kum ruhu) ve yankıları
        // =====================================================================
        sealed class ActorView
        {
            public Transform Tr;
            readonly Transform _body;
            readonly SpriteRenderer _bodySr, _glow, _eyeL, _eyeR, _hand;
            public Vector3 From, Target;
            Vector3 _look = Vector3.zero;
            float _hopT = 1f;
            bool _broken;
            readonly bool _custom;
            readonly bool _echo;
            readonly Color _color;
            readonly BoardView _view;

            public ActorView(BoardView view, Transform parent, int echoIndex)
            {
                _view = view;
                _echo = echoIndex >= 0;
                _color = _echo ? Palette.Echo[echoIndex % Palette.Echo.Length] : SkinColor();
                Tr = new GameObject(_echo ? "Echo" + echoIndex : "Player").transform;
                Tr.SetParent(parent, false);
                int baseOrder = _echo ? 10 + echoIndex * 5 : 40;
                _glow = Spr.Make("Glow", Tr, "glow", Palette.WithA(_echo ? _color : Palette.PlayerGlow, _echo ? 0.35f : 0.6f), baseOrder, 1.5f);
                _body = new GameObject("Body").transform; _body.SetParent(Tr, false);
                var art = _echo ? (Gfx.Custom("tik_echo") ?? Gfx.Custom("tik")) : Gfx.Custom("tik");
                _custom = art != null;
                if (_custom)
                    _bodySr = Spr.Fit("Body", _body, art, _echo ? Palette.WithA(_color, 0.65f) : (SaveSystem.Data.Skin == 0 ? Color.white : _color), baseOrder + 1, 0.9f);
                else
                    _bodySr = Spr.Make("Body", _body, "circle", Palette.WithA(_color, _echo ? 0.6f : 1f), baseOrder + 1, 0.68f);
                // kum saati kolu (karnında dönen saat ibresi)
                _hand = Spr.Make("Hand", _body, "rounded", Palette.WithA(Color.Lerp(_color, Color.black, 0.45f), _echo ? 0.6f : 0.9f), baseOrder + 2, 0.12f, 0f, -0.08f);
                _hand.transform.localScale = new Vector3(0.05f, 0.2f, 1f);
                _eyeL = Spr.Make("EyeL", _body, "circle", Palette.WithA(Palette.Hex(0x1A1440), _echo ? 0.7f : 1f), baseOrder + 3, 0.12f, -0.12f, 0.08f);
                _eyeR = Spr.Make("EyeR", _body, "circle", Palette.WithA(Palette.Hex(0x1A1440), _echo ? 0.7f : 1f), baseOrder + 3, 0.12f, 0.12f, 0.08f);
                if (_custom) { _eyeL.enabled = false; _eyeR.enabled = false; _hand.enabled = false; }
                if (_echo)
                {
                    var num = Ui.Label(_body, (echoIndex + 1).ToString(), 0.22f, Color.white, baseOrder + 4, 0f, 0.42f);
                    num.color = Palette.WithA(Color.white, 0.85f);
                }
            }

            static Color SkinColor()
            {
                var skins = Skins.Colors;
                int i = Mathf.Clamp(SaveSystem.Data.Skin, 0, skins.Length - 1);
                return skins[i];
            }

            public void SetTile(Vector3 from, Vector3 to)
            {
                From = from; Target = to;
                if (from == to) { Tr.localPosition = to; _hopT = 1f; }
            }

            public void Hop(Vector3 from, Vector3 to)
            {
                From = from; Target = to; _hopT = 0f;
                _look = (to - from).normalized;
            }

            public void Frame(float k, float time, int index)
            {
                if (_broken) return;
                if (_hopT < 1f) _hopT = k;
                float e = Tween.Apply(Ease.OutQuad, _hopT);
                var p = Vector3.Lerp(From, Target, e);
                float hop = Mathf.Sin(_hopT * Mathf.PI) * 0.16f;
                Tr.localPosition = p + Vector3.up * hop;
                // squash & stretch
                float idle = Mathf.Sin(time * 3.2f + index) * 0.03f;
                float squash = _hopT < 1f ? Mathf.Sin(_hopT * Mathf.PI) * 0.12f : 0f;
                _body.localScale = new Vector3(1f - squash + idle, 1f + squash - idle, 1f);
                // gözler hareket yönüne bakar
                Vector3 look = _look * 0.05f;
                _eyeL.transform.localPosition = new Vector3(-0.12f, 0.08f, 0) + look;
                _eyeR.transform.localPosition = new Vector3(0.12f, 0.08f, 0) + look;
                // göz kırpma
                float blink = (time + index * 1.7f) % 3.6f < 0.1f ? 0.2f : 1f;
                _eyeL.transform.localScale = new Vector3(0.12f, 0.12f * blink, 1f);
                _eyeR.transform.localScale = new Vector3(0.12f, 0.12f * blink, 1f);
                _hand.transform.localRotation = Quaternion.Euler(0, 0, -time * 90f);
                _glow.transform.localScale = Vector3.one * (1.4f + 0.1f * Mathf.Sin(time * 2.5f + index));
            }

            public void Break(bool fell)
            {
                if (_broken) return;
                _broken = true;
                var t = Tr;
                var bodySr = _bodySr;
                Vector3 start = t.localPosition;
                _view.Burst(start, Palette.Danger, 12, 1.4f);
                Tween.Run(t, 0.8f, Ease.InQuad, k =>
                {
                    if (t == null) return;
                    float shake = (1f - k) * 0.12f;
                    t.localPosition = start + new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
                    t.localScale = Vector3.one * (fell ? 1f - k : 1f + k * 0.3f);
                    bodySr.color = Color.Lerp(Palette.Danger, Palette.WithA(Palette.Danger, 0f), k);
                });
            }

            public void Destroy() { if (Tr != null) Object.Destroy(Tr.gameObject); }
        }

        // =====================================================================
        // Zaman nesneleri: ağaç, çiçek, köprü, makine (yaşlanma / gençleşme animasyonları)
        // =====================================================================
        sealed class ObjView
        {
            public TimeObject Data;
            readonly Transform _root;
            readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
            readonly List<Color> _aliveCol = new List<Color>();
            readonly List<Color> _deadCol = new List<Color>();
            readonly SpriteRenderer _badgeBg;
            readonly TextMesh _badge;
            Transform _gear;
            readonly bool _art;
            readonly SpriteRenderer _artAlive, _artDead;
            readonly Vector3 _artScale;
            float _life = 1f;        // 1 = canlı, 0 = ölü (animasyonlu)
            bool _shown;

            public ObjView(BoardView v, TimeObject o)
            {
                Data = o;
                _root = new GameObject(o.Kind.ToString()).transform;
                _root.SetParent(v._dynLayer, false);
                _root.localPosition = v.TilePos(o.R, o.C);
                string key = o.Kind.ToString().ToLowerInvariant();
                var artAlive = Gfx.Custom(key + "_alive");
                var artDead = Gfx.Custom(key + "_dead");
                _art = artAlive != null && artDead != null;
                if (_art)
                {
                    int ord = o.Kind == ObjKind.Bridge ? 3 : 7;
                    float size = o.Kind == ObjKind.Tree ? 1.15f : 1.0f;
                    float yo = o.Kind == ObjKind.Tree ? 0.1f : 0f;
                    _artAlive = Spr.Fit("Alive", _root, artAlive, Color.white, ord + 1, size, 0f, yo);
                    _artDead = Spr.Fit("Dead", _root, artDead, Color.white, ord, size, 0f, yo);
                    _artScale = _artAlive.transform.localScale;
                }
                else switch (o.Kind)
                {
                    case ObjKind.Tree:
                        Part("Shadow", "circle", new Color(0, 0, 0, 0.35f), new Color(0, 0, 0, 0.2f), 5, 0.7f, 0, -0.32f, 0.7f, 0.22f);
                        Part("Trunk", "rounded", Palette.Bark, Palette.Hex(0x5A4636), 6, 1f, 0, -0.14f, 0.18f, 0.42f);
                        Part("Leaf1", "circle", Palette.Leaf, Palette.LeafDead, 7, 0.5f, -0.16f, 0.1f);
                        Part("Leaf2", "circle", Color.Lerp(Palette.Leaf, Color.white, 0.15f), Palette.LeafDead, 7, 0.52f, 0.16f, 0.12f);
                        Part("Leaf3", "circle", Color.Lerp(Palette.Leaf, Color.white, 0.3f), Color.Lerp(Palette.LeafDead, Color.black, 0.15f), 8, 0.44f, 0f, 0.28f);
                        break;
                    case ObjKind.Flower:
                        Part("Pot", "rounded", Palette.Hex(0x2B2F66), Palette.Hex(0x222544), 6, 1f, 0, -0.22f, 0.5f, 0.3f);
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i / 5f * Mathf.PI * 2f + Mathf.PI / 2f;
                            Part("Petal" + i, "circle", Palette.Petal, Palette.Hex(0x6B5A66), 7, 0.26f, Mathf.Cos(a) * 0.17f, 0.1f + Mathf.Sin(a) * 0.17f);
                        }
                        Part("Center", "circle", Palette.Gold, Palette.Hex(0x6B5A40), 8, 0.2f, 0f, 0.1f);
                        break;
                    case ObjKind.Bridge:
                        for (int i = 0; i < 3; i++)
                            Part("Plank" + i, "rounded", Color.Lerp(Palette.Wood, Color.white, i * 0.06f), Palette.WithA(Palette.Wood, 0.12f), 3, 1f, 0, -0.3f + i * 0.3f, 0.92f, 0.24f);
                        Part("RopeL", "rounded", Palette.Hex(0xE6C9A0), Palette.WithA(Palette.Hex(0xE6C9A0), 0.15f), 4, 1f, -0.44f, 0, 0.06f, 0.95f);
                        Part("RopeR", "rounded", Palette.Hex(0xE6C9A0), Palette.WithA(Palette.Hex(0xE6C9A0), 0.15f), 4, 1f, 0.44f, 0, 0.06f, 0.95f);
                        break;
                    case ObjKind.Machine:
                        Part("Base", "tile", Palette.Hex(0x3C4682), Palette.Hex(0x4A3A36), 6, 0.86f, 0, 0);
                        var g = Part("Gear", "gear", Palette.Metal, Palette.Rust, 7, 0.62f, 0, 0.02f);
                        _gear = g.transform;
                        Part("Light", "circle", Palette.Rhythm, Palette.Hex(0x442222), 8, 0.14f, 0, 0.02f);
                        break;
                }
                // zaman rozeti: canlıyken çalınabilecek, ölüyken onarma bedeli
                var badgeRoot = new GameObject("Badge").transform;
                badgeRoot.SetParent(_root, false);
                badgeRoot.localPosition = new Vector3(0.32f, 0.36f, 0f);
                _badgeBg = Spr.Make("BadgeBg", badgeRoot, "circle", Palette.TimeEnergy, 20, 0.34f);
                _badge = Ui.Label(badgeRoot, o.Seconds.ToString(), 0.24f, Palette.Hex(0x0B0E26), 21);
                _life = o.Alive ? 1f : 0f;
            }

            SpriteRenderer Part(string name, string sprite, Color alive, Color dead, int order, float scale, float x, float y,
                                float sx = -1f, float sy = -1f)
            {
                var sr = Spr.Make(name, _root, sprite, alive, order, scale, x, y);
                if (sx > 0f) sr.transform.localScale = new Vector3(sx, sy, 1f);
                _parts.Add(sr); _aliveCol.Add(alive); _deadCol.Add(dead);
                return sr;
            }

            public void Sync(bool instant)
            {
                float target = Data.Alive ? 1f : 0f;
                _badge.text = Data.Alive ? Data.Seconds.ToString() : "+" + Data.Seconds;
                _badgeBg.color = Data.Alive ? Palette.TimeEnergy : Palette.Gold;
                if (instant || !_shown) { _life = target; Apply(); _shown = true; return; }
                float from = _life;
                Tween.Kill(this);
                Tween.Run(this, Data.Alive ? 0.7f : 0.9f, Data.Alive ? Ease.OutBack : Ease.OutCubic, k =>
                {
                    if (_root == null) return;
                    _life = Mathf.LerpUnclamped(from, target, k);
                    Apply();
                });
            }

            void Apply()
            {
                float l = Mathf.Clamp01(_life);
                if (_art)
                {
                    // çapraz geçiş + yaşlanırken çökme, gençleşirken esneme
                    _artAlive.color = Palette.WithA(Color.white, l);
                    _artDead.color = Palette.WithA(Color.white, Data.Kind == ObjKind.Bridge ? 0.35f + 0.65f * (1f - l) : 1f - l);
                    float s = Mathf.LerpUnclamped(0.85f, 1f, _life);
                    _artAlive.transform.localScale = _artScale * s;
                    return;
                }
                for (int i = 0; i < _parts.Count; i++) _parts[i].color = Color.Lerp(_deadCol[i], _aliveCol[i], l);
                switch (Data.Kind)
                {
                    case ObjKind.Tree:
                        // yaşlanma: yapraklar küçülür ve düşer, gövde eğilir
                        for (int i = 2; i < _parts.Count; i++)
                            _parts[i].transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.18f, i == 4 ? 0.44f : 0.5f, _life);
                        _root.localRotation = Quaternion.Euler(0, 0, (1f - l) * -12f);
                        break;
                    case ObjKind.Flower:
                        for (int i = 1; i < 6; i++)
                            _parts[i].transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.1f, 0.26f, _life);
                        break;
                    case ObjKind.Bridge:
                        // çökme: tahtalar aşağı kayar ve dağılır
                        for (int i = 0; i < 3; i++)
                        {
                            var t = _parts[i].transform;
                            float drop = (1f - l) * (0.25f + i * 0.08f);
                            t.localPosition = new Vector3((i - 1) * (1f - l) * 0.1f, -0.3f + i * 0.3f - drop, 0f);
                            t.localRotation = Quaternion.Euler(0, 0, (1f - l) * (i - 1) * 20f);
                        }
                        break;
                }
            }

            public void Frame(float time)
            {
                if (_gear != null) _gear.localRotation = Quaternion.Euler(0, 0, -time * 120f * Mathf.Clamp01(_life));
                if (Data.Alive && Data.Kind == ObjKind.Flower && _parts.Count > 1)
                    _root.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.6f + Data.Id) * 3f);
                // rozet nabzı: oyuncuya "dokun" der
                _badgeBg.transform.localScale = Vector3.one * (0.34f + 0.025f * Mathf.Sin(time * 4f + Data.Id));
            }
        }

        // =====================================================================
        // Kapı: iki parlak sürgü, açılınca yana kayar
        // =====================================================================
        sealed class DoorView
        {
            public readonly int Group;
            readonly SpriteRenderer _l, _r, _glow;
            bool _open;

            public DoorView(BoardView v, int r, int c, int group)
            {
                Group = group;
                var p = v.TilePos(r, c);
                var col = Palette.Group[group];
                _glow = Spr.Make("DoorGlow", v._dynLayer, "glow", Palette.WithA(col, 0.4f), 4, 1.2f, p.x, p.y);
                _l = Spr.Make("DoorL", v._dynLayer, "rounded", col, 5, 1f, p.x - 0.22f, p.y);
                _r = Spr.Make("DoorR", v._dynLayer, "rounded", col, 5, 1f, p.x + 0.22f, p.y);
                _l.transform.localScale = _r.transform.localScale = new Vector3(0.42f, 0.9f, 1f);
                _open = false;
            }

            public void Set(bool open, bool instant)
            {
                if (open == _open && !instant) return;
                _open = open;
                var l = _l.transform; var rr = _r.transform;
                float cx = (l.localPosition.x + rr.localPosition.x) * 0.5f;
                float fromW = l.localScale.x, toW = open ? 0.08f : 0.42f;
                float fromOff = rr.localPosition.x - cx, toOff = open ? 0.44f : 0.22f;
                float fromA = _glow.color.a, toA = open ? 0.1f : 0.4f;
                Tween.Kill(this);
                if (instant)
                {
                    Apply(l, rr, cx, toW, toOff); var g = _glow.color; g.a = toA; _glow.color = g; return;
                }
                Tween.Run(this, 0.25f, Ease.OutCubic, k =>
                {
                    if (l == null) return;
                    Apply(l, rr, cx, Mathf.Lerp(fromW, toW, k), Mathf.Lerp(fromOff, toOff, k));
                    var g = _glow.color; g.a = Mathf.Lerp(fromA, toA, k); _glow.color = g;
                });
            }

            static void Apply(Transform l, Transform r, float cx, float w, float off)
            {
                l.localScale = new Vector3(w, 0.9f, 1f); r.localScale = new Vector3(w, 0.9f, 1f);
                var lp = l.localPosition; lp.x = cx - off; l.localPosition = lp;
                var rp = r.localPosition; rp.x = cx + off; r.localPosition = rp;
            }
        }
    }

    public static class Skins
    {
        public static readonly Color[] Colors =
        {
            Palette.Hex(0xFFE6B0), // Kum (varsayılan)
            Palette.Hex(0x9BFFD1), // Nane   - 10 yıldız
            Palette.Hex(0xFFB3C7), // Gül    - 20 yıldız
            Palette.Hex(0x9DB4FF), // Gece   - Zaman Ustası
            Palette.Hex(0xFFD24A), // Altın  - Zaman Ustası
            Palette.Hex(0xD6A6FF), // Kozmik - Zaman Ustası
        };

        public static readonly string[] NamesTr = { "Kum", "Nane", "Gül", "Gece", "Altın", "Kozmik" };
        public static readonly string[] NamesEn = { "Sand", "Mint", "Rose", "Night", "Gold", "Cosmic" };
        public static readonly int[] StarsNeeded = { 0, 10, 20, -1, -1, -1 }; // -1 => paket

        public static bool Unlocked(int i)
        {
            if (StarsNeeded[i] < 0) return SaveSystem.Data.Supporter;
            return SaveSystem.TotalStars() >= StarsNeeded[i];
        }
    }
}
