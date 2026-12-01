using UnityEngine;

namespace Tavern
{
    /// <summary>Music that follows the clock: a bright morning tune, the day lute, an evening jig, a quiet night song and a dark one for storms.</summary>
    public partial class Sfx
    {
        /// <summary>Which tune fits the hour and the weather.</summary>
        string WantedTrack()
        {
            if (rainLevel >= 0.95f) return "m_storm";
            float h = DayTime.VisualHour;
            if (h >= 5 && h < 11) return "m_morning";
            if (h >= 11 && h < 18) return "lute";
            if (h >= 18 && h < 23) return "m_evening";
            return "m_night";
        }

        void UpdateMusic(float dt)
        {
            if (musA == null) return;
            string want = WantedTrack();
            if (want != curTrack && musFade >= 1f && clips.ContainsKey(want))
            {
                // swap: B starts the new tune silently, then the two crossfade
                var t = musA; musA = musB; musB = t;
                musA.clip = clips[want];
                musA.volume = 0f;
                musA.Play();
                curTrack = want;
                musFade = 0f;
            }
            if (musFade < 1f)
            {
                musFade = Mathf.Min(1f, musFade + dt / 4f);
                musA.volume = MusVol * TrackVol(curTrack) * musFade;
                musB.volume = musB.isPlaying ? musB.volume * (1f - Mathf.Min(1f, dt * 0.9f)) : 0f;
                if (musFade >= 1f) { musB.Stop(); musB.volume = 0f; }
            }
            else musA.volume = MusVol * TrackVol(curTrack);
        }

        static float TrackVol(string t) => t == "m_night" ? 0.85f : t == "m_storm" ? 0.8f : t == "m_evening" ? 1.05f : 1f;

        /// <summary>A soft sustained chord (sine pad) with slow attack and release, wrapped around the loop.</summary>
        static void Pad(float[] buf, int at, int len, float[] freqs, float vol)
        {
            int att = Mathf.Min(len / 3, SR / 2);
            for (int i = 0; i < len; i++)
            {
                float e = i < att ? i / (float)att : i > len - att ? (len - i) / (float)att : 1f;
                float t = i / (float)SR, v = 0f;
                foreach (float f in freqs) v += Mathf.Sin(TAU * f * t) + 0.25f * Mathf.Sin(TAU * f * 2.001f * t);
                buf[(at + i) % buf.Length] += v * vol * e;
            }
        }

        void Tune(string name, float beat, int steps, float[][] chords, int[] pattern, float[] melody, int melodyFrom, float padVol, float pluckVol, float melodyVol, float bassVol)
        {
            int bars = chords.Length;
            var d = new float[(int)(bars * steps * beat * SR)];
            int barLen = (int)(steps * beat * SR);
            for (int b = 0; b < bars; b++)
            {
                var ch = chords[b];
                if (padVol > 0) Pad(d, b * barLen, barLen + SR / 4, new[] { ch[1], ch[2], ch[3] }, padVol);
                for (int st = 0; st < steps; st++)
                {
                    int at = (int)((b * steps + st) * beat * SR);
                    int p = pattern[st % pattern.Length];
                    if (p >= 0) Pluck(d, at, ch[p], st == 0 ? pluckVol * 1.4f : pluckVol, 0.995f);
                    if (st == 0 && bassVol > 0) Pluck(d, at, ch[0] * 0.5f, bassVol, 0.997f);
                    int mi = (b * steps + st) % melody.Length;
                    if (b >= melodyFrom && melody[mi] > 0) Pluck(d, at, melody[mi], melodyVol, 0.996f);
                }
            }
            Store(name, d, true);
        }

        void BuildMusic()
        {
            // morning: G major, bright and unhurried
            float[] G = { 98f, 196f, 246.9f, 293.7f }, C = { 130.8f, 196f, 261.6f, 329.6f }, D = { 146.8f, 220f, 293.7f, 370f };
            float[] Em = { 164.8f, 196f, 246.9f, 329.6f }, Am = { 110f, 220f, 261.6f, 329.6f };
            Tune("m_morning", 0.27f, 8, new[] { G, C, D, Em, G, Am, D, G }, new[] { 0, 1, 2, 3, 2, 1, 2, 3 },
                new[] { 587.3f, 0, 659.3f, 0, 784f, 0, 0, 0, 659.3f, 0, 587.3f, 0, 523.3f, 0, 493.9f, 0,
                        587.3f, 0, 493.9f, 0, 440f, 0, 0, 0, 392f, 0, 440f, 0, 493.9f, 0, 0, 0 }, 2, 0.05f, 0.2f, 0.2f, 0.26f);

            // evening: a jig in A, six notes a bar, for the busy common room
            float[] A = { 110f, 220f, 277.2f, 329.6f }, Dm = { 146.8f, 220f, 293.7f, 370f }, E = { 164.8f, 246.9f, 329.6f, 415.3f }, Fs = { 185f, 277.2f, 370f, 440f };
            Tune("m_evening", 0.19f, 6, new[] { A, Dm, E, A, Fs, Dm, E, A }, new[] { 0, 2, 3, 1, 2, 3 },
                new[] { 659.3f, 554.4f, 659.3f, 880f, 0, 659.3f, 740f, 659.3f, 587.3f, 554.4f, 0, 493.9f,
                        659.3f, 0, 554.4f, 440f, 0, 554.4f, 587.3f, 0, 659.3f, 740f, 659.3f, 587.3f,
                        554.4f, 0, 659.3f, 880f, 0, 740f, 659.3f, 0, 587.3f, 554.4f, 493.9f, 0,
                        440f, 554.4f, 659.3f, 554.4f, 0, 0, 493.9f, 0, 554.4f, 440f, 0, 0 }, 0, 0f, 0.17f, 0.2f, 0.26f);

            // night: slow A minor with a soft pad, a few high notes like stars
            float[] F = { 87.3f, 174.6f, 261.6f, 349.2f }, Gn = { 98f, 196f, 246.9f, 293.7f }, Emn = { 82.4f, 164.8f, 246.9f, 329.6f };
            Tune("m_night", 0.55f, 4, new[] { Am, F, C, Gn, Am, F, Emn, Am }, new[] { 0, 2, 3, 2 },
                new[] { 0, 0, 659.3f, 0, 0, 523.3f, 0, 0, 0, 0, 587.3f, 0, 493.9f, 0, 0, 0 }, 2, 0.045f, 0.14f, 0.12f, 0.2f);

            // storm: low and brooding in D minor
            float[] Dmn = { 73.4f, 146.8f, 220f, 293.7f }, Bb = { 58.3f, 116.5f, 233.1f, 293.7f }, Gm = { 98f, 196f, 233.1f, 293.7f }, Aa = { 55f, 110f, 220f, 277.2f };
            Tune("m_storm", 0.5f, 4, new[] { Dmn, Bb, Gm, Aa, Dmn, Bb, Gm, Aa }, new[] { 1, -1, 2, 3 },
                new[] { 0, 0, 0, 0, 0, 0, 0, 0, 440f, 0, 349.2f, 0, 0, 0, 329.6f, 0 }, 4, 0.05f, 0.18f, 0.14f, 0.34f);
        }
    }
}
