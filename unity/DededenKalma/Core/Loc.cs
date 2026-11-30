// Yerelleştirme (TR / EN). Metinler Resources/Lang/strings.txt dosyasında (Unity .tsv uzantısını metin olarak tanımadığı için .txt): anahtar \t tr \t en.
// Mesaj argümanları şu öneklerle biçimlenir:
//   "@anahtar"   → başka bir yerelleştirme anahtarı (ör. ırk adı)
//   "$123.4"     → para (₺, dile göre basamak ayırıcı)
//   "#12.5"      → sayı (tam sayıysa ondalıksız, değilse 1 ondalık)
//   diğer        → olduğu gibi (ör. hayvan adı)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DededenKalma.Core
{
    public enum Lang { Tr = 0, En = 1 }

    public static class Loc
    {
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>(1024);
        // Kültür verisi bazı mobil derlemelerde eksik olabildiği için biçimler elle tanımlanır.
        static readonly NumberFormatInfo Tr = MakeFormat(".", ",");
        static readonly NumberFormatInfo En = MakeFormat(",", ".");

        static NumberFormatInfo MakeFormat(string group, string dec)
        {
            var f = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
            f.NumberGroupSeparator = group;
            f.NumberDecimalSeparator = dec;
            f.NumberGroupSizes = new[] { 3 };
            return f;
        }
        public static Lang Current = Lang.Tr;
        public static event Action Changed;
        public static int Count => Table.Count;

        public static NumberFormatInfo Culture => Current == Lang.Tr ? Tr : En;

        public static void Load(string tsv)
        {
            Table.Clear();
            if (string.IsNullOrEmpty(tsv)) return;
            var lines = tsv.Split('\n');
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                var cols = line.Split('\t');
                if (cols.Length < 3) continue;
                Table[cols[0]] = new[] { Unescape(cols[1]), Unescape(cols[2]) };
            }
        }

        static string Unescape(string s) => s.Replace("\\n", "\n");

        public static void SetLanguage(Lang l)
        {
            if (Current == l) return;
            Current = l;
            Changed?.Invoke();
        }

        public static bool Has(string key) => key != null && Table.ContainsKey(key);
        public static IEnumerable<string> Keys => Table.Keys;
        public static string Raw(string key, Lang l)
        {
            string[] v;
            return key != null && Table.TryGetValue(key, out v) ? v[(int)l] : null;
        }

        public static string T(string key)
        {
            string[] v;
            if (key != null && Table.TryGetValue(key, out v))
            {
                var s = v[(int)Current];
                return string.IsNullOrEmpty(s) ? v[0] : s;
            }
            return key ?? "";
        }

        public static string T(string key, params string[] args) => Format(T(key), args);

        public static string Format(string template, string[] args)
        {
            if (args == null || args.Length == 0) return template;
            var sb = new StringBuilder(template.Length + 32);
            for (int i = 0; i < template.Length; i++)
            {
                char c = template[i];
                if (c == '{' && i + 2 < template.Length && template[i + 2] == '}' && char.IsDigit(template[i + 1]))
                {
                    int n = template[i + 1] - '0';
                    sb.Append(n < args.Length ? Arg(args[n]) : "");
                    i += 2;
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string Arg(string a)
        {
            if (string.IsNullOrEmpty(a)) return "";
            switch (a[0])
            {
                case '@': return T(a.Substring(1));
                case '$': return Money(ParseF(a.Substring(1)));
                case '#': return Number(ParseF(a.Substring(1)));
                default: return a;
            }
        }

        static float ParseF(string s)
        {
            float f;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0f;
        }

        public static string Money(float v)
        {
            long r = (long)Math.Round(v);
            return r.ToString("#,0", Culture) + " ₺";
        }

        public static string Number(float v)
        {
            if (Math.Abs(v - Math.Round(v)) < 0.05f) return ((long)Math.Round(v)).ToString("#,0", Culture);
            return v.ToString("#,0.0", Culture);
        }

        public static string Number(float v, int decimals) => v.ToString(decimals == 0 ? "#,0" : "#,0." + new string('0', decimals), Culture);

        // Argüman oluşturucular (Core içinden kullanılır).
        public static string K(string key) => "@" + key;
        public static string M(float money) => "$" + money.ToString("0.##", CultureInfo.InvariantCulture);
        public static string N(float n) => "#" + n.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
