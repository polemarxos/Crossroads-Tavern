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
        public int status;          // 0 = home, 1 = on a quest, 2 = wounded
        public double woundedUntil;
        public int look;            // seed for colours / face
        public int quests, wins;
        public float rest;          // fractional rest XP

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

        void Fix()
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
            if (board < 1) board = 1;
        }

        public void Save()
        {
            lastSave = Clock.Now;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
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
