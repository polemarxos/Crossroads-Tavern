using UnityEngine;

namespace Tavern
{
    /// <summary>The MORE screen: tavern rank + achievements, legends + selling, online, settings.</summary>
    public partial class GameManager
    {
        int moreTab;

        void MoreScreen()
        {
            int claim = Achievements.Claimable(S);
            float y = BeginPanel("More", Rank.Title(S.rank) + "  ·  tavern rank " + S.rank);
            string[] tabs = { claim > 0 ? "PROGRESS ●" : "PROGRESS", Sim.CanSell(S) ? "LEGENDS ●" : "LEGENDS", "ONLINE", "SETTINGS" };
            float tw = (LW - 42) / 4;
            for (int t = 0; t < 4; t++) if (Btn(L(6 + t * (tw + 10), y, tw, 58), "<size=" + F(18) + ">" + tabs[t] + "</size>", moreTab == t ? sBtnSel : sBtnOff)) { moreTab = t; scroll = 0; }
            y += 70;
            switch (moreTab)
            {
                case 0: y = ProgressTab(y); break;
                case 1: y = LegendsTab(y); break;
                case 2: y = OnlineTab(y); break;
                default: y = SettingsTab(y); break;
            }
            EndPanel(y);
        }

        float ProgressTab(float y)
        {
            // tavern rank
            Card(y, 170);
            Label(L(26, y + 8, LW - 52, 40), "<b>" + Rank.Title(S.rank) + "</b>  ·  rank " + S.rank, sL, Pal.H("FFD36B"));
            Bar(L(26, y + 52, LW - 52, 18), (float)(S.rankXp / Rank.Need(S.rank)), Pal.H("FFD36B"));
            Label(L(26, y + 74, LW - 52, 32), Num.F(S.rankXp) + " / " + Num.F(Rank.Need(S.rank)) + " XP   ·   +" + Mathf.RoundToInt((float)Rank.GoldBonus(S) * 100) + "% gold", sLS);
            Label(L(26, y + 108, LW - 52, 56), "<color=#bbbbbb>Everything you do earns rank XP: quests, floors, requests, upgrades, achievements. Rank stays when you sell.</color>", sLT);
            y += 180;
            foreach (var p in Rank.Perks)
            {
                bool got = S.rank >= p.rank;
                Label(L(26, y, LW - 52, 32), (got ? "<color=#8CE07A>✓ " : "<color=#999999>") + "Rank " + p.rank + ": " + p.perk + "</color>", sLS);
                y += 34;
            }
            y += 10;

            y = Section(y, "Achievements  <size=" + F(19) + "><color=#bbbbbb>" + CountTiers() + " / " + Achievements.All.Length * 3 + "</color></size>");
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                var a = Achievements.All[i];
                int got = S.ach[i], earned = Achievements.Earned(S, i);
                bool can = earned > got;
                int show = Mathf.Min(got, 2);
                Card(y, 120);
                // tier medals
                for (int t = 0; t < 3; t++)
                {
                    GUI.color = t < got ? Pal.H(Achievements.TierHex[t]) : new Color(1, 1, 1, 0.15f);
                    GUI.DrawTexture(L(20 + t * 30, y + 14, 24, 24), tRound);
                }
                GUI.color = Color.white;
                Label(L(118, y + 6, LW - 340, 36), "<b>" + a.name + "</b>", sLS);
                Label(L(26, y + 44, LW - 250, 34), got >= 3 ? "<color=#FFD36B>Complete!</color>" : Achievements.Desc(a, got), sLS, new Color(1, 1, 1, 0.85f));
                if (got < 3)
                {
                    double v = a.stat(S), goal = a.tiers[got];
                    Bar(L(26, y + 84, LW - 260, 14), (float)(v / goal), Pal.H(Achievements.TierHex[Mathf.Min(got, 2)]));
                }
                if (can)
                {
                    if (Btn(L(LW - 214, y + 22, 190, 76), "CLAIM\n<size=" + F(16) + ">" + Num.F(Achievements.GoldReward(S, got)) + "g · " + Achievements.ScrapReward(got) + " scrap</size>", sBtnSel))
                    { Achievements.Claim(S, i); Sfx.I.Play("level", 0.6f); Sfx.I.Play("coins", 0.5f); S.Save(); }
                }
                else if (got < 3) Label(L(LW - 214, y + 22, 190, 76), "<color=#bbbbbb>" + Num.F(a.stat(S)) + " / " + Num.F(a.tiers[got]) + "</color>", sSmall);
                y += 128;
            }
            return y;
        }

        int CountTiers() { int n = 0; foreach (int t in S.ach) n += t; return n; }

        float LegendsTab(float y)
        {
            var reg = Sim.Reg(S);
            Card(y, 300);
            Label(L(26, y + 10, LW - 52, 44), "<b>Sell the Tavern</b>", sL, Pal.H("FFD36B"));
            var next = Regions.Get(Sim.NextRegion(S));
            string body = "Sell everything and open a new tavern" + (next != reg ? " at the <b>" + next.name + "</b> (" + next.sub.ToLower() + ")" : " here, with a bigger reputation") +
                ". You keep Reputation (+10% gold each), Legends, tavern rank, achievements, decorations, and your best hero with their gear.";
            Label(L(26, y + 54, LW - 52, 120), body, sLT);
            if (Sim.CanSell(S))
            {
                Label(L(26, y + 172, LW - 52, 40), "You'd gain <color=#FFD36B><b>+" + Sim.RepGain(S) + " Reputation</b></color> (from " + Num.F(S.runGold) + " gold earned)", sLS);
                if (Btn(L(26, y + 214, LW - 52, 72), "SELL THE TAVERN")) confirmSell = true;
            }
            else
            {
                Label(L(26, y + 172, LW - 52, 70), "<color=#FF9A6B>Defeat <b>" + reg.quests[9].name + "</b> to make your tavern famous enough to sell.</color>", sLT);
                Label(L(26, y + 240, LW - 52, 40), "Reputation now: <b>" + S.rep + "</b>", sLS);
            }
            y += 310;

            y = Section(y, "Legends  <size=" + F(19) + "><color=#bbbbbb>+" + Mathf.RoundToInt((float)Legends.Gold(S) * 100) + "% gold · +" + (Legends.Success(S) * 100).ToString("0.#") + "% success</color></size>");
            if (S.bard <= 0) { Label(L(26, y, LW - 52, 60), "<color=#bbbbbb>Build the Bard Stage (TAVERN) and the bard will sing of your victories.</color>", sLS); y += 64; }
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                bool has = S.legends.Contains(q.id);
                if (!Sim.Unlocked(S, i) && !has) continue;
                string bonus = q.boss ? "+10% gold, +2% success" : "+3% gold, +0.5% success";
                string txt = has ? "<color=#FFD36B>♪ The Ballad of " + q.name + "</color>  <color=#bbbbbb>" + bonus + "</color>" : "<color=#bbbbbb>" + q.name + ": " + Mathf.Min(S.wins[i], Legends.Need(q)) + "/" + Legends.Need(q) + " wins</color>";
                Label(L(26, y, LW - 52, 36), txt, sLS);
                y += 38;
            }
            int other = 0;
            foreach (var id in S.legends) { bool here = false; foreach (var q in reg.quests) if (q.id == id) here = true; if (!here) other++; }
            if (other > 0) { Label(L(26, y, LW - 52, 36), "<color=#FFD36B>+ " + other + " legends from earlier taverns</color>", sLS); y += 40; }
            y += 10;

            Card(y, 270);
            Label(L(26, y + 10, LW - 52, 40), "<b>Tavern records</b>", sL, Pal.H("FFE7A3"));
            int wins = 0; foreach (int w in S.wins) wins += w;
            string st = "Gold earned here: " + Num.F(S.runGold) + "   ·   ever: " + Num.F(S.totalGold) +
                        "\nQuests won: " + S.st.questsWon + "   ·   lost: " + S.st.questsLost + "   ·   bosses: " + S.legendWins +
                        "\nItems found: " + S.st.itemsFound + "   ·   epic: " + S.st.epics + "   ·   legendary: " + S.st.legendaries +
                        "\nTaverns sold: " + S.sells + "   ·   heroes fallen: " + S.fallen.Count + "   ·   deepest floor: " + S.deepest +
                        "\nPets found: " + S.st.petsFound + "   ·   requests: " + S.st.requests + "   ·   events: " + S.events;
            Label(L(26, y + 52, LW - 52, 210), st, sLT);
            y += 280;
            return y;
        }

        float SettingsTab(float y)
        {
            Card(y, 120);
            float bw = (LW - 64) / 2;
            if (Btn(L(26, y + 24, bw, 72), S.sound ? "SOUND: ON" : "SOUND: OFF", S.sound ? sBtnSel : sBtnOff)) { S.sound = !S.sound; Sfx.I.Apply(S.sound); S.Save(); }
            if (Btn(L(38 + bw, y + 24, bw, 72), S.vibrate ? "VIBRATION: ON" : "VIBRATION: OFF", S.vibrate ? sBtnSel : sBtnOff)) { S.vibrate = !S.vibrate; S.Save(); }
            y += 130;

            Card(y, 640);
            Label(L(26, y + 10, LW - 52, 40), "<b>How to run a tavern</b>", sL, Pal.H("FFE7A3"));
            string help =
                "• Gold flows in all the time. While the game is closed you earn 60% of it, for up to 8 hours.\n" +
                "• Quests are the best source of gold and the only source of gear. Bounties change every day, and seasonal festivals bring a special daily quest.\n" +
                "• Adventurers wait at the door: hire the ones you like into free rooms. Better rooms bring stronger ones, and heroes resting at home slowly gain XP.\n" +
                "• Equip weapons, armour and trinkets in HEROES. Wear 2 or 3 pieces of a set for a bonus. Sell or salvage the rest, and upgrade the best at the blacksmith.\n" +
                "• Heroes learn a skill at levels 5, 10, 15, 20 and 25, may bring home a pet, and grow bonds (or rivalries) with the heroes they quest with.\n" +
                "• Decorations give small permanent bonuses. Achievements and tavern rank give rewards and perks.\n" +
                "• A failed quest wounds the party. If it was too hard for them, heroes can die.\n" +
                "• Slay the region boss, then sell the tavern for Reputation and move on.";
            Label(L(26, y + 52, LW - 52, 580), help, sLT);
            y += 650;
            Label(L(20, y, LW - 40, 40), GameInfo.Name + "  ·  v" + Application.version, sTiny, new Color(1, 1, 1, 0.5f));
            return y + 50;
        }
    }
}
