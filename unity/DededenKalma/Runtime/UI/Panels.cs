// Panel içerikleri: bina menüleri, hayvanlar, pazar, yapılar, aile/banka/hedefler, defter, ayarlar,
// gün sonu raporu (mandıra fişi), hikâye ve oyun sonu ekranları.
using System;
using System.Collections.Generic;
using System.Linq;
using DededenKalma.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace DededenKalma
{
    public sealed partial class GameUI
    {
        // ================================================================== Bina menüleri
        public void ShowSpot(Spot spot)
        {
            switch (spot)
            {
                case Spot.Barn:
                    OpenPanel(T(Defs.Barn[S.barnLevel].Key), () => T("ui.capacity", Loc.N(Sim.Used(Place.Barn)), Loc.N(Sim.Capacity(Place.Barn)), Loc.N(Mathf.Round(S.hygBarn))), c =>
                    {
                        c.Add(TaskRow(FarmTask.Feed));
                        c.Add(TaskRow(FarmTask.Milk));
                        c.Add(TaskRow(FarmTask.CleanBarn));
                        c.Add(TaskRow(FarmTask.Graze));
                        c.Add(Div("actions", B(T("ui.menu.animals"), () => ShowAnimals()), B(T("ui.menu.build"), () => ShowBuild())));
                    }, true);
                    break;
                case Spot.Coop:
                    OpenPanel(T(Defs.Coop[S.coopLevel].Key), () => T("ui.capacity", Loc.N(Sim.Used(Place.Coop)), Loc.N(Sim.Capacity(Place.Coop)), Loc.N(Mathf.Round(S.hygCoop))), c =>
                    {
                        c.Add(TaskRow(FarmTask.Feed));
                        c.Add(TaskRow(FarmTask.CleanCoop));
                        c.Add(L(T("ui.eggs.stock", Loc.N(Mathf.Floor(S.eggs)), Loc.N(Mathf.Floor(S.gooseEggs))), "para"));
                        c.Add(L(T("ui.eggs.hint"), "muted"));
                        c.Add(Div("actions", B(T("ui.menu.animals"), () => ShowAnimals()), B(T("ui.market.eggs"), () => ShowMarket(1))));
                    }, true);
                    break;
                case Spot.House:
                    OpenPanel(T("ui.spot.house"), () => T("ui.spot.house.sub"), c =>
                    {
                        var row = Div("row");
                        var body = Div("row-body", L(T("ui.sleep.title"), "row-title"), L(T("ui.sleep.desc"), "row-desc"));
                        row.Add(body);
                        row.Add(B(T("ui.sleep"), () => { ClosePanel(); _app.Sleep(); }, "btn primary", !S.gameOver));
                        c.Add(row);
                        c.Add(Div("actions", B(T("ui.menu.family"), () => ShowFamily(0)), B(T("ui.menu.log"), () => ShowLog()), B(T("ui.menu.settings"), () => ShowSettings())));
                    }, true);
                    break;
                case Spot.Shed:
                    OpenPanel(T("ui.spot.shed"), () => T("ui.feed.store", Loc.N(Mathf.Floor(S.feed)), Loc.N(Sim.FeedCapacity)), c => FeedSection(c), true);
                    break;
                case Spot.Road:
                    OpenPanel(T("ui.spot.road"), () => T(Sim.MarketDay ? "ui.road.marketday" : "ui.road.nomarket", Loc.N(Calendar.NextMarketIn(Sim.Today.Weekday))), c =>
                    {
                        var mrow = Div("row");
                        mrow.Add(Div("row-body", L(T("ui.market.go"), "row-title"), L(T("ui.market.go.desc", Loc.N(Sim.MarketEnergy)), "row-desc")));
                        var mb = Sim.MarketBlocker();
                        mrow.Add(L(T("ui.energy.cost", Loc.N(Sim.MarketEnergy)), "cost"));
                        mrow.Add(B(S.today.market ? T("task.done") : T("ui.go"), () => { ClosePanel(); _app.GoMarket(); }, "btn primary", mb == null));
                        c.Add(mrow);
                        if (mb != null && mb != "task.done") c.Add(L(T(mb), "muted"));
                        c.Add(TaskRow(FarmTask.DayJob));
                        var erow = Div("row");
                        erow.Add(Div("row-body", L(T("ui.shop.title"), "row-title"), L(T("ui.shop.desc", Loc.N(Mathf.Floor(S.eggs)), Loc.Number(S.prices.eggShop, 2)), "row-desc")));
                        erow.Add(B(T("ui.sell") + " · " + Money(Sim.EggsShopValue), () => _app.Act(() => Sim.SellEggsShop()), "btn", S.eggs + S.gooseEggs >= 1 && !S.gameOver));
                        c.Add(erow);
                    }, true);
                    break;
                case Spot.Pasture:
                    OpenPanel(T("ui.spot.pasture"), () => T(Sim.GrazingOpen ? "ui.pasture.open" : "ui.pasture.closed"), c => c.Add(TaskRow(FarmTask.Graze)), true);
                    break;
                case Spot.DogHouse:
                    OpenPanel(T("ui.spot.doghouse"), () => T("ui.dogs.count", Loc.N(Sim.Count(Species.Dog))), c =>
                    {
                        c.Add(L(T("ui.dogs.desc"), "para"));
                        foreach (var a in S.animals.Where(x => x.Sp == Species.Dog)) c.Add(AnimalTile(a, true));
                        var stray = Defs.Breed("dog.sokak");
                        c.Add(Div("actions", B(T("ui.dogs.adopt"), () => _app.Act(() => Sim.BuyAnimal(stray.Id, false)), "btn primary", Sim.BuyBlocker(stray, false) == null),
                                             B(T("ui.menu.market"), () => ShowMarket(2))));
                    }, true);
                    break;
                case Spot.Field:
                    OpenPanel(T("item.tractor"), () => "", c => c.Add(L(T("ui.field.desc"), "para")), true);
                    break;
            }
        }

        VisualElement TaskRow(FarmTask t)
        {
            string key = t == FarmTask.Feed ? "task.feed" : t == FarmTask.Graze ? "task.graze" : t == FarmTask.Milk ? "task.milk" : t == FarmTask.CleanBarn ? "task.cleanbarn" : t == FarmTask.CleanCoop ? "task.cleancoop" : "task.dayjob";
            string desc;
            switch (t)
            {
                case FarmTask.Feed: desc = T("ui.task.feed.desc", Loc.N(Mathf.Round(Sim.FeedNeedToday())), Loc.N(Mathf.Floor(S.feed))); break;
                case FarmTask.Graze: desc = T(Sim.GrazingOpen ? "ui.task.graze.desc" : "err.grazeclosed"); break;
                case FarmTask.Milk:
                {
                    float l = 0; foreach (var a in S.animals) l += Simulation.ExpectedMilk(a);
                    desc = T("ui.task.milk.desc", Loc.N(Sim.MilkingCount()), Loc.N(Mathf.Round(l)));
                    break;
                }
                case FarmTask.CleanBarn: desc = T("ui.task.cleanbarn.desc", Loc.N(Mathf.Round(S.hygBarn))); break;
                case FarmTask.CleanCoop: desc = T("ui.task.cleancoop.desc", Loc.N(Mathf.Round(S.hygCoop))); break;
                default: desc = T(S.today.jobAvailable ? "ui.task.dayjob.desc" : "err.nojob", Loc.M(Defs.DayJobPay)); break;
            }
            bool done = Sim.TaskDone(t);
            var block = Sim.TaskBlocker(t);
            var row = Div("row" + (done ? " done" : ""));
            var body = Div("row-body", L(T(key), "row-title"), L(desc, "row-desc"));
            if (block != null && !done && block != "err.energy") body.Add(L(T(block), "row-desc"));
            row.Add(body);
            row.Add(L(T("ui.energy.cost", Loc.N(Sim.TaskCost(t))), "cost"));
            row.Add(B(done ? T("task.done") : T("ui.do"), () => { ClosePanel(); _app.RunTask(t); }, done ? "btn" : "btn primary", block == null));
            return row;
        }

        // ================================================================== Hayvanlar
        public void ShowAnimals()
        {
            OpenPanel(T("ui.menu.animals"), () => T("ui.herd.sub", Loc.N(S.animals.Count), Loc.M(Sim.HerdValue())), c =>
            {
                if (S.animals.Count == 0)
                {
                    c.Add(L(T("ui.herd.empty"), "para"));
                    c.Add(Div("actions", B(T("ui.menu.market"), () => ShowMarket(2), "btn primary")));
                    return;
                }
                var ids = S.animals.Select(a => a.id).ToList();
                int vet = Sim.VetCost(ids), vac = Sim.VaccineCost(ids);
                var bar = Div("actions");
                if (vet > 0) bar.Add(B(T("ui.vet.all", Loc.M(vet)), () => _app.Act(() => Sim.Vet(ids)), "btn primary", S.money >= vet));
                if (vac > 0) bar.Add(B(T("ui.vacc.all", Loc.M(vac)), () => _app.Act(() => Sim.Vaccinate(ids)), "btn", S.money >= vac));
                c.Add(bar);
                c.Add(L(T(S.today.market ? "ui.sell.market" : "ui.sell.dealer"), "muted"));

                foreach (Species sp in new[] { Species.Cow, Species.Sheep, Species.Dog })
                {
                    var list = S.animals.Where(a => a.Sp == sp).OrderBy(a => a.id).ToList();
                    if (list.Count == 0) continue;
                    var sec = Div("section");
                    sec.Add(L(T("sp." + Defs.Sp(sp).Key + ".plural") + " (" + list.Count + ")", "section-title"));
                    var grid = Div("grid");
                    foreach (var a in list) grid.Add(AnimalTile(a, false));
                    sec.Add(grid);
                    c.Add(sec);
                }
                var groups = S.animals.Where(Simulation.IsPoultry).GroupBy(a => a.breed).ToList();
                if (groups.Count > 0)
                {
                    var sec = Div("section");
                    sec.Add(L(T("ui.poultry"), "section-title"));
                    var grid = Div("grid");
                    foreach (var g in groups) grid.Add(PoultryTile(g.Key, g.ToList()));
                    sec.Add(grid);
                    c.Add(sec);
                }
            });
        }

        public void ShowAnimal(int id)
        {
            var a = Sim.Find(id);
            if (a == null) return;
            if (Simulation.IsPoultry(a))
            {
                var group = S.animals.Where(x => x.breed == a.breed).ToList();
                OpenPanel(T(Defs.Breed(a.breed).NameKey), () => T("ui.count", Loc.N(S.animals.Count(x => x.breed == a.breed))), c =>
                {
                    var g = S.animals.Where(x => x.breed == a.breed).ToList();
                    if (g.Count == 0) { ClosePanel(); return; }
                    c.Add(PoultryTile(a.breed, g, true));
                }, true);
                return;
            }
            OpenPanel(a.name, () => T(Defs.Breed(a.breed).NameKey), c =>
            {
                var cur = Sim.Find(id);
                if (cur == null) { ClosePanel(); return; }
                c.Add(AnimalTile(cur, true));
                c.Add(L(T(Defs.Breed(cur.breed).NoteKey), "muted"));
            }, true);
        }

        static string AgeText(AnimalState a)
        {
            if (a.age < 60) return Loc.T("ui.age.days", Loc.N(a.age));
            if (a.age < 730) return Loc.T("ui.age.months", Loc.N(a.age / 30));
            return Loc.T("ui.age.years", Loc.N(a.age / 365));
        }

        VisualElement AnimalTile(AnimalState a, bool wide)
        {
            var b = Defs.Breed(a.breed);
            var sp = Defs.Sp(a.Sp);
            var tile = Div("tile" + (wide ? " wide" : ""));
            if (wide) tile.style.width = new Length(100, LengthUnit.Percent);
            var head = Div("tile-head", L(a.name, "tile-title"));
            if (!string.IsNullOrEmpty(a.tag)) head.Add(L(a.tag, "tag"));
            tile.Add(head);
            tile.Add(L(T(b.NameKey) + " · " + T(a.female ? "ui.female" : "ui.male") + " · " + AgeText(a), "muted"));
            tile.Add(KV(T("ui.health"), "%" + Mathf.RoundToInt(a.health)));
            tile.Add(Meter(a.health, 100, Level(a.health)));
            if (Simulation.IsMilking(a)) tile.Add(KV(T("ui.milk"), T("ui.milk.perday", Loc.N(Simulation.ExpectedMilk(a)))));
            tile.Add(KV(T("ui.value"), Money(Sim.Value(a))));

            var pills = Div("pills");
            void P(string text, string cls) => pills.Add(L(text, "pill " + cls));
            if (a.IsSick) P(T("ui.pill.sick", Loc.K(a.sick)), "bad");
            if (a.hunger > 0) P(T("ui.pill.hungry", Loc.N(a.hunger)), "bad");
            if (Simulation.IsRuminant(a))
            {
                if (!Simulation.IsAdult(a)) P(T("ui.pill.young", Loc.N(Mathf.Max(0, sp.AdultAge - a.age))), "acc");
                else if (a.female) P(a.lact >= 0 ? T("ui.pill.milking", Loc.N(a.lact)) : T("ui.pill.dry"), a.lact >= 0 ? "good" : "warn");
                else P(T(a.Sp == Species.Sheep ? "ui.pill.ram" : "ui.pill.bull"), "");
                if (a.preg > 0) P(T("ui.pill.preg", Loc.N(a.preg)), "acc");
            }
            P(a.vacc > 0 ? T("ui.pill.vacc", Loc.N(a.vacc)) : T("ui.pill.novacc"), a.vacc > 0 ? "good" : "warn");
            tile.Add(pills);

            var act = Div("actions");
            int id = a.id;
            if (a.IsSick) act.Add(B(T("ui.vet", Loc.M(sp.VetCost)), () => _app.Act(() => Sim.Vet(new[] { id })), "btn primary", S.money >= sp.VetCost));
            if (a.vacc <= 0) act.Add(B(T("ui.vacc", Loc.M(sp.VaccineCost)), () => _app.Act(() => Sim.Vaccinate(new[] { id })), "btn", S.money >= sp.VaccineCost));
            if (Sim.CanBreed(a))
            {
                bool male = Sim.HasBreedingMale(a.Sp);
                string label = male ? T(a.Sp == Species.Cow ? "ui.breed.bull" : "ui.breed.ram") : T(a.Sp == Species.Cow ? "ui.breed.ai" : "ui.breed.ramhire", Loc.M(sp.BreedCost));
                var blk = Sim.BreedBlocker(a);
                act.Add(B(label, () => _app.Act(() => Sim.Breed(id)), "btn", blk == null));
                if (blk != null && blk != "err.money") tile.Add(L(blk == "err.heatwait" ? T(blk, Loc.N(21 - (S.day - a.tryDay))) : T(blk), "muted"));
            }
            act.Add(B(T("ui.show"), () => { ClosePanel(); _app.FocusAnimal(id); }));
            act.Add(B(T(S.today.market ? "ui.sell.atmarket" : "ui.sell.todealer", Loc.M(Sim.SaleOffer(a))), () => ConfirmSell(a), "btn danger", !S.gameOver));
            tile.Add(act);
            return tile;
        }

        void ConfirmSell(AnimalState a)
        {
            int id = a.id;
            float offer = Sim.SaleOffer(a);
            OpenPanel(T("ui.sell.confirm.title"), () => a.name, c =>
            {
                c.Add(L(T("ui.sell.confirm", a.name, Loc.M(offer)), "para"));
                c.Add(Div("actions",
                    B(T("ui.sell"), () => { ClosePanel(); _app.Act(() => Sim.SellAnimal(id)); }, "btn primary"),
                    B(T("ui.cancel"), ClosePanel)));
            }, true);
        }

        VisualElement PoultryTile(string breed, List<AnimalState> g, bool wide = false)
        {
            var b = Defs.Breed(breed);
            var sp = Defs.Sp(b.Species);
            var tile = Div("tile" + (wide ? " wide" : ""));
            if (wide) tile.style.width = new Length(100, LengthUnit.Percent);
            tile.Add(Div("tile-head", L(T(b.NameKey), "tile-title"), L(T("ui.count", Loc.N(g.Count)), "price")));
            float avg = g.Average(x => x.health);
            tile.Add(KV(T("ui.health.avg"), "%" + Mathf.RoundToInt(avg)));
            tile.Add(Meter(avg, 100, Level(avg)));
            if (b.Species == Species.Chicken && b.Yield > 0) tile.Add(KV(T("ui.eggs.perday"), Loc.N(b.Yield * g.Count)));
            tile.Add(KV(T("ui.value.each"), Money(Sim.SaleOffer(g[0]))));
            var sick = g.Where(x => x.IsSick).Select(x => x.id).ToList();
            var unv = g.Where(x => x.vacc <= 0).Select(x => x.id).ToList();
            var pills = Div("pills");
            if (sick.Count > 0) pills.Add(L(T("ui.pill.nsick", Loc.N(sick.Count)), "pill bad"));
            pills.Add(unv.Count > 0 ? L(T("ui.pill.nunvacc", Loc.N(unv.Count)), "pill warn") : L(T("ui.pill.allvacc"), "pill good"));
            tile.Add(pills);
            var act = Div("actions");
            if (sick.Count > 0) act.Add(B(T("ui.vet", Loc.M(sick.Count * sp.VetCost)), () => _app.Act(() => Sim.Vet(sick)), "btn primary", S.money >= sick.Count * sp.VetCost));
            if (unv.Count > 0) act.Add(B(T("ui.vacc", Loc.M(unv.Count * sp.VaccineCost)), () => _app.Act(() => Sim.Vaccinate(unv)), "btn", S.money >= unv.Count * sp.VaccineCost));
            act.Add(B(T("ui.sell.n", "1"), () => _app.Act(() => Sim.SellPoultry(b.Species, breed, 1)), "btn danger", !S.gameOver));
            if (g.Count >= 5) act.Add(B(T("ui.sell.n", "5"), () => _app.Act(() => Sim.SellPoultry(b.Species, breed, 5)), "btn danger", !S.gameOver));
            tile.Add(act);
            return tile;
        }

        static VisualElement KV(string k, string v) => Div("kv", L(k, "kv-k"), L(v, "kv-v"));

        // ================================================================== Pazar
        int _marketTab;
        public void ShowMarket(int tab)
        {
            _marketTab = tab;
            OpenPanel(T("ui.menu.market"), () => S.today.market ? T("ui.market.here") : T(Sim.MarketDay ? "ui.road.marketday" : "ui.road.nomarket", Loc.N(Calendar.NextMarketIn(Sim.Today.Weekday))), c =>
            {
                var tabs = Div("tabs");
                string[] names = { T("ui.market.feed"), T("ui.market.eggs"), T("ui.market.animals") };
                for (int i = 0; i < names.Length; i++)
                {
                    int k = i;
                    var tb = B(names[i], () => { _marketTab = k; RebuildPanel(); }, "tab" + (_marketTab == i ? " on" : ""));
                    tabs.Add(tb);
                }
                c.Add(tabs);
                if (_marketTab == 0) FeedSection(c);
                else if (_marketTab == 1) EggSection(c);
                else AnimalMarket(c);
            });
        }

        void FeedSection(VisualElement c)
        {
            int room = Mathf.FloorToInt(Sim.FeedCapacity - S.feed);
            c.Add(L(T("ui.feed.desc", Loc.Number(Sim.FeedPrice, 2), Sim.FeedDeliveryFee > 0 ? T("ui.feed.delivery", Loc.M(Sim.FeedDeliveryFee)) : T("ui.feed.pickup")), "para"));
            c.Add(KV(T("ui.feed.stock"), Loc.N(Mathf.Floor(S.feed)) + " / " + Loc.N(Sim.FeedCapacity) + " kg"));
            if (S.animals.Count > 0) c.Add(KV(T("ui.feed.daily"), Loc.N(Mathf.Round(Sim.FeedNeedToday())) + " kg · " + T("ui.feed.days", Loc.N(Mathf.Floor(Sim.FeedDaysLeft())))));
            var act = Div("actions");
            foreach (int kg in new[] { 50, 250, 1000 })
            {
                int n = Mathf.Min(kg, room);
                if (n <= 0) continue;
                int order = kg;
                act.Add(B(Loc.N(n) + " kg · " + Money(Sim.FeedOrderCost(order)), () => _app.Act(() => Sim.BuyFeed(order)), "btn", S.money >= Sim.FeedOrderCost(order) && !S.gameOver));
            }
            if (room > 0) act.Add(B(T("ui.feed.fill", Loc.N(room)) + " · " + Money(Sim.FeedOrderCost(room)), () => _app.Act(() => Sim.BuyFeed(room)), "btn primary", S.money >= Sim.FeedOrderCost(room) && !S.gameOver));
            else act.Add(L(T("err.storefull"), "muted"));
            c.Add(act);
            if (!S.HasEquipment("store")) c.Add(L(T("ui.feed.storehint"), "muted"));
        }

        void EggSection(VisualElement c)
        {
            c.Add(L(T("ui.eggs.stock", Loc.N(Mathf.Floor(S.eggs)), Loc.N(Mathf.Floor(S.gooseEggs))), "para"));
            c.Add(L(T("ui.eggs.desc", Loc.Number(S.prices.eggShop, 2), Loc.Number(S.prices.eggMarket, 2), S.HasVehicle("pickup") ? "∞" : Loc.N(Sim.EggMarketCapacity)), "muted"));
            var act = Div("actions");
            act.Add(B(T("ui.eggs.shop") + " · " + Money(Sim.EggsShopValue), () => _app.Act(() => Sim.SellEggsShop()), "btn", S.eggs + S.gooseEggs >= 1 && !S.gameOver));
            act.Add(B(T("ui.eggs.bazaar") + " · " + Money(Sim.EggsBazaarValue), () => _app.Act(() => Sim.SellEggsBazaar()), "btn primary", Sim.CanSellEggsAtBazaar && !S.gameOver));
            if (S.gooseEggs >= 1) act.Add(B(T("ui.eggs.goose") + " · " + Money(Mathf.Floor(S.gooseEggs) * S.prices.gooseEgg), () => _app.Act(() => Sim.SellGooseEggsMarket()), "btn", S.today.market && !S.gameOver));
            c.Add(act);
            if (!Sim.CanSellEggsAtBazaar) c.Add(L(T("err.nobazaar"), "muted"));
        }

        void AnimalMarket(VisualElement c)
        {
            if (!S.today.market)
            {
                var row = Div("row");
                row.Add(Div("row-body", L(T("ui.market.go"), "row-title"), L(T("ui.market.go.desc", Loc.N(Sim.MarketEnergy)), "row-desc")));
                var mb = Sim.MarketBlocker();
                row.Add(B(T("ui.go"), () => { ClosePanel(); _app.GoMarket(); }, "btn primary", mb == null));
                c.Add(row);
                if (mb != null) c.Add(L(T(mb), "muted"));
            }
            foreach (Species sp in new[] { Species.Cow, Species.Sheep, Species.Chicken, Species.Goose, Species.Dog })
            {
                var sec = Div("section");
                sec.Add(L(T("sp." + Defs.Sp(sp).Key + ".plural"), "section-title"));
                var grid = Div("grid");
                foreach (var b in Defs.Breeds.Where(x => x.Species == sp))
                {
                    var tile = Div("tile");
                    int price = Sim.BuyPrice(b, false);
                    int fee = Sim.TransportFee(sp);
                    tile.Add(Div("tile-head", L(T(b.NameKey), "tile-title"), L(b.Free ? T("ui.free") : Money(price), "price")));
                    tile.Add(L(BreedInfo(b), "muted"));
                    tile.Add(L(T(b.NoteKey), "muted"));
                    if (fee > 0 && !b.Free) tile.Add(L(T("ui.transport", Loc.M(fee)), "muted"));
                    var blk = Sim.BuyBlocker(b, false);
                    var act = Div("actions");
                    string id = b.Id;
                    act.Add(B(T(b.Free ? "ui.adopt" : "ui.buy"), () => _app.Act(() => Sim.BuyAnimal(id, false)), blk == null ? "btn primary" : "btn", blk == null));
                    if (sp == Species.Sheep)
                    {
                        var blkM = Sim.BuyBlocker(b, true);
                        act.Add(B(T("ui.buy.ram", Loc.M(Sim.BuyPrice(b, true))), () => _app.Act(() => Sim.BuyAnimal(id, true)), "btn", blkM == null));
                    }
                    tile.Add(act);
                    if (blk != null && blk != "err.needmarket" && blk != "err.money") tile.Add(L(T(blk), "muted"));
                    grid.Add(tile);
                }
                sec.Add(grid);
                c.Add(sec);
            }
        }

        static string BreedInfo(BreedDef b)
        {
            switch (b.Species)
            {
                case Species.Cow:
                case Species.Sheep: return Loc.T("ui.breed.milk", Loc.N(b.Yield), Loc.N(b.Feed));
                case Species.Chicken: return b.Yield > 0 ? Loc.T("ui.breed.eggs", Loc.N(b.Yield), Loc.N(b.Feed * 1000)) : Loc.T("ui.breed.feedg", Loc.N(b.Feed * 1000));
                case Species.Goose: return Loc.T("ui.breed.goose", Loc.N(b.Feed * 1000));
                default: return Loc.T("ui.breed.guard", Loc.N(Mathf.Round(b.Guard * 100)), Loc.N(Mathf.Round(b.WolfGuard * 100)));
            }
        }

        // ================================================================== Yapılar
        public void ShowBuild()
        {
            OpenPanel(T("ui.menu.build"), () => Money(S.money), c =>
            {
                var sec = Div("section");
                sec.Add(L(T("ui.build.buildings"), "section-title"));
                var grid = Div("grid");
                grid.Add(LevelTile(Defs.Barn, S.barnLevel, UpgradeKind.Barn, "ui.build.barn.next"));
                grid.Add(LevelTile(Defs.Coop, S.coopLevel, UpgradeKind.Coop, "ui.build.coop.next"));
                sec.Add(grid);
                c.Add(sec);
                c.Add(ItemSection("ui.build.equipment", Defs.Equipment, UpgradeKind.Equipment, id => S.HasEquipment(id)));
                var vs = ItemSection("ui.build.vehicles", Defs.Vehicles, UpgradeKind.Vehicle, id => S.HasVehicle(id));
                var cart = Div("tile");
                cart.Add(Div("tile-head", L(T("item.cart"), "tile-title"), L(T("ui.owned"), "pill good")));
                cart.Add(L(T("item.cart.note"), "muted"));
                vs.Q(className: "grid").Insert(0, cart);
                c.Add(vs);
            });
        }

        VisualElement LevelTile(BuildingLevel[] levels, int cur, UpgradeKind kind, string nextKey)
        {
            var tile = Div("tile wide");
            tile.Add(Div("tile-head", L(T(levels[cur].Key), "tile-title"), L(T("ui.current"), "pill acc")));
            tile.Add(KV(T("ui.capacity.short"), Loc.N(levels[cur].Capacity)));
            if (cur + 1 < levels.Length)
            {
                var n = levels[cur + 1];
                tile.Add(L(T(nextKey, Loc.K(n.Key), Loc.N(n.Capacity)), "muted"));
                var blk = Sim.UpgradeBlocker(kind, null);
                tile.Add(Div("actions", B(T("ui.build.do", Loc.M(n.Price)), () => _app.Act(() => Sim.Upgrade(kind, null)), blk == null ? "btn primary" : "btn", blk == null)));
            }
            else tile.Add(L(T("err.maxlevel"), "muted"));
            return tile;
        }

        VisualElement ItemSection(string titleKey, ItemDef[] items, UpgradeKind kind, Func<string, bool> owned)
        {
            var sec = Div("section");
            sec.Add(L(T(titleKey), "section-title"));
            var grid = Div("grid");
            foreach (var it in items)
            {
                var tile = Div("tile");
                bool has = owned(it.Id);
                tile.Add(Div("tile-head", L(T(it.NameKey), "tile-title"), has ? L(T("ui.owned"), "pill good") : L(Money(it.Price), "price")));
                tile.Add(L(T(it.NoteKey), "muted"));
                if (!has)
                {
                    var blk = Sim.UpgradeBlocker(kind, it.Id);
                    string id = it.Id;
                    tile.Add(Div("actions", B(T("ui.buy"), () => _app.Act(() => Sim.Upgrade(kind, id)), blk == null ? "btn primary" : "btn", blk == null)));
                }
                grid.Add(tile);
            }
            sec.Add(grid);
            return sec;
        }

        // ================================================================== Aile, giderler, banka, hedefler
        int _familyTab;
        public void ShowFamily(int tab)
        {
            _familyTab = tab;
            OpenPanel(T("ui.menu.family"), () => T("ui.morale", Loc.N(Mathf.Round(S.morale))), c =>
            {
                var tabs = Div("tabs");
                string[] names = { T("ui.family.tab"), T("ui.bills.tab"), T("ui.bank.tab"), T("ui.goals.tab") };
                for (int i = 0; i < names.Length; i++) { int k = i; tabs.Add(B(names[i], () => { _familyTab = k; RebuildPanel(); }, "tab" + (_familyTab == i ? " on" : ""))); }
                c.Add(tabs);
                switch (_familyTab)
                {
                    case 0: FamilyTab(c); break;
                    case 1: BillsTab(c); break;
                    case 2: BankTab(c); break;
                    default: GoalsTab(c); break;
                }
            });
        }

        void FamilyTab(VisualElement c)
        {
            c.Add(L(T("ui.morale.desc"), "muted"));
            var wife = Div("tile wide");
            wife.style.width = new Length(100, LengthUnit.Percent);
            wife.Add(Div("tile-head", L("Zeynep", "tile-title"), L(T("ui.wife"), "muted")));
            var seg = Div("seg");
            var wt = (WifeTask)S.wifeTask;
            foreach (var opt in new[] { WifeTask.Home, WifeTask.Help, WifeTask.Work })
            {
                var o = opt;
                string k = opt == WifeTask.Home ? "ui.wife.home" : opt == WifeTask.Help ? "ui.wife.help" : "ui.wife.work";
                seg.Add(B(T(k), () => _app.Act(() => { Sim.SetWifeTask(o); return ActionResult.Success("ui.wife.tomorrow"); }), "seg-btn" + (wt == opt ? " on" : "")));
            }
            wife.Add(seg);
            wife.Add(L(T(wt == WifeTask.Home ? "ui.wife.home.desc" : wt == WifeTask.Help ? "ui.wife.help.desc" : "ui.wife.work.desc") + " " + T("ui.wife.tomorrow"), "muted"));
            c.Add(wife);

            var kids = Div("tile wide");
            kids.style.width = new Length(100, LengthUnit.Percent);
            kids.Add(Div("tile-head", L(T("ui.kids.names"), "tile-title"), L(T("ui.kids"), "muted")));
            kids.Add(L(T("ui.kids.desc"), "muted"));
            var seg2 = Div("seg");
            seg2.Add(B(T("ui.kids.help"), () => _app.Act(() => { Sim.SetKidsHelp(true); return ActionResult.Success(null); }), "seg-btn" + (S.kidsHelp ? " on" : "")));
            seg2.Add(B(T("ui.kids.play"), () => _app.Act(() => { Sim.SetKidsHelp(false); return ActionResult.Success(null); }), "seg-btn" + (!S.kidsHelp ? " on" : "")));
            kids.Add(seg2);
            if (Calendar.IsWeekend(Sim.Today.Weekday)) kids.Add(L(T(S.kidsHelp ? "ui.kids.today.help" : "ui.kids.today.play"), "muted"));
            c.Add(kids);
        }

        void BillsTab(VisualElement c)
        {
            int days = Sim.DaysToBill;
            c.Add(L(days == 0 ? T("ui.bills.tonight") : T("ui.bills.in", Loc.N(days)), "para"));
            c.Add(KV(T("ui.bills.electric"), Money(Defs.BillElectric)));
            c.Add(KV(T("ui.bills.kitchen"), Money(Defs.BillKitchen)));
            c.Add(KV(T("ui.bills.school"), Money(Defs.BillSchool)));
            if (S.loan.active) c.Add(KV(T("ui.bills.loan"), Money(S.loan.installment)));
            c.Add(KV(T("ui.total"), Money(Sim.MonthlyTotal)));
            c.Add(L(T("ui.bills.warn", Loc.M(Defs.BankruptcyLimit)), "muted"));
        }

        void BankTab(VisualElement c)
        {
            if (S.loan.active)
            {
                c.Add(KV(T("ui.loan.principal"), Money(S.loan.principal)));
                c.Add(KV(T("ui.loan.remaining"), Money(S.loan.remaining)));
                c.Add(KV(T("ui.loan.installment"), Money(S.loan.installment) + " · " + T("ui.loan.months", Loc.N(S.loan.months))));
                c.Add(Div("actions", B(T("ui.loan.pay", Loc.M(S.loan.remaining)), () => _app.Act(() => Sim.PayLoan()), "btn primary", S.money >= S.loan.remaining)));
                return;
            }
            c.Add(L(T("ui.loan.desc"), "para"));
            var grid = Div("grid");
            for (int i = 0; i < Defs.Loans.Length; i++)
            {
                var l = Defs.Loans[i];
                bool ok = Sim.LoanEligible(i);
                var tile = Div("tile");
                tile.Add(Div("tile-head", L(Money(l.Amount), "tile-title"), L(T(ok ? "ui.loan.ok" : "ui.loan.no"), "pill " + (ok ? "good" : ""))));
                tile.Add(L(T("ui.loan.cond", Loc.K(l.ConditionKey)), "muted"));
                tile.Add(L(T("ui.loan.monthly", Loc.M(Simulation.LoanInstallment(l.Amount))), "muted"));
                int k = i;
                tile.Add(Div("actions", B(T("ui.loan.take"), () => _app.Act(() => Sim.TakeLoan(k)), ok ? "btn primary" : "btn", ok && !S.gameOver)));
                grid.Add(tile);
            }
            c.Add(grid);
        }

        void GoalsTab(VisualElement c)
        {
            foreach (var g in Defs.Goals)
            {
                bool ok = S.GoalDone(g);
                var row = Div("goal" + (ok ? " ok" : ""));
                row.Add(L(ok ? "+" : "", "goal-mark"));
                row.Add(L(T("goal." + g), "goal-text"));
                if (ok) row.Add(L(T("date.day", Loc.N(S.GoalDay(g))), "muted"));
                c.Add(row);
            }
        }

        // ================================================================== Defter
        public void ShowLog()
        {
            OpenPanel(T("ui.menu.log"), () => T("ui.log.sub"), c =>
            {
                foreach (var e in S.log.Take(80))
                {
                    var row = Div("log-row");
                    row.Add(L(T("date.day", Loc.N(e.day)), "log-day"));
                    row.Add(L(Loc.T(e.key, e.args), "log-text" + (e.kind == 1 ? " good" : e.kind == 2 ? " bad" : "")));
                    c.Add(row);
                }
            });
        }

        // ================================================================== Ayarlar
        bool _confirmReset;
        public void ShowSettings()
        {
            _confirmReset = false;
            OpenPanel(T("ui.menu.settings"), () => "", c =>
            {
                c.Add(L(T("ui.set.language"), "section-title"));
                var seg = Div("seg");
                seg.Add(B("Türkçe", () => _app.SetLanguage(Lang.Tr), "seg-btn" + (Loc.Current == Lang.Tr ? " on" : "")));
                seg.Add(B("English", () => _app.SetLanguage(Lang.En), "seg-btn" + (Loc.Current == Lang.En ? " on" : "")));
                c.Add(seg);
                c.Add(L(T("ui.set.fps"), "section-title"));
                var fps = Div("seg");
                fps.Add(B(T("ui.set.fps30"), () => { Settings.TargetFps = 30; RebuildPanel(); }, "seg-btn" + (Settings.TargetFps == 30 ? " on" : "")));
                fps.Add(B(T("ui.set.fps60"), () => { Settings.TargetFps = 60; RebuildPanel(); }, "seg-btn" + (Settings.TargetFps == 60 ? " on" : "")));
                c.Add(fps);
                c.Add(L(T("ui.set.shadows"), "section-title"));
                var sh = Div("seg");
                sh.Add(B(T("ui.on"), () => { Settings.Shadows = true; RebuildPanel(); }, "seg-btn" + (Settings.Shadows ? " on" : "")));
                sh.Add(B(T("ui.off"), () => { Settings.Shadows = false; RebuildPanel(); }, "seg-btn" + (!Settings.Shadows ? " on" : "")));
                c.Add(sh);
                c.Add(L(T("ui.set.guide"), "section-title"));
                var gd = Div("seg");
                gd.Add(B(T("ui.on"), () => { Guide.Enabled = true; _app.UpdateGuide(); _app.RefreshMarkers(); RebuildPanel(); }, "seg-btn" + (Guide.Enabled ? " on" : "")));
                gd.Add(B(T("ui.off"), () => { Guide.Enabled = false; _app.UpdateGuide(); _app.RefreshMarkers(); RebuildPanel(); }, "seg-btn" + (!Guide.Enabled ? " on" : "")));
                c.Add(gd);
                c.Add(L(T("ui.set.game"), "section-title"));
                c.Add(L(T("ui.set.autosave"), "muted"));
                if (!_confirmReset) c.Add(Div("actions", B(T("ui.set.new"), () => { _confirmReset = true; RebuildPanel(); }, "btn danger")));
                else
                {
                    c.Add(L(T("ui.set.new.confirm"), "para"));
                    c.Add(Div("actions", B(T("ui.set.new.yes"), () => { ClosePanel(); _app.NewGame(); }, "btn danger"), B(T("ui.cancel"), () => { _confirmReset = false; RebuildPanel(); })));
                }
            }, true);
        }

        // ================================================================== Gün sonu raporu
        public void ShowReport(DayReport r, Action onClose)
        {
            var card = Div("sheet narrow");
            var head = Div("sheet-head", Div(null, L(T("ui.report.ended", Loc.N(r.Day)), "sheet-sub"),
                L(T("date.full", r.Date.DayOfMonth.ToString(), Loc.K(Calendar.MonthKeys[r.Date.Month])) + ", " + T(Calendar.WeekdayKeys[r.Date.Weekday]), "sheet-title")));
            card.Add(head);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("scroll");
            if (r.Milk.Count > 0 || r.Eggs > 0 || r.GooseEggs > 0 || r.FeedUsed > 0)
            {
                var rc = Div("receipt");
                if (r.Milk.Count > 0)
                {
                    rc.Add(L(T("ui.receipt.head"), "receipt-head"));
                    foreach (var m in r.Milk)
                        rc.Add(Div("receipt-row", L(T(m.Key) + "  " + Loc.Number(m.Litres, 1) + " lt × " + Loc.Number(m.Money / Mathf.Max(0.01f, m.Litres), 2)), L(Money(m.Money))));
                    rc.Add(Div("receipt-row receipt-total", L(T("ui.receipt.total")), L(Money(r.MilkMoney))));
                }
                if (r.Eggs > 0 || r.GooseEggs > 0) rc.Add(Div("receipt-row", L(T("ui.receipt.eggs")), L(Loc.N(r.Eggs) + (r.GooseEggs > 0 ? " + " + Loc.N(r.GooseEggs) : ""))));
                if (r.FeedUsed > 0) rc.Add(Div("receipt-row", L(T("ui.receipt.feed")), L(Loc.Number(r.FeedUsed, 1) + " kg")));
                scroll.Add(rc);
            }
            if (r.Events.Count == 0) scroll.Add(L(T("ui.report.calm"), "muted"));
            foreach (var e in r.Events) scroll.Add(L(Loc.T(e.key, e.args), "event" + (e.kind == 1 ? " good" : e.kind == 2 ? " bad" : "")));
            card.Add(scroll);
            var net = Div("kv");
            net.style.marginTop = 10; net.style.marginBottom = 10;
            net.Add(L(T("ui.report.net"), "para"));
            net.Add(L((r.Net >= 0 ? "+" : "") + Money(r.Net), "net " + (r.Net >= 0 ? "good" : "bad")));
            card.Add(net);
            card.Add(B(T("ui.report.next"), () => { CloseBlocking(); onClose?.Invoke(); }, "btn primary big"));
            OpenBlocking(card);
        }

        // ================================================================== Hikâye ve oyun sonu
        public void ShowIntro(Action onClose)
        {
            var card = Div("story");
            var art = Art.Load("UI/menu_kapak");
            if (art != null) { var img = Div("story-art"); img.style.backgroundImage = new StyleBackground(art); card.Add(img); }
            card.Add(L(T("story.kicker").ToUpperInvariant(), "story-kicker"));
            card.Add(L(T("game.title"), "story-title"));
            card.Add(L(T("story.p1"), "para"));
            card.Add(L(T("story.p2", Loc.M(Defs.StartMoney)), "para"));
            card.Add(L(T("story.p3"), "muted"));
            var b = B(T("story.start"), () => { CloseBlocking(); onClose?.Invoke(); }, "btn primary big");
            b.style.marginTop = 16;
            card.Add(b);
            OpenBlocking(card);
        }

        public void ShowGameOver(Action onRestart)
        {
            var card = Div("sheet narrow");
            card.Add(L(T(S.gameOverKey), "sheet-title"));
            card.Add(L(T(S.gameOverKey + ".desc"), "para"));
            card.Add(L(T("over.stats", Loc.N(S.day), Loc.N(S.goals.Count), Loc.N(Defs.Goals.Length), Loc.N(S.animals.Count)), "muted"));
            card.Add(B(T("over.restart"), () => { CloseBlocking(); onRestart?.Invoke(); }, "btn primary big"));
            OpenBlocking(card);
        }
    }
}
