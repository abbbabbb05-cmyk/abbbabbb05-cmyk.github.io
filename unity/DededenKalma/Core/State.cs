// Kaydedilen oyun durumu. Unity'nin JsonUtility'si ile uyumlu olacak şekilde yazıldı:
// yalnızca public alanlar, [Serializable] sınıflar, List<T> ve diziler; Dictionary ve null nesne yok
// (JsonUtility boş nesneleri yeniden oluşturduğu için "var mı" bilgisi bool alanlarla tutulur).
using System;
using System.Collections.Generic;

namespace DededenKalma.Core
{
    [Serializable]
    public sealed class AnimalState
    {
        public int id;
        public int species;          // Species
        public string breed = "";
        public bool female = true;
        public int age;              // gün
        public float health = 100f;
        public string sick = "";     // hastalık anahtarı, boşsa sağlıklı
        public int vacc;             // aşının kalan günü
        public int preg;             // doğuma kalan gün, 0 = gebe değil
        public int lact = -1;        // laktasyon günü, -1 = kuru
        public int hunger;           // art arda aç kalınan gün
        public int tryDay = -99;     // son tohumlama denemesi
        public string tag = "";      // küpe no (yalnızca büyükbaş)
        public string name = "";
        [NonSerialized] public float fedRatio = 1f;

        public Species Sp => (Species)species;
        public bool IsSick => !string.IsNullOrEmpty(sick);
    }

    [Serializable]
    public sealed class TodayState
    {
        public bool fed, grazed, milked, cleanBarn, cleanCoop, worked, market;
        public bool jobAvailable, wifeJobAvailable;
        public bool eggsSold, feedBought;
        public int[] orders, orderGivers;
        public bool[] ordersPaid;
    }

    [Serializable]
    public sealed class Prices
    {
        public float milk = 19f, sheepMilk = 32f, feed = 11f, eggShop = 5f, eggMarket = 8.5f, gooseEgg = 24f;
        public float[] mult = { 1f, 1f, 1f, 1f, 1f };
    }

    [Serializable]
    public sealed class LoanState
    {
        public bool active;
        public int principal, remaining, installment, months;
    }

    [Serializable]
    public sealed class LogEntry
    {
        public int day;
        public int kind;             // 0 nötr, 1 iyi, 2 kötü
        public string key = "";
        public string[] args = new string[0];
    }

    [Serializable]
    public sealed class GoalDone { public string id = ""; public int day; }

    [Serializable]
    public sealed class GameState
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public RngState rng = new RngState();
        public int day = 1;
        public float money = Defs.StartMoney;
        public float feed;
        public float eggs, gooseEggs;
        public float morale = 70f;
        public int energy = Defs.BaseEnergy, energyMax = Defs.BaseEnergy;
        public float hygBarn = 35f, hygCoop = 45f;
        public int barnLevel, coopLevel;
        public List<string> equipment = new List<string>();
        public List<string> vehicles = new List<string>();
        public List<AnimalState> animals = new List<AnimalState>();
        public int nextId = 1;
        public Prices prices = new Prices();
        public LoanState loan = new LoanState();
        public TodayState today = new TodayState();
        public int wifeTask;         // WifeTask
        public bool kidsHelp;
        public List<LogEntry> log = new List<LogEntry>();
        public List<GoalDone> goals = new List<GoalDone>();
        public List<string> tipsSeen = new List<string>();
        public int questIndex;
        // Görevler için sayaçlar
        public int statDayJobs, statFed, statMilked, statCleanBarn, statGrazed, statFeedOrders, statVaccinated, statEggsSold, statPregnancies, statOrders;
        public bool firstLamb, firstCalf;
        public bool introSeen;
        public bool gameOver;
        public string gameOverKey = "";
        public int totalMilkLitres;
        public int totalEggs;

        public bool HasEquipment(string id) => equipment.Contains(id);
        public bool HasVehicle(string id) => vehicles.Contains(id);
        public bool GoalDone(string id) { foreach (var g in goals) if (g.id == id) return true; return false; }
        public int GoalDay(string id) { foreach (var g in goals) if (g.id == id) return g.day; return 0; }
    }

    /// <summary>
    /// Kaydedilebilir, tekrarlanabilir rastgele sayı üreteci (xoshiro128**).
    /// Durum int olarak saklanır (JsonUtility uint'i her sürümde desteklemiyor).
    /// </summary>
    [Serializable]
    public sealed class RngState
    {
        public int s0 = 0x1234567, s1 = 0x89abcde, s2 = 0x7654321, s3 = 0x0fedcba;

        public void Seed(int seed)
        {
            uint x = (uint)seed;
            s0 = (int)SplitMix(ref x); s1 = (int)SplitMix(ref x); s2 = (int)SplitMix(ref x); s3 = (int)SplitMix(ref x);
            if ((s0 | s1 | s2 | s3) == 0) s0 = 1;
        }

        static uint SplitMix(ref uint x)
        {
            x += 0x9E3779B9u;
            uint z = x;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            return z ^ (z >> 16);
        }

        static uint Rotl(uint x, int k) => (x << k) | (x >> (32 - k));

        public uint NextUInt()
        {
            uint a = (uint)s0, b = (uint)s1, c = (uint)s2, d = (uint)s3;
            uint result = Rotl(b * 5, 7) * 9;
            uint t = b << 9;
            c ^= a; d ^= b; b ^= c; a ^= d; c ^= t; d = Rotl(d, 11);
            s0 = (int)a; s1 = (int)b; s2 = (int)c; s3 = (int)d;
            return result;
        }

        /// <summary>[0,1) aralığında sayı.</summary>
        public float Value() => (NextUInt() >> 8) * (1f / 16777216f);
        public float Range(float a, float b) => a + Value() * (b - a);
        /// <summary>[a,b] (iki uç dahil) tam sayı.</summary>
        public int RangeInt(int a, int b) => a + (int)(Value() * (b - a + 1));
        public bool Chance(float p) => Value() < p;
        public T Pick<T>(IList<T> list) => list[RangeInt(0, list.Count - 1)];
    }
}
