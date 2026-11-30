// Dededen Kalma — Core testleri. Çalıştır: dotnet run --project tests/CoreTests
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using DededenKalma.Core;

static class Program
{
    static int failed, passed;
    static readonly string Root = FindRoot();

    static string FindRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "unity", "DededenKalma"))) d = d.Parent;
        if (d == null) throw new Exception("repo kökü bulunamadı");
        return Path.Combine(d.FullName, "unity", "DededenKalma");
    }

    static void Check(bool ok, string what)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("  HATA: " + what); }
    }

    static void Section(string name, Action a)
    {
        Console.WriteLine("• " + name);
        try { a(); }
        catch (Exception e) { failed++; Console.WriteLine("  İSTİSNA: " + e); }
    }

    static int Main()
    {
        Loc.Load(File.ReadAllText(Path.Combine(Root, "Resources", "Lang", "strings.txt")));
        Section("Takvim", TestCalendar);
        Section("Rastgele sayı üreteci", TestRng);
        Section("Yerelleştirme anahtarları", TestLocalization);
        Section("Biçimlendirme", TestFormatting);
        Section("Kayıt (JSON) gidiş-dönüş", TestSaveRoundTrip);
        Section("İlk inek senaryosu", TestFirstCowScenario);
        Section("Kurallar (kapasite, pazar, kredi, üreme)", TestRules);
        Section("Uzun süreli rastgele oyunlar (değişmezler)", TestFuzz);
        Section("Denge raporu", BalanceReport);
        Console.WriteLine();
        Console.WriteLine($"Geçen: {passed}  Başarısız: {failed}");
        return failed == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------
    static void TestCalendar()
    {
        var d1 = Calendar.Of(1);
        Check(d1.Year == 1 && d1.Month == 0 && d1.DayOfMonth == 1 && d1.Weekday == 0, "1. gün = 1 Mart Pazartesi");
        var d365 = Calendar.Of(365);
        Check(d365.Month == 11 && d365.DayOfMonth == 28 && d365.Year == 1, "365. gün = 28 Şubat");
        var d366 = Calendar.Of(366);
        Check(d366.Year == 2 && d366.Month == 0 && d366.DayOfMonth == 1, "366. gün = 2. yıl 1 Mart");
        Check(Calendar.MonthLengths.Sum() == 365, "ay uzunlukları 365");
        Check(Calendar.SeasonOf(0) == Season.Spring && Calendar.SeasonOf(3) == Season.Summer && Calendar.SeasonOf(6) == Season.Autumn && Calendar.SeasonOf(9) == Season.Winter, "mevsimler");
        Check(!Calendar.GrazingOpen(0) && Calendar.GrazingOpen(1) && Calendar.GrazingOpen(7) && !Calendar.GrazingOpen(8), "otlak Nisan–Ekim");
        Check(Calendar.DaysToKurban(1) == 76, "1. yıl kurban 16 Mayıs (76 gün)");
        Check(Calendar.DaysToKurban(77) == 0, "kurban günü 0");
        Check(Calendar.DaysToKurban(366) == 65, "2. yıl kurban 11 gün önce");
        for (int day = 1; day <= 800; day++)
        {
            var d = Calendar.Of(day);
            if (d.DayOfMonth < 1 || d.DayOfMonth > Calendar.MonthLengths[d.Month]) { Check(false, "geçersiz tarih gün " + day); break; }
        }
        Check(Calendar.NextMarketIn(0) == 2 && Calendar.NextMarketIn(2) == 3 && Calendar.NextMarketIn(5) == 4, "sonraki pazar günü");
    }

    static void TestRng()
    {
        var a = new RngState(); a.Seed(42);
        var b = new RngState(); b.Seed(42);
        bool same = true; for (int i = 0; i < 1000; i++) if (a.NextUInt() != b.NextUInt()) same = false;
        Check(same, "aynı tohum aynı dizi");
        var r = new RngState(); r.Seed(7);
        int lo = int.MaxValue, hi = int.MinValue; float fmin = 1, fmax = 0;
        var hist = new int[6];
        for (int i = 0; i < 200000; i++)
        {
            int v = r.RangeInt(1, 6); lo = Math.Min(lo, v); hi = Math.Max(hi, v); hist[v - 1]++;
            float f = r.Value(); fmin = Math.Min(fmin, f); fmax = Math.Max(fmax, f);
        }
        Check(lo == 1 && hi == 6, "RangeInt uçları dahil");
        Check(fmin >= 0 && fmax < 1, "Value [0,1)");
        Check(hist.All(h => Math.Abs(h - 200000 / 6.0) < 1500), "RangeInt dağılımı düzgün");
        var s = new RngState(); s.Seed(0);
        Check((s.s0 | s.s1 | s.s2 | s.s3) != 0, "sıfır tohum geçerli durum");
    }

    static readonly string[] LocPrefixes = { "month", "wd", "season", "sp", "young", "breed", "disease", "barn", "coop", "item", "loan", "goal", "milk", "log", "ev", "rev", "over", "toast", "err", "task", "ui", "hud", "date", "game", "act", "story", "set", "tip", "info", "quest" };

    static void TestLocalization()
    {
        var used = new HashSet<string>();
        var rx = new Regex("\"([a-z]+(?:\\.[a-zA-Z0-9]+)+)\"");
        foreach (var dir in new[] { "Core", "Runtime" })
        {
            var path = Path.Combine(Root, dir);
            if (!Directory.Exists(path)) continue;
            foreach (var f in Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in rx.Matches(File.ReadAllText(f)))
                {
                    var k = m.Groups[1].Value;
                    if (LocPrefixes.Contains(k.Split('.')[0])) used.Add(k);
                }
        }
        // Veriden türeyen anahtarlar
        foreach (var b in Defs.Breeds) { used.Add(b.NameKey); used.Add(b.NoteKey); }
        foreach (var sp in Defs.Species)
        {
            used.Add("sp." + sp.Key); used.Add("sp." + sp.Key + ".plural");
            foreach (var d in sp.Diseases) used.Add(d);
        }
        foreach (var l in Defs.Barn) used.Add(l.Key);
        foreach (var l in Defs.Coop) used.Add(l.Key);
        foreach (var i in Defs.Equipment.Concat(Defs.Vehicles)) { used.Add(i.NameKey); used.Add(i.NoteKey); }
        foreach (var l in Defs.Loans) used.Add(l.ConditionKey);
        foreach (var g in Defs.Goals) used.Add("goal." + g);
        foreach (var k in Calendar.MonthKeys.Concat(Calendar.WeekdayKeys).Concat(Calendar.SeasonKeys)) used.Add(k);
        used.Add("over.bankrupt.desc"); used.Add("over.family.desc");
        foreach (var k in Tips.Keys()) used.Add(k);
        foreach (var k in Quests.Keys()) used.Add(k);
        foreach (var k in new[] { "well", "wood", "fence", "poplar", "walnut", "bush", "trough", "hay", "cans", "manure", "tractor", "pickup", "moto", "silo" }) { used.Add("info." + k + ".title"); used.Add("info." + k + ".desc"); }
        foreach (var k in new[] { "zeynep", "elif", "ali" }) used.Add("info.family." + k + ".title");

        var missing = used.Where(k => !Loc.Has(k)).OrderBy(k => k).ToList();
        Check(missing.Count == 0, "eksik anahtarlar: " + string.Join(", ", missing));
        var rxPh = new Regex("\\{\\d\\}");
        int bad = 0;
        foreach (var k in Loc.Keys)
        {
            var tr = Loc.Raw(k, Lang.Tr); var en = Loc.Raw(k, Lang.En);
            if (string.IsNullOrWhiteSpace(tr) || string.IsNullOrWhiteSpace(en)) { Check(false, "boş çeviri: " + k); bad++; continue; }
            var a = rxPh.Matches(tr).Select(m => m.Value).OrderBy(x => x).Distinct();
            var b = rxPh.Matches(en).Select(m => m.Value).OrderBy(x => x).Distinct();
            if (!a.SequenceEqual(b)) { Check(false, "yer tutucu uyuşmuyor: " + k); bad++; }
        }
        Check(bad == 0, "bütün çeviriler dolu ve tutarlı");
        var unused = Loc.Keys.Where(k => !used.Contains(k)).OrderBy(k => k).ToList();
        if (unused.Count > 0) Console.WriteLine("  (bilgi) kodda geçmeyen anahtarlar: " + string.Join(", ", unused));
        Console.WriteLine($"  {Loc.Count} anahtar, {used.Count} kullanılıyor");
    }

    static void TestFormatting()
    {
        Loc.SetLanguage(Lang.Tr);
        Check(Loc.Money(52000) == "52.000 ₺", "TR para: " + Loc.Money(52000));
        Check(Loc.Number(12.5f) == "12,5", "TR ondalık: " + Loc.Number(12.5f));
        Check(Loc.T("log.dayjob", Loc.M(900)) == "Komşunun tarlasında gündelik çalıştın: +900 ₺.", "TR mesaj");
        Check(Loc.T("toast.bought", Loc.K("breed.cow.holstein")) == "Holstein çiftliğe geldi.", "iç içe anahtar");
        Loc.SetLanguage(Lang.En);
        Check(Loc.Money(1234567) == "1,234,567 ₺", "EN para: " + Loc.Money(1234567));
        Check(Loc.Number(3.25f, 2) == "3.25", "EN 2 ondalık");
        Check(Loc.T("date.full", "5", Loc.K("month.may")) == "May 5", "EN tarih sırası");
        Check(Loc.T("does.not.exist") == "does.not.exist", "eksik anahtar kendini döndürür");
        Loc.SetLanguage(Lang.Tr);
        Check(Loc.Money(-1500.4f) == "-1.500 ₺", "negatif para");
    }

    static void TestSaveRoundTrip()
    {
        var s = Simulation.NewGame(99);
        var sim = new Simulation(s);
        s.money = 500000; s.today.market = true; s.feed = 300;
        sim.BuyAnimal("cow.holstein", false); sim.BuyAnimal("sheep.sakiz", true); sim.BuyAnimal("chicken.atak", false);
        for (int i = 0; i < 20; i++) { s.today.fed = true; s.today.milked = true; sim.EndDay(); }
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var json = JsonSerializer.Serialize(s, opts);
        var back = JsonSerializer.Deserialize<GameState>(json, opts);
        new Simulation(back).Repair();
        Check(back.day == s.day && Math.Abs(back.money - s.money) < 0.01f && back.animals.Count == s.animals.Count, "durum korunuyor");
        Check(back.rng.s0 == s.rng.s0 && back.rng.s3 == s.rng.s3, "RNG durumu korunuyor");
        // Aynı kayıttan devam eden iki oyun aynı sonucu vermeli
        var c1 = JsonSerializer.Deserialize<GameState>(json, opts); var c2 = JsonSerializer.Deserialize<GameState>(json, opts);
        var s1 = new Simulation(c1); var s2 = new Simulation(c2);
        for (int i = 0; i < 50; i++) { c1.today.fed = c2.today.fed = true; s1.EndDay(); s2.EndDay(); }
        Check(JsonSerializer.Serialize(c1, opts) == JsonSerializer.Serialize(c2, opts), "deterministik devam");
        // Bozuk kayıt onarımı
        var broken = JsonSerializer.Deserialize<GameState>(json, opts);
        broken.prices.mult = null; broken.animals.Add(null); broken.animals.Add(new AnimalState { breed = "yok" }); broken.barnLevel = 99; broken.morale = 500;
        new Simulation(broken).Repair();
        Check(broken.prices.mult.Length == 5 && broken.animals.All(a => a != null && Defs.Breed(a.breed) != null) && broken.barnLevel == Defs.Barn.Length - 1 && broken.morale == 100, "bozuk kayıt onarılıyor");
    }

    static void TestFirstCowScenario()
    {
        var s = Simulation.NewGame(1);
        var sim = new Simulation(s);
        Check(s.animals.Count == 0 && Math.Abs(s.money - Defs.StartMoney) < 0.01f, "boş başlangıç");
        Check(sim.BuyAnimal("cow.yerli", false).Key == "err.needmarket", "pazarsız inek alınamaz");
        Check(!sim.CanTakeLoans, "ineksiz kredi yok");
        Check(sim.BuyAnimal("dog.sokak", false).Ok, "sokak köpeği her gün sahiplenilir");
        int guard = 0;
        while (sim.Count(Species.Cow) == 0 && guard++ < 200)
        {
            if (s.today.jobAvailable) sim.DoTask(FarmTask.DayJob);
            if (sim.MarketDay && s.money >= sim.BuyPrice(Defs.Breed("cow.yerli"), false) + sim.TransportFee(Species.Cow) && !s.today.market)
            {
                var r = sim.GoMarket();
                if (r.Ok) sim.BuyAnimal("cow.yerli", false);
            }
            if (sim.Count(Species.Cow) == 0) sim.EndDay();
        }
        Check(sim.Count(Species.Cow) == 1, "ilk inek alındı (gün " + s.day + ")");
        Check(s.GoalDone("firstCow"), "hedef işlendi");
        Check(s.day == 1, "ilk inek taşınma günü alınabilir (gün " + s.day + ")");
        var cow = s.animals.First(a => a.Sp == Species.Cow);
        Check(cow.tag.StartsWith("TR") && cow.tag.Length == 12, "küpe numarası: " + cow.tag);
        Check(Simulation.IsMilking(cow), "alınan inek sağmal");
        // Bir gün sağ ve sat
        sim.EndDay();
        s.money += 2000; cow.sick = "";
        Check(sim.BuyFeed(50).Ok, "yem alındı");
        sim.DoTask(FarmTask.Feed);
        var milk = sim.DoTask(FarmTask.Milk);
        float before = s.money;
        var rep = sim.EndDay();
        Check(milk.Ok && rep.Milk.Count == 1 && rep.Milk[0].Litres > 3 && rep.MilkMoney > 50, "süt mandıraya satıldı: " + (rep.Milk.Count > 0 ? rep.Milk[0].Litres.ToString("0.0") : "-") + " lt");
        Check(rep.FeedUsed > 0, "yem harcandı");
    }

    static void TestRules()
    {
        var s = Simulation.NewGame(5); var sim = new Simulation(s);
        s.money = 2_000_000; s.today.market = true;
        // Ahır kapasitesi: harap ahır 4 birim = 2 inek
        Check(sim.BuyAnimal("cow.yerli", false).Ok && sim.BuyAnimal("cow.yerli", false).Ok, "2 inek sığar");
        Check(sim.BuyAnimal("cow.yerli", false).Key == "err.barnfull", "3. inek sığmaz");
        Check(sim.Upgrade(UpgradeKind.Barn, null).Ok && sim.BuyAnimal("cow.holstein", false).Ok, "ahır büyüyünce sığar");
        // Kümes
        for (int i = 0; i < 6; i++) sim.BuyAnimal("chicken.koy", false);
        Check(sim.BuyAnimal("chicken.koy", false).Key == "err.coopfull", "eski kümes 6 tavuk");
        // Köpek sınırı
        for (int i = 0; i < 3; i++) sim.BuyAnimal("dog.sokak", false);
        Check(sim.BuyAnimal("dog.kangal", false).Key == "err.toomanydogs", "en fazla 3 köpek");
        // Koç yalnızca koyunda
        Check(!sim.BuyAnimal("cow.yerli", true).Ok, "inekte erkek alım yok");
        // Ekipman önkoşulu
        Check(sim.Upgrade(UpgradeKind.Equipment, "silo").Key == "err.requires", "silo için depo gerek");
        Check(sim.Upgrade(UpgradeKind.Equipment, "store").Ok && sim.Upgrade(UpgradeKind.Equipment, "silo").Ok, "depo + silo");
        Check(sim.FeedCapacity == 10000, "yem kapasitesi 10.000");
        Check(sim.Upgrade(UpgradeKind.Equipment, "store").Key == "err.owned", "aynı ekipman iki kez alınmaz");
        // Kredi
        Check(sim.TakeLoan(0).Ok && sim.TakeLoan(1).Key == "err.loanactive", "aynı anda tek kredi");
        Check(s.loan.installment == Simulation.LoanInstallment(50000) && s.loan.remaining == 65000, "kredi taksiti");
        Check(sim.PayLoan().Ok && !s.loan.active, "kredi erken kapanır");
        // Üreme
        var cow = s.animals.First(a => a.Sp == Species.Cow && a.female);
        cow.lact = 10;
        Check(sim.Breed(cow.id).Key == "err.postpartum", "doğum sonrası bekleme");
        cow.lact = 100;
        var br = sim.Breed(cow.id);
        Check(br.Ok ? cow.preg == 280 : cow.tryDay == s.day, "tohumlama sonucu tutarlı");
        if (!br.Ok) Check(sim.Breed(cow.id).Key == "err.heatwait", "21 gün bekleme");
        // Doğum
        cow.preg = 1; cow.health = 100; int before = s.animals.Count;
        s.today.fed = true; s.feed = 5000;
        var rep = sim.EndDay();
        Check(s.animals.Count >= before + 1 - rep.Events.Count(e => e.key.StartsWith("ev.died") || e.key == "ev.fox" || e.key == "ev.fox.nodog" || e.key == "ev.wolf") && cow.lact == 0 && cow.preg == 0, "doğum: yavru ve yeniden sağmal");
        var calf = s.animals.Where(a => a.Sp == Species.Cow && a.age <= 1).ToList();
        Check(calf.Count == 1 && calf[0].health == 90 && Simulation.Units(calf[0]) == 1, "buzağı yarım birim");
        Check(s.firstCalf && s.GoalDone("firstCalf"), "ilk buzağı hedefi");
        // Pazar günü dışı
        var s2 = Simulation.NewGame(3); var sim2 = new Simulation(s2);
        Check(sim2.MarketDay, "taşınma günü pazar var");
        sim2.EndDay();
        Check(sim2.Today.Weekday == 1 && sim2.MarketDay, "pazar her gün açık");
        sim2.EndDay();
        Check(sim2.Today.Weekday == 2 && sim2.GoMarket().Ok && s2.energy == s2.energyMax - 3, "Çarşamba pazar, 3 enerji");
        Check(sim2.GoMarket().Key == "task.done", "pazara günde bir kez");
        // Satış fiyatı pazarda daha yüksek
        s.today.market = false; var any = s.animals.First(a => a.Sp == Species.Cow);
        float dealer = sim.SaleOffer(any); s.today.market = true; float market = sim.SaleOffer(any);
        Check(market > dealer, "pazar fiyatı celepten yüksek");
        // Enerji yetmezse iş yapılamaz
        s.energy = 0;
        Check(sim.DoTask(FarmTask.CleanCoop).Key == "err.energy", "enerji kontrolü");
        // İflas
        var s3 = Simulation.NewGame(8); var sim3 = new Simulation(s3);
        s3.money = -19000; for (int i = 0; i < 40 && !s3.gameOver; i++) sim3.EndDay();
        Check(s3.gameOver && s3.gameOverKey == "over.bankrupt", "iflas");
        Check(sim3.DoTask(FarmTask.CleanBarn).Key == "err.gameover", "oyun bitince işlem yok");
    }

    // Rastgele ama mantıklı davranan bot: binlerce gün oyna, değişmezleri kontrol et.
    static void TestFuzz()
    {
        int exceptions = 0, invariantFails = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            var s = Simulation.NewGame(seed); var sim = new Simulation(s);
            var rnd = new Random(seed * 31);
            for (int day = 0; day < 1500 && !s.gameOver; day++)
            {
                try
                {
                    RandomActions(sim, rnd);
                    sim.EndDay();
                    Orders.Settle(sim); Quests.Advance(sim);
                    if (!Invariants(sim, out var why)) { invariantFails++; if (invariantFails < 5) Console.WriteLine($"  seed {seed} gün {s.day}: {why}"); break; }
                }
                catch (Exception e) { exceptions++; if (exceptions < 3) Console.WriteLine($"  seed {seed}: {e}"); break; }
            }
        }
        Check(exceptions == 0, "istisna yok");
        Check(invariantFails == 0, "değişmezler korunuyor");
    }

    static void RandomActions(Simulation sim, Random rnd)
    {
        var s = sim.S;
        for (int k = 0; k < 12; k++)
        {
            switch (rnd.Next(22))
            {
                case 0: case 1: case 2: case 3: case 4: case 5: sim.DoTask((FarmTask)rnd.Next(6)); break;
                case 6: sim.GoMarket(); break;
                case 7: case 8: { var b = Defs.Breeds[rnd.Next(Defs.Breeds.Length)]; sim.BuyAnimal(b.Id, b.Species == Species.Sheep && rnd.Next(4) == 0); break; }
                case 9: if (s.animals.Count > 0 && rnd.Next(3) == 0) sim.SellAnimal(s.animals[rnd.Next(s.animals.Count)].id); break;
                case 10: sim.BuyFeed(new[] { 50, 250, 1000 }[rnd.Next(3)]); break;
                case 11: sim.Vet(s.animals.Select(a => a.id).ToList()); break;
                case 12: sim.Vaccinate(s.animals.Select(a => a.id).ToList()); break;
                case 13: if (s.animals.Count > 0) sim.Breed(s.animals[rnd.Next(s.animals.Count)].id); break;
                case 14: sim.SellEggsShop(); break;
                case 15: sim.SellEggsBazaar(); sim.SellGooseEggsMarket(); break;
                case 16: sim.Upgrade((UpgradeKind)rnd.Next(4), new[] { "milker", "store", "tank", "silo", "moto", "pickup", "tractor" }[rnd.Next(7)]); break;
                case 17: sim.TakeLoan(rnd.Next(3)); break;
                case 18: sim.PayLoan(); break;
                case 19: sim.SetWifeTask((WifeTask)rnd.Next(3)); break;
                case 20: sim.SetKidsHelp(rnd.Next(2) == 0); break;
                case 21: { var p = s.animals.Where(Simulation.IsPoultry).ToList(); if (p.Count > 0) { var a = p[rnd.Next(p.Count)]; sim.SellPoultry(a.Sp, a.breed, 1 + rnd.Next(5)); } break; }
            }
        }
    }

    static bool Invariants(Simulation sim, out string why)
    {
        var s = sim.S;
        why = null;
        if (float.IsNaN(s.money) || float.IsInfinity(s.money)) { why = "para NaN"; return false; }
        if (s.feed < -0.001f || s.feed > sim.FeedCapacity + 0.01f) { why = "yem sınır dışı " + s.feed; return false; }
        if (s.eggs < 0 || s.gooseEggs < 0) { why = "negatif yumurta"; return false; }
        if (s.morale < 0 || s.morale > 100) { why = "moral sınır dışı"; return false; }
        if (s.energy < 0 || s.energy > s.energyMax) { why = "enerji sınır dışı"; return false; }
        if (s.hygBarn < 0 || s.hygBarn > 100 || s.hygCoop < 0 || s.hygCoop > 100) { why = "hijyen sınır dışı"; return false; }
        var ids = new HashSet<int>();
        foreach (var a in s.animals)
        {
            if (!ids.Add(a.id)) { why = "tekrarlanan id"; return false; }
            if (a.health <= 0 || a.health > 100) { why = "sağlık sınır dışı " + a.health; return false; }
            if (Defs.Breed(a.breed) == null) { why = "geçersiz ırk"; return false; }
            if (a.preg < 0) { why = "negatif gebelik"; return false; }
            if (!Simulation.IsRuminant(a) && (a.preg != 0 || a.lact != -1)) { why = "kanatlı/köpek gebe/sağmal"; return false; }
            if (Simulation.IsRuminant(a) && !a.female && (a.preg != 0 || a.lact != -1)) { why = "erkek gebe/sağmal"; return false; }
            if (float.IsNaN(sim.Value(a)) || sim.Value(a) < 0) { why = "değer geçersiz"; return false; }
        }
        if (s.loan.active && (s.loan.months <= 0 || s.loan.remaining <= 0)) { why = "kredi durumu"; return false; }
        if (s.log.Count > 120) { why = "defter sınırı"; return false; }
        if (s.log.Any(l => !Loc.Has(l.key))) { why = "defterde çevrilmemiş anahtar: " + s.log.First(l => !Loc.Has(l.key)).key; return false; }
        if (s.gameOver && !Loc.Has(s.gameOverKey)) { why = "oyun sonu anahtarı"; return false; }
        return true;
    }

    // Akıllı bot ile zorluk ölçümü (bilgi amaçlı, test başarısızlığı üretmez)
    static void BalanceReport()
    {
        var quests = new List<int>();
        var firstCowDays = new List<int>(); int bankrupt = 0, familyLeft = 0, survivedYear = 0; var moneyY1 = new List<float>(); var herdY1 = new List<int>();
        const int N = 200;
        for (int seed = 1000; seed < 1000 + N; seed++)
        {
            var s = Simulation.NewGame(seed); var sim = new Simulation(s);
            int firstCow = 0;
            while (s.day <= 365 && !s.gameOver)
            {
                SmartBot(sim);
                Orders.Settle(sim); Quests.Advance(sim);
                if (firstCow == 0 && sim.Count(Species.Cow) > 0) firstCow = s.day;
                sim.EndDay();
                Orders.Settle(sim); Quests.Advance(sim);
            }
            if (firstCow > 0) firstCowDays.Add(firstCow);
            if (s.gameOver) { if (s.gameOverKey == "over.bankrupt") bankrupt++; else familyLeft++;
                if (Environment.GetEnvironmentVariable("DK_DEBUG") == "1" && bankrupt + familyLeft <= 8)
                    Console.WriteLine($"   bitiş gün {s.day} {s.gameOverKey} para {s.money:0} inek {sim.Count(Species.Cow)} hayvan {s.animals.Count} eş {(WifeTask)s.wifeTask} son: {string.Join(" | ", s.log.Take(6).Select(l => l.key))}"); }
            else { survivedYear++; moneyY1.Add(s.money + sim.HerdValue()); herdY1.Add(s.animals.Count); quests.Add(s.questIndex); }
        }
        firstCowDays.Sort(); moneyY1.Sort();
        Console.WriteLine($"  Akıllı bot, {N} oyun, 1. yıl:");
        Console.WriteLine($"   ilk inek günü (medyan): {(firstCowDays.Count > 0 ? firstCowDays[firstCowDays.Count / 2] : -1)}");
        Console.WriteLine($"   yılı tamamlayan: {survivedYear}  iflas: {bankrupt}  aile dağıldı: {familyLeft}");
        if (quests.Count > 0) Console.WriteLine($"   yıl sonu görev ilerlemesi (medyan): {quests.OrderBy(x => x).ElementAt(quests.Count / 2)} / {Quests.All.Length}");
        if (moneyY1.Count > 0) Console.WriteLine($"   yıl sonu servet (para+hayvan) medyan: {moneyY1[moneyY1.Count / 2]:0}  sürü medyan: {herdY1.OrderBy(x => x).ElementAt(herdY1.Count / 2)}");
    }

    // Makul bir oyuncu gibi davranır: işi yap, yem al, pazarda büyü.
    static void SmartBot(Simulation sim)
    {
        var s = sim.S;
        if (s.day == 1) sim.SetWifeTask(WifeTask.Work);
        if (s.morale < 45) sim.SetWifeTask(WifeTask.Home);
        else if (s.morale > 65) sim.SetWifeTask(WifeTask.Work);
        if (s.animals.Count > 0 && sim.FeedDaysLeft() < 6) sim.BuyFeed(sim.FeedCapacity);
        sim.Vet(s.animals.Where(a => a.IsSick).Select(a => a.id).ToList());
        if (s.money > 15000) sim.Vaccinate(s.animals.Select(a => a.id).ToList());
        if (sim.GrazingOpen) sim.DoTask(FarmTask.Graze);
        sim.DoTask(FarmTask.Feed);
        sim.DoTask(FarmTask.Milk);
        if (s.hygBarn < 55) sim.DoTask(FarmTask.CleanBarn);
        if (s.hygCoop < 50) sim.DoTask(FarmTask.CleanCoop);
        foreach (var a in s.animals.ToList()) if (sim.CanBreed(a) && sim.BreedBlocker(a) == null && a.lact > 60) sim.Breed(a.id);
        if (sim.MarketDay && sim.MarketBlocker() == null && (s.money > 60000 || s.eggs > 40)) sim.GoMarket();
        if (s.today.market)
        {
            var cow = Defs.Breed(s.money > 120000 ? "cow.dak" : "cow.yerli");
            if (s.money - (sim.BuyPrice(cow, false) + 1500) > (sim.Count(Species.Cow) == 0 ? 4000 : 20000)) sim.BuyAnimal(cow.Id, false);
            while (sim.Count(Species.Chicken) < 6 && s.money > 15000 && sim.BuyAnimal("chicken.atak", false).Ok) { }
            sim.SellEggsBazaar();
        }
        if (sim.Count(Species.Dog) == 0 && sim.Count(Species.Chicken) > 0) sim.BuyAnimal("dog.sokak", false);
        if (s.eggs > 60 && !s.today.market) sim.SellEggsShop();
        if (s.barnLevel == 0 && s.money > 50000 && sim.Count(Species.Cow) >= 2) sim.Upgrade(UpgradeKind.Barn, null);
        if (!s.HasEquipment("store") && s.money > 40000 && sim.Count(Species.Cow) >= 1) sim.Upgrade(UpgradeKind.Equipment, "store");
        if (s.energy >= Defs.DayJobEnergy) sim.DoTask(FarmTask.DayJob);
    }
}
