using UnityEngine;

namespace Tavern
{
    public enum HeroClass { Warrior = 0, Ranger = 1, Mage = 2 }

    public enum Quirk { None = 0, Brave = 1, Lucky = 2, Greedy = 3, Clumsy = 4, Bookish = 5, Hardy = 6 }

    public static class ClassInfo
    {
        public static string Name(HeroClass c) => c == HeroClass.Warrior ? "Warrior" : c == HeroClass.Ranger ? "Ranger" : "Mage";
        public static string Letter(HeroClass c) => c == HeroClass.Warrior ? "W" : c == HeroClass.Ranger ? "R" : "M";
        public static Color Col(HeroClass c) => c == HeroClass.Warrior ? Pal.H("C8483A") : c == HeroClass.Ranger ? Pal.H("4E9A3E") : Pal.H("5B5FD6");
        public static string Hex(HeroClass c) => c == HeroClass.Warrior ? "FF7A6B" : c == HeroClass.Ranger ? "8EE07A" : "A9ACFF";
    }

    public static class QuirkInfo
    {
        public static string Name(Quirk q) => q.ToString();
        public static string Desc(Quirk q)
        {
            switch (q)
            {
                case Quirk.Brave: return "Half the risk of dying";
                case Quirk.Lucky: return "+6% quest success";
                case Quirk.Greedy: return "+15% quest gold";
                case Quirk.Clumsy: return "-5% success, +30% XP";
                case Quirk.Bookish: return "+50% XP";
                case Quirk.Hardy: return "Recovers from wounds twice as fast";
                default: return "";
            }
        }
    }

    public class RoomTier
    {
        public string name;
        public int minLvl, maxLvl;
        public double rent;      // gold per second while a hero lives here
        public double cost;      // cost to upgrade INTO this tier (multiplied by the slot factor)
        public float restXp;     // XP per second for a hero resting here
        public static readonly RoomTier[] All =
        {
            new RoomTier { name = "Straw Cot",   minLvl = 1,  maxLvl = 3,  rent = 0.3,  cost = 0, restXp = 0.05f },
            new RoomTier { name = "Plain Room",  minLvl = 3,  maxLvl = 8,  rent = 1.5,  cost = 400, restXp = 0.25f },
            new RoomTier { name = "Cozy Room",   minLvl = 7,  maxLvl = 15, rent = 8,    cost = 6000, restXp = 1f },
            new RoomTier { name = "Royal Suite", minLvl = 13, maxLvl = 25, rent = 45,   cost = 90000, restXp = 3.5f },
        };
        public const int Slots = 6;
        /// <summary>Cost to build guest room slot i (as a straw cot).</summary>
        public static readonly double[] BuildCost = { 0, 150, 1200, 9000, 60000, 400000 };
        public static double SlotFactor(int slot) => 1.0 + slot * 0.6;
    }

    public class QuestDef
    {
        public string id, name, blurb;
        public int seconds;
        public double power;      // party power needed for an even fight
        public double gold;       // base gold (scaled up by income, see Sim.QuestGold)
        public int xp;
        public HeroClass favored;
        public bool boss;
        public string win, lose;  // story lines; {0} = a hero's name
    }

    public class Region
    {
        public string name, sub;
        public Color ground, grass, sky, skyLow, roof;
        public bool snow;
        public QuestDef[] quests;
        public double goldMul = 1;
    }

    public static class Regions
    {
        public static readonly Region[] All =
        {
            new Region
            {
                name = "Forest Crossroads", sub = "Where the old roads meet", goldMul = 1,
                ground = Pal.H("5E8F3A"), grass = Pal.H("6FA344"), sky = Pal.H("2B3A67"), skyLow = Pal.H("E8946B"), roof = Pal.H("8E3B2E"),
                quests = new[]
                {
                    Q("f1", "Rats in the Cellar", "Something big is gnawing the barrels next door.", 300, 18, 40, 20, HeroClass.Warrior,
                      "{0} came back with a rat the size of a dog under one arm.", "The rats won. {0} is still twitching at small noises."),
                    Q("f2", "Wolf Trouble", "Wolves have been howling near the farms.", 600, 35, 110, 45, HeroClass.Ranger,
                      "{0} tracked the pack to its den and chased it over the hills.", "The wolves circled all night. {0} barely made it back."),
                    Q("f3", "The Bandit Toll", "Bandits demand coin on the east road.", 1200, 65, 260, 90, HeroClass.Warrior,
                      "{0} paid the toll in steel. The east road is open again.", "The bandits took their purses and their boots."),
                    Q("f4", "The Lost Merchant", "A merchant's cart never reached town.", 1800, 100, 520, 150, HeroClass.Ranger,
                      "{0} found the merchant up a tree, very grateful and very rich.", "The trail went cold in the rain."),
                    Q("f5", "Goblin Warren", "Goblins dug a warren under the hill.", 3600, 160, 1200, 300, HeroClass.Warrior,
                      "{0} collapsed the warren and walked out with the goblin king's crown.", "Goblin traps everywhere. {0} lost an eyebrow, and the fight."),
                    Q("f6", "The Haunted Mill", "Lights in the old mill at midnight.", 5400, 250, 2600, 520, HeroClass.Mage,
                      "{0} spoke the old words and the miller's ghost finally rested.", "The mill wheel turned by itself. Nobody stayed to watch."),
                    Q("f7", "Troll Bridge", "A troll sits under the stone bridge.", 7200, 360, 5200, 800, HeroClass.Warrior,
                      "{0} won the riddle contest, then the fistfight.", "The troll was bigger than the stories said."),
                    Q("f8", "Witch of the Fen", "The fen witch curdles milk for miles.", 10800, 520, 10500, 1300, HeroClass.Mage,
                      "{0} broke the witch's staff over one knee.", "{0} was a frog for an hour. Pride was the bigger wound."),
                    Q("f9", "Ogre Chieftain", "An ogre chieftain gathers the hill tribes.", 18000, 740, 23000, 2100, HeroClass.Ranger,
                      "{0} put an arrow through the war drum. The tribes scattered.", "The ogres feasted. Our heroes ran."),
                    Q("f10", "The Wyrm of Old Mill", "The dragon of the valley wakes.", 28800, 1050, 65000, 3600, HeroClass.Mage,
                      "{0} stood in the dragon fire and did not burn. The valley sings tonight!", "The wyrm's shadow passed over them, and then its fire.", true),
                },
            },
            new Region
            {
                name = "Mountain Pass", sub = "Dwarves, cold and avalanches", goldMul = 6, snow = true,
                ground = Pal.H("DDE6EE"), grass = Pal.H("B9C9D6"), sky = Pal.H("1F2E4F"), skyLow = Pal.H("9FB8D9"), roof = Pal.H("4A5E7A"),
                quests = new[]
                {
                    Q("m1", "Snowed-in Caravan", "A caravan is stuck in the drifts.", 300, 60, 240, 60, HeroClass.Warrior,
                      "{0} dug the caravan out with bare hands and a borrowed shovel.", "The snow kept falling faster than they dug."),
                    Q("m2", "Ice Wolves", "White wolves stalk the pass.", 600, 120, 650, 130, HeroClass.Ranger,
                      "{0} brought back a white wolf pelt for the hearth.", "The wolves were invisible in the snow."),
                    Q("m3", "Dwarven Toll Gate", "The dwarves want a gift before they open the gate.", 1200, 220, 1500, 250, HeroClass.Mage,
                      "{0} out-drank the gatekeeper. The gate swung open.", "The dwarves laughed them back down the mountain."),
                    Q("m4", "The Avalanche Shrine", "Someone keeps ringing the shrine bell.", 1800, 340, 3100, 420, HeroClass.Mage,
                      "{0} silenced the bell before the mountain answered.", "The mountain answered."),
                    Q("m5", "Yeti Cave", "Huge footprints lead into a cave.", 3600, 540, 7000, 800, HeroClass.Warrior,
                      "{0} and the yeti are, somehow, friends now.", "The yeti did not want friends."),
                    Q("m6", "Frost Giant's Toll", "A giant blocks the high road.", 5400, 800, 15000, 1350, HeroClass.Warrior,
                      "{0} toppled the giant like an old pine.", "The giant flicked them off the ledge."),
                    Q("m7", "The Lost Mine", "A dwarven mine went silent.", 7200, 1150, 30000, 2100, HeroClass.Ranger,
                      "{0} found the miners, and a vein of gold they let us keep.", "Something in the dark sent them running."),
                    Q("m8", "Storm Harpies", "Harpies ride the blizzard.", 10800, 1600, 62000, 3300, HeroClass.Ranger,
                      "{0} shot the harpy queen out of the storm.", "The storm swallowed every arrow."),
                    Q("m9", "The Ice Lich", "A lich sleeps in a glacier, and is stirring.", 18000, 2300, 140000, 5200, HeroClass.Mage,
                      "{0} shattered the lich's phylactery of ice.", "The cold crept into their bones."),
                    Q("m10", "Father of Avalanches", "The great white dragon of the peaks.", 28800, 3300, 400000, 9000, HeroClass.Warrior,
                      "{0} rode the avalanche down the dragon's back. Legends are made of less!", "The mountain roared, and the dragon roared louder.", true),
                },
            },
        };

        static QuestDef Q(string id, string name, string blurb, int sec, double power, double gold, int xp, HeroClass fav, string win, string lose, bool boss = false)
            => new QuestDef { id = id, name = name, blurb = blurb, seconds = sec, power = power, gold = gold, xp = xp, favored = fav, win = win, lose = lose, boss = boss };

        public static Region Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];
    }

    public static class Names
    {
        public static readonly string[] First =
        {
            "Bram", "Elda", "Torvin", "Mira", "Gareth", "Sable", "Hob", "Iris", "Corin", "Wren", "Duncan", "Ysolde",
            "Fennick", "Rowena", "Osric", "Talia", "Brannoc", "Kestrel", "Aldous", "Nessa", "Pip", "Thane", "Liora", "Garrick",
            "Moira", "Tobin", "Seren", "Ulric", "Vesna", "Hal", "Odette", "Rurik", "Saffi", "Edmund", "Bryn", "Calla",
        };

        public static string Epithet(Quirk q, HeroClass c, int seed)
        {
            switch (q)
            {
                case Quirk.Brave: return "the Brave";
                case Quirk.Lucky: return "the Lucky";
                case Quirk.Greedy: return "Goldtooth";
                case Quirk.Clumsy: return "the Clumsy";
                case Quirk.Bookish: return "the Learned";
                case Quirk.Hardy: return "Ironhide";
            }
            string[] w = { "of the Vale", "Stormborn", "Ashford", "Thistlewood", "Redcloak", "Blackbriar", "of Elmsworth", "Greymantle" };
            return w[Mathf.Abs(seed) % w.Length];
        }
    }

    public static class Loot
    {
        static readonly string[] Warrior = { "Rusty Sword", "Iron Axe", "Steel Longsword", "Knight's Mace", "Runed Greatsword", "Dragonbone Blade" };
        static readonly string[] Ranger = { "Hunting Bow", "Yew Longbow", "Elven Bow", "Thornshot Bow", "Windstring Bow", "Starfall Bow" };
        static readonly string[] Mage = { "Oak Wand", "Ember Staff", "Crystal Rod", "Moonsilver Staff", "Staff of Tides", "Archmage's Focus" };
        static readonly string[] Rarity = { "", "Fine ", "Superb ", "Legendary " };

        /// <summary>Gear power grows with quest difficulty.</summary>
        public static int Power(QuestDef q, System.Random r) => Mathf.Max(2, Mathf.RoundToInt((float)(q.power * (0.05 + r.NextDouble() * 0.08))));

        public static string ItemName(HeroClass c, int power, System.Random r)
        {
            var list = c == HeroClass.Warrior ? Warrior : c == HeroClass.Ranger ? Ranger : Mage;
            int tier = Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(Mathf.Max(1, power) / 2f, 2.2f)), 0, list.Length - 1);
            int rar = r.NextDouble() < 0.08 ? 3 : r.NextDouble() < 0.2 ? 2 : r.NextDouble() < 0.45 ? 1 : 0;
            return Rarity[rar] + list[tier];
        }
    }
}
