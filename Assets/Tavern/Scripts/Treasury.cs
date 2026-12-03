using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    // ================================================================== royal treasury: endless gold sink, kept when selling
    public static class Treasury
    {
        public static readonly string[] Name = { "Crown's Favour", "Royal Armoury", "Royal Roads", "Royal Charter" };
        public static readonly string[] Icon = { "coin", "warrior", "clock", "chest" };
        public static readonly string[] Desc = { "+2% gold from everything", "+2% hero power", "+1% faster quests (up to +30%)", "+3% chance of extra loot" };
        public const int RoadsMax = 30;

        public static int Lv(State s, int t) => s.treasury != null && t < s.treasury.Length ? s.treasury[t] : 0;
        public static bool Maxed(State s, int t) => t == 2 && Lv(s, t) >= RoadsMax;
        /// <summary>Costs follow the region's gold multiplier, so donating stays meaningful in every region.</summary>
        public static double Cost(State s, int t) => Math.Floor(25000 * Sim.CM(s) * Math.Pow(1.42, Lv(s, t)) * (t == 0 ? 1.2 : 1.0));

        public static bool Donate(State s, int t)
        {
            if (Maxed(s, t) || !Sim.Pay(s, Cost(s, t))) return false;
            s.treasury[t]++;
            s.donated += 1;
            Rank.Add(s, 5);
            return true;
        }

        /// <summary>Donates to the cheapest track again and again while the gold lasts (keeping the steward's reserve). Returns levels bought.</summary>
        public static int DonateAll(State s)
        {
            int n = 0;
            double keep = s.steward ? Steward.Reserve(s) : 0;
            for (; n < 500; n++)
            {
                int best = -1;
                for (int t = 0; t < Name.Length; t++) if (!Maxed(s, t) && (best < 0 || Cost(s, t) < Cost(s, best))) best = t;
                if (best < 0 || s.gold - Cost(s, best) < keep || !Donate(s, best)) break;
            }
            return n;
        }

        public static double GoldMul(State s) => 1.0 + 0.02 * Lv(s, 0);
        public static float Power(State s) => 0.02f * Lv(s, 1);
        public static float Speed(State s) => 0.01f * Mathf.Min(RoadsMax, Lv(s, 2));
        public static float Loot(State s) => 0.03f * Lv(s, 3);
        public static int Total(State s) { int n = 0; for (int t = 0; t < Name.Length; t++) n += Lv(s, t); return n; }
    }

    // ================================================================== grand bazaar: a big gold shop that refreshes daily
    public static class Bazaar
    {
        // wares that aren't gear (gear lives in s.bazaarGear)
        public const int W1h = 0, W4h = 1, WHorse = 2, WHero = 3;
        public static readonly string[] Ware = { "1-hour hourglass", "4-hour hourglass", "Prize horse", "Veteran's contract" };

        static double Hr(State s) => Math.Max(200 * Sim.CM(s), Sim.Income(s) * 3600);
        public static double GearPrice(State s, Item it) => Math.Floor(Hr(s) * (it.rarity >= 5 ? 24 : it.rarity == 4 ? 5 : 1.5));
        public static double WarePrice(State s, int w) => Math.Floor(Hr(s) * (w == W1h ? 2 : w == W4h ? 7 : w == WHorse ? 2.5 : 6));
        public static double RefreshPrice(State s) => Math.Floor(Hr(s) * 0.75);

        public static int BestBreed(State s) { int b = 0; for (int i = 0; i <= 3; i++) if (Stable.BreedUnlocked(s, i)) b = i; return b; }

        public static void Ensure(State s)
        {
            if (s.bazaarDay == Sim.Today() && s.bazaarGear != null && s.bazaarGear.Count > 0) return;
            Restock(s, new System.Random(Sim.Today() * 7919 + s.region * 31 + s.nextId));
        }

        public static void Restock(State s, System.Random r)
        {
            s.bazaarDay = Sim.Today();
            s.bazaarMask = 0;
            s.bazaarGear = new List<Item>();
            double top = Goals.TopPower(s);
            // two Epics (one fits a hero's class), two Legendaries, and one more: Mythic one day in four
            var classes = new List<int>();
            foreach (var h in s.heroes) if (!classes.Contains((int)h.cls)) classes.Add((int)h.cls);
            int[] rar = { 3, 3, 4, 4, r.NextDouble() < 0.25 || Wonders.TowerDone(s) ? 5 : 4 };
            for (int i = 0; i < rar.Length; i++)
            {
                int pref = classes.Count > 0 && (i == 0 || i == 2) ? classes[r.Next(classes.Count)] : -1;
                var it = Gear.Make(s, top, r, 2, rar[i], pref);
                it.owner = -1;
                s.bazaarGear.Add(it);
            }
        }

        public static string BuyGear(State s, int i)
        {
            Ensure(s);
            if (i < 0 || i >= s.bazaarGear.Count) return null;
            var it = s.bazaarGear[i];
            if (it == null || it.owner == -2) return null;
            if (Gear.StashCount(s) >= Gear.Cap(s)) return "<color=#FF9A6B>The stash is full.</color>";
            if (!Sim.Pay(s, GearPrice(s, it))) return null;
            var copy = it;
            s.bazaarGear[i] = new Item { owner = -2, name = it.name, rarity = it.rarity };   // sold-out marker
            copy.owner = 0;
            copy.id = s.nextItem++;
            s.items.Add(copy);
            if (copy.rarity == 5) s.st.mythics++; else if (copy.rarity == 4) s.st.legendaries++;
            s.bazaarSpent++;
            return Gear.Colored(copy) + " is in your stash!";
        }

        public static bool Sold(State s, int w) => (s.bazaarMask & (1 << w)) != 0;

        public static string BuyWare(State s, int w)
        {
            Ensure(s);
            if (Sold(s, w)) return null;
            if (w == WHorse && (s.stable <= 0 || s.horses.Count >= Stable.Stalls(s))) return "<color=#FF9A6B>No free stall in the stable.</color>";
            if (w == WHero && Sim.FreeRoom(s) < 0) return "<color=#FF9A6B>No free room for a new hero.</color>";
            if (!Sim.Pay(s, WarePrice(s, w))) return null;
            s.bazaarMask |= 1 << w;
            s.bazaarSpent++;
            switch (w)
            {
                case W1h: Warps.Give(s, 0); return "A 1-hour hourglass!";
                case W4h: Warps.Give(s, 1); return "A 4-hour hourglass!";
                case WHorse:
                    var x = Stable.Add(s, BestBreed(s));
                    return x.name + " the " + Stable.Breed[x.breed].ToLower() + " is in the stable!";
                default:
                    var r = new System.Random();
                    var h = Sim.NewHero(s, RoomTier.All.Length - 1, r);
                    h.level = Mathf.Max(h.level, Sim.MaxLevel(s) - 10);
                    for (int t = 0; t < Skills.Levels.Length; t++) if (h.level >= Skills.Levels[t]) h.skills[t] = r.Next(2);
                    s.candidates.Insert(0, h);
                    Sim.Hire(s, 0);
                    return h.Name + ", a level " + h.level + " " + ClassInfo.Name(h.cls).ToLower() + ", joins your tavern!";
            }
        }

        public static bool Refresh(State s)
        {
            if (!Sim.Pay(s, RefreshPrice(s))) return false;
            Restock(s, new System.Random());
            return true;
        }
    }
}
