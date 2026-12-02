using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    // ================================================================== staff
    public static class Staff
    {
        public static readonly string[] Name = { "Barmaid", "Bouncer", "Scout", "Stablehand" };
        public static readonly string[] Blurb =
        {
            "Serves tables faster: +8% common room income per level.",
            "Keeps the peace: +10% tips per level, and 15% smaller losses from bad events per level.",
            "Reads the trails ahead: +1.5% quest success per level.",
            "Grooms the horses: +12% horse bonuses per level. Needs the stable.",
        };
        public static readonly int[] Max = { 10, 5, 10, 5 };
        static readonly double[] Base = { 1500, 4000, 6000, 8000 };

        public static int Lvl(State s, int i) => s.staff != null && i < s.staff.Length ? s.staff[i] : 0;
        public static double Cost(State s, int i) => Math.Floor(Base[i] * Math.Pow(2.2, Lvl(s, i)) * Sim.CM(s));
        public static bool CanHire(State s, int i) => i != 3 || s.stable > 0;

        public static bool Buy(State s, int i)
        {
            if (Lvl(s, i) >= Max[i] || !CanHire(s, i) || !Sim.Pay(s, Cost(s, i))) return false;
            s.staff[i]++;
            return true;
        }

        public static double BarMul(State s) => 1 + 0.08 * Lvl(s, 0);
        public static double TipMul(State s) => 1 + 0.10 * Lvl(s, 1);
        public static double LossMul(State s) => Math.Max(0.25, 1 - 0.15 * Lvl(s, 1));
        public static float Success(State s) => 0.015f * Lvl(s, 2);
        public static float HorseMul(State s) => 1 + 0.12f * Lvl(s, 3);
    }

    // ================================================================== stable + horses
    [Serializable]
    public class Horse
    {
        public int id, breed, owner;
        public string name = "";
    }

    public static class Stable
    {
        public const int MaxLevel = 5;
        public static readonly string[] Breed = { "Pony", "Courser", "Destrier", "Desert Arabian", "Unicorn" };
        public static readonly float[] Speed = { 0.05f, 0.10f, 0.06f, 0.15f, 0.15f };
        public static readonly float[] Power = { 0f, 0f, 0.08f, 0.02f, 0.05f };
        public static readonly float[] Luck = { 0f, 0f, 0f, 0f, 0.08f };
        static readonly double[] Price = { 2000, 9000, 20000, 60000, -1 };
        public static readonly Color[] Coat = { Pal.H("A9773F"), Pal.H("6B4423"), Pal.H("2B2B33"), Pal.H("E8DCC0"), Color.white };
        public static readonly string[] Names = { "Clover", "Thunder", "Biscuit", "Shadow", "Maple", "Comet", "Ember", "Willow", "Duke", "Pepper", "Storm", "Hazel" };

        public static double Cost(State s) => Math.Floor(10000 * Math.Pow(3, s.stable) * Sim.CM(s));
        public static int Stalls(State s) => s.stable <= 0 ? 0 : s.stable + 1;
        public static float Speed01(State s) => 0.03f * s.stable;
        public static double HorsePrice(State s, int breed) => Price[breed] < 0 ? -1 : Math.Floor(Price[breed] * Math.Pow(Sim.CM(s), 0.7));
        public static bool BreedUnlocked(State s, int b) => b <= Math.Min(3, s.stable - 1 + (b == 0 ? 1 : 0));

        public static bool Build(State s)
        {
            if (s.stable >= MaxLevel || !Sim.Pay(s, Cost(s))) return false;
            s.stable++;
            return true;
        }

        public static Horse Add(State s, int breed)
        {
            // pick a name no other horse in the stable has
            var free = new List<string>(Names);
            foreach (var o in s.horses) free.Remove(o.name);
            if (free.Count == 0) free.AddRange(Names);
            var h = new Horse { id = s.nextItem++, breed = breed, name = free[UnityEngine.Random.Range(0, free.Count)] };
            s.horses.Add(h);
            return h;
        }

        public static double SellPrice(State s, Horse x) => x.breed == 4 ? Math.Floor(HorsePrice(s, 3) * 2) : Math.Floor(HorsePrice(s, x.breed) * 0.5);

        public static void Sell(State s, Horse x)
        {
            Sim.AddGold(s, SellPrice(s, x));
            s.horses.Remove(x);
        }

        /// <summary>The weakest horse that could be traded in for this breed when the stalls are full.</summary>
        public static Horse TradeIn(State s, int breed)
        {
            Horse w = null;
            foreach (var x in s.horses) if (x.breed < breed && x.breed != 4 && (w == null || x.breed < w.breed)) w = x;
            return w;
        }

        public static bool Buy(State s, int breed)
        {
            if (!BreedUnlocked(s, breed)) return false;
            double p = HorsePrice(s, breed);
            Horse trade = null;
            if (s.horses.Count >= Stalls(s))
            {
                trade = TradeIn(s, breed);
                if (trade == null) return false;
                p -= SellPrice(s, trade);
            }
            if (p < 0 || !Sim.Pay(s, p)) return false;
            int owner = 0;
            if (trade != null) { owner = trade.owner; s.horses.Remove(trade); }
            var h = Add(s, breed);
            h.owner = owner;   // the rider keeps riding, on a better horse
            return true;
        }

        public static Horse Of(State s, Hero h)
        {
            foreach (var x in s.horses) if (x.owner == h.id) return x;
            return null;
        }

        /// <summary>Puts the hero on the best horse nobody is riding, if it beats the one they have. Returns the new horse or null.</summary>
        public static Horse AutoRide(State s, Hero h)
        {
            var cur = Of(s, h);
            Horse best = null;
            foreach (var x in s.horses)
                if (x.owner == 0 && (best == null || x.breed > best.breed)) best = x;
            if (best == null || (cur != null && best.breed <= cur.breed)) return null;
            Assign(s, best, h);
            return best;
        }

        public static void Assign(State s, Horse x, Hero h)
        {
            foreach (var o in s.horses) if (o.owner == h.id) o.owner = 0;
            x.owner = h != null ? h.id : 0;
        }

        public static void Apply(State s, List<Hero> party, Mods m)
        {
            if (party.Count == 0) return;
            float mul = Staff.HorseMul(s), speed = 0;
            foreach (var h in party)
            {
                var x = Of(s, h);
                if (x == null) continue;
                speed += Speed[x.breed] * mul;
                m.heroPower[h.id] = (m.heroPower.TryGetValue(h.id, out var p) ? p : 0) + Power[x.breed] * mul;
                m.success += Luck[x.breed] * mul;
            }
            m.time += speed / party.Count + Speed01(s);
        }
    }

    // ================================================================== daily login, daily + weekly goals
    public static class Goals
    {
        static readonly string[] Desc =
        {
            "Win {0} quests", "Serve {0} tips", "Cook {0} meals by hand", "Fulfil {0} guest requests", "Clear {0} dungeon floors",
            "Buy {0} upgrades", "Earn {0} gold", "Find {0} items", "Finish {0} daily bounties", "Handle {0} tavern events",
        };

        public static double Stat(State s, int t)
        {
            switch (t)
            {
                case 0: return s.st.questsWon;
                case 1: return s.taps;
                case 2: return s.st.cooked;
                case 3: return s.st.requests;
                case 4: return s.st.floors;
                case 5: return s.st.upgrades;
                case 6: return s.totalGold;
                case 7: return s.st.itemsFound;
                case 8: return s.st.bounties;
                default: return s.events;
            }
        }

        static double DailyTarget(State s, int t)
        {
            switch (t)
            {
                case 0: return 5; case 1: return 60; case 2: return 20; case 3: return 2; case 4: return 3;
                case 5: return 8; case 6: return Math.Max(2000, Math.Floor(Sim.Income(s) * 2400)); case 7: return 4; case 8: return 2; default: return 2;
            }
        }

        static double WeeklyTarget(State s, int t)
        {
            switch (t)
            {
                case 0: return 40; case 3: return 12; case 4: return 20; case 7: return 30; default: return Math.Max(50000, Math.Floor(Sim.Income(s) * 30000));
            }
        }

        public static string Text(int t, double target) => string.Format(Desc[t], Num.F(target));

        public static int WeekKey()
        {
            var d = DateTime.Now;
            int week = System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return d.Year * 100 + week;
        }

        /// <summary>Rolls new daily tasks each day and a weekly task each week (snapshotting the counters).</summary>
        public static void Refresh(State s)
        {
            int today = Sim.Today();
            if (s.taskDay != today)
            {
                s.taskDay = today;
                s.taskClaimed = 0;
                var pool = new List<int> { 0, 1, 2, 3, 5, 6, 7, 8, 9 };
                if (Sim.DungeonOpen(s)) pool.Add(4);
                if (s.kitchen <= 0) pool.Remove(2);
                var r = new System.Random(today);
                for (int i = 0; i < 3; i++)
                {
                    int k = pool[r.Next(pool.Count)];
                    pool.Remove(k);
                    s.taskType[i] = k;
                    s.taskTarget[i] = DailyTarget(s, k);
                    s.taskBase[i] = Stat(s, k);
                }
            }
            int wk = WeekKey();
            if (s.weekKey != wk)
            {
                s.weekKey = wk;
                s.weekClaimed = false;
                int[] pool = { 0, 3, 6, 7 };
                if (Sim.DungeonOpen(s)) pool = new[] { 0, 3, 4, 6, 7 };
                int k = pool[new System.Random(wk).Next(pool.Length)];
                s.weekType = k;
                s.weekTarget = WeeklyTarget(s, k);
                s.weekBase = Stat(s, k);
            }
        }

        public static double Progress(State s, int i) => Stat(s, s.taskType[i]) - s.taskBase[i];
        public static double WeekProgress(State s) => Stat(s, s.weekType) - s.weekBase;
        public static bool DailyDone(State s, int i) => Progress(s, i) >= s.taskTarget[i];
        public static bool Claimed(State s, int i) => (s.taskClaimed & (1 << i)) != 0;

        public static double DailyGold(State s) => Math.Floor(Math.Max(300 * Sim.CM(s), Sim.Income(s) * 500));

        public static string ClaimDaily(State s, int i)
        {
            if (Claimed(s, i) || !DailyDone(s, i)) return null;
            s.taskClaimed |= 1 << i;
            double g = DailyGold(s);
            Sim.AddGold(s, g);
            s.scrap += 5;
            Rank.Add(s, 40);
            return "+" + Num.F(g) + " gold, +5 scrap";
        }

        public static string ClaimWeekly(State s)
        {
            if (s.weekClaimed || WeekProgress(s) < s.weekTarget) return null;
            s.weekClaimed = true;
            double g = Math.Floor(Math.Max(3000 * Sim.CM(s), Sim.Income(s) * 4000));
            Sim.AddGold(s, g);
            s.scrap += 30;
            Rank.Add(s, 300);
            var it = Gear.Make(s, TopPower(s), new System.Random(), 2, 4);
            Gear.Add(s, it);
            Warps.Give(s, 1);
            return "+" + Num.F(g) + " gold, +30 scrap, " + Gear.Colored(it) + ", a 4-hour hourglass";
        }

        public static double TopPower(State s)
        {
            int top = 0;
            for (int i = 0; i < 10; i++) if (Sim.Unlocked(s, i)) top = i;
            return Sim.Reg(s).quests[top].power;
        }

        // ---- login streak ----
        public static bool LoginPending(State s) => s.loginDay != Sim.Today();

        public static int NextStreak(State s)
        {
            int yesterday = int.Parse(DateTime.Now.AddDays(-1).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture));
            return s.loginDay == yesterday ? s.streak + 1 : 1;
        }

        public static double LoginGold(State s, int streak) => Math.Floor(Math.Max(200 * Sim.CM(s), Sim.Income(s) * 300) * (1 + 0.2 * (Math.Min(streak, 7) - 1)));

        public static string ClaimLogin(State s)
        {
            if (!LoginPending(s)) return null;
            int streak = NextStreak(s);
            s.streak = streak;
            s.loginDay = Sim.Today();
            double g = LoginGold(s, streak);
            Sim.AddGold(s, g);
            s.scrap += Math.Min(streak, 7) * 2;
            string extra = "";
            if (streak % 7 == 0)
            {
                var it = Gear.Make(s, TopPower(s), new System.Random(), 2, 3);
                Gear.Add(s, it);
                extra = ", " + Gear.Colored(it) + " and a 4-hour hourglass";
                Warps.Give(s, 1);
            }
            else if (streak % 7 == 3) { Warps.Give(s, 0); extra = " and a 1-hour hourglass"; }
            return "+" + Num.F(g) + " gold, +" + Math.Min(streak, 7) * 2 + " scrap" + extra;
        }
    }

    // ================================================================== story
    public class Chapter
    {
        public string title, goal;
        public string[] who, said;
        public int kind, target;      // objective
    }

    public static class Story
    {
        static Chapter C(string title, string goal, int kind, int target, params string[] lines)
        {
            var c = new Chapter { title = title, goal = goal, kind = kind, target = target, who = new string[lines.Length / 2], said = new string[lines.Length / 2] };
            for (int i = 0; i < lines.Length / 2; i++) { c.who[i] = lines[i * 2]; c.said[i] = lines[i * 2 + 1]; }
            return c;
        }

        // objective kinds: 0 win quest #target, 1 common room level, 2 rooms built, 3 kitchen level, 4 heroes, 5 dungeon floor,
        // 6 bard stage, 7 blacksmith level, 8 stable level, 9 legends
        public static readonly Chapter[][] Regions =
        {
            new[]
            {
                C("The Keys to the Inn", "Reach Common Room level 5", 1, 5,
                  "Old Marta", "So you're the one who bought my tavern. The roof leaks, the ale is sour, and the rats are bigger than the cat.",
                  "Old Marta", "Get the common room going again. Coin first, dreams later.",
                  "You", "I'll have the place singing in no time."),
                C("Rats in the Walls", "Win \"Rats in the Cellar\"", 0, 0,
                  "Old Marta", "Hear that scratching? That's not the wind. Something's been at the barrels next door for weeks.",
                  "Old Marta", "Put a name on the quest board and find someone brave, or at least hungry."),
                C("Beds for the Weary", "Build 3 guest rooms", 2, 3,
                  "Brother Aldo", "Peace be on this house! I walk the old roads, and I tell you: travellers are coming back to the crossroads.",
                  "Brother Aldo", "They'll need beds. Heroes stay where they can sleep, and they quest for whoever feeds them."),
                C("Smoke over the Mill", "Win \"The Haunted Mill\"", 0, 5,
                  "Brother Aldo", "The old mill burns with cold green fire at night. The miller died there long ago... and something woke him.",
                  "Old Marta", "My grandmother said the mill was built on a dragon's bones. Foolish talk. I hope."),
                C("The Wyrm Awakes", "Defeat \"The Wyrm of Old Mill\"", 0, 9,
                  "Brother Aldo", "It was no story. The ground shook last night and the river ran warm. The Wyrm of Old Mill is awake.",
                  "Old Marta", "Every tavern at this crossroads burned the last time it woke. Not this one. Not mine. Not yours.",
                  "You", "Then we end it."),
            },
            new[]
            {
                C("A Cold Welcome", "Reach Common Room level 10", 1, 10,
                  "Thane Borin", "Hmph. A lowlander running a tavern in my pass. Your ale had better be stronger than your knees.",
                  "Thane Borin", "Warm the place up. Dwarves don't drink in cold rooms."),
                C("Lost in the Drifts", "Win \"Snowed-in Caravan\"", 0, 0,
                  "Thane Borin", "A caravan of my kin is stuck below the pass. Send your heroes. I'll owe you a barrel."),
                C("The Forge Remembers", "Get the blacksmith to level 2", 7, 2,
                  "Thane Borin", "Your smith works with cheap iron. Let me show them a dwarven trick or two. Bigger forge, better steel."),
                C("The Silent Mine", "Win \"The Lost Mine\"", 0, 6,
                  "Thane Borin", "My cousin's mine went quiet a fortnight ago. No hammers, no songs. Dwarves are never quiet.",
                  "Brother Aldo", "I followed you up the mountain, friend. Something old is stirring beneath these peaks too."),
                C("Father of Avalanches", "Defeat \"Father of Avalanches\"", 0, 9,
                  "Thane Borin", "The white dragon. Every winter he takes a village. This winter, he takes nothing.",
                  "You", "Raise your mug, Thane. We march at dawn."),
            },
            new[]
            {
                C("Sand in the Ale", "Build 4 guest rooms", 2, 4,
                  "Sayyida Nur", "Welcome, innkeeper. My caravans cross the dunes every moon. Give them beds and they'll give you gold.",
                  "Sayyida Nur", "And please, keep the sand out of the ale."),
                C("A Stable for the Road", "Build the stable", 8, 1,
                  "Sayyida Nur", "No one crosses the desert on foot. Build a stable and my people will bring you their best horses."),
                C("Into the Tomb", "Reach dungeon floor 5", 5, 5,
                  "Sayyida Nur", "The storm uncovered the Sunken Tomb. My grandfather said the Sun King sleeps there with all his gold.",
                  "Brother Aldo", "And his curses. Go carefully."),
                C("The Brass Guardian", "Win \"The Brass Golem\"", 0, 7,
                  "Sayyida Nur", "The golem at the spring has woken. Without water, the oasis dies, and my caravans with it."),
                C("The Storm Phoenix", "Defeat \"The Storm Phoenix\"", 0, 9,
                  "Sayyida Nur", "The phoenix is the storm, and the storm is the phoenix. It will burn until someone puts it out.",
                  "You", "Then we'll bring water. A lot of water."),
            },
            new[]
            {
                C("The Last Tavern", "Reach Common Room level 15", 1, 15,
                  "The Pale Lady", "Ah... a living innkeeper. How quaint. The last one who opened here served the dead for a century.",
                  "The Pale Lady", "Light your fires. The dead like to watch the living drink."),
                C("Songs for the Dead", "Build the bard stage", 6, 1,
                  "The Pale Lady", "Music keeps the restless calm. A tavern without songs on this moor will not last a week."),
                C("Will-o'-the-Wisps", "Win \"Will-o'-the-Wisps\"", 0, 1,
                  "Brother Aldo", "The lights in the bog lead travellers to their graves. We must stop them before the caravans arrive."),
                C("Ballads of the Brave", "Earn 10 legends", 9, 10,
                  "The Pale Lady", "The dead remember heroes. Earn your ballads, innkeeper, and the moor will remember you too."),
                C("The Lich King of Ash", "Defeat \"The Lich King of Ash\"", 0, 9,
                  "The Pale Lady", "He holds my soul in his crown, as he holds them all. Break it and the moor will see dawn again.",
                  "Old Marta", "You came a long way from my leaky little tavern. Finish it, innkeeper.",
                  "You", "For every tavern that burned. For the crossroads."),
            },
        };

        public static Chapter Current(State s)
        {
            var list = Regions[Mathf.Clamp(s.region, 0, Regions.Length - 1)];
            return s.storyStep < list.Length ? list[s.storyStep] : null;
        }

        public static bool Done(State s, Chapter c)
        {
            switch (c.kind)
            {
                case 0: return s.wins[c.target] > 0;
                case 1: return s.bar >= c.target;
                case 2: int n = 0; foreach (int r in s.rooms) if (r >= 0) n++; return n >= c.target;
                case 3: return s.kitchen >= c.target;
                case 4: return s.heroes.Count >= c.target;
                case 5: return s.deepest >= c.target;
                case 6: return s.bard > 0;
                case 7: return s.smith >= c.target;
                case 8: return s.stable >= c.target;
                default: return s.legends.Count >= c.target;
            }
        }

        public static string Claim(State s)
        {
            var c = Current(s);
            if (c == null || !Done(s, c)) return null;
            s.storyStep++;
            double g = Math.Floor(Math.Max(500 * Sim.CM(s), Sim.Income(s) * 900) * (1 + s.storyStep * 0.3));
            Sim.AddGold(s, g);
            s.scrap += 10;
            Rank.Add(s, 120);
            string extra = "";
            if (s.storyStep == Regions[Mathf.Clamp(s.region, 0, 3)].Length)
            {
                var it = Gear.Make(s, Goals.TopPower(s), new System.Random(), 3, 4);
                Gear.Add(s, it);
                extra = ", " + Gear.Colored(it);
            }
            return "+" + Num.F(g) + " gold, +10 scrap" + extra;
        }
    }

    // ================================================================== weekly world boss (shared on the Hub server)
    public static class WorldBoss
    {
        public const double HP = 60000;
        public static readonly string[] Names = { "Gorehoof the Ravager", "The Bone Hydra", "Queen of Thorns", "The Iron Colossus", "Mother of Spiders", "Krakenspawn of the Mere" };
        public static readonly int[] Tiers = { 300, 1000, 3000 };

        public static int Week => Goals.WeekKey();
        public static string Name => Names[Week % Names.Length];

        public static void Refresh(State s)
        {
            if (s.bossWeek != Week) { s.bossWeek = Week; s.bossDmg = 0; s.bossClaim = 0; }
        }

        public static QuestDef Def(State s)
        {
            double top = Goals.TopPower(s);
            return new QuestDef
            {
                id = "worldboss", name = Name, blurb = "A colossal foe threatens every tavern in the realm. Every innkeeper's heroes chip away at it this week.",
                seconds = 1800, power = top * 1.5, gold = Sim.Reg(s).quests[Mathf.Clamp(0, 0, 9)].gold * 3, xp = 120, favored = (HeroClass)(Week % ClassInfo.Count), tag = "World boss", risk = 0f,
                win = "{0} struck a mighty blow!", lose = "{0} was knocked back.",
            };
        }

        /// <summary>Damage is relative to your own top quest, so every region competes fairly.</summary>
        public static QuestResult Resolve(State s, ActiveQuest a, List<Hero> party, Mods m)
        {
            var q = Def(s);
            var r = new System.Random(a.seed);
            double pw = Sim.PartyPower(s, q, party, a.meal, m);
            int dmg = Math.Max(20, (int)Math.Round(pw / Goals.TopPower(s) * 120 * (0.8 + r.NextDouble() * 0.4)));
            Refresh(s);
            s.bossDmg += dmg;
            var res = new QuestResult { quest = q, party = party, success = true, title = "-" + dmg + " HP!" };
            res.story = party.Count > 0 ? party[r.Next(party.Count)].first + " struck " + Name + " for " + dmg + " damage!" : "";
            res.gold = Math.Floor(Sim.QuestGold(s, q, m) * 0.5);
            Sim.AddGold(s, res.gold);
            res.xp = q.xp;
            foreach (var h in party) h.status = 0;
            res.lines.Add("Your damage this week: <b>" + s.bossDmg + "</b>");
            return res;
        }

        public static bool CanClaim(State s, int tier) => s.bossDmg >= Tiers[tier] && (s.bossClaim & (1 << tier)) == 0;

        public static string Claim(State s, int tier)
        {
            if (!CanClaim(s, tier)) return null;
            s.bossClaim |= 1 << tier;
            double g = Math.Floor(Math.Max(1000 * Sim.CM(s), Sim.Income(s) * (tier == 0 ? 600 : tier == 1 ? 1500 : 4000)));
            Sim.AddGold(s, g);
            s.scrap += 10 * (tier + 1);
            Rank.Add(s, 100 * (tier + 1));
            string extra = "";
            var it = Gear.Make(s, Goals.TopPower(s), new System.Random(), 2, tier == 2 ? 5 : 2 + tier);
            Gear.Add(s, it);
            extra = ", " + Gear.Colored(it) + (tier == 2 ? ", a 4-hour hourglass" : ", a 1-hour hourglass");
            Warps.Give(s, tier == 2 ? 1 : 0);
            if (tier == 2 && s.horses.Count < Stable.Stalls(s) && !s.horses.Exists(x => x.breed == 4)) { Stable.Add(s, 4); extra += ", and a <color=#FFB347>Unicorn</color>!"; }
            return "+" + Num.F(g) + " gold" + extra;
        }
    }

    // ================================================================== weather
    public enum Wx { Clear, Cloudy, Rain, Fog, Storm, Snow }

    public static class Weather
    {
        /// <summary>Changes every 30 minutes, the same for everyone at the same time.</summary>
        static long cSlot = -1; static int cRegion = -1; static Wx cWx;

        public static Wx Now(State s)
        {
            long slot = (long)(Clock.Now / 1800);
            if (slot == cSlot && s.region == cRegion) return cWx;
            cSlot = slot; cRegion = s.region; cWx = Roll(s, slot);
            return cWx;
        }

        static Wx Roll(State s, long slot)
        {
            var r = new System.Random((int)(slot % int.MaxValue) * 7919 + s.region);
            double x = r.NextDouble();
            bool cold = Sim.Reg(s).snow || (Seasons.Current() != null && Seasons.Current().name == "Winter Feast");
            bool dry = Sim.Reg(s).biome == 2 && !Festival.Active;
            if (x < 0.42) return Wx.Clear;
            if (x < 0.62) return Wx.Cloudy;
            if (x < 0.80) return dry ? Wx.Clear : cold ? Wx.Snow : Wx.Rain;
            if (x < 0.92) return dry ? Wx.Cloudy : Wx.Fog;
            return dry ? Wx.Cloudy : cold ? Wx.Snow : Wx.Storm;
        }

        public static string Name(Wx w) => w == Wx.Clear ? "Clear" : w == Wx.Cloudy ? "Cloudy" : w == Wx.Rain ? "Rain" : w == Wx.Fog ? "Fog" : w == Wx.Storm ? "Storm" : "Snow";

        /// <summary>Bad weather drives travellers indoors.</summary>
        public static double IncomeMul(Wx w) => w == Wx.Rain || w == Wx.Snow ? 1.1 : w == Wx.Storm ? 1.2 : 1.0;
        public static float QuestSlow(Wx w) => w == Wx.Storm ? 0.15f : w == Wx.Snow ? 0.05f : 0f;

        public static string Effect(Wx w) =>
            w == Wx.Rain ? "travellers shelter inside: +10% income" : w == Wx.Snow ? "+10% income, quests 5% slower" : w == Wx.Storm ? "+20% income, quests 15% slower" : w == Wx.Fog ? "quiet and misty" : null;
    }
}
