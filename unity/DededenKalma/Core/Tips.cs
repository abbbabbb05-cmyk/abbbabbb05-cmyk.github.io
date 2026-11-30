// Öğretici kartlar: oyunda bir şey ilk kez olduğunda (ilk inek, ilk hastalık, kış, yeni araç...) bir kez gösterilir.
// Metinler strings.txt'te: tip.<ad>.title ve tip.<ad>.body (satırlar \n ile ayrılır).
using System;
using System.Collections.Generic;

namespace DededenKalma.Core
{
    public sealed class TipDef
    {
        public string Id;
        public string Icon;                     // Resources/Art/UI veya Animals altındaki görsel yolu
        public Func<Simulation, bool> When;
    }

    public static class Tips
    {
        static bool Any(Simulation s, Func<AnimalState, bool> f) { foreach (var a in s.S.animals) if (f(a)) return true; return false; }

        // Sıra önemli: aynı anda birden fazla koşul sağlanırsa listede önce olan gösterilir.
        public static readonly TipDef[] All =
        {
            new TipDef { Id = "welcome", Icon = "UI/ikon_family", When = s => s.S.introSeen && s.S.day == 1 },
            new TipDef { Id = "market", Icon = "UI/ikon_market", When = s => s.S.today.market },
            new TipDef { Id = "firstcow", Icon = "Animals/inek_yerlikara", When = s => s.Count(Species.Cow) >= 1 },
            new TipDef { Id = "feed", Icon = "UI/ikon_feed", When = s => s.S.animals.Count > 0 && s.S.feed < 1f },
            new TipDef { Id = "chicken", Icon = "Animals/tavuk_koy", When = s => s.Count(Species.Chicken) >= 1 },
            new TipDef { Id = "sheep", Icon = "Animals/koyun_akkaraman", When = s => s.Count(Species.Sheep) >= 1 },
            new TipDef { Id = "goose", Icon = "Animals/kaz_yerli", When = s => s.Count(Species.Goose) >= 1 },
            new TipDef { Id = "dog", Icon = "Animals/kopek_kangal", When = s => s.Count(Species.Dog) >= 1 },
            new TipDef { Id = "sick", Icon = "UI/ikon_vet", When = s => Any(s, a => a.IsSick) },
            new TipDef { Id = "pregnant", Icon = "UI/ikon_morale", When = s => Any(s, a => a.preg > 0) },
            new TipDef { Id = "dry", Icon = "UI/ikon_milk", When = s => Any(s, a => Simulation.IsRuminant(a) && a.female && Simulation.IsAdult(a) && a.lact < 0 && a.preg <= 0) },
            new TipDef { Id = "newborn", Icon = "UI/ikon_animals", When = s => Any(s, a => Simulation.IsRuminant(a) && !Simulation.IsAdult(a)) },
            new TipDef { Id = "bills", Icon = "UI/ikon_money", When = s => s.S.day >= 27 },
            new TipDef { Id = "morale", Icon = "UI/ikon_morale", When = s => s.S.morale < 45f },
            new TipDef { Id = "wifework", Icon = "UI/ikon_family", When = s => (WifeTask)s.S.wifeTask == WifeTask.Work },
            new TipDef { Id = "loan", Icon = "UI/ikon_money", When = s => s.S.loan.active },
            new TipDef { Id = "winter", Icon = "UI/ikon_snow", When = s => s.Season == Season.Winter },
            new TipDef { Id = "grazing", Icon = "UI/ikon_hay", When = s => s.GrazingOpen && s.HasRuminants() },
            new TipDef { Id = "barn", Icon = "UI/ikon_build", When = s => s.S.barnLevel >= 1 },
            new TipDef { Id = "coop", Icon = "UI/ikon_build", When = s => s.S.coopLevel >= 1 },
            new TipDef { Id = "store", Icon = "UI/ikon_feed", When = s => s.S.HasEquipment("store") },
            new TipDef { Id = "milker", Icon = "UI/ikon_milk", When = s => s.S.HasEquipment("milker") },
            new TipDef { Id = "tank", Icon = "UI/ikon_milk", When = s => s.S.HasEquipment("tank") },
            new TipDef { Id = "moto", Icon = "Props/motor", When = s => s.S.HasVehicle("moto") },
            new TipDef { Id = "pickup", Icon = "Props/pikap", When = s => s.S.HasVehicle("pickup") },
            new TipDef { Id = "tractor", Icon = "Props/traktor", When = s => s.S.HasVehicle("tractor") },
            new TipDef { Id = "kurban", Icon = "Animals/koyun_akkaraman", When = s => s.KurbanSeason && s.HasRuminants() },
        };

        /// <summary>Gösterilmemiş ve koşulu sağlanan ilk kart (yoksa null).</summary>
        public static TipDef Next(Simulation sim)
        {
            if (sim.S.gameOver) return null;
            var seen = sim.S.tipsSeen;
            foreach (var t in All)
                if (!seen.Contains(t.Id) && t.When(sim)) return t;
            return null;
        }

        public static void MarkSeen(GameState s, string id) { if (!s.tipsSeen.Contains(id)) s.tipsSeen.Add(id); }

        public static IEnumerable<string> Keys()
        {
            foreach (var t in All) { yield return "tip." + t.Id + ".title"; yield return "tip." + t.Id + ".body"; }
        }
    }
}
