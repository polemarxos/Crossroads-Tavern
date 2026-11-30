using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>Heroes, recruiting, skills, gear, blacksmith, merchant and the pop-up dialogs.</summary>
    public partial class GameManager
    {
        // ------------------------------------------------------------------ heroes + recruits
        void HeroesScreen()
        {
            int built = 0;
            foreach (int t in S.rooms) if (t >= 0) built++;
            float y = BeginPanel("Heroes", S.heroes.Count + " heroes   ·   " + built + " guest rooms   ·   " + (built - S.heroes.Count) + " free");

            int free = Sim.FreeRoom(S);
            y = Section(y, "At the door");
            if (S.candidates.Count == 0) { Label(L(26, y, LW - 52, 44), "<color=#bbbbbb>Nobody yet. Adventurers drop by every couple of minutes.</color>", sLS); y += 48; }
            for (int i = 0; i < S.candidates.Count; i++)
            {
                var c = S.candidates[i];
                Card(y, 128);
                Badge(L(20, y + 26, 72, 72), c.cls);
                Label(L(108, y + 8, LW - 330, 40), "<b>" + c.Name + "</b>", new GUIStyle(sL) { wordWrap = false, clipping = TextClipping.Clip });
                Label(L(108, y + 46, LW - 330, 34), "<color=#" + ClassInfo.Hex(c.cls) + ">" + ClassInfo.Name(c.cls) + "</color> Lv <b>" + c.level + "</b> · power " + Num.F(Sim.BasePower(S, c)), sLS);
                Label(L(108, y + 80, LW - 330, 34), c.quirk == Quirk.None ? "<color=#bbbbbb>No quirk</color>" : "<b>" + c.quirk + "</b>: " + QuirkInfo.Desc(c.quirk), sLS, new Color(1, 1, 1, 0.8f));
                if (Btn(L(LW - 210, y + 28, 180, 72), free >= 0 ? "HIRE" : "NO ROOM", free >= 0 ? sBtnSmall : sBtnOff) && free >= 0)
                {
                    string nm = c.first;
                    if (Sim.Hire(S, i)) { Toast(nm + " moves into room " + (S.HeroById(c.id).room + 1) + "!"); Sfx.I.Play("bell", 0.6f); S.Save(); EndPanel(y); return; }
                }
                y += 136;
            }
            double rc = Sim.RerollCost(S);
            if (Btn(L(6, y, LW - 12, 64), "NEW FACES AT THE DOOR  ·  " + Num.F(rc) + " gold", S.gold >= rc ? sBtnSmall : sBtnOff) && S.gold >= rc) Bought(Sim.Reroll(S));
            y += 72;
            if (free < 0 && S.candidates.Count > 0) { Label(L(20, y, LW - 40, 50), "<color=#FF9A6B>All rooms are taken. Build a room or dismiss a hero to hire.</color>", sSmall); y += 54; }

            y = Section(y + 6, "Your heroes");
            if (S.heroes.Count == 0) { Label(L(20, y, LW - 40, 60), "No heroes yet. Hire one at the door.", sSmall); y += 64; }
            foreach (var h in S.heroes)
            {
                Card(y, 150);
                bool pend = Skills.Pending(h) >= 0;
                Badge(L(20, y + 20, 72, 72), h.cls, pend);
                Label(L(108, y + 8, LW - 300, 40), "<b>" + h.Name + "</b>", new GUIStyle(sL) { wordWrap = false, clipping = TextClipping.Clip });
                Label(L(108, y + 46, LW - 300, 34), "<color=#" + ClassInfo.Hex(h.cls) + ">" + ClassInfo.Name(h.cls) + "</color> Lv <b>" + h.level + "</b> · power <b>" + Num.F(Sim.Power(h)) + "</b>", sLS);
                bool maxed = h.level >= Sim.MaxLevel(S);
                Bar(L(108, y + 86, LW - 330, 14), maxed ? 1 : h.xp / (float)Sim.XpNeed(h.level), Pal.H("7FC8FF"));
                string stat = h.status == 1 ? "<color=#bbbbbb>On a quest</color>" : h.status == 2 ? "<color=#FF9A6B>Wounded " + Num.Time(h.woundedUntil - Clock.Now) + "</color>" : h.status == 3 ? "<color=#bbbbbb>Busy " + Num.Time(h.busyUntil - Clock.Now) + "</color>" : "<color=#8CE07A>At home</color>";
                int slots = 0; for (int s = 0; s < 3; s++) if (Gear.Equipped(S, h, (Slot)s) != null) slots++;
                Label(L(108, y + 108, LW - 300, 32), stat + "  ·  gear " + slots + "/3" + (pend ? "  ·  <color=#FFD36B>new skill!</color>" : ""), sLS);
                if (Btn(L(LW - 190, y + 40, 166, 72), "OPEN", pend ? sBtnSel : sBtnSmall)) { selHero = h.id; Open(Screen2.HeroDetail); EndPanel(y); return; }
                y += 160;
            }
            if (S.fallen.Count > 0)
            {
                y = Section(y + 10, "Memorial Wall");
                foreach (var f in S.fallen)
                {
                    Label(L(26, y, LW - 52, 34), "† <b>" + f.name + "</b>, " + f.cls + " Lv " + f.level + "  —  fell at " + f.quest, sLS, new Color(1, 1, 1, 0.75f));
                    y += 36;
                }
            }
            EndPanel(y);
        }

        void HeroDetailScreen()
        {
            var h = S.HeroById(selHero);
            if (h == null) { Open(Screen2.Heroes); return; }
            float y = BeginPanel(h.Name, ClassInfo.Name(h.cls) + " Lv " + h.level + "  ·  power " + Num.F(Sim.Power(h)) + "  ·  " + (h.room >= 0 ? "room " + (h.room + 1) : ""));

            if (selSlot >= 0) { y = ItemPicker(y, h); EndPanel(y); return; }

            // stats
            Card(y, 120);
            bool maxed = h.level >= Sim.MaxLevel(S);
            Label(L(26, y + 8, LW - 52, 34), "XP " + (maxed ? "MAX" : h.xp + " / " + Sim.XpNeed(h.level)) + "   ·   rests " + Mathf.RoundToInt(Sim.RestRate(S, h) * 60) + " XP/min at home", sLS);
            Bar(L(26, y + 44, LW - 52, 14), maxed ? 1 : h.xp / (float)Sim.XpNeed(h.level), Pal.H("7FC8FF"));
            Label(L(26, y + 66, LW - 52, 44), (h.quirk == Quirk.None ? "<color=#bbbbbb>No quirk</color>" : "<b>" + h.quirk + "</b>: " + QuirkInfo.Desc(h.quirk)) + "   ·   quests won " + h.wins + "/" + h.quests, sLS);
            y += 130;
            Label(L(26, y, LW - 52, 36), h.pet >= 0 ? "Pet: <b>" + Pets.Name[h.pet] + "</b>  <color=#8CE07A>" + Pets.Desc[h.pet] + "</color>" : "<color=#bbbbbb>No pet yet. Heroes sometimes bring one home from a won quest.</color>", sLS);
            y += 42;

            // gear
            y = Section(y, "Gear  <size=" + F(19) + "><color=#bbbbbb>level " + (h.level * 10) + " + gear " + Gear.GearPower(S, h) + " power</color></size>");
            for (int sl = 0; sl < 3; sl++)
            {
                var it = Gear.Equipped(S, h, (Slot)sl);
                Card(y, 110);
                Label(L(26, y + 8, 150, 34), "<color=#bbbbbb>" + Gear.SlotName[sl] + "</color>", sLS);
                if (it != null)
                {
                    Label(L(26, y + 38, LW - 260, 34), "<b>" + Gear.Colored(it) + "</b>", new GUIStyle(sLS) { wordWrap = false, clipping = TextClipping.Clip });
                    Label(L(26, y + 70, LW - 260, 34), Gear.Stats(it), new GUIStyle(sLS) { fontSize = F(19) }, new Color(1, 1, 1, 0.8f));
                }
                else Label(L(26, y + 40, LW - 260, 50), "<color=#bbbbbb>Empty</color>", sLS);
                if (Btn(L(LW - 210, y + 20, 186, 70), it != null ? "CHANGE" : "EQUIP", sBtnSmall)) { selSlot = sl; scroll = 0; }
                y += 118;
            }
            for (int k = 0; k < Sets.Name.Length; k++)
            {
                int n = Sets.Count(S, h, k);
                if (n == 0) continue;
                Label(L(26, y, LW - 52, 34), "<color=#7FE0C8>" + Sets.Name[k] + " set " + n + "/3</color>  <color=" + (n >= 2 ? "#8CE07A" : "#999999") + ">2: " + Sets.Two[k] + "</color>  <color=" + (n >= 3 ? "#8CE07A" : "#999999") + ">3: " + Sets.Three[k] + "</color>", new GUIStyle(sLS) { fontSize = F(19) });
                y += 36;
            }
            float bw = (LW - 22) / 2;
            if (Btn(L(6, y, bw, 70), "AUTO-EQUIP BEST", sBtnSmall)) { Gear.AutoEquip(S, h); Sfx.I.Play("hammer", 0.4f); S.Save(); }
            if (Btn(L(16 + bw, y, bw, 70), "TAKE ALL OFF", sBtnOff)) { Gear.Unequip(S, h); S.Save(); }
            y += 82;

            // skills
            y = Section(y, "Skills");
            for (int t = 0; t < Skills.Levels.Length; t++)
            {
                var opts = Skills.All[(int)h.cls][t];
                var cur = Skills.Get(h, t);
                bool reach = h.level >= Skills.Levels[t];
                if (cur != null)
                {
                    Card(y, 84);
                    Label(L(26, y + 6, LW - 52, 36), "<color=#bbbbbb>Lv " + Skills.Levels[t] + "</color>  <b>" + cur.name + "</b>", sLS, Pal.H("FFE7A3"));
                    Label(L(26, y + 42, LW - 52, 34), cur.desc, sLS);
                    y += 92;
                }
                else if (reach)
                {
                    Card(y, 200);
                    Label(L(26, y + 6, LW - 52, 36), "<color=#FFD36B><b>Lv " + Skills.Levels[t] + ": choose a skill</b></color>", sLS);
                    float cw = (LW - 64) / 2;
                    for (int k = 0; k < 2; k++)
                        if (Btn(L(26 + k * (cw + 12), y + 46, cw, 140), "<b>" + opts[k].name + "</b>\n<size=" + F(19) + ">" + opts[k].desc + "</size>", sBtnSmall))
                        { Skills.Choose(h, t, k); Sfx.I.Play("level", 0.6f); S.Save(); }
                    y += 208;
                }
                else
                {
                    Label(L(26, y, LW - 52, 36), "<color=#999999>Lv " + Skills.Levels[t] + ":  " + opts[0].name + "  or  " + opts[1].name + "</color>", sLS);
                    y += 40;
                }
            }

            // bonds
            var myBonds = S.bonds.FindAll(b => b.a == h.id || b.b == h.id);
            if (myBonds.Count > 0)
            {
                y = Section(y + 6, "Bonds");
                foreach (var b in myBonds)
                {
                    var other = S.HeroById(b.a == h.id ? b.b : b.a);
                    if (other == null) continue;
                    Label(L(26, y, LW - 52, 36), (b.rival ? "<color=#FF9A6B>" : "<color=#8CE07A>") + Bonds.Label(b) + "</color> with <b>" + other.first + "</b>  <color=#bbbbbb>" + Bonds.Effect(b) + " when in the same party</color>", new GUIStyle(sLS) { fontSize = F(20) });
                    y += 38;
                }
            }

            // dismiss
            y += 10;
            if (h.Home)
            {
                if (confirmDismiss != h.id) { if (Btn(L(6, y, LW - 12, 64), "DISMISS " + h.first.ToUpper(), sBtnOff)) confirmDismiss = h.id; y += 74; }
                else
                {
                    Label(L(20, y, LW - 40, 44), "Send " + h.first + " away for good? Their gear goes to the stash.", sSmall);
                    y += 48;
                    if (Btn(L(6, y, bw, 64), "YES, DISMISS", sBtnSmall)) { Gear.Unequip(S, h); Bonds.Forget(S, h.id); S.heroes.Remove(h); confirmDismiss = -1; S.Save(); Open(Screen2.Heroes); EndPanel(y); return; }
                    if (Btn(L(16 + bw, y, bw, 64), "KEEP", sBtnOff)) confirmDismiss = -1;
                    y += 74;
                }
            }
            EndPanel(y);
        }

        float ItemPicker(float y, Hero h)
        {
            var cur = Gear.Equipped(S, h, (Slot)selSlot);
            Label(L(20, y, LW - 200, 44), "Choose " + Gear.SlotName[selSlot].ToLower(), sBold, Pal.H("FFE7A3"));
            if (Btn(L(LW - 170, y, 150, 50), "BACK", sBtnOff)) { selSlot = -1; scroll = 0; return y + 60; }
            y += 56;
            if (cur != null)
            {
                Card(y, 100);
                Label(L(26, y + 6, LW - 260, 34), "Worn: <b>" + Gear.Colored(cur) + "</b>", new GUIStyle(sLS) { wordWrap = false, clipping = TextClipping.Clip });
                Label(L(26, y + 44, LW - 260, 44), Gear.Stats(cur), new GUIStyle(sLS) { fontSize = F(19) });
                if (Btn(L(LW - 210, y + 16, 186, 66), "TAKE OFF", sBtnOff)) { cur.owner = 0; S.Save(); }
                y += 110;
            }
            var list = S.items.FindAll(it => it.owner == 0 && it.slot == selSlot && Gear.Fits(it, h));
            list.Sort((a, b) => Gear.Score(b).CompareTo(Gear.Score(a)));
            if (list.Count == 0) { Label(L(20, y, LW - 40, 80), "<color=#bbbbbb>Nothing in the stash fits. Quests, bounties, the merchant and guest requests give gear." + (selSlot == 0 ? " Weapons are made for one class." : "") + "</color>", sSmall); y += 90; }
            foreach (var it in list)
            {
                Card(y, 110);
                int diff = it.Power - (cur != null ? cur.Power : 0);
                Label(L(26, y + 6, LW - 260, 36), "<b>" + Gear.Colored(it) + "</b>  " + (diff >= 0 ? "<color=#8CE07A>+" + diff + "</color>" : "<color=#FF7A6B>" + diff + "</color>"), new GUIStyle(sLS) { wordWrap = false, clipping = TextClipping.Clip });
                Label(L(26, y + 44, LW - 260, 56), Gear.Stats(it), new GUIStyle(sLT) { fontSize = F(19) });
                if (Btn(L(LW - 210, y + 18, 186, 70), "EQUIP", sBtnSmall)) { Gear.Equip(S, h, it); Sfx.I.Play("hammer", 0.4f); selSlot = -1; scroll = 0; S.Save(); return y + 120; }
                y += 118;
            }
            return y;
        }

        // ------------------------------------------------------------------ gear: stash, blacksmith, merchant
        void GearScreen()
        {
            float y = BeginPanel("Gear", "Stash " + Gear.StashCount(S) + "/" + Gear.Cap(S) + "   ·   scrap " + S.scrap + "   ·   blacksmith " + (S.smith > 0 ? "Lv " + S.smith : "not built"));
            string[] tabs = { "STASH", "BLACKSMITH", Sim.MerchantHere(S) ? "MERCHANT ●" : "MERCHANT" };
            float tw = (LW - 32) / 3;
            for (int t = 0; t < 3; t++)
                if (Btn(L(6 + t * (tw + 10), y, tw, 62), tabs[t], gearTab == t ? sBtnSel : sBtnOff)) { gearTab = t; scroll = 0; }
            y += 74;
            if (gearTab == 0) y = StashTab(y);
            else if (gearTab == 1) y = SmithTab(y);
            else y = MerchantTab(y);
            EndPanel(y);
        }

        string OwnerName(Item it)
        {
            if (it.owner == 0) return null;
            var h = S.HeroById(it.owner);
            return h != null ? h.first : null;
        }

        float ItemCard(float y, Item it, float h = 118)
        {
            Card(y, h);
            string who = OwnerName(it);
            string kind = Gear.SlotName[it.slot] + (it.slot == 0 ? " · " + ClassInfo.Name((HeroClass)it.cls) : "") + " · " + Gear.RarityName[it.rarity] + (who != null ? " · worn by " + who : "");
            Label(L(26, y + 6, LW - 250, 36), "<b>" + Gear.Colored(it) + "</b>", new GUIStyle(sLS) { wordWrap = false, clipping = TextClipping.Clip });
            Label(L(26, y + 40, LW - 250, 30), "<color=#bbbbbb>" + kind + "</color>", new GUIStyle(sLS) { fontSize = F(18) });
            Label(L(26, y + 68, LW - 250, 46), Gear.Stats(it), new GUIStyle(sLT) { fontSize = F(19) });
            return y;
        }

        float StashTab(float y)
        {
            var list = S.items.FindAll(it => it.owner == 0);
            list.Sort((a, b) => b.rarity != a.rarity ? b.rarity.CompareTo(a.rarity) : b.Power.CompareTo(a.Power));
            if (list.Count == 0) { Label(L(20, y, LW - 40, 80), "<color=#bbbbbb>The stash is empty. Every won quest brings home gear. Equip it in HEROES.</color>", sSmall); return y + 90; }
            if (Btn(L(6, y, LW - 12, 62), "SALVAGE ALL COMMON GEAR", sBtnOff))
            {
                int n = 0;
                foreach (var it in list) if (it.rarity == 0) { Sim.Salvage(S, it); n++; }
                if (n > 0) { Toast("Salvaged " + n + " items for scrap."); Sfx.I.Play("hammer", 0.5f); S.Save(); }
                return y + 70;
            }
            y += 72;
            foreach (var it in list)
            {
                ItemCard(y, it);
                if (Btn(L(LW - 214, y + 10, 190, 46), "SELL " + Num.F(Gear.Value(S, it)), sBtnSmall)) { Sim.SellItem(S, it); Sfx.I.Play("coin", 0.6f); S.Save(); return y + 126; }
                if (Btn(L(LW - 214, y + 62, 190, 46), "SALVAGE +" + Gear.Scrap(it), sBtnOff)) { Sim.Salvage(S, it); Sfx.I.Play("hammer", 0.4f); S.Save(); return y + 126; }
                y += 126;
            }
            return y;
        }

        float SmithTab(float y)
        {
            if (S.smith <= 0)
            {
                Label(L(20, y, LW - 40, 100), "Build the blacksmith in TAVERN to upgrade your gear (+12% power and stronger bonuses per level) and, from level 2, reforge bonus stats.", sSmall);
                return y + 110;
            }
            Label(L(20, y, LW - 40, 60), "Upgrades up to <b>+" + Gear.MaxUp(S) + "</b>" + (S.smith >= 2 ? ", reforging rerolls bonus stats." : ". Reforging unlocks at blacksmith Lv 2.") + "  Salvage spare gear for scrap.", sSmall, new Color(1, 1, 1, 0.8f));
            y += 66;
            var list = new List<Item>(S.items);
            list.Sort((a, b) => (b.owner != 0).CompareTo(a.owner != 0) != 0 ? (b.owner != 0).CompareTo(a.owner != 0) : Gear.Score(b).CompareTo(Gear.Score(a)));
            foreach (var it in list)
            {
                ItemCard(y, it, 150);
                bool maxUp = it.up >= Gear.MaxUp(S);
                bool canUp = !maxUp && S.scrap >= Gear.UpScrap(it) && S.gold >= Gear.UpGold(S, it);
                string up = maxUp ? "MAX +" + it.up : "UPGRADE\n<size=" + F(17) + ">" + Num.F(Gear.UpGold(S, it)) + "g · " + Gear.UpScrap(it) + " scrap</size>";
                if (Btn(L(LW - 214, y + 8, 190, 66), up, canUp ? sBtnSmall : sBtnOff) && canUp) Bought(Sim.Upgrade(S, it), it.Title + "!");
                if (S.smith >= 2 && it.affix.Length > 0)
                {
                    bool canRe = S.scrap >= Gear.ReforgeScrap(it) && S.gold >= Gear.ReforgeGold(S, it);
                    if (Btn(L(LW - 214, y + 80, 190, 62), "REFORGE\n<size=" + F(17) + ">" + Num.F(Gear.ReforgeGold(S, it)) + "g · " + Gear.ReforgeScrap(it) + " scrap</size>", canRe ? sBtnSmall : sBtnOff) && canRe) Bought(Sim.Reforge(S, it));
                }
                y += 158;
            }
            if (list.Count == 0) { Label(L(20, y, LW - 40, 60), "<color=#bbbbbb>No gear yet.</color>", sSmall); y += 64; }
            return y;
        }

        float MerchantTab(float y)
        {
            if (!Sim.MerchantHere(S))
            {
                Label(L(20, y, LW - 40, 100), "The travelling merchant is on the road.\nNext visit in about <b>" + Num.Time(S.merchantNext - Clock.Now) + "</b>.", sSmall);
                return y + 110;
            }
            Label(L(20, y, LW - 40, 50), "<color=#FFD36B>The merchant leaves in " + Num.Time(S.merchantUntil - Clock.Now) + ".</color> Fine wares only, fair prices (mostly).", sSmall);
            y += 56;
            foreach (var it in S.shop.ToArray())
            {
                ItemCard(y, it);
                double p = Sim.ShopPrice(S, it);
                bool can = S.gold >= p && Gear.StashCount(S) < Gear.Cap(S);
                if (Btn(L(LW - 214, y + 24, 190, 70), "BUY\n<size=" + F(18) + ">" + Num.F(p) + "</size>", can ? sBtnSmall : sBtnOff) && can) Bought(Sim.BuyShop(S, it), "Bought " + it.name + "!");
                y += 126;
            }
            if (S.shop.Count == 0) { Label(L(20, y, LW - 40, 60), "Sold out!", sSmall); y += 64; }
            return y;
        }

        // ------------------------------------------------------------------ dialogs
        Rect Dialog(float h, out float y)
        {
            Dim(0.6f);
            y = Mathf.Max(TopInset + 10, (VH - h) / 2);
            var r = R(40, y, VW - 80, h);
            GUI.Box(r, GUIContent.none, sPanel);
            return r;
        }

        void SellDialog()
        {
            float h = 470;
            Dialog(h, out float y);
            Label(R(60, y + 20, VW - 120, 60), "Sell the tavern?", sMid, Pal.H("FFD36B"));
            var keep = Sim.BestHero(S);
            string txt = "Gold, rooms, upgrades, heroes and the stash are sold.\n\nYou gain <color=#FFD36B><b>+" + Sim.RepGain(S) + " Reputation</b></color> (total " + (S.rep + Sim.RepGain(S)) + ": +" + ((S.rep + Sim.RepGain(S)) * 10) + "% gold). Legends stay." +
                         (keep != null ? "\n<b>" + keep.Name + "</b> comes with you, gear and all." : "");
            Label(R(70, y + 90, VW - 140, 240), txt, sSmall);
            float bw = (VW - 140 - 20) / 2;
            if (Btn(R(70, y + h - 110, bw, 84), "CANCEL", sBtnOff)) confirmSell = false;
            if (Btn(R(90 + bw, y + h - 110, bw, 84), "SELL")) DoSell();
        }

        void WelcomeDialog()
        {
            float h = 470;
            Dialog(h, out float y);
            Label(R(60, y + 24, VW - 120, 60), "Welcome back!", sMid, Pal.H("FFD36B"));
            Label(R(70, y + 96, VW - 140, 60), "While you were away (" + Num.Time(welcomeSecs) + "), your tavern earned", sSmall);
            Label(R(60, y + 160, VW - 120, 90), Num.F(welcomeGold) + " gold", sBig, Pal.H("FFE7A3"));
            int back = S.active.FindAll(a => Sim.Done(a)).Count;
            if (back > 0) Label(R(70, y + 254, VW - 140, 60), back == 1 ? "A party has returned!" : back + " parties have returned!", sSmall, Pal.H("8CE07A"));
            if (Btn(R(VW / 2 - 170, y + h - 120, 340, 90), "WONDERFUL")) { welcome = false; Sfx.I.Play("coins", 0.6f); }
        }

        void EventDialog()
        {
            float h = 600;
            Dialog(h, out float y);
            Label(R(60, y + 24, VW - 120, 60), evt.title, sMid, Pal.H("FFD36B"));
            if (evt.result == null)
            {
                Label(R(70, y + 100, VW - 140, 200), evt.text, sSmall);
                bool canA = evt.canA();
                if (Btn(R(70, y + 320, VW - 140, 96), evt.a, canA ? sBtn : sBtnOff) && canA) { evt.result = evt.doA(); S.events++; Rank.Add(S, 20); Sfx.I.Play("coins", 0.5f); S.Save(); }
                if (Btn(R(70, y + 430, VW - 140, 96), evt.b, sBtnSmall)) { evt.result = evt.doB(); S.events++; Rank.Add(S, 20); S.Save(); }
            }
            else
            {
                Label(R(70, y + 110, VW - 140, 300), evt.result, sText);
                if (Btn(R(VW / 2 - 150, y + h - 120, 300, 90), "OK")) evt = null;
            }
        }

        void DungeonDialog()
        {
            var a = dungeonChoice;
            if (a == null || !S.active.Contains(a)) { dungeonChoice = null; return; }
            float h = 760;
            Dialog(h, out float y);
            Label(R(60, y + 20, VW - 120, 60), "Floor " + a.floor + " cleared!", sMid, Pal.H("8CE07A"));
            Label(R(60, y + 80, VW - 120, 40), Sim.Reg(S).dungeon, sSmall, Pal.H("C58CFF"));
            float ty = y + 130;
            if (lastFloor != null && lastFloor.items.Count > 0)
            {
                foreach (var it in lastFloor.items) { Label(R(60, ty, VW - 120, 36), "Found: " + Gear.Colored(it), sSmall); ty += 38; }
            }
            foreach (var l in lastFloor != null ? lastFloor.lines : new List<string>()) { Label(R(60, ty, VW - 120, 36), l, sSmall); ty += 38; }
            ty += 6;
            Label(R(60, ty, VW - 120, 100), "Loot so far: <color=#FFD36B><b>" + Num.F(a.pileGold) + " gold</b></color> and <b>" + a.pile.Count + "</b> items", sText);
            ty += 70;
            var party = new List<Hero>();
            foreach (int id in a.heroes) { var hh = S.HeroById(id); if (hh != null) party.Add(hh); }
            var next = Sim.FloorDef(S, a.floor + 1);
            var m = Skills.For(S, party);
            double ch = Sim.Chance(S, next, party, a.meal, m);
            bool danger = Sim.PartyPower(S, next, party, a.meal, m) < next.power;
            Label(R(60, ty, VW - 120, 110), "Floor " + (a.floor + 1) + ": power " + Num.F(next.power) + ", " + Num.Time(Sim.Seconds(next, m)) + "\nSuccess chance <b>" + Mathf.RoundToInt((float)ch * 100) + "%</b>" + (danger ? "  <color=#FF7A6B>Deadly!</color>" : "") + "\n<color=#bbbbbb>If it fails, half the loot is lost.</color>", sSmall);
            float bw = (VW - 140 - 20) / 2;
            if (Btn(R(70, y + h - 120, bw, 96), "GO DEEPER"))
            {
                Sim.Deeper(S, a);
                dungeonChoice = null; lastFloor = null;
                Sfx.I.Play("door", 0.6f);
                S.Save();
            }
            if (Btn(R(90 + bw, y + h - 120, bw, 96), "COME HOME", sBtnSel))
            {
                reveals.Enqueue(Sim.GoHome(S, a));
                dungeonChoice = null; lastFloor = null;
                S.Save();
            }
        }

        void RevealDialog()
        {
            var res = reveal;
            float h = Mathf.Min(VH - TopInset - 40, 820 + Mathf.Max(0, res.items.Count - 1) * 36);
            float y = Mathf.Max(TopInset + 20, (VH - h) / 2);
            Dim(Mathf.Clamp01(revealT * 3f) * 0.7f);
            float scale = 0.85f + 0.15f * Mathf.Clamp01(revealT * 4f);
            var pivot = new Vector2(UnityEngine.Screen.width / 2f, (y + h / 2) * ui);
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), pivot);
            GUI.Box(R(30, y, VW - 60, h), GUIContent.none, sPanel);

            float cx = VW / 2, cy = y + 130;
            float open = Mathf.Clamp01((revealT - 0.25f) * 3f);
            GUI.color = Pal.H("7A4E2D"); GUI.DrawTexture(R(cx - 90, cy, 180, 90), tCard);
            GUI.color = Pal.H("D9B35A"); GUI.DrawTexture(R(cx - 92, cy + 30, 184, 14), tWhite); GUI.DrawTexture(R(cx - 14, cy + 20, 28, 34), tWhite);
            if (open > 0.3f)
            {
                GUI.color = new Color(1f, 0.85f, 0.35f, open * (0.6f + 0.4f * Mathf.Sin(Time.time * 6)));
                GUI.DrawTexture(R(cx - 130 * open, cy - 70 * open, 260 * open, 120 * open), tRound);
            }
            var mm = GUI.matrix;
            GUIUtility.RotateAroundPivot(-35f * open, new Vector2((cx - 90) * ui, cy * ui));
            GUI.color = Pal.H("8A5A33"); GUI.DrawTexture(R(cx - 94, cy - 44, 188, 46), tCard);
            GUI.color = Pal.H("D9B35A"); GUI.DrawTexture(R(cx - 94, cy - 12, 188, 10), tWhite);
            GUI.matrix = mm;
            GUI.color = Color.white;

            string title = res.title ?? (res.success ? "VICTORY!" : "DEFEAT");
            Label(R(50, y + 16, VW - 100, 80), title, sBig, res.success ? Pal.H("FFD36B") : Pal.H("FF7A6B"));
            Label(R(50, y + 232, VW - 100, 40), res.quest.name, sText, new Color(1, 1, 1, 0.8f));

            float ty = y + 274;
            if (revealT > 0.6f)
            {
                float k = Mathf.Clamp01((revealT - 0.6f) * 1.5f);
                Label(R(50, ty, VW - 100, 56), "+" + Num.F(res.gold * k) + " gold", new GUIStyle(sMid) { fontSize = F(42) }, Pal.H("FFE7A3"));
                Label(R(50, ty + 52, VW - 100, 32), "+" + res.xp + " XP for each hero", sSmall);
            }
            ty += 92;
            if (revealT > 1.0f)
            {
                int shown = Mathf.Min(res.items.Count, Mathf.FloorToInt((revealT - 1.0f) * 4f));
                for (int i = 0; i < shown; i++) { Label(R(60, ty, VW - 120, 34), "<b>" + Gear.Colored(res.items[i]) + "</b>  <size=" + F(18) + "><color=#cccccc>" + Gear.SlotName[res.items[i].slot] + " · " + res.items[i].Power + " power</color></size>", sSmall); ty += 36; }
                if (res.items.Count > 0) ty += 6;
            }
            if (revealT > 1.3f)
            {
                Label(R(70, ty, VW - 140, 100), "<i>“" + res.story + "”</i>", sSmall, Pal.H("F1E6C8"));
                ty += 100;
                int show = Mathf.Min(res.lines.Count, Mathf.FloorToInt((revealT - 1.5f) * 3f));
                for (int i = 0; i < show && i < 6; i++) { Label(R(60, ty, VW - 120, 34), res.lines[i], sSmall); ty += 36; }
            }
            if (revealT > 0.9f && Btn(R(VW / 2 - 170, y + h - 112, 340, 88), res.success ? "COLLECT" : "CONTINUE")) { GUI.matrix = m; CloseReveal(); return; }
            GUI.matrix = m;

            if (!revealSfxPlayed && revealT > 0.5f)
            {
                revealSfxPlayed = true;
                Sfx.I.Play(res.success ? "win" : "lose", 0.8f);
                if (res.lines.Exists(l => l.Contains("reached level"))) Sfx.I.Play("level", 0.5f);
            }
        }

        bool revealSfxPlayed;
    }
}
