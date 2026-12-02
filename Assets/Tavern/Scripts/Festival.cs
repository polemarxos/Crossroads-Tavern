using System;
using UnityEngine;

namespace Tavern
{
    /// <summary>
    /// The Winter Festival (during the Winter Feast season, 25 Nov – 7 Jan): snow everywhere, a gift box every day,
    /// three festive quests a day that pay Snowflakes, and a festival stall that sells for Snowflakes.
    /// </summary>
    public static class Festival
    {
        public static bool Active { get { var se = Seasons.Current(); return se != null && se.name == "Winter Feast"; } }

        // ------------------------------------------------------------------ festive quests (kind 7)
        public static readonly string[] QName = { "Snowball Ambush", "The Lost Reindeer", "Krampus at the Crossroads" };
        static readonly string[] QBlurb =
        {
            "Goblins have built a snow fort on the road and are pelting every traveller. Time to storm it.",
            "The toymaker's reindeer bolted into the hills before the big night. Bring it home before the wolves find it.",
            "A horned shadow with a sack and a chain has come for the naughty. Some of the patrons look nervous.",
        };
        public static readonly int[] Flakes = { 4, 7, 12 };
        static readonly int[] Secs = { 1200, 2400, 3600 };
        static readonly double[] Pow = { 1.0, 1.15, 1.35 };

        public static QuestDef Def(State s, int i)
        {
            i = Mathf.Clamp(i, 0, 2);
            int top = 0;
            for (int k = 0; k < 10; k++) if (Sim.Unlocked(s, k)) top = k;
            var b = Sim.Reg(s).quests[Mathf.Clamp(top - 2 + i, 0, 9)].Clone();
            b.id = "fest" + i; b.boss = false; b.name = QName[i]; b.blurb = QBlurb[i]; b.tag = "Winter Festival";
            b.seconds = Secs[i]; b.power *= Pow[i]; b.gold *= 1.5; b.rarityBoost = 1;
            b.win = "{0} came back covered in snow and laughing. +" + Flakes[i] + " Snowflakes!";
            b.lose = "The festival will have to wait. Try again tomorrow.";
            return b;
        }

        static void NewDay(State s) { int t = Sim.Today(); if (s.festDay != t) { s.festDay = t; s.festMask = 0; } }
        public static bool Available(State s, int i) { NewDay(s); return Active && (s.festMask & (1 << i)) == 0; }
        public static void Took(State s, int i) { NewDay(s); s.festMask |= 1 << i; }

        public static void AddFlakes(State s, int n) { s.flakes += n; s.flakesTotal += n; }

        // ------------------------------------------------------------------ daily gift box
        public static bool GiftReady(State s) => Active && s.giftDay != Sim.Today();

        public static string OpenGift(State s)
        {
            if (!GiftReady(s)) return null;
            s.giftDay = Sim.Today();
            s.giftsOpened++;
            var d = DateTime.Now;
            bool big = (d.Month == 12 && (d.Day == 24 || d.Day == 25 || d.Day == 31)) || (d.Month == 1 && d.Day == 1);
            double g = Math.Floor(Math.Max(1500 * Sim.CM(s), Sim.Income(s) * (big ? 1800 : 600)));
            Sim.AddGold(s, g);
            int fl = big ? 20 : 5;
            AddFlakes(s, fl);
            s.scrap += big ? 25 : 8;
            string extra = "";
            if (big)
            {
                var it = Gear.Make(s, Goals.TopPower(s), new System.Random(), 2, 4);
                Gear.Add(s, it);
                Warps.Give(s, 1);
                extra = ", " + Gear.Colored(it) + " and a 4-hour hourglass";
            }
            else if (s.giftsOpened % 4 == 0) { Warps.Give(s, 0); extra = " and a 1-hour hourglass"; }
            return "+" + Num.F(g) + " gold, +" + fl + " Snowflakes, +" + (big ? 25 : 8) + " scrap" + extra;
        }

        // ------------------------------------------------------------------ festival stall
        public static readonly string[] Ware = { "Yule Tree", "Frost Sculpture", "Frostforged Charm", "4-hour hourglass", "1-hour hourglass" };
        public static readonly string[] WareDesc =
        {
            "A great decorated tree in the common room. +5% income forever (shown in winter).",
            "An ice knight by the door that never melts in a hero's heart. +5% hero power forever (shown in winter).",
            "A Mythic trinket forged in the festival's frost. One per winter.",
            "Skip 4 hours of time.",
            "Skip 1 hour of time.",
        };
        public static readonly int[] Price = { 40, 80, 120, 15, 5 };

        public static bool Owned(State s, int i) => i <= 1 ? (s.festOwned & (1 << i)) != 0 : i == 2 && s.festCharmYear == Year();
        static int Year() { var d = DateTime.Now; return d.Month == 1 ? d.Year - 1 : d.Year; }

        public static string Buy(State s, int i)
        {
            if (Owned(s, i) || s.flakes < Price[i]) return null;
            s.flakes -= Price[i];
            switch (i)
            {
                case 0: case 1: s.festOwned |= 1 << i; return Ware[i] + " is yours!";
                case 2:
                    s.festCharmYear = Year();
                    var rr = new System.Random();
                    var it = Gear.Make(s, Goals.TopPower(s), rr, 3, 5);
                    it.slot = 2; it.cls = -1; it.set = -1;
                    it.power = Mathf.Max(2, Mathf.RoundToInt((float)(Goals.TopPower(s) * 0.07) * Gear.RarityMul[5] * 0.5f));
                    Gear.Roll(it, rr);
                    it.name = "Frostforged Charm";
                    Gear.Add(s, it);
                    return Gear.Colored(it) + " is yours!";
                case 3: Warps.Give(s, 1); return "A 4-hour hourglass!";
                default: Warps.Give(s, 0); return "A 1-hour hourglass!";
            }
        }

        public static double IncomeMul(State s) => (s.festOwned & 1) != 0 ? 1.05 : 1.0;
        public static float Power(State s) => (s.festOwned & 2) != 0 ? 0.05f : 0f;
    }
}
