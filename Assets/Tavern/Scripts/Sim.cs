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
        public List<string> lines = new List<string>();
        public List<Hero> party = new List<Hero>();
        public List<string> dead = new List<string>();
        public List<Item> items = new List<Item>();
        public string story;
        public bool firstBossWin;
        public string title;              // overrides VICTORY/DEFEAT (dungeons)
        public List<string> legends = new List<string>();
    }

    /// <summary>The whole economy and quest simulation. Pure logic on State, no Unity objects.</summary>
    public static partial class Sim
    {
        public const int MaxKitchen = 10, MaxCellar = 20, MaxBoard = 3, MaxSmith = 5;
        public const double OfflineCap = 8 * 3600, OfflineRate = 0.6;
        public const double CookCost = 3000, BrewerCost = 12000, BardCost = 8000;
        static readonly double[] MealBuff = { 0, 0.10, 0.20, 0.30 };
        static readonly double[] MealLoot = { 0, 0, 0.10, 0.25 };
        public static readonly string[] MealName = { "No meal", "Hearty Stew", "Roast Boar", "Royal Feast" };

        public static Region Reg(State s) => Regions.Get(s.region);
        public static double RepMul(State s) => 1.0 + 0.10 * s.rep;
        /// <summary>Region multiplier for income and building costs.</summary>
        public static double CM(State s) => Reg(s).goldMul;
        public static double Buff(State s) => Clock.Now < s.buffUntil ? s.buffMul : 1.0;

        // ---------------- income ----------------
        public static double BarIncome(State s) =>
            0.25 * s.bar * Math.Pow(2, s.bar / 25) * (1 + 0.15 * s.cellar) * (s.brewer ? 1.5 : 1) * CM(s) * RepMul(s) * (1 + Legends.Gold(s) + Rank.GoldBonus(s) + Decor.Sum(s, d => d.income)) * Buff(s) * DayTime.IncomeMul * Staff.BarMul(s) * Weather.IncomeMul(Weather.Now(s)) * Festival.IncomeMul(s) * Treasury.GoldMul(s) * Rank.CrownGold(s) * Fame.GoldMul(s);

        public static double Rent(State s)
        {
            double r = 0;
            foreach (var h in s.heroes)
                if (h.room >= 0 && s.rooms[h.room] >= 0) r += RoomTier.All[s.rooms[h.room]].rent;
            return r * CM(s) * RepMul(s) * (1 + Rank.GoldBonus(s) + Decor.Sum(s, d => d.rent)) * Buff(s);
        }

        public static double Income(State s) => BarIncome(s) + Rent(s);

        // ---------------- costs ----------------
        public static double BarCost(State s) => Math.Floor(15 * Math.Pow(1.22, s.bar - 1) * CM(s));
        public static double CellarCost(State s) => Math.Floor(250 * Math.Pow(1.9, s.cellar) * CM(s));
        public static double KitchenCost(State s) => Math.Floor(80 * Math.Pow(2.2, s.kitchen) * CM(s));
        public static double BoardCost(State s) => (s.board == 1 ? 1500 : 60000) * CM(s);
        public static double CookPrice(State s) => CookCost * CM(s);
        public static double BrewerPrice(State s) => BrewerCost * CM(s);
        public static double BardPrice(State s) => BardCost * CM(s);
        public static double SmithCost(State s) => 2000 * Math.Pow(4, s.smith) * CM(s);
        public static double RoomCost(State s, int slot)
        {
            int t = s.rooms[slot];
            if (t < 0) return RoomTier.BuildCost[slot] * CM(s);
            if (t >= RoomTier.All.Length - 1) return -1;
            return RoomTier.All[t + 1].cost * RoomTier.SlotFactor(slot) * CM(s);
        }

        public static bool Pay(State s, double cost)
        {
            if (cost < 0 || s.gold < cost) return false;
            s.gold -= cost;
            return true;
        }

        public static bool BuyBar(State s) { if (!Pay(s, BarCost(s))) return false; s.bar++; return true; }
        public static bool BuyCellar(State s) { if (s.cellar >= MaxCellar || !Pay(s, CellarCost(s))) return false; s.cellar++; return true; }
        public static bool BuyKitchen(State s) { if (s.kitchen >= MaxKitchen || !Pay(s, KitchenCost(s))) return false; s.kitchen++; return true; }
        public static bool BuyBoard(State s) { if (s.board >= MaxBoard || !Pay(s, BoardCost(s))) return false; s.board++; return true; }
        public static bool BuyCook(State s) { if (s.cook || s.kitchen < 1 || !Pay(s, CookPrice(s))) return false; s.cook = true; return true; }
        public static bool BuyBrewer(State s) { if (s.brewer || !Pay(s, BrewerPrice(s))) return false; s.brewer = true; return true; }
        public static bool BuySmith(State s) { if (s.smith >= MaxSmith || !Pay(s, SmithCost(s))) return false; s.smith++; return true; }
        public static bool BuyBard(State s) { if (s.bard > 0 || !Pay(s, BardPrice(s))) return false; s.bard = 1; return true; }
        public static bool BuyRoom(State s, int slot)
        {
            if (slot > 0 && s.rooms[slot - 1] < 0) return false; // build in order
            if (!Pay(s, RoomCost(s, slot))) return false;
            s.rooms[slot]++;
            return true;
        }

        // ---------------- kitchen ----------------
        public static int MealCap(State s) => s.kitchen <= 0 ? 0 : 5 + 5 * s.kitchen + (int)Decor.Sum(s, d => d.meals);
        public static double CookRate(State s) => s.cook ? 0.015 * s.kitchen : 0;
        public static int MealTier(State s) => s.kitchen >= 8 ? 3 : s.kitchen >= 4 ? 2 : s.kitchen >= 1 ? 1 : 0;

        public static bool CookOne(State s)
        {
            if (s.kitchen <= 0 || s.meals >= MealCap(s)) return false;
            s.meals = Math.Min(MealCap(s), Math.Floor(s.meals) + 1);
            return true;
        }

        public static double TapTip(State s) => (Math.Max(1, Income(s) * 1.0) + s.bar) * (1 + Decor.Sum(s, d => d.tip)) * DayTime.TipMul * Staff.TipMul(s) * Rank.TipMul(s);
        public static int Parties(State s) => s.board + Rank.ExtraBoard(s) + Wonders.ExtraParty(s);

        // ---------------- heroes ----------------
        public static int MaxLevel(State s) => 30 + s.region * 20;
        public static int XpNeed(int level) => Mathf.RoundToInt(40f * Mathf.Pow(level, 1.6f));
        public static double BasePower(State s, Hero h) => h.level * 10 + Gear.GearPower(s, h);
        public static double Power(Hero h) => BasePower(GameManager.Instance.S, h);

        public static Hero NewHero(State s, int tierIdx, System.Random r)
        {
            var tier = RoomTier.All[Mathf.Clamp(tierIdx, 0, RoomTier.All.Length - 1)];
            int lvlBonus = s.region * 12 + Yard.RecruitBonus(s);
            var h = new Hero
            {
                id = s.nextId++,
                cls = (HeroClass)r.Next(ClassInfo.Count),
                gender = r.NextDouble() < 0.5 ? 2 : 1,
                quirk = r.NextDouble() < 0.55 ? (Quirk)(1 + r.Next(6)) : Quirk.None,
                level = Mathf.Min(MaxLevel(s), r.Next(tier.minLvl, tier.maxLvl + 1) + lvlBonus),
                look = r.Next(1, 100000),
            };
            for (int tries = 0; tries < 16; tries++)
            {
                var pool = h.gender == 2 ? Names.Female : Names.Male;
                h.first = pool[r.Next(pool.Length)];
                bool dup = false;
                foreach (var o in s.heroes) if (o.first == h.first) dup = true;
                foreach (var o in s.candidates) if (o.first == h.first) dup = true;
                if (!dup) break;
            }
            h.epithet = Names.Epithet(h.quirk, h.cls, h.look);
            // skills a recruit already has: picked at random
            for (int t = 0; t < Skills.Levels.Length; t++) if (h.level >= Skills.Levels[t]) h.skills[t] = r.Next(2);
            return h;
        }

        public static int FreeRoom(State s)
        {
            int best = -1;
            for (int i = 0; i < RoomTier.Slots; i++)
                if (s.rooms[i] >= 0 && s.InRoom(i) == null && (best < 0 || s.rooms[i] > s.rooms[best])) best = i;
            return best;
        }

        public static int BestTier(State s)
        {
            int t = 0;
            foreach (int r in s.rooms) t = Math.Max(t, r);
            return t;
        }

        // ---------------- quests ----------------
        public static bool Unlocked(State s, int qi) => qi == 0 || s.wins[qi - 1] > 0;

        public static QuestDef DefFor(State s, ActiveQuest a) =>
            a.kind == 1 ? BountyDef(s, a.quest) : a.kind == 2 ? FloorDef(s, a.floor) : a.kind == 3 ? (Seasons.Quest(s) ?? Reg(s).quests[0]) : a.kind == 4 ? DayTime.NightDef(s, a.quest) : a.kind == 5 ? WorldBoss.Def(s) : a.kind == 6 ? PersonalFor(s, a.quest) : a.kind == 7 ? Festival.Def(s, a.quest) : Reg(s).quests[Mathf.Clamp(a.quest, 0, 9)];

        public static double PartyPower(State s, QuestDef q, List<Hero> party, int meal, Mods m = null)
        {
            m = m ?? Skills.For(s, party);
            double p = 0;
            foreach (var h in party)
            {
                float own = m.heroPower.TryGetValue(h.id, out var o) ? o : 0f;
                p += BasePower(s, h) * (1 + own) * (h.cls == q.favored ? 1.25 : 1.0);
            }
            return p * (1 + m.partyPower + Bestiary.Power(s, q)) * (1 + MealBuff[meal]) * (1 + 0.02 * s.rep);
        }

        public static double Chance(State s, QuestDef q, List<Hero> party, int meal, Mods m = null)
        {
            if (party.Count == 0) return 0;
            m = m ?? Skills.For(s, party);
            double r = PartyPower(s, q, party, meal, m) / q.power;
            double c = 0.5 + (r - 1) * 1.2 + m.success;
            foreach (var h in party)
            {
                if (h.quirk == Quirk.Lucky) c += 0.06;
                if (h.quirk == Quirk.Clumsy) c -= 0.05;
            }
            return Math.Max(0.05, Math.Min(0.97, c));
        }

        /// <summary>Chance a hero dies if the quest fails. Only quests above the party's strength can kill.</summary>
        public static double DeathRisk(State s, QuestDef q, List<Hero> party, int meal, Hero h, Mods m = null)
        {
            m = m ?? Skills.For(s, party);
            double p = PartyPower(s, q, party, meal, m);
            if (p >= q.power) return 0;
            double risk = Math.Max(0.1, Math.Min(0.6, (q.power / Math.Max(1, p) - 1) * 0.8));
            if (h.quirk == Quirk.Brave) risk *= 0.5;
            risk *= m.deathMul * q.risk;
            if (m.selfRisk.TryGetValue(h.id, out var sr)) risk *= sr;
            return Math.Min(0.9, risk);
        }

        public static double QuestGold(State s, QuestDef q, Mods m = null) =>
            (q.gold * 2 + Income(s) / Buff(s) * q.seconds * 0.25) * RepMul(s) * (1 + (m != null ? m.gold : Legends.Gold(s)));

        public static int MealFor(State s, int partySize) => partySize > 0 && s.meals >= partySize ? MealTier(s) : 0;

        public static int Seconds(QuestDef q, Mods m) => Mathf.Max(60, Mathf.RoundToInt(q.seconds * (1f - m.time)));

        public static bool Start(State s, int kind, int index, List<Hero> party, double startAt = -1)
        {
            if (s.active.Count >= Parties(s) || party.Count == 0 || party.Count > 3) return false;
            if (kind == 3 && (Seasons.Current() == null || s.seasonDay == Today())) return false;
            if (kind == 7 && !Festival.Available(s, index)) return false;
            if (kind == 4 && !DayTime.NightAvailable(s, index)) return false;
            if (kind == 6) { var ph = s.HeroById(index); if (ph == null || !Personal.Available(ph) || !party.Contains(ph)) return false; }
            if (kind == 0 && !Unlocked(s, index)) return false;
            if (kind == 1 && (s.bountyDone & (1 << index)) != 0) return false;
            if (kind == 2 && !DungeonOpen(s)) return false;
            foreach (var h in party) if (!h.Home) return false;
            var a = new ActiveQuest { kind = kind, quest = index, floor = 1 };
            var q = DefFor(s, a);
            var m = Skills.For(s, party);
            int meal = MealFor(s, party.Count);
            if (meal > 0) s.meals -= party.Count;
            a.heroes = new int[party.Count];
            for (int i = 0; i < party.Count; i++) { a.heroes[i] = party[i].id; party[i].status = 1; }
            double now = startAt > 0 ? startAt : Clock.Now;
            a.start = now; a.end = now + Seconds(q, m);
            a.seed = UnityEngine.Random.Range(1, int.MaxValue);
            a.meal = meal;
            if (kind == 1) s.bountyDone |= 1 << index;
            if (kind == 3) s.seasonDay = Today();
            if (kind == 7) Festival.Took(s, index);
            if (kind == 4) { if (s.nightKey != DayTime.NightKey) { s.nightKey = DayTime.NightKey; s.nightDone = 0; } s.nightDone |= 1 << index; }
            if (kind == 2) a.walkedIn = true; // no walking animation for expeditions
            s.active.Add(a);
            return true;
        }

        public static bool Done(ActiveQuest a) => Clock.Now >= a.end;

        static void GiveXp(State s, List<Hero> party, int baseXp, Mods m, QuestResult res)
        {
            foreach (var h in party)
            {
                float mul = (h.quirk == Quirk.Bookish ? 1.5f : h.quirk == Quirk.Clumsy ? 1.3f : 1f) * (1 + m.xp);
                h.xp += Mathf.RoundToInt(baseXp * mul);
                int before = h.level;
                while (h.level < MaxLevel(s) && h.xp >= XpNeed(h.level)) { h.xp -= XpNeed(h.level); h.level++; }
                if (h.level >= MaxLevel(s)) h.xp = 0;
                if (h.level > before)
                {
                    res.lines.Add("<color=#FFD36B>" + h.first + " reached level " + h.level + "!</color>");
                    if (Skills.Pending(h) >= 0) res.lines.Add("<color=#FFD36B>" + h.first + " can learn a new skill (HEROES)</color>");
                }
            }
        }

        static void Drop(State s, QuestDef q, List<Hero> party, System.Random r, int boost, QuestResult res, List<Item> into = null, int force = -1)
        {
            int cls = (int)party[r.Next(party.Count)].cls;
            var it = Gear.Make(s, q.power, r, boost, Math.Min(5, force), cls);
            res.items.Add(it);
            s.st.itemsFound++;
            if (it.rarity == 2) s.st.rares++; else if (it.rarity == 3) s.st.epics++; else if (it.rarity == 4) s.st.legendaries++; else if (it.rarity == 5) s.st.mythics++;
            if (into != null) { into.Add(it); return; }
            if (!Gear.Add(s, it)) res.lines.Add("Stash full: " + it.name + " was salvaged for scrap");
        }

        static void Failure(State s, QuestDef q, List<Hero> party, int meal, Mods m, System.Random r, QuestResult res)
        {
            foreach (var h in party)
            {
                double risk = DeathRisk(s, q, party, meal, h, m);
                if (r.NextDouble() < risk)
                {
                    res.dead.Add(h.Name);
                    res.lines.Add("<color=#FF7A6B>" + h.Name + " fell in battle. Their gear was carried home.</color>");
                    s.fallen.Insert(0, new Fallen { name = h.Name, cls = ClassInfo.Name(h.cls), quest = q.name, level = h.level });
                    Fame.Add(s, h, "Fell at " + q.name);
                    if (s.fallen.Count > 50) s.fallen.RemoveAt(s.fallen.Count - 1);
                    Gear.Unequip(s, h);
                    Bonds.Forget(s, h.id);
                    s.heroes.Remove(h);
                }
                else
                {
                    double heal = Math.Max(60, Math.Min(1800, q.seconds * 0.25)) * m.healMul;
                    if (h.quirk == Quirk.Hardy) heal *= 0.5;
                    h.status = 2;
                    h.woundedUntil = Clock.Now + heal;
                    res.lines.Add(h.first + " is wounded and resting (" + Num.Time(heal) + ")");
                }
            }
        }

        static List<Hero> PartyOf(State s, ActiveQuest a)
        {
            var list = new List<Hero>();
            foreach (int id in a.heroes) { var h = s.HeroById(id); if (h != null) list.Add(h); }
            return list;
        }

        public static QuestDef PersonalFor(State s, int heroId)
        {
            var h = s.HeroById(heroId);
            return h != null ? Personal.Def(s, h) : Reg(s).quests[0];
        }

        public static QuestResult ResolveBoss(State s, ActiveQuest a)
        {
            var party = PartyOf(s, a);
            var m = Skills.For(s, party);
            s.active.Remove(a);
            var res = WorldBoss.Resolve(s, a, party, m);
            GiveXp(s, party, res.xp, m, res);
            Rank.Add(s, 40);
            return res;
        }

        /// <summary>Quests and bounties: one roll, loot, XP, wounds or death.</summary>
        public static QuestResult Resolve(State s, ActiveQuest a)
        {
            var q = DefFor(s, a);
            var r = new System.Random(a.seed);
            var res = new QuestResult { quest = q };
            res.party = PartyOf(s, a);
            s.active.Remove(a);
            if (res.party.Count == 0) return res;
            var m = Skills.For(s, res.party);

            res.success = r.NextDouble() < Chance(s, q, res.party, a.meal, m);
            var star = res.party[r.Next(res.party.Count)];
            res.story = string.Format(res.success ? q.win : q.lose, star.first);

            double gold = QuestGold(s, q, m) * (res.success ? 1 : 0.15);
            foreach (var h in res.party) if (h.quirk == Quirk.Greedy) gold *= 1.15;
            res.gold = Math.Floor(gold);
            AddGold(s, res.gold);

            res.xp = Mathf.RoundToInt(q.xp * (res.success ? 1f : 0.4f));
            GiveXp(s, res.party, res.xp, m, res);
            res.lines.AddRange(Bonds.Grow(s, res.party, res.success, r));

            int boost = m.rarity + (a.meal >= 3 ? 1 : 0) + (q.boss ? 2 : 0) + q.rarityBoost;
            if (res.success)
            {
                if (a.kind == 0) s.wins[a.quest]++;
                Drop(s, q, res.party, r, boost, res, null, q.forceRarity >= 0 ? q.forceRarity + (r.NextDouble() < 0.25 ? 1 : 0) : -1);
                if (r.NextDouble() < 0.25 + m.loot + MealLoot[a.meal]) Drop(s, q, res.party, r, boost, res);
                if (q.boss) Drop(s, q, res.party, r, boost + 1, res, null, Math.Max(2, Gear.RollRarity(r, boost)));
                // Mythic: a small chance from region bosses, better in later regions
                if (q.boss && a.kind == 0 && r.NextDouble() < 0.02 + 0.02 * s.region + Wonders.MythicBonus(s) + Rank.Mythic(s)) Drop(s, q, res.party, r, boost, res, null, 5);
                if (a.kind == 0 && q.boss && s.wins[a.quest] == 1) { res.firstBossWin = true; s.legendWins++; }
                foreach (var h in res.party) h.status = 0;
                res.legends = Legends.Check(s);
                s.st.questsWon++;
                if (a.kind == 1) s.st.bounties++;
                if (a.kind <= 1 || a.kind == 4) { var bn = Bestiary.Record(s, q); if (bn != null) res.lines.Add("<color=#E8C46A>" + bn + "</color>"); }
                if (a.kind == 7) { Festival.AddFlakes(s, Festival.Flakes[Mathf.Clamp(a.quest, 0, 2)]); res.lines.Insert(0, "<color=#BFE6FF>+" + Festival.Flakes[Mathf.Clamp(a.quest, 0, 2)] + " Snowflakes</color>"); }
                if (a.kind == 6) { var ph = s.HeroById(a.quest); if (ph != null) res.lines.InsertRange(0, Personal.Advance(s, ph, r)); }
                if (a.kind == 3)
                {
                    s.st.seasonal++;
                    var gift = Seasons.Reward(s, q, r);
                    res.items.Add(gift);
                    if (!Gear.Add(s, gift)) res.lines.Add("Stash full: the " + gift.name + " was salvaged");
                }
                foreach (var h in res.party) { var grew = Pets.Grow(s, h); if (grew != null) res.lines.Add(grew); }
                foreach (var h in res.party)
                    if (h.pet < 0)
                    {
                        int pet = Pets.Roll(r);
                        if (pet >= 0) { h.pet = pet; s.st.petsFound++; res.lines.Add("<color=#8CE07A>A " + Pets.Name[pet] + " followed " + h.first + " home! (" + Pets.Desc[pet] + ")</color>"); }
                    }
                Rank.Add(s, 25 + q.xp * 0.3);
            }
            else
            {
                if (r.NextDouble() < 0.15) Drop(s, q, res.party, r, 0, res);
                s.st.questsLost++;
                Rank.Add(s, 10);
                Failure(s, q, res.party, a.meal, m, r, res);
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
        public static readonly List<Hero> RestLevelUps = new List<Hero>();
        public static readonly List<string> News = new List<string>();

        public static float RestRate(State s, Hero h) => h.room >= 0 && s.rooms[h.room] >= 0 ? RoomTier.All[s.rooms[h.room]].restXp * (1 + s.region) * (1f + Decor.Sum(s, d => d.rest)) * Yard.RestMul(s) : 0f;

        /// <summary>Adds XP and levels the hero up (up to the region's cap).</summary>
        public static void AddXp(State s, Hero h, int xp)
        {
            if (h.level >= MaxLevel(s)) return;
            h.xp += xp;
            int before = h.level;
            while (h.level < MaxLevel(s) && h.xp >= XpNeed(h.level)) { h.xp -= XpNeed(h.level); h.level++; }
            if (h.level >= MaxLevel(s)) h.xp = 0;
            if (h.level > before) RestLevelUps.Add(h);
        }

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

        /// <summary>Called every frame.</summary>
        public static void Tick(State s, double dt)
        {
            AddGold(s, Income(s) * dt);
            if (s.cook) s.meals = Math.Min(MealCap(s), s.meals + CookRate(s) * dt);
            double now = Clock.Now;
            foreach (var h in s.heroes)
            {
                if (h.status == 2 && now >= h.woundedUntil) h.status = 0;
                if (h.status == 3 && now >= h.busyUntil) { h.status = 0; News.Add(h.first + " is back from " + h.busyWhat + "."); }
                if (h.status != 1) Rest(s, h, dt);
            }
            TickExtras(s, now);
            Caravans.Tick(s, now);
            Wonders.Tick(s, now);
        }

        /// <summary>Gold earned while the app was closed (capped at 8 hours, at 60% efficiency).</summary>
        public static double Offline(State s, double seconds)
        {
            seconds = Math.Min(OfflineCap, Math.Max(0, seconds));
            if (seconds < 30) return 0;
            double g = Income(s) * seconds * OfflineRate;
            AddGold(s, g);
            if (s.cook) s.meals = Math.Min(MealCap(s), s.meals + CookRate(s) * seconds);
            foreach (var h in s.heroes) if (h.status != 1) Rest(s, h, seconds);
            RestLevelUps.Clear();
            return g;
        }

        // ---------------- prestige ----------------
        public static bool CanSell(State s) => s.wins[9] > 0;
        public static int RepGain(State s) => Math.Max(1, (int)Math.Floor(Math.Sqrt(s.runGold / 60000.0)));
        public static int NextRegion(State s) => Math.Min(s.region + 1, Regions.All.Length - 1);

        public static Hero BestHero(State s)
        {
            Hero best = null;
            foreach (var h in s.heroes) if (best == null || BasePower(s, h) > BasePower(s, best)) best = h;
            return best;
        }

        public static void Sell(State s)
        {
            int gain = RepGain(s);
            var keep = BestHero(s);
            foreach (var h in s.heroes) s.bestLevel = Math.Max(s.bestLevel, h.level);
            foreach (var b in s.bonds) if (!b.rival && b.points >= Bonds.Sworn) s.bestSworn++;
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
                nextItem = s.nextItem,
                taps = s.taps,
                legends = s.legends,
                migrated = s.migrated,
                flakes = s.flakes, flakesTotal = s.flakesTotal, festDay = s.festDay, festMask = s.festMask, giftDay = s.giftDay, giftsOpened = s.giftsOpened, festOwned = s.festOwned, festCharmYear = s.festCharmYear,
                treasury = s.treasury, donated = s.donated, rankGlassWeek = s.rankGlassWeek, statues = s.statues, hofInit = s.hofInit,
                bestRunGold = s.bestRunGold, bestRep = s.bestRep, mostQuests = s.mostQuests, petsEvolved = s.petsEvolved,
                autoCaravans = s.autoCaravans, autoSpar = s.autoSpar, autoServe = s.autoServe, autoQuests = s.autoQuests, personalDone = s.personalDone,
                questMaster = s.questMaster, steward = s.steward, stewardOn = s.stewardOn, stewardMask = s.stewardMask, stewardReserve = s.stewardReserve, ledger = s.ledger,
                warp1 = s.warp1, warp4 = s.warp4, warpsUsed = s.warpsUsed, warpGift = s.warpGift, notify = s.notify, repeatDefault = s.repeatDefault,
                mentors = s.mentors, beasts = s.beasts, beastPages = s.beastPages, weddings = s.weddings, spars = s.spars, tavernName = s.tavernName, signColor = s.signColor, emblem = s.emblem, diceWins = s.diceWins, diceGames = s.diceGames,
                st = s.st, rank = s.rank, rankXp = s.rankXp, ach = s.ach, decor = s.decor,
                events = s.events, bestLevel = s.bestLevel, bestSworn = s.bestSworn, seasonDay = s.seasonDay, playerName = s.playerName,
                deepest = s.deepest,
                loginDay = s.loginDay, streak = s.streak, taskDay = s.taskDay, taskClaimed = s.taskClaimed, taskType = s.taskType, taskTarget = s.taskTarget, taskBase = s.taskBase,
                weekKey = s.weekKey, weekType = s.weekType, weekClaimed = s.weekClaimed, weekTarget = s.weekTarget, weekBase = s.weekBase,
                bossWeek = s.bossWeek, bossDmg = s.bossDmg, bossClaim = s.bossClaim,
            };
            fresh.gold = 30 * Regions.Get(fresh.region).goldMul;
            if (keep != null)
            {
                keep.room = 0; keep.status = 0;
                if (keep.level > MaxLevel(fresh)) keep.level = MaxLevel(fresh);
                fresh.heroes.Add(keep);
                foreach (var it in s.items) if (it.owner == keep.id) fresh.items.Add(it);
            }
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), s);
        }
    }

    /// <summary>Ballads the bard composes about your victories: small permanent bonuses that survive selling the tavern.</summary>
    public static class Legends
    {
        public static int Need(QuestDef q) => q.boss ? 1 : 3;

        public static double Gold(State s)
        {
            double g = 0;
            foreach (var id in s.legends) g += id.EndsWith("10") ? 0.10 : 0.03;
            return g;
        }

        public static float Success(State s)
        {
            float v = 0;
            foreach (var id in s.legends) v += id.EndsWith("10") ? 0.02f : 0.005f;
            return v;
        }

        /// <summary>Composes every legend that is earned but not yet sung. Needs the bard stage.</summary>
        public static List<string> Check(State s)
        {
            var added = new List<string>();
            if (s.bard <= 0) return added;
            var reg = Sim.Reg(s);
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                if (s.wins[i] >= Need(q) && !s.legends.Contains(q.id)) { s.legends.Add(q.id); added.Add("The Ballad of " + q.name); }
            }
            return added;
        }

        public static QuestDef Find(string id)
        {
            foreach (var r in Regions.All) foreach (var q in r.quests) if (q.id == id) return q;
            return null;
        }
    }
}
