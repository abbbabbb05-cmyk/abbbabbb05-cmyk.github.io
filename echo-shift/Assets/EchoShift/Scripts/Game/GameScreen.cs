// ECHO SHIFT - Oyun ekranı: HUD, döngü, paradoks/kazanma akışı, reklam anları.
using System.Collections.Generic;
using EchoShift.Core;
using EchoShift.Services;
using UnityEngine;

namespace EchoShift.Game
{
    public sealed class GameScreen
    {
        readonly App _app;
        readonly Transform _root;
        readonly LevelDef _def;
        EchoGame _game;
        readonly PlayerAgent _agent = new PlayerAgent();
        readonly BoardView _view = new BoardView();
        float _acc;
        bool _paused, _busy;          // _busy: geçiş animasyonu sırasında giriş kapalı
        int _lastWholeSecond = -1;

        // replay
        Simulation _replaySim;
        Recording _replayPlayer;
        float _replayAcc;
        bool _replaying;

        // HUD
        TextMesh _clock, _roundTxt, _bankTxt, _toast, _startHint;
        readonly List<SpriteRenderer> _dial = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _lives = new List<SpriteRenderer>();
        UiButton _echoBtn, _undoBtn, _retryBtn, _hintBtn;
        Tutorial _tut;   // ilk 5 bölüm: adım adım rehber
        SpriteRenderer _vignette, _flash;
        Transform _overlay;
        Transform _clockRoot;

        float Top { get { return _app.SafeTop; } }
        float Bottom { get { return _app.SafeBottom; } }

        public GameScreen(App app, Transform root, LevelDef def)
        {
            _app = app; _root = root; _def = def;
            _game = new EchoGame(def);
            _view.Build(root, _game.Sim, app.BoardYOffset);
            BuildHud();
            if (def.Number <= 5)
                _tut = new Tutorial(def.Number, root, _view, () => _echoBtn.transform.position,
                                    Top - 3.25f, Bottom + 3.05f, app.BoardYOffset);
            OnRoundStarted(false);
            AudioManager.I.Duck(false);
        }

        // =============================================================
        // HUD
        // =============================================================
        void BuildHud()
        {
            var hud = new GameObject("HUD").transform;
            hud.SetParent(_root, false);
            float w = _app.HalfWidth;

            // üst: menü butonu, bölüm adı, saat
            UiButton.Create(hud, "II", -w + 0.75f, Top - 0.6f, 1.0f, 0.8f, Palette.Button, 60, Pause, 0.4f, "rounded");
            Ui.Label(hud, _def.Number + ". " + (Loc.Tr ? _def.NameTr : _def.NameEn), 0.36f, Palette.TextDim, 60, w - 0.4f, Top - 0.6f, TextAnchor.MiddleRight);

            _clockRoot = new GameObject("Clock").transform;
            _clockRoot.SetParent(hud, false);
            _clockRoot.localPosition = new Vector3(0f, Top - 1.65f, 0f);
            Spr.Make("ClockBg", _clockRoot, "circle", Palette.Panel, 58, 1.55f);
            for (int i = 0; i < 16; i++)
            {
                float a = Mathf.PI / 2f - i / 16f * Mathf.PI * 2f;
                var d = Spr.Make("Dot", _clockRoot, "circle", Palette.TimeEnergy, 59, 0.13f, Mathf.Cos(a) * 0.66f, Mathf.Sin(a) * 0.66f);
                _dial.Add(d);
            }
            _clock = Ui.Label(_clockRoot, "0.0", 0.62f, Palette.Text, 61, 0f, 0.02f);

            _roundTxt = Ui.Label(hud, "", 0.34f, Palette.Text, 60, -w + 0.4f, Top - 1.45f, TextAnchor.MiddleLeft);
            for (int i = 0; i < Rules.MaxEchoesHardCap; i++)
            {
                var s = Spr.Make("Life", hud, "circle", Palette.Echo[i], 60, 0.26f, -w + 0.55f + i * 0.36f, Top - 1.95f);
                _lives.Add(s);
            }
            _bankTxt = Ui.Label(hud, "", 0.34f, Palette.TimeEnergy, 60, w - 0.4f, Top - 1.65f, TextAnchor.MiddleRight);

            // alt butonlar
            float by = Bottom + 0.85f;
            _undoBtn = UiButton.Create(hud, Loc.Get("undo"), -w + 1.05f, by, 1.9f, 0.85f, Palette.Button, 60, Undo, 0.3f);
            _retryBtn = UiButton.Create(hud, Loc.Get("retry"), -w + 1.05f, by + 1.0f, 1.9f, 0.85f, Palette.Button, 60, RetryLife, 0.3f);
            _echoBtn = UiButton.Create(hud, Loc.Get("echo"), 0f, by + 0.3f, 2.6f, 1.25f, Palette.ButtonHot, 60, MakeEcho, 0.48f);
            _hintBtn = UiButton.Create(hud, Loc.Get("hint"), w - 1.05f, by, 1.9f, 0.85f, Palette.Button, 60, Hint, 0.3f);

            _toast = Ui.Label(hud, "", 0.34f, Palette.Text, 70, 0f, Top - 2.9f);
            _startHint = Ui.Label(hud, Loc.Get("tapToStart"), 0.34f, Palette.TextDim, 70, 0f, Bottom + 2.45f);

            _vignette = Spr.Make("Vignette", hud, "vignette", Palette.WithA(Palette.Danger, 0f), 55, 1f);
            _vignette.transform.localScale = new Vector3(_app.HalfWidth * 2.2f, _app.HalfHeight * 2.2f, 1f);
            _flash = Spr.Make("Flash", hud, "square", new Color(1, 1, 1, 0), 90, 1f);
            _flash.transform.localScale = new Vector3(_app.HalfWidth * 2.2f, _app.HalfHeight * 2.2f, 1f);
        }

        void RefreshHud()
        {
            float left = Mathf.Max(0f, _game.SecondsLeft);
            _clock.text = left.ToString("0.0");
            float frac = _game.RoundLengthTicks > 0 ? left / (_game.RoundLengthTicks / (float)Rules.TicksPerSecond) : 0f;
            int lit = Mathf.CeilToInt(frac * 16f);
            bool danger = left <= 3f && _game.State == GameState.Running;
            for (int i = 0; i < _dial.Count; i++)
                _dial[i].color = i < lit ? (danger ? Palette.Danger : Palette.TimeEnergy) : Palette.WithA(Palette.TextDim, 0.2f);
            _clock.color = danger ? Palette.Danger : Palette.Text;

            _roundTxt.text = Loc.Get("round") + " " + _game.Round + "/" + (_game.MaxEchoes + 1);
            for (int i = 0; i < _lives.Count; i++)
            {
                bool exists = i < _game.MaxEchoes;
                _lives[i].gameObject.SetActive(exists);
                if (exists) _lives[i].color = i < _game.Echoes.Count ? Palette.Echo[i] : Palette.WithA(Palette.TextDim, 0.35f);
            }
            _bankTxt.text = Loc.Get("future") + "\n+" + _game.Sim.Bank + " " + Loc.Get("sec");

            bool running = _game.State == GameState.Running || _game.State == GameState.Ready;
            _echoBtn.SetInteractable(running && _game.CanMakeEcho && !_busy);
            _undoBtn.SetInteractable(_game.Echoes.Count > 0 && !_busy);
            _retryBtn.SetInteractable(!_busy);
            _hintBtn.SetInteractable(!_busy);
            _startHint.gameObject.SetActive(_game.State == GameState.Ready && !_busy && (_tut == null || !_tut.Active));
        }

        // =============================================================
        // Döngü
        // =============================================================
        public void Update(float dt)
        {
            if (_replaying) { UpdateReplay(dt); return; }
            if (!_paused && _game.State == GameState.Running && !_busy)
            {
                _acc += dt;
                while (_acc >= Rules.TickDuration && _game.State == GameState.Running)
                {
                    _acc -= Rules.TickDuration;
                    var intent = _agent.NextIntent(_game.Sim);
                    _game.Tick(intent);
                    HandleEvents(_game.FrameEvents);
                }
            }
            float k = _game.State == GameState.Running ? Mathf.Clamp01(_acc / Rules.TickDuration) : 1f;
            _view.Frame(k, dt, 0f);
            if (_tut != null)
            {
                bool playing = _game.State == GameState.Running || _game.State == GameState.Ready;
                _tut.Update(_game, dt, _busy || _paused || _overlay != null || !playing);
            }
            Tension(dt);
            RefreshHud();
            if (_clockRoot != null)
            {
                float target = 1f;
                _clockRoot.localScale = Vector3.Lerp(_clockRoot.localScale, Vector3.one * target, dt * 10f);
            }
        }

        void HandleEvents(List<GameEvent> evs)
        {
            bool roundStarted = false;
            foreach (var e in evs)
            {
                if (e.Type == EvType.EchoCreated) OnEchoCreated(e.Value);
                if (e.Type == EvType.RoundStarted) roundStarted = true;
                if (e.Type == EvType.OutOfTime) OnOutOfTime();
            }
            if (roundStarted) { OnRoundStarted(true); return; }
            _view.OnTick(evs);
            switch (_game.State)
            {
                case GameState.Paradox: OnParadox(); break;
                case GameState.Fell: OnFell(); break;
                case GameState.Won: OnWon(); break;
            }
        }

        void Tension(float dt)
        {
            bool running = _game.State == GameState.Running && !_paused;
            float left = _game.SecondsLeft;
            float k = running && left <= 3f ? 1f - left / 3f : 0f;
            AudioManager.I.SetTension(k);
            float pulse = k > 0f ? (0.25f + 0.25f * Mathf.Sin(Time.time * (6f + 10f * k))) * (0.5f + k) : 0f;
            var c = _vignette.color; c.a = Mathf.MoveTowards(c.a, pulse, dt * 3f); _vignette.color = c;
            // son saniyelerde tık sesi ve saat nabzı
            int whole = Mathf.CeilToInt(left * 2f);
            if (running && left <= 3f && whole != _lastWholeSecond)
            {
                _lastWholeSecond = whole;
                AudioManager.I.Play(whole % 2 == 0 ? "tickHigh" : "tick", 0.7f);
                _clockRoot.localScale = Vector3.one * 1.18f;
                if (whole % 2 == 0) Haptics.Light();
            }
            if (!running) _lastWholeSecond = -1;
        }

        // =============================================================
        // Giriş
        // =============================================================
        public void OnTap(Vector2 world)
        {
            if (_busy || _paused || _replaying || _overlay != null) return;
            if (_game.State != GameState.Ready && _game.State != GameState.Running) return;
            int r, c;
            if (!_view.WorldToTile(world, out r, out c)) return;
            bool ok = _agent.OnTap(_game.Sim, r, c);
            if (ok)
            {
                _game.Begin();
                _view.RingPulse(_view.TilePos(r, c), Palette.TimeEnergy, 1.1f, 0.3f);
                AudioManager.I.Play("click", 0.35f, 1.3f);
            }
            else
            {
                AudioManager.I.Play("bump", 0.6f);
                _view.RingPulse(_view.TilePos(r, c), Palette.Danger, 0.9f, 0.3f);
            }
        }

        public void OnBack()
        {
            if (_busy || _replaying) return;
            bool playing = _game.State == GameState.Running || _game.State == GameState.Ready;
            if (_overlay != null && playing) { CloseOverlay(); _paused = false; AudioManager.I.Duck(false); return; }
            if (!playing) { AudioManager.I.Duck(false); _app.ShowLevels(); return; }
            Pause();
        }

        void MakeEcho()
        {
            if (_busy || !_game.CanMakeEcho) return;
            _agent.Clear();
            _game.EndRound();
            HandleEvents(_game.FrameEvents);
        }

        void Undo()
        {
            if (_busy || !_game.UndoEcho()) return;
            _agent.Clear();
            AudioManager.I.Play("rewind");
            Toast(Loc.Tr ? "Son yankı silindi" : "Last echo erased");
            OnRoundStarted(true);
        }

        void RetryLife()
        {
            if (_busy) return;
            _agent.Clear();
            _game.RestartRound();
            AudioManager.I.Play("rewind");
            OnRoundStarted(true);
        }

        void Hint()
        {
            if (_busy) return;
            var d = SaveSystem.Data;
            if (SaveSystem.AdsRemoved || d.FreeHintsLeft > 0)
            {
                if (!SaveSystem.AdsRemoved) { d.FreeHintsLeft--; SaveSystem.Save(); }
                ShowHint();
                return;
            }
            _paused = true;
            ShowDialog(Loc.Get("hintAd"), Loc.Get("watch"), () =>
            {
                if (!Ads.Service.RewardedReady) { CloseOverlay(); _paused = false; Toast(Loc.Get("adNotReady")); return; }
                _busy = true;
                AudioManager.I.Duck(true);
                Ads.Service.ShowRewarded(ok =>
                {
                    _busy = false;
                    AudioManager.I.Duck(false);
                    AdPolicy.MarkRewarded();
                    CloseOverlay(); _paused = false;
                    if (ok) ShowHint();
                });
            }, () => { CloseOverlay(); _paused = false; });
        }

        void ShowHint()
        {
            Toast(Loc.Tr ? _def.HintTr : _def.HintEn, 6f);
            // ipucu: ilgili nesneleri vurgula
            foreach (var o in _game.Board.Objects) _view.HighlightTile(o.R, o.C, Palette.Gold);
        }

        void Pause()
        {
            if (_busy || _overlay != null) return;
            _paused = true;
            AudioManager.I.Duck(true);
            _overlay = Panel(Loc.Get("paused"), 4.2f);
            UiButton.Create(_overlay, Loc.Get("resume"), 0f, 0.5f, 4.2f, 1.0f, Palette.ButtonHot, 102, () => { CloseOverlay(); _paused = false; AudioManager.I.Duck(false); });
            UiButton.Create(_overlay, Loc.Get("restartLevel"), 0f, -0.65f, 4.2f, 0.9f, Palette.Button, 102, () => { CloseOverlay(); _paused = false; AudioManager.I.Duck(false); RestartLevel(); }, 0.36f);
            UiButton.Create(_overlay, Loc.Get("menu"), 0f, -1.7f, 4.2f, 0.9f, Palette.Button, 102, () => { AudioManager.I.Duck(false); _app.ShowLevels(); }, 0.36f);
        }

        void RestartLevel()
        {
            _agent.Clear();
            _game.RestartLevel();
            AudioManager.I.Play("rewind");
            OnRoundStarted(true);
        }

        // =============================================================
        // Olay akışları
        // =============================================================
        void OnRoundStarted(bool fx)
        {
            _acc = 0f;
            _agent.Clear();
            _view.Bind(_game.Sim);
            _view.OnRoundStart(fx);
            if (fx)
            {
                Flash(Palette.WithA(Palette.TimeEnergy, 0.35f), 0.35f);
                AudioManager.I.Play("rewind", 0.6f);
            }
            if (_game.Round > 1 && _game.State == GameState.Ready && _tut == null)
                Toast(Loc.Get("round") + " " + _game.Round + "  •  " + _game.SecondsLeft.ToString("0") + " " + Loc.Get("sec"), 1.6f);
            if (_tut != null) _tut.OnRoundStart(_game.Round);
            else if (_game.Round == 1 && _def.Number <= 3 && !fx)
                Toast(Loc.Tr ? _def.HintTr : _def.HintEn, 5f);
        }

        void OnEchoCreated(int nextSeconds)
        {
            AudioManager.I.Play("echo");
            Haptics.Medium();
            _clockRoot.localScale = Vector3.one * 1.3f;
        }

        void OnParadox()
        {
            _busy = true;
            AudioManager.I.Play("paradox");
            Haptics.Heavy();
            Flash(Palette.WithA(Palette.Danger, 0.45f), 0.5f);
            Shake(0.35f, 0.18f);
            Toast(Loc.Get("paradox") + "\n" + Loc.Get("paradoxSub"), 1.5f, Palette.Danger);
            _app.Later(1.25f, () =>
            {
                _busy = false;
                _game.RestartRound();
                OnRoundStarted(true);
            });
        }

        void OnFell()
        {
            _busy = true;
            AudioManager.I.Play("fell");
            Haptics.Medium();
            Toast(Loc.Get("fell"), 1f, Palette.Danger);
            _app.Later(0.9f, () =>
            {
                _busy = false;
                _game.RestartRound();
                OnRoundStarted(true);
            });
        }

        void OnOutOfTime()
        {
            AudioManager.I.Play("fell", 0.6f, 1.4f);
            Haptics.Medium();
            AudioManager.I.Duck(true);
            _overlay = Panel(Loc.Get("outOfTime"), 5.4f);
            Ui.Label(_overlay, Ui.Wrap(Loc.Get("outOfTimeSub"), 26), 0.32f, Palette.TextDim, 102, 0f, 1.35f);
            float y = 0.3f;
            if (!_game.SecondChanceUsed)
            {
                bool free = SaveSystem.AdsRemoved;
                UiButton.Create(_overlay, Loc.Get(free ? "secondChanceFree" : "secondChance"), 0f, y, 4.4f, 1.0f, Palette.ButtonHot, 102, SecondChance, 0.4f);
                y -= 1.15f;
            }
            if (_game.Echoes.Count > 0)
            {
                UiButton.Create(_overlay, Loc.Get("undo"), 0f, y, 4.4f, 0.85f, Palette.Button, 102, () => { CloseOverlay(); AudioManager.I.Duck(false); Undo(); }, 0.34f);
                y -= 1.0f;
            }
            UiButton.Create(_overlay, Loc.Get("restartLife"), 0f, y, 4.4f, 0.85f, Palette.Button, 102, () => { CloseOverlay(); AudioManager.I.Duck(false); RetryLife(); }, 0.34f);
            y -= 1.0f;
            UiButton.Create(_overlay, Loc.Get("restartLevel"), 0f, y, 4.4f, 0.85f, Palette.Button, 102, () => { CloseOverlay(); AudioManager.I.Duck(false); RestartLevel(); }, 0.34f);
        }

        void SecondChance()
        {
            if (SaveSystem.AdsRemoved) { ApplySecondChance(); return; }
            if (!Ads.Service.RewardedReady) { Toast(Loc.Get("adNotReady")); return; }
            _busy = true;
            Ads.Service.ShowRewarded(ok =>
            {
                _busy = false;
                AdPolicy.MarkRewarded();
                if (ok) ApplySecondChance();
            });
        }

        void ApplySecondChance()
        {
            if (!_game.ApplySecondChance()) return;
            CloseOverlay();
            AudioManager.I.Duck(false);
            AudioManager.I.Play("give");
            _view.Flow(_clockRoot.position - _view.Root.position, _view.PlayerWorld() - _view.Root.position, Palette.Gold);
            Toast("+" + Rules.SecondChanceSeconds + " " + Loc.Get("sec"), 1.2f, Palette.Gold);
        }

        void OnWon()
        {
            _busy = true;
            AudioManager.I.Play("win");
            Haptics.Heavy();
            _view.WinFx();
            var d = SaveSystem.Data;
            int idx = _def.Number - 1;
            d.Stars[idx] = Mathf.Max(d.Stars[idx], _game.Stars);
            d.Unlocked = Mathf.Max(d.Unlocked, Mathf.Min(_def.Number + 1, Levels.All.Length));
            d.LevelsSinceInterstitial++;
            SaveSystem.Save();
            _app.Later(0.9f, ShowWinPanel);
        }

        void ShowWinPanel()
        {
            _busy = false;
            _overlay = Panel(Loc.Get("complete"), 5.6f);
            for (int i = 0; i < 3; i++)
            {
                bool got = i < _game.Stars;
                var s = Spr.Make("Star", _overlay, "star", got ? Palette.Gold : Palette.WithA(Palette.TextDim, 0.3f), 102, 0.01f, (i - 1) * 1.25f, 1.25f);
                var t = s.transform;
                float size = i == 1 ? 1.15f : 0.95f;
                int idx = i;
                Tween.Run(t, 0.45f, Ease.OutBack, k => { if (t != null) t.localScale = Vector3.one * size * k; }, () =>
                {
                    if (idx < _game.Stars) { AudioManager.I.Play("star", 0.8f, 1f + idx * 0.12f); Haptics.Light(); }
                }, 0.15f + i * 0.28f);
            }
            string info = (Loc.Tr ? "Yankı: " : "Echoes: ") + _game.Echoes.Count + "  (par " + _def.ParEchoes + ")   "
                        + (_game.Sim.GoldenTaken ? "★" : "☆") + (Loc.Tr ? " Altın Saniye" : " Golden Second");
            Ui.Label(_overlay, info, 0.28f, Palette.TextDim, 102, 0f, 0.3f);
            bool last = _def.Number >= Levels.All.Length;
            if (last) Ui.Label(_overlay, Ui.Wrap(Loc.Get("demoEnd"), 28), 0.3f, Palette.Gold, 102, 0f, -0.25f);
            UiButton.Create(_overlay, last ? Loc.Get("menu") : Loc.Get("next"), 0f, -0.9f, 4.4f, 1.05f, Palette.ButtonHot, 102, NextLevel, 0.45f);
            UiButton.Create(_overlay, Loc.Get("replay"), -1.15f, -2.1f, 2.1f, 0.85f, Palette.Button, 102, StartReplay, 0.28f);
            UiButton.Create(_overlay, Loc.Get("retry"), 1.15f, -2.1f, 2.1f, 0.85f, Palette.Button, 102, () => { CloseOverlay(); RestartLevel(); }, 0.28f);
        }

        void NextLevel()
        {
            var d = SaveSystem.Data;
            System.Action go = () =>
            {
                if (_def.Number >= Levels.All.Length) _app.ShowLevels();
                else _app.StartLevel(_def.Number + 1);
            };
            if (AdPolicy.ShouldShowInterstitial(_def.Number, SaveSystem.AdsRemoved, d.LevelsSinceInterstitial)
                && Ads.Service.InterstitialReady)
            {
                d.LevelsSinceInterstitial = 0;
                SaveSystem.Save();
                AdPolicy.MarkInterstitial();
                _busy = true;
                AudioManager.I.Duck(true);
                Ads.Service.ShowInterstitial(() => { AudioManager.I.Duck(false); go(); });
            }
            else go();
        }

        // ---------------- Bölüm sonu tekrar görüntüsü ----------------
        void StartReplay()
        {
            CloseOverlay();
            var board = Board.Parse(_def);
            _replaySim = new Simulation(board);
            _replaySim.Reset(_game.Echoes);
            _replayPlayer = _game.Current;
            _replayAcc = 0f;
            _replaying = true;
            _busy = true;
            _view.Bind(_replaySim);
            _view.OnRoundStart(true);
            Toast(Loc.Tr ? "TEKRAR  ×2" : "REPLAY  ×2", 1.5f, Palette.Gold);
        }

        void UpdateReplay(float dt)
        {
            _replayAcc += dt * 2f;
            bool done = false;
            while (_replayAcc >= Rules.TickDuration && !done)
            {
                _replayAcc -= Rules.TickDuration;
                _replaySim.Step(_replayPlayer.At(_replaySim.Tick));
                _view.OnTick(_replaySim.Events);
                foreach (var e in _replaySim.Events) if (e.Type == EvType.Won) done = true;
                if (_replaySim.Tick > _replayPlayer.Acts.Count + 4) done = true;
            }
            _view.Frame(Mathf.Clamp01(_replayAcc / Rules.TickDuration), dt * 2f, 0f);
            if (done)
            {
                _replaying = false;
                _view.WinFx();
                AudioManager.I.Play("win", 0.6f);
                _app.Later(0.9f, () => { _view.Bind(_game.Sim); ShowWinPanel(); });
            }
        }

        // =============================================================
        // Yardımcılar
        // =============================================================
        Transform Panel(string title, float height)
        {
            CloseOverlay();
            var root = new GameObject("Overlay").transform;
            root.SetParent(_root, false);
            // tüm ekranı kapatan engelleyici (altındaki dokunuşları yutar)
            var blocker = UiButton.Create(root, "", 0f, 0f, _app.HalfWidth * 2.2f, _app.HalfHeight * 2.2f, new Color(0, 0, 0, 0.55f), 99, null, 0.3f, "square");
            blocker.Silent = true;
            var panel = Spr.Make("Panel", root, "rounded", Palette.Panel, 100, 1f);
            panel.transform.localScale = new Vector3(5.6f, height, 1f);
            var border = Spr.Make("Border", root, "rounded", Palette.WithA(Palette.TimeEnergy, 0.25f), 99, 1f);
            border.transform.localScale = new Vector3(5.75f, height + 0.15f, 1f);
            Ui.Label(root, title, 0.62f, Palette.Text, 102, 0f, height * 0.5f - 0.65f);
            root.localScale = Vector3.one * 0.85f;
            Tween.Run(root, 0.3f, Ease.OutBack, k => { if (root != null) root.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k); });
            _overlay = root;
            return root;
        }

        void ShowDialog(string text, string ok, System.Action onOk, System.Action onCancel)
        {
            var p = Panel("", 3.6f);
            Ui.Label(p, Ui.Wrap(text, 24), 0.36f, Palette.Text, 102, 0f, 0.7f);
            UiButton.Create(p, ok, 1.2f, -0.8f, 2.2f, 0.95f, Palette.ButtonHot, 102, onOk, 0.38f);
            UiButton.Create(p, Loc.Get("cancel"), -1.2f, -0.8f, 2.2f, 0.95f, Palette.Button, 102, onCancel, 0.32f);
        }

        void CloseOverlay()
        {
            if (_overlay != null) Object.Destroy(_overlay.gameObject);
            _overlay = null;
        }

        void Toast(string text, float seconds = 2.2f, Color? color = null)
        {
            _toast.text = Ui.Wrap(text, 30);
            var col = color ?? Palette.Text;
            var t = _toast;
            Tween.Kill(t);
            t.transform.localScale = Vector3.one * 0.8f;
            Tween.Run(t, seconds, Ease.Linear, k =>
            {
                if (t == null) return;
                float a = k < 0.08f ? k / 0.08f : (k > 0.85f ? (1f - k) / 0.15f : 1f);
                t.color = Palette.WithA(col, a);
                t.transform.localScale = Vector3.one * Mathf.Lerp(t.transform.localScale.x, 1f, 0.25f);
            });
        }

        void Flash(Color c, float dur)
        {
            var f = _flash;
            Tween.Kill(f);
            Tween.Run(f, dur, Ease.OutQuad, k => { if (f != null) f.color = Palette.WithA(c, c.a * (1f - k)); });
        }

        void Shake(float dur, float amp)
        {
            var t = _view.Root;
            var basePos = t.localPosition;
            Tween.Run(t, dur, Ease.Linear, k =>
            {
                if (t == null) return;
                float a = amp * (1f - k);
                t.localPosition = basePos + new Vector3(Random.Range(-a, a), Random.Range(-a, a), 0f);
            }, () => { if (t != null) t.localPosition = basePos; });
        }

        public void Destroy() { if (_tut != null) _tut.Destroy(); _view.Destroy(); }
    }
}
