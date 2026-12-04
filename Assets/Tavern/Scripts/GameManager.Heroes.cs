using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>Heroes, recruiting, skills, gear, blacksmith and merchant screens.</summary>
    public partial class GameManager
    {
        // ------------------------------------------------------------------ heroes + recruits
        void HeroesScreen()
        {
            int built = 0;
            foreach (int t in S.rooms) if (t >= 0) built++;
            float y = BeginPanel("Heroes", S.heroes.Count + " heroes  ·  " + built + " guest rooms  ·  " + Mathf.Max(0, built - S.heroes.Count) + " free", "hero");

            int free = Sim.FreeRoom(S);
            y = Section(y, "At the door", "choose who gets a room");
            if (S.candidates.Count == 0) y += Txt(20, y, LW - 40, "Nobody yet. Adventurers drop by every couple of minutes.", sSmall) + 12;
            for (int i = 0; i < S.candidates.Count; i++)
            {
                var c = S.candidates[i];
                Card("cand" + c.id, y, "_", c.Name, new[]
                {
                    "<color=#" + ClassInfo.Hex(c.cls) + ">" + ClassInfo.Name(c.cls) + "</color> · Lv <b>" + c.level + "</b> · power " + Num.F(Sim.BasePower(S, c)),
                    c.quirk == Quirk.None ? "No quirk" : "<b>" + c.quirk + "</b>: " + QuirkInfo.Desc(c.quirk),
                    ClassInfo.Role(c.cls).Length > 0 ? "<color=#" + ClassInfo.Hex(c.cls) + ">" + ClassInfo.Role(c.cls) + "</color>" : null,
                }, 180, out float h);
                Portrait(c, L(10, y + h / 2 - 34, 68, 68));
                if (Btn(RightBtn(y, h, 170, 70), free >= 0 ? "Hire" : "No room", free >= 0 ? sBtnG : sBtnOff) && free >= 0)
                {
                    string nm = c.first;
                    if (Sim.Hire(S, i)) { Toast(nm + " moves into room " + (S.HeroById(c.id).room + 1) + "!"); Sfx.I.Play("bell", 0.6f); S.Save(); EndPanel(y); return; }
                }
                y += h + 10;
            }
            double rc = Sim.RerollCost(S);
            if (Btn(L(4, y, LW - 8, 66), "New faces at the door  ·  " + Num.F(rc) + " gold", S.gold >= rc ? sBtnDark : sBtnOff) && S.gold >= rc) Bought(Sim.Reroll(S));
            y += 78;
            if (free < 0 && S.candidates.Count > 0) y += Txt(20, y, LW - 40, "<color=#FF9A6B>All rooms are taken. Build a room or dismiss a hero to hire.</color>", sSmall) + 10;

            y = Section(y + 6, "Your heroes");
            if (S.heroes.Count > 0) y = AutoAllButton(y);
            if (S.heroes.Count == 0) y += Txt(20, y, LW - 40, "No heroes yet. Hire one at the door.", sSmall) + 12;
            foreach (var h in S.heroes)
            {
                bool pend = Skills.Pending(h) >= 0;
                bool maxed = h.level >= Sim.MaxLevel(S);
                string stat = h.status == 1 ? "On a quest" : h.status == 2 ? "<color=#FF9A6B>Wounded " + Num.Time(h.woundedUntil - Clock.Now) + "</color>" : h.status == 3 ? "Busy " + Num.Time(h.busyUntil - Clock.Now) : "<color=#9BE07A>At home</color>";
                int slots = 0; for (int s = 0; s < 3; s++) if (Gear.Equipped(S, h, (Slot)s) != null) slots++;
                Card("hero" + h.id, y, "_", h.Name, new[]
                {
                    "<color=#" + ClassInfo.Hex(h.cls) + ">" + ClassInfo.Name(h.cls) + "</color> · Lv <b>" + h.level + "</b> · power <b>" + Num.F(Sim.Power(h)) + "</b>",
                    stat + " · gear " + slots + "/3" + (h.pet >= 0 ? " · " + Pets.NameOf(h) : "") + (pend ? "  <color=#FFD36B><b>New skill!</b></color>" : ""),
                    BAR,
                }, 170, out float ch, pend ? sCardHi : sCard);
                Portrait(h, L(10, y + ch / 2 - 34, 68, 68));
                Bar(L(84, Slot("hero" + h.id, 0), LW - 300, 14), maxed ? 1 : h.xp / (float)Sim.XpNeed(h.level), cBlue);
                if (Btn(RightBtn(y, ch, 160, 70), "Open", pend ? sBtnG : sBtn)) { selHero = h.id; Open(Screen2.HeroDetail); EndPanel(y); return; }
                y += ch + 10;
            }
            if (S.fallen.Count > 0)
            {
                y = Section(y + 10, "Memorial Wall");
                bool rev = Wonders.CanRevive(S);
                if (Wonders.Lv(S, Wonders.Cathedral) >= Wonders.Stages)
                    y += Txt(24, y, LW - 48, rev ? "<color=#FFE08A>The Cathedral can bring one hero back today.</color>" : "<color=#C9B79A>The Cathedral can bring a hero back once a day" + (Sim.FreeRoom(S) < 0 ? " (needs a free room)" : "") + ".</color>", sSmall) + 8;
                for (int fi = 0; fi < S.fallen.Count; fi++)
                {
                    var f = S.fallen[fi];
                    float th = Txt(24, y, LW - (rev ? 230 : 48), "† <b>" + f.name + "</b>, " + f.cls + " Lv " + f.level + " — fell at " + f.quest, sSmall);
                    if (rev && Btn(L(LW - 200, y - 4, 190, 56), "Bring back", sBtnG))
                    {
                        var back = Wonders.Revive(S, fi);
                        if (back != null) { Toast(back.Name + " walks out of the Cathedral, alive!"); Sfx.I.Play("bell", 0.8f); S.Save(); break; }
                    }
                    y += Mathf.Max(th, rev ? 56 : 0) + 6;
                }
            }
            y = MentorsSection(y);
            y = FameSection(y);
            EndPanel(y);
        }

        void HeroDetailScreen()
        {
            var h = S.HeroById(selHero);
            if (h == null) { Open(Screen2.Heroes); return; }
            float y = BeginPanel(h.Name, ClassInfo.Name(h.cls) + " · Lv " + h.level + " · power " + Num.F(Sim.Power(h)) + (h.room >= 0 ? " · room " + (h.room + 1) : ""), ClassIcon(h.cls));

            if (selSlot >= 0) { y = ItemPicker(y, h); EndPanel(y); return; }
            if (pickHorse) { y = HorsePicker(y, h); EndPanel(y); return; }

            bool maxed = h.level >= Sim.MaxLevel(S);
            Card("hd_stats", y, "_", "Level " + h.level + (maxed ? " (max)" : ""), new[]
            {
                "XP " + (maxed ? "max" : h.xp + " / " + Sim.XpNeed(h.level)) + " · rests " + Mathf.RoundToInt(Sim.RestRate(S, h) * 60) + " XP/min at home",
                BAR,
                h.quirk == Quirk.None ? "No quirk" : "<b>" + h.quirk + "</b>: " + QuirkInfo.Desc(h.quirk),
                "Quests won " + h.wins + " of " + h.quests,
                ClassInfo.Role(h.cls).Length > 0 ? "<color=#" + ClassInfo.Hex(h.cls) + ">" + ClassInfo.Name(h.cls) + ": " + ClassInfo.Role(h.cls) + "</color>" : null,
                h.pet >= 0 ? "Pet: <b>" + Pets.NameOf(h) + "</b> <color=#9BE07A>" + Pets.DescOf(h) + "</color>  <color=#C9B79A>(" + Pets.Progress(h) + ")</color>" : "No pet yet. Heroes sometimes bring one home from a won quest.",
            }, 10, out float sh);
            Portrait(h, L(10, y + 14, 68, 68));
            Bar(L(84, Slot("hd_stats", 0), LW - 120, 14), maxed ? 1 : h.xp / (float)Sim.XpNeed(h.level), cBlue);
            y += sh + 12;

            // gear
            y = Section(y, "Gear", "level " + (h.level * 10) + " + gear " + Gear.GearPower(S, h) + " power");
            string[] slotIcon = { ClassIcon(h.cls), "hero", "star" };
            for (int sl = 0; sl < 3; sl++)
            {
                var it = Gear.Equipped(S, h, (Slot)sl);
                Card("slot" + sl, y, slotIcon[sl], it != null ? Gear.Colored(it) : "<color=#C9B79A>" + Gear.SlotName[sl] + ": empty</color>",
                    it != null ? new[] { Gear.SlotName[sl] + " · " + Gear.Stats(it) } : new[] { "Tap Equip to pick from the stash." }, 170, out float ch, null, it == null ? new Color(1, 1, 1, 0.4f) : (Color?)null, 86);
                if (Btn(RightBtn(y, ch, 160, 64), it != null ? "Change" : "Equip", sBtnDark)) { selSlot = sl; scroll = 0; }
                y += ch + 8;
            }
            for (int k = 0; k < Sets.Name.Length; k++)
            {
                int n = Sets.Count(S, h, k);
                if (n == 0) continue;
                y += Txt(22, y, LW - 44, "<color=#7FE0C8><b>" + Sets.Name[k] + "</b> " + n + "/3</color>   <color=" + (n >= 2 ? "#9BE07A" : "#8A7E74") + ">2: " + Sets.Two[k] + "</color>   <color=" + (n >= 3 ? "#9BE07A" : "#8A7E74") + ">3: " + Sets.Three[k] + "</color>", sSmall) + 6;
            }
            y = HorseRow(y, h);
            float bw = (LW - 18) / 2;
            if (Btn(L(4, y + 4, bw, 70), "Auto-equip best", sBtn))
            {
                Gear.AutoEquip(S, h);
                var hr = S.stable > 0 ? Stable.AutoRide(S, h) : null;
                if (hr != null) Toast(h.first + " now rides " + hr.name + " the " + Stable.Breed[hr.breed].ToLower() + ".");
                Sfx.I.Play("hammer", 0.4f); S.Save();
            }
            if (Btn(L(14 + bw, y + 4, bw, 70), "Take all off", sBtnDark)) { Gear.Unequip(S, h); S.Save(); }
            y += 88;

            // skills
            y = Section(y, "Skills");
            for (int t = 0; t < Skills.Levels.Length; t++)
            {
                var opts = Skills.All[(int)h.cls][t];
                var cur = Skills.Get(h, t);
                if (cur != null)
                {
                    Card("sk" + t, y, "check", "<color=#C9B79A>Lv " + Skills.Levels[t] + "</color>  " + cur.name, new[] { cur.desc }, 10, out float ch, null, null, 80);
                    y += ch + 8;
                }
                else if (h.level >= Skills.Levels[t])
                {
                    Card("skc" + t, y, "star", "<color=#FFD36B>Lv " + Skills.Levels[t] + ": choose a skill</color>", null, 10, out float ch, sCardHi, null, 230);
                    float cw = (LW - 60) / 2;
                    for (int k = 0; k < 2; k++)
                        if (Btn(L(22 + k * (cw + 16), y + 70, cw, 144), "<b>" + opts[k].name + "</b>\n<size=" + F(17) + ">" + opts[k].desc + "</size>", sBtn))
                        { Skills.Choose(h, t, k); Sfx.I.Play("level", 0.6f); S.Save(); }
                    y += ch + 8;
                }
                else
                {
                    y += Txt(24, y, LW - 48, "<color=#8A7E74>Lv " + Skills.Levels[t] + ":  " + opts[0].name + "  or  " + opts[1].name + "</color>", sSmall) + 8;
                }
            }

            // bonds
            var myBonds = S.bonds.FindAll(b => b.a == h.id || b.b == h.id);
            if (myBonds.Count > 0)
            {
                y = Section(y + 8, "Bonds", "with heroes in the same party");
                foreach (var b in myBonds)
                {
                    var other = S.HeroById(b.a == h.id ? b.b : b.a);
                    if (other == null) continue;
                    y += Txt(24, y, LW - 48, (b.rival ? "<color=#FF9A6B>" : b.married ? "<color=#FF8FB0>" : "<color=#9BE07A>") + "<b>" + Bonds.Label(b) + "</b></color> with <b>" + other.first + "</b> · " + Bonds.Effect(b), sSmall) + 6;
                    y = WeddingRow(y, h, b, other);
                }
            }

            // personal story + retirement
            y += 10;
            if (h.personal >= 3) y += Txt(10, y, LW - 20, "<color=#FFB347>" + Personal.Name(h) + ": complete.</color>", sSmall) + 10;
            else if (Personal.Available(h)) y += Txt(10, y, LW - 20, "<color=#FFB347><b>" + Personal.Name(h) + "</b>: \"" + Personal.StepName(h) + "\" is waiting on the Quest Board.</color>", sSmall) + 10;
            else y += Txt(10, y, LW - 20, "<color=#C9B79A>" + h.first + "'s own story (" + Personal.Name(h) + ") continues at level " + Personal.Levels[h.personal] + ".</color>", sSmall) + 10;
            y = SparRow(y, h);
            y = RetireRow(y, h);

            // dismiss
            y += 14;
            if (h.Home)
            {
                if (confirmDismiss != h.id) { if (Btn(L(4, y, LW - 8, 64), "Dismiss " + h.first, sBtnOff)) confirmDismiss = h.id; y += 76; }
                else
                {
                    y += Txt(20, y, LW - 40, "Send " + h.first + " away for good? Their gear goes to the stash.", sBody) + 10;
                    if (Btn(L(4, y, bw, 64), "Yes, dismiss", sBtnR)) { Gear.Unequip(S, h); Bonds.Forget(S, h.id); S.heroes.Remove(h); confirmDismiss = -1; S.Save(); Open(Screen2.Heroes); EndPanel(y); return; }
                    if (Btn(L(14 + bw, y, bw, 64), "Keep", sBtnDark)) confirmDismiss = -1;
                    y += 76;
                }
            }
            EndPanel(y);
        }

        float ItemPicker(float y, Hero h)
        {
            var cur = Gear.Equipped(S, h, (Slot)selSlot);
            Txt(14, y + 8, LW - 200, "Choose " + Gear.SlotName[selSlot].ToLower(), sHead);
            if (Btn(L(LW - 170, y, 160, 56), "Back", sBtnDark)) { selSlot = -1; scroll = 0; return y + 60; }
            y += 70;
            if (cur != null)
            {
                Card("worn", y, "check", "Worn: " + Gear.Colored(cur), new[] { Gear.Stats(cur) }, 180, out float ch);
                if (Btn(RightBtn(y, ch, 170, 64), "Take off", sBtnDark)) { cur.owner = 0; S.Save(); }
                y += ch + 10;
            }
            var list = S.items.FindAll(it => it.owner == 0 && it.slot == selSlot && Gear.Fits(it, h));
            list.Sort((a, b) => Gear.Score(b).CompareTo(Gear.Score(a)));
            if (list.Count == 0) y += Txt(20, y, LW - 40, "Nothing in the stash fits. Quests, bounties, the merchant and guest requests give gear." + (selSlot == 0 ? " Weapons are made for one class." : ""), sSmall) + 12;
            foreach (var it in list)
            {
                int diff = it.Power - (cur != null ? cur.Power : 0);
                Card("pick" + it.id, y, it.slot == 0 ? ClassIcon((HeroClass)it.cls) : it.slot == 1 ? "hero" : "star",
                    Gear.Colored(it) + "  " + (diff >= 0 ? "<color=#9BE07A>+" + diff + "</color>" : "<color=#FF8A70>" + diff + "</color>"), new[] { Gear.Stats(it) }, 180, out float ch);
                if (Btn(RightBtn(y, ch, 170, 66), "Equip", sBtnG)) { Gear.Equip(S, h, it); Sfx.I.Play("hammer", 0.4f); selSlot = -1; scroll = 0; S.Save(); return y + ch; }
                y += ch + 8;
            }
            return y;
        }

        // ------------------------------------------------------------------ gear: stash, blacksmith, merchant
        void GearScreen()
        {
            float y = BeginPanel("Gear", "Stash " + Gear.StashCount(S) + "/" + Gear.Cap(S) + "  ·  scrap " + S.scrap + "  ·  blacksmith " + (S.smith > 0 ? "Lv " + S.smith : "not built"), "gear");
            string[] tabs = { "Stash", "Blacksmith", Sim.MerchantHere(S) ? "Merchant ★" : "Merchant", "Bazaar" };
            float tw = (LW - 38) / 4;
            for (int t = 0; t < 4; t++)
                if (Btn(L(4 + t * (tw + 10), y, tw, 60), tabs[t], gearTab == t ? sTabOn : sTabOff)) { gearTab = t; scroll = 0; }
            y += 76;
            if (gearTab == 0) y = StashTab(y);
            else if (gearTab == 1) y = SmithTab(y);
            else if (gearTab == 2) y = MerchantTab(y);
            else y = BazaarTab(y);
            EndPanel(y);
        }

        string OwnerName(Item it)
        {
            if (it.owner == 0) return null;
            var h = S.HeroById(it.owner);
            return h != null ? h.first : null;
        }

        float ItemCard(string key, float y, Item it, float rightW, out float h)
        {
            string who = OwnerName(it);
            string kind = Gear.SlotName[it.slot] + (it.slot == 0 ? " · " + ClassInfo.Name((HeroClass)it.cls) : "") + " · " + Gear.RarityName[it.rarity] + (who != null ? " · worn by <b>" + who + "</b>" : "");
            string ic = it.slot == 0 ? ClassIcon((HeroClass)it.cls) : it.slot == 1 ? "hero" : "star";
            string lvl = "<color=#C9B79A>Upgrade <b>+" + it.up + "</b> of +" + Mathf.Max(Gear.MaxUp(S), it.up) + (Gear.MaxUp(S) < Gear.MaxUpEver ? " now · +" + Gear.MaxUpEver + " with a Lv " + Sim.MaxSmith + " blacksmith" : " (max)") + "</color>";
            return Card(key, y, ic, Gear.Colored(it), new[] { kind, Gear.Stats(it), lvl }, rightW, out h, null, null, 110);
        }

        float StashTab(float y)
        {
            var list = S.items.FindAll(it => it.owner == 0);
            list.Sort((a, b) => b.rarity != a.rarity ? b.rarity.CompareTo(a.rarity) : b.Power.CompareTo(a.Power));
            if (S.heroes.Count > 0) y = AutoAllButton(y);
            if (list.Count == 0) return y + Txt(20, y, LW - 40, "The stash is empty. Every won quest brings gear home. Equip it on your heroes.", sSmall) + 12;
            if (Btn(L(4, y, LW - 8, 62), "Salvage all common gear", sBtnDark))
            {
                int n = 0;
                foreach (var it in list) if (it.rarity == 0) { Sim.Salvage(S, it); n++; }
                if (n > 0) { Toast("Salvaged " + n + " items for scrap."); Sfx.I.Play("hammer", 0.5f); S.Save(); }
                return y + 72;
            }
            y += 76;
            foreach (var it in list)
            {
                ItemCard("st" + it.id, y, it, 196, out float h);
                if (Btn(RightBtn(y, h, 186, 52, 0, 2), "Sell " + Num.F(Gear.Value(S, it)), sBtnSmall)) { Sim.SellItem(S, it); Sfx.I.Play("coin", 0.6f); S.Save(); return y + h; }
                if (Btn(RightBtn(y, h, 186, 52, 1, 2), "Salvage +" + Gear.Scrap(it), sBtnDark)) { Sim.Salvage(S, it); Sfx.I.Play("hammer", 0.4f); S.Save(); return y + h; }
                y += h + 8;
            }
            return y;
        }

        float SmithTab(float y)
        {
            if (S.smith <= 0)
                return y + Txt(20, y, LW - 40, "Build the blacksmith in Tavern to upgrade your gear (+12% power and stronger bonuses per level) and, from level 2, reforge bonus stats.", sBody) + 12;
            y += Txt(20, y, LW - 40, "Your blacksmith (Lv " + S.smith + ") upgrades gear up to <b>+" + Gear.MaxUp(S) + "</b>. Each blacksmith level adds +2, up to <b>+" + Gear.MaxUpEver + "</b> at Lv " + Sim.MaxSmith + ". Every upgrade gives +12% power and stronger bonus stats." + (S.smith >= 2 ? " Reforging rerolls bonus stats." : " Reforging unlocks at blacksmith Lv 2.") + " Rarity goes Common, Uncommon, Rare, Epic, Legendary, <color=#FF4D6D>Mythic</color>.", sSmall) + 12;
            var list = new List<Item>(S.items);
            list.Sort((a, b) => (b.owner != 0) != (a.owner != 0) ? (b.owner != 0 ? 1 : -1) : Gear.Score(b).CompareTo(Gear.Score(a)));
            foreach (var it in list)
            {
                ItemCard("sm" + it.id, y, it, 196, out float h);
                bool reforge = S.smith >= 2 && it.affix.Length > 0;
                int cnt = reforge ? 2 : 1;
                bool maxUp = it.up >= Gear.MaxUp(S);
                bool canUp = !maxUp && S.scrap >= Gear.UpScrap(it) && S.gold >= Gear.UpGold(S, it);
                string up = maxUp ? "Max +" + it.up : "Upgrade\n<size=" + F(15) + ">" + Num.F(Gear.UpGold(S, it)) + "g · " + Gear.UpScrap(it) + " scrap</size>";
                if (Btn(RightBtn(y, h, 186, 60, 0, cnt), up, canUp ? sBtnSmall : sBtnOff) && canUp) Bought(Sim.Upgrade(S, it), it.Title + "!");
                if (reforge)
                {
                    bool canRe = S.scrap >= Gear.ReforgeScrap(it) && S.gold >= Gear.ReforgeGold(S, it);
                    if (Btn(RightBtn(y, h, 186, 60, 1, 2), "Reforge\n<size=" + F(15) + ">" + Num.F(Gear.ReforgeGold(S, it)) + "g · " + Gear.ReforgeScrap(it) + " scrap</size>", canRe ? sBtnDark : sBtnOff) && canRe) Bought(Sim.Reforge(S, it));
                }
                y += h + 8;
            }
            if (list.Count == 0) y += Txt(20, y, LW - 40, "No gear yet.", sSmall) + 12;
            return y;
        }

        float MerchantTab(float y)
        {
            if (!Sim.MerchantHere(S))
                return y + Txt(20, y, LW - 40, "The travelling merchant is on the road.\nNext visit in about <b>" + Num.Time(S.merchantNext - Clock.Now) + "</b>.", sBody) + 12;
            y += Txt(20, y, LW - 40, "<color=#FFD36B>The merchant leaves in " + Num.Time(S.merchantUntil - Clock.Now) + ".</color> Fine wares only, fair prices (mostly).", sBody) + 12;
            foreach (var it in S.shop.ToArray())
            {
                ItemCard("sh" + it.id, y, it, 196, out float h);
                double p = Sim.ShopPrice(S, it);
                bool can = S.gold >= p && Gear.StashCount(S) < Gear.Cap(S);
                var r = RightBtn(y, h, 186, 72);
                if (PriceBtn(r, p, can)) Bought(Sim.BuyShop(S, it), "Bought " + it.name + "!");
                y += h + 8;
            }
            if (S.shop.Count == 0) y += Txt(20, y, LW - 40, "Sold out!", sBody) + 12;
            return y;
        }
    }
}
