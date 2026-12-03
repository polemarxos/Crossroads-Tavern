using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>Quest board, party picker, tavern upgrades, guest requests, decorations and rooms.</summary>
    public partial class GameManager
    {
        // ------------------------------------------------------------------ quests
        void QuestsScreen()
        {
            var reg = Sim.Reg(S);
            float y = BeginPanel("Quest Board", reg.name + "  ·  parties out " + S.active.Count + " / " + Sim.Parties(S), "quest");

            y = IdleQuestSection(y);
            y = PrestigeTeaser(y);
            y = Section(y, "Story", Sim.Reg(S).name);
            y = StoryCard(y);
            y = Section(y + 4, "World boss", "this week, together with every innkeeper");
            y = BossCard(y);
            y = PersonalSection(y);
            y = FestivalSection(y);

            var se = Seasons.Current();
            if (se != null)
            {
                var sq = Seasons.Quest(S);
                bool doneToday = S.seasonDay == Sim.Today();
                y = Section(y, "<color=" + Hex(se.col) + ">" + se.name + " festival</color>", "once a day");
                Card("season", y, "star", "<color=" + Hex(se.col) + ">" + sq.name + "</color>",
                    new[] { sq.blurb, "Power <b>" + Num.F(sq.power) + "</b>  ·  " + Num.Dur(sq.seconds) + "  ·  reward <color=#" + Gear.RarityHex[3] + ">" + se.item + "</color>" }, 190, out float h, null, se.col);
                if (doneToday) Txt(LW - 200, y + h / 2 - 26, 180, "<color=#9BE07A><b>Done</b></color>\nback tomorrow", TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
                else if (Btn(RightBtn(y, h), "View")) OpenQuest(3, 0);
                y += h + 10;
            }

            y = Section(y + 4, "Night hunts", "21:00 – 05:00 · richer and deadlier");
            if (DayTime.NightNow)
            {
                for (int i = 0; i < 2; i++)
                {
                    var nq = DayTime.NightDef(S, i);
                    bool ok = DayTime.NightAvailable(S, i);
                    Card("night" + i, y, "skull", "<color=#8CC8FF>" + nq.name + "</color>", new[]
                    {
                        nq.blurb,
                        Num.Dur(nq.seconds) + "  ·  power <b>" + Num.F(nq.power) + "</b>  ·  <color=#FFD36B>~" + Num.F(Sim.QuestGold(S, nq)) + " gold</color> · better loot · <color=#FF8A70>more danger</color>",
                    }, 190, out float nh);
                    if (!ok) Txt(LW - 200, y + nh / 2 - 26, 180, "<color=#9BE07A><b>Done</b></color>\nback tomorrow night", TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
                    else if (Btn(RightBtn(y, nh), "View")) OpenQuest(4, i);
                    y += nh + 10;
                }
            }
            else
            {
                Card("night_l", y, "clock", "The night hunts begin at 21:00", new[] { "In " + Num.Time(DayTime.SecondsUntilNight) + ". Two moonlit quests with better loot, but heroes are more likely to fall." }, 10, out float nh, null, new Color(1, 1, 1, 0.6f));
                y += nh + 10;
            }

            y = Section(y + 4, "Daily bounties", "new ones every day");
            for (int i = 0; i < 3; i++)
            {
                var b = Sim.BountyDef(S, i);
                bool done = (S.bountyDone & (1 << i)) != 0;
                Card("bounty" + i, y, "bolt", "<color=#FFB36B>" + b.tag + "</color>  " + Sim.Reg(S).quests[S.bountyQuest[i]].name,
                    new[] { Sim.BountyDesc[S.bountyMod[i]], Num.Dur(b.seconds) + "  ·  power <b>" + Num.F(b.power) + "</b>  ·  <color=#FFD36B>~" + Num.F(Sim.QuestGold(S, b)) + " gold</color>" }, 190, out float h);
                if (done) Txt(LW - 200, y + h / 2 - 26, 180, "<color=#9BE07A><b>Done</b></color>\nback tomorrow", TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
                else if (Btn(RightBtn(y, h), "View")) OpenQuest(1, i);
                y += h + 10;
            }

            y = Section(y + 4, "Expedition");
            if (Sim.DungeonOpen(S))
            {
                Card("dungeon", y, "skull", "<color=#C58CFF>" + reg.dungeon + "</color>",
                    new[] { "Floor after floor: deeper is richer and deadlier. Stop any time and bring the loot home." + (S.deepest > 0 ? " Deepest so far: floor " + S.deepest + "." : "") }, 190, out float h);
                if (Btn(RightBtn(y, h), "View")) OpenQuest(2, 0);
                y += h + 10;
            }
            else
            {
                Card("dungeon_l", y, "lock", reg.dungeon, new[] { "Opens after you beat <b>" + reg.quests[4].name + "</b>." }, 10, out float h, null, new Color(1, 1, 1, 0.6f));
                y += h + 10;
            }

            y = Section(y + 4, "Quests");
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                float h;
                if (!Sim.Unlocked(S, i))
                {
                    Card("ql" + i, y, "lock", "<color=#C9B79A>Unknown quest</color>", new[] { "Beat <b>" + reg.quests[i - 1].name + "</b> to reveal it." }, 10, out h, null, new Color(1, 1, 1, 0.55f), 84);
                    y += h + 10;
                    break; // only show the next locked one
                }
                string title = (q.boss ? "<color=#FF9A6B>Boss · </color>" : "") + q.name + (S.wins[i] > 0 ? "  <color=#9BE07A>✓" + (S.wins[i] > 1 ? " ×" + S.wins[i] : "") + "</color>" : "");
                Card("q" + i, y, ClassIcon(q.favored), title, new[]
                {
                    q.blurb,
                    Num.Dur(q.seconds) + "  ·  power <b>" + Num.F(q.power) + "</b>  ·  favours <color=#" + ClassInfo.Hex(q.favored) + ">" + ClassInfo.Name(q.favored) + "</color>",
                    "<color=#FFD36B>~" + Num.F(Sim.QuestGold(S, q)) + " gold</color> + gear + " + q.xp + " XP",
                }, 190, out h);
                if (Btn(RightBtn(y, h), "View")) OpenQuest(0, i);
                y += h + 10;
            }
            if (S.board < Sim.MaxBoard) { y += Txt(20, y + 6, LW - 40, "Upgrade the Quest Board in Tavern to send more parties at once.", sSmall) + 16; }
            EndPanel(y);
        }

        void QuestDetailScreen()
        {
            var q = SelDef();
            float y = BeginPanel(q.name, Num.Dur(q.seconds) + "  ·  power " + Num.F(q.power) + "  ·  favours " + ClassInfo.Name(q.favored), ClassIcon(q.favored));
            y += Txt(20, y, LW - 40, "<i>" + q.blurb + "</i>", sBody, new Color(0.95f, 0.9f, 0.78f)) + 14;

            party.RemoveAll(id => { var h = S.HeroById(id); return h == null || !h.Home; });
            var list = PartyHeroes();
            var m = Skills.For(S, list);
            int meal = Sim.MealFor(S, list.Count);
            double pw = Sim.PartyPower(S, q, list, meal, m);
            double ch = Sim.Chance(S, q, list, meal, m);
            bool danger = list.Count > 0 && pw < q.power;

            // summary
            float top = y;
            cardH.TryGetValue("qsum", out float sh);
            GUI.Box(L(4, y, LW - 8, Mathf.Max(100, sh)), GUIContent.none, danger ? Skin("card", 18) : sCard);
            float ty = y + 16;
            ty += Txt(22, ty, LW - 44, "Party power  <b>" + Num.F(pw) + "</b>  /  " + Num.F(q.power), sBody) + 6;
            Bar(L(22, ty, LW - 44, 20), (float)(pw / (q.power * 1.5)), pw >= q.power ? cGreen : cRed);
            ty += 30;
            Color cc = ch > 0.75 ? cGreen : ch > 0.45 ? cGold : cRed;
            ty += Txt(22, ty, LW - 44, "Success chance  <b><color=" + Hex(cc) + ">" + (list.Count == 0 ? "—" : Mathf.RoundToInt((float)ch * 100) + "%") + "</color></b>" + (list.Count > 0 ? "   ·   time " + Num.Time(Sim.Seconds(q, m)) : ""), sBody) + 4;
            string mealTxt = S.kitchen <= 0 ? "No kitchen: no meal before leaving."
                : meal > 0 ? "<color=#FFB36B>" + Sim.MealName[meal] + " for everyone</color> (" + list.Count + " meals)"
                : "Not enough meals (" + Mathf.FloorToInt((float)S.meals) + "/" + list.Count + ")";
            ty += Txt(22, ty, LW - 44, mealTxt, sSmall) + 2;
            string bonus = "";
            if (m.gold > 0.001f) bonus += "+" + Mathf.RoundToInt(m.gold * 100) + "% gold   ";
            if (m.xp > 0.001f) bonus += "+" + Mathf.RoundToInt(m.xp * 100) + "% XP   ";
            if (m.rarity > 0) bonus += "better loot   ";
            if (m.loot > 0.001f) bonus += "+" + Mathf.RoundToInt(m.loot * 100) + "% extra loot";
            if (bonus.Length > 0) ty += Txt(22, ty, LW - 44, "<color=#8CC8FF>" + bonus + "</color>", sSmall) + 2;
            ty += Txt(22, ty, LW - 44, danger ? "<color=#FF8A70><b>Danger!</b> The party is too weak. Heroes may die if this fails.</color>" : list.Count > 0 ? "If it fails, heroes come back wounded." : "Pick up to 3 heroes below.", sSmall) + 2;
            if (selKind == 5) ty += Txt(22, ty, LW - 44, "<color=#FF9A6B>World boss: nobody dies. The stronger the party (compared with your best quest), the more damage it deals.</color>", sSmall) + 2;
            if (selKind == 6) ty += Txt(22, ty, LW - 44, "<color=#FFB347>" + (S.HeroById(selQuest)?.first ?? "The hero") + " must be in the party. It's their story.</color>", sSmall) + 2;
            if (selKind == 2) ty += Txt(22, ty, LW - 44, "<color=#C58CFF>After each floor you choose: go deeper or come home. A failed floor loses half the loot.</color>", sSmall) + 2;
            cardH["qsum"] = ty - top + 14;
            y = ty + 26;

            if (selKind == 0 && S.questMaster)
            {
                if (Btn(L(4, y, LW - 8, 64), "Quest Master repeats this quest: " + (S.repeatDefault ? "ON" : "off"), S.repeatDefault ? sBtnG : sBtnDark)) S.repeatDefault = !S.repeatDefault;
                y += 76;
            }
            bool full = S.active.Count >= Sim.Parties(S);
            if (full) y += Txt(20, y, LW - 40, "<color=#FF9A6B>All parties are out. Wait for one to return, or upgrade the Quest Board.</color>", sSmall) + 10;
            float bw = (LW - 18) * 0.4f;
            if (Btn(L(4, y, bw, 84), "Best party", sBtnDark)) AutoParty();
            bool can = !full && list.Count > 0 && (selKind != 6 || party.Contains(selQuest));
            if (Btn(L(14 + bw, y, LW - 22 - bw, 84), "Send the party", can ? sBtnG : sBtnOff) && can) { StartSelected(); EndPanel(y); return; }
            y += 100;

            y = Section(y, "Your heroes");
            if (S.heroes.Count == 0) y += Txt(20, y, LW - 40, "No heroes yet. Hire adventurers in Heroes.", sSmall) + 10;
            var sorted = new List<Hero>(S.heroes);
            sorted.Sort((a, b) => a.Home != b.Home ? (b.Home ? 1 : -1) : Sim.Power(b).CompareTo(Sim.Power(a)));
            foreach (var h in sorted)
            {
                bool sel = party.Contains(h.id);
                string fav = h.cls == q.favored ? "  <color=#9BE07A>+25%</color>" : "";
                string stat = h.status == 1 ? "On a quest" : h.status == 2 ? "<color=#FF9A6B>Wounded " + Num.Time(h.woundedUntil - Clock.Now) + "</color>" : h.status == 3 ? "Busy " + Num.Time(h.busyUntil - Clock.Now) : null;
                Card("ph" + h.id, y, "_", h.Name, new[] { ClassInfo.Name(h.cls) + " · Lv " + h.level + " · power <b>" + Num.F(Sim.Power(h)) + "</b>" + fav }, 190, out float ch2, sel ? sCardHi : sCard, null, 92);
                Portrait(h, L(10, y + ch2 / 2 - 34, 68, 68));
                if (stat != null) Txt(LW - 200, y + ch2 / 2 - 14, 180, stat, TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
                else if (Btn(RightBtn(y, ch2, 180, 64), sel ? "In party ✓" : "Add", sel ? sBtnG : sBtn))
                {
                    if (sel) party.Remove(h.id);
                    else if (party.Count < 3) party.Add(h.id);
                    else Toast("A party has at most 3 heroes.");
                }
                y += ch2 + 8;
            }
            EndPanel(y);
        }

        // ------------------------------------------------------------------ tavern
        float UpgradeCard(string key, float y, string icon, string title, string desc, string next, double cost, bool maxed, System.Func<bool> buy, string doneToast = null)
        {
            Card(key, y, icon, title, new[] { desc, next != null ? "<color=#9BE07A>" + next + "</color>" : null }, 196, out float h);
            if (maxed) Txt(LW - 206, y + h / 2 - 16, 186, "<b>Max</b>", TextStyle(fBold, 24, TextAnchor.UpperCenter, cGold));
            else
            {
                bool can = S.gold >= cost;
                var r = RightBtn(y, h, 186, 80);
                if (PriceBtn(r, cost, can)) Bought(buy(), doneToast);
            }
            return y + h + 10;
        }

        void TavernScreen()
        {
            float y = BeginPanel("Your Tavern", "Income " + Num.F(Sim.Income(S)) + "/s  ·  common room " + Num.F(Sim.BarIncome(S)) + "/s  ·  rent " + Num.F(Sim.Rent(S)) + "/s", "tavern");
            if (Sim.Buff(S) != 1.0) y += Txt(20, y, LW - 40, (Sim.Buff(S) > 1 ? "<color=#9BE07A>" : "<color=#FF8A70>") + S.buffName + ": income ×" + Sim.Buff(S).ToString("0.##") + " for " + Num.Time(S.buffUntil - Clock.Now) + "</color>", sBody) + 10;

            y = Section(y, "Guest requests", "guests in your common room ask for favours");
            if (S.requests.Count == 0) y += Txt(20, y, LW - 40, "Nobody needs anything right now. A new guest asks every few minutes.", sSmall) + 14;
            foreach (var r in S.requests.ToArray())
            {
                string reward = (r.gold > 0 ? "<color=#FFD36B>" + Num.F(r.gold) + " gold</color>  " : "") + (r.scrap > 0 ? r.scrap + " scrap  " : "") + (r.item > 0 ? "<color=#" + Gear.RarityHex[r.item - 1] + ">" + Gear.RarityName[r.item - 1] + " item</color>" : "");
                Card("req" + r.GetHashCode(), y, "bell", r.who, new[] { r.text, "Reward: " + reward, "Leaves in " + Num.Time(r.expires - Clock.Now) }, 190, out float h);
                bool can = Sim.CanFulfil(S, r);
                string btn = r.kind == 1 ? "Send" : r.kind == 2 ? "Claim" : r.kind == 4 ? "Pay" : "Serve";
                if (Btn(RightBtn(y, h), btn, can ? sBtnG : sBtnOff) && can)
                {
                    string got = Sim.Fulfil(S, r);
                    if (got != null) { Toast("Thank you! " + got); Sfx.I.Play("coins", 0.6f); S.Save(); }
                }
                y += h + 10;
            }

            y = FestivalStall(y);
            y = DiceSection(y);
            y = IdleTavernSection(y);
            y = AutoToggles(y);
            y = WondersSection(y);
            y = TreasurySection(y);

            y = Section(y + 6, "Upgrades");
            int bl = S.bar;
            double now = Sim.BarIncome(S); S.bar++; double nxt = Sim.BarIncome(S); S.bar = bl;
            y = UpgradeCard("u_bar", y, "coin", "Common Room  ·  Lv " + S.bar, "Patrons drink, sing and pay. Income doubles every 25 levels.", "+" + Num.F(nxt - now) + " gold/s", Sim.BarCost(S), false, () => Sim.BuyBar(S));
            y = UpgradeCard("u_cellar", y, "tavern", "Cellar  ·  Lv " + S.cellar + "/" + Sim.MaxCellar, "Better ale: +15% common room income per level.", S.cellar < Sim.MaxCellar ? "Common room ×" + (1 + 0.15 * (S.cellar + 1)).ToString("0.00") : null, Sim.CellarCost(S), S.cellar >= Sim.MaxCellar, () => Sim.BuyCellar(S));
            string kd = S.kitchen <= 0 ? "Tap the kitchen to cook. Each hero eats a meal before a quest: more power." : "Pantry " + Sim.MealCap(S) + " meals. Dish: " + Sim.MealName[Sim.MealTier(S)] + ". Roast Boar at Lv 4, Royal Feast at Lv 8.";
            string kn = S.kitchen >= Sim.MaxKitchen ? null : S.kitchen == 0 ? "Hearty Stew: +10% quest power" : S.kitchen == 3 ? "Unlocks Roast Boar (+20%, more loot)" : S.kitchen == 7 ? "Unlocks Royal Feast (+30%, better loot)" : "+5 pantry space";
            y = UpgradeCard("u_kitchen", y, "meal", S.kitchen <= 0 ? "Build the Kitchen" : "Kitchen  ·  Lv " + S.kitchen + "/" + Sim.MaxKitchen, kd, kn, Sim.KitchenCost(S), S.kitchen >= Sim.MaxKitchen, () => Sim.BuyKitchen(S), S.kitchen <= 0 ? "The kitchen is open! Tap it to cook." : null);
            y = UpgradeCard("u_board", y, "quest", "Quest Board  ·  " + S.board + "/" + Sim.MaxBoard, "How many parties can be out at the same time.", S.board < Sim.MaxBoard ? "+1 party" : null, Sim.BoardCost(S), S.board >= Sim.MaxBoard, () => Sim.BuyBoard(S));
            y = UpgradeCard("u_smith", y, "scrap", S.smith <= 0 ? "Build the Blacksmith" : "Blacksmith  ·  Lv " + S.smith + "/" + Sim.MaxSmith, S.smith <= 0 ? "A forge beside the tavern: upgrade gear with scrap and gold." : "Upgrades gear up to +" + Gear.MaxUp(S) + "." + (S.smith >= 2 ? " Reforges bonus stats." : " Reforging at Lv 2."), S.smith < Sim.MaxSmith ? "Gear up to +" + (S.smith + 1) * 2 : null, Sim.SmithCost(S), S.smith >= Sim.MaxSmith, () => Sim.BuySmith(S), S.smith <= 0 ? "The forge is lit!" : null);
            y = UpgradeCard("u_bard", y, "more", "Bard Stage", S.bard > 0 ? "The bard turns your victories into Legends (More › Legends)." : "Beat a quest 3 times (a boss once) and the bard composes a Legend: a permanent bonus.", null, Sim.BardPrice(S), S.bard > 0, () => { bool ok = Sim.BuyBard(S); if (ok) foreach (var l in Legends.Check(S)) Toast("The bard composed " + l + "!"); return ok; }, "The bard takes the stage!");
            if (S.kitchen > 0)
                y = UpgradeCard("u_cook", y, "meal", "Hire a Cook", S.cook ? "Keeps the pantry stocked, even while you're away (" + (Sim.CookRate(S) * 60).ToString("0.#") + " meals/min)." : "Cooks meals automatically, even while you're away.", null, Sim.CookPrice(S), S.cook, () => Sim.BuyCook(S), "The cook is hired!");
            y = UpgradeCard("u_brewer", y, "coin", "Hire a Brewer", S.brewer ? "The common room earns 50% more." : "+50% common room income.", S.brewer ? null : "Common room ×1.5", Sim.BrewerPrice(S), S.brewer, () => Sim.BuyBrewer(S), "The brewer is hired!");

            y = StaffSection(y);
            y = StableSection(y);
            y = YardSection(y);
            y = CaravanSection(y);
            y = Section(y + 6, "Decorations", S.decor.Count + "/" + Decor.All.Length + " · kept when you sell");
            for (int i = 0; i < Decor.All.Length; i++)
            {
                var d = Decor.All[i];
                bool has = Decor.Has(S, i), locked = S.rank < d.rank;
                Card("dec" + i, y, has ? "check" : locked ? "lock" : "trophy", d.name, new[] { locked ? "Needs tavern rank " + d.rank : "<color=#8CC8FF>" + d.desc + "</color>" }, 196, out float h, null, null, 84);
                if (!has && !locked)
                {
                    double c = Decor.Cost(S, i);
                    bool can = S.gold >= c;
                    var r = RightBtn(y, h, 186, 70);
                    if (PriceBtn(r, c, can)) Bought(Decor.Buy(S, i), d.name + " is up!");
                }
                y += h + 10;
            }

            y = Section(y + 6, "Guest rooms");
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                if (i > 0 && S.rooms[i - 1] < 0) { y += Txt(20, y, LW - 40, "More rooms unlock as you build.", sSmall) + 10; break; }
                y = RoomCard(y, i);
            }
            EndPanel(y);
        }

        float RoomCard(float y, int i)
        {
            int t = S.rooms[i];
            var h = S.InRoom(i);
            string title = t < 0 ? "Room " + (i + 1) + "  ·  not built" : "Room " + (i + 1) + "  ·  " + RoomTier.All[t].name;
            string desc;
            if (t < 0) desc = "Build a straw cot so an adventurer can stay.";
            else
            {
                var tier = RoomTier.All[t];
                desc = (h == null ? "Vacant: hire someone at the door." : "Guest: " + h.Name + " (Lv " + h.level + ")") + "\nRent " + Num.F(tier.rent * Sim.CM(S) * Sim.RepMul(S)) + "/s · rest " + Mathf.RoundToInt(tier.restXp * (1 + S.region) * 60) + " XP/min";
            }
            string next = t < 0 ? "Straw Cot" : t < RoomTier.All.Length - 1 ? "Upgrade to " + RoomTier.All[t + 1].name : null;
            return UpgradeCard("room" + i, y, "tavern", title, desc, next, Sim.RoomCost(S, i), t >= RoomTier.All.Length - 1, () => Sim.BuyRoom(S, i), t < 0 ? "Room " + (i + 1) + " built!" : "Room " + (i + 1) + " is now a " + RoomTier.All[Mathf.Min(t + 1, 3)].name + "!");
        }

        void RoomScreen()
        {
            int t = S.rooms[selRoom];
            float y = BeginPanel("Guest Room " + (selRoom + 1), t < 0 ? "Dusty storage" : RoomTier.All[t].name, "tavern");
            if (selRoom > 0 && S.rooms[selRoom - 1] < 0) y += Txt(20, y, LW - 40, "Build room " + selRoom + " first.", sBody) + 14;
            else y = RoomCard(y, selRoom);
            var h = S.InRoom(selRoom);
            if (h != null)
            {
                Card("roomhero", y, "_", h.Name, new[] { ClassInfo.Name(h.cls) + " Lv " + h.level + " · power " + Num.F(Sim.Power(h)) }, 190, out float ch, null, null, 96);
                Portrait(h, L(10, y + ch / 2 - 34, 68, 68));
                if (Btn(RightBtn(y, ch, 180, 68), "Open hero", sBtnDark)) { selHero = h.id; Open(Screen2.HeroDetail); }
                y += ch + 10;
            }
            y += Txt(20, y, LW - 40, "Better rooms attract stronger adventurers, pay more rent, and heroes resting in them gain XP faster.", sSmall) + 14;
            EndPanel(y);
        }
    }
}
