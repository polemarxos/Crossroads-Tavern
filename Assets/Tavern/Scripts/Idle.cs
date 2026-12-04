using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>What happened while the player was away (or during a time warp).</summary>
    public class AwayReport
    {
        public double secs, gold;
        public int won, lost, levels, items, upgrades;
        public readonly List<string> lines = new List<string>();
        public bool Empty => gold <= 0 && won + lost + levels + items + upgrades == 0 && lines.Count == 0;
    }

    // ================================================================== quest master
    public static class QuestMaster
    {
        public static double Cost(State s) => Math.Floor(12000 * Sim.CM(s));
        public static bool Hire(State s) { if (s.questMaster || !Sim.Pay(s, Cost(s))) return false; s.questMaster = true; return true; }
        /// <summary>Below this chance the Quest Master won't send the party again.</summary>
        public const double SafeChance = 0.55;

        /// <summary>
        /// Collects every repeating quest that is done by <paramref name="now"/> and sends the same party out again,
        /// starting from the moment they came home, so it chains while the game is closed.
        /// </summary>
        public static List<QuestResult> Cycle(State s, double now, AwayReport rep, List<List<Hero>> restarted = null)
        {
            var results = new List<QuestResult>();
            if (!s.questMaster) return results;
            for (int guard = 0; guard < 400; guard++)
            {
                ActiveQuest a = null;
                foreach (var x in s.active) if (x.repeat && x.kind == 0 && x.end <= now && (a == null || x.end < a.end)) a = x;
                if (a == null) break;
                int qi = a.quest;
                double back = a.end;
                var res = Sim.Resolve(s, a);
                results.Add(res);
                s.autoQuests++;
                foreach (var h in res.party) if (s.heroes.Contains(h)) Gear.AutoEquip(s, h);
                if (rep != null)
                {
                    if (res.success) rep.won++; else rep.lost++;
                    rep.items += res.items.Count;
                    foreach (var it in res.items) if (it.rarity >= 3) rep.lines.Add(Gear.Colored(it) + " from " + res.quest.name);
                    foreach (var d in res.dead) rep.lines.Add("<color=#FF8A70>" + d + " fell on " + res.quest.name + ".</color>");
                }
                // send them again if everyone is home and healthy, and it's not too risky
                var party = res.party.FindAll(h => s.heroes.Contains(h) && h.Home);
                if (party.Count == 0 || party.Count < res.party.Count) { if (rep != null) rep.lines.Add("The party from " + res.quest.name + " came home hurt and is resting."); continue; }
                var q = Sim.Reg(s).quests[Mathf.Clamp(qi, 0, 9)];
                double ch = Sim.Chance(s, q, party, Sim.MealFor(s, party.Count), Skills.For(s, party));
                if (ch < SafeChance) { if (rep != null) rep.lines.Add("The Quest Master stopped " + q.name + ": too risky now (" + Mathf.RoundToInt((float)ch * 100) + "%)."); continue; }
                if (Sim.Start(s, 0, qi, party, back))
                {
                    s.active[s.active.Count - 1].repeat = true;
                    restarted?.Add(party);
                }
            }
            return results;
        }
    }

    // ================================================================== steward
    public static class Steward
    {
        public static readonly string[] What = { "Common room", "Cellar", "Rooms", "Kitchen", "Quest board" };
        public static readonly int[] ReserveMin = { 0, 10, 60, 240 };
        public static double Cost(State s) => Math.Floor(20000 * Sim.CM(s));
        public static bool Hire(State s) { if (s.steward || !Sim.Pay(s, Cost(s))) return false; s.steward = true; s.stewardMask = 31; return true; }
        public static bool On(State s, int i) => (s.stewardMask & (1 << i)) != 0;
        public static double Reserve(State s) => Sim.Income(s) * 60 * ReserveMin[Mathf.Clamp(s.stewardReserve, 0, ReserveMin.Length - 1)];

        /// <summary>Buys the cheapest enabled upgrade it can afford above the reserve. Returns what it bought, or null.</summary>
        public static string BuyOne(State s)
        {
            if (!s.steward || !s.stewardOn) return null;
            double budget = s.gold - Reserve(s);
            if (budget <= 0) return null;
            int pick = -1, slot = -1; double best = double.MaxValue;
            void Try(int kind, double cost, int sl = -1) { if (cost > 0 && cost <= budget && cost < best) { best = cost; pick = kind; slot = sl; } }
            if (On(s, 0)) Try(0, Sim.BarCost(s));
            if (On(s, 1) && s.cellar < Sim.MaxCellar) Try(1, Sim.CellarCost(s));
            if (On(s, 2))
                for (int i = 0; i < s.rooms.Length; i++)
                {
                    if (i > 0 && s.rooms[i - 1] < 0) break;
                    Try(2, Sim.RoomCost(s, i), i);
                }
            if (On(s, 3) && s.kitchen < Sim.MaxKitchen) Try(3, Sim.KitchenCost(s));
            if (On(s, 4) && s.board < Sim.MaxBoard) Try(4, Sim.BoardCost(s));
            if (pick < 0) return null;
            bool ok = pick == 0 ? Sim.BuyBar(s) : pick == 1 ? Sim.BuyCellar(s) : pick == 2 ? Sim.BuyRoom(s, slot) : pick == 3 ? Sim.BuyKitchen(s) : Sim.BuyBoard(s);
            if (!ok) return null;
            s.st.upgrades++;
            return pick == 0 ? "Common room Lv " + s.bar : pick == 1 ? "Cellar Lv " + s.cellar : pick == 2 ? RoomTier.All[s.rooms[slot]].name + " (room " + (slot + 1) + ")" : pick == 3 ? "Kitchen Lv " + s.kitchen : "Quest board Lv " + s.board;
        }

        public static int BuyAll(State s, AwayReport rep, int max = 300)
        {
            int n = 0;
            string last = null;
            for (; n < max; n++) { var b = BuyOne(s); if (b == null) break; last = b; }
            if (rep != null && n > 0) { rep.upgrades += n; rep.lines.Add("The steward bought " + n + " upgrade" + (n == 1 ? "" : "s") + " (last: " + last + ")."); }
            return n;
        }
    }

    // ================================================================== the rest of the automation
    public static class Auto
    {
        static double Keep(State s) => s.steward ? Steward.Reserve(s) : 0;

        /// <summary>Heroes spar as soon as their hour is up (if the gold is there).</summary>
        public static int Spar(State s, AwayReport rep)
        {
            if (!s.autoSpar || s.yard <= 0) return 0;
            int n = 0, ups = 0;
            foreach (var h in s.heroes.ToArray())
                if (Yard.CanSpar(s, h) && s.gold - Yard.SparCost(s) >= Keep(s)) { int u = Yard.Spar(s, h); if (u >= 0) { n++; ups += u; } }
            if (rep != null && n > 0) { rep.levels += ups; rep.lines.Add(n + " hero" + (n == 1 ? "" : "es") + " sparred in the yard."); }
            return n;
        }

        /// <summary>Serves guests whose wish can be met: meals, fine dining, trophies and the tab (not escorts).</summary>
        public static List<string> Serve(State s, AwayReport rep)
        {
            var got = new List<string>();
            if (!s.autoServe) return got;
            foreach (var r in s.requests.ToArray())
            {
                if (r.kind == 1 || !Sim.CanFulfil(s, r)) continue;
                if (r.kind == 4 && s.gold - r.cost < Keep(s)) continue;
                string who = r.who;
                var res = Sim.Fulfil(s, r);
                if (res != null) got.Add(who + ": " + res);
            }
            if (rep != null && got.Count > 0) rep.lines.Add("Served " + got.Count + " guest" + (got.Count == 1 ? "" : "s") + ".");
            return got;
        }
    }

    // ================================================================== counting house (offline earnings)
    public static class Ledger
    {
        public const int MaxLevel = 4;
        static readonly double[] Rate = { 0.6, 0.7, 0.8, 0.9, 1.0 };
        static readonly double[] CapH = { 8, 12, 24, 36, 48 };
        public static double OfflineRate(State s) => Rate[Mathf.Clamp(s.ledger, 0, MaxLevel)];
        public static double OfflineCap(State s) => (CapH[Mathf.Clamp(s.ledger, 0, MaxLevel)] + Rank.OfflineHours(s)) * 3600;
        public static double NextRate(State s) => Rate[Mathf.Clamp(s.ledger + 1, 0, MaxLevel)];
        public static double NextCapH(State s) => CapH[Mathf.Clamp(s.ledger + 1, 0, MaxLevel)];
        public static double Cost(State s) => Math.Floor(5000 * Math.Pow(4, s.ledger) * Sim.CM(s));
        public static bool Buy(State s) { if (s.ledger >= MaxLevel || !Sim.Pay(s, Cost(s))) return false; s.ledger++; return true; }
    }

    public static partial class Sim
    {
        /// <summary>Earnings for time away, plus everything the Quest Master, caravans and the steward did meanwhile.</summary>
        public static AwayReport Away(State s, double seconds)
        {
            var rep = new AwayReport();
            double now = Clock.Now;
            seconds = Math.Max(0, seconds);
            double capped = Math.Min(Ledger.OfflineCap(s), seconds);
            rep.secs = seconds;
            if (capped >= 30)
            {
                rep.gold = Income(s) * capped * Ledger.OfflineRate(s);
                AddGold(s, rep.gold);
                if (s.cook) s.meals = Math.Min(MealCap(s), s.meals + CookRate(s) * capped);
                foreach (var h in s.heroes) if (h.status != 1) Rest(s, h, capped);
                rep.levels += RestLevelUps.Count;
                RestLevelUps.Clear();
            }
            if (seconds > capped + 60) rep.lines.Add("<color=#FF9A6B>Only " + Num.Time(capped) + " of earnings were kept. The Counting House keeps more.</color>");
            var qm = QuestMaster.Cycle(s, now, rep);
            foreach (var r in qm) rep.gold += r.gold;
            News.Clear();
            Caravans.Tick(s, now);
            Wonders.Tick(s, now);
            if (Wonders.DailyGlass(s)) News.Add("The Wizard Tower made you a 1-hour hourglass.");
            rep.lines.AddRange(News);
            News.Clear();
            Auto.Serve(s, rep);
            Auto.Spar(s, rep);
            Steward.BuyAll(s, rep);
            return rep;
        }

        /// <summary>Skips time: full income, rest, and every timer (quests, caravans, wounds, errands) moves forward.</summary>
        public static AwayReport Warp(State s, double seconds)
        {
            var rep = new AwayReport { secs = seconds };
            rep.gold = Income(s) * seconds;
            AddGold(s, rep.gold);
            if (s.cook) s.meals = Math.Min(MealCap(s), s.meals + CookRate(s) * seconds);
            foreach (var h in s.heroes)
            {
                if (h.status != 1) Rest(s, h, seconds);
                h.woundedUntil -= seconds; h.busyUntil -= seconds; h.sparAt -= seconds;
            }
            rep.levels += RestLevelUps.Count;
            foreach (var a in s.active) { a.start -= seconds; a.end -= seconds; }
            foreach (var c in s.caravans) { c.start -= seconds; c.end -= seconds; }
            if (s.wonderBuild >= 0) { s.wonderStart -= seconds; s.wonderEnd -= seconds; }
            s.buffUntil -= seconds;
            return rep;
        }
    }

    public static class Warps
    {
        public static string Name(int kind) => kind == 0 ? "1-hour hourglass" : "4-hour hourglass";
        public static void Give(State s, int kind, int n = 1) { if (kind == 0) s.warp1 += n; else s.warp4 += n; }
        public static int Count(State s, int kind) => kind == 0 ? s.warp1 : s.warp4;
        public static AwayReport Use(State s, int kind)
        {
            if (Count(s, kind) <= 0) return null;
            if (kind == 0) s.warp1--; else s.warp4--;
            s.warpsUsed++;
            return Sim.Warp(s, kind == 0 ? 3600 : 4 * 3600);
        }
    }
}
