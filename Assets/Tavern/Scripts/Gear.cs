using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    public enum Slot { Weapon = 0, Armor = 1, Trinket = 2 }
    public enum Affix { Luck = 0, Fortune = 1, Wisdom = 2, Guard = 3, Swift = 4, Might = 5 }

    [Serializable]
    public class Item
    {
        public int id;
        public int slot;            // Slot
        public int cls = -1;        // weapons belong to one class, armour and trinkets fit everyone
        public int rarity;          // 0 common .. 4 legendary
        public int power;           // base power
        public int up;              // blacksmith upgrades (+12% power each)
        public int[] affix = new int[0];
        public int[] val = new int[0];
        public string name = "";
        public int set = -1;        // gear set (Sets), -1 = none
        public int owner;           // hero id wearing it, 0 = in the stash

        public Slot S => (Slot)slot;
        public int Power => Mathf.RoundToInt(power * (1f + 0.12f * up));
        public int Get(Affix a)
        {
            int v = 0;
            for (int i = 0; i < affix.Length; i++) if (affix[i] == (int)a) v += Mathf.RoundToInt(val[i] * (1f + 0.08f * up));
            return v;
        }
        public string Title => name + (up > 0 ? " +" + up : "");
    }

    public static class Gear
    {
        public static readonly string[] RarityName = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" };
        public static readonly string[] RarityHex = { "D8D8D8", "8CE07A", "6FB7FF", "C58CFF", "FFB347", "FF4D6D" };
        public static readonly float[] RarityMul = { 1f, 1.2f, 1.45f, 1.75f, 2.2f, 2.9f };
        static readonly int[] AffixCount = { 0, 1, 1, 2, 3, 4 };
        public static readonly string[] SlotName = { "Weapon", "Armor", "Trinket" };

        static readonly string[][] Weapons =
        {
            new[] { "Rusty Sword", "Iron Axe", "Steel Longsword", "Knight's Mace", "Runed Greatsword", "Dragonbone Blade", "Sunforged Claymore", "Worldsplitter" },
            new[] { "Hunting Bow", "Yew Longbow", "Elven Bow", "Thornshot Bow", "Windstring Bow", "Starfall Bow", "Phoenix Recurve", "Moonpiercer" },
            new[] { "Oak Wand", "Ember Staff", "Crystal Rod", "Moonsilver Staff", "Staff of Tides", "Archmage's Focus", "Voidglass Scepter", "Staff of Eternity" },
            new[] { "Wooden Mace", "Iron Flail", "Blessed Hammer", "Sun Mace", "Relic Hammer", "Saint's Morningstar", "Dawnbringer", "Hammer of the Heavens" },
            new[] { "Rusty Dagger", "Twin Knives", "Stiletto", "Shadow Dirk", "Venom Fang", "Nightblade", "Whisperfang", "Kingslayer" },
        };
        static readonly string[] Armors = { "Padded Vest", "Leather Armor", "Chain Mail", "Scale Armor", "Plate Armor", "Mithril Hauberk", "Dragonscale Mail", "Celestial Plate" };
        static readonly string[] Trinkets = { "Lucky Coin", "Bone Charm", "Silver Ring", "Amulet of Dawn", "Phoenix Feather", "Star Sapphire", "Crown Shard", "Heart of the Mountain" };
        static readonly string[] Suffix = { "of Luck", "of Fortune", "of Wisdom", "of Warding", "of Haste", "of Might" };

        public static string AffixText(Affix a, int v)
        {
            switch (a)
            {
                case Affix.Luck: return "+" + v + "% success";
                case Affix.Fortune: return "+" + v + "% quest gold";
                case Affix.Wisdom: return "+" + v + "% XP";
                case Affix.Guard: return "-" + v + "% death risk";
                case Affix.Swift: return "-" + v + "% quest time";
                default: return "+" + v + "% hero power";
            }
        }

        static readonly int[] AffixMax = { 6, 20, 25, 30, 10, 10 };

        public static int RollRarity(System.Random r, int boost)
        {
            double x = r.NextDouble();
            // boost shifts the odds upwards (bosses, feasts, skills, bounties)
            double[] w = { 60, 26, 10, 3.4, 0.6 };
            for (int i = 0; i < boost; i++) { w[0] *= 0.6; w[4] *= 1.8; w[3] *= 1.5; w[2] *= 1.25; }
            double sum = 0; foreach (var d in w) sum += d;
            x *= sum;
            for (int i = 0; i < w.Length; i++) { if (x < w[i]) return i; x -= w[i]; }
            return 0;
        }

        /// <summary>A random drop for a quest of the given power.</summary>
        public static Item Make(State s, double questPower, System.Random r, int rarityBoost, int forceRarity = -1, int preferClass = -1)
        {
            var it = new Item { id = s.nextItem++ };
            double sr = r.NextDouble();
            it.slot = sr < 0.42 ? 0 : sr < 0.77 ? 1 : 2;
            it.rarity = forceRarity >= 0 ? forceRarity : RollRarity(r, rarityBoost);
            if (it.S == Slot.Weapon) it.cls = preferClass >= 0 && r.NextDouble() < 0.6 ? preferClass : r.Next(ClassInfo.Count);
            float slotMul = it.S == Slot.Weapon ? 1f : it.S == Slot.Armor ? 0.8f : 0.5f;
            it.power = Mathf.Max(2, Mathf.RoundToInt((float)(questPower * (0.035 + r.NextDouble() * 0.04)) * RarityMul[it.rarity] * slotMul));
            Roll(it, r);
            Name(it, questPower);
            if ((it.rarity >= 3 && r.NextDouble() < 0.3) || (it.rarity == 2 && r.NextDouble() < 0.1))
            {
                it.set = r.Next(Sets.Name.Length);
                it.name = Sets.Name[it.set] + " " + it.name.Split(new[] { " of " }, StringSplitOptions.None)[0];
            }
            return it;
        }

        public static void Roll(Item it, System.Random r)
        {
            int n = AffixCount[it.rarity];
            if (it.S == Slot.Trinket) n = Mathf.Max(1, n + 1);
            var used = new List<int>();
            it.affix = new int[n];
            it.val = new int[n];
            for (int i = 0; i < n; i++)
            {
                int a;
                do a = r.Next(6); while (used.Contains(a) && used.Count < 6);
                used.Add(a);
                it.affix[i] = a;
                float q = 0.35f + 0.65f * (float)r.NextDouble();
                it.val[i] = Mathf.Max(1, Mathf.RoundToInt(AffixMax[a] * q * (0.5f + it.rarity * 0.25f)));
            }
        }

        static void Name(Item it, double questPower)
        {
            int tier = Mathf.Clamp(Mathf.FloorToInt(Mathf.Log((float)Math.Max(10, questPower) / 10f, 3.2f)), 0, 7);
            string b = it.S == Slot.Weapon ? Weapons[it.cls][tier] : it.S == Slot.Armor ? Armors[tier] : Trinkets[tier];
            it.name = it.affix.Length > 0 && it.rarity >= 2 ? b + " " + Suffix[it.affix[0]] : b;
        }

        public static string Colored(Item it) => "<color=#" + RarityHex[it.rarity] + ">" + it.Title + "</color>";

        public static string Stats(Item it)
        {
            var parts = new List<string> { "<b>" + it.Power + "</b> power" };
            if (it.set >= 0) parts.Add("<color=#7FE0C8>" + Sets.Name[it.set] + " set</color>");
            for (int i = 0; i < it.affix.Length; i++) parts.Add(AffixText((Affix)it.affix[i], Mathf.RoundToInt(it.val[i] * (1f + 0.08f * it.up))));
            return string.Join(" · ", parts);
        }

        public static bool Fits(Item it, Hero h) => it.S != Slot.Weapon || it.cls == (int)h.cls;

        // ---- economy ----
        public static double Value(State s, Item it) => Math.Floor(it.Power * 6 * Math.Pow(1 + it.rarity, 1.5) * (1 + 0.5 * it.up));
        public static int Scrap(Item it) => (1 + it.rarity) * (1 + it.rarity) + it.up;
        public static int MaxUp(State s) => s.smith * 2;
        public static int MaxUpEver => Sim.MaxSmith * 2;
        public static double UpGold(State s, Item it) => Math.Floor(Value(s, it) * 0.5 * Math.Pow(it.up + 1, 1.4) + 20);
        public static int UpScrap(Item it) => 2 * (it.up + 1) * (1 + it.rarity);
        public static double ReforgeGold(State s, Item it) => Math.Floor(Value(s, it) * 0.8 + 50);
        public static int ReforgeScrap(Item it) => 4 * (1 + it.rarity) * (1 + it.rarity);
        public static int Cap(State s) => 40 + Rank.ExtraStash(s);

        public static Item Equipped(State s, Hero h, Slot slot)
        {
            foreach (var it in s.items) if (it.owner == h.id && it.slot == (int)slot) return it;
            return null;
        }

        public static int GearPower(State s, Hero h)
        {
            int p = 0;
            foreach (var it in s.items) if (it.owner == h.id) p += it.Power;
            return p;
        }

        public static int AffixSum(State s, Hero h, Affix a)
        {
            int v = 0;
            foreach (var it in s.items) if (it.owner == h.id) v += it.Get(a);
            return v;
        }

        public static void Equip(State s, Hero h, Item it)
        {
            if (!Fits(it, h)) return;
            var cur = Equipped(s, h, it.S);
            if (cur != null) cur.owner = 0;
            it.owner = h.id;
            if (it.set >= 0 && Sets.Count(s, h, it.set) == 3) s.st.setsDone++;
        }

        /// <summary>Score used by auto-equip: power plus a little for affixes.</summary>
        public static float Score(Item it) => it.Power * (1f + 0.04f * it.affix.Length + 0.05f * it.rarity);

        public static void AutoEquip(State s, Hero h)
        {
            for (int sl = 0; sl < 3; sl++)
            {
                Item best = Equipped(s, h, (Slot)sl);
                foreach (var it in s.items)
                    if (it.owner == 0 && it.slot == sl && Fits(it, h) && (best == null || Score(it) > Score(best))) best = it;
                if (best != null && best.owner == 0) Equip(s, h, best);
            }
        }

        /// <summary>
        /// Re-gears every hero at home: their gear goes back to the stash, then the strongest hero picks first.
        /// Heroes on a quest keep what they wear. Free horses go to the strongest riders without a better one.
        /// Returns how many items changed hands.
        /// </summary>
        public static int AutoEquipAll(State s)
        {
            var home = s.heroes.FindAll(h => h.Home);
            home.Sort((a, b) => Sim.BasePower(s, b).CompareTo(Sim.BasePower(s, a)));
            var before = new Dictionary<int, int>();
            foreach (var it in s.items) before[it.id] = it.owner;
            foreach (var h in home) Unequip(s, h);
            foreach (var h in home) AutoEquip(s, h);
            if (s.stable > 0) foreach (var h in home) Stable.AutoRide(s, h);
            int changed = 0;
            foreach (var it in s.items) if (before.TryGetValue(it.id, out int o) && o != it.owner) changed++;
            return changed;
        }

        public static int StashCount(State s)
        {
            int n = 0;
            foreach (var it in s.items) if (it.owner == 0) n++;
            return n;
        }

        /// <summary>Adds a drop to the stash; when the stash is full the item is salvaged for scrap instead.</summary>
        public static bool Add(State s, Item it)
        {
            if (StashCount(s) >= Cap(s)) { s.scrap += Scrap(it); return false; }
            s.items.Add(it);
            return true;
        }

        public static void Unequip(State s, Hero h) { foreach (var it in s.items) if (it.owner == h.id) it.owner = 0; }
    }
}
