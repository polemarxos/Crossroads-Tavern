using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>Lifetime counters (kept when the tavern is sold). Achievements and tavern rank read these.</summary>
    [Serializable]
    public class Stats
    {
        public int questsWon, questsLost, bounties, floors, requests, events, hires, itemsFound, rares, epics, legendaries, mythics, caravans, upgrades, salvaged, itemsSold, merchantBuys, cooked, petsFound, setsDone, seasonal, smithUps, wonderStages;
        public double tips;
    }

    [Serializable]
    public class Bond
    {
        public int a, b, points;
        public bool rival, married;
    }

    // ------------------------------------------------------------------ tavern rank
    public static class Rank
    {
        public const int Max = 100;
        /// <summary>Steep at first, then (after rank 15) a gentle linear climb so rank 100 is about a month of play.</summary>
        public static int Need(int rank) => rank <= 15 ? Mathf.RoundToInt(120f * Mathf.Pow(1.32f, rank)) : Mathf.RoundToInt(120f * Mathf.Pow(1.32f, 15) + 600f * (rank - 15));

        public static readonly string[] Titles =
        {
            "Barkeep", "Innkeeper", "Host of the Crossroads", "Friend of Heroes", "Master Brewer", "Keeper of Tales",
            "Patron of Guilds", "Lord of the Inn", "Legendary Host", "Tavern Royalty",
        };
        static readonly string[] HighTitles = { "Baron of the Crossroads", "Viscount of Ale", "Count of Hearths", "Marquis of Tales", "Duke of the Road", "Prince of Taverns", "King of the Crossroads", "The Eternal Host" };
        public static string Title(int rank) => rank >= 30 ? HighTitles[Mathf.Clamp((rank - 30) / 10, 0, HighTitles.Length - 1)] : Titles[Mathf.Clamp(rank / 3, 0, Titles.Length - 1)];

        /// <summary>Every rank: +2% gold. Milestones unlock perks.</summary>
        public static double GoldBonus(State s) => 0.02 * s.rank;
        public static int ExtraCandidates(State s) => s.rank >= 5 ? 1 : 0;
        public static int ExtraStash(State s) => s.rank >= 55 ? 90 : s.rank >= 30 ? 50 : s.rank >= 10 ? 20 : s.rank >= 4 ? 10 : 0;
        public static float QuestSpeed(State s) => s.rank >= 60 ? 0.2f : s.rank >= 35 ? 0.15f : s.rank >= 15 ? 0.1f : s.rank >= 8 ? 0.05f : 0f;
        public static int ExtraBoard(State s) => (s.rank >= 20 ? 1 : 0) + (s.rank >= 50 ? 1 : 0) + (s.rank >= 80 ? 1 : 0);
        public static float Power(State s) => s.rank >= 85 ? 0.15f : s.rank >= 65 ? 0.1f : s.rank >= 40 ? 0.05f : 0f;
        public static double TipMul(State s) => s.rank >= 25 ? 1.25 : 1.0;
        public static double OfflineHours(State s) => s.rank >= 45 ? 12 : 0;
        public static double CaravanMul(State s) => s.rank >= 75 ? 1.2 : 1.0;
        public static float Xp(State s) => s.rank >= 90 ? 0.2f : 0f;
        public static double Mythic(State s) => s.rank >= 95 ? 0.03 : 0;
        public static double CrownGold(State s) => s.rank >= 100 ? 1.5 : 1.0;

        /// <summary>A 4-hour hourglass every Monday from rank 70.</summary>
        public static bool WeeklyGlass(State s)
        {
            if (s.rank < 70) return false;
            int wk = (Sim.Today() + 3) / 7;   // weeks change on Monday
            if (s.rankGlassWeek == wk) return false;
            s.rankGlassWeek = wk;
            Warps.Give(s, 1);
            return true;
        }

        /// <summary>Every 5 ranks from 25: a chest with gold and gear (hourglasses at 25/50/75/100).</summary>
        public static string Chest(State s, int rank)
        {
            if (rank < 25 || rank % 5 != 0) return null;
            double g = Math.Floor(Math.Max(5000 * Sim.CM(s), Sim.Income(s) * 600 * (1 + rank / 25)));
            Sim.AddGold(s, g);
            var it = Gear.Make(s, Goals.TopPower(s), new System.Random(), 2, rank >= 90 ? 5 : rank >= 50 ? 4 : 3);
            Gear.Add(s, it);
            string extra = "";
            if (rank % 25 == 0) { Warps.Give(s, 1, rank / 25); extra = ", " + (rank / 25) + "× 4-hour hourglass"; }
            return "+" + Num.F(g) + " gold, " + Gear.Colored(it) + extra;
        }

        public static readonly (int rank, string perk)[] Perks =
        {
            (2, "Decorations shop: more items"), (4, "+10 stash space"), (5, "A fourth adventurer can wait at the door"),
            (6, "Decorations shop: rare items"), (8, "Quests 5% faster"), (10, "+20 stash space"),
            (12, "Decorations shop: legendary items"), (15, "Quests 10% faster"), (20, "+1 party out at a time"),
            (25, "Tips +25%"), (30, "+30 more stash space"), (35, "Quests 15% faster"), (40, "+5% hero power"),
            (45, "Offline earnings pile up 12 hours longer"), (50, "+1 more party"), (55, "+40 more stash space"),
            (60, "Quests 20% faster"), (65, "+10% hero power"), (70, "A free 4-hour hourglass every Monday"),
            (75, "Caravans +20% profit"), (80, "+1 more party"), (85, "+15% hero power"), (90, "+20% quest XP"),
            (95, "+3% Mythic chance from bosses"), (100, "The Crown: +50% gold from everything"),
        };

        public static readonly List<int> RankUps = new List<int>();

        public static void Add(State s, double xp)
        {
            if (s.rank >= Max) { s.rankXp = 0; return; }
            s.rankXp += xp;
            while (s.rank < Max && s.rankXp >= Need(s.rank)) { s.rankXp -= Need(s.rank); s.rank++; RankUps.Add(s.rank); }
            if (s.rank >= Max) s.rankXp = 0;
        }
    }

    // ------------------------------------------------------------------ achievements
    public class AchDef
    {
        public string name, desc;
        public Func<State, double> stat;
        public double[] tiers;
    }

    public static class Achievements
    {
        static AchDef A(string n, string d, Func<State, double> f, params double[] t) => new AchDef { name = n, desc = d, stat = f, tiers = t };

        public static readonly string[] TierName = { "Bronze", "Silver", "Gold" };
        public static readonly string[] TierHex = { "D9935A", "D8DDE3", "FFD36B" };

        public static readonly AchDef[] All =
        {
            A("Coin Collector", "Earn {0} gold in total", s => s.totalGold, 10000, 10000000, 10000000000),
            A("Busy Barkeep", "Serve {0} tips by tapping the common room", s => s.taps, 100, 1000, 5000),
            A("Questgiver", "Win {0} quests", s => s.st.questsWon, 10, 100, 500),
            A("Hard Lessons", "Survive {0} failed quests", s => s.st.questsLost, 5, 30, 100),
            A("Dragonslayer", "Defeat {0} region bosses", s => s.legendWins, 1, 2, 4),
            A("Bounty Hunter", "Finish {0} daily bounties", s => s.st.bounties, 3, 25, 100),
            A("Delver", "Reach dungeon floor {0}", s => s.deepest, 5, 12, 25),
            A("Floor by Floor", "Clear {0} dungeon floors", s => s.st.floors, 10, 75, 300),
            A("Hospitality", "Fulfil {0} guest requests", s => s.st.requests, 5, 40, 150),
            A("Eventful Nights", "Deal with {0} tavern events", s => s.events, 5, 30, 100),
            A("Recruiter", "Hire {0} adventurers", s => s.st.hires, 5, 25, 80),
            A("Seasoned", "Have a hero reach level {0}", s => MaxHeroLevel(s), 10, 25, 50),
            A("Treasure Hunter", "Find {0} items", s => s.st.itemsFound, 25, 200, 1000),
            A("Shiny!", "Find {0} Epic items", s => s.st.epics, 1, 15, 60),
            A("Legendary Haul", "Find {0} Legendary items", s => s.st.legendaries, 1, 5, 25),
            A("Hammer Time", "Upgrade gear {0} times at the blacksmith", s => s.st.smithUps, 5, 50, 200),
            A("Scrapper", "Salvage {0} items", s => s.st.salvaged, 10, 100, 400),
            A("Good Customer", "Buy {0} items from the merchant", s => s.st.merchantBuys, 1, 10, 40),
            A("Head Chef", "Cook {0} meals by hand", s => s.st.cooked, 50, 500, 3000),
            A("Builder", "Buy {0} tavern upgrades", s => s.st.upgrades, 25, 200, 800),
            A("Interior Designer", "Own {0} decorations", s => s.decor.Count, 2, 6, 12),
            A("Animal Friends", "Heroes find {0} pets", s => s.st.petsFound, 1, 5, 15),
            A("Matching Outfit", "Complete {0} gear sets on heroes", s => s.st.setsDone, 1, 4, 12),
            A("Brothers in Arms", "Have {0} sworn bonds between heroes", s => SwornCount(s), 1, 3, 6),
            A("Balladeer", "Earn {0} legends", s => s.legends.Count, 3, 15, 35),
            A("Moving On", "Sell the tavern {0} times", s => s.sells, 1, 3, 6),
            A("Festive Spirit", "Finish {0} seasonal quests", s => s.st.seasonal, 1, 7, 25),
            A("Climbing the Ranks", "Reach tavern rank {0}", s => s.rank, 5, 15, 30),
            A("High Roller", "Win {0} games of knucklebones", s => s.diceWins, 1, 10, 50),
            A("Merchant Prince", "Bring home {0} caravans", s => s.st.caravans, 1, 20, 100),
            A("Wedding Bells", "Hold {0} weddings", s => s.weddings, 1, 3, 6),
            A("Naturalist", "Fill {0} bestiary entries", s => s.beasts.Count, 10, 25, 40),
            A("Myth Maker", "Find {0} Mythic items", s => s.st.mythics, 1, 3, 10),
            A("Wise Old Heads", "Retire {0} heroes as mentors", s => s.mentors.Count, 1, 3, 6),
            A("Their Own Story", "Finish {0} personal quests", s => s.personalDone, 1, 3, 8),
            A("Sparring Partner", "Spar {0} times in the yard", s => s.spars, 5, 50, 200),
            A("Time Bender", "Use {0} hourglasses", s => s.warpsUsed, 1, 10, 40),
            A("Hands Off", "Let the Quest Master run {0} quests", s => s.autoQuests, 10, 100, 500),
            A("Winter Wonder", "Collect {0} Snowflakes", s => s.flakesTotal, 50, 200, 600),
            A("Monument Builder", "Finish {0} wonder stages", s => s.st.wonderStages, 5, 10, 20),
            A("They Grow Up So Fast", "Evolve {0} pets", s => s.petsEvolved, 1, 4, 10),
            A("Hall of Heroes", "Raise {0} statues", s => s.statues.Count, 1, 5, 15),
            A("Royalty", "Reach tavern rank {0}", s => s.rank, 50, 75, 100),
        };

        static double MaxHeroLevel(State s) { int m = 0; foreach (var h in s.heroes) m = Math.Max(m, h.level); return Math.Max(m, s.bestLevel); }
        static double SwornCount(State s) { int n = 0; foreach (var b in s.bonds) if (!b.rival && b.points >= Bonds.Sworn) n++; return Math.Max(n, s.bestSworn); }

        public static string Desc(AchDef a, int tier) => string.Format(a.desc, Num.F(a.tiers[Mathf.Min(tier, 2)]));

        /// <summary>Tier earned by the current stats (0..3).</summary>
        public static int Earned(State s, int i)
        {
            double v = All[i].stat(s);
            int t = 0;
            while (t < 3 && v >= All[i].tiers[t]) t++;
            return t;
        }

        /// <summary>Gold reward for claiming a tier (scales with income), plus scrap.</summary>
        public static double GoldReward(State s, int tier) => Math.Floor(Math.Max(100 * Sim.CM(s), Sim.Income(s) * (tier == 0 ? 120 : tier == 1 ? 600 : 1800)));
        public static int ScrapReward(int tier) => tier == 0 ? 3 : tier == 1 ? 12 : 30;

        public static int Claimable(State s)
        {
            int n = 0;
            for (int i = 0; i < All.Length; i++) if (Earned(s, i) > s.ach[i]) n++;
            return n;
        }

        public static readonly List<string> Unlocked = new List<string>();
        static int[] seen;

        /// <summary>Spots newly earned tiers (for toasts). Cheap: called a few times a second.</summary>
        public static void Watch(State s)
        {
            if (seen == null || seen.Length != All.Length) { seen = new int[All.Length]; for (int i = 0; i < All.Length; i++) seen[i] = Earned(s, i); return; }
            for (int i = 0; i < All.Length; i++)
            {
                int e = Earned(s, i);
                if (e > seen[i]) { seen[i] = e; Unlocked.Add(TierName[e - 1] + ": " + All[i].name); }
            }
        }

        public static void Claim(State s, int i)
        {
            int e = Earned(s, i);
            while (s.ach[i] < e)
            {
                int t = s.ach[i];
                Sim.AddGold(s, GoldReward(s, t));
                s.scrap += ScrapReward(t);
                Rank.Add(s, 60 * (t + 1));
                s.ach[i]++;
            }
        }
    }

    // ------------------------------------------------------------------ decorations
    public class DecorDef
    {
        public string name, desc;
        public double cost;
        public int rank;            // tavern rank needed
        public float income, rent, success, death, xp, power, time, tip, rest;
        public int meals;
    }

    public static class Decor
    {
        public static readonly DecorDef[] All =
        {
            new DecorDef { name = "Stag Trophy", desc = "+5% income", cost = 800, income = 0.05f },
            new DecorDef { name = "Golden Tankard", desc = "Tips +50%", cost = 1500, tip = 0.5f },
            new DecorDef { name = "Bear-skin Rug", desc = "+10% rent", cost = 3000, rent = 0.1f },
            new DecorDef { name = "Guild Banners", desc = "+2% quest success", cost = 6000, rank = 2, success = 0.02f },
            new DecorDef { name = "Map Table", desc = "Quests 5% faster", cost = 12000, rank = 2, time = 0.05f },
            new DecorDef { name = "Suit of Armour", desc = "Death risk -10%", cost = 25000, rank = 2, death = 0.1f },
            new DecorDef { name = "Herb Garden", desc = "+10 pantry space", cost = 40000, rank = 6, meals = 10 },
            new DecorDef { name = "Stained-glass Window", desc = "Heroes rest 25% faster", cost = 80000, rank = 6, rest = 0.25f },
            new DecorDef { name = "Wall of Weapons", desc = "+5% hero power", cost = 150000, rank = 6, power = 0.05f },
            new DecorDef { name = "Great Chandelier", desc = "+15% income", cost = 400000, rank = 12, income = 0.15f },
            new DecorDef { name = "Hero Statue", desc = "+15% quest XP", cost = 900000, rank = 12, xp = 0.15f },
            new DecorDef { name = "Dragon Skull", desc = "+4% success, +5% power", cost = 3000000, rank = 12, success = 0.04f, power = 0.05f },
        };

        public static bool Has(State s, int i) => s.decor.Contains(i);
        public static float Sum(State s, Func<DecorDef, float> f) { float v = 0; foreach (int i in s.decor) if (i >= 0 && i < All.Length) v += f(All[i]); return v; }
        public static double Cost(State s, int i) => All[i].cost * Math.Pow(Sim.CM(s), 0.6);

        public static bool Buy(State s, int i)
        {
            if (Has(s, i) || s.rank < All[i].rank || !Sim.Pay(s, Cost(s, i))) return false;
            s.decor.Add(i);
            return true;
        }
    }

    // ------------------------------------------------------------------ pets
    public static class Pets
    {
        public static readonly string[] Name = { "Wolf Pup", "Raven", "Tabby Cat", "Snowy Owl", "Ferret", "Baby Dragon" };
        static readonly string[][] Evolved =
        {
            new[] { "Wolf Pup", "Dire Wolf", "Moon Wolf" }, new[] { "Raven", "Storm Raven", "Night Herald" }, new[] { "Tabby Cat", "Lynx", "Shadow Panther" },
            new[] { "Snowy Owl", "Great Owl", "Elder Owl" }, new[] { "Ferret", "Treasure Ferret", "Gilded Mink" }, new[] { "Baby Dragon", "Drake", "Elder Dragon" },
        };
        public static readonly int[] EvolveAt = { 0, 25, 100 };
        public static float StageMul(int stage) => stage >= 2 ? 2.2f : stage == 1 ? 1.6f : 1f;
        public static string NameOf(Hero h) => h.pet < 0 ? "" : Evolved[h.pet][Mathf.Clamp(h.petStage, 0, 2)];
        public static string DescOf(Hero h)
        {
            if (h.pet < 0) return "";
            float k = StageMul(h.petStage);
            switch (h.pet)
            {
                case 0: return "+" + Mathf.RoundToInt(8 * k) + "% power";
                case 1: return "+" + Mathf.RoundToInt(10 * k) + "% quest gold";
                case 2: return "+" + Mathf.RoundToInt(3 * k) + "% success";
                case 3: return "+" + Mathf.RoundToInt(15 * k) + "% XP";
                case 4: return "+" + Mathf.RoundToInt(15 * k) + "% extra loot";
                default: return "+" + Mathf.RoundToInt(10 * k) + "% power, +" + Mathf.RoundToInt(5 * k) + "% success";
            }
        }
        public static string Progress(Hero h) => h.pet < 0 ? "" : h.petStage >= 2 ? "fully grown" : h.petQuests + "/" + EvolveAt[h.petStage + 1] + " quests to grow";

        /// <summary>Counts a won quest; returns a line if the pet evolves.</summary>
        public static string Grow(State s, Hero h)
        {
            if (h.pet < 0 || h.petStage >= 2) return null;
            h.petQuests++;
            if (h.petQuests < EvolveAt[h.petStage + 1]) return null;
            string before = NameOf(h);
            h.petStage++;
            s.petsEvolved++;
            return "<color=#8CE07A>" + h.first + "'s " + before + " grew into a <b>" + NameOf(h) + "</b>! (" + DescOf(h) + ")</color>";
        }
        public static readonly string[] Desc = { "+8% power", "+10% quest gold", "+3% success", "+15% XP", "+15% extra loot", "+10% power, +5% success" };
        public static readonly Color[] Col = { Pal.H("8A8D91"), Pal.H("2B2B33"), Pal.H("D9934A"), Pal.H("F1F1F1"), Pal.H("A9773F"), Pal.H("C8483A") };

        /// <summary>Rolled once per hero after a won quest: about 5%, the dragon is rare.</summary>
        public static int Roll(System.Random r)
        {
            if (r.NextDouble() > 0.05) return -1;
            return r.NextDouble() < 0.04 ? 5 : r.Next(5);
        }
    }

    // ------------------------------------------------------------------ gear sets
    public static class Sets
    {
        public static readonly string[] Name = { "Wolfguard", "Gilded Merchant", "Sage's", "Windwalker" };
        public static readonly string[] Two = { "+10% power", "+20% quest gold", "+20% XP", "Quests 10% faster" };
        public static readonly string[] Three = { "Death risk -30%", "+40% gold, better loot", "+8% success", "Quests 20% faster, +5% success" };

        public static int Count(State s, Hero h, int set)
        {
            int n = 0;
            foreach (var it in s.items) if (it.owner == h.id && it.set == set) n++;
            return n;
        }

        public static void Apply(State s, Hero h, Mods m)
        {
            for (int k = 0; k < Name.Length; k++)
            {
                int n = Count(s, h, k);
                if (n < 2) continue;
                bool full = n >= 3;
                switch (k)
                {
                    case 0: m.heroPower[h.id] = (m.heroPower.TryGetValue(h.id, out var p) ? p : 0) + 0.1f; if (full) m.deathMul *= 0.7f; break;
                    case 1: m.gold += full ? 0.6f : 0.2f; if (full) m.rarity += 1; break;
                    case 2: m.xp += 0.2f; if (full) m.success += 0.08f; break;
                    default: m.time += full ? 0.2f : 0.1f; if (full) m.success += 0.05f; break;
                }
            }
        }
    }

    // ------------------------------------------------------------------ bonds
    public static class Bonds
    {
        public const int Friends = 5, Comrades = 15, Sworn = 30;

        public static Bond Get(State s, int a, int b, bool create = false)
        {
            if (a > b) { int t = a; a = b; b = t; }
            foreach (var x in s.bonds) if (x.a == a && x.b == b) return x;
            if (!create) return null;
            var n = new Bond { a = a, b = b };
            s.bonds.Add(n);
            return n;
        }

        public static string Label(Bond b)
        {
            if (b.married) return "Married";
            if (!b.rival && b.points >= Sworn)
            {
                var s = GameManager.Instance != null ? GameManager.Instance.S : null;
                var x = s?.HeroById(b.a); var y = s?.HeroById(b.b);
                if (x != null && y != null && x.gender != y.gender) return "Sweethearts";
            }
            if (b.rival) return b.points >= Comrades ? "Bitter Rivals" : "Rivals";
            return b.points >= Sworn ? "Sworn Siblings" : b.points >= Comrades ? "Comrades" : b.points >= Friends ? "Friends" : "Acquaintances";
        }

        public static float Power(Bond b)
        {
            if (b.rival) return b.points >= Comrades ? 0.12f : b.points >= Friends ? 0.08f : 0f;
            if (b.married) return 0.15f;
            return b.points >= Sworn ? 0.10f : b.points >= Comrades ? 0.06f : b.points >= Friends ? 0.03f : 0f;
        }

        public static string Effect(Bond b) =>
            b.rival ? (Power(b) > 0 ? "+" + Mathf.RoundToInt(Power(b) * 100) + "% party power, +15% death risk" : "no effect yet")
                    : (Power(b) > 0 ? "+" + Mathf.RoundToInt(Power(b) * 100) + "% party power" + (b.married ? ", -30% death risk" : b.points >= Sworn ? ", -15% death risk" : "") : "no effect yet");

        /// <summary>After a quest: everyone in the party grows closer (or more competitive).</summary>
        public static List<string> Grow(State s, List<Hero> party, bool won, System.Random r)
        {
            var news = new List<string>();
            for (int i = 0; i < party.Count; i++)
                for (int j = i + 1; j < party.Count; j++)
                {
                    var b = Get(s, party[i].id, party[j].id, true);
                    string before = Label(b);
                    if (b.points == 0 && r.NextDouble() < 0.18) b.rival = true;
                    b.points += won ? 2 : 1;
                    string after = Label(b);
                    if (after != before && Power(b) > 0) news.Add(party[i].first + " & " + party[j].first + " are now " + after + "!");
                }
            return news;
        }

        public static void Apply(State s, List<Hero> party, Mods m)
        {
            for (int i = 0; i < party.Count; i++)
                for (int j = i + 1; j < party.Count; j++)
                {
                    var b = Get(s, party[i].id, party[j].id);
                    if (b == null) continue;
                    m.partyPower += Power(b);
                    if (b.rival && Power(b) > 0) m.deathMul *= 1.15f;
                    if (!b.rival && b.points >= Sworn) m.deathMul *= b.married ? 0.7f : 0.85f;
                }
        }

        public static void Forget(State s, int heroId)
        {
            s.bonds.RemoveAll(b => b.a == heroId || b.b == heroId);
            foreach (var x in s.horses) if (x.owner == heroId) x.owner = 0;   // their horse waits in the stable
        }
    }

    // ------------------------------------------------------------------ seasons
    public class Season
    {
        public string name, quest, blurb, item;
        public int m0, d0, m1, d1;    // active from m0/d0 to m1/d1 (may wrap the year)
        public Color col;
    }

    public static class Seasons
    {
        public static readonly Season[] All =
        {
            new Season { name = "Winter Feast", m0 = 11, d0 = 25, m1 = 1, d1 = 7, col = Pal.H("8CD3FF"), quest = "The Frost Giant's Feast", blurb = "Steal back the winter roast from a greedy frost giant.", item = "Frostberry Charm" },
            new Season { name = "Spring Fair", m0 = 3, d0 = 20, m1 = 4, d1 = 20, col = Pal.H("F48FB1"), quest = "The Runaway Maypole", blurb = "A cursed maypole is dancing away through the meadows.", item = "Blossom Locket" },
            new Season { name = "Midsummer", m0 = 6, d0 = 15, m1 = 7, d1 = 15, col = Pal.H("FFD36B"), quest = "Sun Sprite Mischief", blurb = "Sun sprites have hidden all the festival lanterns.", item = "Sunstone Pendant" },
            new Season { name = "Harvest Moon", m0 = 9, d0 = 15, m1 = 10, d1 = 15, col = Pal.H("FF9A4A"), quest = "The Scarecrow King", blurb = "The scarecrows have crowned a king and want the harvest.", item = "Golden Sheaf Brooch" },
            new Season { name = "All Hallows", m0 = 10, d0 = 20, m1 = 11, d1 = 5, col = Pal.H("B48CFF"), quest = "The Pumpkin Rider", blurb = "A rider with a pumpkin head haunts the crossroads.", item = "Jack-o'-Lantern Charm" },
        };

        public static Season Current()
        {
            var now = DateTime.Now;
            int key = now.Month * 100 + now.Day;
            foreach (var se in All)
            {
                int a = se.m0 * 100 + se.d0, b = se.m1 * 100 + se.d1;
                if (a <= b ? key >= a && key <= b : key >= a || key <= b) return se;
            }
            return null;
        }

        public static QuestDef Quest(State s)
        {
            var se = Current();
            if (se == null) return null;
            int top = 0;
            for (int i = 0; i < 10; i++) if (Sim.Unlocked(s, i)) top = i;
            var b = Sim.Reg(s).quests[Mathf.Clamp(top - 1, 0, 9)].Clone();
            b.id = "season"; b.boss = false; b.name = se.quest; b.blurb = se.blurb; b.tag = se.name;
            b.seconds = 1800; b.gold *= 2.5; b.power *= 1.2; b.rarityBoost = 1;
            b.win = "{0} saved the " + se.name + "! The whole village cheers.";
            b.lose = "The " + se.name + " is ruined... until tomorrow.";
            return b;
        }

        public static Item Reward(State s, QuestDef q, System.Random r)
        {
            var se = Current();
            var it = Gear.Make(s, q.power, r, 2, 3);
            it.slot = 2; it.cls = -1;
            it.power = Mathf.Max(2, Mathf.RoundToInt((float)q.power * 0.05f));
            Gear.Roll(it, r);
            it.name = se != null ? se.item : "Festival Charm";
            return it;
        }
    }
}
