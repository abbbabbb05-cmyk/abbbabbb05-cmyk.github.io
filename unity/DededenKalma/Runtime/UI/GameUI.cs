// Arayüz altyapısı (UI Toolkit, tamamen koddan kurulur): üst bilgi şeridi, yan menü, panel sistemi,
// bildirimler ve gece geçiş perdesi. Panel içerikleri Panels.cs dosyasındadır.
using System;
using DededenKalma.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace DededenKalma
{
    public sealed partial class GameUI : MonoBehaviour
    {
        GameApp _app;
        UIDocument _doc;
        VisualElement _root, _hud, _panelLayer, _toastWrap, _fade;
        Label _toast, _fadeText;
        IVisualElementScheduledItem _toastJob;

        // HUD öğeleri
        Label _dateTitle, _dateSub, _clock, _money, _energy, _feed, _morale;
        VisualElement _clockIcon;
        VisualElement _edgeArrow;
        bool _clockNight = true;
        VisualElement _energyFill, _feedFill, _moraleFill, _notices;
        Label _hint;
        Button _sleepBtn;

        // Açık panel
        Action<VisualElement> _panelBuild;
        ScrollView _panelScroll;
        Label _panelTitle, _panelSub;
        Func<string> _panelSubFn;
        public bool PanelOpen => _panelLayer != null && _panelLayer.childCount > 0;
        public bool Blocking { get; private set; }   // hikâye, rapor, oyun sonu gibi zorunlu ekranlar

        GameState S => _app.Sim.S;
        Simulation Sim => _app.Sim;

        public void Init(GameApp app)
        {
            _app = app;
            gameObject.SetActive(false);
            _doc = gameObject.AddComponent<UIDocument>();
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            // Tema: Resources'taki .tss; yüklenemezse boş tema (bütün görünüm zaten Game.uss'te tanımlı)
            ps.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DefaultTheme");
            if (ps.themeStyleSheet == null)
            {
                var all = Resources.LoadAll<ThemeStyleSheet>("UI");
                ps.themeStyleSheet = all.Length > 0 ? all[0] : ScriptableObject.CreateInstance<ThemeStyleSheet>();
                if (all.Length == 0) Debug.Log("[DededenKalma] UI teması bulunamadı; Game.uss stilleri kullanılıyor (görünüm etkilenmez).");
            }
            ps.clearColor = false;
            _doc.panelSettings = ps;
            gameObject.SetActive(true);
            Build();
        }

        void Build()
        {
            var r = _doc.rootVisualElement;
            r.Clear();
            r.styleSheets.Clear();
            var uss = Resources.Load<StyleSheet>("UI/Game");
            if (uss != null) r.styleSheets.Add(uss);
            r.pickingMode = PickingMode.Ignore;

            _root = new VisualElement { name = "root", pickingMode = PickingMode.Ignore };
            _root.AddToClassList("root");
            _root.AddToClassList("layer");
            var font = Resources.Load<Font>("Fonts/Nunito-SemiBold");
            if (font != null) _root.style.unityFont = font;
            r.Add(_root);

            _hud = Layer("hud");
            BuildHud();
            BuildQuestCard();
            _sheetLayer = Layer("sheetLayer");
            _sheetLayer.AddToClassList("sheet-layer");
            _panelLayer = Layer("panels");
            _toastWrap = new VisualElement { pickingMode = PickingMode.Ignore };
            _toastWrap.AddToClassList("toast-wrap");
            _toast = new Label();
            _toast.AddToClassList("toast");
            _toast.pickingMode = PickingMode.Ignore;
            _toastWrap.Add(_toast);
            _root.Add(_toastWrap);
            BuildCoach();
            _edgeArrow = Div("edge-arrow");
            _edgeArrow.pickingMode = PickingMode.Ignore;
            _edgeArrow.style.backgroundImage = new StyleBackground(GuideArrow.ArrowTexture());
            _edgeArrow.style.display = DisplayStyle.None;
            _root.Add(_edgeArrow);
            _fade = Layer("fade");
            _fade.AddToClassList("fade");
            _fadeText = new Label();
            _fadeText.AddToClassList("fade-text");
            _fade.Add(_fadeText);
            _fade.pickingMode = PickingMode.Ignore;
            ApplySafeArea();
        }

        VisualElement Layer(string name)
        {
            var v = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            v.AddToClassList("layer");
            _root.Add(v);
            return v;
        }

        Rect _lastSafe;
        void ApplySafeArea()
        {
            var panel = _root.panel;
            var safe = Screen.safeArea;
            _lastSafe = safe;
            if (panel == null) return;
            var tl = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(safe.xMin, Screen.height - safe.yMax));
            var br = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(safe.xMax, Screen.height - safe.yMin));
            var full = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(Screen.width, Screen.height));
            _hud.style.left = tl.x; _hud.style.top = tl.y;
            _hud.style.right = Mathf.Max(0, full.x - br.x); _hud.style.bottom = Mathf.Max(0, full.y - br.y);
        }

        void Update()
        {
            if (Screen.safeArea != _lastSafe) ApplySafeArea();
        }

        /// <summary>Ekran noktası arayüzün üstünde mi? (Dünya dokunuşlarını engellemek için)</summary>
        public bool IsOverUI(Vector2 screenPos)
        {
            if (Blocking || PanelOpen) return true;
            var panel = _root?.panel;
            if (panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
            var picked = panel.Pick(p);
            return picked != null;
        }

        /// <summary>Dil değişince bütün arayüzü yeniden kurar.</summary>
        public void Rebuild()
        {
            var build = _panelBuild;
            Build();
            Refresh();
            if (build != null) build(null);
        }

        // ------------------------------------------------------------------ Yardımcılar
        public static Label L(string text, string cls = null)
        {
            var l = new Label(text);
            if (cls != null) foreach (var c in cls.Split(' ')) l.AddToClassList(c);
            return l;
        }

        public static Button B(string text, Action onClick, string cls = "btn", bool enabled = true)
        {
            var b = new Button(onClick) { text = text };
            b.ClearClassList();
            foreach (var c in cls.Split(' ')) b.AddToClassList(c);
            b.SetEnabled(enabled);
            return b;
        }

        public static VisualElement Div(string cls = null, params VisualElement[] kids)
        {
            var v = new VisualElement();
            if (cls != null) foreach (var c in cls.Split(' ')) v.AddToClassList(c);
            foreach (var k in kids) if (k != null) v.Add(k);
            return v;
        }

        public static VisualElement Meter(float v, float max, string level)
        {
            var m = Div("meter");
            var f = Div("meter-fill " + (level ?? ""));
            f.style.width = new Length(Mathf.Clamp01(max > 0 ? v / max : 0) * 100f, LengthUnit.Percent);
            m.Add(f);
            return m;
        }

        public static string Level(float v) => v >= 60 ? "good" : v >= 30 ? "warn" : "bad";
        static string T(string key, params string[] args) => Loc.T(key, args);
        static string Money(float v) => Loc.Money(v);

        // ------------------------------------------------------------------ HUD
        void BuildHud()
        {
            var top = Div("hud-top");
            top.pickingMode = PickingMode.Ignore;
            var left = Div("hud-left");
            left.pickingMode = PickingMode.Ignore;

            var date = Div("card");
            var dateRow = Div(null);
            dateRow.style.flexDirection = FlexDirection.Row;
            dateRow.style.alignItems = Align.Center;
            _dateTitle = L("", "date-title");
            _clock = L("", "clock");
            _clockIcon = Div("clock-icon");
            dateRow.Add(_dateTitle); dateRow.Add(_clockIcon); dateRow.Add(_clock);
            date.Add(dateRow);
            _dateSub = L("", "date-sub");
            date.Add(_dateSub);
            left.Add(date);

            var stats = Div("card stats");
            stats.Add(Stat("money", "hud.money", out _money, out _));
            stats.Add(Stat("energy", "hud.energy", out _energy, out _energyFill));
            stats.Add(Stat("feed", "hud.feed", out _feed, out _feedFill));
            stats.Add(Stat("morale", "hud.morale", out _morale, out _moraleFill));
            left.Add(stats);
            top.Add(left);
            _hud.Add(top);

            var right = Div("hud-right");
            right.Add(SideButton("animals", "ui.menu.animals", () => ShowAnimals()));
            right.Add(SideButton("market", "ui.menu.market", () => ShowMarket(0)));
            right.Add(SideButton("build", "ui.menu.build", () => ShowBuild()));
            right.Add(SideButton("family", "ui.menu.family", () => ShowFamily(0)));
            right.Add(SideButton("log", "ui.menu.log", () => ShowLog()));
            right.Add(SideButton("settings", "ui.menu.settings", () => ShowSettings()));
            _hud.Add(right);

            var bottom = Div("hud-bottom");
            bottom.pickingMode = PickingMode.Ignore;
            var leftCol = Div("notices");
            leftCol.pickingMode = PickingMode.Ignore;
            _notices = Div(null);
            _notices.pickingMode = PickingMode.Ignore;
            _hint = L(T("ui.hint.tap"), "hint");
            _hint.pickingMode = PickingMode.Ignore;
            leftCol.Add(_notices);
            leftCol.Add(_hint);
            bottom.Add(leftCol);
            _sleepBtn = B(T("ui.sleep"), () => _app.Sleep(), "sleep-btn");
            bottom.Add(_sleepBtn);
            _hud.Add(bottom);
        }

        /// <summary>Simgeli yan menü düğmesi (simge yoksa yalnızca yazı).</summary>
        VisualElement SideButton(string icon, string labelKey, Action onClick)
        {
            var tex = Art.Load("UI/ikon_" + icon);
            if (tex == null) return B(T(labelKey), onClick, "side-btn");
            // Simge + yazı ayrı öğeler: Button'ın kendi metni simgenin altında kalıyordu.
            var b = B("", onClick, "side-btn with-icon");
            var ic = Div("side-icon");
            ic.pickingMode = PickingMode.Ignore;
            ic.style.backgroundImage = new StyleBackground(tex);
            var lb = L(T(labelKey), "side-label");
            lb.pickingMode = PickingMode.Ignore;
            b.Add(ic);
            b.Add(lb);
            return b;
        }

        VisualElement Stat(string icon, string labelKey, out Label value, out VisualElement fill)
        {
            var s = Div("stat");
            var ic = Div("stat-icon");
            ic.style.backgroundImage = new StyleBackground(Art.LoadOr("UI/ikon_" + icon, () => Placeholders.Icon(icon)));
            s.Add(ic);
            var col = Div(null);
            col.Add(L(T(labelKey).ToUpperInvariant(), "stat-label"));
            value = L("", "stat-value");
            col.Add(value);
            fill = null;
            if (icon != "money")
            {
                var m = Div("meter");
                fill = Div("meter-fill");
                m.Add(fill);
                col.Add(m);
            }
            s.Add(col);
            return s;
        }

        static void SetFill(VisualElement fill, float v, float max, string level)
        {
            if (fill == null) return;
            fill.style.width = new Length(Mathf.Clamp01(max > 0 ? v / max : 0) * 100f, LengthUnit.Percent);
            fill.EnableInClassList("good", level == "good");
            fill.EnableInClassList("warn", level == "warn");
            fill.EnableInClassList("bad", level == "bad");
        }

        public void SetClock(float hour)
        {
            int h = Mathf.Clamp((int)hour, 0, 23), m = Mathf.Clamp((int)((hour - (int)hour) * 60f) / 10 * 10, 0, 50);
            _clock.text = h.ToString("00") + ":" + m.ToString("00");
            bool night = hour >= 19.5f || hour < 6f;
            if (night != _clockNight)
            {
                _clockNight = night;
                var tex = Art.Load(night ? "UI/ikon_moon" : "UI/ikon_sun");
                _clockIcon.style.display = tex != null ? DisplayStyle.Flex : DisplayStyle.None;
                if (tex != null) _clockIcon.style.backgroundImage = new StyleBackground(tex);
            }
        }

        /// <summary>Durum değişince HUD'u ve açık paneli günceller (her karede değil).</summary>
        public void Refresh()
        {
            if (_app == null || _app.Sim == null) return;
            var d = Sim.Today;
            _dateTitle.text = T("date.full", d.DayOfMonth.ToString(), Loc.K(Calendar.MonthKeys[d.Month]));
            _dateSub.text = T("date.sub", Loc.K(Calendar.WeekdayKeys[d.Weekday]), d.Year.ToString(), Loc.K(Calendar.SeasonKeys[(int)Sim.Season]));
            _money.text = Money(S.money);
            _money.EnableInClassList("neg", S.money < 0);
            _energy.text = S.energy + " / " + S.energyMax;
            SetFill(_energyFill, S.energy, S.energyMax, S.energy <= 2 ? "bad" : null);
            _feed.text = Loc.Number(S.feed, 0) + " kg";
            float days = Sim.FeedDaysLeft();
            SetFill(_feedFill, S.feed, Sim.FeedCapacity, S.animals.Count > 0 && days < 3 ? "bad" : "good");
            _morale.text = Mathf.RoundToInt(S.morale).ToString();
            SetFill(_moraleFill, S.morale, 100, Level(S.morale));
            _sleepBtn.SetEnabled(!S.gameOver);
            RefreshNotices();
            RefreshQuest();
            if (_panelBuild != null && !Blocking) RebuildPanel();
        }

        void RefreshNotices()
        {
            _notices.Clear();
            var d = Sim.Today;
            // Öncelik sırasıyla en fazla 2 bildirim; ekranın altını kaplamasın
            var list = new System.Collections.Generic.List<(string text, string cls)>();
            int sick = 0; foreach (var a in S.animals) if (a.IsSick) sick++;
            if (sick > 0) list.Add((T("ui.notice.sick", Loc.N(sick)), "bad"));
            if (S.animals.Count > 0 && Sim.FeedDaysLeft() < 3) list.Add((T("ui.notice.feed", Loc.N(Mathf.Floor(Sim.FeedDaysLeft()))), "bad"));
            if (Sim.DaysToBill <= 3) list.Add((T(Sim.DaysToBill == 0 ? "ui.notice.bills.today" : "ui.notice.bills", Loc.N(Sim.DaysToBill), Loc.M(Sim.MonthlyTotal)), "warn"));
            if (S.energy == 0) list.Add((T("ui.notice.tired"), "warn"));
            if (Sim.KurbanSeason) list.Add((T("ui.notice.kurban", Loc.N(Calendar.DaysToKurban(S.day))), "warn"));
            if (Sim.MarketDay) list.Add((T(Calendar.IsVillageBazaar(d.Weekday) ? "ui.notice.market.sat" : "ui.notice.market"), "good"));
            if (!Sim.GrazingOpen && Sim.HasRuminants()) list.Add((T("ui.notice.nograze"), "warn"));
            if (Sim.Count(Species.Cow) == 0 && !Guide.Active(S))
                list.Add((T("ui.notice.firstcow", Loc.M(Sim.BuyPrice(Defs.Breed("cow.yerli"), false))), ""));
            for (int i = 0; i < list.Count && i < 2; i++)
            {
                var n = L(list[i].text, "notice " + list[i].cls);
                n.pickingMode = PickingMode.Ignore;
                _notices.Add(n);
            }
        }

        /// <summary>
        /// Rehber hedefi ekran dışındaysa ekranın kenarında hedefi gösteren ok. screen: hedefin ekran konumu (piksel);
        /// null ise ok gizlenir.
        /// </summary>
        public void SetEdgeArrow(Vector2? screen)
        {
            var panel = _root?.panel;
            if (screen == null || panel == null || Blocking || PanelOpen) { _edgeArrow.style.display = DisplayStyle.None; return; }
            var p = screen.Value;
            float m = 70f;
            bool inside = p.x > m && p.x < Screen.width - m && p.y > m && p.y < Screen.height - m;
            if (inside) { _edgeArrow.style.display = DisplayStyle.None; return; }
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var dir = (p - c).normalized;
            float sx = (Screen.width * 0.5f - m) / Mathf.Max(0.001f, Mathf.Abs(dir.x));
            float sy = (Screen.height * 0.5f - m) / Mathf.Max(0.001f, Mathf.Abs(dir.y));
            var edge = c + dir * Mathf.Min(sx, sy);
            var pp = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(edge.x, Screen.height - edge.y));
            _edgeArrow.style.display = DisplayStyle.Flex;
            _edgeArrow.style.left = pp.x - 42f;
            _edgeArrow.style.top = pp.y - 42f;
            // Ok dokusu aşağıyı gösteriyor; ekran y'si yukarı, panel y'si aşağı
            float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            _edgeArrow.style.rotate = new Rotate(new Angle(ang, AngleUnit.Degree));
        }

        /// <summary>Öğretici kart: başlık, 2-4 madde, "Anladım". Kapanınca onClose.</summary>
        public void ShowTip(string key, Texture2D icon, Action onClose)
        {
            var card = Div("tip");
            var head = Div("tip-head");
            if (icon != null) { var ic = Div("tip-icon"); ic.style.backgroundImage = new StyleBackground(icon); head.Add(ic); }
            head.Add(Div(null, L(T("tip.kicker").ToUpperInvariant(), "tip-kicker"), L(T(key + ".title"), "tip-title")));
            card.Add(head);
            foreach (var line in T(key + ".body").Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                card.Add(Div("tip-line", Div("tip-dot"), L(line.Trim(), "tip-text")));
            }
            var ok = B(T("tip.ok"), () => { CloseBlocking(); onClose?.Invoke(); }, "btn primary big");
            ok.style.marginTop = 14;
            card.Add(ok);
            OpenBlocking(card);
        }

        public void SetHint(string key)
        {
            _hint.style.display = key == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (key != null) _hint.text = T(key);
        }

        public void SetHintText(string text)
        {
            _hint.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _hint.text = text ?? "";
        }

        // ------------------------------------------------------------------ Paneller
        public void OpenPanel(string title, Func<string> sub, Action<VisualElement> build, bool narrow = false)
        {
            ClosePanel();
            CloseSheet();
            _panelBuild = c => { if (c == null) OpenPanel(title, sub, build, narrow); else build(c); };
            _panelSubFn = sub;
            var back = Div("layer backdrop");
            back.RegisterCallback<PointerDownEvent>(e => { if (e.target == back) ClosePanel(); });
            var sheet = Div("sheet" + (narrow ? " narrow" : ""));
            var head = Div("sheet-head");
            var titles = Div(null);
            _panelTitle = L(title, "sheet-title");
            _panelSub = L(sub != null ? sub() : "", "sheet-sub");
            titles.Add(_panelTitle);
            titles.Add(_panelSub);
            head.Add(titles);
            head.Add(B("×", ClosePanel, "close-btn"));
            sheet.Add(head);
            _panelScroll = new ScrollView(ScrollViewMode.Vertical);
            _panelScroll.AddToClassList("scroll");
            sheet.Add(_panelScroll);
            back.Add(sheet);
            _panelLayer.Add(back);
            build(_panelScroll.contentContainer);
            _app.OnPanelOpened();
        }

        void RebuildPanel()
        {
            if (_panelScroll == null || _panelBuild == null) return;
            var offset = _panelScroll.scrollOffset;
            _panelScroll.contentContainer.Clear();
            if (_panelSubFn != null) _panelSub.text = _panelSubFn();
            _panelBuild(_panelScroll.contentContainer);
            _panelScroll.schedule.Execute(() => _panelScroll.scrollOffset = offset);
        }

        public void ClosePanel()
        {
            if (_panelLayer == null) return;
            bool had = _panelLayer.childCount > 0;
            _panelLayer.Clear();
            _panelBuild = null;
            _panelScroll = null;
            if (had) _app.OnPanelClosed();
        }

        /// <summary>Zorunlu tam ekran kart (hikâye, rapor, oyun sonu). Kapatılınca onClose çağrılır.</summary>
        public void OpenBlocking(VisualElement card, bool dim = true)
        {
            ClosePanel();
            Blocking = true;
            var back = Div("layer" + (dim ? " backdrop" : ""));
            back.Add(card);
            _panelLayer.Add(back);
        }

        public void CloseBlocking()
        {
            Blocking = false;
            _panelLayer.Clear();
            _panelBuild = null;
        }

        // ------------------------------------------------------------------ Bildirim ve perde
        public void Toast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _toast.text = text;
            _toast.AddToClassList("show");
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.RemoveFromClassList("show")).StartingIn(2600);
        }

        public void Toast(ActionResult r)
        {
            if (string.IsNullOrEmpty(r.Key)) return;
            Toast(Loc.T(r.Key, r.Args ?? new string[0]));
        }

        /// <summary>Ekranı karartır, ortadayken mid çağrılır, sonra açılır.</summary>
        public void FadeThrough(string text, Action mid, Action after = null)
        {
            _fade.pickingMode = PickingMode.Position;
            _fadeText.text = text ?? "";
            _fade.AddToClassList("on");
            _fade.schedule.Execute(() =>
            {
                try { mid?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
                _fade.schedule.Execute(() =>
                {
                    _fade.RemoveFromClassList("on");
                    _fade.pickingMode = PickingMode.Ignore;
                    after?.Invoke();
                }).StartingIn(700);
            }).StartingIn(650);
        }
    }
}
