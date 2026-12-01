using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>UI for staff, the stable and horses, daily login + goals, the story campaign and the weekly world boss.</summary>
    public partial class GameManager
    {
        bool loginOpen;
        Chapter storyOpen;
        int storyLine;
        float lifeT;
        readonly Dictionary<string, (string n, int d)> bossBoard = new Dictionary<string, (string, int)>();
        bool bossDirty = true;
        int bossSubWeek;

        void LifeUpdate(float dt)
        {
            lifeT -= dt;
            if (lifeT > 0) return;
            lifeT = 3f;
            Goals.Refresh(S);
            WorldBoss.Refresh(S);
            if (!Modal && screen == Screen2.None && Goals.LoginPending(S) && S.heroes.Count > 0) loginOpen = true;
        }

        double BossTotal()
        {
            double t = 0;
            foreach (var v in bossBoard.Values) t += v.d;
            if (!bossBoard.ContainsKey(PlayerId)) t += S.bossDmg;
            return t;
        }

        // ------------------------------------------------------------------ quests screen cards
        float StoryCard(float y)
        {
            var c = Story.Current(S);
            if (c == null)
            {
                Card("story_done", y, "trophy", "Story complete for " + Sim.Reg(S).name, new[] { "Sell the tavern to continue the tale in the next region." }, 10, out float dh);
                return y + dh + 10;
            }
            bool done = Story.Done(S, c);
            int total = Story.Regions[Mathf.Clamp(S.region, 0, 3)].Length;
            Card("story", y, "quest", "<color=#FFD36B>Chapter " + (S.storyStep + 1) + "/" + total + ":</color> " + c.title, new[] { (done ? "<color=#9BE07A>✓ " : "Goal: ") + c.goal + (done ? "</color>" : ""), "<i>" + c.who[0] + ": \"" + Trim(c.said[0], 70) + "\"</i>" }, 190, out float h, done ? sCardHi : sCard);
            if (done) { if (Btn(RightBtn(y, h, 180, 72), "Complete", sBtnG)) { string got = Story.Claim(S); if (got != null) { Toast("Chapter complete! " + got); Sfx.I.Play("win", 0.6f); S.Save(); var next = Story.Current(S); if (next != null) { storyOpen = next; storyLine = 0; } } } }
            else if (Btn(RightBtn(y, h, 180, 72), "Read", sBtnDark)) { storyOpen = c; storyLine = 0; }
            return y + h + 10;
        }

        static string Trim(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";

        float BossCard(float y)
        {
            double total = BossTotal(), hp = WorldBoss.HP;
            bool dead = total >= hp;
            bool attacking = S.active.Exists(a => a.kind == 5);
            Card("boss", y, "skull", "<color=#FF9A6B>World boss:</color> " + WorldBoss.Name, new[]
            {
                dead ? "<color=#9BE07A><b>Defeated by the realm!</b></color> A new foe arrives next week." : "Every innkeeper's heroes fight it together this week. No one dies, but it hits back hard.",
                BAR,
                "HP " + Num.F(System.Math.Max(0, hp - total)) + " / " + Num.F(hp) + "  ·  your damage <b>" + S.bossDmg + "</b>  ·  " + bossBoard.Count + " innkeepers",
                "Damage tiers give a Rare, an Epic, then a <color=#FF4D6D><b>Mythic</b></color> item and a Unicorn.",
                Gap(56),
            }, 10, out float h, null, Pal.H("FF9A6B"));
            Bar(L(84, Slot("boss", 0), LW - 120, 18), (float)(1 - total / hp), Pal.H("E0705A"));
            float gy = Slot("boss", 1);
            float bw = (LW - 120 - 3 * 8) / 4;
            if (Btn(L(84, gy, bw, 56), attacking ? "Fighting" : dead ? "Defeated" : "Attack", attacking || dead ? sBtnOff : sBtnR) && !attacking && !dead) OpenQuest(5, 0);
            for (int t = 0; t < 3; t++)
            {
                bool can = WorldBoss.CanClaim(S, t), got = (S.bossClaim & (1 << t)) != 0;
                string lbl = got ? "✓ " + WorldBoss.Tiers[t] : can ? "Claim " + WorldBoss.Tiers[t] : WorldBoss.Tiers[t] + " dmg";
                if (Btn(L(84 + (t + 1) * (bw + 8), gy, bw, 56), lbl, can ? sBtnG : got ? sBtnDark : sBtnOff) && can)
                {
                    string r = WorldBoss.Claim(S, t);
                    if (r != null) { Toast("Boss reward: " + r); Sfx.I.Play("coins", 0.6f); S.Save(); }
                }
            }
            return y + h + 10;
        }

        // ------------------------------------------------------------------ tavern screen sections
        float StaffSection(float y)
        {
            y = Section(y + 6, "Staff", "they level up and work for you");
            for (int i = 0; i < Staff.Name.Length; i++)
            {
                int lv = Staff.Lvl(S, i);
                bool max = lv >= Staff.Max[i];
                string title = Staff.Name[i] + (lv > 0 ? "  ·  Lv " + lv + "/" + Staff.Max[i] : "");
                if (!Staff.CanHire(S, i))
                {
                    Card("staff" + i, y, "lock", title, new[] { Staff.Blurb[i] }, 10, out float lh, null, new Color(1, 1, 1, 0.5f));
                    y += lh + 10;
                    continue;
                }
                y = UpgradeCard("staff" + i, y, i == 0 ? "meal" : i == 1 ? "hero" : i == 2 ? "quest" : "star", lv == 0 ? "Hire a " + Staff.Name[i] : title, Staff.Blurb[i], max ? null : lv == 0 ? "Hire" : "Train to Lv " + (lv + 1), Staff.Cost(S, i), max, () => Staff.Buy(S, i), lv == 0 ? "The " + Staff.Name[i].ToLower() + " joins the staff!" : null);
            }
            return y;
        }

        float StableSection(float y)
        {
            y = Section(y + 6, "Stable", S.stable > 0 ? Stable.Stalls(S) + " stalls · quests " + Mathf.RoundToInt(Stable.Speed01(S) * 100) + "% faster" : "horses make quests faster");
            y = UpgradeCard("stable", y, "tavern", S.stable <= 0 ? "Build the Stable" : "Stable  ·  Lv " + S.stable + "/" + Stable.MaxLevel + "  ·  " + S.horses.Count + "/" + Stable.Stalls(S) + " stalls",
                S.stable <= 0 ? "Stalls for horses. Every hero riding a horse makes the party's quests faster." : "Quests 3% faster per level, one more stall per level, better breeds for sale.",
                S.stable < Stable.MaxLevel ? (S.stable == 0 ? "Sells ponies" : "Unlocks the " + Stable.Breed[Mathf.Min(3, S.stable)]) : null,
                Stable.Cost(S), S.stable >= Stable.MaxLevel, () => Stable.Build(S), S.stable <= 0 ? "The stable is open!" : null);
            if (S.stable <= 0) return y;
            foreach (var x in S.horses)
            {
                var owner = x.owner != 0 ? S.HeroById(x.owner) : null;
                Card("horse" + x.id, y, "star", x.name + "  <color=#C9B79A>" + Stable.Breed[x.breed] + "</color>", new[] { HorseText(x.breed), owner != null ? "Ridden by <b>" + owner.first + "</b>" : "In the stable · give it to a hero in Heroes" }, 170, out float hh, null, Stable.Coat[x.breed], 84);
                double sp = Stable.SellPrice(S, x);
                bool sure = confirmHorse == x.id;
                if (Btn(RightBtn(y, hh, 160, 62), sure ? "Sure? +" + Num.F(sp) : "Sell", sure ? sBtnR : sBtnDark))
                {
                    if (sure) { Stable.Sell(S, x); confirmHorse = 0; Sfx.I.Play("coins", 0.6f); Toast(x.name + " found a new home. +" + Num.F(sp) + " gold"); S.Save(); break; }
                    confirmHorse = x.id;
                }
                y += hh + 8;
            }
            bool full = S.horses.Count >= Stable.Stalls(S);
            for (int b = 0; b < 4; b++)
            {
                if (!Stable.BreedUnlocked(S, b)) continue;
                double p = Stable.HorsePrice(S, b);
                var trade = full ? Stable.TradeIn(S, b) : null;
                if (full && trade == null) continue;   // nothing to trade up from: the card would be useless
                if (trade != null) p -= Stable.SellPrice(S, trade);
                bool can = (!full || trade != null) && S.gold >= p;
                string note = !full ? null : trade != null ? "<color=#FFD36B>Stalls full: trade in " + trade.name + " the " + Stable.Breed[trade.breed].ToLower() + "</color>" : "<color=#FF9A6B>All stalls are taken. Sell a horse to make room.</color>";
                Card("buyhorse" + b, y, "star", (trade != null ? "Trade up to a " : "Buy a ") + Stable.Breed[b], new[] { HorseText(b), note }, 196, out float bh, null, Stable.Coat[b], 84);
                var r = RightBtn(y, bh, 186, 66);
                if (PriceBtn(r, p, can)) Bought(Stable.Buy(S, b), trade != null ? trade.name + " traded for a " + Stable.Breed[b].ToLower() + "!" : "A new " + Stable.Breed[b].ToLower() + " in the stable!");
                y += bh + 8;
            }
            if (full && S.horses.TrueForAll(x => x.breed >= 3))
                y += Txt(10, y, LW - 20, "<color=#C9B79A>All " + Stable.Stalls(S) + " stalls hold the best breed you can buy. Sell a horse to make room.</color>", sSmall) + 10;
            return y;
        }

        static string HorseText(int b)
        {
            string t = "+" + Mathf.RoundToInt(Stable.Speed[b] * 100) + "% speed";
            if (Stable.Power[b] > 0) t += ", +" + Mathf.RoundToInt(Stable.Power[b] * 100) + "% power";
            if (Stable.Luck[b] > 0) t += ", +" + Mathf.RoundToInt(Stable.Luck[b] * 100) + "% success";
            return t + " for its rider's party";
        }

        // hero detail: horse row
        float HorseRow(float y, Hero h)
        {
            if (S.stable <= 0) return y;
            var cur = Stable.Of(S, h);
            Card("hrow", y, "star", cur != null ? "Horse: " + cur.name + "  <color=#C9B79A>" + Stable.Breed[cur.breed] + "</color>" : "<color=#C9B79A>No horse</color>",
                new[] { cur != null ? HorseText(cur.breed) : "Give " + h.first + " a horse from the stable for faster quests." }, 170, out float ch, null, cur != null ? Stable.Coat[cur.breed] : new Color(1, 1, 1, 0.4f), 86);
            if (Btn(RightBtn(y, ch, 160, 64), cur != null ? "Change" : "Ride", sBtnDark)) { pickHorse = true; scroll = 0; }
            return y + ch + 8;
        }

        bool pickHorse;

        float HorsePicker(float y, Hero h)
        {
            Txt(14, y + 8, LW - 200, "Choose a horse", sHead);
            if (Btn(L(LW - 170, y, 160, 56), "Back", sBtnDark)) { pickHorse = false; scroll = 0; return y + 60; }
            y += 70;
            var cur = Stable.Of(S, h);
            if (cur != null && Btn(L(4, y, LW - 8, 60), "Leave " + cur.name + " in the stable", sBtnDark)) { cur.owner = 0; S.Save(); pickHorse = false; return y + 70; }
            if (cur != null) y += 72;
            foreach (var x in S.horses)
            {
                if (x == cur) continue;
                var owner = x.owner != 0 ? S.HeroById(x.owner) : null;
                Card("ph_" + x.id, y, "star", x.name + "  <color=#C9B79A>" + Stable.Breed[x.breed] + "</color>", new[] { HorseText(x.breed), owner != null ? "Ridden by " + owner.first + " (they'll swap)" : "In the stable" }, 170, out float ch, null, Stable.Coat[x.breed]);
                if (Btn(RightBtn(y, ch, 160, 64), "Ride", sBtnG)) { Stable.Assign(S, x, h); Sfx.I.Play("door", 0.4f); S.Save(); pickHorse = false; scroll = 0; return y + ch; }
                y += ch + 8;
            }
            if (S.horses.Count == 0) y += Txt(20, y, LW - 40, "The stable is empty. Buy horses in Tavern › Stable.", sSmall) + 10;
            return y;
        }

        // ------------------------------------------------------------------ More › Daily
        float DailyTab(float y)
        {
            int streak = S.streak;
            Card("login", y, "chest", "Daily chest  ·  streak " + streak + (streak == 1 ? " day" : " days"), new[]
            {
                Goals.LoginPending(S) ? "<color=#9BE07A>Today's chest is waiting!</color>" : "Come back tomorrow for the next chest. Every 7th day brings an Epic item.",
                "Streak bonus: +" + Mathf.RoundToInt(20 * (Mathf.Min(Mathf.Max(streak, 1), 7) - 1)) + "% gold",
            }, 180, out float lh);
            if (Goals.LoginPending(S) && Btn(RightBtn(y, lh, 170, 70), "Open", sBtnG)) loginOpen = true;
            y += lh + 12;

            y = Section(y, "Today's goals", "new ones every day");
            for (int i = 0; i < 3; i++)
            {
                double pr = Goals.Progress(S, i), tg = S.taskTarget[i];
                bool done = pr >= tg, claimed = Goals.Claimed(S, i);
                Card("task" + i, y, claimed ? "check" : "star", Goals.Text(S.taskType[i], tg), new[]
                {
                    claimed ? "<color=#9BE07A>Claimed</color>" : "Reward: " + Num.F(Goals.DailyGold(S)) + " gold, 5 scrap, rank XP",
                    claimed ? null : BAR,
                }, 180, out float th, done && !claimed ? sCardHi : sCard);
                if (!claimed) Bar(L(84, Slot("task" + i, 0), LW - 300, 14), (float)(pr / tg), cGold);
                if (done && !claimed) { if (Btn(RightBtn(y, th, 170, 66), "Claim", sBtnG)) { string r = Goals.ClaimDaily(S, i); if (r != null) { Toast("Goal done! " + r); Sfx.I.Play("coins", 0.6f); S.Save(); } } }
                else if (!claimed) Txt(LW - 190, y + th / 2 - 14, 170, Num.F(System.Math.Min(pr, tg)) + " / " + Num.F(tg), TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
                y += th + 8;
            }

            y = Section(y + 6, "This week", "a big goal with a Legendary reward");
            double wp = Goals.WeekProgress(S);
            bool wd = wp >= S.weekTarget;
            Card("week", y, S.weekClaimed ? "check" : "trophy", Goals.Text(S.weekType, S.weekTarget), new[]
            {
                S.weekClaimed ? "<color=#9BE07A>Claimed. A new goal on Monday.</color>" : "Reward: a Legendary item, lots of gold, 30 scrap, 300 rank XP",
                S.weekClaimed ? null : BAR,
            }, 180, out float wh, wd && !S.weekClaimed ? sCardHi : sCard);
            if (!S.weekClaimed) Bar(L(84, Slot("week", 0), LW - 300, 14), (float)(wp / S.weekTarget), cGold);
            if (wd && !S.weekClaimed) { if (Btn(RightBtn(y, wh, 170, 66), "Claim", sBtnG)) { string r = Goals.ClaimWeekly(S); if (r != null) { Toast("Weekly goal! " + r); Sfx.I.Play("win", 0.6f); S.Save(); } } }
            else if (!S.weekClaimed) Txt(LW - 190, y + wh / 2 - 14, 170, Num.F(System.Math.Min(wp, S.weekTarget)) + " / " + Num.F(S.weekTarget), TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
            return y + wh + 10;
        }

        // ------------------------------------------------------------------ dialogs
        void LoginDialog()
        {
            int streak = Goals.NextStreak(S);
            float h = 600;
            DialogBox(h, out float y, "Daily chest", "chest");
            float ty = DT(y + 168, "Welcome back, " + S.playerName + "! Day <b>" + streak + "</b> of your streak.");
            // seven little day boxes
            float bw = (VW - 160 - 6 * 8) / 7;
            for (int d = 0; d < 7; d++)
            {
                int day = d + 1;
                bool now = ((streak - 1) % 7) + 1 == day, past = day < ((streak - 1) % 7) + 1;
                GUI.Box(R(80 + d * (bw + 8), ty + 6, bw, bw + 16), GUIContent.none, now ? sTagHi : past ? sCardHi : sCard);
                Icon(day == 7 ? "chest" : "coin", R(80 + d * (bw + 8) + bw * 0.18f, ty + 12, bw * 0.64f, bw * 0.64f), past ? new Color(1, 1, 1, 0.5f) : Color.white);
                Label(R(80 + d * (bw + 8), ty + bw - 4, bw, 24), "Day " + day, TextStyle(fBold, 15, TextAnchor.MiddleCenter, now ? new Color(0.24f, 0.13f, 0.03f) : cMuted));
            }
            ty += bw + 40;
            DT(ty, "<color=#FFD36B><b>" + Num.F(Goals.LoginGold(S, streak)) + " gold</b></color> + " + Mathf.Min(streak, 7) * 2 + " scrap" + (streak % 7 == 0 ? " + an <color=#C58CFF>Epic item</color>" : ""));
            if (Btn(R(VW / 2 - 170, y + h - 112, 340, 88), "Open the chest", sBtnG))
            {
                string got = Goals.ClaimLogin(S);
                loginOpen = false;
                if (got != null) { Toast("Daily chest: " + got); Sfx.I.Play("chest", 0.7f); Sfx.I.Play("coins", 0.6f); S.Save(); }
            }
        }

        void StoryDialog()
        {
            var c = storyOpen;
            float h = 560;
            DialogBox(h, out float y, c.title, "quest");
            int i = Mathf.Clamp(storyLine, 0, c.who.Length - 1);
            string who = c.who[i];
            float ty = DT(y + 166, "<b>" + who + "</b>", TextStyle(fBold, 26, TextAnchor.UpperCenter, who == "You" ? cBlue : cGold));
            GUI.Box(R(60, ty, VW - 120, 200), GUIContent.none, sParch);
            GUI.Label(R(84, ty + 18, VW - 168, 170), "“" + c.said[i] + "”", TextStyle(fBody, 24, TextAnchor.MiddleCenter, new Color(0.25f, 0.15f, 0.07f)));
            ty += 216;
            DT(ty, "Goal: <b>" + c.goal + "</b>", TextStyle(fBody, 21, TextAnchor.UpperCenter, cMuted));
            bool last = storyLine >= c.who.Length - 1;
            if (Btn(R(VW / 2 - 170, y + h - 108, 340, 84), last ? "Let's go" : "Next", last ? sBtnG : sBtn))
            {
                if (last) storyOpen = null; else storyLine++;
                Sfx.I.Play("ui", 0.5f);
            }
        }
    }
}
