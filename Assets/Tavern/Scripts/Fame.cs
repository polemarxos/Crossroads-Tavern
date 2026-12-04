using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    [Serializable]
    public class Statue
    {
        public string name, how;
        public int cls, gender, look, level, quests;
    }

    /// <summary>
    /// Hall of Fame: statues for heroes who retired or fell at level 15 or higher (each +1% power and +1% gold, up to 25),
    /// and the tavern's records across every run.
    /// </summary>
    public static class Fame
    {
        public const int MinLevel = 15, MaxBonus = 25;

        public static void Add(State s, Hero h, string how)
        {
            if (h == null || h.level < MinLevel) return;
            s.statues.Insert(0, new Statue { name = h.Name, how = how, cls = (int)h.cls, gender = h.gender, look = h.look, level = h.level, quests = h.wins });
            if (s.statues.Count > 60) s.statues.RemoveAt(s.statues.Count - 1);
        }

        public static int Count(State s) => Mathf.Min(MaxBonus, s.statues.Count);
        public static float Power(State s) => 0.01f * Count(s);
        public static double GoldMul(State s) => 1.0 + 0.01 * Count(s);

        /// <summary>Keeps the all-time records up to date (called every few seconds).</summary>
        public static void Track(State s)
        {
            foreach (var h in s.heroes) { if (h.level > s.bestLevel) s.bestLevel = h.level; if (h.wins > s.mostQuests) s.mostQuests = h.wins; }
            if (s.runGold > s.bestRunGold) s.bestRunGold = s.runGold;
            if (s.rep > s.bestRep) s.bestRep = s.rep;
        }

        /// <summary>Old saves: mentors and fallen heroes of level 15+ get their statues once.</summary>
        public static void Init(State s)
        {
            if (s.hofInit) return;
            s.hofInit = true;
            foreach (var m in s.mentors)
                if (m.level >= MinLevel) s.statues.Add(new Statue { name = m.name, how = "Retired as a mentor", cls = m.clsId, gender = Names.IsFemale(m.name.Split(' ')[0]) ? 2 : 1, look = m.name.GetHashCode() & 0xFFFF, level = m.level });
            foreach (var f in s.fallen)
            {
                if (f.level < MinLevel) continue;
                int c = 0; for (int k = 0; k < ClassInfo.Count; k++) if (ClassInfo.Name((HeroClass)k) == f.cls) c = k;
                s.statues.Add(new Statue { name = f.name, how = "Fell at " + f.quest, cls = c, gender = Names.IsFemale(f.name.Split(' ')[0]) ? 2 : 1, look = f.name.GetHashCode() & 0xFFFF, level = f.level });
            }
        }

        public static Hero AsHero(Statue st) => new Hero { first = st.name, cls = (HeroClass)st.cls, gender = st.gender, look = st.look, level = st.level };
    }
}
