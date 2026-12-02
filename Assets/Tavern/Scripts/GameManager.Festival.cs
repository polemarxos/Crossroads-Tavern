using UnityEngine;

namespace Tavern
{
    /// <summary>UI for the Winter Festival (Quest Board + Tavern tab) and the extra automation toggles.</summary>
    public partial class GameManager
    {
        static readonly Color cIce = new Color(0.75f, 0.9f, 1f);

        float FestivalSection(float y)
        {
            if (!Festival.Active) return y;
            y = Section(y + 4, "<color=#BFE6FF>Winter Festival</color>", "until 7 January");
            bool gift = Festival.GiftReady(S);
            Card("fest", y, "gift", "<color=#BFE6FF>" + S.flakes + " Snowflakes</color>", new[]
            {
                "Snow on the crossroads! Open a gift every day, run the three festive quests for Snowflakes, and spend them at the festival stall (Tavern tab).",
                gift ? "<color=#FFD36B>Today's gift is under the tree!</color>" : "<color=#C9B79A>Next gift tomorrow.</color>",
            }, gift ? 190 : 10, out float h, null, cIce);
            if (gift && Btn(RightBtn(y, h), "Open", sBtnG))
            {
                string got = Festival.OpenGift(S);
                if (got != null) { Toast("Festival gift: " + got); Sfx.I.Play("chest", 0.7f); Sfx.I.Play("bell", 0.4f, 1.5f); S.Save(); }
            }
            y += h + 10;
            for (int i = 0; i < 3; i++)
            {
                var q = Festival.Def(S, i);
                bool ok = Festival.Available(S, i);
                Card("festq" + i, y, "star", "<color=#BFE6FF>" + q.name + "</color>", new[]
                {
                    q.blurb,
                    Num.Dur(q.seconds) + "  ·  power <b>" + Num.F(q.power) + "</b>  ·  <color=#BFE6FF>+" + Festival.Flakes[i] + " Snowflakes</color>",
                }, 190, out float ch, null, cIce);
                if (!ok) Txt(LW - 200, y + ch / 2 - 26, 180, "<color=#9BE07A><b>Done</b></color>\nback tomorrow", TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
                else if (Btn(RightBtn(y, ch), "View")) OpenQuest(7, i);
                y += ch + 10;
            }
            return y;
        }

        float FestivalStall(float y)
        {
            bool any = Festival.Active || (S.festOwned != 0);
            if (!any) return y;
            if (!Festival.Active)
            {
                var own = new System.Collections.Generic.List<string>();
                if ((S.festOwned & 1) != 0) own.Add("Yule Tree: +5% income");
                if ((S.festOwned & 2) != 0) own.Add("Frost Sculpture: +5% hero power");
                y = Section(y + 6, "Festival keepsakes", null);
                Card("festkeep", y, "gift", "From the Winter Festival", own.ToArray(), 10, out float kh, null, cIce);
                return y + kh + 10;
            }
            y = Section(y + 6, "<color=#BFE6FF>Festival stall</color>", "you have " + S.flakes + " Snowflakes");
            for (int i = 0; i < Festival.Ware.Length; i++)
            {
                bool owned = Festival.Owned(S, i);
                bool can = !owned && S.flakes >= Festival.Price[i];
                Card("ware" + i, y, i == 2 ? "star" : i >= 3 ? "clock" : "gift", Festival.Ware[i], new[] { Festival.WareDesc[i] }, 186, out float h, null, cIce);
                var r = RightBtn(y, h, 176, 64);
                if (owned) Label(r, "<b>Owned</b>", TextStyle(fBold, 22, TextAnchor.MiddleCenter, cGreen));
                else if (Btn(r, Festival.Price[i] + " flakes", can ? sBtn : sBtnOff) && can)
                {
                    string got = Festival.Buy(S, i);
                    if (got != null) { Toast(got); Sfx.I.Play("coins", 0.6f); view.RefreshFestival(); S.Save(); }
                }
                y += h + 8;
            }
            return y;
        }

        float AutoToggles(float y)
        {
            if (S.wagons <= 0 && S.yard <= 0 && S.requests.Count == 0 && !S.autoServe) return y;
            y += Txt(10, y, LW - 20, "<color=#C9B79A>More helpers (they keep the steward's reserve, if you have one):</color>", sSmall) + 6;
            float bw = (LW - 8 - 2 * 10) / 3f;
            int col = 0;
            void T(string label, ref bool v)
            {
                if (Btn(L(4 + col * (bw + 10), y, bw, 64), (v ? "✓ " : "") + label, v ? sBtnG : sBtnDark)) { v = !v; S.Save(); Sfx.I.Play("ui", 0.4f); }
                col++;
            }
            if (S.wagons > 0) T("Auto-caravans", ref S.autoCaravans);
            if (S.yard > 0) T("Auto-spar", ref S.autoSpar);
            T("Auto-serve", ref S.autoServe);
            y += 74;
            y += Txt(10, y, LW - 20, "<color=#C9B79A>Wagons head out again on the same road · heroes spar when their hour is up · guests get meals, fine dining, trophies and the tab (escorts stay manual).</color>", sTiny) + 10;
            return y;
        }
    }
}
