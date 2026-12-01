using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>Recruits, guest requests, the merchant, daily bounties, dungeon expeditions and gear actions.</summary>
    public static partial class Sim
    {
        public const double CandidateGap = 90, RequestMin = 180, RequestMax = 360, RequestLife = 1500;
        static readonly System.Random rnd = new System.Random();
        static double R01() => rnd.NextDouble();

        static void TickExtras(State s, double now)
        {
            // adventurers waiting at the door
            if (s.candidates.Count < 3 + Rank.ExtraCandidates(s) && now >= s.nextCandidate)
            {
                int tier = R01() < 0.6 ? BestTier(s) : rnd.Next(BestTier(s) + 1);
                s.candidates.Add(NewHero(s, tier, new System.Random(rnd.Next())));
                s.nextCandidate = now + CandidateGap;
                if (s.candidates.Count == 1 && FreeRoom(s) >= 0) News.Add("An adventurer is waiting at the door (HEROES).");
            }
            // guest requests
            s.requests.RemoveAll(r => now > r.expires);
            if (s.requests.Count < 3 && now >= s.nextRequest && s.heroes.Count > 0)
            {
                var r = MakeRequest(s);
                if (r != null) { s.requests.Add(r); News.Add(r.who + " has a request (TAVERN)."); }
                s.nextRequest = now + RequestMin + R01() * (RequestMax - RequestMin);
            }
            // the travelling merchant
            if (s.merchantNext <= 0) s.merchantNext = now + 600;
            if (now >= s.merchantNext && now > s.merchantUntil)
            {
                s.shop.Clear();
                double qp = TopPower(s);
                for (int i = 0; i < 4; i++) s.shop.Add(Gear.Make(s, qp * 1.1, rnd, 1, Math.Max(1, Gear.RollRarity(rnd, 1))));
                s.merchantUntil = now + 600;
                s.merchantNext = now + 1800 + R01() * 900;
                News.Add("The travelling merchant has arrived! (GEAR)");
            }
            // daily bounties
            int today = Today();
            if (s.bountyDay != today)
            {
                s.bountyDay = today;
                s.bountyDone = 0;
                int top = 0;
                for (int i = 0; i < 10; i++) if (Unlocked(s, i)) top = i;
                var used = new List<int>();
                for (int i = 0; i < 3; i++)
                {
                    s.bountyQuest[i] = Mathf.Clamp(top - rnd.Next(4), 0, 9);
                    int m; do m = rnd.Next(4); while (used.Contains(m)); used.Add(m);
                    s.bountyMod[i] = m;
                }
            }
        }

        public static int Today() => int.Parse(DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture));

        static double TopPower(State s)
        {
            int top = 0;
            for (int i = 0; i < 10; i++) if (Unlocked(s, i)) top = i;
            return Reg(s).quests[top].power;
        }

        // ---------------- recruits ----------------
        public static bool Hire(State s, int idx)
        {
            if (idx < 0 || idx >= s.candidates.Count) return false;
            int room = FreeRoom(s);
            if (room < 0) return false;
            var h = s.candidates[idx];
            s.candidates.RemoveAt(idx);
            h.room = room;
            h.status = 0;
            s.heroes.Add(h);
            s.st.hires++;
            if (s.candidates.Count < 3 && s.nextCandidate < Clock.Now + 20) s.nextCandidate = Clock.Now + CandidateGap;
            return true;
        }

        public static double RerollCost(State s) => Math.Floor(50 * CM(s) + Income(s) * 20);

        public static bool Reroll(State s)
        {
            if (!Pay(s, RerollCost(s))) return false;
            s.candidates.Clear();
            for (int i = 0; i < 3; i++)
            {
                int tier = R01() < 0.6 ? BestTier(s) : rnd.Next(BestTier(s) + 1);
                s.candidates.Add(NewHero(s, tier, new System.Random(rnd.Next())));
            }
            return true;
        }

        // ---------------- guest requests ----------------
        static readonly string[] Guests = { "A hungry pilgrim", "Lady Rosamund", "A tired merchant", "Old farmer Jeb", "A travelling monk", "Sir Percival", "A nervous scholar", "The miller's widow", "A dwarven trader", "A bard from the south" };

        static Request MakeRequest(State s)
        {
            double inc = Math.Max(1, Income(s));
            var r = new Request { who = Guests[rnd.Next(Guests.Length)], expires = Clock.Now + RequestLife };
            int kind = rnd.Next(5);
            if ((kind == 0 || kind == 3) && s.kitchen <= 0) kind = 4;
            if (kind == 3 && MealTier(s) < 2) kind = 0;
            r.kind = kind;
            switch (kind)
            {
                case 0:
                    r.need = 3 + rnd.Next(6);
                    r.gold = Math.Floor(inc * 35 * r.need + 40 * CM(s));
                    r.text = "wants " + r.need + " hot meals for the road.";
                    break;
                case 1:
                {
                    int maxLvl = 1;
                    foreach (var h in s.heroes) maxLvl = Math.Max(maxLvl, h.level);
                    r.cls = rnd.Next(ClassInfo.Count);
                    r.level = Math.Max(1, (int)(maxLvl * (0.5 + R01() * 0.4)));
                    r.need = 600 + rnd.Next(4) * 300;
                    r.gold = Math.Floor(inc * r.need * 0.5 + 100 * CM(s));
                    r.scrap = 2 + rnd.Next(6);
                    r.text = "needs a " + ClassInfo.Name((HeroClass)r.cls) + " of level " + r.level + "+ as an escort for " + (r.need / 60) + " min.";
                    break;
                }
                case 2:
                {
                    int top = 0;
                    for (int i = 0; i < 10; i++) if (Unlocked(s, i)) top = i;
                    r.quest = Mathf.Clamp(top - rnd.Next(3), 0, 9);
                    r.winsAt = s.wins[r.quest];
                    r.item = 3 + (R01() < 0.3 ? 1 : 0);   // rare or epic
                    r.gold = Math.Floor(inc * 150);
                    r.text = "wants proof that someone beat \"" + Reg(s).quests[r.quest].name + "\". Win it once more.";
                    break;
                }
                case 3:
                    r.need = 5;
                    r.gold = Math.Floor(inc * 400 + 200 * CM(s));
                    r.scrap = 3 + rnd.Next(4);
                    r.text = "wants a fine dinner: 5 meals, Roast Boar or better.";
                    break;
                default:
                    r.cost = Math.Floor(inc * 90 + 60 * CM(s));
                    r.item = 2 + (R01() < 0.35 ? 1 : 0) + (R01() < 0.1 ? 1 : 0);
                    r.text = "can't pay the tab, but offers a family heirloom for " + Num.F(r.cost) + " gold.";
                    break;
            }
            return r;
        }

        public static bool CanFulfil(State s, Request r)
        {
            switch (r.kind)
            {
                case 0: return s.meals >= r.need;
                case 1: return EscortHero(s, r) != null;
                case 2: return s.wins[r.quest] > r.winsAt;
                case 3: return MealTier(s) >= 2 && s.meals >= r.need;
                default: return s.gold >= r.cost;
            }
        }

        public static Hero EscortHero(State s, Request r)
        {
            Hero best = null;
            foreach (var h in s.heroes)
                if (h.Home && (int)h.cls == r.cls && h.level >= r.level && (best == null || h.level < best.level)) best = h;
            return best;
        }

        /// <summary>Completes a request. Returns the reward text or null.</summary>
        public static string Fulfil(State s, Request r)
        {
            if (!CanFulfil(s, r)) return null;
            var parts = new List<string>();
            switch (r.kind)
            {
                case 0: case 3: s.meals -= r.need; break;
                case 1:
                {
                    var h = EscortHero(s, r);
                    h.status = 3; h.busyUntil = Clock.Now + r.need; h.busyWhat = "escorting " + r.who.ToLower();
                    parts.Add(h.first + " leaves as the escort");
                    break;
                }
                case 4: s.gold -= r.cost; break;
            }
            if (r.gold > 0) { AddGold(s, r.gold); parts.Add("+" + Num.F(r.gold) + " gold"); }
            if (r.scrap > 0) { s.scrap += r.scrap; parts.Add("+" + r.scrap + " scrap"); }
            if (r.item > 0)
            {
                var it = Gear.Make(s, TopPower(s), rnd, 0, Math.Min(4, r.item - 1));
                Gear.Add(s, it);
                parts.Add(Gear.Colored(it));
            }
            s.requests.Remove(r);
            s.st.requests++;
            Rank.Add(s, 30);
            return string.Join(", ", parts);
        }

        // ---------------- merchant ----------------
        public static bool MerchantHere(State s) => Clock.Now < s.merchantUntil && s.shop.Count > 0;
        public static double ShopPrice(State s, Item it) => Math.Floor(Gear.Value(s, it) * 4 * DayTime.MerchantMul);

        public static bool BuyShop(State s, Item it)
        {
            if (!MerchantHere(s) || Gear.StashCount(s) >= Gear.Cap(s) || !Pay(s, ShopPrice(s, it))) return false;
            s.shop.Remove(it);
            s.items.Add(it);
            s.st.merchantBuys++;
            return true;
        }

        // ---------------- gear actions ----------------
        public static void SellItem(State s, Item it) { AddGold(s, Gear.Value(s, it)); s.items.Remove(it); s.st.itemsSold++; }
        public static void Salvage(State s, Item it) { s.scrap += Gear.Scrap(it); s.items.Remove(it); s.st.salvaged++; }

        public static bool Upgrade(State s, Item it)
        {
            if (s.smith <= 0 || it.up >= Gear.MaxUp(s) || s.scrap < Gear.UpScrap(it) || s.gold < Gear.UpGold(s, it)) return false;
            s.scrap -= Gear.UpScrap(it);
            s.gold -= Gear.UpGold(s, it);
            it.up++;
            s.st.smithUps++;
            Rank.Add(s, 8);
            return true;
        }

        public static bool Reforge(State s, Item it)
        {
            if (s.smith < 2 || s.scrap < Gear.ReforgeScrap(it) || s.gold < Gear.ReforgeGold(s, it)) return false;
            s.scrap -= Gear.ReforgeScrap(it);
            s.gold -= Gear.ReforgeGold(s, it);
            Gear.Roll(it, rnd);
            return true;
        }

        // ---------------- daily bounties ----------------
        public static readonly string[] BountyMods = { "Elite", "Swift", "Golden", "Relic Hunt" };
        public static readonly string[] BountyDesc = { "Stronger foes, triple gold, better loot", "Takes 60% less time", "Four times the gold", "Guaranteed Epic or better" };

        public static QuestDef BountyDef(State s, int i)
        {
            var b = Reg(s).quests[Mathf.Clamp(s.bountyQuest[i], 0, 9)].Clone();
            b.boss = false;
            b.tag = BountyMods[s.bountyMod[i]];
            b.name = b.tag + ": " + b.name;
            switch (s.bountyMod[i])
            {
                case 0: b.power *= 1.6; b.gold *= 3; b.rarityBoost = 2; b.xp = (int)(b.xp * 1.5f); break;
                case 1: b.seconds = Math.Max(120, (int)(b.seconds * 0.4f)); b.gold *= 1.5; break;
                case 2: b.power *= 1.3; b.gold *= 4; break;
                default: b.power *= 1.8; b.forceRarity = 3; b.xp = (int)(b.xp * 1.5f); break;
            }
            return b;
        }

        // ---------------- dungeon ----------------
        public static bool DungeonOpen(State s) => s.wins[4] > 0;

        public static QuestDef FloorDef(State s, int floor)
        {
            var reg = Reg(s);
            var b = reg.quests[2];
            int f = Math.Max(1, floor);
            return new QuestDef
            {
                id = "dungeon", name = reg.dungeon + " · Floor " + f, blurb = "Deeper means richer, and deadlier.",
                seconds = Math.Min(3600, 600 + 300 * (f - 1)),
                power = b.power * Math.Pow(1.4, f - 1),
                gold = b.gold * 1.2 * Math.Pow(1.35, f - 1),
                xp = (int)(b.xp * Math.Pow(1.3, f - 1)),
                favored = (HeroClass)((f - 1) % ClassInfo.Count),
                rarityBoost = (f - 1) / 3,
                tag = "Floor " + f,
                win = "{0} found the stairs down to the next floor.",
                lose = "Something on floor " + f + " was waiting for them.",
            };
        }

        /// <summary>A floor finished. Success keeps the party in the dungeon awaiting your choice; failure ends the run.</summary>
        public static QuestResult ResolveFloor(State s, ActiveQuest a, out bool cleared)
        {
            var q = FloorDef(s, a.floor);
            var r = new System.Random(a.seed + a.floor * 7919);
            var party = PartyOf(s, a);
            var res = new QuestResult { quest = q, party = party };
            cleared = false;
            if (party.Count == 0) { s.active.Remove(a); return res; }
            var m = Skills.For(s, party);
            res.success = r.NextDouble() < Chance(s, q, party, a.meal, m);
            res.xp = Mathf.RoundToInt(q.xp * (res.success ? 1f : 0.4f));
            GiveXp(s, party, res.xp, m, res);
            a.xpSoFar += res.xp;
            if (res.success)
            {
                cleared = true;
                double g = Math.Floor(QuestGold(s, q, m));
                a.pileGold += g;
                res.gold = g;
                if (r.NextDouble() < 0.7 + m.loot) Drop(s, q, party, r, m.rarity + q.rarityBoost, res, a.pile);
                if (a.floor % 5 == 0) Drop(s, q, party, r, m.rarity + q.rarityBoost + 1, res, a.pile, 2);
                if (a.floor % 10 == 0) Drop(s, q, party, r, m.rarity + q.rarityBoost + 2, res, a.pile, r.NextDouble() < 0.3 ? 5 : 4);
                if (a.floor > s.deepest) s.deepest = a.floor;
                s.st.floors++;
                Rank.Add(s, 15 + a.floor * 3);
                res.story = string.Format(q.win, party[r.Next(party.Count)].first);
                a.waiting = true;
                return res;
            }
            // failed: half the gold and half the items are lost
            s.active.Remove(a);
            res.title = "RETREAT!";
            res.story = string.Format(q.lose, party[r.Next(party.Count)].first);
            double keep = Math.Floor(a.pileGold * 0.5);
            AddGold(s, keep);
            res.gold = keep;
            int kept = 0;
            for (int i = 0; i < a.pile.Count; i++)
                if (i % 2 == 0) { if (Gear.Add(s, a.pile[i])) kept++; res.items.Add(a.pile[i]); }
            res.lines.Insert(0, "Escaped with half the gold and " + kept + " of " + a.pile.Count + " items");
            Failure(s, q, party, a.meal, m, r, res);
            return res;
        }

        public static void Deeper(State s, ActiveQuest a)
        {
            var party = PartyOf(s, a);
            a.floor++;
            var q = FloorDef(s, a.floor);
            a.start = Clock.Now;
            a.end = a.start + Seconds(q, Skills.For(s, party));
            a.waiting = false;
            a.seed = UnityEngine.Random.Range(1, int.MaxValue);
        }

        public static QuestResult GoHome(State s, ActiveQuest a)
        {
            var party = PartyOf(s, a);
            var res = new QuestResult { quest = FloorDef(s, a.floor), party = party, success = true, title = "HOME SAFE!" };
            s.active.Remove(a);
            AddGold(s, a.pileGold);
            res.gold = a.pileGold;
            res.xp = a.xpSoFar;
            foreach (var it in a.pile) { if (!Gear.Add(s, it)) res.lines.Add("Stash full: " + it.name + " was salvaged"); res.items.Add(it); }
            foreach (var h in party) h.status = 0;
            res.story = "The party climbs out of " + Reg(s).dungeon + " after " + a.floor + (a.floor == 1 ? " floor" : " floors") + ", blinking in the daylight.";
            return res;
        }
    }
}
