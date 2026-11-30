using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>What happened on a quest: shown in the loot reveal.</summary>
    public class QuestResult
    {
        public QuestDef quest;
        public bool success;
        public double gold;
        public int xp;
        public List<string> lines = new List<string>();   // level ups, loot, wounds, deaths
        public List<Hero> party = new List<Hero>();
        public List<string> dead = new List<string>();
        public string story;
        public bool firstBossWin;
    }

    /// <summary>The whole economy and quest simulation. Pure logic on State, no Unity objects.</summary>
    public static class Sim
    {
        public const int MaxKitchen = 10, MaxCellar = 20, MaxBoard = 3;
        public const double OfflineCap = 8 * 3600;
        public const double ArrivalGap = 40;
        public const double CookCost = 1200, BrewerCost = 5000;
        static readonly double[] MealBuff = { 0, 0.10, 0.20, 0.30 };
        static readonly double[] MealLoot = { 0, 0, 0.10, 0.25 };
        public static readonly string[] MealName = { "No meal", "Hearty Stew", "Roast Boar", "Royal Feast" };

        public static Region Reg(State s) => Regions.Get(s.region);
        public static double RepMul(State s) => 1.0 + 0.10 * s.rep;

        // ---------------- income ----------------
        public static double BarIncome(State s) =>
            0.6 * s.bar * Math.Pow(2, s.bar / 25) * (1 + 0.25 * s.cellar) * (s.brewer ? 2 : 1) * (1 + s.region) * RepMul(s);

        public static double Rent(State s)
        {
            double r = 0;
            foreach (var h in s.heroes)
                if (h.room >= 0 && s.rooms[h.room] >= 0) r += RoomTier.All[s.rooms[h.room]].rent;
            return r * (1 + s.region) * RepMul(s);
        }

        public static double Income(State s) => BarIncome(s) + Rent(s);

        // ---------------- costs ----------------
        public static double BarCost(State s) => 12 * Math.Pow(1.17, s.bar - 1);
        public static double CellarCost(State s) => 150 * Math.Pow(1.75, s.cellar);
        public static double KitchenCost(State s) => 60 * Math.Pow(2.0, s.kitchen);
        public static double BoardCost(State s) => s.board == 1 ? 600 : 30000;
        public static double RoomCost(State s, int slot)
        {
            int t = s.rooms[slot];
            if (t < 0) return RoomTier.BuildCost[slot];
            if (t >= RoomTier.All.Length - 1) return -1;
            return RoomTier.All[t + 1].cost * RoomTier.SlotFactor(slot);
        }

        static bool Pay(State s, double cost)
        {
            if (cost < 0 || s.gold < cost) return false;
            s.gold -= cost;
            return true;
        }

        public static bool BuyBar(State s) { if (!Pay(s, BarCost(s))) return false; s.bar++; return true; }
        public static bool BuyCellar(State s) { if (s.cellar >= MaxCellar || !Pay(s, CellarCost(s))) return false; s.cellar++; return true; }
        public static bool BuyKitchen(State s) { if (s.kitchen >= MaxKitchen || !Pay(s, KitchenCost(s))) return false; s.kitchen++; return true; }
        public static bool BuyBoard(State s) { if (s.board >= MaxBoard || !Pay(s, BoardCost(s))) return false; s.board++; return true; }
        public static bool BuyCook(State s) { if (s.cook || s.kitchen < 1 || !Pay(s, CookCost)) return false; s.cook = true; return true; }
        public static bool BuyBrewer(State s) { if (s.brewer || !Pay(s, BrewerCost)) return false; s.brewer = true; return true; }
        public static bool BuyRoom(State s, int slot)
        {
            if (slot > 0 && s.rooms[slot - 1] < 0) return false; // build in order
            if (!Pay(s, RoomCost(s, slot))) return false;
            s.rooms[slot]++;
            if (s.rooms[slot] == 0 && s.nextArrival > Clock.Now + 5) s.nextArrival = Clock.Now + 5; // a guest soon
            return true;
        }

        // ---------------- kitchen ----------------
        public static int MealCap(State s) => s.kitchen <= 0 ? 0 : 5 + 5 * s.kitchen;
        public static double CookRate(State s) => s.cook ? 0.02 * s.kitchen : 0;
        public static int MealTier(State s) => s.kitchen >= 8 ? 3 : s.kitchen >= 4 ? 2 : s.kitchen >= 1 ? 1 : 0;

        public static bool CookOne(State s)
        {
            if (s.kitchen <= 0 || s.meals >= MealCap(s)) return false;
            s.meals = Math.Min(MealCap(s), Math.Floor(s.meals) + 1);
            return true;
        }

        public static double TapTip(State s) => Math.Max(1, Income(s) * 1.5) + s.bar;

        // ---------------- heroes ----------------
        public static int MaxLevel(State s) => 30 + s.region * 20;
        public static int XpNeed(int level) => Mathf.RoundToInt(40f * Mathf.Pow(level, 1.6f));
        public static double Power(Hero h) => h.level * 10 + h.gear;

        public static Hero NewHero(State s, int room, System.Random r)
        {
            var tier = RoomTier.All[Mathf.Max(0, s.rooms[room])];
            int lvlBonus = s.region * 12;
            var h = new Hero
            {
                id = s.nextId++,
                cls = (HeroClass)r.Next(3),
                quirk = r.NextDouble() < 0.55 ? (Quirk)(1 + r.Next(6)) : Quirk.None,
                level = Mathf.Min(MaxLevel(s), r.Next(tier.minLvl, tier.maxLvl + 1) + lvlBonus),
                room = room,
                look = r.Next(1, 100000),
            };
            // avoid duplicate first names in the roster
            for (int tries = 0; tries < 12; tries++)
            {
                h.first = Names.First[r.Next(Names.First.Length)];
                bool dup = false;
                foreach (var o in s.heroes) if (o.first == h.first) dup = true;
                if (!dup) break;
            }
            h.epithet = Names.Epithet(h.quirk, h.cls, h.look);
            h.gear = Mathf.Max(0, (h.level - 1) * 2);
            h.gearName = h.gear > 0 ? Loot.ItemName(h.cls, h.gear, r) : "";
            return h;
        }

        public static int FreeRoom(State s)
        {
            for (int i = 0; i < RoomTier.Slots; i++)
                if (s.rooms[i] >= 0 && s.InRoom(i) == null) return i;
            return -1;
        }

        // ---------------- quests ----------------
        public static bool Unlocked(State s, int qi) => qi == 0 || s.wins[qi - 1] > 0;

        public static double PartyPower(State s, QuestDef q, List<Hero> party, int meal)
        {
            double p = 0;
            foreach (var h in party) p += Power(h) * (h.cls == q.favored ? 1.25 : 1.0);
            return p * (1 + MealBuff[meal]) * (1 + 0.02 * s.rep);
        }

        public static double Chance(State s, QuestDef q, List<Hero> party, int meal)
        {
            if (party.Count == 0) return 0;
            double r = PartyPower(s, q, party, meal) / q.power;
            double c = 0.5 + (r - 1) * 1.2;
            foreach (var h in party)
            {
                if (h.quirk == Quirk.Lucky) c += 0.06;
                if (h.quirk == Quirk.Clumsy) c -= 0.05;
            }
            return Math.Max(0.05, Math.Min(0.97, c));
        }

        /// <summary>Chance a hero dies if the quest fails. Only quests above the party's strength can kill.</summary>
        public static double DeathRisk(State s, QuestDef q, List<Hero> party, int meal, Hero h)
        {
            double p = PartyPower(s, q, party, meal);
            if (p >= q.power) return 0;
            double risk = Math.Max(0.1, Math.Min(0.6, (q.power / Math.Max(1, p) - 1) * 0.8));
            if (h.quirk == Quirk.Brave) risk *= 0.5;
            return risk;
        }

        public static double QuestGold(State s, QuestDef q) => (q.gold + Income(s) * q.seconds * 0.4) * RepMul(s);

        /// <summary>Meal tier the party would get: the best dish, if there is a meal for everyone.</summary>
        public static int MealFor(State s, int partySize) => partySize > 0 && s.meals >= partySize ? MealTier(s) : 0;

        public static bool StartQuest(State s, int qi, List<Hero> party)
        {
            if (s.active.Count >= s.board || party.Count == 0 || party.Count > 3 || !Unlocked(s, qi)) return false;
            foreach (var h in party) if (!h.Home) return false;
            var q = Reg(s).quests[qi];
            int meal = MealFor(s, party.Count);
            if (meal > 0) s.meals -= party.Count;
            var ids = new int[party.Count];
            for (int i = 0; i < party.Count; i++) { ids[i] = party[i].id; party[i].status = 1; }
            double now = Clock.Now;
            s.active.Add(new ActiveQuest { quest = qi, heroes = ids, start = now, end = now + q.seconds, seed = UnityEngine.Random.Range(1, int.MaxValue), meal = meal });
            return true;
        }

        public static bool Done(ActiveQuest a) => Clock.Now >= a.end;

        public static QuestResult Resolve(State s, ActiveQuest a)
        {
            var reg = Reg(s);
            var q = reg.quests[Mathf.Clamp(a.quest, 0, reg.quests.Length - 1)];
            var r = new System.Random(a.seed);
            var res = new QuestResult { quest = q };
            foreach (int id in a.heroes) { var h = s.HeroById(id); if (h != null) res.party.Add(h); }
            s.active.Remove(a);
            if (res.party.Count == 0) return res;

            double chance = Chance(s, q, res.party, a.meal);
            res.success = r.NextDouble() < chance;
            var star = res.party[r.Next(res.party.Count)];
            res.story = string.Format(res.success ? q.win : q.lose, star.first);

            // gold
            double gold = QuestGold(s, q) * (res.success ? 1 : 0.15);
            foreach (var h in res.party) if (h.quirk == Quirk.Greedy) gold *= 1.15;
            res.gold = Math.Floor(gold);
            AddGold(s, res.gold);

            // xp + level ups
            int baseXp = Mathf.RoundToInt(q.xp * (res.success ? 1f : 0.4f));
            res.xp = baseXp;
            foreach (var h in res.party)
            {
                h.quests++;
                if (res.success) h.wins++;
                float mul = h.quirk == Quirk.Bookish ? 1.5f : h.quirk == Quirk.Clumsy ? 1.3f : 1f;
                h.xp += Mathf.RoundToInt(baseXp * mul);
                int before = h.level;
                while (h.level < MaxLevel(s) && h.xp >= XpNeed(h.level)) { h.xp -= XpNeed(h.level); h.level++; }
                if (h.level >= MaxLevel(s)) h.xp = 0;
                if (h.level > before) res.lines.Add("<color=#FFD36B>" + h.first + " reached level " + h.level + "!</color>");
            }

            if (res.success)
            {
                s.wins[a.quest]++;
                // loot: better gear for the party member who needs it most
                double lootChance = 0.45 + MealLoot[a.meal] + (q.boss ? 1 : 0);
                int drops = r.NextDouble() < lootChance ? (q.boss ? 2 : 1) : 0;
                for (int d = 0; d < drops; d++)
                {
                    Hero worst = res.party[0];
                    foreach (var h in res.party) if (h.gear < worst.gear) worst = h;
                    int pw = Loot.Power(q, r);
                    string item = Loot.ItemName(worst.cls, pw, r);
                    if (pw > worst.gear) { worst.gear = pw; worst.gearName = item; res.lines.Add("<color=#8CE0FF>" + worst.first + " found a " + item + " (+" + pw + ")</color>"); }
                    else
                    {
                        double sell = Math.Floor(pw * 25 * RepMul(s) * reg.goldMul);
                        AddGold(s, sell);
                        res.gold += sell;
                        res.lines.Add("Sold a spare " + item + " for " + Num.F(sell) + " gold");
                    }
                }
                if (q.boss && s.wins[a.quest] == 1) { res.firstBossWin = true; s.legendWins++; }
                foreach (var h in res.party) h.status = 0;
            }
            else
            {
                foreach (var h in res.party)
                {
                    double risk = DeathRisk(s, q, res.party, a.meal, h);
                    if (r.NextDouble() < risk)
                    {
                        res.dead.Add(h.Name);
                        res.lines.Add("<color=#FF7A6B>" + h.Name + " fell in battle.</color>");
                        s.fallen.Insert(0, new Fallen { name = h.Name, cls = ClassInfo.Name(h.cls), quest = q.name, level = h.level });
                        if (s.fallen.Count > 50) s.fallen.RemoveAt(s.fallen.Count - 1);
                        s.heroes.Remove(h);
                    }
                    else
                    {
                        double heal = Math.Max(60, Math.Min(1800, q.seconds * 0.25));
                        if (h.quirk == Quirk.Hardy) heal *= 0.5;
                        h.status = 2;
                        h.woundedUntil = Clock.Now + heal;
                        res.lines.Add(h.first + " is wounded and resting (" + Num.Time(heal) + ")");
                    }
                }
                if (res.dead.Count > 0 && s.nextArrival > Clock.Now + ArrivalGap) s.nextArrival = Clock.Now + ArrivalGap;
            }
            return res;
        }

        public static void AddGold(State s, double g)
        {
            s.gold += g;
            s.runGold += g;
            s.totalGold += g;
        }

        // ---------------- time ----------------
        /// <summary>Called every frame. Returns a hero who just arrived, or null.</summary>
        public static Hero Tick(State s, double dt)
        {
            AddGold(s, Income(s) * dt);
            if (s.cook) s.meals = Math.Min(MealCap(s), s.meals + CookRate(s) * dt);
            double now = Clock.Now;
            foreach (var h in s.heroes)
            {
                if (h.status == 2 && now >= h.woundedUntil) h.status = 0;
                if (h.status != 1) Rest(s, h, dt);
            }
            if (now >= s.nextArrival)
            {
                int room = FreeRoom(s);
                if (room >= 0)
                {
                    var h = NewHero(s, room, new System.Random(UnityEngine.Random.Range(1, int.MaxValue)));
                    s.heroes.Add(h);
                    s.nextArrival = now + ArrivalGap;
                    return h;
                }
                s.nextArrival = now + 3;
            }
            return null;
        }

        /// <summary>Heroes at home (or recovering) slowly gain XP; better rooms train faster.</summary>
        public static readonly List<Hero> RestLevelUps = new List<Hero>();

        public static float RestRate(State s, Hero h) => h.room >= 0 && s.rooms[h.room] >= 0 ? RoomTier.All[s.rooms[h.room]].restXp * (1 + s.region) : 0f;

        static void Rest(State s, Hero h, double dt)
        {
            if (h.level >= MaxLevel(s)) return;
            h.rest += (float)(RestRate(s, h) * dt);
            if (h.rest < 1f) return;
            int add = (int)h.rest;
            h.rest -= add;
            h.xp += add;
            int before = h.level;
            while (h.level < MaxLevel(s) && h.xp >= XpNeed(h.level)) { h.xp -= XpNeed(h.level); h.level++; }
            if (h.level > before) RestLevelUps.Add(h);
        }

        /// <summary>Gold earned while the app was closed (capped at 8 hours).</summary>
        public static double Offline(State s, double seconds)
        {
            seconds = Math.Min(OfflineCap, Math.Max(0, seconds));
            if (seconds < 30) return 0;
            double g = Income(s) * seconds;
            AddGold(s, g);
            if (s.cook) s.meals = Math.Min(MealCap(s), s.meals + CookRate(s) * seconds);
            foreach (var h in s.heroes) if (h.status != 1) Rest(s, h, seconds);
            RestLevelUps.Clear();
            return g;
        }

        // ---------------- prestige ----------------
        public static bool CanSell(State s) => s.wins[9] > 0;
        public static int RepGain(State s) => Math.Max(1, (int)Math.Floor(Math.Sqrt(s.runGold / 40000.0)));
        public static int NextRegion(State s) => Math.Min(s.region + 1, Regions.All.Length - 1);

        public static Hero BestHero(State s)
        {
            Hero best = null;
            foreach (var h in s.heroes) if (best == null || h.level > best.level || (h.level == best.level && h.gear > best.gear)) best = h;
            return best;
        }

        public static void Sell(State s)
        {
            int gain = RepGain(s);
            var keep = BestHero(s);
            var fresh = new State
            {
                rep = s.rep + gain,
                sells = s.sells + 1,
                region = NextRegion(s),
                totalGold = s.totalGold,
                fallen = s.fallen,
                sound = s.sound,
                vibrate = s.vibrate,
                tut = 99,
                legendWins = s.legendWins,
                nextId = s.nextId,
                taps = s.taps,
            };
            fresh.gold = 30 * (1 + fresh.region * 20);
            if (keep != null)
            {
                keep.room = 0; keep.status = 0;
                if (keep.level > MaxLevel(fresh)) keep.level = MaxLevel(fresh);
                fresh.heroes.Add(keep);
            }
            fresh.nextArrival = 0;
            CopyInto(fresh, s);
        }

        static void CopyInto(State src, State dst)
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(src), dst);
        }
    }
}
