// Oyunun kural motoru: günlük işler, gün sonu hesabı, pazar, sağlık, üreme, aile, banka, hedefler.
// Saf C#: Unity'den bağımsız, tekrarlanabilir (kaydedilen RNG ile) ve birim testleri yazılabilir.
using System;
using System.Collections.Generic;

namespace DededenKalma.Core
{
    public struct ActionResult
    {
        public bool Ok;
        public string Key;
        public string[] Args;
        public static ActionResult Success(string key, params string[] args) => new ActionResult { Ok = true, Key = key, Args = args };
        public static ActionResult Fail(string key, params string[] args) => new ActionResult { Ok = false, Key = key, Args = args };
    }

    public sealed class MilkLine { public string Key; public float Litres; public float Money; }

    public sealed class DayReport
    {
        public int Day;
        public Date Date;
        public readonly List<MilkLine> Milk = new List<MilkLine>();
        public int Eggs, GooseEggs;
        public float FeedUsed;
        public float Net;
        public readonly List<LogEntry> Events = new List<LogEntry>();
        public float MilkMoney { get { float t = 0; foreach (var m in Milk) t += m.Money; return t; } }
    }

    public sealed class Simulation
    {
        public readonly GameState S;
        public Simulation(GameState state) { S = state; }

        internal RngState R => S.rng;
        public Date Today => Calendar.Of(S.day);
        public Season Season => Calendar.SeasonOf(Today.Month);
        public bool GrazingOpen => Calendar.GrazingOpen(Today.Month);
        public bool MarketDay => true;   // ilçe pazarı her gün açık
        public bool KurbanSeason => Calendar.DaysToKurban(S.day) <= Defs.KurbanWindow;

        // ------------------------------------------------------------------ Yeni oyun
        public static GameState NewGame(int seed)
        {
            var s = new GameState();
            s.rng.Seed(seed);
            var sim = new Simulation(s);
            sim.Log(0, "log.arrived", Loc.M(Defs.StartMoney));
            sim.StartDay();
            return s;
        }

        /// <summary>Eski kayıtları güncel sürüme getirir ve eksik alanları onarır.</summary>
        public void Repair()
        {
            if (S.prices == null) S.prices = new Prices();
            if (S.prices.mult == null || S.prices.mult.Length != Defs.Species.Length) S.prices.mult = new[] { 1f, 1f, 1f, 1f, 1f };
            if (S.loan == null) S.loan = new LoanState();
            if (S.today == null) S.today = new TodayState();
            if (S.animals == null) S.animals = new List<AnimalState>();
            if (S.equipment == null) S.equipment = new List<string>();
            if (S.vehicles == null) S.vehicles = new List<string>();
            if (S.log == null) S.log = new List<LogEntry>();
            if (S.goals == null) S.goals = new List<GoalDone>();
            if (S.tipsSeen == null) S.tipsSeen = new List<string>();
            if (S.rng == null) { S.rng = new RngState(); S.rng.Seed(S.day * 7919 + 17); }
            S.animals.RemoveAll(a => a == null || Defs.Breed(a.breed) == null);
            foreach (var a in S.animals)
            {
                if (a.sick == null) a.sick = "";
                if (a.tag == null) a.tag = "";
                if (a.name == null) a.name = "";
                a.health = Clamp(a.health, 0, 100);
                if (a.id >= S.nextId) S.nextId = a.id + 1;
            }
            foreach (var l in S.log) if (l.args == null) l.args = new string[0];
            S.barnLevel = Math.Max(0, Math.Min(S.barnLevel, Defs.Barn.Length - 1));
            S.coopLevel = Math.Max(0, Math.Min(S.coopLevel, Defs.Coop.Length - 1));
            S.morale = Clamp(S.morale, 0, 100);
            S.feed = Math.Max(0, Math.Min(S.feed, FeedCapacity));
            if (S.questIndex < 0 || S.questIndex > Quests.All.Length) S.questIndex = 0;
            S.version = GameState.CurrentVersion;
        }

        // ------------------------------------------------------------------ Sorgular
        public static bool IsAdult(AnimalState a) { var sp = Defs.Sp(a.Sp); return sp.AdultAge <= 0 || a.age >= sp.AdultAge; }
        public static bool IsRuminant(AnimalState a) => a.Sp == Species.Cow || a.Sp == Species.Sheep;
        public static bool IsPoultry(AnimalState a) => a.Sp == Species.Chicken || a.Sp == Species.Goose;
        public static bool IsMilking(AnimalState a) => IsRuminant(a) && a.female && IsAdult(a) && a.lact >= 0;

        public int Count(Species sp) { int n = 0; foreach (var a in S.animals) if (a.Sp == sp) n++; return n; }
        public int CountAdultFemaleCows() { int n = 0; foreach (var a in S.animals) if (a.Sp == Species.Cow && a.female && IsAdult(a)) n++; return n; }
        public int MilkingCount() { int n = 0; foreach (var a in S.animals) if (IsMilking(a)) n++; return n; }
        public bool HasRuminants() { foreach (var a in S.animals) if (IsRuminant(a)) return true; return false; }

        public static float Units(AnimalState a) => Defs.Sp(a.Sp).Units * (IsRuminant(a) && !IsAdult(a) ? 0.5f : 1f);
        public float Used(Place p) { float t = 0; foreach (var a in S.animals) if (Defs.Sp(a.Sp).Place == p) t += Units(a); return t; }
        public int Capacity(Place p) => p == Place.Barn ? Defs.Barn[S.barnLevel].Capacity : p == Place.Coop ? Defs.Coop[S.coopLevel].Capacity : int.MaxValue;
        public int FeedCapacity => Defs.BaseFeedCapacity + (S.HasEquipment("store") ? 2500 : 0) + (S.HasEquipment("silo") ? 7000 : 0);
        public float FeedPrice => S.prices.feed * (S.HasVehicle("tractor") ? 0.65f : 1f);
        public int MarketEnergy => S.HasVehicle("pickup") ? 1 : S.HasVehicle("moto") ? 2 : 3;
        public int EggMarketCapacity => S.HasVehicle("pickup") ? int.MaxValue : S.HasVehicle("moto") ? 300 : 90;
        public int FeedDeliveryFee => S.HasVehicle("pickup") ? 0 : Defs.FeedDelivery;
        public int MonthlyTotal => Defs.MonthlyBill + (S.loan.active ? S.loan.installment : 0);
        public int DaysToBill => (30 - S.day % 30) % 30;
        public bool CanTakeLoans => Count(Species.Cow) >= 1;

        public float AnimalFeed(AnimalState a, bool grazed)
        {
            var b = Defs.Breed(a.breed);
            float f = b.Feed;
            if (IsRuminant(a))
            {
                var sp = Defs.Sp(a.Sp);
                if (!IsAdult(a)) f *= Math.Max(0.3f, (float)a.age / sp.AdultAge);
                else if (a.female && a.lact < 0) f *= 0.75f;
                if (grazed) f *= 0.4f;
            }
            return f;
        }

        public float FeedNeedToday()
        {
            bool g = S.today.grazed && GrazingOpen;
            float t = 0;
            foreach (var a in S.animals) t += AnimalFeed(a, g);
            return t;
        }

        public float FeedDaysLeft() { float n = FeedNeedToday(); return n <= 0.001f ? 999 : S.feed / n; }

        public static float LactationFactor(int day, int length) =>
            day < 50 ? 0.8f + 0.2f * day / 50f : Math.Max(0.35f, 1f - (day - 50) / (length * 1.6f));

        public static float ExpectedMilk(AnimalState a)
        {
            if (!IsMilking(a)) return 0;
            return Defs.Breed(a.breed).Yield * LactationFactor(a.lact, Defs.Sp(a.Sp).Lactation);
        }

        public int TaskCost(FarmTask t)
        {
            switch (t)
            {
                case FarmTask.Feed:
                {
                    int big = 0, poultry = 0;
                    foreach (var a in S.animals) if (IsPoultry(a)) poultry++; else big++;
                    return 1 + big / 6 + poultry / 30;
                }
                case FarmTask.Graze: return 3;
                case FarmTask.Milk:
                {
                    if (S.HasEquipment("milker")) return 1 + MilkingCount() / 12;
                    float e = 0;
                    foreach (var a in S.animals) if (IsMilking(a)) e += a.Sp == Species.Cow ? 1f : 0.4f;
                    return Math.Max(1, (int)Math.Ceiling(e - 0.0001f));
                }
                case FarmTask.CleanBarn: return Used(Place.Barn) > 10 ? 3 : 2;
                case FarmTask.CleanCoop: return 1;
                case FarmTask.DayJob: return Defs.DayJobEnergy;
            }
            return 1;
        }

        public bool TaskDone(FarmTask t)
        {
            var d = S.today;
            switch (t)
            {
                case FarmTask.Feed: return d.fed;
                case FarmTask.Graze: return d.grazed;
                case FarmTask.Milk: return d.milked;
                case FarmTask.CleanBarn: return d.cleanBarn;
                case FarmTask.CleanCoop: return d.cleanCoop;
                case FarmTask.DayJob: return d.worked;
            }
            return false;
        }

        /// <summary>Görev bugün yapılabilir mi? Değilse neden (yerelleştirme anahtarı).</summary>
        public string TaskBlocker(FarmTask t)
        {
            if (S.gameOver) return "err.gameover";
            if (TaskDone(t)) return "task.done";
            switch (t)
            {
                case FarmTask.Feed:
                    if (S.animals.Count == 0) return "err.noanimals";
                    if (S.feed <= 0.01f) return "err.nofeed";
                    break;
                case FarmTask.Graze:
                    if (!HasRuminants()) return "err.noruminants";
                    if (!GrazingOpen) return "err.grazeclosed";
                    break;
                case FarmTask.Milk:
                    if (MilkingCount() == 0) return "err.nomilking";
                    break;
                case FarmTask.DayJob:
                    if (!S.today.jobAvailable) return "err.nojob";
                    break;
            }
            if (S.energy < TaskCost(t)) return "err.energy";
            return null;
        }

        public bool TaskVisible(FarmTask t)
        {
            switch (t)
            {
                case FarmTask.Feed: return S.animals.Count > 0;
                case FarmTask.Graze: return HasRuminants();
                case FarmTask.Milk: return MilkingCount() > 0;
            }
            return true;
        }

        // ------------------------------------------------------------------ Değer ve fiyat
        public float Value(AnimalState a)
        {
            var sp = Defs.Sp(a.Sp);
            var b = Defs.Breed(a.breed);
            float v = b.Price;
            if (a.Sp == Species.Dog) v = Math.Max(v, 1500);
            if (sp.AdultAge > 0 && a.age < sp.AdultAge) v *= (0.25f + 0.65f * a.age / sp.AdultAge) * b.YoungValueMult;
            if (IsRuminant(a) && IsAdult(a))
            {
                if (!a.female) v *= a.Sp == Species.Cow ? 0.9f : 1.05f;
                else if (a.lact < 0 && a.preg <= 0) v *= 0.8f;
                if (a.preg > 0) v *= 1.15f;
            }
            if (a.Sp == Species.Goose && Season == Season.Winter) v *= 1.6f * b.MeatMult;
            if (IsRuminant(a) && !a.female && a.age >= sp.AdultAge * 0.5f && KurbanSeason) v *= 1.6f;
            v *= (0.4f + 0.6f * a.health / 100f) * (a.IsSick ? 0.5f : 1f) * S.prices.mult[a.species];
            return (float)Math.Round(v);
        }

        public float SaleOffer(AnimalState a) =>
            (float)Math.Round(Value(a) * (S.today.market ? 0.88f * (S.HasVehicle("pickup") ? 1.08f : 1f) : 0.72f));

        public int BuyPrice(BreedDef b, bool male) => (int)Math.Round(b.Price * S.prices.mult[(int)b.Species] * (male ? 1.1f : 1f));
        public int TransportFee(Species sp) => S.HasVehicle("pickup") ? 0 : Defs.Sp(sp).Transport;

        public float HerdValue() { float t = 0; foreach (var a in S.animals) t += Value(a); return t; }

        public AnimalState Find(int id) { foreach (var a in S.animals) if (a.id == id) return a; return null; }

        // ------------------------------------------------------------------ Kayıt defteri
        public LogEntry Log(int kind, string key, params string[] args)
        {
            var e = new LogEntry { day = S.day, kind = kind, key = key, args = args ?? new string[0] };
            S.log.Insert(0, e);
            if (S.log.Count > 120) S.log.RemoveRange(120, S.log.Count - 120);
            return e;
        }

        static LogEntry Ev(DayReport r, int kind, string key, params string[] args)
        {
            var e = new LogEntry { day = r.Day, kind = kind, key = key, args = args ?? new string[0] };
            r.Events.Add(e);
            return e;
        }

        public static string AnimalLabelArg(AnimalState a)
        {
            // Kanatlılar isimsiz: "bir köy tavuğu"; diğerleri "Sarıkız (Holstein)"
            return IsPoultry(a) ? "@" + Defs.Breed(a.breed).NameKey : a.name;
        }

        // ------------------------------------------------------------------ Gün başlangıcı
        public void StartDay()
        {
            var d = Today;
            int m = d.Month;
            float p = m == 0 ? 0.5f : (m >= 1 && m <= 7) ? 0.7f : m == 8 ? 0.4f : 0.15f;
            S.today = new TodayState { jobAvailable = R.Chance(p), wifeJobAvailable = R.Chance(p) };
            // İlk iki hafta ekim zamanı: komşuların tarlasında her gün iş var (yeni oyuncu ilk görevde takılmasın)
            if (S.day <= 14) { S.today.jobAvailable = true; S.today.wifeJobAvailable = true; }
            int e = Defs.BaseEnergy;
            if (S.morale < 40) e -= 2;
            if (S.morale >= 80) e += 1;
            if ((WifeTask)S.wifeTask == WifeTask.Help) e += 3;
            if (Calendar.IsWeekend(d.Weekday) && S.kidsHelp) e += 3;
            S.energyMax = e;
            S.energy = e;
        }

        bool Spend(int e) { if (S.energy < e) return false; S.energy -= e; return true; }

        // ------------------------------------------------------------------ Günlük işler
        public ActionResult DoTask(FarmTask t)
        {
            var block = TaskBlocker(t);
            if (block != null) return ActionResult.Fail(block);
            int cost = TaskCost(t);
            Spend(cost);
            switch (t)
            {
                case FarmTask.Feed: S.today.fed = true; S.statFed++; return ActionResult.Success("toast.fed");
                case FarmTask.Graze: S.today.grazed = true; S.statGrazed++; return ActionResult.Success("toast.grazed");
                case FarmTask.Milk: S.today.milked = true; S.statMilked++; return ActionResult.Success("toast.milked");
                case FarmTask.CleanBarn: S.today.cleanBarn = true; S.hygBarn = 100; S.statCleanBarn++; return ActionResult.Success("toast.cleanbarn");
                case FarmTask.CleanCoop: S.today.cleanCoop = true; S.hygCoop = 100; return ActionResult.Success("toast.cleancoop");
                case FarmTask.DayJob:
                    S.today.worked = true;
                    S.statDayJobs++;
                    S.money += Defs.DayJobPay;
                    Log(1, "log.dayjob", Loc.M(Defs.DayJobPay));
                    return ActionResult.Success("toast.dayjob", Loc.M(Defs.DayJobPay));
            }
            return ActionResult.Fail("err.unknown");
        }

        // ------------------------------------------------------------------ Pazar
        public string MarketBlocker()
        {
            if (S.gameOver) return "err.gameover";
            if (!MarketDay) return "err.notmarketday";
            if (S.today.market) return "task.done";
            if (S.energy < MarketEnergy) return "err.energy";
            return null;
        }

        public ActionResult GoMarket()
        {
            var b = MarketBlocker();
            if (b != null) return ActionResult.Fail(b);
            Spend(MarketEnergy);
            S.today.market = true;
            string how = S.HasVehicle("pickup") ? "item.pickup" : S.HasVehicle("moto") ? "item.moto" : "item.cart";
            Log(0, "log.market", Loc.K(how));
            return ActionResult.Success("toast.market");
        }

        public string BuyBlocker(BreedDef b, bool male)
        {
            if (S.gameOver) return "err.gameover";
            if (!b.Free && !S.today.market) return "err.needmarket";
            if (b.Species == Species.Dog && Count(Species.Dog) >= Defs.MaxDogs) return "err.toomanydogs";
            var sp = Defs.Sp(b.Species);
            if (sp.Place != Place.None && Used(sp.Place) + sp.Units > Capacity(sp.Place))
                return sp.Place == Place.Barn ? "err.barnfull" : "err.coopfull";
            if (S.money < BuyPrice(b, male) + TransportFee(b.Species)) return "err.money";
            return null;
        }

        public ActionResult BuyAnimal(string breedId, bool male)
        {
            var b = Defs.Breed(breedId);
            if (b == null) return ActionResult.Fail("err.unknown");
            if (male && b.Species != Species.Sheep) return ActionResult.Fail("err.unknown");
            var block = BuyBlocker(b, male);
            if (block != null) return ActionResult.Fail(block);
            int price = BuyPrice(b, male) + TransportFee(b.Species);
            S.money -= price;
            var a = MakeAnimal(b, male ? false : (bool?)null, null);
            S.animals.Add(a);
            if (IsPoultry(a)) Log(1, "log.bought.poultry", Loc.K(b.NameKey), Loc.M(price));
            else Log(1, male ? "log.bought.ram" : "log.bought", Loc.K(b.NameKey), a.name, Loc.M(price));
            CheckGoals(null);
            return ActionResult.Success("toast.bought", Loc.K(b.NameKey));
        }

        public AnimalState MakeAnimal(BreedDef b, bool? female, int? age)
        {
            var sp = Defs.Sp(b.Species);
            var a = new AnimalState
            {
                id = S.nextId++,
                species = (int)b.Species,
                breed = b.Id,
                female = b.AlwaysMale ? false : (female ?? true),
                age = age ?? R.RangeInt(sp.BuyAgeMin, sp.BuyAgeMax),
            };
            if (b.Species == Species.Dog) a.female = R.Chance(0.5f);
            if (b.Species == Species.Cow) a.tag = "TR" + R.Pick(Defs.TagProvinces) + " " + R.RangeInt(1000000, 9999999);
            var pool = (a.female || b.Species == Species.Dog) ? sp.FemaleNames : sp.MaleNames;
            a.name = pool.Length > 0 ? R.Pick(pool) : "";
            if (IsRuminant(a) && a.female && age == null) a.lact = R.RangeInt(sp.BuyLactMin, sp.BuyLactMax);
            return a;
        }

        public ActionResult SellAnimal(int id)
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            var a = Find(id);
            if (a == null) return ActionResult.Fail("err.unknown");
            float offer = SaleOffer(a);
            S.money += offer;
            S.animals.Remove(a);
            Log(0, S.today.market ? "log.sold.market" : "log.sold.dealer", AnimalLabelArg(a), Loc.M(offer));
            return ActionResult.Success("toast.sold", Loc.M(offer));
        }

        public ActionResult SellPoultry(Species sp, string breedId, int n)
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            var group = new List<AnimalState>();
            foreach (var a in S.animals) if (a.Sp == sp && a.breed == breedId) group.Add(a);
            if (group.Count == 0) return ActionResult.Fail("err.unknown");
            // Önce hasta ve zayıf olanlar satılır.
            group.Sort((x, y) => x.IsSick != y.IsSick ? (x.IsSick ? -1 : 1) : x.health.CompareTo(y.health));
            int k = Math.Min(n, group.Count);
            float total = 0;
            for (int i = 0; i < k; i++) { total += SaleOffer(group[i]); S.animals.Remove(group[i]); }
            S.money += total;
            Log(0, "log.sold.poultry", Loc.N(k), Loc.K(Defs.Breed(breedId).NameKey), Loc.M(total));
            return ActionResult.Success("toast.sold", Loc.M(total));
        }

        public int VetCost(IEnumerable<int> ids)
        {
            int c = 0;
            foreach (var id in ids) { var a = Find(id); if (a != null && a.IsSick) c += Defs.Sp(a.Sp).VetCost; }
            return c;
        }

        public ActionResult Vet(IList<int> ids)
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            var list = new List<AnimalState>();
            foreach (var id in ids) { var a = Find(id); if (a != null && a.IsSick) list.Add(a); }
            if (list.Count == 0) return ActionResult.Fail("err.nosick");
            int cost = VetCost(ids);
            if (S.money < cost) return ActionResult.Fail("err.money");
            S.money -= cost;
            int ok = 0;
            foreach (var a in list)
                if (R.Chance(0.85f)) { a.sick = ""; a.health = Math.Min(100, a.health + 15); ok++; }
            if (ok == list.Count) { Log(1, "log.vet.ok", Loc.N(list.Count), Loc.M(cost)); return ActionResult.Success("toast.vet.ok"); }
            Log(ok > 0 ? 0 : 2, "log.vet.partial", Loc.N(list.Count), Loc.M(cost), Loc.N(ok));
            return ActionResult.Success("toast.vet.partial");
        }

        public int VaccineCost(IEnumerable<int> ids)
        {
            int c = 0;
            foreach (var id in ids) { var a = Find(id); if (a != null && a.vacc <= 0) c += Defs.Sp(a.Sp).VaccineCost; }
            return c;
        }

        public ActionResult Vaccinate(IList<int> ids)
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            var list = new List<AnimalState>();
            foreach (var id in ids) { var a = Find(id); if (a != null && a.vacc <= 0) list.Add(a); }
            if (list.Count == 0) return ActionResult.Fail("err.allvaccinated");
            int cost = VaccineCost(ids);
            if (S.money < cost) return ActionResult.Fail("err.money");
            S.money -= cost;
            foreach (var a in list) a.vacc = 180;
            S.statVaccinated++;
            Log(1, "log.vaccinated", Loc.N(list.Count), Loc.M(cost));
            CheckGoals(null);
            return ActionResult.Success("toast.vaccinated");
        }

        public bool HasBreedingMale(Species sp)
        {
            foreach (var x in S.animals) if (x.Sp == sp && !x.female && IsAdult(x) && !x.IsSick) return true;
            return false;
        }

        public bool CanBreed(AnimalState a) => IsRuminant(a) && a.female && IsAdult(a) && a.preg <= 0;
        public int BreedCost(AnimalState a) => HasBreedingMale(a.Sp) ? 0 : Defs.Sp(a.Sp).BreedCost;

        public string BreedBlocker(AnimalState a)
        {
            if (S.gameOver) return "err.gameover";
            if (!CanBreed(a)) return "err.unknown";
            if (a.lact >= 0 && a.lact < 40) return "err.postpartum";
            if (S.day - a.tryDay < 21) return "err.heatwait";
            if (S.money < BreedCost(a)) return "err.money";
            return null;
        }

        public ActionResult Breed(int id)
        {
            var a = Find(id);
            if (a == null) return ActionResult.Fail("err.unknown");
            var block = BreedBlocker(a);
            if (block == "err.heatwait") return ActionResult.Fail(block, Loc.N(21 - (S.day - a.tryDay)));
            if (block != null) return ActionResult.Fail(block);
            var sp = Defs.Sp(a.Sp);
            bool male = HasBreedingMale(a.Sp);
            int cost = BreedCost(a);
            S.money -= cost;
            a.tryDay = S.day;
            if (R.Chance(sp.BreedChance + (male ? 0.1f : 0f)))
            {
                a.preg = sp.Gestation;
                S.statPregnancies++;
                Log(1, "log.pregnant", a.name, Loc.N(sp.Gestation));
                return ActionResult.Success("toast.pregnant");
            }
            Log(2, cost > 0 ? "log.breedfail.paid" : "log.breedfail", a.name, Loc.M(cost));
            return ActionResult.Fail("toast.breedfail");
        }

        public ActionResult BuyFeed(int kg)
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            int room = (int)Math.Floor(FeedCapacity - S.feed);
            kg = Math.Min(kg, room);
            if (kg <= 0) return ActionResult.Fail("err.storefull");
            float cost = (float)Math.Round(kg * FeedPrice + FeedDeliveryFee);
            if (S.money < cost) return ActionResult.Fail("err.money");
            S.money -= cost;
            S.feed += kg;
            S.statFeedOrders++; S.today.feedBought = true;
            Log(0, FeedDeliveryFee > 0 ? "log.feed.delivered" : "log.feed", Loc.N(kg), Loc.M(cost));
            return ActionResult.Success("toast.feed", Loc.N(kg));
        }

        public float FeedOrderCost(int kg) { int room = (int)Math.Floor(FeedCapacity - S.feed); kg = Math.Min(kg, room); return kg <= 0 ? 0 : (float)Math.Round(kg * FeedPrice + FeedDeliveryFee); }

        public float EggsShopValue => (float)Math.Floor(S.eggs) * S.prices.eggShop + (float)Math.Floor(S.gooseEggs) * S.prices.gooseEgg * 0.75f;
        public bool CanSellEggsAtBazaar => S.today.market && Calendar.IsVillageBazaar(Today.Weekday) && S.eggs >= 1;
        public float EggsBazaarValue => Math.Min((float)Math.Floor(S.eggs), EggMarketCapacity) * S.prices.eggMarket;

        public ActionResult SellEggsShop()
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            int n = (int)Math.Floor(S.eggs), g = (int)Math.Floor(S.gooseEggs);
            if (n + g <= 0) return ActionResult.Fail("err.noeggs");
            float money = EggsShopValue;
            S.money += money; S.eggs -= n; S.gooseEggs -= g;
            S.statEggsSold++; S.today.eggsSold = true;
            Log(0, g > 0 ? "log.eggs.shop.goose" : "log.eggs.shop", Loc.N(n), Loc.M(money), Loc.N(g));
            return ActionResult.Success("toast.earned", Loc.M(money));
        }

        public ActionResult SellEggsBazaar()
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            if (!CanSellEggsAtBazaar) return ActionResult.Fail("err.nobazaar");
            int n = (int)Math.Min(Math.Floor(S.eggs), EggMarketCapacity);
            float money = n * S.prices.eggMarket;
            S.money += money; S.eggs -= n;
            S.statEggsSold++; S.today.eggsSold = true;
            Log(1, "log.eggs.bazaar", Loc.N(n), Loc.M(money));
            return ActionResult.Success("toast.earned", Loc.M(money));
        }

        public ActionResult SellGooseEggsMarket()
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            int g = (int)Math.Floor(S.gooseEggs);
            if (!S.today.market) return ActionResult.Fail("err.needmarket");
            if (g <= 0) return ActionResult.Fail("err.noeggs");
            float money = g * S.prices.gooseEgg;
            S.money += money; S.gooseEggs -= g;
            S.statEggsSold++; S.today.eggsSold = true;
            Log(1, "log.gooseeggs.market", Loc.N(g), Loc.M(money));
            return ActionResult.Success("toast.earned", Loc.M(money));
        }

        // ------------------------------------------------------------------ Yapılar
        public int UpgradePrice(UpgradeKind k, string id)
        {
            switch (k)
            {
                case UpgradeKind.Barn: return S.barnLevel + 1 < Defs.Barn.Length ? Defs.Barn[S.barnLevel + 1].Price : 0;
                case UpgradeKind.Coop: return S.coopLevel + 1 < Defs.Coop.Length ? Defs.Coop[S.coopLevel + 1].Price : 0;
                case UpgradeKind.Equipment: { var e = Defs.FindItem(Defs.Equipment, id); return e != null ? e.Price : 0; }
                case UpgradeKind.Vehicle: { var e = Defs.FindItem(Defs.Vehicles, id); return e != null ? e.Price : 0; }
            }
            return 0;
        }

        public string UpgradeBlocker(UpgradeKind k, string id)
        {
            if (S.gameOver) return "err.gameover";
            switch (k)
            {
                case UpgradeKind.Barn: if (S.barnLevel + 1 >= Defs.Barn.Length) return "err.maxlevel"; break;
                case UpgradeKind.Coop: if (S.coopLevel + 1 >= Defs.Coop.Length) return "err.maxlevel"; break;
                case UpgradeKind.Equipment:
                {
                    var e = Defs.FindItem(Defs.Equipment, id);
                    if (e == null) return "err.unknown";
                    if (S.HasEquipment(id)) return "err.owned";
                    if (e.Requires != null && !S.HasEquipment(e.Requires)) return "err.requires";
                    break;
                }
                case UpgradeKind.Vehicle:
                {
                    var e = Defs.FindItem(Defs.Vehicles, id);
                    if (e == null) return "err.unknown";
                    if (S.HasVehicle(id)) return "err.owned";
                    break;
                }
            }
            if (S.money < UpgradePrice(k, id)) return "err.money";
            return null;
        }

        public ActionResult Upgrade(UpgradeKind k, string id)
        {
            var block = UpgradeBlocker(k, id);
            if (block != null) return ActionResult.Fail(block);
            int price = UpgradePrice(k, id);
            S.money -= price;
            string nameKey;
            switch (k)
            {
                case UpgradeKind.Barn: S.barnLevel++; S.hygBarn = Math.Max(S.hygBarn, 70); nameKey = Defs.Barn[S.barnLevel].Key; break;
                case UpgradeKind.Coop: S.coopLevel++; nameKey = Defs.Coop[S.coopLevel].Key; break;
                case UpgradeKind.Equipment: S.equipment.Add(id); nameKey = "item." + id; break;
                default: S.vehicles.Add(id); nameKey = "item." + id; break;
            }
            Log(1, "log.upgrade", Loc.K(nameKey), Loc.M(price));
            CheckGoals(null);
            return ActionResult.Success("toast.upgrade");
        }

        // ------------------------------------------------------------------ Aile ve banka
        public void SetWifeTask(WifeTask t)
        {
            if ((WifeTask)S.wifeTask == t) return;
            S.wifeTask = (int)t;
            Log(0, t == WifeTask.Home ? "log.wife.home" : t == WifeTask.Help ? "log.wife.help" : "log.wife.work");
        }

        public void SetKidsHelp(bool on) { S.kidsHelp = on; }

        public bool LoanEligible(int i)
        {
            var l = Defs.Loans[i];
            if (!CanTakeLoans) return false;
            if (l.NeedsCow && Count(Species.Cow) < 1) return false;
            return HerdValue() >= l.MinHerdValue;
        }

        public static int LoanInstallment(int amount) => (int)Math.Round(amount * (1 + Defs.LoanInterest) / Defs.LoanMonths);

        public ActionResult TakeLoan(int i)
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            if (i < 0 || i >= Defs.Loans.Length) return ActionResult.Fail("err.unknown");
            if (S.loan.active) return ActionResult.Fail("err.loanactive");
            if (!LoanEligible(i)) return ActionResult.Fail("err.loancond");
            var l = Defs.Loans[i];
            int total = (int)Math.Round(l.Amount * (1 + Defs.LoanInterest));
            S.loan = new LoanState { active = true, principal = l.Amount, remaining = total, installment = LoanInstallment(l.Amount), months = Defs.LoanMonths };
            S.money += l.Amount;
            Log(0, "log.loan", Loc.M(l.Amount), Loc.M(S.loan.installment));
            return ActionResult.Success("toast.loan");
        }

        public ActionResult PayLoan()
        {
            if (S.gameOver) return ActionResult.Fail("err.gameover");
            if (!S.loan.active) return ActionResult.Fail("err.unknown");
            if (S.money < S.loan.remaining) return ActionResult.Fail("err.money");
            S.money -= S.loan.remaining;
            Log(1, "log.loanpaid", Loc.M(S.loan.remaining));
            S.loan = new LoanState();
            CheckGoals(null);
            return ActionResult.Success("toast.loanpaid");
        }

        // ------------------------------------------------------------------ Hedefler
        public bool GoalMet(string id)
        {
            switch (id)
            {
                case "firstCow": return Count(Species.Cow) >= 1;
                case "chickens5": return Count(Species.Chicken) >= 5;
                case "barnRepaired": return S.barnLevel >= 1;
                case "dog": return Count(Species.Dog) >= 1;
                case "vaccinated":
                    if (S.animals.Count < 5) return false;
                    foreach (var a in S.animals) if (a.vacc <= 0) return false;
                    return true;
                case "firstLamb": return S.firstLamb;
                case "firstCalf": return S.firstCalf;
                case "cows3": return CountAdultFemaleCows() >= 3;
                case "milker": return S.HasEquipment("milker");
                case "winter": return S.day > 365;
                case "moto": return S.HasVehicle("moto");
                case "pickup": return S.HasVehicle("pickup");
                case "savings": return S.money >= 250000 && !S.loan.active;
                case "tractor": return S.HasVehicle("tractor");
            }
            return false;
        }

        public void CheckGoals(DayReport r)
        {
            foreach (var g in Defs.Goals)
            {
                if (S.GoalDone(g) || !GoalMet(g)) continue;
                S.goals.Add(new GoalDone { id = g, day = S.day });
                S.morale = Clamp(S.morale + 5, 0, 100);
                if (r != null) Ev(r, 1, "log.goal", Loc.K("goal." + g));
                else Log(1, "log.goal", Loc.K("goal." + g));
            }
        }

        // ------------------------------------------------------------------ Gün sonu
        public DayReport EndDay()
        {
            var r = new DayReport { Day = S.day, Date = Today };
            if (S.gameOver) return r;
            float startMoney = S.money;
            var season = Season;
            var t = S.today;
            var A = S.animals;
            bool grazed = t.grazed && GrazingOpen;

            // 1) Yemleme
            float need = 0;
            foreach (var a in A) need += AnimalFeed(a, grazed);
            float f = t.fed ? (need > 0 ? Math.Min(1f, S.feed / need) : 1f) : 0f;
            float used = need * f;
            S.feed = Math.Max(0, S.feed - used);
            r.FeedUsed = used;
            if (t.fed && f < 1f) Ev(r, 2, "ev.feedshort");
            if (!t.fed && A.Count > 0) Ev(r, 2, grazed ? "ev.nofeed.grazed" : "ev.nofeed");
            foreach (var a in A)
            {
                bool g = IsRuminant(a) && grazed;
                a.fedRatio = (g ? 0.6f : 0f) + (g ? 0.4f : 1f) * f;
            }

            // 2) Süt
            int milking = 0;
            foreach (var a in A) if (IsMilking(a)) milking++;
            if (milking > 0)
            {
                if (t.milked)
                {
                    float cowL = 0, cowM = 0, shL = 0, shM = 0;
                    foreach (var a in A)
                    {
                        if (!IsMilking(a) || a.IsSick) continue;
                        var b = Defs.Breed(a.breed);
                        float y = b.Yield * LactationFactor(a.lact, Defs.Sp(a.Sp).Lactation) * Math.Min(1f, a.fedRatio + 0.15f)
                                  * (S.hygBarn < 30 ? 0.85f : 1f) * R.Range(0.92f, 1.08f);
                        float price = (a.Sp == Species.Cow ? S.prices.milk : S.prices.sheepMilk) * b.MilkPriceMult * (S.HasEquipment("tank") ? 1.2f : 1f);
                        if (a.Sp == Species.Cow) { cowL += y; cowM += y * price; } else { shL += y; shM += y * price; }
                    }
                    if (cowL > 0) r.Milk.Add(new MilkLine { Key = "milk.cow", Litres = cowL, Money = cowM });
                    if (shL > 0) r.Milk.Add(new MilkLine { Key = "milk.sheep", Litres = shL, Money = shM });
                    S.money += cowM + shM;
                    S.totalMilkLitres += (int)Math.Round(cowL + shL);
                }
                else
                {
                    Ev(r, 2, "ev.nomilk");
                    foreach (var a in A) if (IsMilking(a) && !a.IsSick && R.Chance(0.15f)) Sicken(a, "disease.mastitis", r);
                }
            }

            // 3) Yumurta
            float sf = season == Season.Spring ? 1.1f : season == Season.Summer ? 1f : season == Season.Autumn ? 0.85f : 0.6f;
            int month = Today.Month;
            foreach (var a in A)
            {
                if (a.IsSick || !IsAdult(a)) continue;
                var b = Defs.Breed(a.breed);
                if (a.Sp == Species.Chicken && b.Yield > 0 && a.female)
                {
                    float ex = b.Yield * sf * Math.Min(1f, a.fedRatio + 0.1f) * (S.hygCoop < 30 ? 0.8f : 1f);
                    r.Eggs += (int)Math.Floor(ex + R.Value());
                }
                if (a.Sp == Species.Goose && month <= 2)
                {
                    float ex = b.Yield * Math.Min(1f, a.fedRatio + 0.1f);
                    r.GooseEggs += (int)Math.Floor(ex + R.Value());
                }
            }
            S.eggs += r.Eggs; S.gooseEggs += r.GooseEggs; S.totalEggs += r.Eggs;

            // 4) Sağlık
            var dead = new List<AnimalState>();
            foreach (var a in A)
            {
                if (a.fedRatio < 0.5f) { a.health -= 8; a.hunger++; }
                else if (a.fedRatio < 0.85f) { a.health -= 3; a.hunger++; }
                else { a.hunger = 0; if (!a.IsSick) a.health = Math.Min(100, a.health + 3); }
                if (a.IsSick) a.health -= 6;
                else if (R.Chance(DiseaseChance(a, season))) Sicken(a, R.Pick(Defs.Sp(a.Sp).Diseases), r);
                if (a.vacc > 0) a.vacc--;
                if (a.health <= 0) dead.Add(a);
            }
            foreach (var a in dead)
            {
                A.Remove(a);
                S.morale -= IsPoultry(a) ? 1 : 5;
                if (a.IsSick) Ev(r, 2, "ev.died.sick", AnimalLabelArg(a), Loc.K(a.sick));
                else Ev(r, 2, "ev.died.hunger", AnimalLabelArg(a));
            }

            // 5) Yırtıcılar
            Predators(season, r);

            // 6) Yaş, laktasyon, gebelik
            var snapshot = A.ToArray();
            foreach (var a in snapshot)
            {
                a.age++;
                var sp = Defs.Sp(a.Sp);
                if (a.lact >= 0)
                {
                    a.lact++;
                    if (sp.Lactation > 0 && a.lact > sp.Lactation) { a.lact = -1; Ev(r, 0, "ev.dry", a.name); }
                }
                if (a.preg > 0) { a.preg--; if (a.preg == 0) Birth(a, r); }
                if (sp.AdultAge > 0 && a.age == sp.AdultAge) Ev(r, 1, "ev.adult", a.name);
            }

            // 7) Hijyen
            float ub = Used(Place.Barn), uc = Used(Place.Coop);
            bool overBarn = ub > Capacity(Place.Barn), overCoop = uc > Capacity(Place.Coop);
            S.hygBarn = Clamp(S.hygBarn - (2 + ub * 1.2f) * Defs.Barn[S.barnLevel].DirtMult * (overBarn ? 1.6f : 1f), 0, 100);
            S.hygCoop = Clamp(S.hygCoop - (1.5f + uc * 0.35f) * (overCoop ? 1.6f : 1f), 0, 100);
            if (overBarn) Ev(r, 2, "ev.barnover");
            if (overCoop) Ev(r, 2, "ev.coopover");

            // 8) Bekleyen yumurta bozulur
            if (S.eggs >= 1) S.eggs -= (float)Math.Floor(S.eggs * 0.04f);

            // 9) Aile
            var wife = (WifeTask)S.wifeTask;
            if (wife == WifeTask.Work)
            {
                if (t.wifeJobAvailable) { S.money += Defs.WifeJobPay; S.morale -= 1; Ev(r, 1, "ev.wifepaid", Loc.M(Defs.WifeJobPay)); }
                else Ev(r, 0, "ev.wifenojob");
            }
            else if (wife == WifeTask.Home) S.morale += 1;
            bool weekend = Calendar.IsWeekend(Today.Weekday);
            if (weekend) S.morale += S.kidsHelp ? -1 : 1;
            foreach (var a in A) if (a.breed == "chicken.denizli") { S.morale += 0.5f; break; }
            if (season == Season.Winter) S.morale -= 0.5f;
            if (S.money < 0) { S.morale -= 1.5f; Ev(r, 2, "ev.negative"); }

            // 10) Devlet desteği (1 Haziran)
            if (Today.DayOfYear == Defs.GrantDayOfYear)
            {
                int cows = 0, sheep = 0;
                foreach (var a in A) { if (!IsAdult(a)) continue; if (a.Sp == Species.Cow) cows++; else if (a.Sp == Species.Sheep) sheep++; }
                int g = cows * 750 + sheep * 100;
                if (g > 0) { S.money += g; Ev(r, 1, "ev.grant", Loc.M(g)); }
            }

            // 11) Rastgele olay
            if (R.Chance(0.13f)) RandomEvent(season, r);

            // 12) Ay sonu faturaları
            if (S.day % 30 == 0)
            {
                float total = Defs.MonthlyBill;
                if (S.loan.active)
                {
                    total += S.loan.installment;
                    S.loan.remaining -= S.loan.installment;
                    S.loan.months--;
                    if (S.loan.months <= 0 || S.loan.remaining <= 1)
                    {
                        Ev(r, 2, "ev.bills.loanend", Loc.M(Defs.MonthlyBill), Loc.M(S.loan.installment));
                        S.loan = new LoanState();
                    }
                    else Ev(r, 2, "ev.bills.loan", Loc.M(Defs.MonthlyBill), Loc.M(S.loan.installment));
                }
                else Ev(r, 2, "ev.bills", Loc.M(Defs.MonthlyBill));
                S.money -= total;
            }

            S.morale = Clamp(S.morale, 0, 100);
            r.Net = S.money - startMoney;

            // 13) Yeni gün
            S.day++;
            if (Today.Weekday == 0) WeeklyPrices(r);
            StartDay();
            CheckGoals(r);

            // Olayları deftere işle (en yenisi üstte)
            for (int i = 0; i < r.Events.Count; i++) S.log.Insert(0, r.Events[i]);
            if (S.log.Count > 120) S.log.RemoveRange(120, S.log.Count - 120);
            if (S.money < Defs.BankruptcyLimit) { S.gameOver = true; S.gameOverKey = "over.bankrupt"; }
            else if (S.morale <= 0) { S.gameOver = true; S.gameOverKey = "over.family"; }
            return r;
        }

        public float DiseaseChance(AnimalState a, Season season)
        {
            var sp = Defs.Sp(a.Sp);
            var b = Defs.Breed(a.breed);
            float h = sp.Place == Place.Barn ? S.hygBarn : sp.Place == Place.Coop ? S.hygCoop : 70f;
            float p = sp.DiseaseBase / b.Hardiness;
            if (a.vacc > 0) p *= 0.3f;
            p *= h < 30 ? 2.5f : h < 60 ? 1.5f : 1f;
            if (a.hunger > 0) p *= 2f;
            if (season == Season.Winter) p *= 1.4f;
            if (!IsAdult(a)) p *= 1.3f;
            return p;
        }

        void Sicken(AnimalState a, string disease, DayReport r)
        {
            if (a.IsSick) return;
            a.sick = disease;
            Ev(r, 2, "ev.sick", AnimalLabelArg(a), Loc.K(disease));
        }

        void Predators(Season season, DayReport r)
        {
            float prot = 0, wolf = 0;
            var guards = new List<BreedDef>();
            foreach (var a in S.animals) if (a.Sp == Species.Dog && !a.IsSick && a.age >= 150) guards.Add(Defs.Breed(a.breed));
            guards.Sort((x, y) => y.Guard.CompareTo(x.Guard));
            for (int i = 0; i < guards.Count; i++)
            {
                float w = i == 0 ? 1f : 0.4f;
                prot += (1 - prot) * guards[i].Guard * w;
                wolf += (1 - wolf) * guards[i].WolfGuard * w;
            }

            int poultry = 0;
            foreach (var a in S.animals) if (IsPoultry(a)) poultry++;
            if (poultry > 0 && R.Chance(0.045f * (season == Season.Winter ? 1.4f : 1f) * Defs.Coop[S.coopLevel].FoxMult * (1 - prot)))
            {
                int n = Math.Min(poultry, R.RangeInt(1, 3));
                for (int i = 0; i < n; i++)
                {
                    var list = S.animals.FindAll(IsPoultry);
                    if (list.Count == 0) break;
                    S.animals.Remove(R.Pick(list));
                }
                S.morale -= 3;
                Ev(r, 2, guards.Count > 0 ? "ev.fox" : "ev.fox.nodog", Loc.N(n));
            }

            if (season == Season.Winter || season == Season.Autumn)
            {
                var prey = S.animals.FindAll(a => a.Sp == Species.Sheep || (a.Sp == Species.Cow && !IsAdult(a)));
                if (prey.Count > 0 && R.Chance(0.02f * (season == Season.Winter ? 1.5f : 1f) * (S.barnLevel >= 2 ? 0.5f : 1f) * (1 - wolf)))
                {
                    var v = R.Pick(prey);
                    S.animals.Remove(v);
                    S.morale -= 5;
                    Ev(r, 2, "ev.wolf", v.name);
                }
            }
        }

        void Birth(AnimalState m, DayReport r)
        {
            var b = Defs.Breed(m.breed);
            var sp = Defs.Sp(m.Sp);
            m.lact = 0;
            if (m.health < 40 && R.Chance(0.35f)) { Ev(r, 2, "ev.stillborn", m.name); S.morale -= 4; return; }
            int n = m.Sp == Species.Sheep && R.Chance(b.TwinChance) ? 2 : 1;
            var args = new List<string> { m.name };
            for (int i = 0; i < n; i++)
            {
                var y = MakeAnimal(b, R.Chance(0.5f), 0);
                y.health = 90;
                S.animals.Add(y);
                args.Add(y.name);
                args.Add(Loc.K(y.female ? "ui.female" : "ui.male"));
            }
            if (m.Sp == Species.Sheep) S.firstLamb = true; else S.firstCalf = true;
            S.morale += 4;
            Ev(r, 1, n > 1 ? "ev.birth.twins" : (m.Sp == Species.Sheep ? "ev.birth.lamb" : "ev.birth.calf"), args.ToArray());
        }

        void WeeklyPrices(DayReport r)
        {
            var season = Season;
            var p = S.prices;
            p.milk = Walk(p.milk, 19f * (season == Season.Spring ? 0.94f : season == Season.Winter ? 1.08f : 1f), 15, 25);
            p.sheepMilk = Walk(p.sheepMilk, 32f * (season == Season.Winter ? 1.08f : 1f), 26, 40);
            p.feed = Walk(p.feed, 11f * (season == Season.Winter ? 1.2f : season == Season.Summer ? 0.92f : 1f), 8.5f, 16);
            p.eggShop = Walk(p.eggShop, 5f * (season == Season.Winter ? 1.15f : 1f), 4, 7);
            p.eggMarket = Walk(p.eggMarket, 8.5f * (season == Season.Winter ? 1.15f : 1f), 7, 12);
            for (int i = 0; i < p.mult.Length; i++) p.mult[i] = Walk(p.mult[i], 1f, 0.88f, 1.14f);
            Ev(r, 0, "ev.prices", Loc.N((float)Math.Round(p.milk, 2)), Loc.N((float)Math.Round(p.feed, 2)));
        }

        float Walk(float v, float target, float lo, float hi) => Clamp(v * (1 + R.Range(-0.05f, 0.05f)) + (target - v) * 0.2f, lo, hi);

        void RandomEvent(Season season, DayReport r)
        {
            // (ağırlık, koşul) çiftleri; koşulu sağlayanlar arasından ağırlıklı seçim
            int[] w = new int[11];
            w[0] = 3;
            w[1] = S.animals.Count > 0 ? 2 : 0;
            w[2] = 2; w[3] = 2; w[4] = 2; w[5] = 2;
            w[6] = S.animals.Exists(a => !a.IsSick && !IsPoultry(a)) ? 1 : 0;
            w[7] = 1;
            w[8] = season == Season.Winter ? 2 : 0;
            w[9] = S.day > 20 ? 1 : 0;
            w[10] = season == Season.Summer ? 1 : 0;
            int total = 0; foreach (var x in w) total += x;
            int roll = R.RangeInt(1, total), pick = 0;
            for (; pick < w.Length; pick++) { roll -= w[pick]; if (roll <= 0) break; }
            switch (pick)
            {
                case 0:
                {
                    int n = (int)Math.Min(60, FeedCapacity - S.feed);
                    if (n <= 0) return;
                    S.feed += n; Ev(r, 1, "rev.hay", Loc.N(n)); break;
                }
                case 1: { int c = R.RangeInt(1500, 4000); S.money -= c; Ev(r, 2, "rev.storm", Loc.M(c)); break; }
                case 2: S.prices.feed = Math.Min(16f, S.prices.feed * 1.12f); Ev(r, 2, "rev.feedup"); break;
                case 3: S.prices.milk = Math.Max(15f, S.prices.milk * 0.93f); Ev(r, 2, "rev.milkdown"); break;
                case 4: S.prices.milk = Math.Min(25f, S.prices.milk * 1.06f); Ev(r, 1, "rev.milkup"); break;
                case 5: S.money -= 750; S.morale += 2; Ev(r, 0, "rev.schooltrip", Loc.M(750)); break;
                case 6:
                {
                    var list = S.animals.FindAll(a => !a.IsSick && !IsPoultry(a));
                    var a2 = R.Pick(list); a2.sick = "disease.lameness"; Ev(r, 2, "rev.lame", a2.name); break;
                }
                case 7: S.morale += 6; Ev(r, 1, "rev.wedding"); break;
                case 8: { int c = R.RangeInt(1500, 3000); S.money -= c; Ev(r, 2, "rev.firewood", Loc.M(c)); break; }
                case 9: { int c = R.RangeInt(500, 1500); S.money += c; Ev(r, 1, "rev.oldpay", Loc.M(c)); break; }
                case 10: S.hygBarn = Math.Max(0, S.hygBarn - 20); Ev(r, 2, "rev.heat"); break;
            }
        }

        static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
