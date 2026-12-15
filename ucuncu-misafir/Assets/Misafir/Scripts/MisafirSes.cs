// Üçüncü Misafir - ses yöneticisi.
// Resources/M3/s0..s13 dosyası varsa onu kullanır. Yoksa aynı sesi kodla üretir, böylece hiçbir ses boş kalmaz.
// Kanallar: ortam (döngü), efekt (tek seferlik), gerilim (döngü), kalp (döngü).
using UnityEngine;

public sealed class MisafirSes
{
    readonly AudioClip[] clips = new AudioClip[MisafirKural.SesSayisi];
    readonly AudioSource ortam, efekt, gerilim, kalp;
    float gerilimHedef, kalpHedef, ortamHedef = 0.55f;
    bool mute;

    // Kodla üretilen seslerin seviyesi: her sesin en yüksek 50 ms ses gücü ölçülüp birbirine göre dengelendi.
    // (korku vuruşu en yüksek, tık ve parazit en düşük)
    static readonly float[] UretilenSeviye = { 0.43f, 0.9f, 0.86f, 0.72f, 1f, 0.75f, 1f, 0.45f, 0.75f, 0.31f, 0.33f, 0.5f, 0.4f, 0.5f };
    // Senin kendi dosyaların (Resources/M3/s0..s8) orijinal oyundaki seviyede çalar: ortam 1, diğerleri 0.7.
    readonly float[] Seviye = new float[MisafirKural.SesSayisi];

    public MisafirSes(GameObject go)
    {
        ortam = Kaynak(go, true); efekt = Kaynak(go, false); gerilim = Kaynak(go, true); kalp = Kaynak(go, true);
        for (int i = 0; i < clips.Length; i++)
        {
            var c = Resources.Load<AudioClip>("M3/s" + i);
            clips[i] = c != null ? c : Clip("misafir_s" + i, MisafirSesUret.Veri(i));
            Seviye[i] = c == null ? UretilenSeviye[i] : i == MisafirKural.SesOrtam ? 1f : 0.7f;
            if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
        }
        ortam.clip = clips[MisafirKural.SesOrtam]; ortam.volume = 0; ortam.Play();
        gerilim.clip = clips[MisafirKural.SesGerilim]; gerilim.volume = 0; gerilim.Play();
        kalp.clip = clips[MisafirKural.SesKalp]; kalp.volume = 0; kalp.Play();
    }

    static AudioSource Kaynak(GameObject go, bool loop)
    {
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0; s.volume = 1;
        return s;
    }

    public bool Mute
    {
        get { return mute; }
        set { mute = value; ortam.mute = efekt.mute = gerilim.mute = kalp.mute = value; }
    }

    public void Cal(int i)
    {
        if (i < 0 || i >= clips.Length || clips[i] == null || i == MisafirKural.SesOrtam || i == MisafirKural.SesGerilim || i == MisafirKural.SesKalp) return;
        efekt.PlayOneShot(clips[i], Seviye[i]);
    }

    // Her karede çağrılır: döngüler aniden kesilmez, yumuşak geçer.
    public void Guncelle(float dt, float ortamSeviye, float gerilimSeviye, float kalpSeviye, float kalpHizi)
    {
        ortamHedef = ortamSeviye; gerilimHedef = gerilimSeviye; kalpHedef = kalpSeviye;
        float k = Mathf.Clamp01(dt * 3f);
        ortam.volume = Mathf.Lerp(ortam.volume, ortamHedef * Seviye[0], k);
        gerilim.volume = Mathf.Lerp(gerilim.volume, gerilimHedef * Seviye[12], k);
        kalp.volume = Mathf.Lerp(kalp.volume, kalpHedef * Seviye[13], k);
        kalp.pitch = Mathf.Lerp(kalp.pitch, kalpHizi, k);
    }

    public void Duraklat(bool dur)
    {
        if (dur) { ortam.Pause(); gerilim.Pause(); kalp.Pause(); efekt.Stop(); }
        else { ortam.UnPause(); gerilim.UnPause(); kalp.UnPause(); }
    }

    public void EfektleriKes() { efekt.Stop(); }

    static AudioClip Clip(string ad, float[] d)
    {
        var c = AudioClip.Create(ad, d.Length, 1, MisafirSesUret.Hz, false);
        c.SetData(d, 0);
        return c;
    }
}
