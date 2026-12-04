using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    // ================================================================== training yard
    public static class Yard
    {
        public const int MaxLevel = 5;
        public static double Cost(State s) => Math.Floor(6000 * Math.Pow(3, s.yard) * Sim.CM(s));
        /// <summary>Rest XP multiplier for heroes at home.</summary>
        public static float RestMul(State s) => 1f + 0.25f * s.yard;
        /// <summary>Extra levels for new recruits.</summary>
        public static int RecruitBonus(State s) => 2 * s.yard;
        public const double SparCooldown = 3600;

        public static bool Build(State s)
        {
            if (s.yard >= MaxLevel || !Sim.Pay(s, Cost(s))) return false;
            s.yard++;
            return true;
        }

        public static double SparCost(State s) => Math.Floor(Math.Max(100 * Sim.CM(s), Sim.Income(s) * 120));
        public static int SparXp(State s, Hero h) => Mathf.RoundToInt(Sim.XpNeed(h.level) * (0.25f + 0.04f * s.yard));
        public static bool CanSpar(State s, Hero h) => s.yard > 0 && h.Home && h.level < Sim.MaxLevel(s) && Clock.Now >= h.sparAt;

        /// <summary>A sparring session: costs gold, gives a good chunk of XP, then the hero needs an hour.</summary>
        public static int Spar(State s, Hero h)
        {
            if (!CanSpar(s, h) || !Sim.Pay(s, SparCost(s))) return -1;
            int before = h.level;
            Sim.AddXp(s, h, SparXp(s, h));
            h.sparAt = Clock.Now + SparCooldown;
            s.spars++;
            return h.level - before;
        }
    }

    // ================================================================== trade caravans
    [Serializable]
    public class Caravan
    {
        public int route, escort, seed;
        public double start, end, invest;
    }

    public static class Caravans
    {
        public const int MaxLevel = 3;
        public static readonly string[] Route = { "Forest villages", "Dwarven holds", "Desert bazaar", "Moor monasteries", "Overseas lands" };
        public static readonly string[] Goods = { "honey, wool and cheese", "ale, iron and gemstones", "spices, silk and glass", "candles, ink and old relics", "pearls, dragon glass and star maps" };
        static readonly double[] Secs = { 3600, 7200, 14400, 28800, 43200 };
        static readonly double[] Mul = { 1.5, 1.7, 1.95, 2.3, 2.7 };
        static readonly double[] Risk = { 0.10, 0.15, 0.22, 0.30, 0.25 };
        public static bool RouteOpen(State s, int r) => r < 4 || Wonders.Overseas(s);

        public static double Cost(State s) => Math.Floor(8000 * Math.Pow(3.5, s.wagons) * Sim.CM(s));
        public static bool Build(State s)
        {
            if (s.wagons >= MaxLevel || !Sim.Pay(s, Cost(s))) return false;
            s.wagons++;
            return true;
        }

        public static double Seconds(int route) => Secs[route];
        public static double Invest(State s, int route) => Math.Floor(Math.Max(200 * Sim.CM(s), Sim.Income(s) * Secs[route] * 0.25));
        public static double Return(State s, int route) => Math.Floor(Invest(s, route) * Mul[route] * Wonders.CaravanMul(s) * Rank.CaravanMul(s));
        public static float RiskOf(State s, int route, bool escorted) => (float)(Risk[route] * (escorted ? 0.2 : 1.0) * Staff.LossMul(s));
        public static int Wagons(State s) => s.wagons + Wonders.ExtraWagon(s);
        public static bool Free(State s) => s.caravans.Count < Wagons(s);

        public static bool Send(State s, int route, Hero escort, double startAt = -1)
        {
            if (!Free(s) || s.caravans.Exists(c => c.route == route)) return false;
            if (escort != null && !escort.Home) return false;
            double inv = Invest(s, route);
            if (!Sim.Pay(s, inv)) return false;
            double t0 = startAt > 0 ? startAt : Clock.Now;
            var c = new Caravan { route = route, start = t0, end = t0 + Secs[route], invest = inv, seed = UnityEngine.Random.Range(1, 1 << 30) };
            if (escort != null)
            {
                c.escort = escort.id;
                escort.status = 3; escort.busyUntil = c.end; escort.busyWhat = "guarding the caravan to the " + Route[route].ToLower();
            }
            s.caravans.Add(c);
            return true;
        }

        /// <summary>Caravans that are home: pay out (or count the losses to bandits).</summary>
        public static void Tick(State s, double now)
        {
            for (int guard = 0; guard < 300; guard++)
            {
                Caravan c = null;
                foreach (var x in s.caravans) if (x.end <= now && (c == null || x.end < c.end)) c = x;
                if (c == null) break;
                s.caravans.Remove(c);
                var r = new System.Random(c.seed);
                var esc = c.escort != 0 ? s.HeroById(c.escort) : null;
                double back = Math.Floor(c.invest * Mul[c.route] * Wonders.CaravanMul(s) * Rank.CaravanMul(s) * (0.9 + r.NextDouble() * 0.25));
                bool raided = r.NextDouble() < Risk[c.route] * (esc != null ? 0.2 : 1.0) * Staff.LossMul(s);
                string msg;
                if (raided) { back = Math.Floor(back * 0.35); msg = "Bandits raided the caravan from the " + Route[c.route].ToLower() + "! Only " + Num.F(back) + " gold was saved."; }
                else msg = "The caravan is back from the " + Route[c.route].ToLower() + " with " + Goods[c.route] + ": +" + Num.F(back) + " gold";
                Sim.AddGold(s, back);
                int scrap = 2 + c.route * 3;
                s.scrap += scrap;
                if (!raided && r.NextDouble() < 0.12 + 0.06 * c.route)
                {
                    var it = Gear.Make(s, Goals.TopPower(s), r, 1 + c.route / 2, Math.Max(2, Gear.RollRarity(r, 1 + c.route)));
                    if (Gear.Add(s, it)) msg += ", and " + it.name + " from a far market";
                }
                if (esc != null) Sim.AddXp(s, esc, 40 + 60 * c.route * (1 + s.region));
                s.st.caravans++;
                Rank.Add(s, 10 + 10 * c.route);
                // auto-caravans: the wagon goes straight back out on the same road (the guard too, if home)
                if (s.autoCaravans && s.gold - Invest(s, c.route) >= (s.steward ? Steward.Reserve(s) : 0))
                {
                    if (esc != null && !esc.Home) esc = null;
                    if (Send(s, c.route, esc, c.end)) msg += ". It set out again";
                }
                Sim.News.Add(msg + ".");
            }
        }
    }

    // ================================================================== bestiary
    [Serializable]
    public class Beast
    {
        public string id;
        public int kills;
    }

    public static class Bestiary
    {
        public const int Studied = 5, Mastered = 15;

        public static int Kills(State s, string id) { var b = s.beasts.Find(x => x.id == id); return b != null ? b.kills : 0; }

        public static bool Known(string id)
        {
            foreach (var reg in Regions.All) foreach (var q in reg.quests) if (q.id == id) return true;
            return false;
        }

        public static string Record(State s, QuestDef q)
        {
            if (q == null || !Known(q.id)) return null;
            var b = s.beasts.Find(x => x.id == q.id);
            if (b == null) { b = new Beast { id = q.id }; s.beasts.Add(b); }
            b.kills++;
            if (b.kills == 1) return "New bestiary entry: <b>" + q.name + "</b>";
            if (b.kills == Studied) return "Bestiary: <b>" + q.name + "</b> studied (+gold)";
            if (b.kills == Mastered) return "Bestiary: <b>" + q.name + "</b> mastered! (+10% power against it)";
            return null;
        }

        public static string Tier(int kills) => kills >= Mastered ? "Mastered" : kills >= Studied ? "Studied" : kills > 0 ? "Seen" : "Unknown";

        public static int Count(State s, int region, int min)
        {
            int n = 0;
            foreach (var q in Regions.All[region].quests) if (Kills(s, q.id) >= min) n++;
            return n;
        }

        /// <summary>+0.5% quest gold for each studied beast.</summary>
        public static float Gold(State s) { int n = 0; foreach (var b in s.beasts) if (b.kills >= Studied) n++; return 0.005f * n; }

        /// <summary>Party power against one quest: +10% if mastered, plus +3% per complete page (all ten seen).</summary>
        public static float Power(State s, QuestDef q)
        {
            float p = Kills(s, q.id) >= Mastered ? 0.1f : 0f;
            for (int r = 0; r < Regions.All.Length; r++) if (Count(s, r, 1) >= 10) p += 0.03f;
            return p;
        }

        public static bool PageDone(State s, int region) => Count(s, region, 1) >= 10;
        public static bool PageClaimed(State s, int region) => (s.beastPages & (1 << region)) != 0;

        public static string ClaimPage(State s, int region)
        {
            if (!PageDone(s, region) || PageClaimed(s, region)) return null;
            s.beastPages |= 1 << region;
            double g = Math.Floor(Math.Max(2000 * Sim.CM(s), Sim.Income(s) * 1200));
            Sim.AddGold(s, g);
            s.scrap += 25;
            var it = Gear.Make(s, Goals.TopPower(s), new System.Random(), 2, 3);
            Gear.Add(s, it);
            Rank.Add(s, 200);
            Warps.Give(s, 1);
            return "+" + Num.F(g) + " gold, 25 scrap, " + Gear.Colored(it) + " and a 4-hour hourglass";
        }
    }

    // ================================================================== weddings
    public static class Weddings
    {
        public static bool Married(State s, Hero h) => s.bonds.Exists(b => b.married && (b.a == h.id || b.b == h.id));

        public static bool CanWed(State s, Bond b)
        {
            if (b.rival || b.married || b.points < Bonds.Sworn) return false;
            var x = s.HeroById(b.a); var y = s.HeroById(b.b);
            return x != null && y != null && !Married(s, x) && !Married(s, y);
        }

        public static double Cost(State s) => Math.Floor(Math.Max(3000 * Sim.CM(s), Sim.Income(s) * 900));

        public static bool Wed(State s, Bond b)
        {
            if (!CanWed(s, b)) return false;
            var x = s.HeroById(b.a); var y = s.HeroById(b.b);
            if (!x.Home || !y.Home || !Sim.Pay(s, Cost(s))) return false;
            b.married = true;
            s.buffMul = 2; s.buffUntil = Clock.Now + 3600; s.buffName = "Wedding feast";
            s.weddings++;
            Rank.Add(s, 150);
            return true;
        }
    }
}
