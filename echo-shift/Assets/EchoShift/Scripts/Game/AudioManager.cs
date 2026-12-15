// ECHO SHIFT - Ses ve müzik. Tüm sesler kodla sentezlenir (telif riski sıfır, dosya yok).
// Daha iyi bir ses bulursan Assets/Resources/EchoShift/Audio/<isim>.wav koy: otomatik onu çalar.
// İsimler: step steal give echo paradox fell door tick tickHigh win star click golden rewind bump music
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.Game
{
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        const int Rate = 22050;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        AudioSource[] _sfx;
        int _next;
        AudioSource _music;
        float _musicTargetPitch = 1f, _musicTargetVol = 0.42f;
        readonly System.Random _rng = new System.Random(7);

        void Awake()
        {
            I = this;
            _sfx = new AudioSource[10];
            for (int i = 0; i < _sfx.Length; i++)
            {
                _sfx[i] = gameObject.AddComponent<AudioSource>();
                _sfx[i].playOnAwake = false;
            }
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.volume = 0f;
            Build();
        }

        void Build()
        {
            Add("step", Synth(0.07f, (t, d) => Sine(t, Mathf.Lerp(320f, 180f, t / d)) * Env(t, d, 0.004f, 0.06f) * 0.35f));
            Add("bump", Synth(0.09f, (t, d) => Square(t, 110f) * Env(t, d, 0.002f, 0.08f) * 0.12f));
            Add("steal", Synth(0.55f, (t, d) =>
            {
                float f = Mathf.Lerp(300f, 1400f, Mathf.Pow(t / d, 0.7f));
                float s = Sine(t, f) * 0.35f + Sine(t, f * 1.5f) * 0.12f;
                s += Noise() * 0.10f * (1f - t / d);
                return s * Env(t, d, 0.03f, 0.25f);
            }));
            Add("give", Synth(0.7f, (t, d) =>
            {
                float s = Bell(t, 660f) * 0.4f + Bell(t - 0.09f, 990f) * 0.35f + Bell(t - 0.18f, 1320f) * 0.3f;
                return s * Env(t, d, 0.002f, 0.5f);
            }));
            Add("echo", Synth(1.1f, (t, d) =>
            {
                float sw = Mathf.Clamp01(t / 0.6f);
                float trem = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 9f);
                float s = (Sine(t, 261.6f) + Sine(t, 329.6f) * 0.8f + Sine(t, 392f) * 0.7f + Sine(t, 523.3f) * 0.5f) * 0.14f;
                return s * sw * sw * trem * Env(t, d, 0.01f, 0.35f);
            }));
            Add("paradox", Synth(0.7f, (t, d) =>
            {
                int step = (int)(t * 28f);
                float f = 120f + (step * 7919 % 13) * 60f;
                float s = Square(t, f) * 0.18f + Noise() * 0.08f;
                s = Mathf.Round(s * 6f) / 6f; // bitcrush
                return s * Env(t, d, 0.002f, 0.3f);
            }));
            Add("fell", Synth(0.6f, (t, d) => Sine(t, Mathf.Lerp(700f, 70f, t / d)) * 0.4f * Env(t, d, 0.005f, 0.4f)));
            Add("door", Synth(0.35f, (t, d) =>
                (Sine(t, 70f) * 0.45f * Env(t, d, 0.003f, 0.2f)) + Noise() * 0.07f * Env(t, d, 0.01f, 0.3f)));
            Add("tick", Synth(0.05f, (t, d) => (Noise() * 0.4f + Sine(t, 1800f) * 0.3f) * Env(t, d, 0.001f, 0.04f)));
            Add("tickHigh", Synth(0.05f, (t, d) => (Noise() * 0.3f + Sine(t, 2600f) * 0.45f) * Env(t, d, 0.001f, 0.04f)));
            Add("win", Synth(1.4f, (t, d) =>
                (Bell(t, 523.3f) + Bell(t - 0.12f, 659.3f) + Bell(t - 0.24f, 784f) + Bell(t - 0.36f, 1046.5f) * 1.2f) * 0.22f * Env(t, d, 0.002f, 0.8f)));
            Add("star", Synth(0.45f, (t, d) => (Bell(t, 1567.98f) * 0.4f + Sine(t, 3135.96f) * 0.08f) * Env(t, d, 0.002f, 0.4f)));
            Add("click", Synth(0.06f, (t, d) => Sine(t, 900f) * 0.3f * Env(t, d, 0.001f, 0.05f)));
            Add("golden", Synth(0.8f, (t, d) =>
            {
                float s = 0f;
                for (int k = 0; k < 4; k++) s += Bell(t - k * 0.06f, 1200f + k * 300f) * 0.18f;
                return s * Env(t, d, 0.002f, 0.6f);
            }));
            Add("rewind", Synth(0.45f, (t, d) =>
            {
                float f = Mathf.Lerp(1600f, 200f, t / d);
                return (Sine(t, f) * 0.2f + Noise() * 0.12f) * Env(t, d, 0.01f, 0.3f) * (0.6f + 0.4f * Mathf.Sin(t * 120f));
            }));
            Add("music", BuildMusic());
        }

        void Add(string name, AudioClip proc)
        {
            var custom = Resources.Load<AudioClip>("EchoShift/Audio/" + name);
            _clips[name] = custom != null ? custom : proc;
        }

        // ---------------- çalma ----------------

        public void Play(string name, float vol = 1f, float pitch = 1f, bool randomizePitch = false)
        {
            if (!SaveSystem.Data.Sfx) return;
            AudioClip clip;
            if (!_clips.TryGetValue(name, out clip) || clip == null) return;
            var src = _sfx[_next];
            _next = (_next + 1) % _sfx.Length;
            src.pitch = randomizePitch ? pitch * (0.92f + (float)_rng.NextDouble() * 0.16f) : pitch;
            src.PlayOneShot(clip, vol);
        }

        public void StartMusic()
        {
            if (_music.isPlaying) return;
            _music.clip = _clips["music"];
            _music.Play();
        }

        /// <summary>Son saniyelerde gerilim: müzik hızlanır.</summary>
        public void SetTension(float k)
        {
            _musicTargetPitch = 1f + 0.08f * Mathf.Clamp01(k);
        }

        public void Duck(bool duck) { _musicTargetVol = duck ? 0.12f : 0.42f; }

        void Update()
        {
            float target = SaveSystem.Data != null && SaveSystem.Data.Music ? _musicTargetVol : 0f;
            _music.volume = Mathf.MoveTowards(_music.volume, target, Time.unscaledDeltaTime * 0.8f);
            _music.pitch = Mathf.MoveTowards(_music.pitch, _musicTargetPitch, Time.unscaledDeltaTime * 0.2f);
        }

        // ---------------- sentez ----------------

        delegate float Gen(float t, float dur);

        AudioClip Synth(float dur, Gen g)
        {
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                data[i] = Mathf.Clamp(g(t, dur), -1f, 1f);
            }
            var c = AudioClip.Create("sfx", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float Sine(float t, float f) { return t < 0f ? 0f : Mathf.Sin(2f * Mathf.PI * f * t); }
        static float Square(float t, float f) { return Mathf.Sin(2f * Mathf.PI * f * t) >= 0f ? 1f : -1f; }
        static float Tri(float t, float f) { float p = t * f - Mathf.Floor(t * f); return 4f * Mathf.Abs(p - 0.5f) - 1f; }

        static float Bell(float t, float f)
        {
            if (t < 0f) return 0f;
            float e = Mathf.Exp(-t * 6f);
            return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 10f)) * e;
        }

        float Noise() { return (float)(_rng.NextDouble() * 2.0 - 1.0); }

        static float Env(float t, float dur, float attack, float release)
        {
            if (t < 0f) return 0f;
            float a = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
            float r = Mathf.Clamp01((dur - t) / Mathf.Max(0.0001f, release));
            return a * r;
        }

        // 16 sn döngü, 90 BPM, Am - F - C - G. Yumuşak pad + kum saati "tık" ritmi + arpej.
        AudioClip BuildMusic()
        {
            const float bpm = 90f;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            int bars = 4;
            float dur = bar * bars * 2f; // 8 ölçü
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f }, // Am
                new[] { 174.61f, 220f, 261.63f }, // F
                new[] { 196f, 261.63f, 329.63f }, // C/G
                new[] { 196f, 246.94f, 293.66f }, // G
            };
            var arp = new[] { 0, 1, 2, 1, 2, 1, 0, 2 };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int barIdx = (int)(t / bar) % bars;
                float tb = t % bar;
                var ch = chords[barIdx];
                // pad: yavaş atak/bırakma
                float padEnv = Mathf.Clamp01(tb / 0.8f) * Mathf.Clamp01((bar - tb) / 0.6f);
                float pad = 0f;
                for (int k = 0; k < 3; k++)
                    pad += Sine(t, ch[k] * 0.5f) * 0.5f + Tri(t, ch[k]) * 0.18f + Sine(t, ch[k] * 1.003f) * 0.25f;
                pad *= padEnv * 0.06f;
                // arpej: sekizlik notalar, 2. yarıda
                float eighth = beat / 2f;
                int ei = (int)(tb / eighth);
                float te = tb - ei * eighth;
                float arpS = 0f;
                if (t > bar * bars * 0.5f)
                    arpS = Bell(te, ch[arp[ei % 8]] * 2f) * 0.07f;
                // kum saati tıkırtısı: her vuruşta çok hafif
                float tbeat = t % beat;
                float tick = Mathf.Sin(2f * Mathf.PI * 3200f * tbeat) * Mathf.Exp(-tbeat * 90f) * 0.025f;
                // bas
                float bass = Sine(t, ch[0] * 0.5f) * Mathf.Exp(-(tb % (beat * 2f)) * 1.5f) * 0.12f;
                data[i] = Mathf.Clamp(pad + arpS + tick + bass, -1f, 1f);
            }
            // döngü dikişi için kısa fade
            int fade = Rate / 20;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] *= k;
                data[n - 1 - i] *= k;
            }
            var c = AudioClip.Create("music", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
