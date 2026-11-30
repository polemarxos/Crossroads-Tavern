using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>A random tavern event with two choices. Each choice returns the text shown afterwards.</summary>
    public class GameEvent
    {
        public string title, text, a, b;
        public Func<string> doA, doB;
        public Func<bool> canA = () => true;
        public string result;     // set after choosing
    }

    public static class Events
    {
        static readonly System.Random r = new System.Random();

        static void SetBuff(State s, double mul, double seconds, string name)
        {
            s.buffMul = mul;
            s.buffUntil = Clock.Now + seconds;
            s.buffName = name;
        }

        static Hero HomeHero(State s, HeroClass? cls = null)
        {
            Hero best = null;
            foreach (var h in s.heroes) if (h.Home && (cls == null || h.cls == cls) && (best == null || h.level > best.level)) best = h;
            return best;
        }

        static void Busy(Hero h, double seconds, string what) { h.status = 3; h.busyUntil = Clock.Now + seconds; h.busyWhat = what; }

        public static GameEvent Pick(State s)
        {
            double gold = s.gold, inc = Math.Max(1, Sim.Income(s));
            var list = new List<GameEvent>();

            double guards = Math.Floor(gold * 0.15 + inc * 30);
            list.Add(new GameEvent
            {
                title = "Dragon Sighting!",
                text = "A dragon circles over the valley. Your patrons are hiding under the tables.",
                a = "Hire guards (" + Num.F(guards) + "g)", b = "Keep calm and pour ale",
                canA = () => s.gold >= guards,
                doA = () => { s.gold -= guards; SetBuff(s, 1.25, 600, "Guarded and cheerful"); return "The guards make everyone feel safe. +25% income for 10 min."; },
                doB = () =>
                {
                    if (r.NextDouble() < 0.5) { SetBuff(s, 0.5, 600, "Patrons fled"); return "The dragon roars overhead and half the patrons flee. -50% income for 10 min."; }
                    SetBuff(s, 1.5, 300, "Dragon toast"); return "The dragon flies off. The crowd toasts your courage! +50% income for 5 min.";
                },
            });

            if (s.kitchen > 0)
                list.Add(new GameEvent
                {
                    title = "Harvest Festival",
                    text = "The farmers are celebrating the harvest and the whole village is coming to town.",
                    a = "Throw a feast (10 meals)", b = "Not this year",
                    canA = () => s.meals >= 10,
                    doA = () => { s.meals -= 10; SetBuff(s, 2.0, 600, "Harvest feast"); return "What a party! Double income for 10 min."; },
                    doB = () => "The festival goes on down the road. Maybe next year.",
                });

            double tax = Math.Floor(gold * 0.1 + inc * 20);
            list.Add(new GameEvent
            {
                title = "The Tax Collector",
                text = "The baron's tax collector slams a ledger on the bar and demands " + Num.F(tax) + " gold.",
                a = "Pay the tax", b = "Send a hero to argue",
                doA = () => { s.gold = Math.Max(0, s.gold - tax); return "He counts every coin twice and leaves."; },
                doB = () =>
                {
                    var h = HomeHero(s);
                    if (h == null) { s.gold = Math.Max(0, s.gold - tax * 1.5); return "Nobody was home to argue. The fine went up by half."; }
                    Busy(h, 600, "arguing with the baron");
                    if (r.NextDouble() < 0.6) return h.first + " talks the collector into a stupor. No tax today! (" + h.first + " is busy for 10 min.)";
                    s.gold = Math.Max(0, s.gold - tax * (1 + Staff.LossMul(s)));
                    return h.first + " lost the argument. You pay extra.";
                },
            });

            var warrior = HomeHero(s, HeroClass.Warrior);
            double brawlLoss = Math.Floor(gold * 0.05 * Staff.LossMul(s));
            list.Add(new GameEvent
            {
                title = "Tavern Brawl!",
                text = "Two drunk caravan guards started a fight and chairs are flying.",
                a = warrior != null ? "Send " + warrior.first + " to stop it" : "Send a Warrior (none home)", b = "Let it play out",
                canA = () => warrior != null && warrior.Home,
                doA = () =>
                {
                    Busy(warrior, 300, "tidying up after the brawl");
                    int scrap = 2 + r.Next(4);
                    s.scrap += scrap;
                    double fine = Math.Floor(inc * 60);
                    Sim.AddGold(s, fine);
                    return warrior.first + " knocks their heads together. The guards pay " + Num.F(fine) + " gold for the damage, and you keep " + scrap + " scrap from the broken chairs.";
                },
                doB = () => { s.gold -= brawlLoss; return "Broken chairs, broken mugs. Repairs cost " + Num.F(brawlLoss) + " gold."; },
            });

            double box = Math.Floor(inc * 150 + 100 * Sim.CM(s));
            list.Add(new GameEvent
            {
                title = "A Mysterious Stranger",
                text = "A hooded stranger offers you a sealed box. \"What's inside? Something worth far more than " + Num.F(box) + " gold.\"",
                a = "Buy the box (" + Num.F(box) + "g)", b = "Politely decline",
                canA = () => s.gold >= box && Gear.StashCount(s) < Gear.Cap(s),
                doA = () =>
                {
                    s.gold -= box;
                    int top = 0;
                    for (int i = 0; i < 10; i++) if (Sim.Unlocked(s, i)) top = i;
                    var it = Gear.Make(s, Sim.Reg(s).quests[top].power, r, 2);
                    Gear.Add(s, it);
                    return "Inside: " + Gear.Colored(it) + "!";
                },
                doB = () => "The stranger shrugs and vanishes into the night.",
            });

            double encore = Math.Floor(inc * 40);
            list.Add(new GameEvent
            {
                title = "A Wandering Minstrel",
                text = "A minstrel with a battered lute asks to play for your guests.",
                a = "Pay for a long show (" + Num.F(encore) + "g)", b = "Let them play for tips",
                canA = () => s.gold >= encore,
                doA = () => { s.gold -= encore; SetBuff(s, 1.6, 900, "Minstrel's show"); return "The whole room sings along. +60% income for 15 min."; },
                doB = () => { SetBuff(s, 1.2, 600, "Minstrel"); return "A few merry songs. +20% income for 10 min."; },
            });

            if (s.heroes.Count >= 2)
                list.Add(new GameEvent
                {
                    title = "Arm-Wrestling Contest",
                    text = "A visiting champion challenges your heroes. The crowd is placing bets.",
                    a = "Bet on your strongest", b = "Sit this one out",
                    canA = () => HomeHero(s) != null,
                    doA = () =>
                    {
                        var h = HomeHero(s);
                        double bet = Math.Floor(inc * 100);
                        if (r.NextDouble() < Math.Min(0.8, 0.35 + h.level * 0.02)) { Sim.AddGold(s, bet); return h.first + " wins! You collect " + Num.F(bet) + " gold."; }
                        double lost = bet * 0.5 * Staff.LossMul(s); s.gold = Math.Max(0, s.gold - lost); return h.first + " loses by a hair. You lose " + Num.F(lost) + " gold.";
                    },
                    doB = () => "The champion leaves, undefeated and smug.",
                });

            return list[r.Next(list.Count)];
        }
    }
}
