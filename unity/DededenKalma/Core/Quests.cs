// Görev zinciri: oyuncuya her an tek ve net bir hedef verir (sol üstte görünür, sarı ok yerini gösterir).
// Görev tamamlanınca küçük bir ödül verilir ve sıradakine geçilir. Metinler: quest.<id> ve quest.<id>.desc.
using System;

namespace DededenKalma.Core
{
    public sealed class QuestDef
    {
        public string Id;
        public Spot? Target;                         // okun göstereceği yer (null: menüden yapılır)
        public string Menu;                          // hedef yoksa açılacak menü: "market", "animals", "build", "family"
        public Func<Simulation, bool> Done;
        public Func<Simulation, float> Progress;     // 0..Max (isteğe bağlı)
        public Func<Simulation, float> Max;
        public int RewardMoney;
        public int RewardMorale;
        public string Act;                           // yerine gidince parlayan düğme: "task:Feed", "market", "feed", "dog", "eggs", "sleep", "buy:<ırk>"
    }

    /// <summary>Dünyadaki dokunulabilir yerler (Runtime'daki görünümle aynı sıra).</summary>
    public enum Spot { House, Barn, Coop, Shed, Road, Pasture, DogHouse, Field, Info }

    public static class Quests
    {
        public static readonly QuestDef[] All =
        {
            new QuestDef { Id = "market", Target = Spot.Road, Act = "market", Done = s => s.S.today.market || s.Count(Species.Cow) > 0 },
            new QuestDef { Id = "buycow", Menu = "market", Act = "buy:cow.yerli", Done = s => s.Count(Species.Cow) >= 1, RewardMoney = 500, RewardMorale = 5 },
            new QuestDef { Id = "buyfeed", Target = Spot.Shed, Act = "feed", Done = s => s.S.statFeedOrders >= 1, RewardMoney = 300 },
            new QuestDef { Id = "feed", Target = Spot.Barn, Act = "task:Feed", Done = s => s.S.statFed >= 1, RewardMoney = 300 },
            new QuestDef { Id = "milk", Target = Spot.Barn, Act = "task:Milk", Done = s => s.S.statMilked >= 1, RewardMoney = 300 },
            new QuestDef { Id = "clean", Target = Spot.Barn, Act = "task:CleanBarn", Done = s => s.S.statCleanBarn >= 1, RewardMoney = 300, RewardMorale = 2 },
            new QuestDef { Id = "order1", Menu = "orders", Done = s => s.S.statOrders >= 1, RewardMoney = 400 },
            new QuestDef { Id = "dog", Target = Spot.DogHouse, Act = "dog", Done = s => s.Count(Species.Dog) >= 1, RewardMoney = 200 },
            new QuestDef { Id = "chickens", Menu = "market", Act = "buy:chicken.koy", Done = s => s.Count(Species.Chicken) >= 3,
                           Progress = s => s.Count(Species.Chicken), Max = s => 3, RewardMoney = 500 },
            new QuestDef { Id = "sleep", Target = Spot.House, Act = "sleep", Done = s => s.S.day >= 2, RewardMoney = 300 },
            new QuestDef { Id = "dayjob", Target = Spot.Road, Act = "task:DayJob", Done = s => s.S.statDayJobs >= 1, RewardMoney = 300 },
            new QuestDef { Id = "orders3", Menu = "orders", Done = s => s.S.statOrders >= 4,
                           Progress = s => Math.Min(4, s.S.statOrders), Max = s => 4, RewardMoney = 600 },
            new QuestDef { Id = "eggs", Target = Spot.Coop, Act = "eggs", Done = s => s.S.statEggsSold >= 1, RewardMoney = 300 },
            new QuestDef { Id = "vaccinate", Menu = "animals", Done = s => s.S.statVaccinated >= 1, RewardMoney = 400 },
            new QuestDef { Id = "graze", Target = Spot.Pasture, Act = "task:Graze", Done = s => s.S.statGrazed >= 1 || !s.GrazingOpen && s.S.day > 40, RewardMoney = 300 },
            new QuestDef { Id = "barn", Menu = "build", Done = s => s.S.barnLevel >= 1, RewardMorale = 5 },
            new QuestDef { Id = "cows2", Menu = "market", Done = s => s.Count(Species.Cow) >= 2,
                           Progress = s => s.Count(Species.Cow), Max = s => 2, RewardMoney = 1000 },
            new QuestDef { Id = "breed", Menu = "animals", Done = s => s.S.statPregnancies >= 1, RewardMorale = 3 },
            new QuestDef { Id = "store", Menu = "build", Done = s => s.S.HasEquipment("store"), RewardMoney = 1000 },
            new QuestDef { Id = "sheep", Menu = "market", Done = s => s.Count(Species.Sheep) >= 2,
                           Progress = s => s.Count(Species.Sheep), Max = s => 2, RewardMoney = 800 },
            new QuestDef { Id = "birth", Target = Spot.Barn, Done = s => s.S.firstCalf || s.S.firstLamb, RewardMorale = 5 },
            new QuestDef { Id = "milker", Menu = "build", Done = s => s.S.HasEquipment("milker"), RewardMoney = 1500 },
            new QuestDef { Id = "cows3", Menu = "market", Done = s => s.CountAdultFemaleCows() >= 3,
                           Progress = s => s.CountAdultFemaleCows(), Max = s => 3, RewardMoney = 2000 },
            new QuestDef { Id = "moto", Menu = "build", Done = s => s.S.HasVehicle("moto"), RewardMorale = 4 },
            new QuestDef { Id = "winter", Target = Spot.Shed, Done = s => s.S.day > 365, Progress = s => Math.Min(365, s.S.day), Max = s => 365, RewardMoney = 5000 },
            new QuestDef { Id = "pickup", Menu = "build", Done = s => s.S.HasVehicle("pickup"), RewardMorale = 5 },
            new QuestDef { Id = "tractor", Menu = "build", Done = s => s.S.HasVehicle("tractor"), RewardMorale = 8 },
        };

        /// <summary>Görevin şu an gidilecek yeri: pazar görevi ama bugün pazara gidilmediyse önce tabela; sipariş görevinde ilk açık sipariş.</summary>
        public static Spot? TargetOf(Simulation sim, QuestDef q)
        {
            if (q == null) return null;
            if (q.Menu == "market" && !sim.S.today.market) return Spot.Road;
            if (q.Menu == "orders")
            {
                var o = FirstOpenOrder(sim);
                return o != null ? o.Target : (Spot?)null;
            }
            return q.Target;
        }

        /// <summary>Yerine varınca parlayacak düğme.</summary>
        public static string ActOf(Simulation sim, QuestDef q)
        {
            if (q == null) return null;
            if (q.Menu == "market" && !sim.S.today.market) return "market";
            if (q.Menu == "orders")
            {
                var o = FirstOpenOrder(sim);
                return o == null ? null : o.Id == "job" ? "task:DayJob" : o.Id == "feed" ? "task:Feed" : o.Id == "milk" ? "task:Milk" :
                    o.Id == "barn" ? "task:CleanBarn" : o.Id == "coop" ? "task:CleanCoop" : o.Id == "graze" ? "task:Graze" : o.Id == "feedbuy" ? "feed" : o.Id;
            }
            return q.Act;
        }

        static OrderDef FirstOpenOrder(Simulation sim)
        {
            var t = sim.S.today;
            if (t.orders == null) return null;
            for (int k = 0; k < t.orders.Length; k++)
            {
                var o = Orders.Def(t.orders[k]);
                if (o != null && !t.ordersPaid[k] && !o.Done(sim) && o.Available(sim)) return o;
            }
            return null;
        }

        public static QuestDef Current(GameState s) => s.questIndex >= 0 && s.questIndex < All.Length ? All[s.questIndex] : null;

        /// <summary>Tamamlanan görevleri işler: ödül verir, deftere yazar, sıradakine geçer. Biten görevlerin anahtarlarını döndürür.</summary>
        public static string Advance(Simulation sim)
        {
            string finished = null;
            int guard = 0;
            while (guard++ < All.Length)
            {
                var q = Current(sim.S);
                if (q == null || !q.Done(sim)) break;
                sim.S.money += q.RewardMoney;
                sim.S.morale = Math.Min(100, sim.S.morale + q.RewardMorale);
                if (q.RewardMoney > 0) sim.Log(1, "log.quest.money", Loc.K("quest." + q.Id), Loc.M(q.RewardMoney));
                else sim.Log(1, "log.quest", Loc.K("quest." + q.Id));
                finished = q.Id;
                sim.S.questIndex++;
            }
            return finished;
        }

        public static System.Collections.Generic.IEnumerable<string> Keys()
        {
            foreach (var q in All) { yield return "quest." + q.Id; yield return "quest." + q.Id + ".desc"; }
        }
    }
}
