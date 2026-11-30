// Öğretici koç: ekranın üst ortasında büyük "ŞİMDİ: ahıra dokun" yazısı, parlayan görev düğmesi,
// görev bitince kutlama (konfeti + büyük yazı) ve kazanılan paranın uçuşan "+500 TL" efekti.
using DededenKalma.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace DededenKalma
{
    public sealed partial class GameUI
    {
        VisualElement _fx;
        Label _coach;
        bool _sheetHasTarget;
        bool _pulse;

        /// <summary>İlk görevlerde (ya da yardım açıkken) koç her zaman görünür.</summary>
        bool CoachActive => S != null && !S.gameOver && (Guide.Enabled || S.questIndex < 14);

        void BuildCoach()
        {
            _coach = new Label { pickingMode = PickingMode.Ignore };
            _coach.AddToClassList("coach");
            _coach.style.display = DisplayStyle.None;
            _hud.Add(_coach);
            _fx = Layer("fx");
            _root.schedule.Execute(() =>
            {
                _pulse = !_pulse;
                _coach.EnableInClassList("pulse", _pulse);
                _root.Query(className: "quest-target").ForEach(e => e.EnableInClassList("pulse", _pulse));
            }).Every(550);
        }

        public void UpdateCoach()
        {
            if (_coach == null || Sim == null) return;
            var q = Quests.Current(S);
            string text = null;
            if (CoachActive && q != null && !Blocking)
            {
                var target = Quests.TargetOf(Sim, q);
                if (SheetOpen && _sheetHasTarget) text = T("ui.coach.press");
                else if (PanelOpen) text = null;
                else if (target.HasValue) text = T("ui.coach.tap", T("ui.coach.where." + target.Value));
                else if (q.Menu != null) text = T("ui.coach.go");
            }
            _coach.text = text ?? "";
            _coach.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Görev bitti: ekranın ortasında büyük yazı + konfeti.</summary>
        public void Celebrate(string title, int money)
        {
            if (_fx == null) return;
            var box = Div("celebrate");
            box.pickingMode = PickingMode.Ignore;
            box.Add(L(T("ui.quest.complete"), "celebrate-kicker"));
            box.Add(L(title, "celebrate-title"));
            if (money > 0) box.Add(L("+" + Money(money), "celebrate-money"));
            foreach (var c in box.Children()) c.pickingMode = PickingMode.Ignore;
            _fx.Add(box);
            box.schedule.Execute(() => box.AddToClassList("show")).StartingIn(20);
            box.schedule.Execute(() => box.RemoveFromClassList("show")).StartingIn(2000);
            box.schedule.Execute(() => box.RemoveFromHierarchy()).StartingIn(2500);
            Confetti(36);
        }

        void Confetti(int n)
        {
            var colors = new[] { new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.7f, 0.35f), new Color(0.25f, 0.5f, 0.9f), new Color(0.95f, 0.4f, 0.3f), Color.white };
            float w = _root.layout.width > 0 ? _root.layout.width : 1920f, h = _root.layout.height > 0 ? _root.layout.height : 1080f;
            for (int i = 0; i < n; i++)
            {
                var p = new VisualElement { pickingMode = PickingMode.Ignore };
                p.AddToClassList("confetti");
                p.style.backgroundColor = colors[i % colors.Length];
                float x = w * 0.5f, y = h * 0.42f;
                float vx = Random.Range(-700f, 700f), vy = Random.Range(-900f, -350f), rot = Random.Range(0f, 360f), vr = Random.Range(-500f, 500f);
                p.style.left = x; p.style.top = y;
                _fx.Add(p);
                float t = 0f;
                IVisualElementScheduledItem job = null;
                job = p.schedule.Execute(() =>
                {
                    const float dt = 0.016f;
                    t += dt; vy += 1600f * dt; x += vx * dt; y += vy * dt; rot += vr * dt; vx *= 0.99f;
                    p.style.left = x; p.style.top = y;
                    p.style.rotate = new Rotate(rot);
                    p.style.opacity = Mathf.Clamp01(1.6f - t);
                    if (t > 1.6f) { job.Pause(); p.RemoveFromHierarchy(); }
                }).Every(16);
            }
        }

        /// <summary>Kazanılan para: para göstergesinden yukarı süzülen yeşil yazı.</summary>
        public void FloatMoney(float amount)
        {
            if (_fx == null || Mathf.Abs(amount) < 1f) return;
            var l = L((amount > 0 ? "+" : "") + Money(amount), "float-money" + (amount < 0 ? " neg" : ""));
            l.pickingMode = PickingMode.Ignore;
            var anchor = _money != null ? _money.worldBound : new Rect(200, 60, 100, 30);
            l.style.left = anchor.xMin; l.style.top = anchor.yMax + 4;
            _fx.Add(l);
            l.schedule.Execute(() => l.AddToClassList("go")).StartingIn(20);
            l.schedule.Execute(() => l.RemoveFromHierarchy()).StartingIn(1600);
        }
    }
}
