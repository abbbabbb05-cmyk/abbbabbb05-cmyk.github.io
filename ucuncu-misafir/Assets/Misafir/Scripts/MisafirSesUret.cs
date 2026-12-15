// Üçüncü Misafir - kodla ses üretimi. Unity'ye bağlı değildir (testlerde WAV olarak da üretilir).
// Resources/M3 içinde ilgili ses dosyası yoksa bu sesler kullanılır.
public static class MisafirSesUret
{
    public const int Hz = 44100;

    // Unity'deki Mathf'in ihtiyaç duyulan kısmı (bu dosya Unity'siz de derlensin diye).
    static class Mathf
    {
        public const float PI = (float)System.Math.PI;
        public static float Sin(float a) { return (float)System.Math.Sin(a); }
        public static float Exp(float a) { return (float)System.Math.Exp(a); }
        public static float Abs(float a) { return a < 0 ? -a : a; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Floor(float a) { return (float)System.Math.Floor(a); }
        public static float Sign(float a) { return a >= 0 ? 1f : -1f; }
        public static float Clamp01(float a) { return a < 0 ? 0 : a > 1 ? 1 : a; }
    }

    static float Sin(float f, float t) { return Mathf.Sin(2 * Mathf.PI * f * t); }

    // Tek seferlik seslerde 3 ms giriş ve 12 ms çıkış yumuşatması: hoparlörde "çıt" sesi olmaz.
    // Döngülere uygulanmaz (döngü dikişi ayrıca yumuşatılır).
    static float[] Normal(float[] d, bool dongu)
    {
        if (!dongu)
        {
            int gir = Hz * 3 / 1000, cik = Hz * 12 / 1000;
            for (int i = 0; i < gir && i < d.Length; i++) d[i] *= (float)i / gir;
            for (int i = 0; i < cik && i < d.Length; i++) d[d.Length - 1 - i] *= (float)i / cik;
        }
        float tepe = 0.0001f;
        for (int i = 0; i < d.Length; i++) tepe = Mathf.Max(tepe, Mathf.Abs(d[i]));
        float carp = 0.9f / tepe;
        for (int i = 0; i < d.Length; i++) d[i] *= carp;
        return d;
    }

    // Döngü seslerinde başla sonu üst üste bindirir: döngü noktasında çıtırtı olmaz.
    static float[] Dongu(float[] uzun, int boy)
    {
        int kat = uzun.Length - boy;
        var d = new float[boy];
        for (int i = 0; i < boy; i++) d[i] = uzun[i];
        for (int i = 0; i < kat; i++) { float a = (float)i / kat; d[i] = uzun[i] * a + uzun[boy + i] * (1 - a); }
        return d;
    }

    public static float[] Veri(int i)
    {
        var r = new System.Random(1998 + i);
        float N() { return (float)(r.NextDouble() * 2 - 1); }
        float[] d; float lp = 0, lp2 = 0;
        switch (i)
        {
            case MisafirKural.SesOrtam: // derin uğultu, uzak rüzgâr, ara ara tahta gıcırtısı
            {
                int boy = Hz * 8, kat = Hz / 2; var u = new float[boy + kat];
                for (int n = 0; n < u.Length; n++)
                {
                    float t = (float)n / Hz; lp += (N() - lp) * 0.02f; lp2 += (lp - lp2) * 0.05f;
                    float lfo = 0.6f + 0.4f * Sin(0.25f, t);
                    u[n] = 0.35f * Sin(55, t) * lfo + 0.18f * Sin(82.5f, t) + 0.12f * Sin(110.25f, t) * (1 - lfo) + lp2 * 2.2f;
                    float g = t % 4f; if (g > 2.1f && g < 2.6f) u[n] += 0.05f * Sin(310 + 40 * Sin(3, t), t) * Mathf.Sin((g - 2.1f) / 0.5f * Mathf.PI);
                }
                d = Dongu(u, boy); break;
            }
            case MisafirKural.SesKapi: // üç sert kapı vuruşu
            {
                d = new float[(int)(Hz * 1.1f)];
                foreach (float s in new[] { 0f, 0.27f, 0.54f })
                    for (int n = (int)(s * Hz); n < d.Length; n++)
                    {
                        float t = (float)n / Hz - s; float e = Mathf.Exp(-t * 28);
                        lp += (N() - lp) * 0.07f;
                        d[n] += e * (0.9f * Sin(78 - 30 * t, t) + 0.6f * lp + 0.25f * Sin(190, t) * Mathf.Exp(-t * 60));
                    }
                break;
            }
            case MisafirKural.SesFisilti: // nefesli fısıltı heceleri
            {
                d = new float[(int)(Hz * 1.6f)]; float hp = 0, onceki = 0;
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz; float x = N(); hp = 0.85f * (hp + x - onceki); onceki = x;
                    lp += (hp - lp) * 0.35f;
                    float hece = Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 3.1f + Mathf.Sin(t * 5) * 1.5f));
                    float zarf = Mathf.Clamp01(t * 8) * Mathf.Clamp01((1.6f - t) * 3);
                    d[n] = lp * hece * hece * zarf * (0.7f + 0.3f * Sin(0.9f, t));
                }
                break;
            }
            case MisafirKural.SesTel: // gerilen tel ve sürtünme gıcırtısı
            {
                d = new float[(int)(Hz * 1.25f)]; float faz = 0;
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz; float f = 210 + 55 * Mathf.Sin(t * 7) + 20 * N();
                    faz += f / Hz; float testere = 2 * (faz - Mathf.Floor(faz)) - 1;
                    float surtunme = 0.5f + 0.5f * Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 34));
                    float zarf = Mathf.Clamp01(t * 10) * Mathf.Clamp01((1.25f - t) * 4);
                    lp += (testere * surtunme - lp) * 0.3f;
                    d[n] = lp * zarf + 0.15f * Sin(1180, t) * zarf * Mathf.Exp(-t * 2);
                }
                break;
            }
            case MisafirKural.SesElektrik: // elektrik vınlaması, çıtırtı ve keskin kesilme
            {
                d = new float[(int)(Hz * 0.95f)];
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz; float vin = Mathf.Sign(Sin(50, t)) * 0.3f + 0.25f * Sin(100, t) + 0.15f * Sin(150, t);
                    float cit = r.NextDouble() < 0.004 ? N() * 3 : 0; lp += (cit - lp) * 0.5f;
                    float zarf = t < 0.7f ? Mathf.Clamp01(t * 20) : Mathf.Exp(-(t - 0.7f) * 60);
                    d[n] = (vin * (0.6f + 0.4f * Mathf.Sin(t * 37)) + lp) * zarf;
                    if (t > 0.69f && t < 0.71f) d[n] += N() * 0.8f;
                }
                break;
            }
            case MisafirKural.SesTelefon: // eski santral telefon zili, kısa
            {
                d = new float[(int)(Hz * 0.9f)];
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz; float zil = Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 20));
                    float zarf = Mathf.Clamp01(t * 40) * Mathf.Clamp01((0.9f - t) * 12);
                    d[n] = (0.5f * Sin(440, t) + 0.4f * Sin(480, t) + 0.15f * Sin(1320, t)) * (0.55f + 0.45f * zil) * zarf;
                }
                break;
            }
            case MisafirKural.SesIhlal: // ani korku vuruşu: uyumsuz akor ve gürültü
            {
                d = new float[(int)(Hz * 1.4f)];
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz; float e = Mathf.Exp(-t * 2.6f); lp += (N() - lp) * 0.6f;
                    float k = 1 - t * 0.25f;
                    d[n] = e * (0.35f * Sin(233 * k, t) + 0.3f * Sin(247 * k, t) + 0.3f * Sin(349 * k, t) + 0.25f * Sin(493 * k, t))
                         + Mathf.Exp(-t * 9) * (0.7f * lp + 0.8f * Sin(55, t));
                }
                break;
            }
            case MisafirKural.SesOnay: // yumuşak iki notalı onay
            {
                d = new float[(int)(Hz * 0.75f)];
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz;
                    d[n] = 0.5f * Sin(659.25f, t) * Mathf.Exp(-t * 7) * Mathf.Clamp01(t * 200);
                    if (t > 0.12f) { float u = t - 0.12f; d[n] += 0.55f * Sin(880, u) * Mathf.Exp(-u * 5) * Mathf.Clamp01(u * 200); }
                }
                break;
            }
            case MisafirKural.SesKapanis: // kapanış: derin darbe ve alçalan uğultu
            {
                d = new float[(int)(Hz * 2.6f)]; float faz = 0;
                for (int n = 0; n < d.Length; n++)
                {
                    float t = (float)n / Hz; lp += (N() - lp) * 0.05f; faz += (70 - 25 * t / 2.6f) / Hz;
                    d[n] = Mathf.Exp(-t * 1.3f) * (0.7f * Mathf.Sin(2 * Mathf.PI * faz) + 0.3f * Mathf.Sin(4 * Mathf.PI * faz * 1.01f)) + Mathf.Exp(-t * 5) * lp * 1.5f;
                }
                break;
            }
            case MisafirKural.SesStatik: // kamera değişimi: kısa parazit
            {
                d = new float[(int)(Hz * 0.2f)];
                for (int n = 0; n < d.Length; n++) { float t = (float)n / Hz; d[n] = N() * (0.6f + 0.4f * Mathf.Sign(Mathf.Sin(t * 400))) * Mathf.Clamp01((0.2f - t) * 15) * Mathf.Clamp01(t * 300); }
                break;
            }
            case MisafirKural.SesHata: // yanlış hat: sert uyarı sinyali
            {
                d = new float[(int)(Hz * 0.38f)];
                for (int n = 0; n < d.Length; n++) { float t = (float)n / Hz; d[n] = (Mathf.Sign(Sin(120, t)) * 0.5f + 0.3f * Sin(240, t)) * Mathf.Clamp01(t * 200) * Mathf.Clamp01((0.38f - t) * 20) * (t % 0.19f < 0.15f ? 1 : 0.1f); }
                break;
            }
            case MisafirKural.SesTik: // arayüz tıkı
            {
                d = new float[(int)(Hz * 0.05f)];
                for (int n = 0; n < d.Length; n++) { float t = (float)n / Hz; d[n] = (Sin(1800, t) * 0.6f + N() * 0.3f) * Mathf.Exp(-t * 120); }
                break;
            }
            case MisafirKural.SesGerilim: // hayalet varken yükselen gerilim döngüsü
            {
                int boy = Hz * 4, kat = Hz / 4; var u = new float[boy + kat];
                for (int n = 0; n < u.Length; n++)
                {
                    float t = (float)n / Hz; float tr = 0.6f + 0.4f * Sin(4, t);
                    u[n] = (0.3f * Sin(440, t) + 0.3f * Sin(466.25f, t) + 0.25f * Sin(311.25f, t) + 0.1f * Sin(932.5f, t)) * tr;
                }
                d = Dongu(u, boy); break;
            }
            default: // SesKalp: kalp atışı döngüsü (hızı panik ile artar)
            {
                d = new float[(int)(Hz * 0.9f)];
                foreach (float s in new[] { 0f, 0.26f })
                    for (int n = (int)(s * Hz); n < d.Length; n++)
                    {
                        float t = (float)n / Hz - s; float e = Mathf.Exp(-t * 22) * Mathf.Clamp01(t * 400);
                        d[n] += e * Sin(52 - 15 * t, t) * (s == 0 ? 1f : 0.7f);
                    }
                break;
            }
        }
        return Normal(d, i == MisafirKural.SesOrtam || i == MisafirKural.SesGerilim || i == MisafirKural.SesKalp);
    }
}
