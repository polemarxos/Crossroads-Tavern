using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>
    /// The tip jar: a big button on the main view that's easy to tap for gold, with a combo for fast tapping
    /// and a jackpot every 30 taps in a row. Now and then a coin purse appears somewhere: tap it for a bonus.
    /// </summary>
    public partial class GameManager
    {
        int combo;
        float comboT, jarPulse, purseT = 90f, purseLife;
        Vector2 purseAt;
        readonly List<(Vector2 p, string text, float t, Color c)> jarPops = new List<(Vector2, string, float, Color)>();
        const float ComboWindow = 1.3f;
        const int JackpotEvery = 30;

        public static float ComboMul(int c) => 1f + Mathf.Min(c, 50) * 0.04f;   // up to ×3

        void TipJarUpdate(float dt)
        {
            comboT -= dt;
            if (comboT <= 0) combo = 0;
            jarPulse = Mathf.Max(0, jarPulse - dt * 4);
            for (int i = jarPops.Count - 1; i >= 0; i--)
            {
                var p = jarPops[i];
                p.t += dt;
                if (p.t > 1.1f) jarPops.RemoveAt(i); else jarPops[i] = p;
            }
            if (purseLife > 0) { purseLife -= dt; return; }
            purseT -= dt;
            if (purseT <= 0 && screen == Screen2.None && !Modal)
            {
                purseT = Random.Range(120f, 240f);
                purseLife = 9f;
                purseAt = new Vector2(Random.Range(90f, VW - 190f), Random.Range(TopInset + TopH + 120f, PanelBottom - 330f));
            }
        }

        Rect JarRect => R(VW - 150, PanelBottom - 150, 136, 136);

        void TipJar()
        {
            if (screen != Screen2.None || Modal) return;
            var r = JarRect;
            if (Event.current.type == EventType.Repaint) tagRects.Add(r);
            float s = 1f + jarPulse * 0.12f;
            var dr = new Rect(r.center.x - r.width * s / 2, r.center.y - r.height * s / 2, r.width * s, r.height * s);
            GUI.Box(dr, GUIContent.none, combo >= 10 ? sTagHi : sTag);
            Icon("coin", new Rect(dr.x + dr.width * 0.2f, dr.y + dr.height * 0.12f, dr.width * 0.6f, dr.height * 0.6f));
            Label(new Rect(dr.x, dr.y + dr.height * 0.68f, dr.width, dr.height * 0.3f), combo > 1 ? "×" + ComboMul(combo).ToString("0.0") : "Tips", TextStyle(fBold, 20, TextAnchor.MiddleCenter, combo >= 10 ? cGold : cCream));
            // combo bar towards the next jackpot
            if (combo > 0)
            {
                float p = (combo % JackpotEvery) / (float)JackpotEvery;
                Bar(R(VW - 150, PanelBottom - 10, 136, 10), p, cGold);
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) TapJar(r);

            // the coin purse
            if (purseLife > 0)
            {
                float bob = Mathf.Sin(Time.time * 5) * 6;
                var pr = R(purseAt.x, purseAt.y + bob, 100, 100);
                if (Event.current.type == EventType.Repaint) tagRects.Add(pr);
                var old = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(purseLife));
                GUI.Box(pr, GUIContent.none, sTagHi);
                Icon("chest", new Rect(pr.x + pr.width * 0.15f, pr.y + pr.height * 0.12f, pr.width * 0.7f, pr.height * 0.7f));
                GUI.color = old;
                if (GUI.Button(pr, GUIContent.none, GUIStyle.none))
                {
                    double g = System.Math.Floor(System.Math.Max(50 * Sim.CM(S), Sim.Income(S) * Random.Range(60f, 180f)));
                    Sim.AddGold(S, g);
                    purseLife = 0;
                    Sfx.I.Play("coins", 0.8f); Haptics.Buzz();
                    jarPops.Add((pr.center, "+" + Num.F(g), 0f, Pal.H("FFD36B")));
                    Toast("A patron's lost purse: +" + Num.F(g) + " gold!");
                }
            }

            foreach (var p in jarPops)
            {
                var c = p.c; c.a = 1f - p.t / 1.1f;
                Label(new Rect(p.p.x - 150 * ui, p.p.y - 60 * ui - p.t * 90 * ui, 300 * ui, 50 * ui), "<b>" + p.text + "</b>", TextStyle(fBold, 30, TextAnchor.MiddleCenter, c));
            }
        }

        void TapJar(Rect r)
        {
            combo = comboT > 0 ? combo + 1 : 1;
            comboT = ComboWindow;
            jarPulse = 1f;
            double tip = Sim.TapTip(S) * ComboMul(combo);
            Sim.AddGold(S, tip);
            S.taps++;
            Rank.Add(S, 0.5);
            Sfx.I.Play("coin", 0.6f, 0.9f + Mathf.Min(combo, 40) * 0.012f);
            jarPops.Add((new Vector2(r.center.x + Random.Range(-30f, 30f) * ui, r.y), "+" + Num.F(tip), 0f, Pal.H("FFD36B")));
            if (combo % JackpotEvery == 0)
            {
                double jp = System.Math.Floor(System.Math.Max(100 * Sim.CM(S), Sim.Income(S) * 60));
                Sim.AddGold(S, jp);
                Sfx.I.Play("coins", 0.9f); Haptics.Buzz();
                jarPops.Add((new Vector2(r.center.x - 120 * ui, r.y - 40 * ui), "JACKPOT +" + Num.F(jp), 0f, Pal.H("FFB347")));
            }
        }
    }
}
