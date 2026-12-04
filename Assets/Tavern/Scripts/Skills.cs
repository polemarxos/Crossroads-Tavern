using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>A passive skill. Values are fractions (0.1 = 10%).</summary>
    public class SkillDef
    {
        public string name, desc;
        public float power;        // this hero's power
        public float party;        // whole party's power
        public float success;      // added success chance
        public float guard;        // party death risk reduction
        public float self;         // own death risk change (+ is riskier)
        public float heal;         // party wound time reduction
        public float xp, gold, time, loot;
        public int rarity;         // loot rarity boost
    }

    /// <summary>Everything that modifies a quest for one party: skills, gear affixes, legends.</summary>
    public class Mods
    {
        public float partyPower, success, deathMul = 1, healMul = 1, xp, gold, time, loot;
        public int rarity;
        public readonly Dictionary<int, float> heroPower = new Dictionary<int, float>();
        public readonly Dictionary<int, float> selfRisk = new Dictionary<int, float>();
    }

    public static class Skills
    {
        public static readonly int[] Levels = { 5, 10, 15, 20, 25 };

        // [class][tier][choice]
        public static readonly SkillDef[][][] All =
        {
            new[] // Warrior
            {
                new[] { new SkillDef { name = "Shield Wall", desc = "Party death risk -30%", guard = 0.3f }, new SkillDef { name = "Cleave", desc = "+15% own power", power = 0.15f } },
                new[] { new SkillDef { name = "Taunt", desc = "Party wounds heal 50% faster", heal = 0.5f }, new SkillDef { name = "Berserk", desc = "+30% own power, but riskier for them", power = 0.3f, self = 0.5f } },
                new[] { new SkillDef { name = "Drill Sergeant", desc = "+20% XP for the party", xp = 0.2f }, new SkillDef { name = "Iron Will", desc = "Never dies on a quest", self = -1f } },
                new[] { new SkillDef { name = "Warlord", desc = "+10% party power", party = 0.1f }, new SkillDef { name = "Bounty Hunter", desc = "+25% quest gold", gold = 0.25f } },
                new[] { new SkillDef { name = "Living Legend", desc = "+40% own power", power = 0.4f }, new SkillDef { name = "Champion", desc = "+8% success, -20% party death risk", success = 0.08f, guard = 0.2f } },
            },
            new[] // Ranger
            {
                new[] { new SkillDef { name = "Tracker", desc = "Quests 12% faster", time = 0.12f }, new SkillDef { name = "Sharpshooter", desc = "+15% own power", power = 0.15f } },
                new[] { new SkillDef { name = "Scavenger", desc = "+35% chance of extra loot", loot = 0.35f }, new SkillDef { name = "Ambush", desc = "+7% success", success = 0.07f } },
                new[] { new SkillDef { name = "Pathfinder", desc = "Quests 18% faster", time = 0.18f }, new SkillDef { name = "Hunter", desc = "+25% quest gold", gold = 0.25f } },
                new[] { new SkillDef { name = "Treasure Sense", desc = "Better loot rarity", rarity = 1, loot = 0.15f }, new SkillDef { name = "Eagle Eye", desc = "+25% own power, +5% success", power = 0.25f, success = 0.05f } },
                new[] { new SkillDef { name = "Ranger Lord", desc = "+12% party power", party = 0.12f }, new SkillDef { name = "Wind Runner", desc = "Quests 25% faster", time = 0.25f } },
            },
            new[] // Mage
            {
                new[] { new SkillDef { name = "Healer", desc = "Party wounds heal 50% faster", heal = 0.5f }, new SkillDef { name = "Fireball", desc = "+15% own power", power = 0.15f } },
                new[] { new SkillDef { name = "Ward", desc = "Party death risk -35%", guard = 0.35f }, new SkillDef { name = "Arcane Study", desc = "+25% XP for the party", xp = 0.25f } },
                new[] { new SkillDef { name = "Enchanter", desc = "Better loot rarity", rarity = 1 }, new SkillDef { name = "Mana Surge", desc = "+25% own power", power = 0.25f } },
                new[] { new SkillDef { name = "Blessing", desc = "+10% success", success = 0.1f }, new SkillDef { name = "Alchemist", desc = "+30% quest gold", gold = 0.3f } },
                new[] { new SkillDef { name = "Archmage", desc = "+15% party power", party = 0.15f }, new SkillDef { name = "Fortune Seer", desc = "Better loot, +20% extra loot", rarity = 1, loot = 0.2f } },
            },
            new[] // Cleric
            {
                new[] { new SkillDef { name = "Mending", desc = "Party wounds heal 50% faster", heal = 0.5f }, new SkillDef { name = "Smite", desc = "+15% own power", power = 0.15f } },
                new[] { new SkillDef { name = "Sanctuary", desc = "Party death risk -35%", guard = 0.35f }, new SkillDef { name = "Prayer", desc = "+7% success", success = 0.07f } },
                new[] { new SkillDef { name = "Sermon", desc = "+25% XP for the party", xp = 0.25f }, new SkillDef { name = "Holy Light", desc = "+25% own power", power = 0.25f } },
                new[] { new SkillDef { name = "Aura of Courage", desc = "+10% party power", party = 0.1f }, new SkillDef { name = "Tithe", desc = "+25% quest gold", gold = 0.25f } },
                new[] { new SkillDef { name = "Saint", desc = "Party death risk -40%, +5% success", guard = 0.4f, success = 0.05f }, new SkillDef { name = "Avatar of Dawn", desc = "+40% own power", power = 0.4f } },
            },
            new[] // Rogue
            {
                new[] { new SkillDef { name = "Pickpocket", desc = "+20% quest gold", gold = 0.2f }, new SkillDef { name = "Backstab", desc = "+15% own power", power = 0.15f } },
                new[] { new SkillDef { name = "Lockpick", desc = "+35% chance of extra loot", loot = 0.35f }, new SkillDef { name = "Shadowstep", desc = "Quests 12% faster", time = 0.12f } },
                new[] { new SkillDef { name = "Fence", desc = "+30% quest gold", gold = 0.3f }, new SkillDef { name = "Poisoned Blades", desc = "+25% own power, but riskier for them", power = 0.25f, self = 0.3f } },
                new[] { new SkillDef { name = "Treasure Hunter", desc = "Better loot rarity", rarity = 1, loot = 0.15f }, new SkillDef { name = "Ambusher", desc = "+8% success", success = 0.08f } },
                new[] { new SkillDef { name = "Master Thief", desc = "Better loot, +40% quest gold", rarity = 1, gold = 0.4f }, new SkillDef { name = "Assassin", desc = "+45% own power", power = 0.45f } },
            },
        };

        public static SkillDef Get(Hero h, int tier) => h.skills != null && tier < h.skills.Length && h.skills[tier] >= 0 ? All[(int)h.cls][tier][h.skills[tier]] : null;

        /// <summary>The first skill tier the hero has reached but not chosen yet, or -1.</summary>
        public static int Pending(Hero h)
        {
            for (int t = 0; t < Levels.Length; t++)
                if (h.level >= Levels[t] && (h.skills == null || h.skills[t] < 0)) return t;
            return -1;
        }

        public static void Choose(Hero h, int tier, int pick)
        {
            if (h.skills == null || h.skills.Length != Levels.Length) { h.skills = new[] { -1, -1, -1, -1, -1 }; }
            if (h.level >= Levels[tier] && h.skills[tier] < 0) h.skills[tier] = pick;
        }

        public static Mods For(State s, List<Hero> party)
        {
            var m = new Mods();
            float guardKeep = 1f, healKeep = 1f;
            foreach (var h in party)
            {
                // class gifts: clerics protect and heal, rogues find more gold and loot
                if (h.cls == HeroClass.Cleric) { guardKeep *= 0.75f; healKeep *= 0.7f; }
                if (h.cls == HeroClass.Rogue) { m.gold += 0.15f; m.loot += 0.1f; }
                float own = Gear.AffixSum(s, h, Affix.Might) / 100f, self = 0f;
                for (int t = 0; t < Levels.Length; t++)
                {
                    var k = Get(h, t);
                    if (k == null) continue;
                    own += k.power; self += k.self;
                    m.partyPower += k.party; m.success += k.success; m.xp += k.xp; m.gold += k.gold; m.time += k.time; m.loot += k.loot; m.rarity += k.rarity;
                    guardKeep *= 1f - k.guard; healKeep *= 1f - k.heal;
                }
                m.heroPower[h.id] = own;
                float guardItem = Mathf.Min(0.8f, Gear.AffixSum(s, h, Affix.Guard) / 100f);
                m.selfRisk[h.id] = self <= -1f ? 0f : (1f + self) * (1f - guardItem);
                m.success += Gear.AffixSum(s, h, Affix.Luck) / 100f;
                m.gold += Gear.AffixSum(s, h, Affix.Fortune) / 100f;
                m.xp += Gear.AffixSum(s, h, Affix.Wisdom) / 100f;
                m.time += Gear.AffixSum(s, h, Affix.Swift) / 100f;
            }
            foreach (var h in party)
            {
                Sets.Apply(s, h, m);
                float own = m.heroPower.TryGetValue(h.id, out var o) ? o : 0f;
                float pk = Pets.StageMul(h.petStage);
                switch (h.pet)
                {
                    case 0: own += 0.08f * pk; break;
                    case 1: m.gold += 0.1f * pk; break;
                    case 2: m.success += 0.03f * pk; break;
                    case 3: m.xp += 0.15f * pk; break;
                    case 4: m.loot += 0.15f * pk; break;
                    case 5: own += 0.1f * pk; m.success += 0.05f * pk; break;
                }
                m.heroPower[h.id] = own;
            }
            Bonds.Apply(s, party, m);
            Stable.Apply(s, party, m);
            m.xp += Mentors.Xp(s);
            m.gold += Bestiary.Gold(s);
            m.partyPower += Festival.Power(s) + Treasury.Power(s) + Wonders.Power(s) + Rank.Power(s);
            m.xp += Rank.Xp(s);
            m.partyPower += Fame.Power(s);
            m.deathMul *= Wonders.DeathMul(s);
            m.healMul *= Wonders.HealMul(s);
            m.xp += Wonders.Xp(s);
            m.time += Treasury.Speed(s);
            m.loot += Treasury.Loot(s);
            m.gold += (float)(Treasury.GoldMul(s) - 1.0);
            foreach (var h in party) m.heroPower[h.id] = (m.heroPower.TryGetValue(h.id, out var mp) ? mp : 0) + Mentors.ClassPower(s, h.cls);
            m.success += Staff.Success(s);
            m.time -= Weather.QuestSlow(Weather.Now(s));
            m.success += Decor.Sum(s, d => d.success);
            m.partyPower += Decor.Sum(s, d => d.power);
            m.xp += Decor.Sum(s, d => d.xp);
            m.time += Decor.Sum(s, d => d.time) + Rank.QuestSpeed(s);
            guardKeep *= 1f - Decor.Sum(s, d => d.death);
            m.deathMul *= guardKeep;
            m.healMul = healKeep;
            m.time = Mathf.Clamp(m.time, -0.3f, 0.6f);
            // legends composed by the bard
            m.success += Legends.Success(s);
            m.gold += (float)Legends.Gold(s);
            return m;
        }
    }
}
