// Sade etkileşim: bir şeye dokununca karakter yanına yürür, ekranın altında küçük bir kart açılır.
// Kartta ne olduğu (tek cümle) ve büyük simgeli iş düğmeleri vardır. Dünyaya dokununca kart kapanır.
// Sol üstte görev kartı: tek net hedef + "Git" düğmesi + bugünün işleri (dokun → karakter gidip yapar).
using System;
using System.Collections.Generic;
using DededenKalma.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace DededenKalma
{
    public sealed partial class GameUI
    {
        VisualElement _sheetLayer;
        VisualElement _questCard;
        Label _questTitle, _questDesc, _questReward, _questProgressText;
        VisualElement _questFill, _questBar, _chores, _orders;
        Label _ordersKicker;
        Button _questGo;

        struct SheetAction
        {
            public string Icon, Label, Sub, Reason, Id;
            public bool Enabled, Primary;
            public Action OnClick;
        }

        static SheetAction Act(string icon, string label, string sub, Action onClick, string blocker = null, bool primary = false, string id = null) =>
            new SheetAction { Icon = icon, Label = label, Sub = sub, OnClick = onClick, Enabled = blocker == null, Reason = blocker, Primary = primary, Id = id };

        // ------------------------------------------------------------------ Alt kart
        public bool SheetOpen => _sheetLayer != null && _sheetLayer.childCount > 0;

        public void CloseSheet() { if (_sheetLayer != null && _sheetLayer.childCount > 0) { _sheetLayer.Clear(); _sheetHasTarget = false; UpdateCoach(); } }

        void OpenSheet(string icon, string title, string desc, List<SheetAction> actions)
        {
            CloseSheet();
            ClosePanel();
            var card = Div("sheet-card");
            var head = Div("sheet-card-head");
            if (!string.IsNullOrEmpty(icon))
            {
                var tex = Art.Load(icon);
                if (tex != null) { var ic = Div("sheet-card-icon"); ic.style.backgroundImage = new StyleBackground(tex); head.Add(ic); }
            }
            head.Add(Div("sheet-card-titles", L(title, "sheet-card-title"), L(desc, "sheet-card-desc")));
            head.Add(B("×", CloseSheet, "close-btn"));
            card.Add(head);
            _sheetHasTarget = false;
            if (actions.Count > 0)
            {
                // Görevi ilerleten düğme parlar (önce tam eşleşen, yoksa aynı türden yapılabilir olan)
                string want = CoachActive ? Quests.ActOf(Sim, Quests.Current(S)) : null;
                int hi = -1;
                if (want != null)
                {
                    for (int i = 0; i < actions.Count && hi < 0; i++) if (actions[i].Id == want && actions[i].Enabled) hi = i;
                    for (int i = 0; i < actions.Count && hi < 0; i++) if (actions[i].Id != null && actions[i].Id.StartsWith(want) && actions[i].Enabled) hi = i;
                    for (int i = 0; i < actions.Count && hi < 0; i++) if (actions[i].Id == want) hi = i;
                }
                _sheetHasTarget = hi >= 0;
                var row = Div("sheet-actions");
                for (int i = 0; i < actions.Count; i++)
                {
                    var a = actions[i];
                    var act = a;
                    var b = B("", () => { CloseSheet(); act.OnClick?.Invoke(); }, "big-action" + (a.Primary ? " primary" : "") + (i == hi ? " quest-target" : ""), a.Enabled);
                    var tex = Art.Load("UI/" + a.Icon);
                    if (tex != null) { var ic = Div("big-action-icon"); ic.pickingMode = PickingMode.Ignore; ic.style.backgroundImage = new StyleBackground(tex); b.Add(ic); }
                    var lb = L(a.Label, "big-action-label"); lb.pickingMode = PickingMode.Ignore; b.Add(lb);
                    var sub = L(a.Enabled ? (a.Sub ?? "") : T(a.Reason), "big-action-sub" + (a.Enabled ? "" : " blocked"));
                    sub.pickingMode = PickingMode.Ignore;
                    b.Add(sub);
                    if (i == hi) { var badge = L(T("ui.quest.badge"), "quest-badge"); badge.pickingMode = PickingMode.Ignore; b.Add(badge); }
                    row.Add(b);
                }
                card.Add(row);
            }
            _sheetLayer.Add(card);
            UpdateCoach();
        }

        string Energy(int e) => T("ui.energy.cost", Loc.N(e));

        SheetAction TaskAction(FarmTask t, string icon, string labelKey)
        {
            var block = Sim.TaskBlocker(t);
            string sub = Energy(Sim.TaskCost(t));
            if (t == FarmTask.DayJob) sub = "+" + Money(Defs.DayJobPay) + " · " + sub;
            return Act(icon, T(labelKey), sub, () => _app.RunTask(t), block, block == null, "task:" + t);
        }

        // ------------------------------------------------------------------ Yerler
        public void ShowSpot(Spot spot)
        {
            var a = new List<SheetAction>();
            switch (spot)
            {
                case Spot.House:
                    a.Add(Act("ikon_bed", T("ui.act.sleep"), T("ui.act.sleep.sub"), () => _app.Sleep(), S.gameOver ? "err.gameover" : null, true, "sleep"));
                    a.Add(Act("ikon_family", T("ui.act.family"), "", () => ShowFamily(0)));
                    a.Add(Act("ikon_log", T("ui.act.log"), "", () => ShowLog()));
                    OpenSheet("Buildings/bina_ev", T("ui.spot.house"), T("info.house.desc"), a);
                    break;
                case Spot.Barn:
                    a.Add(TaskAction(FarmTask.Feed, "ikon_feed", "ui.act.feed"));
                    if (Sim.MilkingCount() > 0) a.Add(TaskAction(FarmTask.Milk, "ikon_milk", "ui.act.milk"));
                    a.Add(TaskAction(FarmTask.CleanBarn, "ikon_pitchfork", "ui.act.clean"));
                    if (Sim.HasRuminants()) a.Add(TaskAction(FarmTask.Graze, "ikon_hay", "ui.act.graze"));
                    a.Add(Act("ikon_animals", T("ui.act.animals"), T("ui.count", Loc.N(S.animals.Count)), () => ShowAnimals()));
                    OpenSheet(BarnIcon(), T(Defs.Barn[S.barnLevel].Key),
                        T(S.animals.Count == 0 ? "info.barn.empty" : "info.barn.desc", Loc.N(Sim.Used(Place.Barn)), Loc.N(Sim.Capacity(Place.Barn)), Loc.N(Mathf.Round(S.hygBarn))), a);
                    break;
                case Spot.Coop:
                    a.Add(TaskAction(FarmTask.Feed, "ikon_feed", "ui.act.feed"));
                    a.Add(TaskAction(FarmTask.CleanCoop, "ikon_pitchfork", "ui.act.clean"));
                    a.Add(Act("ikon_egg", T("ui.act.sellEggs"), Money(Sim.EggsShopValue), () => _app.Act(() => Sim.SellEggsShop()), S.eggs + S.gooseEggs >= 1 ? null : "err.noeggs", false, "eggs"));
                    OpenSheet("Buildings/" + Art.CoopArt[S.coopLevel], T(Defs.Coop[S.coopLevel].Key),
                        T("info.coop.desc", Loc.N(Sim.Count(Species.Chicken) + Sim.Count(Species.Goose)), Loc.N(Mathf.Floor(S.eggs)), Loc.N(Mathf.Round(S.hygCoop))), a);
                    break;
                case Spot.Shed:
                {
                    int room = Mathf.FloorToInt(Sim.FeedCapacity - S.feed);
                    foreach (int kg in new[] { 50, 250 })
                    {
                        int order = kg;
                        float cost = Sim.FeedOrderCost(order);
                        a.Add(Act("ikon_feed", Loc.N(Mathf.Min(kg, room)) + " kg", Money(cost), () => _app.Act(() => Sim.BuyFeed(order)),
                            room <= 0 ? "err.storefull" : S.money < cost ? "err.money" : null, false, "feed" + kg));
                    }
                    float fill = Sim.FeedOrderCost(room);
                    a.Add(Act("ikon_hay", T("ui.act.fillStore"), Loc.N(room) + " kg · " + Money(fill), () => _app.Act(() => Sim.BuyFeed(room)),
                        room <= 0 ? "err.storefull" : S.money < fill ? "err.money" : null, true, "feed"));
                    OpenSheet("Buildings/bina_depo", T("ui.spot.shed"),
                        T("info.shed.desc", Loc.N(Mathf.Floor(S.feed)), Loc.N(Sim.FeedCapacity), S.animals.Count > 0 ? Loc.N(Mathf.Floor(Sim.FeedDaysLeft())) : "-", Loc.Number(Sim.FeedPrice, 2)), a);
                    break;
                }
                case Spot.Road:
                {
                    var mb = Sim.MarketBlocker();
                    a.Add(Act("ikon_market", T("ui.act.market"), Sim.MarketDay ? Energy(Sim.MarketEnergy) : T("ui.road.nomarket", Loc.N(Calendar.NextMarketIn(Sim.Today.Weekday))),
                        () => _app.GoMarket(), mb, mb == null, "market"));
                    a.Add(TaskAction(FarmTask.DayJob, "ikon_money", "ui.act.dayjob"));
                    a.Add(Act("ikon_egg", T("ui.act.sellEggs"), Money(Sim.EggsShopValue), () => _app.Act(() => Sim.SellEggsShop()), S.eggs + S.gooseEggs >= 1 ? null : "err.noeggs", false, "eggs"));
                    OpenSheet("Props/tabela", T("ui.spot.road"), T("info.road.desc"), a);
                    break;
                }
                case Spot.Pasture:
                    a.Add(TaskAction(FarmTask.Graze, "ikon_hay", "ui.act.graze"));
                    OpenSheet("UI/ikon_hay", T("ui.spot.pasture"), T(Sim.GrazingOpen ? "info.pasture.open" : "info.pasture.closed"), a);
                    break;
                case Spot.DogHouse:
                {
                    var stray = Defs.Breed("dog.sokak");
                    a.Add(Act("ikon_animals", T("ui.dogs.adopt"), T("ui.free"), () => _app.Act(() => Sim.BuyAnimal(stray.Id, false)), Sim.BuyBlocker(stray, false), true, "dog"));
                    if (Sim.Count(Species.Dog) > 0) a.Add(Act("ikon_animals", T("ui.act.animals"), T("ui.dogs.count", Loc.N(Sim.Count(Species.Dog))), () => ShowAnimals()));
                    OpenSheet("Buildings/bina_kulube", T("ui.spot.doghouse"), T("ui.dogs.desc"), a);
                    break;
                }
                case Spot.Field:
                    OpenSheet("Props/ekin", T("item.tractor"), T("ui.field.desc"), a);
                    break;
            }
        }

        string BarnIcon() => "Buildings/" + Art.BarnArt[S.barnLevel];

        // ------------------------------------------------------------------ Bilgi kartları (her şeye dokunulabilir)
        public void ShowInfo(string key)
        {
            var a = new List<SheetAction>();
            if (key.StartsWith("family."))
            {
                ShowFamilyMember(key.Substring(7));
                return;
            }
            string icon = null;
            switch (key)
            {
                case "trough": icon = "Props/yalak"; a.Add(TaskAction(FarmTask.Feed, "ikon_feed", "ui.act.feed")); break;
                case "hay": icon = "Props/saman"; a.Add(TaskAction(FarmTask.Feed, "ikon_feed", "ui.act.feed")); a.Add(Act("ikon_feed", T("ui.act.buyFeed"), "", () => _app.GoTo(Spot.Shed))); break;
                case "cans": icon = "Props/bidon"; if (Sim.MilkingCount() > 0) a.Add(TaskAction(FarmTask.Milk, "ikon_milk", "ui.act.milk")); break;
                case "manure": icon = "Props/gubre"; a.Add(TaskAction(FarmTask.CleanBarn, "ikon_pitchfork", "ui.act.clean")); break;
                case "well": icon = "Props/kuyu"; break;
                case "wood": icon = "Props/odun"; break;
                case "fence": icon = "Props/cit"; break;
                case "poplar": icon = "Props/kavak"; break;
                case "walnut": icon = "Props/ceviz"; break;
                case "bush": icon = "Props/cali"; break;
                case "tractor": case "pickup": case "moto": case "silo":
                    icon = key == "tractor" ? "Props/traktor" : key == "pickup" ? "Props/pikap" : key == "moto" ? "Props/motor" : "Buildings/bina_silo";
                    a.Add(Act("ikon_build", T("ui.menu.build"), "", () => ShowBuild()));
                    break;
            }
            OpenSheet(icon, T("info." + key + ".title"), T("info." + key + ".desc"), a);
        }

        void ShowFamilyMember(string id)
        {
            var a = new List<SheetAction>();
            string desc;
            if (id == "zeynep")
            {
                var wt = (WifeTask)S.wifeTask;
                desc = T("info.family.zeynep.desc", T(wt == WifeTask.Home ? "ui.wife.home" : wt == WifeTask.Help ? "ui.wife.help" : "ui.wife.work"));
                foreach (var opt in new[] { WifeTask.Home, WifeTask.Help, WifeTask.Work })
                {
                    var o = opt;
                    string k = opt == WifeTask.Home ? "ui.wife.home" : opt == WifeTask.Help ? "ui.wife.help" : "ui.wife.work";
                    string sub = T(opt == WifeTask.Home ? "info.wife.home.sub" : opt == WifeTask.Help ? "info.wife.help.sub" : "info.wife.work.sub");
                    a.Add(Act(opt == WifeTask.Home ? "ikon_morale" : opt == WifeTask.Help ? "ikon_energy" : "ikon_money", T(k), sub,
                        () => _app.Act(() => { Sim.SetWifeTask(o); return ActionResult.Success("ui.wife.tomorrow"); }), null, wt == opt));
                }
            }
            else
            {
                bool weekend = Calendar.IsWeekend(Sim.Today.Weekday);
                desc = T(id == "elif" ? "info.family.elif.desc" : "info.family.ali.desc") + " " + T(weekend ? (S.kidsHelp ? "ui.kids.today.help" : "ui.kids.today.play") : "info.family.kids.school");
                a.Add(Act("ikon_energy", T("ui.kids.help"), T("info.kids.help.sub"), () => _app.Act(() => { Sim.SetKidsHelp(true); return ActionResult.Success(null); }), null, S.kidsHelp));
                a.Add(Act("ikon_morale", T("ui.kids.play"), T("info.kids.play.sub"), () => _app.Act(() => { Sim.SetKidsHelp(false); return ActionResult.Success(null); }), null, !S.kidsHelp));
            }
            OpenSheet("Characters/" + id + "_on", T("info.family." + id + ".title"), desc, a);
        }

        // ------------------------------------------------------------------ Görev kartı + bugünün işleri
        void BuildQuestCard()
        {
            _questCard = Div("quest-card");
            _questCard.Add(L(T("ui.quest.kicker").ToUpperInvariant(), "quest-kicker"));
            _questTitle = L("", "quest-title");
            _questDesc = L("", "quest-desc");
            _questCard.Add(_questTitle);
            _questCard.Add(_questDesc);
            _questBar = Div("meter quest-meter");
            _questFill = Div("meter-fill good");
            _questBar.Add(_questFill);
            _questCard.Add(_questBar);
            _questProgressText = L("", "quest-progress");
            _questCard.Add(_questProgressText);
            var row = Div("quest-row");
            _questReward = L("", "quest-reward");
            _questGo = B(T("ui.quest.go"), () => _app.DoQuest(), "btn primary quest-go");
            row.Add(_questReward);
            row.Add(_questGo);
            _questCard.Add(row);
            _questCard.Add(L(T("ui.today").ToUpperInvariant(), "quest-kicker today-kicker"));
            _chores = Div("chores");
            _questCard.Add(_chores);
            _ordersKicker = L(T("ui.orders").ToUpperInvariant(), "quest-kicker today-kicker");
            _questCard.Add(_ordersKicker);
            _orders = Div("chores");
            _questCard.Add(_orders);
            _hud.Add(_questCard);
        }

        void RefreshQuest()
        {
            if (_questCard == null) return;
            var q = Quests.Current(S);
            if (q == null)
            {
                _questTitle.text = T("ui.quest.alldone");
                _questDesc.text = T("ui.quest.alldone.desc");
                _questBar.style.display = DisplayStyle.None;
                _questProgressText.style.display = DisplayStyle.None;
                _questReward.text = "";
                _questGo.style.display = DisplayStyle.None;
            }
            else
            {
                _questTitle.text = T("quest." + q.Id);
                _questDesc.text = T("quest." + q.Id + ".desc");
                bool hasProg = q.Progress != null && q.Max != null;
                _questBar.style.display = hasProg ? DisplayStyle.Flex : DisplayStyle.None;
                _questProgressText.style.display = hasProg ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasProg)
                {
                    float p = q.Progress(Sim), m = Mathf.Max(1f, q.Max(Sim));
                    _questFill.style.width = new Length(Mathf.Clamp01(p / m) * 100f, LengthUnit.Percent);
                    _questProgressText.text = Loc.N(Mathf.Floor(p)) + " / " + Loc.N(m);
                }
                _questReward.text = q.RewardMoney > 0 ? T("ui.quest.reward", Money(q.RewardMoney)) : q.RewardMorale > 0 ? T("ui.quest.reward.morale", Loc.N(q.RewardMorale)) : "";
                _questGo.style.display = DisplayStyle.Flex;
                _questGo.text = T(Quests.TargetOf(Sim, q).HasValue ? "ui.quest.go" : "ui.quest.open");
            }

            // Bugünün işleri: yalnızca bugün anlamlı olanlar
            _chores.Clear();
            void Chore(FarmTask t, string icon, string key)
            {
                if (!Sim.TaskVisible(t)) return;
                bool done = Sim.TaskDone(t);
                var block = Sim.TaskBlocker(t);
                if (!done && block != null && block != "err.energy") return; // bugün yapılamayan işleri listeleme
                var b = B("", () => _app.RunTask(t), "chore" + (done ? " done" : ""), !done && block == null);
                var ic = Div("chore-icon"); ic.pickingMode = PickingMode.Ignore;
                var tex = Art.Load("UI/" + icon); if (tex != null) ic.style.backgroundImage = new StyleBackground(tex);
                b.Add(ic);
                var lb = L(T(key), "chore-label"); lb.pickingMode = PickingMode.Ignore; b.Add(lb);
                var st = L(done ? T("ui.chore.done") : T("ui.energy.cost", Loc.N(Sim.TaskCost(t))), "chore-state" + (done ? " ok" : ""));
                st.pickingMode = PickingMode.Ignore; b.Add(st);
                _chores.Add(b);
            }
            Chore(FarmTask.Feed, "ikon_feed", "ui.act.feed");
            Chore(FarmTask.Milk, "ikon_milk", "ui.act.milk");
            Chore(FarmTask.Graze, "ikon_hay", "ui.act.graze");
            if (S.hygBarn < 70 || S.today.cleanBarn) Chore(FarmTask.CleanBarn, "ikon_pitchfork", "ui.act.cleanBarn");
            if ((Sim.Count(Species.Chicken) + Sim.Count(Species.Goose) > 0) && (S.hygCoop < 70 || S.today.cleanCoop)) Chore(FarmTask.CleanCoop, "ikon_pitchfork", "ui.act.cleanCoop");
            Chore(FarmTask.DayJob, "ikon_money", "ui.act.dayjob");
            if (_chores.childCount == 0) _chores.Add(L(T("ui.chores.none"), "muted"));

            // Komşu siparişleri: dokun → karakter gidip yapar; yapılınca para hemen gelir
            _orders.Clear();
            var td = S.today;
            _ordersKicker.style.display = td.orders != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (td.orders != null)
            {
                for (int k = 0; k < td.orders.Length; k++)
                {
                    var o = Orders.Def(td.orders[k]);
                    if (o == null) continue;
                    bool paid = td.ordersPaid[k];
                    var od = o;
                    var b = B("", () => _app.GoTo(od.Target), "chore order" + (paid ? " done" : ""), !paid);
                    var ic = Div("chore-icon"); ic.pickingMode = PickingMode.Ignore;
                    var tex = Art.Load("UI/ikon_money"); if (tex != null) ic.style.backgroundImage = new StyleBackground(tex);
                    b.Add(ic);
                    var lb = L(T(Orders.Giver(S, k)) + ": " + T("order." + o.Id), "chore-label"); lb.pickingMode = PickingMode.Ignore; b.Add(lb);
                    var st = L(paid ? T("ui.chore.done") : "+" + Money(Orders.Reward(Sim, k)), "chore-state ok"); st.pickingMode = PickingMode.Ignore; b.Add(st);
                    _orders.Add(b);
                }
            }
            UpdateCoach();
        }
    }
}
