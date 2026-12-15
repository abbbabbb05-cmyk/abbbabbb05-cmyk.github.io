// ECHO SHIFT - Uygulama girişi. Sahneye hiçbir şey eklemen gerekmez:
// boş bir sahneyle Play'e bas, oyun kendini kurar.
using System;
using System.Collections.Generic;
using EchoShift.Core;
using EchoShift.Services;
using UnityEngine;

namespace EchoShift.Game
{
    public sealed class App : MonoBehaviour
    {
        public static App Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("[EchoShift]");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        Camera _cam;
        Transform _screenRoot;
        GameScreen _game;
        UiButton _pressed;
        readonly List<KeyValuePair<float, Action>> _later = new List<KeyValuePair<float, Action>>();
        readonly List<Transform> _stars = new List<Transform>();
        Action _onBack;
        string _screenName = "";
        readonly List<Transform> _spin = new List<Transform>();

        public float HalfWidth { get; private set; }
        public float HalfHeight { get; private set; }
        public float SafeTop { get; private set; }
        public float SafeBottom { get; private set; }
        public float BoardYOffset { get; private set; }

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
#if !(ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
            Input.multiTouchEnabled = false;
#endif

            SaveSystem.Load();
            Loc.Init();
            gameObject.AddComponent<AudioManager>();
            SetupCamera();
            BuildBackground();

            Ads.Create(this);
            Ads.Service.Init(null);
            Purchases.Init();
            Purchases.OnPurchased += id => { if (_screenName == "shop") ShowShop(); };

            AudioManager.I.StartMusic();
            ShowMenu();
        }

        // ---------------- kamera / yerleşim ----------------
        void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                _cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            if (FindListener() == null) _cam.gameObject.AddComponent<AudioListener>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.BgBottom;
            _cam.transform.position = new Vector3(0, 0, -10);
            Layout();
        }

        static AudioListener FindListener()
        {
            var l = Camera.main != null ? Camera.main.GetComponent<AudioListener>() : null;
            return l;
        }

        int _lastW, _lastH;
        void Layout()
        {
            _lastW = Screen.width; _lastH = Screen.height;
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            const float needW = 7.6f, needH = 16.6f;
            var safe = Screen.safeArea;
            // çentik/alt çubuk payını düşerek yükseklik hesabı: tahta asla HUD'un altına girmez
            float usable = Mathf.Clamp(safe.height / Mathf.Max(1f, Screen.height), 0.7f, 1f);
            _cam.orthographicSize = Mathf.Max(needH * 0.5f / usable, needW / (2f * aspect));
            HalfHeight = _cam.orthographicSize;
            HalfWidth = HalfHeight * aspect;
            float unitsPerPixel = HalfHeight * 2f / Mathf.Max(1, Screen.height);
            SafeTop = HalfHeight - (Screen.height - safe.yMax) * unitsPerPixel;
            SafeBottom = -HalfHeight + safe.yMin * unitsPerPixel;
            BoardYOffset = (SafeTop - 2.9f + SafeBottom + 2.4f) * 0.5f;
        }

        void BuildBackground()
        {
            var bg = Spr.Make("Background", transform, "gradient", Color.white, -100);
            bg.transform.localScale = new Vector3(HalfWidth * 2.4f, HalfHeight * 2.4f / 16f, 1f);
            for (int i = 0; i < 70; i++)
            {
                float x = UnityEngine.Random.Range(-HalfWidth, HalfWidth);
                float y = UnityEngine.Random.Range(-HalfHeight, HalfHeight);
                var s = Spr.Make("Star", transform, i % 7 == 0 ? "spark" : "circle", Palette.WithA(Color.white, UnityEngine.Random.Range(0.15f, 0.6f)), -90,
                                 UnityEngine.Random.Range(0.03f, i % 7 == 0 ? 0.35f : 0.08f), x, y);
                _stars.Add(s.transform);
            }
        }

        // ---------------- ekranlar ----------------
        Transform NewScreen(string name)
        {
            _screenName = name;
            _spin.Clear();
            if (_game != null) { _game.Destroy(); _game = null; }
            if (_screenRoot != null) Destroy(_screenRoot.gameObject);
            _screenRoot = new GameObject("Screen").transform;
            _screenRoot.SetParent(transform, false);
            _pressed = null;
            return _screenRoot;
        }

        public void ShowMenu()
        {
            var root = NewScreen("menu");
            _onBack = null;
            // logo: dönen saat çarkı + yankı halkaları
            var logo = new GameObject("Logo").transform;
            logo.SetParent(root, false);
            logo.localPosition = new Vector3(0, 3.6f, 0);
            Spr.Make("Glow", logo, "glow", Palette.WithA(Palette.TimeEnergy, 0.45f), 1, 5f);
            var gear = Spr.Make("Gear", logo, "gear", Palette.WithA(Palette.TimeEnergy, 0.5f), 2, 2.6f);
            for (int i = 0; i < 3; i++)
                Spr.Make("EchoGhost", logo, "circle", Palette.WithA(Palette.Echo[i], 0.45f), 3, 0.8f, -0.9f + i * 0.45f, -0.05f);
            Spr.Make("Tik", logo, "circle", Palette.Player, 4, 0.95f, 0.55f, 0f);
            Spr.Make("EyeL", logo, "circle", Palette.Hex(0x1A1440), 5, 0.14f, 0.43f, 0.1f);
            Spr.Make("EyeR", logo, "circle", Palette.Hex(0x1A1440), 5, 0.14f, 0.67f, 0.1f);
            _spin.Add(gear.transform);

            Ui.Label(root, "ECHO SHIFT", 1.15f, Palette.Text, 10, 0f, 1.05f);
            Ui.Label(root, Loc.Get("tagline"), 0.34f, Palette.TimeEnergy, 10, 0f, 0.2f);

            UiButton.Create(root, Loc.Get("play"), 0f, -1.4f, 4.6f, 1.35f, Palette.ButtonHot, 20, () =>
            {
                int next = Mathf.Clamp(SaveSystem.Data.Unlocked, 1, Levels.All.Length);
                StartLevel(next);
            }, 0.6f);
            UiButton.Create(root, Loc.Get("levels"), 0f, -2.95f, 4.2f, 1.0f, Palette.Button, 20, ShowLevels, 0.4f);
            UiButton.Create(root, Loc.Get("shop"), -1.1f, -4.25f, 2.0f, 0.95f, Palette.Button, 20, ShowShop, 0.32f);
            UiButton.Create(root, Loc.Get("settings"), 1.1f, -4.25f, 2.0f, 0.95f, Palette.Button, 20, ShowSettings, 0.32f);
            Ui.Label(root, "★ " + SaveSystem.TotalStars() + " / " + Levels.All.Length * 3, 0.36f, Palette.Gold, 10, 0f, SafeBottom + 0.7f);
        }

        public void ShowLevels()
        {
            var root = NewScreen("levels");
            _onBack = ShowMenu;
            Ui.Label(root, Loc.Get("levels"), 0.8f, Palette.Text, 10, 0f, SafeTop - 1.2f);
            Ui.Label(root, Loc.Tr ? "DÜNYA 1 · SAAT BAHÇESİ" : "WORLD 1 · CLOCK GARDEN", 0.32f, Palette.TimeEnergy, 10, 0f, SafeTop - 2.0f);
            for (int i = 0; i < Levels.All.Length; i++)
            {
                int n = i + 1;
                int col = i % 3, row = i / 3;
                float x = (col - 1) * 2.1f, y = 2.6f - row * 2.1f;
                bool open = n <= SaveSystem.Data.Unlocked;
                var b = UiButton.Create(root, open ? n.ToString() : "", x, y, 1.75f, 1.75f, open ? Palette.Button : Palette.WithA(Palette.Button, 0.35f), 20,
                                        open ? (Action)(() => StartLevel(n)) : null, 0.6f, "rounded");
                if (!open) Spr.Make("Lock", b.transform, "rounded", Palette.WithA(Palette.TextDim, 0.6f), 21, 0.4f);
                int st = SaveSystem.Data.Stars[i];
                for (int s = 0; s < 3; s++)
                    Spr.Make("Star", b.transform, "star", s < st ? Palette.Gold : Palette.WithA(Palette.TextDim, open ? 0.3f : 0.1f), 22, 0.32f, (s - 1) * 0.36f, -0.55f);
            }
            UiButton.Create(root, Loc.Get("back"), 0f, SafeBottom + 1.0f, 3.2f, 0.95f, Palette.Button, 20, ShowMenu, 0.36f);
        }

        public void StartLevel(int n)
        {
            var root = NewScreen("game");
            _onBack = null;
            var def = Levels.All[Mathf.Clamp(n, 1, Levels.All.Length) - 1];
            _game = new GameScreen(this, root, def);
        }

        public void ShowSettings()
        {
            var root = NewScreen("settings");
            _onBack = ShowMenu;
            var d = SaveSystem.Data;
            Ui.Label(root, Loc.Get("settings"), 0.8f, Palette.Text, 10, 0f, SafeTop - 1.2f);
            float y = 3.6f;
            Toggle(root, Loc.Get("sound"), y, () => d.Sfx, v => d.Sfx = v); y -= 1.25f;
            Toggle(root, Loc.Get("music"), y, () => d.Music, v => d.Music = v); y -= 1.25f;
            Toggle(root, Loc.Get("haptics"), y, () => d.Haptics, v => { d.Haptics = v; if (v) Haptics.Medium(); }); y -= 1.25f;
            Ui.Label(root, Loc.Get("language"), 0.4f, Palette.Text, 10, -3.0f, y, TextAnchor.MiddleLeft);
            UiButton.Create(root, Loc.Tr ? "TÜRKÇE" : "ENGLISH", 1.9f, y, 2.4f, 0.85f, Palette.ButtonHot, 20, () => { Loc.Set(!Loc.Tr); ShowSettings(); }, 0.32f);
            y -= 1.6f;
            if (Ads.Service.PrivacyOptionsRequired)
            {
                UiButton.Create(root, Loc.Get("privacy"), 0f, y, 5.6f, 0.9f, Palette.Button, 20, () => Ads.Service.ShowPrivacyOptions(), 0.32f);
                y -= 1.1f;
            }
            UiButton.Create(root, Loc.Get("restore"), 0f, y, 5.6f, 0.9f, Palette.Button, 20, () =>
                Purchases.Restore(ok => ToastLabel(root, ok ? Loc.Get("thanks") : Loc.Get("shopSoon"))), 0.32f);
            UiButton.Create(root, Loc.Get("back"), 0f, SafeBottom + 1.0f, 3.2f, 0.95f, Palette.Button, 20, ShowMenu, 0.36f);
            Ui.Label(root, "v" + Application.version + "  ·  Numan Games", 0.24f, Palette.TextDim, 10, 0f, SafeBottom + 0.25f);
        }

        void Toggle(Transform root, string label, float y, Func<bool> get, Action<bool> set)
        {
            Ui.Label(root, label, 0.4f, Palette.Text, 10, -3.0f, y, TextAnchor.MiddleLeft);
            UiButton btn = null;
            btn = UiButton.Create(root, get() ? Loc.Get("on") : Loc.Get("off"), 1.9f, y, 2.4f, 0.85f,
                                  get() ? Palette.ButtonHot : Palette.Button, 20, null, 0.32f);
            btn.OnClick = () =>
            {
                set(!get());
                SaveSystem.Save();
                btn.Text.text = get() ? Loc.Get("on") : Loc.Get("off");
                btn.SetColor(get() ? Palette.ButtonHot : Palette.Button);
            };
        }

        public void ShowShop()
        {
            var root = NewScreen("shop");
            _onBack = ShowMenu;
            var d = SaveSystem.Data;
            Ui.Label(root, Loc.Get("shop"), 0.8f, Palette.Text, 10, 0f, SafeTop - 1.2f);
            ShopItem(root, 3.7f, Loc.Get("noAds"), Loc.Get("noAdsDesc"), ProductIds.NoAds, "2,99 $", SaveSystem.AdsRemoved);
            ShopItem(root, 1.5f, Loc.Get("supporter"), Loc.Get("supporterDesc"), ProductIds.Supporter, "4,99 $", d.Supporter);

            Ui.Label(root, Loc.Get("skins"), 0.42f, Palette.Text, 10, 0f, -0.3f);
            for (int i = 0; i < Skins.Colors.Length; i++)
            {
                int idx = i;
                float x = (i % 3 - 1) * 2.0f, y = -1.5f - (i / 3) * 1.75f;
                bool un = Skins.Unlocked(i);
                var b = UiButton.Create(root, "", x, y, 1.5f, 1.5f, d.Skin == i ? Palette.ButtonHot : Palette.Button, 20,
                                        un ? (Action)(() => { d.Skin = idx; SaveSystem.Save(); ShowShop(); }) : null, 0.3f, "rounded");
                Spr.Make("Skin", b.transform, "circle", un ? Skins.Colors[i] : Palette.WithA(Skins.Colors[i], 0.25f), 22, 0.7f, 0f, 0.12f);
                string sub = un ? (Loc.Tr ? Skins.NamesTr[i] : Skins.NamesEn[i])
                           : Skins.StarsNeeded[i] > 0 ? "★" + Skins.StarsNeeded[i] : (Loc.Tr ? "Paket" : "Pack");
                Ui.Label(b.transform, sub, 0.22f, Palette.Text, 23, 0f, -0.5f);
            }
            UiButton.Create(root, Loc.Get("back"), 0f, SafeBottom + 1.0f, 3.2f, 0.95f, Palette.Button, 20, ShowMenu, 0.36f);
        }

        void ShopItem(Transform root, float y, string title, string desc, string id, string fallbackPrice, bool owned)
        {
            var bg = Spr.Make("Card", root, "rounded", Palette.Panel, 5, 1f, 0f, y);
            bg.transform.localScale = new Vector3(6.6f, 1.9f, 1f);
            Ui.Label(root, title, 0.42f, Palette.Gold, 10, -3.0f, y + 0.45f, TextAnchor.MiddleLeft);
            Ui.Label(root, Ui.Wrap(desc, 26), 0.26f, Palette.TextDim, 10, -3.0f, y - 0.3f, TextAnchor.MiddleLeft);
            string price = owned ? Loc.Get("owned") : Purchases.Price(id, fallbackPrice);
            var b = UiButton.Create(root, price, 2.15f, y + 0.25f, 1.9f, 0.85f, owned ? Palette.Button : Palette.ButtonHot, 20, null, 0.3f);
            if (owned) { b.SetInteractable(false); return; }
            b.OnClick = () =>
            {
                if (!Purchases.Available) { ToastLabel(root, Loc.Get("shopSoon")); return; }
                Purchases.Buy(id, ok => { if (ok) { AudioManager.I.Play("win"); ShowShop(); } });
            };
        }

        void ToastLabel(Transform root, string text)
        {
            if (root == null) return;
            var tm = Ui.Label(root, text, 0.34f, Palette.Gold, 80, 0f, SafeBottom + 2.1f);
            Later(2f, () => { if (tm != null) Destroy(tm.gameObject); });
        }

        // ---------------- döngü & giriş ----------------
        public void Later(float seconds, Action a) { _later.Add(new KeyValuePair<float, Action>(Time.unscaledTime + seconds, a)); }

        void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH) Layout();

            for (int i = _later.Count - 1; i >= 0; i--)
            {
                if (i >= _later.Count) continue;
                if (Time.unscaledTime >= _later[i].Key)
                {
                    var a = _later[i].Value;
                    _later.RemoveAt(i);
                    try { if (a != null) a(); } catch (Exception e) { Debug.LogException(e); }
                }
            }

            float t = Time.unscaledTime;
            for (int i = 0; i < _stars.Count; i++)
            {
                var s = _stars[i];
                var p = s.localPosition;
                p.y -= Time.unscaledDeltaTime * (0.03f + (i % 5) * 0.01f);
                if (p.y < -HalfHeight - 0.5f) p.y = HalfHeight + 0.5f;
                s.localPosition = p;
            }

            foreach (var sp in _spin) if (sp != null) sp.Rotate(0f, 0f, -20f * Time.unscaledDeltaTime);

            HandleInput();
            if (_game != null) _game.Update(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }

        void HandleInput()
        {
            if (BackPressed())
            {
                if (_game != null) _game.OnBack();
                else if (_onBack != null) _onBack();
            }

            Vector2 screen;
            if (PointerDown(out screen))
            {
                Vector2 w = _cam.ScreenToWorldPoint(screen);
                var b = UiButton.TopAt(w);
                if (b != null)
                {
                    if (b.Interactable && b.OnClick != null) { _pressed = b; b.PressVisual(true); }
                    return; // buton (veya engelleyici) dokunuşu yuttu
                }
                if (_game != null) _game.OnTap(w);
            }
            if (PointerUp(out screen) && _pressed != null)
            {
                var b = _pressed;
                _pressed = null;
                if (b == null) return;
                b.PressVisual(false);
                Vector2 w = _cam.ScreenToWorldPoint(screen);
                if (b.Contains(w) && b.Interactable && b.OnClick != null)
                {
                    if (!b.Silent) { AudioManager.I.Play("click"); Haptics.Light(); }
                    try { b.OnClick(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
        }

        static bool PointerDown(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var p = UnityEngine.InputSystem.Pointer.current;
            if (p != null && p.press.wasPressedThisFrame) { pos = p.position.ReadValue(); return true; }
            pos = Vector2.zero; return false;
#else
            if (Input.GetMouseButtonDown(0)) { pos = Input.mousePosition; return true; }
            pos = Vector2.zero; return false;
#endif
        }

        static bool PointerUp(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var p = UnityEngine.InputSystem.Pointer.current;
            if (p != null && p.press.wasReleasedThisFrame) { pos = p.position.ReadValue(); return true; }
            pos = Vector2.zero; return false;
#else
            if (Input.GetMouseButtonUp(0)) { pos = Input.mousePosition; return true; }
            pos = Vector2.zero; return false;
#endif
        }

        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveSystem.Save();
        }

        void OnApplicationQuit() { SaveSystem.Save(); }
    }
}
