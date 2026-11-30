// Dededen Kalma — oyun verileri (türler, ırklar, yapılar, araçlar, krediler).
// Bu dosya saf C#'tır; UnityEngine'e bağımlı değildir, bu sayede Unity dışında test edilebilir.
// Bütün görünen metinler yerelleştirme anahtarıdır (Resources/Lang/strings.txt).
using System.Collections.Generic;

namespace DededenKalma.Core
{
    public enum Species { Cow = 0, Sheep = 1, Chicken = 2, Goose = 3, Dog = 4 }
    public enum Place { None = 0, Barn = 1, Coop = 2 }
    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }
    public enum WifeTask { Home = 0, Help = 1, Work = 2 }
    public enum FarmTask { Feed = 0, Graze = 1, Milk = 2, CleanBarn = 3, CleanCoop = 4, DayJob = 5 }
    public enum UpgradeKind { Barn = 0, Coop = 1, Equipment = 2, Vehicle = 3 }

    public sealed class SpeciesDef
    {
        public Species Id;
        public string Key;            // "cow"
        public Place Place;
        public float Units;           // ahır/kümes birimi
        public int AdultAge;          // gün; 0 = yaş kavramı yok (kanatlı/köpek için yetişkin alınır)
        public int Gestation;         // gün
        public int Lactation;         // gün
        public int BreedCost;         // suni tohumlama / koça verme
        public float BreedChance;
        public int VetCost;
        public int VaccineCost;
        public float DiseaseBase;     // günlük temel hastalanma olasılığı
        public int Transport;         // nakliye ücreti (pikap yoksa)
        public int BuyAgeMin, BuyAgeMax;
        public int BuyLactMin, BuyLactMax;
        public string[] Diseases;     // yerelleştirme anahtarları
        public string[] FemaleNames, MaleNames;
        public bool IsRuminant => Id == Species.Cow || Id == Species.Sheep;
        public bool IsPoultry => Id == Species.Chicken || Id == Species.Goose;
    }

    public sealed class BreedDef
    {
        public string Id;             // "cow.yerli"
        public Species Species;
        public int Price;
        public float Feed;            // kg/gün (yetişkin)
        public float Yield;           // süt lt/gün veya yumurta adet/gün
        public float Hardiness;       // dayanıklılık (yüksek = az hastalanır)
        public float TwinChance;
        public float MilkPriceMult = 1f;
        public float YoungValueMult = 1f;
        public float MeatMult = 1f;   // kaz: kış fiyat çarpanı
        public float Guard;           // köpek: tilkiye karşı koruma
        public float WolfGuard;       // köpek: kurda karşı koruma
        public bool AlwaysMale;       // Denizli horozu
        public bool Free;             // sokak köpeği (pazar gerekmez)
        public string NameKey => "breed." + Id;
        public string NoteKey => "breed." + Id + ".note";
    }

    public sealed class BuildingLevel
    {
        public string Key; public int Capacity; public float DirtMult = 1f; public float FoxMult = 1f; public int Price;
    }

    public sealed class ItemDef
    {
        public string Id; public int Price; public string Requires;
        public string NameKey => "item." + Id;
        public string NoteKey => "item." + Id + ".note";
    }

    public sealed class LoanDef { public int Amount; public int MinHerdValue; public bool NeedsCow; public string ConditionKey; }

    public static class Defs
    {
        public const int StartMoney = 70000;
        public const int MonthlyBill = 7500;
        public const int BillElectric = 1400, BillKitchen = 4800, BillSchool = 1300;
        public const int BankruptcyLimit = -20000;
        public const int DayJobPay = 900;
        public const int DayJobEnergy = 5;
        public const int WifeJobPay = 750;
        public const int FeedDelivery = 250;
        public const int BaseFeedCapacity = 500;
        public const int BaseEnergy = 10;
        public const float LoanInterest = 0.30f;
        public const int LoanMonths = 12;
        public const int MaxDogs = 3;
        public const int GrantDayOfYear = 92;     // 1 Haziran
        public const int KurbanBaseDayOfYear = 76; // 1. yıl 16 Mayıs; her yıl 11 gün geri gelir
        public const int KurbanWindow = 20;

        public static readonly SpeciesDef[] Species =
        {
            new SpeciesDef { Id = Core.Species.Cow, Key = "cow", Place = Place.Barn, Units = 2, AdultAge = 450, Gestation = 280, Lactation = 305,
                BreedCost = 1500, BreedChance = 0.60f, VetCost = 1800, VaccineCost = 400, DiseaseBase = 0.006f, Transport = 1500,
                BuyAgeMin = 900, BuyAgeMax = 1800, BuyLactMin = 15, BuyLactMax = 120,
                Diseases = new[] { "disease.fmd", "disease.diarrhea", "disease.lameness", "disease.pneumonia" },
                FemaleNames = new[] { "Sarıkız", "Benekli", "Karakız", "Papatya", "Menekşe", "Nazlı", "Pamuk", "Kınalı", "Zeytin", "Gülizar", "Fındık", "Lale", "Sümbül", "Ceylan", "Maviş", "Yıldız", "Karanfil", "Nergis" },
                MaleNames = new[] { "Tosun", "Karaoğlan", "Kartal", "Cesur", "Duman", "Yiğit", "Boncuk" } },
            new SpeciesDef { Id = Core.Species.Sheep, Key = "sheep", Place = Place.Barn, Units = 1, AdultAge = 240, Gestation = 150, Lactation = 180,
                BreedCost = 500, BreedChance = 0.80f, VetCost = 600, VaccineCost = 120, DiseaseBase = 0.006f, Transport = 300,
                BuyAgeMin = 400, BuyAgeMax = 1100, BuyLactMin = 15, BuyLactMax = 60,
                Diseases = new[] { "disease.sheeppox", "disease.diarrhea", "disease.fmd", "disease.tickfever" },
                FemaleNames = new[] { "Pamuk", "Bulut", "Akça", "Minnoş", "Kınalı", "Topik", "Süzme", "Lokum", "Tarçın", "Ponpon", "Kar" },
                MaleNames = new[] { "Koçero", "Boynuz", "Dağlı", "Karakoç", "Cengiz" } },
            new SpeciesDef { Id = Core.Species.Chicken, Key = "chicken", Place = Place.Coop, Units = 1, VetCost = 150, VaccineCost = 15,
                DiseaseBase = 0.004f, BuyAgeMin = 160, BuyAgeMax = 300,
                Diseases = new[] { "disease.newcastle", "disease.coccidiosis", "disease.cold" },
                FemaleNames = new string[0], MaleNames = new string[0] },
            new SpeciesDef { Id = Core.Species.Goose, Key = "goose", Place = Place.Coop, Units = 2, VetCost = 250, VaccineCost = 25,
                DiseaseBase = 0.003f, BuyAgeMin = 200, BuyAgeMax = 500,
                Diseases = new[] { "disease.diarrhea", "disease.cold" },
                FemaleNames = new string[0], MaleNames = new string[0] },
            new SpeciesDef { Id = Core.Species.Dog, Key = "dog", Place = Place.None, Units = 0, VetCost = 900, VaccineCost = 600,
                DiseaseBase = 0.002f, BuyAgeMin = 300, BuyAgeMax = 900,
                Diseases = new[] { "disease.parasite", "disease.diarrhea" },
                FemaleNames = new[] { "Paşa", "Aslan", "Çomar", "Kont", "Duman", "Zorba", "Sultan", "Tarzan" },
                MaleNames = new[] { "Paşa", "Aslan", "Çomar", "Kont", "Duman", "Zorba", "Sultan", "Tarzan" } },
        };

        public static readonly BreedDef[] Breeds =
        {
            new BreedDef { Id = "cow.yerli",     Species = Core.Species.Cow, Price = 52000,  Feed = 7,  Yield = 7,  Hardiness = 1.6f },
            new BreedDef { Id = "cow.dak",       Species = Core.Species.Cow, Price = 78000,  Feed = 9,  Yield = 10, Hardiness = 1.4f },
            new BreedDef { Id = "cow.jersey",    Species = Core.Species.Cow, Price = 115000, Feed = 12, Yield = 16, Hardiness = 1.0f, MilkPriceMult = 1.25f },
            new BreedDef { Id = "cow.simental",  Species = Core.Species.Cow, Price = 135000, Feed = 15, Yield = 19, Hardiness = 1.1f, YoungValueMult = 1.5f },
            new BreedDef { Id = "cow.holstein",  Species = Core.Species.Cow, Price = 165000, Feed = 18, Yield = 27, Hardiness = 0.7f },

            new BreedDef { Id = "sheep.akkaraman", Species = Core.Species.Sheep, Price = 9500,  Feed = 1.6f, Yield = 0.5f, Hardiness = 1.6f, TwinChance = 0.10f },
            new BreedDef { Id = "sheep.kivircik",  Species = Core.Species.Sheep, Price = 11500, Feed = 1.8f, Yield = 0.7f, Hardiness = 1.3f, TwinChance = 0.15f, YoungValueMult = 1.25f },
            new BreedDef { Id = "sheep.merinos",   Species = Core.Species.Sheep, Price = 13000, Feed = 2.0f, Yield = 0.4f, Hardiness = 1.2f, TwinChance = 0.30f },
            new BreedDef { Id = "sheep.sakiz",     Species = Core.Species.Sheep, Price = 16000, Feed = 2.2f, Yield = 2.2f, Hardiness = 0.8f, TwinChance = 0.60f },

            new BreedDef { Id = "chicken.koy",     Species = Core.Species.Chicken, Price = 350,  Feed = 0.12f, Yield = 0.55f, Hardiness = 1.5f },
            new BreedDef { Id = "chicken.atak",    Species = Core.Species.Chicken, Price = 450,  Feed = 0.12f, Yield = 0.80f, Hardiness = 1.2f },
            new BreedDef { Id = "chicken.lohmann", Species = Core.Species.Chicken, Price = 550,  Feed = 0.12f, Yield = 0.90f, Hardiness = 0.9f },
            new BreedDef { Id = "chicken.denizli", Species = Core.Species.Chicken, Price = 2500, Feed = 0.13f, Yield = 0f,    Hardiness = 1.0f, AlwaysMale = true },

            new BreedDef { Id = "goose.yerli",    Species = Core.Species.Goose, Price = 1500, Feed = 0.25f, Yield = 0.30f, Hardiness = 1.5f, MeatMult = 1.0f },
            new BreedDef { Id = "goose.kars",     Species = Core.Species.Goose, Price = 2200, Feed = 0.25f, Yield = 0.30f, Hardiness = 1.7f, MeatMult = 1.2f },
            new BreedDef { Id = "goose.embden",   Species = Core.Species.Goose, Price = 3000, Feed = 0.30f, Yield = 0.35f, Hardiness = 1.1f, MeatMult = 1.35f },
            new BreedDef { Id = "goose.toulouse", Species = Core.Species.Goose, Price = 3200, Feed = 0.32f, Yield = 0.40f, Hardiness = 1.0f, MeatMult = 1.4f },

            new BreedDef { Id = "dog.sokak",   Species = Core.Species.Dog, Price = 0,     Feed = 0.4f, Hardiness = 1.4f, Guard = 0.35f, WolfGuard = 0.15f, Free = true },
            new BreedDef { Id = "dog.karabas", Species = Core.Species.Dog, Price = 8000,  Feed = 0.6f, Hardiness = 1.3f, Guard = 0.70f, WolfGuard = 0.55f },
            new BreedDef { Id = "dog.akbas",   Species = Core.Species.Dog, Price = 12000, Feed = 0.6f, Hardiness = 1.3f, Guard = 0.80f, WolfGuard = 0.80f },
            new BreedDef { Id = "dog.kangal",  Species = Core.Species.Dog, Price = 20000, Feed = 0.7f, Hardiness = 1.4f, Guard = 0.90f, WolfGuard = 0.92f },
        };

        public static readonly BuildingLevel[] Barn =
        {
            new BuildingLevel { Key = "barn.0", Capacity = 4,  DirtMult = 1.5f },
            new BuildingLevel { Key = "barn.1", Capacity = 10, DirtMult = 1.0f, Price = 35000 },
            new BuildingLevel { Key = "barn.2", Capacity = 24, DirtMult = 0.9f, Price = 120000 },
            new BuildingLevel { Key = "barn.3", Capacity = 50, DirtMult = 0.7f, Price = 350000 },
        };

        public static readonly BuildingLevel[] Coop =
        {
            new BuildingLevel { Key = "coop.0", Capacity = 6,  FoxMult = 1.0f },
            new BuildingLevel { Key = "coop.1", Capacity = 20, FoxMult = 0.45f, Price = 12000 },
            new BuildingLevel { Key = "coop.2", Capacity = 60, FoxMult = 0.30f, Price = 40000 },
        };

        public static readonly ItemDef[] Equipment =
        {
            new ItemDef { Id = "milker", Price = 38000 },
            new ItemDef { Id = "store",  Price = 25000 },
            new ItemDef { Id = "tank",   Price = 95000 },
            new ItemDef { Id = "silo",   Price = 90000, Requires = "store" },
        };

        public static readonly ItemDef[] Vehicles =
        {
            new ItemDef { Id = "moto",    Price = 65000 },
            new ItemDef { Id = "pickup",  Price = 420000 },
            new ItemDef { Id = "tractor", Price = 950000 },
        };

        public static readonly LoanDef[] Loans =
        {
            new LoanDef { Amount = 50000,  NeedsCow = true,       ConditionKey = "loan.cond.cow" },
            new LoanDef { Amount = 150000, MinHerdValue = 120000, ConditionKey = "loan.cond.herd120" },
            new LoanDef { Amount = 400000, MinHerdValue = 350000, ConditionKey = "loan.cond.herd350" },
        };

        public static readonly string[] Goals =
        {
            "firstCow", "chickens5", "barnRepaired", "dog", "vaccinated", "firstLamb", "firstCalf",
            "cows3", "milker", "winter", "moto", "pickup", "savings", "tractor"
        };

        public static readonly string[] TagProvinces = { "06", "25", "36", "42", "58", "66" };

        static Dictionary<string, BreedDef> _breedMap;
        public static BreedDef Breed(string id)
        {
            if (_breedMap == null)
            {
                var m = new Dictionary<string, BreedDef>();
                foreach (var b in Breeds) m[b.Id] = b;
                _breedMap = m;
            }
            BreedDef r;
            return _breedMap.TryGetValue(id ?? "", out r) ? r : null;
        }

        public static SpeciesDef Sp(Species s) => Species[(int)s];

        public static ItemDef FindItem(ItemDef[] list, string id)
        {
            foreach (var i in list) if (i.Id == id) return i;
            return null;
        }
    }
}
