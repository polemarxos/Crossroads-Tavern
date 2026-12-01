using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>All sound is synthesised at startup: coins, bells, hammer, fire, crowd murmur and a lute tune. No audio assets.</summary>
    public partial class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 32000;
        const float TAU = 6.2831853f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource fire, crowd, musA, musB, rainSrc;
        string curTrack;
        float musFade = 1f;
        const float MusVol = 0.2f;
        public float rainLevel;
        readonly System.Random rng = new System.Random(11);
        public float crowdLevel = 0.2f;

        void Awake()
        {
            I = this;
            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool[i] = s;
            }
            BuildAll();
            fire = Loop("fire", 0.09f);
            crowd = Loop("crowd", 0.05f);
            musA = Loop("lute", 0.2f);
            musB = Loop("lute", 0f);
            musB.Stop();
            curTrack = "lute";
            rainSrc = Loop("rainloop", 0f);
        }

        AudioSource Loop(string clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clips[clip];
            s.loop = true;
            s.volume = vol;
            s.Play();
            return s;
        }

        public void Apply(bool sound) => AudioListener.volume = sound ? 1f : 0f;

        public void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = c;
            s.volume = Mathf.Clamp01(vol);
            s.pitch = pitch;
            s.Play();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            crowd.volume = Mathf.MoveTowards(crowd.volume, 0.03f + crowdLevel * 0.08f, dt * 0.2f);
            rainSrc.volume = Mathf.MoveTowards(rainSrc.volume, rainLevel * 0.22f, dt * 0.15f);
            UpdateMusic(dt);
        }

        float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float Env(float t, float a, float decay) => (t < a ? t / a : 1f) * Mathf.Exp(-Mathf.Max(0f, t - a) * decay);

        void Store(string name, float[] d, bool loop = false)
        {
            // normalise instead of hard clipping (clipping is what crackles), and fade the edges so nothing clicks
            float peak = 0f;
            for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            if (peak > 0.85f) { float k = 0.85f / peak; for (int i = 0; i < d.Length; i++) d[i] *= k; }
            if (!loop)
            {
                int fi = Mathf.Min(d.Length / 4, 96), fo = Mathf.Min(d.Length / 4, 600);
                for (int i = 0; i < fi; i++) d[i] *= i / (float)fi;
                for (int i = 0; i < fo; i++) d[d.Length - 1 - i] *= i / (float)fo;
            }
            var clip = AudioClip.Create(name, d.Length, 1, SR, false);
            clip.SetData(d, 0);
            clips[name] = clip;
        }

        void Synth(string name, float seconds, Func<float, float> f, bool loop = false)
        {
            int n = Mathf.Max(1, (int)(seconds * SR));
            int extra = loop ? SR / 2 : 0;
            var raw = new float[n + extra];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)SR);
            var d = new float[n];
            Array.Copy(raw, d, n);
            if (loop)
                for (int i = 0; i < extra; i++) { float k = i / (float)extra; d[i] = d[i] * k + raw[n + i] * (1f - k); }
            Store(name, d, loop);
        }

        /// <summary>Karplus-Strong plucked string, mixed into buf at a sample offset.</summary>
        void Pluck(float[] buf, int at, float freq, float vol, float decay = 0.996f)
        {
            int p = Mathf.Max(2, Mathf.RoundToInt(SR / freq));
            var ring = new float[p];
            float sm = 0f;
            for (int i = 0; i < p; i++) { sm += (N() - sm) * 0.5f; ring[i] = sm * 1.6f; }
            int len = Mathf.Min(buf.Length - at, SR * 2);
            int idx = 0;
            for (int i = 0; i < len; i++)
            {
                int j = (idx + 1) % p;
                float v = ring[idx];
                ring[idx] = (ring[idx] + ring[j]) * 0.5f * decay;
                idx = j;
                float fade = i < 40 ? i / 40f : 1f;
                buf[(at + i) % buf.Length] += v * vol * fade;
            }
        }

        void BuildAll()
        {
            Synth("ui", 0.07f, t => Mathf.Sin(TAU * 900 * t) * Env(t, 0.002f, 60) * 0.35f);

            Synth("coin", 0.35f, t =>
            {
                float f = t < 0.06f ? 1800 : 2400;
                return (Mathf.Sin(TAU * f * t) + 0.4f * Mathf.Sin(TAU * f * 2.01f * t)) * Env(t < 0.06f ? t : t - 0.06f, 0.001f, 14) * 0.3f;
            });

            Synth("coins", 0.9f, t =>
            {
                float v = 0;
                for (int k = 0; k < 7; k++)
                {
                    float st = k * 0.09f + (k % 3) * 0.013f;
                    if (t < st) continue;
                    float tt = t - st, f = 1900 + k * 173 % 700;
                    v += Mathf.Sin(TAU * f * tt) * Env(tt, 0.001f, 16);
                }
                return v * 0.18f;
            });

            Synth("bell", 1.2f, t =>
                (Mathf.Sin(TAU * 1320 * t) + 0.6f * Mathf.Sin(TAU * 1980 * t) + 0.3f * Mathf.Sin(TAU * 2640 * t)) * Env(t, 0.003f, 4.5f) * 0.2f);

            Synth("hammer", 0.5f, t =>
            {
                float v = 0;
                for (int k = 0; k < 2; k++)
                {
                    float st = k * 0.22f;
                    if (t < st) continue;
                    float tt = t - st;
                    v += (N() * 0.6f + Mathf.Sin(TAU * 180 * tt)) * Env(tt, 0.001f, 40);
                }
                return v * 0.4f;
            });

            Synth("sizzle", 0.6f, t => N() * Env(t, 0.03f, 5) * 0.18f * (0.7f + 0.3f * Mathf.Sin(TAU * 31 * t)));

            Synth("door", 0.5f, t => (Mathf.Sin(TAU * (220 - t * 120) * t) * 0.6f + N() * 0.1f) * Env(t, 0.01f, 7) * 0.4f);

            // victory fanfare (plucked)
            {
                var d = new float[SR * 2];
                float[] notes = { 392, 494, 587, 784 };
                for (int i = 0; i < notes.Length; i++) Pluck(d, (int)(i * 0.12f * SR), notes[i], 0.4f);
                Pluck(d, (int)(0.5f * SR), 784, 0.3f); Pluck(d, (int)(0.5f * SR), 988, 0.25f);
                Store("win", d);
            }
            // defeat: slow falling notes
            {
                var d = new float[SR * 2];
                float[] notes = { 392, 349, 311, 262 };
                for (int i = 0; i < notes.Length; i++) Pluck(d, (int)(i * 0.25f * SR), notes[i], 0.35f, 0.994f);
                Store("lose", d);
            }
            // level up sparkle
            {
                var d = new float[SR];
                for (int i = 0; i < 5; i++) Pluck(d, (int)(i * 0.06f * SR), 880 * Mathf.Pow(1.26f, i), 0.25f, 0.99f);
                Store("level", d);
            }
            // chest opening: creak + coins
            Synth("chest", 0.8f, t =>
            {
                float creak = t < 0.3f ? Mathf.Sin(TAU * (140 + 60 * Mathf.Sin(TAU * 9 * t)) * t) * 0.3f * (1 - t / 0.3f) : 0f;
                float sparkle = t > 0.25f ? Mathf.Sin(TAU * 2600 * t) * Env(t - 0.25f, 0.001f, 8) * 0.2f : 0f;
                return creak + sparkle;
            });

            // ---- loops ----
            float lp = 0f, lp2 = 0f, crack = 0f, cf = 0f;
            Synth("fire", 6f, t =>
            {
                lp += (N() - lp) * 0.03f;
                lp2 += (lp - lp2) * 0.05f;
                if (crack < 0.01f && rng.NextDouble() < 0.00012) crack = 0.25f + (float)rng.NextDouble() * 0.25f;
                crack *= 0.9985f;
                cf += (N() - cf) * 0.35f;
                return lp2 * 2.2f + cf * crack * 0.5f;
            }, true);

            float r1 = 0f, r2 = 0f;
            Synth("rainloop", 6f, t =>
            {
                r1 += (N() - r1) * 0.6f;
                r2 += (r1 - r2) * 0.25f;
                float drip = rng.NextDouble() < 0.0015 ? N() * 0.5f : 0f;
                return (r1 - r2) * 0.9f + drip * 0.3f;
            }, true);
            {
                // distant thunder: low rumble with a crack at the start
                float b1 = 0f, b2 = 0f;
                Synth("thunder", 3.5f, t =>
                {
                    b1 += (N() - b1) * 0.02f;
                    b2 += (b1 - b2) * 0.03f;
                    float crack = t < 0.15f ? N() * (1 - t / 0.15f) * 0.5f : 0f;
                    return (b2 * 9f * Env(t, 0.05f, 0.9f) + crack) * (0.7f + 0.3f * Mathf.Sin(TAU * 3f * t));
                });
            }

            float c1 = 0f, c2 = 0f;
            Synth("crowd", 8f, t =>
            {
                c1 += (N() - c1) * 0.04f;
                c2 += (c1 - c2) * 0.06f;
                float mod = 0.6f + 0.4f * Mathf.Sin(TAU * 0.7f * t) * Mathf.Sin(TAU * 1.9f * t + 1f);
                float voice = Mathf.Sin(TAU * (160 + 40 * Mathf.Sin(TAU * 0.5f * t)) * t) * 0.15f * Mathf.Max(0, Mathf.Sin(TAU * 0.33f * t));
                return (c2 * 2.5f + voice) * mod;
            }, true);

            // a gentle lute tune: 4 bars of arpeggios in D minor / F / C / A
            {
                float beat = 0.32f;
                int bars = 8, steps = 8;
                var d = new float[(int)(bars * steps * beat * SR)];
                float[][] chords =
                {
                    new[] { 146.8f, 220f, 293.7f, 349.2f }, new[] { 174.6f, 261.6f, 349.2f, 440f },
                    new[] { 130.8f, 196f, 261.6f, 329.6f }, new[] { 110f, 220f, 277.2f, 329.6f },
                    new[] { 146.8f, 220f, 293.7f, 349.2f }, new[] { 116.5f, 233.1f, 293.7f, 349.2f },
                    new[] { 130.8f, 196f, 261.6f, 329.6f }, new[] { 110f, 220f, 277.2f, 329.6f },
                };
                int[] pattern = { 0, 2, 1, 3, 2, 1, 3, 2 };
                float[] melody = { 587.3f, 0, 523.3f, 0, 440f, 0, 0, 0, 523.3f, 0, 587.3f, 0, 659.3f, 0, 0, 0 };
                for (int b = 0; b < bars; b++)
                    for (int st = 0; st < steps; st++)
                    {
                        int at = (int)((b * steps + st) * beat * SR);
                        var ch = chords[b];
                        Pluck(d, at, ch[pattern[st]], st == 0 ? 0.32f : 0.2f, 0.995f);
                        if (st == 0) Pluck(d, at, ch[0] * 0.5f, 0.28f, 0.997f);
                        int mi = (b % 2) * 8 + st;
                        if (b >= 4 && melody[mi] > 0) Pluck(d, at, melody[mi], 0.22f, 0.996f);
                    }
                Store("lute", d, true);
            }
            BuildMusic();
        }
    }
}
