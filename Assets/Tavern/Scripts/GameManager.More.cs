using UnityEngine;

namespace Tavern
{
    /// <summary>The More screen: tavern rank + achievements, legends + selling, online, settings.</summary>
    public partial class GameManager
    {
        int moreTab;

        void MoreScreen()
        {
            int claim = Achievements.Claimable(S);
            float y = BeginPanel("More", Rank.Title(S.rank) + "  ·  tavern rank " + S.rank, "more");
            bool daily = Goals.LoginPending(S) || (Goals.DailyDone(S, 0) && !Goals.Claimed(S, 0)) || (Goals.DailyDone(S, 1) && !Goals.Claimed(S, 1)) || (Goals.DailyDone(S, 2) && !Goals.Claimed(S, 2));
            bool page = false; for (int r = 0; r < Regions.All.Length; r++) if (Bestiary.PageDone(S, r) && !Bestiary.PageClaimed(S, r)) page = true;
            string[] tabs = { claim > 0 ? "Rank★" : "Rank", daily ? "Daily★" : "Daily", Sim.CanSell(S) ? "Legends★" : "Legends", page ? "Beasts★" : "Beasts", "Online", "Settings" };
            float tw = (LW - 58) / 6;
            for (int t = 0; t < 6; t++) if (Btn(L(4 + t * (tw + 10), y, tw, 58), tabs[t], moreTab == t ? sTabOn : sTabOff)) { moreTab = t; scroll = 0; }
            y += 74;
            switch (moreTab)
            {
                case 0: y = ProgressTab(y); break;
                case 1: y = DailyTab(y); break;
                case 2: y = LegendsTab(y); break;
                case 3: y = BestiaryTab(y); break;
                case 4: y = OnlineTab(y); break;
                default: y = SettingsTab(y); break;
            }
            EndPanel(y);
        }

        float ProgressTab(float y)
        {
            bool maxed = S.rank >= Rank.Max;
            Card("rank", y, "trophy", Rank.Title(S.rank) + "  ·  rank " + S.rank + " / " + Rank.Max, new[]
            {
                maxed ? "<color=#FFD36B><b>The highest rank there is!</b></color>  ·  +" + Mathf.RoundToInt((float)Rank.GoldBonus(S) * 100) + "% gold" : Num.F(S.rankXp) + " / " + Num.F(Rank.Need(S.rank)) + " XP  ·  +" + Mathf.RoundToInt((float)Rank.GoldBonus(S) * 100) + "% gold",
                BAR,
                "Everything you do earns rank XP: quests, floors, requests, upgrades, achievements. Every rank gives +2% gold, every 5th rank from 25 opens a chest, and your rank stays when you sell.",
            }, 10, out float h);
            Bar(L(84, Slot("rank", 0), LW - 120, 18), maxed ? 1f : (float)(S.rankXp / Rank.Need(S.rank)), cGold);
            y += h + 10;
            foreach (var p in Rank.Perks)
            {
                bool got = S.rank >= p.rank;
                string chest = p.rank >= 25 && p.rank % 5 == 0 ? " + chest" : "";
                y += Txt(24, y, LW - 48, (got ? "<color=#9BE07A>✓ " : "<color=#8A7E74>") + "Rank " + p.rank + ": " + p.perk + chest + "</color>", sSmall) + 4;
            }
            y += 10;

            y = Section(y, "Achievements", CountTiers() + " / " + Achievements.All.Length * 3);
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                var a = Achievements.All[i];
                int got = S.ach[i], earned = Achievements.Earned(S, i);
                bool can = earned > got;
                string tier = got > 0 ? "<color=#" + Achievements.TierHex[got - 1] + ">" + Achievements.TierName[got - 1] + "</color>  " : "";
                Card("ach" + i, y, got >= 3 ? "trophy" : "star", a.name, new[]
                {
                    got >= 3 ? "<color=#FFD36B>All three tiers complete!</color>" : Achievements.Desc(a, got),
                    got < 3 ? BAR : null,
                }, 200, out float ch, can ? sCardHi : sCard, got == 0 ? new Color(1, 1, 1, 0.35f) : got == 1 ? Pal.H("D9935A") : got == 2 ? Pal.H("D8DDE3") : (Color?)null);
                if (got < 3) Bar(L(84, Slot("ach" + i, 0), LW - 320, 14), (float)(a.stat(S) / a.tiers[got]), Pal.H(Achievements.TierHex[got]));
                if (can)
                {
                    if (Btn(RightBtn(y, ch, 190, 76), "Claim\n<size=" + F(15) + ">" + Num.F(Achievements.GoldReward(S, got)) + "g · " + Achievements.ScrapReward(got) + " scrap</size>", sBtnG))
                    { Achievements.Claim(S, i); Sfx.I.Play("level", 0.6f); Sfx.I.Play("coins", 0.5f); S.Save(); }
                }
                else if (got < 3) Txt(LW - 210, y + ch / 2 - 14, 190, tier + Num.F(a.stat(S)) + " / " + Num.F(a.tiers[got]), TextStyle(fBody, 19, TextAnchor.UpperCenter, cMuted));
                else Txt(LW - 210, y + ch / 2 - 14, 190, "<color=#FFD36B><b>Gold</b></color>", TextStyle(fBody, 21, TextAnchor.UpperCenter));
                y += ch + 8;
            }
            return y;
        }

        int CountTiers() { int n = 0; foreach (int t in S.ach) n += t; return n; }

        float LegendsTab(float y)
        {
            var reg = Sim.Reg(S);
            var lines = PrestigeLines(false);
            lines.Insert(0, Sim.CanSell(S)
                ? "<color=#9BE07A><b>Ready!</b></color> Sell everything and start again, stronger."
                : "<color=#FF9A6B>Locked: defeat <b>" + reg.quests[9].name + "</b> (quest 10) to make your tavern famous enough to sell.</color> If you sold now you would get:");
            if (Sim.CanSell(S)) lines.Add(Gap(72));
            Card("sell", y, "trophy", "Sell the Tavern  ·  Reputation " + S.rep, lines.ToArray(), 10, out float h);
            if (Sim.CanSell(S) && Btn(L(84, Slot("sell", 0), LW - 120, 70), "Sell the tavern")) confirmSell = true;
            y += h + 12;

            y = Section(y, "Legends", "+" + Mathf.RoundToInt((float)Legends.Gold(S) * 100) + "% gold · +" + (Legends.Success(S) * 100).ToString("0.#") + "% success");
            if (S.bard <= 0) y += Txt(20, y, LW - 40, "Build the Bard Stage (Tavern) and the bard will sing of your victories.", sSmall) + 10;
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                bool has = S.legends.Contains(q.id);
                if (!Sim.Unlocked(S, i) && !has) continue;
                string bonus = q.boss ? "+10% gold, +2% success" : "+3% gold, +0.5% success";
                string txt = has ? "<color=#FFD36B>♪ <b>The Ballad of " + q.name + "</b></color>  <color=#C9B79A>" + bonus + "</color>" : "<color=#8A7E74>" + q.name + ": " + Mathf.Min(S.wins[i], Legends.Need(q)) + "/" + Legends.Need(q) + " wins</color>";
                y += Txt(24, y, LW - 48, txt, sSmall) + 6;
            }
            int other = 0;
            foreach (var id in S.legends) { bool here = false; foreach (var q in reg.quests) if (q.id == id) here = true; if (!here) other++; }
            if (other > 0) y += Txt(24, y, LW - 48, "<color=#FFD36B>+ " + other + " legends from earlier taverns</color>", sSmall) + 6;
            y += 12;

            y = Section(y, "Tavern records");
            Card("records", y, "quest", null, new[]
            {
                "Gold earned here: <b>" + Num.F(S.runGold) + "</b>  ·  ever: <b>" + Num.F(S.totalGold) + "</b>",
                "Quests won: <b>" + S.st.questsWon + "</b>  ·  lost: " + S.st.questsLost + "  ·  bosses: " + S.legendWins,
                "Items found: " + S.st.itemsFound + "  ·  epic: " + S.st.epics + "  ·  legendary: " + S.st.legendaries,
                "Taverns sold: " + S.sells + "  ·  heroes fallen: " + S.fallen.Count + "  ·  deepest floor: " + S.deepest,
                "Pets found: " + S.st.petsFound + "  ·  requests: " + S.st.requests + "  ·  events: " + S.events,
            }, 10, out float rh);
            return y + rh + 12;
        }

        float SettingsTab(float y)
        {
            float bw = (LW - 18) / 2;
            if (Btn(L(4, y, bw, 76), S.sound ? "Sound: on" : "Sound: off", S.sound ? sBtnG : sBtnOff)) { S.sound = !S.sound; Sfx.I.Apply(S.sound); S.Save(); }
            if (Btn(L(14 + bw, y, bw, 76), S.vibrate ? "Vibration: on" : "Vibration: off", S.vibrate ? sBtnG : sBtnOff)) { S.vibrate = !S.vibrate; S.Save(); }
            y += 92;
            y = NameSection(y);
            y = NotifySection(y);

            y = Section(y, "Sky preview", "see other times of day · gameplay keeps your real clock");
            string[] pn = { "Auto", "Dawn", "Day", "Evening", "Night" };
            float[] ph = { -1f, 6.2f, 13f, 19.3f, 23f };
            float pw = (LW - 48) / 5;
            for (int i = 0; i < 5; i++)
                if (Btn(L(4 + i * (pw + 10), y, pw, 60), pn[i], Mathf.Approximately(DayTime.Preview, ph[i]) ? sTabOn : sTabOff)) DayTime.Preview = ph[i];
            y += 76;

            y = Section(y, "How to run a tavern");
            string[] help =
            {
                "Gold flows in all the time. While the game is closed you earn part of it (60% for 8 hours; the Counting House raises both).",
                "Quests are the best source of gold and the only source of gear. Bounties change every day, and festivals bring a special daily quest.",
                "Adventurers wait at the door: hire the ones you like into free rooms. Better rooms bring stronger ones, and heroes resting at home slowly gain XP.",
                "Guest requests: guests in the common room ask for meals, an escort, a trophy, or offer an heirloom. Serve them in Tavern for rewards.",
                "Equip weapons, armour and trinkets on heroes. Wear 2 or 3 pieces of a set for a bonus. Sell or salvage the rest, and upgrade the best at the blacksmith.",
                "Heroes learn a skill at levels 5, 10, 15, 20 and 25, may bring home a pet, and grow bonds (or rivalries) with the heroes they quest with.",
                "A failed quest wounds the party. If it was too hard for them, heroes can die.",
                "Slay the region boss (quest 10), then sell the tavern (More › Legends): you get Reputation (+10% gold forever per point), move to a richer region with a higher level cap, and keep your best hero, Legends, rank, decorations and your helpers.",
            };
            foreach (var l in help) y += Txt(24, y, LW - 48, "•  " + l, sBody) + 10;
            y += 10;
            y += Txt(20, y, LW - 40, GameInfo.Name + "  ·  v" + Application.version, TextStyle(fBody, 17, TextAnchor.UpperCenter, new Color(1, 1, 1, 0.4f))) + 10;
            y += Txt(20, y, LW - 40, "Fonts: Cardo and Alegreya Sans (SIL Open Font License).", TextStyle(fBody, 15, TextAnchor.UpperCenter, new Color(1, 1, 1, 0.3f))) + 10;
            return y;
        }
    }
}
