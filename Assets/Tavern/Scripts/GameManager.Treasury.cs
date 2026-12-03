using UnityEngine;

namespace Tavern
{
    /// <summary>UI for the Royal Treasury (Tavern tab) and the Grand Bazaar (Gear tab).</summary>
    public partial class GameManager
    {
        float TreasurySection(float y)
        {
            y = Section(y + 6, "Royal Treasury", "donate gold · bonuses stay when you sell");
            Card("treasury", y, "trophy", "The Crown thanks you", new[]
            {
                "Spare gold buys permanent bonuses here. Every level costs more, there is no top (except the roads), and you <b>keep them when you sell the tavern</b>.",
                "Donated levels: <b>" + Treasury.Total(S) + "</b>",
            }, 10, out float h);
            y += h + 8;
            for (int t = 0; t < Treasury.Name.Length; t++)
            {
                int lv = Treasury.Lv(S, t);
                double c = Treasury.Cost(S, t);
                bool max = Treasury.Maxed(S, t);
                string now = t == 0 ? "+" + lv * 2 + "% gold" : t == 1 ? "+" + lv * 2 + "% power" : t == 2 ? "+" + Mathf.Min(lv, Treasury.RoadsMax) + "% speed" : "+" + lv * 3 + "% extra loot";
                Card("tr" + t, y, Treasury.Icon[t], Treasury.Name[t] + "  ·  Lv " + lv, new[] { Treasury.Desc[t], "Now: <color=#9BE07A>" + now + "</color>" }, 196, out float ch);
                var r = RightBtn(y, ch, 186, 66);
                if (max) Label(r, "<b>Max</b>", TextStyle(fBold, 24, TextAnchor.MiddleCenter, cGold));
                else if (PriceBtn(r, c, S.gold >= c) && Treasury.Donate(S, t)) { Toast(Treasury.Name[t] + " Lv " + Treasury.Lv(S, t) + "!"); Sfx.I.Play("coins", 0.6f); S.Save(); }
                y += ch + 8;
            }
            if (Btn(L(4, y, LW - 8, 66), "Donate all spare gold" + (S.steward ? " (keeps the steward's reserve)" : ""), sBtnG))
            {
                int n = Treasury.DonateAll(S);
                Toast(n > 0 ? "The Crown accepts " + n + " donation" + (n == 1 ? "" : "s") + "!" : "Not enough spare gold for a donation yet.");
                if (n > 0) { Sfx.I.Play("coins", 0.8f); S.Save(); }
            }
            return y + 78;
        }

        float BazaarTab(float y)
        {
            Bazaar.Ensure(S);
            var now = System.DateTime.Now;
            var left = now.Date.AddDays(1) - now;
            y += Txt(20, y, LW - 40, "A great market for big spenders. New stock every day (next in <b>" + (int)left.TotalHours + "h " + left.Minutes + "m</b>). Prices follow your income.", sSmall) + 10;
            for (int i = 0; i < S.bazaarGear.Count; i++)
            {
                var it = S.bazaarGear[i];
                if (it == null) continue;
                if (it.owner == -2)
                {
                    Card("bzs" + i, y, "chest", "<color=#7A6E62>" + it.name + "</color>", new[] { "<color=#7A6E62>Sold</color>" }, 10, out float sh, null, null, 70);
                    y += sh + 8;
                    continue;
                }
                ItemCard("bz" + i, y, it, 196, out float h);
                double p = Bazaar.GearPrice(S, it);
                if (PriceBtn(RightBtn(y, h, 186, 66), p, S.gold >= p))
                {
                    string got = Bazaar.BuyGear(S, i);
                    if (got != null) { Toast(got); Sfx.I.Play("coins", 0.7f); S.Save(); }
                }
                y += h + 8;
            }
            string[] desc =
            {
                "Skip 1 hour: income, quests, caravans and wounds.",
                "Skip 4 hours.",
                "A " + Stable.Breed[Bazaar.BestBreed(S)].ToLower() + " for the stable (needs a free stall).",
                "A seasoned hero near your level cap joins straight away (needs a free room).",
            };
            string[] icons = { "clock", "clock", "star", "hero" };
            for (int w = 0; w < Bazaar.Ware.Length; w++)
            {
                if (w == Bazaar.WHorse && S.stable <= 0) continue;
                bool sold = Bazaar.Sold(S, w);
                Card("bw" + w, y, icons[w], sold ? "<color=#7A6E62>" + Bazaar.Ware[w] + "</color>" : Bazaar.Ware[w], new[] { sold ? "<color=#7A6E62>Sold. Back tomorrow.</color>" : desc[w] }, 196, out float h);
                double p = Bazaar.WarePrice(S, w);
                if (!sold && PriceBtn(RightBtn(y, h, 186, 66), p, S.gold >= p))
                {
                    string got = Bazaar.BuyWare(S, w);
                    if (got != null) { Toast(got); Sfx.I.Play("coins", 0.7f); S.Save(); }
                }
                y += h + 8;
            }
            double rp = Bazaar.RefreshPrice(S);
            if (Btn(L(4, y, LW - 8, 66), "New gear stock now  ·  " + Num.F(rp) + " gold", S.gold >= rp ? sBtnDark : sBtnOff) && S.gold >= rp && Bazaar.Refresh(S)) { Toast("Fresh wares on the tables!"); Sfx.I.Play("door", 0.5f); S.Save(); }
            return y + 78;
        }
    }
}
