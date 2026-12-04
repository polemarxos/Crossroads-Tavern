using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    [Serializable]
    public class Hero
    {
        public int id;
        public string first, epithet;
        public HeroClass cls;
        public Quirk quirk;
        public int level = 1, xp;
        public int gear;            // gear power
        public string gearName = "";
        public int room = -1;       // guest room slot the hero lives in
        public int status;          // 0 = home, 1 = on a quest, 2 = wounded, 3 = busy (escorting a guest)
        public double woundedUntil;
        public int look;            // seed for colours / face
        public int quests, wins;
        public float rest;          // fractional rest XP
        public int[] skills = { -1, -1, -1, -1, -1 };
        public double busyUntil;    // status 3: escorting a guest
        public string busyWhat = "";
        public int pet = -1;
        public int personal;        // personal quest step 0..3
        public int gender;          // 0 unknown (old saves), 1 male, 2 female
        public int petQuests, petStage;   // pet evolution: quests won together, stage 0..2
        public double sparAt;       // training yard: next spar allowed
        public bool Female => gender == 2;

        public string Name => first + " " + epithet;
        public bool Home => status == 0;
    }

    [Serializable]
    public class ActiveQuest
    {
        public int quest;           // index into the region's quests
        public int[] heroes;
        public double start, end;
        public int seed;
        public int meal;            // meal tier eaten before leaving (0 = none)
        public bool walkedIn;       // the party has walked back in the door (just visual)
        public int kind;            // 0 quest, 1 daily bounty, 2 dungeon expedition
        public int floor = 1;       // dungeon floor
        public double pileGold;     // dungeon loot so far
        public List<Item> pile = new List<Item>();
        public int xpSoFar;
        public bool waiting;        // dungeon: floor cleared, waiting for "deeper or home"
        public bool repeat;         // the Quest Master sends this party again when it returns
    }

    [Serializable]
    public class Request
    {
        public int kind;            // 0 meals, 1 escort, 2 trophy, 3 fine dining, 4 tab
        public string who = "", text = "";
        public int need, cls = -1, level, quest, winsAt;
        public double gold, expires, cost;
        public int scrap, item;     // item: rarity of the reward item + 1 (0 = none)
    }

    [Serializable]
    public class Fallen
    {
        public string name, cls, quest;
        public int level;
    }

    [Serializable]
    public class State
    {
        public int version = 1;
        public int region;
        public double gold = 30, runGold, totalGold;
        public int rep, sells;
        public int bar = 1, cellar, kitchen, board = 1;
        public bool cook, brewer;
        public int[] rooms = { 0, -1, -1, -1, -1, -1 };    // -1 = not built, else tier 0..3
        public List<Hero> heroes = new List<Hero>();
        public List<Fallen> fallen = new List<Fallen>();
        public List<ActiveQuest> active = new List<ActiveQuest>();
        public int[] wins = new int[10];
        public double meals;
        public double lastSave;
        public int nextId = 1;
        public double nextArrival;
        public bool sound = true, vibrate = true;
        public int tut;              // tutorial step
        public int legendWins;       // bosses defeated over all runs
        public double taps;

        // ---- 0.2.0 ----
        public List<Item> items = new List<Item>();
        public int nextItem = 1, scrap, smith, bard;
        public List<Hero> candidates = new List<Hero>();
        public double nextCandidate;
        public List<Request> requests = new List<Request>();
        public double nextRequest, nextEvent;
        public double buffMul = 1, buffUntil;
        public string buffName = "";
        public double merchantUntil, merchantNext;
        public List<Item> shop = new List<Item>();
        public int bountyDay;
        public int[] bountyQuest = new int[3], bountyMod = new int[3];
        public int bountyDone;
        public int deepest;
        public List<string> legends = new List<string>();
        public int migrated;

        // ---- 0.3.0: progression (kept when the tavern is sold) ----
        public Stats st = new Stats();
        public int rank;
        public double rankXp;
        public int[] ach = new int[0];
        public List<int> decor = new List<int>();
        public List<Bond> bonds = new List<Bond>();
        public int events, bestLevel, bestSworn, seasonDay;
        public string playerName = "";
        public int nightKey, nightDone;

        // ---- 0.6.0 ----
        public int[] staff = new int[4];
        public int stable;
        public List<Horse> horses = new List<Horse>();
        public int taskDay, taskClaimed;
        public int[] taskType = new int[3];
        public double[] taskTarget = new double[3], taskBase = new double[3];
        public int weekKey, weekType;
        public bool weekClaimed;
        public double weekTarget, weekBase;
        public int loginDay, streak;
        public int storyStep;
        public int bossWeek, bossDmg, bossClaim;

        // ---- 0.7.0 ----
        public List<Mentor> mentors = new List<Mentor>();
        public string tavernName = "";
        public int signColor, emblem, diceWins, diceGames;

        // ---- 0.8.0 ----
        public int yard, wagons, beastPages, weddings, spars;
        public List<Caravan> caravans = new List<Caravan>();
        public List<Beast> beasts = new List<Beast>();

        // ---- 0.9.0: idle ----
        public bool questMaster, repeatDefault = true, steward, stewardOn = true, notify = true, warpGift, notifAsked;
        public int stewardMask = 31, stewardReserve = 1, ledger, warp1, warp4, warpsUsed;

        // ---- 0.10.0: winter festival, automation, achievements ----
        public int flakes, flakesTotal, festDay, festMask, giftDay, giftsOpened, festOwned, festCharmYear;
        public bool autoCaravans, autoSpar, autoServe;
        public List<int> repeatRoutes = new List<int>();
        public int autoQuests, personalDone;

        // ---- 0.12.0: gold sinks ----
        public int[] treasury = new int[4];
        public int donated, bazaarDay, bazaarMask, bazaarSpent;
        public List<Item> bazaarGear = new List<Item>();

        // ---- 0.13.0: tavern wonders (rebuilt every run) ----
        public int[] wonders = new int[4];
        public int wonderBuild = -1, towerDay, reviveDay;
        public double wonderStart, wonderEnd;

        // ---- 0.14.0: rank 100, hall of fame ----
        public int rankGlassWeek;
        public List<Statue> statues = new List<Statue>();
        public bool hofInit;
        public double bestRunGold;
        public int bestRep, mostQuests, petsEvolved;

        const string Key = "tavern_save_v1";

        public static State Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var s = JsonUtility.FromJson<State>(json);
                    if (s != null) { s.Fix(); return s; }
                }
                catch (Exception e) { Debug.LogWarning("[Tavern] save could not be read: " + e.Message); }
            }
            var n = new State();
            n.Fix();
            return n;
        }

        public void Fix()
        {
            if (rooms == null || rooms.Length != RoomTier.Slots)
            {
                var r = new int[RoomTier.Slots];
                for (int i = 0; i < r.Length; i++) r[i] = rooms != null && i < rooms.Length ? rooms[i] : (i == 0 ? 0 : -1);
                rooms = r;
            }
            if (wins == null || wins.Length != 10) wins = new int[10];
            if (heroes == null) heroes = new List<Hero>();
            if (fallen == null) fallen = new List<Fallen>();
            if (active == null) active = new List<ActiveQuest>();
            if (bar < 1) bar = 1;
            if (items == null) items = new List<Item>();
            if (candidates == null) candidates = new List<Hero>();
            if (requests == null) requests = new List<Request>();
            if (shop == null) shop = new List<Item>();
            if (legends == null) legends = new List<string>();
            if (bountyQuest == null || bountyQuest.Length != 3) bountyQuest = new int[3];
            if (bountyMod == null || bountyMod.Length != 3) bountyMod = new int[3];
            if (nextItem < 1) nextItem = 1;
            if (st == null) st = new Stats();
            if (staff == null || staff.Length != 4) { var a2 = new int[4]; if (staff != null) Array.Copy(staff, a2, Math.Min(4, staff.Length)); staff = a2; }
            if (horses == null) horses = new List<Horse>();
            if (mentors == null) mentors = new List<Mentor>();
            if (caravans == null) caravans = new List<Caravan>();
            if (beasts == null) beasts = new List<Beast>();
            if (repeatRoutes == null) repeatRoutes = new List<int>();
            if (treasury == null || treasury.Length < 4) { var t = new int[4]; if (treasury != null) Array.Copy(treasury, t, treasury.Length); treasury = t; }
            if (bazaarGear == null) bazaarGear = new List<Item>();
            if (wonders == null || wonders.Length < 4) wonders = new int[4];
            if (statues == null) statues = new List<Statue>();
            Fame.Init(this);
            if (!warpGift) { warpGift = true; warp1 += 3; warp4 += 1; }   // a welcome gift for the idle update
            foreach (var h in heroes) if (h.gender == 0) h.gender = Names.IsFemale(h.first) ? 2 : 1;
            foreach (var h in candidates) if (h.gender == 0) h.gender = Names.IsFemale(h.first) ? 2 : 1;
            // older saves could have two horses with the same name
            var used = new HashSet<string>();
            foreach (var x in horses)
            {
                if (used.Add(x.name)) continue;
                foreach (var n in Stable.Names) if (!used.Contains(n)) { x.name = n; break; }
                used.Add(x.name);
            }
            if (string.IsNullOrEmpty(tavernName)) tavernName = "The Crossroads Tavern";
            if (taskType == null || taskType.Length != 3) taskType = new int[3];
            if (taskTarget == null || taskTarget.Length != 3) taskTarget = new double[3];
            if (taskBase == null || taskBase.Length != 3) taskBase = new double[3];
            if (decor == null) decor = new List<int>();
            if (bonds == null) bonds = new List<Bond>();
            if (ach == null || ach.Length != Achievements.All.Length) { var a = new int[Achievements.All.Length]; if (ach != null) Array.Copy(ach, a, Math.Min(ach.Length, a.Length)); ach = a; }
            if (string.IsNullOrEmpty(playerName)) playerName = "Innkeeper" + UnityEngine.Random.Range(100, 1000);
            foreach (var h in heroes) FixHero(h);
            foreach (var h in candidates) FixHero(h);
            foreach (var a in active) { if (a.pile == null) a.pile = new List<Item>(); if (a.floor < 1) a.floor = 1; }
            foreach (var it in items) { if (it.affix == null) it.affix = new int[0]; if (it.val == null) it.val = new int[0]; }
            // 0.1 -> 0.2: the single gear value becomes a real weapon in the stash, worn by its hero
            if (migrated < 2)
            {
                migrated = 2;
                foreach (var h in heroes)
                    if (h.gear > 0)
                    {
                        items.Add(new Item { id = nextItem++, slot = 0, cls = (int)h.cls, rarity = 0, power = h.gear, name = string.IsNullOrEmpty(h.gearName) ? "Old Weapon" : h.gearName, owner = h.id });
                        h.gear = 0; h.gearName = "";
                    }
                if (heroes.Count > 0 || totalGold > 0) tut = 99;
            }
            if (board < 1) board = 1;
        }

        public void Save()
        {
            lastSave = Clock.Now;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        static void FixHero(Hero h)
        {
            if (h.skills == null || h.skills.Length != 5) h.skills = new[] { -1, -1, -1, -1, -1 };
            if (h.busyWhat == null) h.busyWhat = "";
        }

        public Hero HeroById(int id)
        {
            foreach (var h in heroes) if (h.id == id) return h;
            return null;
        }

        public Hero InRoom(int slot)
        {
            foreach (var h in heroes) if (h.room == slot) return h;
            return null;
        }
    }
}
