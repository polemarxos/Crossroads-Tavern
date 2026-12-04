using UnityEngine;

namespace Tavern
{
    /// <summary>Hall of Fame (Heroes tab): records and statues of retired and fallen legends.</summary>
    public partial class GameManager
    {
        float FameSection(float y)
        {
            y = Section(y + 10, "Hall of Fame", Fame.Count(S) + " statue" + (Fame.Count(S) == 1 ? "" : "s") + " · +" + Fame.Count(S) + "% power and gold");
            Card("records", y, "trophy", "Tavern records", new[]
            {
                "Highest hero level: <b>" + S.bestLevel + "</b>  ·  most quests by one hero: <b>" + S.mostQuests + "</b>",
                "Richest run: <b>" + Num.F(S.bestRunGold) + "</b> gold  ·  Reputation: <b>" + S.bestRep + "</b>  ·  deepest dungeon floor: <b>" + S.deepest + "</b>",
                "Pets grown: <b>" + S.petsEvolved + "</b>  ·  weddings: <b>" + S.weddings + "</b>  ·  quests won: <b>" + S.st.questsWon + "</b>",
            }, 10, out float h);
            y += h + 8;
            if (S.statues.Count == 0)
                return y + Txt(20, y, LW - 40, "<color=#C9B79A>Heroes who retire or fall at level " + Fame.MinLevel + " or higher get a statue here. Each statue gives +1% hero power and +1% gold (up to " + Fame.MaxBonus + ").</color>", sSmall) + 10;
            // a gallery of stone portraits, three per row
            float cw = (LW - 8 - 2 * 10) / 3f, ch = 200;
            for (int i = 0; i < S.statues.Count; i++)
            {
                var st = S.statues[i];
                var r = L(4 + (i % 3) * (cw + 10), y + (i / 3) * (ch + 10), cw, ch);
                GUI.Box(r, GUIContent.none, i < Fame.MaxBonus ? sCard : sParch);
                var old = GUI.color;
                GUI.color = new Color(0.78f, 0.76f, 0.72f);   // carved in stone
                float ps = Mathf.Min(r.width - 24 * ui, 96 * ui);
                GUI.DrawTexture(new Rect(r.center.x - ps / 2, r.y + 10 * ui, ps, ps), Portraits.Get(Fame.AsHero(st)), ScaleMode.ScaleToFit, true);
                GUI.color = old;
                Label(new Rect(r.x + 6 * ui, r.y + ps + 14 * ui, r.width - 12 * ui, 28 * ui), "<b>" + st.name.Split(' ')[0] + "</b>", TextStyle(fBold, 19, TextAnchor.MiddleCenter, cCream));
                Label(new Rect(r.x + 6 * ui, r.y + ps + 40 * ui, r.width - 12 * ui, 50 * ui), ClassInfo.Name((HeroClass)st.cls) + " · Lv " + st.level + "\n<size=" + F(14) + ">" + st.how + "</size>", TextStyle(fBody, 16, TextAnchor.UpperCenter, cMuted));
            }
            return y + ((S.statues.Count + 2) / 3) * (ch + 10) + 6;
        }
    }
}
