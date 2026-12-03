using System;
using UnityEngine;

namespace Tavern
{
    /// <summary>
    /// Tavern Wonders: four great buildings with five stages each, built one stage at a time for huge sums.
    /// They belong to this tavern: selling it starts them over.
    /// </summary>
    public static class Wonders
    {
        public const int Count = 4, Stages = 5;
        public const int Castle = 0, Cathedral = 1, Harbour = 2, Tower = 3;
        public static readonly string[] Name = { "Castle Keep", "Cathedral", "Sky Harbour", "Wizard Tower" };
        public static readonly string[] Icon = { "warrior", "heart", "wagon", "mage" };
        public static readonly string[] Per =
        {
            "+6% hero power per stage",
            "-10% death risk and 10% faster healing per stage",
            "+8% caravan profit per stage; stage 3 opens the Overseas route",
            "+5% quest XP and +1% Mythic chance from bosses per stage",
        };
        public static readonly string[] Crown =
        {
            "Stage 5: one more party can quest at once",
            "Stage 5: once a day, bring a fallen hero back from the Memorial Wall",
            "Stage 5: a 4th wagon for the caravans",
            "Stage 5: a free 1-hour hourglass every day, and Mythic gear in the Bazaar every day",
        };
        static readonly double[] Hours = { 0.5, 1, 2, 4, 8 };       // cost in hours of income
        static readonly double[] Secs = { 3600, 7200, 14400, 28800, 43200 };

        public static bool Unlocked(State s) => s.region > 0 || Sim.CanSell(s);
        public static int Lv(State s, int w) => s.wonders != null && w < s.wonders.Length ? s.wonders[w] : 0;
        public static bool Building(State s) => s.wonderBuild >= 0;
        public static int StartedMask(State s) { int m = 0; for (int w = 0; w < Count; w++) if (Lv(s, w) > 0 || s.wonderBuild == w) m |= 1 << w; return m; }

        public static double Cost(State s, int w)
        {
            int k = Mathf.Clamp(Lv(s, w), 0, Stages - 1);
            return Math.Floor(Math.Max(1e6 * Sim.CM(s) * Math.Pow(2.2, k), Sim.Income(s) * 3600 * Hours[k]));
        }
        public static double BuildSecs(State s, int w) => Secs[Mathf.Clamp(Lv(s, w), 0, Stages - 1)];

        public static bool Start(State s, int w)
        {
            if (!Unlocked(s) || Building(s) || Lv(s, w) >= Stages || !Sim.Pay(s, Cost(s, w))) return false;
            s.wonderBuild = w;
            s.wonderStart = Clock.Now;
            s.wonderEnd = Clock.Now + BuildSecs(s, w);
            return true;
        }

        public static void Tick(State s, double now)
        {
            if (!Building(s) || now < s.wonderEnd) return;
            int w = s.wonderBuild;
            s.wonders[w]++;
            s.wonderBuild = -1;
            s.st.wonderStages++;
            Rank.Add(s, 100 * s.wonders[w]);
            Sim.News.Add(s.wonders[w] >= Stages ? "The " + Name[w] + " is complete! " + Crown[w].Substring(9) : "Stage " + s.wonders[w] + " of the " + Name[w] + " is finished.");
        }

        // ---- effects
        public static float Power(State s) => 0.06f * Lv(s, Castle);
        public static int ExtraParty(State s) => Lv(s, Castle) >= Stages ? 1 : 0;
        public static float DeathMul(State s) => 1f - 0.1f * Lv(s, Cathedral);
        public static float HealMul(State s) => 1f - 0.1f * Lv(s, Cathedral);
        public static double CaravanMul(State s) => 1 + 0.08 * Lv(s, Harbour);
        public static bool Overseas(State s) => Lv(s, Harbour) >= 3;
        public static int ExtraWagon(State s) => Lv(s, Harbour) >= Stages && s.wagons > 0 ? 1 : 0;
        public static float Xp(State s) => 0.05f * Lv(s, Tower);
        public static double MythicBonus(State s) => 0.01 * Lv(s, Tower);
        public static bool TowerDone(State s) => Lv(s, Tower) >= Stages;

        /// <summary>The Wizard Tower's daily hourglass.</summary>
        public static bool DailyGlass(State s)
        {
            if (!TowerDone(s) || s.towerDay == Sim.Today()) return false;
            s.towerDay = Sim.Today();
            Warps.Give(s, 0);
            return true;
        }

        // ---- the Cathedral's revival
        public static bool CanRevive(State s) => Lv(s, Cathedral) >= Stages && s.reviveDay != Sim.Today() && s.fallen.Count > 0 && Sim.FreeRoom(s) >= 0;

        public static Hero Revive(State s, int idx)
        {
            if (!CanRevive(s) || idx < 0 || idx >= s.fallen.Count) return null;
            var f = s.fallen[idx];
            var r = new System.Random();
            var h = Sim.NewHero(s, 0, r);
            int sp = f.name.IndexOf(' ');
            h.first = sp > 0 ? f.name.Substring(0, sp) : f.name;
            h.epithet = sp > 0 ? f.name.Substring(sp + 1) : h.epithet;
            h.gender = Names.IsFemale(h.first) ? 2 : 1;
            for (int c = 0; c < ClassInfo.Count; c++) if (ClassInfo.Name((HeroClass)c) == f.cls) h.cls = (HeroClass)c;
            h.level = Mathf.Min(Sim.MaxLevel(s), Mathf.Max(1, f.level));
            for (int t = 0; t < Skills.Levels.Length; t++) h.skills[t] = h.level >= Skills.Levels[t] ? r.Next(2) : -1;
            s.fallen.RemoveAt(idx);
            s.candidates.Insert(0, h);
            Sim.Hire(s, 0);
            s.reviveDay = Sim.Today();
            return h;
        }
    }
}
