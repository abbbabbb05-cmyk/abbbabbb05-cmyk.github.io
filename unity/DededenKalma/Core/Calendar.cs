// Oyun takvimi: 1. gün = 1 Mart, 1. yıl. Yıl 365 gün, Mart'tan başlar.
namespace DededenKalma.Core
{
    public struct Date
    {
        public int Year;       // 1'den başlar
        public int Month;      // 0 = Mart ... 11 = Şubat
        public int DayOfMonth; // 1'den başlar
        public int DayOfYear;  // 0..364
        public int Weekday;    // 0 = Pazartesi ... 6 = Pazar
    }

    public static class Calendar
    {
        public static readonly int[] MonthLengths = { 31, 30, 31, 30, 31, 31, 30, 31, 30, 31, 31, 28 };
        public static readonly string[] MonthKeys =
        {
            "month.mar", "month.apr", "month.may", "month.jun", "month.jul", "month.aug",
            "month.sep", "month.oct", "month.nov", "month.dec", "month.jan", "month.feb"
        };
        public static readonly string[] WeekdayKeys = { "wd.mon", "wd.tue", "wd.wed", "wd.thu", "wd.fri", "wd.sat", "wd.sun" };
        public static readonly string[] SeasonKeys = { "season.spring", "season.summer", "season.autumn", "season.winter" };

        public static Date Of(int day)
        {
            var d = new Date();
            int idx = day - 1;
            d.Year = idx / 365 + 1;
            int doy = idx % 365;
            d.DayOfYear = doy;
            int m = 0;
            while (doy >= MonthLengths[m]) { doy -= MonthLengths[m]; m++; }
            d.Month = m;
            d.DayOfMonth = doy + 1;
            d.Weekday = idx % 7;
            return d;
        }

        public static Season SeasonOf(int month) =>
            month <= 2 ? Season.Spring : month <= 5 ? Season.Summer : month <= 8 ? Season.Autumn : Season.Winter;

        /// <summary>Otlak Nisan–Ekim arası açık (İç Anadolu iklimi).</summary>
        public static bool GrazingOpen(int month) => month >= 1 && month <= 7;

        /// <summary>İlçe hayvan pazarı Çarşamba ve Cumartesi kurulur.</summary>
        public static bool IsMarketDay(int weekday) => weekday == 2 || weekday == 5;
        public static bool IsVillageBazaar(int weekday) => weekday == 5;
        public static bool IsWeekend(int weekday) => weekday >= 5;

        /// <summary>Kurban Bayramı'na kalan gün (ay takvimi: her yıl 11 gün öne gelir).</summary>
        public static int DaysToKurban(int day)
        {
            var d = Of(day);
            int k = ((Defs.KurbanBaseDayOfYear - 11 * (d.Year - 1)) % 365 + 365) % 365;
            int left = k - d.DayOfYear;
            if (left < 0) left += 365;
            return left;
        }

        public static int NextMarketIn(int weekday)
        {
            for (int i = 1; i <= 7; i++) if (IsMarketDay((weekday + i) % 7)) return i;
            return 7;
        }
    }
}
