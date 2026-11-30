using System;
using UnityEngine;

namespace Tavern
{
    /// <summary>
    /// Time of day follows the phone's clock. Evenings are busy (more income and tips), the merchant gives
    /// morning discounts, and night hunts (21:00–05:00) offer richer, deadlier quests.
    /// </summary>
    public static class DayTime
    {
        public static float Hour => (float)DateTime.Now.TimeOfDay.TotalHours;
        /// <summary>Settings › sky preview: shows another time of day in the 3D view only (gameplay keeps the real clock).</summary>
        public static float Preview = -1f;
        public static float VisualHour => Preview >= 0 ? Preview : Hour;

        public static string Phase(float h) =>
            h < 5 ? "Night" : h < 7 ? "Dawn" : h < 12 ? "Morning" : h < 17 ? "Afternoon" : h < 21 ? "Evening" : "Night";

        /// <summary>0 in full daylight, 1 in deep night, smooth at dawn and dusk.</summary>
        public static float Night01(float h)
        {
            if (h >= 7 && h <= 18.5f) return 0f;
            if (h > 18.5f && h < 21) return Mathf.SmoothStep(0, 1, (h - 18.5f) / 2.5f);
            if (h >= 5 && h < 7) return Mathf.SmoothStep(1, 0, (h - 5) / 2f);
            return 1f;
        }

        public static bool NightNow => Hour >= 21 || Hour < 5;
        public static bool Evening => Hour >= 17 && Hour < 21;
        public static bool Morning => Hour >= 6 && Hour < 11;
        public static bool Busy => Hour >= 17 || Hour < 1;

        public static double IncomeMul => Evening ? 1.3 : (Hour >= 21 || Hour < 1) ? 1.15 : 1.0;
        public static double TipMul => Evening ? 1.5 : (Hour >= 21 || Hour < 1) ? 1.25 : 1.0;
        public static double MerchantMul => Morning ? 0.8 : 1.0;

        public static string Bonus()
        {
            if (Evening) return "evening rush: +30% income, +50% tips";
            if (Hour >= 21 || Hour < 1) return "late crowd: +15% income, +25% tips";
            if (Morning) return "morning: the merchant gives 20% off";
            return null;
        }

        /// <summary>Which night it is (the date the night started), so night hunts reset once per night.</summary>
        public static int NightKey
        {
            get
            {
                var d = DateTime.Now;
                if (d.Hour < 5) d = d.AddDays(-1);
                return d.Year * 10000 + d.Month * 100 + d.Day;
            }
        }

        public static double SecondsUntilNight
        {
            get
            {
                var now = DateTime.Now;
                var t = now.Date.AddHours(21);
                if (now > t) t = t.AddDays(1);
                return (t - now).TotalSeconds;
            }
        }

        static readonly string[] NightName = { "Moonlit", "Midnight" };

        /// <summary>A night hunt: a harder version of one of your top quests with better loot and more danger.</summary>
        public static QuestDef NightDef(State s, int i)
        {
            int top = 0;
            for (int k = 0; k < 10; k++) if (Sim.Unlocked(s, k)) top = k;
            var b = Sim.Reg(s).quests[Mathf.Clamp(top - i, 0, 9)].Clone();
            b.boss = false;
            b.tag = "Night hunt";
            b.name = NightName[i % 2] + " " + b.name;
            b.blurb = i == 0 ? "Under the full moon the foes are bolder, and so is the treasure." : "Strike while the world sleeps. Bring torches.";
            b.power *= 1.4; b.gold *= 2.5; b.xp = (int)(b.xp * 1.6f); b.rarityBoost = 1; b.risk = 1.3f;
            b.seconds = Math.Max(600, b.seconds / 2);
            b.id = "night" + i;
            return b;
        }

        public static bool NightAvailable(State s, int i) => NightNow && (s.nightKey != NightKey || (s.nightDone & (1 << i)) == 0);
    }
}
