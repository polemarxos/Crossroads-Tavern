using UnityEngine;

namespace Tavern
{
    /// <summary>UI for the Tavern Wonders (Tavern tab).</summary>
    public partial class GameManager
    {
        float WondersSection(float y)
        {
            y = Section(y + 6, "Tavern Wonders", Wonders.Unlocked(S) ? "great works · they start over when you sell" : "unlocks after the region boss");
            if (!Wonders.Unlocked(S))
            {
                y += Txt(20, y, LW - 40, "<color=#C9B79A>Defeat <b>" + Sim.Reg(S).quests[9].name + "</b> to make the tavern famous enough for great works: a Castle Keep, a Cathedral, a Sky Harbour and a Wizard Tower.</color>", sSmall) + 12;
                return y;
            }
            if (Wonders.Building(S))
            {
                int w = S.wonderBuild;
                float p = (float)((Clock.Now - S.wonderStart) / System.Math.Max(1, S.wonderEnd - S.wonderStart));
                Card("wbuild", y, Wonders.Icon[w], "Building: " + Wonders.Name[w] + ", stage " + (Wonders.Lv(S, w) + 1), new[]
                {
                    "Masons at work. Ready in <b>" + Num.Time(S.wonderEnd - Clock.Now) + "</b> (hourglasses speed it up).",
                    BAR,
                }, 10, out float bh, sCardHi);
                Bar(L(84, Slot("wbuild", 0), LW - 120, 14), p, cGold);
                y += bh + 10;
            }
            for (int w = 0; w < Wonders.Count; w++)
            {
                int lv = Wonders.Lv(S, w);
                bool done = lv >= Wonders.Stages;
                bool busy = Wonders.Building(S);
                string stars = "";
                for (int k = 0; k < Wonders.Stages; k++) stars += k < lv ? "★" : "·";
                Card("won" + w, y, Wonders.Icon[w], Wonders.Name[w] + "  <color=#FFD36B>" + stars + "</color>", new[]
                {
                    Wonders.Per[w],
                    (done ? "<color=#9BE07A>" : "<color=#C9B79A>") + Wonders.Crown[w] + "</color>",
                    done ? "<color=#9BE07A><b>Complete!</b></color>" : "Next stage takes " + Num.Dur((int)Wonders.BuildSecs(S, w)),
                }, done ? 10 : 196, out float h);
                if (!done)
                {
                    var r = RightBtn(y, h, 186, 66);
                    double c = Wonders.Cost(S, w);
                    if (busy) Label(r, S.wonderBuild == w ? "<b>Building…</b>" : "Masons busy", TextStyle(fBold, 20, TextAnchor.MiddleCenter, cMuted));
                    else if (PriceBtn(r, c, S.gold >= c) && Wonders.Start(S, w)) { Toast("Work begins on the " + Wonders.Name[w] + "!"); Sfx.I.Play("hammer", 0.7f); S.Save(); }
                }
                y += h + 8;
            }
            return y;
        }
    }
}
