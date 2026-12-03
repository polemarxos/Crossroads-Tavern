using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>Explains selling the tavern (prestige): what you gain, where you go, what stays and what resets.</summary>
    public partial class GameManager
    {
        List<string> PrestigeLines(bool short_)
        {
            var reg = Sim.Reg(S);
            int nr = Sim.NextRegion(S);
            var next = Regions.Get(nr);
            int gain = Sim.RepGain(S);
            int after = S.rep + gain;
            var l = new List<string>
            {
                "<color=#FFD36B><b>+" + gain + " Reputation</b></color> now, from " + Num.F(S.runGold) + " gold earned in this tavern (more gold, more Reputation).",
                "Reputation gives +10% gold forever: <b>+" + S.rep * 10 + "%</b> now → <color=#9BE07A><b>+" + after * 10 + "%</b></color> after selling.",
                nr != S.region
                    ? "New tavern at the <b>" + next.name + "</b>: everything pays <b>×" + Num.F(next.goldMul) + "</b> (now ×" + Num.F(reg.goldMul) + "), heroes can reach <b>level " + (30 + nr * 20) + "</b> (now " + Sim.MaxLevel(S) + "), tougher quests with better loot."
                    : "You're in the last region: you open a fresh tavern here, with more Reputation.",
            };
            if (short_) return l;
            var best = Sim.BestHero(S);
            l.Add("<color=#9BE07A>You keep:</color> " + (best != null ? "<b>" + best.Name + "</b> (your best hero) with their gear, " : "") +
                  "the Royal Treasury bonuses, Legends, tavern rank, achievements, decorations, daily streak and goals, mentors, the bestiary, the Quest Master, Steward and Counting House, hourglasses, Snowflakes and festival keepsakes, your tavern's name and sign.");
            l.Add("<color=#FF9A6B>You lose:</color> gold, rooms and every building upgrade, the Tavern Wonders, the other heroes, the stash, horses, caravans, the yard and staff.");
            return l;
        }

        /// <summary>A card on the Quest Board so players find out about selling.</summary>
        float PrestigeTeaser(float y)
        {
            var reg = Sim.Reg(S);
            bool can = Sim.CanSell(S);
            string title = can ? "<color=#FFD36B>You can sell the tavern!</color>" : "Your next tavern";
            string first = can
                ? "Sell for <b>+" + Sim.RepGain(S) + " Reputation</b> (+" + Sim.RepGain(S) * 10 + "% gold forever)" + (Sim.NextRegion(S) != S.region ? " and move to the <b>" + Regions.Get(Sim.NextRegion(S)).name + "</b>, where gold is ×" + Num.F(Regions.Get(Sim.NextRegion(S)).goldMul) + "." : ".")
                : "Defeat <b>" + reg.quests[9].name + "</b> (quest 10) to be able to sell the tavern for Reputation and a richer region. So far: <b>+" + Sim.RepGain(S) + "</b> Reputation.";
            Card("prestige", y, "trophy", title, new[] { first }, 176, out float h, can ? sCardHi : null);
            if (Btn(RightBtn(y, h, 166, 64), "Details", can ? sBtn : sBtnDark)) { moreTab = 2; scroll = 0; Open(Screen2.More); }
            return y + h + 10;
        }
    }
}
