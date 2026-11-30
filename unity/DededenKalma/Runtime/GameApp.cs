// Oyunun giriş noktası ve yöneticisi. Herhangi bir sahne açıldığında kendini otomatik kurar
// (sahneye bir şey eklemeniz gerekmez). Simülasyonu, dünyayı, kamerayı, oyuncuyu, sürüyü ve arayüzü birbirine bağlar.
using System;
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public sealed class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }
        /// <summary>Başka bir sahnede otomatik kurulumu kapatmak için false yapın.</summary>
        public static bool AutoBoot = true;

        public Simulation Sim { get; private set; }
        public event Action Changed;

        GameUI _ui;
        WorldView _world;
        CameraRig _rig;
        PlayerAvatar _player;
        HerdView _herd;
        FamilyView _family;
        GuideArrow _arrow;
        TaskMarkers _markers;
        DayNight _sky;
        Weather _weather;
        PointerInput _input;
        bool _busy;          // yürüyüş + iş, uyku veya pazar geçişi sürerken
        bool _dirty;
        float _saveTimer;
        int _lastSeasonDay = -1;
        float _backTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!AutoBoot || Instance != null) return;
            new GameObject("DededenKalma").AddComponent<GameApp>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

            var tsv = Resources.Load<TextAsset>("Lang/strings");
            Loc.Load(tsv != null ? tsv.text : "");
            Loc.SetLanguage(Settings.Language);
            Art.Init();

            var state = SaveSystem.Load() ?? Simulation.NewGame(Environment.TickCount);
            Sim = new Simulation(state);

            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            _rig = new GameObject("KameraRig").AddComponent<CameraRig>();
            _rig.transform.SetParent(transform, false);
            _rig.Init(cam, FarmLayout.PlayerSpawn);

            _world = new GameObject("Dunya").AddComponent<WorldView>();
            _world.transform.SetParent(transform, false);
            _world.Build();

            _herd = new GameObject("Suru").AddComponent<HerdView>();
            _herd.transform.SetParent(transform, false);

            _family = new GameObject("Aile").AddComponent<FamilyView>();
            _family.transform.SetParent(transform, false);
            _family.Init();

            _markers = new GameObject("IsIsaretleri").AddComponent<TaskMarkers>();
            _markers.transform.SetParent(transform, false);
            _markers.Init(_world);

            _arrow = new GameObject("Rehber").AddComponent<GuideArrow>();
            _arrow.transform.SetParent(transform, false);
            _arrow.Init();

            _player = new GameObject("Oyuncu").AddComponent<PlayerAvatar>();
            _player.transform.SetParent(transform, false);
            _player.Init(FarmLayout.PlayerSpawn);
            _rig.Follow(_player.transform);

            _sky = new GameObject("GeceGunduz").AddComponent<DayNight>();
            _sky.transform.SetParent(transform, false);
            _sky.Init();

            _weather = new GameObject("Hava").AddComponent<Weather>();
            _weather.transform.SetParent(transform, false);
            _weather.Init(cam.transform);

            _ui = new GameObject("Arayuz").AddComponent<GameUI>();
            _ui.transform.SetParent(transform, false);
            _ui.Init(this);

            _input = new PointerInput { IsOverUI = p => _ui.IsOverUI(p) };
            _input.Tap += OnTap;
            _input.Drag += d => _rig.Pan(d);
            _input.Zoom += f => _rig.Zoom(f);

            MobileRuntime.FirstRunDefaults();
            Settings.Apply();
            Refresh(true);
            _world.SnapSnow();
            _herd.Scatter();

            if (Sim.S.gameOver) _ui.ShowGameOver(NewGame);
            else if (!Sim.S.introSeen) _ui.ShowIntro(() => { Sim.S.introSeen = true; MarkDirty(); TryShowTip(); });
            else TryShowTip();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (MobileRuntime.BackPressed()) OnBack();
            _input.Enabled = !_ui.Blocking;
            _input.Update();
            _rig.Tick(dt);
            _player.Tick(dt);
            _herd.Hour = _sky.Hour;
            _family.Hour = _sky.Hour;
            _world.SetNight(_sky.Night);
            _ui.SetClock(_sky.Hour);
            // Rehber hedefi ekran dışındaysa kenarda yön oku
            var tgt = _arrow.Target;
            if (tgt.HasValue && !_busy)
            {
                var sp = _rig.Cam.WorldToScreenPoint(tgt.Value);
                if (sp.z < 0) sp = -sp;
                _ui.SetEdgeArrow(new Vector2(sp.x, sp.y));
            }
            else _ui.SetEdgeArrow(null);

            if (_dirty)
            {
                _saveTimer -= Time.unscaledDeltaTime;
                if (_saveTimer <= 0f) SaveNow();
            }
        }

        /// <summary>Android geri tuşu: paneli kapat; panel yoksa iki kez basınca çık.</summary>
        void OnBack()
        {
            if (_ui.PanelOpen) { _ui.ClosePanel(); return; }
            if (_ui.Blocking) return;
            if (Time.unscaledTime - _backTime < 2f) { SaveNow(); Application.Quit(); return; }
            _backTime = Time.unscaledTime;
            _ui.Toast(Loc.T("ui.exit.again"));
        }

        void OnApplicationPause(bool paused) { if (paused) SaveNow(); }
        void OnApplicationFocus(bool focus) { if (!focus) SaveNow(); }
        void OnApplicationQuit() { SaveNow(); }

        void MarkDirty() { _dirty = true; _saveTimer = 1.5f; }

        void SaveNow()
        {
            if (Sim == null || !_dirty) return;
            if (SaveSystem.Save(Sim.S)) _dirty = false;
        }

        /// <summary>Durum değişince bütün görünümleri günceller.</summary>
        float? _lastMoney;

        void Refresh(bool snap = false)
        {
            var s = Sim.S;
            _world.Refresh(s);
            _herd.Sync(s);
            _family.Sync(s);
            var season = Sim.Season;
            _sky.SetTarget(DayNight.HourFor(s), season, snap);
            if (_lastSeasonDay != s.day) { _lastSeasonDay = s.day; _weather.Set(season, s.day); }
            float before = s.money;
            int paid = Orders.Settle(Sim);
            var done = Quests.Advance(Sim);
            if (done != null) _ui.Celebrate(Loc.T("quest." + done), (int)(s.money - before - paid));
            else if (paid > 0) _ui.Toast(Loc.T("ui.order.paid", Loc.M(paid)));
            _ui.Refresh();
            if (_lastMoney.HasValue && Mathf.Abs(s.money - _lastMoney.Value) >= 1f) _ui.FloatMoney(s.money - _lastMoney.Value);
            _lastMoney = s.money;
            if (!_busy) UpdateGuide();
            _markers.Refresh(Sim, Guide.Enabled);
            Changed?.Invoke();
            TryShowTip();
            MarkDirty();
        }

        // ------------------------------------------------------------------ Dokunma
        void OnTap(Vector2 screen)
        {
            if (_busy || _ui.Blocking) return;
            _ui.CloseSheet();
            var ray = _rig.Cam.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, 300f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var tag = hit.collider.GetComponentInParent<AnimalTag>();
                if (tag != null)
                {
                    int id = tag.Id;
                    _herd.Highlight(id);
                    var p = _herd.PositionOf(id);
                    if (p.HasValue) _player.WalkTo(p.Value + new Vector3(p.Value.x > _player.transform.position.x ? -1.6f : 1.6f, 0, -0.6f), null);
                    _ui.ShowAnimal(id);
                    return;
                }
                var it = hit.collider.GetComponentInParent<Interactable>();
                if (it == null) continue;
                // Görselin boş kısmına dokunulduysa arkadaki nesneye ya da zemine geç
                if (it.AlphaTest && !Art.HitsOpaque(it.Renderer, ray)) continue;
                GoTo(it);
                return;
            }
            Vector3 ground;
            if (_rig.GroundPoint(screen, out ground)) _player.WalkTo(ground, null);
        }

        /// <summary>Nesnenin yanına yürür, varınca onun kartını açar.</summary>
        public void GoTo(Interactable it)
        {
            if (it == null || _busy) return;
            var approach = it.Spot == Spot.Info && it.InfoKey != null && it.InfoKey.StartsWith("family.")
                ? it.transform.position + new Vector3(it.transform.position.x > _player.transform.position.x ? -1.2f : 1.2f, 0, -0.5f)
                : it.Approach;
            _player.WalkTo(approach, () =>
            {
                _player.Face(it.transform.position);
                if (it.Spot == Spot.Info) _ui.ShowInfo(it.InfoKey);
                else _ui.ShowSpot(it.Spot);
            });
        }

        public void GoTo(Spot spot) => GoTo(_world.Get(spot));

        /// <summary>Görev: sarı ok görevin yerini gösterir; görev kartı HUD'da.</summary>
        public void UpdateGuide()
        {
            var q = Quests.Current(Sim.S);
            var target = Quests.TargetOf(Sim, q);
            bool coach = Guide.Enabled || Sim.S.questIndex < 14;
            _arrow.Show(coach && target.HasValue ? _world.Get(target.Value) : null);
            _ui.SetHint(null);
            _ui.UpdateCoach();
        }

        /// <summary>Görev kartındaki "Git" düğmesi: yere yürü ya da ilgili menüyü aç.</summary>
        public void DoQuest()
        {
            var q = Quests.Current(Sim.S);
            if (q == null) return;
            var target = Quests.TargetOf(Sim, q);
            if (target.HasValue) { GoTo(target.Value); return; }
            switch (q.Menu)
            {
                case "market": _ui.ShowMarket(2); break;
                case "animals": _ui.ShowAnimals(); break;
                case "build": _ui.ShowBuild(); break;
                default: _ui.ShowFamily(0); break;
            }
        }

        /// <summary>Koşulu sağlanan ilk öğretici kartı (bir kez) gösterir; kapanınca sıradakine bakar.</summary>
        public void TryShowTip()
        {
            if (_busy || _ui.Blocking || _ui.PanelOpen || !Sim.S.introSeen) return;
            var tip = Tips.Next(Sim);
            if (tip == null) return;
            Tips.MarkSeen(Sim.S, tip.Id);
            MarkDirty();
            _ui.ShowTip("tip." + tip.Id, Art.Load(tip.Icon), () => TryShowTip());
        }

        public void RefreshMarkers() => _markers.Refresh(Sim, Guide.Enabled);

        public void OnPanelOpened() { }
        public void OnPanelClosed() { _herd.Highlight(-1); TryShowTip(); }

        public void FocusAnimal(int id)
        {
            var p = _herd.PositionOf(id);
            if (!p.HasValue) return;
            _herd.Highlight(id);
            _rig.FocusOn(p.Value);
        }

        // ------------------------------------------------------------------ Eylemler
        /// <summary>Panel eylemi: sonucu bildirir, durumu yeniler, kaydeder.</summary>
        public void Act(Func<ActionResult> action)
        {
            if (_busy) return;
            var r = action();
            _ui.Toast(r);
            Refresh();
            if (Sim.S.gameOver) _ui.ShowGameOver(NewGame);
        }

        static Spot SpotFor(FarmTask t, Simulation sim)
        {
            switch (t)
            {
                case FarmTask.Feed: return sim.HasRuminants() || sim.Count(Species.Dog) > 0 ? Spot.Barn : Spot.Coop;
                case FarmTask.Graze: return Spot.Pasture;
                case FarmTask.Milk: return Spot.Barn;
                case FarmTask.CleanBarn: return Spot.Barn;
                case FarmTask.CleanCoop: return Spot.Coop;
                default: return Spot.Road;
            }
        }

        /// <summary>Günlük iş: oyuncu ilgili yere yürür, çalışır, sonra sonuç işlenir.</summary>
        public void RunTask(FarmTask t)
        {
            if (_busy) return;
            var block = Sim.TaskBlocker(t);
            if (block != null) { _ui.Toast(Loc.T(block)); return; }
            var spot = _world.Get(SpotFor(t, Sim));
            _busy = true;
            _ui.SetHint("ui.hint.working");
            Action work = () =>
            {
                if (spot != null) _player.Face(spot.transform.position);
                if (t == FarmTask.Feed) _herd.Gather(FarmLayout.Trough, 14f, true, false);
                float seconds = t == FarmTask.DayJob ? 0.3f : t == FarmTask.Graze ? 0.7f : 0.9f;
                _player.Work(seconds, () =>
                {
                    if (t == FarmTask.DayJob)
                    {
                        _ui.FadeThrough(Loc.T("ui.fade.dayjob"), () =>
                        {
                            var r = Sim.DoTask(t);
                            _ui.Toast(r);
                            Refresh();
                        }, () => { _busy = false; UpdateGuide(); });
                        return;
                    }
                    var res = Sim.DoTask(t);
                    _ui.Toast(res);
                    if (t == FarmTask.Feed && Sim.Count(Species.Chicken) + Sim.Count(Species.Goose) > 0)
                        _herd.Gather(FarmLayout.Coop + new Vector3(0, 0, -2.5f), 10f, false, true);
                    _busy = false;
                    UpdateGuide();
                    Refresh();
                });
            };
            if (spot != null) _player.WalkTo(spot.Approach, work); else work();
        }

        /// <summary>Günü bitir: eve yürü, perde kapanır, gün sonu hesaplanır, rapor gösterilir.</summary>
        public void Sleep()
        {
            if (_busy || Sim.S.gameOver) return;
            _busy = true;
            _ui.ClosePanel();
            var house = _world.Get(Spot.House);
            _player.WalkTo(house.Approach, () =>
            {
                _ui.FadeThrough(Loc.T("ui.fade.sleep"), () =>
                {
                    var report = Sim.EndDay();
                    _player.Teleport(FarmLayout.PlayerSpawn);
                    _herd.Sync(Sim.S);
                    _herd.Scatter();
                    _sky.SetTarget(DayNight.HourFor(Sim.S), Sim.Season, true);
                    Refresh(true);
                    _rig.FocusOn(FarmLayout.PlayerSpawn);
                    SaveNow();
                    _ui.ShowReport(report, () =>
                    {
                        if (Sim.S.gameOver) _ui.ShowGameOver(NewGame);
                        else TryShowTip();
                    });
                }, () => { _busy = false; });
            });
        }

        /// <summary>İlçe pazarına git: yola yürü, perde, pazar paneli açılır.</summary>
        public void GoMarket()
        {
            if (_busy) return;
            var block = Sim.MarketBlocker();
            if (block != null) { _ui.Toast(Loc.T(block)); return; }
            _busy = true;
            _ui.ClosePanel();
            var road = _world.Get(Spot.Road);
            _player.WalkTo(road.Approach, () =>
            {
                _ui.FadeThrough(Loc.T("ui.fade.market"), () =>
                {
                    var r = Sim.GoMarket();
                    _ui.Toast(r);
                    Refresh();
                }, () => { _busy = false; _ui.ShowMarket(2); });
            });
        }

        public void SetLanguage(Lang l)
        {
            Settings.Language = l;
            Loc.SetLanguage(l);
            _ui.Rebuild();
        }

        public void NewGame()
        {
            SaveSystem.Delete();
            Sim = new Simulation(Simulation.NewGame(Environment.TickCount));
            _busy = false;
            _player.Stop();
            _player.Teleport(FarmLayout.PlayerSpawn);
            _herd.Sync(Sim.S);
            Refresh(true);
            _world.SnapSnow();
            _rig.FocusOn(FarmLayout.PlayerSpawn);
            _ui.ShowIntro(() => { Sim.S.introSeen = true; MarkDirty(); TryShowTip(); });
        }
    }
}
