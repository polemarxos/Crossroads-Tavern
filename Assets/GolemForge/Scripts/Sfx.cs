using System;
using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    /// <summary>All sound is synthesised at startup: no audio assets. Includes a low forge drone.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;
        const float TAU = 6.2831853f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource drone;
        readonly System.Random rng = new System.Random(5);
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        void Awake()
        {
            I = this;
            pool = new AudioSource[20];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool[i] = s;
            }
            BuildAll();
            drone = gameObject.AddComponent<AudioSource>();
            drone.clip = clips["drone"];
            drone.loop = true;
            drone.volume = 0.22f;
            drone.Play();
            ApplySettings();
        }

        public void ApplySettings() => AudioListener.volume = Save.Sound ? 1f : 0f;

        /// <summary>Plays a clip; very frequent sounds (hits) are rate-limited so a big fight doesn't get loud.</summary>
        public void Play(string name, float vol = 1f, float pitch = 1f, float minGap = 0f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            if (minGap > 0f)
            {
                if (lastPlayed.TryGetValue(name, out float t) && Time.unscaledTime - t < minGap) return;
                lastPlayed[name] = Time.unscaledTime;
            }
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = c;
            s.volume = Mathf.Clamp01(vol);
            s.pitch = pitch;
            s.Play();
        }

        float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        AudioClip Make(string name, float dur, Func<float, float, float> f)
        {
            int n = Mathf.CeilToInt(dur * SR);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                data[i] = Mathf.Clamp(f(t, t / dur), -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(data, 0);
            clips[name] = clip;
            return clip;
        }

        static float Env(float p, float attack = 0.02f) => Mathf.Min(1f, p / attack) * Mathf.Pow(1f - p, 2f);

        void BuildAll()
        {
            Make("tap", 0.06f, (t, p) => Mathf.Sin(TAU * 900 * t) * Env(p, 0.05f) * 0.4f);
            Make("ui", 0.08f, (t, p) => (Mathf.Sin(TAU * 660 * t) + 0.5f * Mathf.Sin(TAU * 1320 * t)) * Env(p, 0.05f) * 0.3f);
            Make("pick", 0.07f, (t, p) => Mathf.Sin(TAU * (500 + 400 * p) * t) * Env(p, 0.1f) * 0.35f);
            Make("drop", 0.1f, (t, p) => (Mathf.Sin(TAU * 180 * t) + Noise() * 0.3f) * Env(p, 0.02f) * 0.45f);
            Make("spawn", 0.18f, (t, p) => (Mathf.Sin(TAU * 240 * t) * 0.6f + Noise() * 0.25f * (1 - p)) * Env(p, 0.01f) * 0.4f);
            // a bright two-note chime
            Make("merge", 0.35f, (t, p) =>
            {
                float a = Mathf.Sin(TAU * 523.25f * t) * (t < 0.1f ? 1f : 0.3f);
                float b = t > 0.08f ? Mathf.Sin(TAU * 783.99f * t) : 0f;
                return (a + b + 0.3f * Mathf.Sin(TAU * 1567.98f * t)) * Env(p, 0.02f) * 0.32f;
            });
            // rumbling rise + chord
            Make("summon", 0.9f, (t, p) =>
            {
                float rumble = Noise() * 0.35f * (1 - p) * Mathf.Min(1, p * 6);
                float sweep = Mathf.Sin(TAU * (90 + 140 * p) * t) * 0.6f;
                float chord = p > 0.3f ? (Mathf.Sin(TAU * 196 * t) + Mathf.Sin(TAU * 293.66f * t) + Mathf.Sin(TAU * 392 * t)) * 0.22f : 0f;
                return (rumble + sweep + chord) * Env(p, 0.08f) * 0.55f;
            });
            Make("hit", 0.09f, (t, p) => (Noise() * 0.6f + Mathf.Sin(TAU * 140 * t)) * Env(p, 0.01f) * 0.35f);
            Make("zap", 0.14f, (t, p) => (Mathf.Sin(TAU * (1400 - 900 * p) * t) * 0.5f + Noise() * 0.25f) * Env(p, 0.01f) * 0.3f);
            Make("burn", 0.25f, (t, p) => Noise() * Env(p, 0.05f) * 0.35f * (0.5f + 0.5f * Mathf.Sin(TAU * 30 * t)));
            Make("heal", 0.3f, (t, p) => Mathf.Sin(TAU * (600 + 300 * p) * t) * Env(p, 0.2f) * 0.18f);
            Make("die", 0.3f, (t, p) => (Noise() * 0.5f + Mathf.Sin(TAU * (220 - 150 * p) * t)) * Env(p, 0.01f) * 0.4f);
            Make("crumble", 0.6f, (t, p) => Noise() * Env(p, 0.02f) * 0.5f * (0.6f + 0.4f * Mathf.Sin(TAU * 13 * t)));
            Make("breach", 0.9f, (t, p) => (Mathf.Sin(TAU * (70 - 30 * p) * t) + Noise() * 0.4f) * Env(p, 0.01f) * 0.8f);
            Make("curse", 0.5f, (t, p) => (Mathf.Sin(TAU * 330 * t + 4 * Mathf.Sin(TAU * 7 * t)) * 0.5f) * Env(p, 0.1f) * 0.4f);
            Make("overheat", 0.7f, (t, p) => (Noise() * 0.5f + Mathf.Sin(TAU * 110 * t) * 0.5f) * Env(p, 0.05f) * 0.5f);
            Make("stomp", 0.45f, (t, p) => (Mathf.Sin(TAU * (60 + 40 * (1 - p)) * t) + Noise() * 0.5f * (1 - p)) * Env(p, 0.01f) * 0.7f);
            Make("horn", 1.1f, (t, p) =>
            {
                float f = 146.83f;
                float s = Mathf.Sin(TAU * f * t) + 0.5f * Mathf.Sin(TAU * f * 2 * t) + 0.25f * Mathf.Sin(TAU * f * 3 * t);
                return s * Mathf.Min(1f, p * 8f) * Mathf.Min(1f, (1 - p) * 3f) * 0.28f;
            });
            Make("win", 1.4f, (t, p) =>
            {
                float[] notes = { 392f, 493.88f, 587.33f, 783.99f };
                int i = Mathf.Min(3, (int)(t / 0.18f));
                float lp = (t - i * 0.18f) / (i == 3 ? 0.86f : 0.18f);
                return Mathf.Sin(TAU * notes[i] * t) * Mathf.Pow(1f - Mathf.Clamp01(lp), 1.5f) * 0.35f;
            });
            Make("lose", 1.3f, (t, p) =>
            {
                float[] notes = { 293.66f, 261.63f, 220f, 174.61f };
                int i = Mathf.Min(3, (int)(t / 0.25f));
                return Mathf.Sin(TAU * notes[i] * t) * (1f - p) * 0.35f;
            });
            Make("drone", 4f, (t, p) =>
            {
                // seamless loop: whole-cycle frequencies over 4 s
                float s = Mathf.Sin(TAU * 55f * t) * 0.5f + Mathf.Sin(TAU * 82.5f * t) * 0.25f + Mathf.Sin(TAU * 110.25f * t) * 0.12f;
                return s * (0.7f + 0.3f * Mathf.Sin(TAU * 0.5f * t)) * 0.35f;
            });
        }
    }
}
