// Komşu siparişleri: her gün 3 küçük iş, her biri para ödülü verir. Oyuncunun her gün yapacak
// anlamlı bir şeyi olsun, "uyu-uyan" döngüsüne dönmesin. Metinler: order.<id>, npc.<giver>.
using System;
using System.Collections.Generic;

namespace DededenKalma.Core
{
    public sealed class OrderDef
    {
        public string Id;
        public Spot Target;
        public int Reward;
        public Func<Simulation, bool> Available;
        public Func<Simulation, bool> Done;
    }

    public static class Orders
    {
        public const int PerDay = 3;
        static readonly string[] Givers = { "muhtar", "hasan", "fatma", "omer", "imam", "ayse" };

        public static readonly OrderDef[] All =
        {
            new OrderDef { Id = "feed",  Target = Spot.Barn,    Reward = 220, Available = s => s.S.animals.Count > 0,              Done = s => s.S.today.fed },
            new OrderDef { Id = "milk",  Target = Spot.Barn,    Reward = 260, Available = s => s.MilkingCount() > 0,               Done = s => s.S.today.milked },
            new OrderDef { Id = "barn",  Target = Spot.Barn,    Reward = 200, Available = s => s.HasRuminants(),                   Done = s => s.S.today.cleanBarn },
            new OrderDef { Id = "coop",  Target = Spot.Coop,    Reward = 180, Available = s => s.Count(Species.Chicken) + s.Count(Species.Goose) > 0, Done = s => s.S.today.cleanCoop },
            new OrderDef { Id = "graze", Target = Spot.Pasture, Reward = 220, Available = s => s.HasRuminants() && s.GrazingOpen,  Done = s => s.S.today.grazed },
            new OrderDef { Id = "job",   Target = Spot.Road,    Reward = 150, Available = s => s.S.today.jobAvailable,             Done = s => s.S.today.worked },
            new OrderDef { Id = "eggs",  Target = Spot.Coop,    Reward = 150, Available = s => s.Count(Species.Chicken) + s.Count(Species.Goose) > 0, Done = s => s.S.today.eggsSold },
            new OrderDef { Id = "feedbuy", Target = Spot.Shed,  Reward = 120, Available = s => s.S.animals.Count > 0,              Done = s => s.S.today.feedBought },
            new OrderDef { Id = "market", Target = Spot.Road,   Reward = 120, Available = s => true,                               Done = s => s.S.today.market },
        };

        public static OrderDef Def(int i) => i >= 0 && i < All.Length ? All[i] : null;

        /// <summary>Bugünün siparişleri yoksa seçer (en az 3 uygun iş olunca). Ödül ilk ayda tam, sonra biraz düşer.</summary>
        public static void Ensure(Simulation sim)
        {
            var t = sim.S.today;
            if (t.orders != null && t.orders.Length > 0) return;
            var pool = new List<int>();
            for (int i = 0; i < All.Length; i++) if (All[i].Available(sim) && !All[i].Done(sim)) pool.Add(i);
            if (pool.Count < PerDay) return;
            int n = PerDay;
            t.orders = new int[n]; t.ordersPaid = new bool[n]; t.orderGivers = new int[n];
            for (int k = 0; k < n; k++)
            {
                int j = sim.R.RangeInt(0, pool.Count - 1);
                t.orders[k] = pool[j]; pool.RemoveAt(j);
                t.orderGivers[k] = sim.R.RangeInt(0, Givers.Length - 1);
            }
        }

        public static int Reward(Simulation sim, int k) =>
            (int)Math.Round(All[sim.S.today.orders[k]].Reward * (sim.S.day <= 30 ? 1f : 0.7f) / 10f) * 10;

        public static string Giver(GameState s, int k) => "npc." + Givers[s.today.orderGivers[k] % Givers.Length];

        /// <summary>Yapılmış siparişlerin parasını öder. Ödenen sipariş sayısını döndürür.</summary>
        public static int Settle(Simulation sim)
        {
            Ensure(sim);
            var t = sim.S.today;
            if (t.orders == null) return 0;
            int paid = 0;
            for (int k = 0; k < t.orders.Length; k++)
            {
                if (t.ordersPaid[k] || !All[t.orders[k]].Done(sim)) continue;
                t.ordersPaid[k] = true;
                int r = Reward(sim, k);
                sim.S.money += r;
                sim.S.statOrders++;
                sim.Log(1, "log.order", Loc.K(Giver(sim.S, k)), Loc.K("order." + All[t.orders[k]].Id), Loc.M(r));
                paid += r;
            }
            return paid;
        }
    }
}
