using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>UI and per-frame work for 0.9.0: Quest Master, Steward, Counting House, Time Warp and notifications.</summary>
    public partial class GameManager
    {
        bool warpShown;

        void IdleUpdate(float dt)
        {
            idleT -= dt;
            if (idleT > 0) return;
            idleT = 1f;
            Fame.Track(S);
            // the Quest Master collects and re-sends repeating parties
            var restarted = new List<List<Hero>>();
            var done = QuestMaster.Cycle(S, Clock.Now, null, restarted);
            foreach (var r in done)
            {
                string loot = r.items.Count > 0 ? ", " + Gear.Colored(r.items[0]) + (r.items.Count > 1 ? " +" + (r.items.Count - 1) : "") : "";
                Toast((r.success ? "<color=#9BE07A>" : "<color=#FF8A70>") + r.quest.name + (r.success ? " won" : " failed") + "</color>: +" + Num.F(r.gold) + " gold" + loot);
                foreach (var l in r.legends) Toast("The bard composed " + l + "!");
                foreach (var d in r.dead) Toast("<color=#FF8A70>" + d + " fell.</color>");
            }
            if (done.Count > 0) { Sfx.I.Play("coins", 0.4f); S.Save(); }
            foreach (var p in restarted) view.SendParty(p);
            if (Wonders.DailyGlass(S)) Toast("The Wizard Tower made you a 1-hour hourglass!");
            if (Rank.WeeklyGlass(S)) Toast("Rank reward: a 4-hour hourglass for the new week!");
            foreach (var g in Auto.Serve(S, null)) Toast("Served " + g);
            if (Auto.Spar(S, null) > 0) Sfx.I.Play("hammer", 0.3f, 1.2f);
            // the steward spends spare gold, one purchase a second
            string bought = Steward.BuyOne(S);
            if (bought != null) { Toast("Steward bought: " + bought); Sfx.I.Play("hammer", 0.25f, 1.4f); }
        }

        // ------------------------------------------------------------------ quest board: quest master + time warp
        float IdleQuestSection(float y)
        {
            // time warp
            if (S.warp1 + S.warp4 > 0)
            {
                Card("warp", y, "clock", "Time Warp", new[]
                {
                    "Hourglasses skip time: a full hour of income, and every quest, caravan and wound moves forward.",
                    Gap(62),
                }, 10, out float h);
                float gy = Slot("warp", 0);
                float bw = (LW - 120 - 10) / 2;
                for (int k = 0; k < 2; k++)
                {
                    int n = Warps.Count(S, k);
                    if (Btn(L(84 + k * (bw + 10), gy, bw, 58), (k == 0 ? "1 hour" : "4 hours") + "  ×" + n, n > 0 ? (k == 0 ? sBtn : sBtnG) : sBtnOff) && n > 0)
                    {
                        awayRep = Warps.Use(S, k);
                        welcome = awayRep != null; warpShown = true;
                        Sfx.I.Play("bell", 0.6f, 1.3f); Sfx.I.Play("coins", 0.6f);
                        S.Save();
                    }
                }
                y += h + 10;
            }
            // quest master
            if (!S.questMaster)
            {
                y = UpgradeCard("qmaster", y, "quest", "Hire a Quest Master",
                    "Parties repeat their last quest on their own, even while the game is closed. Returns are collected for you and better loot is equipped. They stop if a quest gets too risky.",
                    "Idle quests", QuestMaster.Cost(S), false, () => QuestMaster.Hire(S), "The Quest Master takes over the board!");
            }
            else
            {
                int rep = S.active.FindAll(a => a.repeat).Count;
                Card("qmaster", y, "quest", "Quest Master", new[]
                {
                    rep > 0 ? "<b>" + rep + "</b> part" + (rep == 1 ? "y repeats" : "ies repeat") + " their quest. Tap a quest's party chip to stop it." : "Turn on <b>Repeat</b> when you send a party on a normal quest.",
                    "Stops a party when its chance drops below " + Mathf.RoundToInt((float)QuestMaster.SafeChance * 100) + "% or a hero comes home hurt.",
                }, 190, out float h);
                if (Btn(RightBtn(y, h, 176, 64), S.repeatDefault ? "Repeat: on" : "Repeat: off", S.repeatDefault ? sBtnG : sBtnOff)) S.repeatDefault = !S.repeatDefault;
                y += h + 10;
            }
            return y;
        }

        // ------------------------------------------------------------------ tavern: steward + counting house
        float IdleTavernSection(float y)
        {
            y = Section(y + 6, "Running itself", "for when you're away");
            y = UpgradeCard("ledger", y, "coin", "Counting House  ·  Lv " + S.ledger + "/" + Ledger.MaxLevel,
                "While you're away the tavern earns " + Mathf.RoundToInt((float)Ledger.OfflineRate(S) * 100) + "% of its income, for up to " + Mathf.RoundToInt((float)Ledger.OfflineCap(S) / 3600) + " hours.",
                S.ledger < Ledger.MaxLevel ? Mathf.RoundToInt((float)Ledger.NextRate(S) * 100) + "% for " + Ledger.NextCapH(S) + " h" : null,
                Ledger.Cost(S), S.ledger >= Ledger.MaxLevel, () => Ledger.Buy(S), null);
            if (!S.steward)
            {
                y = UpgradeCard("steward", y, "tavern", "Hire a Steward",
                    "Spends spare gold on upgrades for you: the common room, cellar, rooms, kitchen and quest board. You choose what, and how much gold to keep.",
                    "Auto-upgrades", Steward.Cost(S), false, () => Steward.Hire(S), "The steward takes the keys!");
                return y;
            }
            Card("steward", y, "tavern", "Steward", new[]
            {
                S.stewardOn ? "Buying the cheapest upgrade it can, keeping " + (Steward.ReserveMin[S.stewardReserve] == 0 ? "nothing" : Steward.ReserveMin[S.stewardReserve] + " minutes of income") + " in the purse." : "<color=#C9B79A>Resting. Turn the steward on to buy upgrades.</color>",
            }, 170, out float h, null, null, 84);
            if (Btn(RightBtn(y, h, 160, 64), S.stewardOn ? "On" : "Off", S.stewardOn ? sBtnG : sBtnOff)) { S.stewardOn = !S.stewardOn; S.Save(); }
            y += h + 8;
            float cw = (LW - 8 - 2 * 10) / 3f;
            for (int i = 0; i < Steward.What.Length; i++)
            {
                var r = L(4 + (i % 3) * (cw + 10), y + (i / 3) * 66, cw, 58);
                if (Btn(r, (Steward.On(S, i) ? "✓ " : "") + Steward.What[i], Steward.On(S, i) ? sBtn : sBtnDark)) { S.stewardMask ^= 1 << i; S.Save(); }
            }
            y += 2 * 66 + 4;
            y += Txt(10, y, LW - 20, "<color=#C9B79A>Keep in the purse:</color>", sSmall) + 6;
            float rw = (LW - 8 - 3 * 10) / 4f;
            for (int i = 0; i < Steward.ReserveMin.Length; i++)
            {
                int m = Steward.ReserveMin[i];
                string lbl = m == 0 ? "Nothing" : m < 60 ? m + " min" : (m / 60) + " h";
                if (Btn(L(4 + i * (rw + 10), y, rw, 56), lbl, S.stewardReserve == i ? sBtn : sBtnDark)) { S.stewardReserve = i; S.Save(); }
            }
            return y + 68;
        }

        // ------------------------------------------------------------------ settings
        float NotifySection(float y)
        {
            y = Section(y + 6, "Notifications", "on your phone");
            Card("notify", y, "bell", S.notify ? "Notifications: on" : "Notifications: off", new[]
            {
                "When a party is back, a caravan is home, the daily chest is ready, a new world boss arrives, or the coffers are full.",
            }, 170, out float h, null, null, 84);
            if (Btn(RightBtn(y, h, 160, 64), S.notify ? "On" : "Off", S.notify ? sBtnG : sBtnOff))
            {
                S.notify = !S.notify;
                if (S.notify) Notify.Ask(); else Notify.Clear();
                S.Save();
            }
            return y + h + 10;
        }
    }
}
