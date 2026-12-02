using System;
using UnityEngine;

namespace Tavern
{
    public enum HeroClass { Warrior = 0, Ranger = 1, Mage = 2, Cleric = 3, Rogue = 4 }

    public enum Quirk { None = 0, Brave = 1, Lucky = 2, Greedy = 3, Clumsy = 4, Bookish = 5, Hardy = 6 }

    public static class ClassInfo
    {
        public const int Count = 5;
        static readonly string[] names = { "Warrior", "Ranger", "Mage", "Cleric", "Rogue" };
        static readonly string[] hex = { "FF7A6B", "8EE07A", "A9ACFF", "FFE08A", "C9A0FF" };
        static readonly string[] col = { "C8483A", "4E9A3E", "5B5FD6", "D9B85A", "5E3F80" };
        public static string Name(HeroClass c) => names[Mathf.Clamp((int)c, 0, Count - 1)];
        public static string Letter(HeroClass c) => Name(c).Substring(0, 1);
        public static Color Col(HeroClass c) => Pal.H(col[Mathf.Clamp((int)c, 0, Count - 1)]);
        public static string Hex(HeroClass c) => hex[Mathf.Clamp((int)c, 0, Count - 1)];
        /// <summary>What a class is for, shown on recruits and in the hero page.</summary>
        public static string Role(HeroClass c) => c == HeroClass.Cleric ? "Party death risk -25%, wounds heal 30% faster" : c == HeroClass.Rogue ? "+15% quest gold, +10% extra loot" : "";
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
            new RoomTier { name = "Straw Cot",   minLvl = 1,  maxLvl = 3,  rent = 0.15, cost = 0, restXp = 0.05f },
            new RoomTier { name = "Plain Room",  minLvl = 3,  maxLvl = 8,  rent = 0.8,  cost = 800, restXp = 0.25f },
            new RoomTier { name = "Cozy Room",   minLvl = 7,  maxLvl = 15, rent = 4,    cost = 15000, restXp = 1f },
            new RoomTier { name = "Royal Suite", minLvl = 13, maxLvl = 25, rent = 20,   cost = 220000, restXp = 3.5f },
        };
        public const int Slots = 6;
        /// <summary>Cost to build guest room slot i (as a straw cot).</summary>
        public static readonly double[] BuildCost = { 0, 300, 2500, 20000, 140000, 900000 };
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
        public int rarityBoost;
        public float risk = 1f;   // death risk multiplier (night hunts)
        public int forceRarity = -1;
        public string tag = "";   // bounty modifier / dungeon floor label

        public QuestDef Clone() => (QuestDef)MemberwiseClone();
    }

    public class Region
    {
        public string name, sub;
        public Color ground, grass, sky, skyLow, roof;
        public int biome;          // 0 forest, 1 snow, 2 desert, 3 moor
        public bool frost;         // the Winter Festival covers any region in snow
        public bool snow => biome == 1 || frost;
        public Region Frosted() { var c = (Region)MemberwiseClone(); c.frost = true; c.ground = Pal.H("DDE6EC"); return c; }
        public string dungeon;
        public QuestDef[] quests;
        public double goldMul = 1;
    }

    public static class Regions
    {
        public static readonly Region[] All =
        {
            new Region
            {
                name = "Forest Crossroads", sub = "Where the old roads meet", goldMul = 1, dungeon = "The Old Barrow",
                ground = Pal.H("5E8F3A"), grass = Pal.H("6FA344"), sky = Pal.H("2B3A67"), skyLow = Pal.H("E8946B"), roof = Pal.H("8E3B2E"),
                quests = new[]
                {
                    Q("f1", "Rats in the Cellar", "Something big is gnawing the barrels next door.", 300, 18, 40, 20, HeroClass.Warrior,
                      "{0} came back with a rat the size of a dog under one arm.", "The rats won. {0} is still twitching at small noises."),
                    Q("f2", "Wolf Trouble", "Wolves have been howling near the farms.", 600, 35, 110, 45, HeroClass.Ranger,
                      "{0} tracked the pack to its den and chased it over the hills.", "The wolves circled all night. {0} barely made it back."),
                    Q("f3", "The Bandit Toll", "Bandits demand coin on the east road.", 1200, 65, 260, 90, HeroClass.Rogue,
                      "{0} paid the toll in steel. The east road is open again.", "The bandits took their purses and their boots."),
                    Q("f4", "The Lost Merchant", "A merchant's cart never reached town.", 1800, 100, 520, 150, HeroClass.Ranger,
                      "{0} found the merchant up a tree, very grateful and very rich.", "The trail went cold in the rain."),
                    Q("f5", "Goblin Warren", "Goblins dug a warren under the hill.", 3600, 160, 1200, 300, HeroClass.Warrior,
                      "{0} collapsed the warren and walked out with the goblin king's crown.", "Goblin traps everywhere. {0} lost an eyebrow, and the fight."),
                    Q("f6", "The Haunted Mill", "Lights in the old mill at midnight.", 5400, 250, 2600, 520, HeroClass.Cleric,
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
                name = "Mountain Pass", sub = "Dwarves, cold and avalanches", goldMul = 6, biome = 1, dungeon = "The Deep Mine",
                ground = Pal.H("DDE6EE"), grass = Pal.H("B9C9D6"), sky = Pal.H("1F2E4F"), skyLow = Pal.H("9FB8D9"), roof = Pal.H("4A5E7A"),
                quests = new[]
                {
                    Q("m1", "Snowed-in Caravan", "A caravan is stuck in the drifts.", 300, 60, 240, 60, HeroClass.Warrior,
                      "{0} dug the caravan out with bare hands and a borrowed shovel.", "The snow kept falling faster than they dug."),
                    Q("m2", "Ice Wolves", "White wolves stalk the pass.", 600, 120, 650, 130, HeroClass.Ranger,
                      "{0} brought back a white wolf pelt for the hearth.", "The wolves were invisible in the snow."),
                    Q("m3", "Dwarven Toll Gate", "The dwarves want a gift before they open the gate.", 1200, 220, 1500, 250, HeroClass.Mage,
                      "{0} out-drank the gatekeeper. The gate swung open.", "The dwarves laughed them back down the mountain."),
                    Q("m4", "The Avalanche Shrine", "Someone keeps ringing the shrine bell.", 1800, 340, 3100, 420, HeroClass.Cleric,
                      "{0} silenced the bell before the mountain answered.", "The mountain answered."),
                    Q("m5", "Yeti Cave", "Huge footprints lead into a cave.", 3600, 540, 7000, 800, HeroClass.Warrior,
                      "{0} and the yeti are, somehow, friends now.", "The yeti did not want friends."),
                    Q("m6", "Frost Giant's Toll", "A giant blocks the high road.", 5400, 800, 15000, 1350, HeroClass.Warrior,
                      "{0} toppled the giant like an old pine.", "The giant flicked them off the ledge."),
                    Q("m7", "The Lost Mine", "A dwarven mine went silent.", 7200, 1150, 30000, 2100, HeroClass.Rogue,
                      "{0} found the miners, and a vein of gold they let us keep.", "Something in the dark sent them running."),
                    Q("m8", "Storm Harpies", "Harpies ride the blizzard.", 10800, 1600, 62000, 3300, HeroClass.Ranger,
                      "{0} shot the harpy queen out of the storm.", "The storm swallowed every arrow."),
                    Q("m9", "The Ice Lich", "A lich sleeps in a glacier, and is stirring.", 18000, 2300, 140000, 5200, HeroClass.Mage,
                      "{0} shattered the lich's phylactery of ice.", "The cold crept into their bones."),
                    Q("m10", "Father of Avalanches", "The great white dragon of the peaks.", 28800, 3300, 400000, 9000, HeroClass.Warrior,
                      "{0} rode the avalanche down the dragon's back. Legends are made of less!", "The mountain roared, and the dragon roared louder.", true),
                },
            },
            new Region
            {
                name = "Desert Oasis", sub = "Caravans, sandstorms and buried tombs", goldMul = 36, biome = 2, dungeon = "The Sunken Tomb",
                ground = Pal.H("E3C27A"), grass = Pal.H("D4AE62"), sky = Pal.H("3A2A5E"), skyLow = Pal.H("F2A65A"), roof = Pal.H("C9733A"),
                quests = new[]
                {
                    Q("d1", "Scorpion Nest", "Scorpions are hiding in the caravan's crates.", 300, 200, 1500, 110, HeroClass.Warrior,
                      "{0} stomped the last scorpion and only got stung twice.", "The scorpions had friends. Many friends."),
                    Q("d2", "Lost in the Dunes", "A water carrier never came back.", 600, 400, 4000, 230, HeroClass.Ranger,
                      "{0} read the stars and led everyone back to the oasis.", "Every dune looked the same."),
                    Q("d3", "The Sand Bandits", "Riders on fast camels raid the wells.", 1200, 720, 9000, 420, HeroClass.Rogue,
                      "{0} shot the bandit chief's turban clean off his head.", "The bandits vanished into a sandstorm with our gold."),
                    Q("d4", "Mirage Djinn", "A djinn is granting very bad wishes.", 1800, 1100, 19000, 700, HeroClass.Mage,
                      "{0} wished the djinn back into its lamp.", "{0} wished for water. It rained sand for an hour."),
                    Q("d5", "The Sandworm", "The ground shakes near the old road.", 3600, 1700, 42000, 1250, HeroClass.Warrior,
                      "{0} rode the sandworm until it gave up.", "The sandworm swallowed the road, and nearly them."),
                    Q("d6", "Tomb of the Sun King", "A royal tomb opened in the storm.", 5400, 2600, 90000, 2100, HeroClass.Cleric,
                      "{0} solved the sun puzzle and the treasure door opened.", "The mummies did not like visitors."),
                    Q("d7", "Glass Canyon Harpies", "Harpies nest in the glass canyon.", 7200, 3800, 180000, 3200, HeroClass.Ranger,
                      "{0} brought down the harpies one arrow at a time.", "The glass walls blinded them."),
                    Q("d8", "The Brass Golem", "An ancient golem guards the oasis spring.", 10800, 5500, 380000, 5000, HeroClass.Warrior,
                      "{0} found the off switch. It was behind the ear.", "Brass fists are very hard."),
                    Q("d9", "Queen of Asps", "The serpent queen rules the ruined city.", 18000, 8000, 850000, 8000, HeroClass.Ranger,
                      "{0} won the staring contest with the serpent queen.", "Her gaze turned their legs to stone, briefly."),
                    Q("d10", "The Storm Phoenix", "A firebird born from the great sandstorm.", 28800, 11500, 2500000, 14000, HeroClass.Mage,
                      "{0} doused the phoenix in the oasis. The storm finally ended!", "The phoenix rose again, and again, and again.", true),
                },
            },
            new Region
            {
                name = "Haunted Moor", sub = "Undead guests and night quests", goldMul = 200, biome = 3, dungeon = "The Crypt of Ash",
                ground = Pal.H("4E5A4A"), grass = Pal.H("5C6B55"), sky = Pal.H("141A2E"), skyLow = Pal.H("6E5A8A"), roof = Pal.H("3E3550"),
                quests = new[]
                {
                    Q("h1", "Restless Graves", "The dead in the churchyard are getting up.", 300, 650, 8000, 200, HeroClass.Cleric,
                      "{0} tucked every skeleton back into bed.", "There were more graves than they counted."),
                    Q("h2", "Will-o'-the-Wisps", "Lights lure travellers into the bog.", 600, 1300, 20000, 420, HeroClass.Mage,
                      "{0} caught a wisp in a jar. It's our new lantern.", "They followed the lights. Wet boots for days."),
                    Q("h3", "The Barghest", "A black dog with burning eyes stalks the road.", 1200, 2300, 45000, 760, HeroClass.Ranger,
                      "{0} tracked the barghest by its smoking pawprints.", "The howling still echoes in their ears."),
                    Q("h4", "Banshee's Lament", "Her wail shatters windows for miles.", 1800, 3600, 95000, 1250, HeroClass.Mage,
                      "{0} sang louder than the banshee. She left in a huff.", "Everyone is still a little deaf."),
                    Q("h5", "Ghoul Warren", "Ghouls dig under the old abbey.", 3600, 5500, 210000, 2200, HeroClass.Warrior,
                      "{0} sealed the ghoul tunnels with holy water and rocks.", "The tunnels went on forever."),
                    Q("h6", "The Headless Rider", "A rider without a head gallops at midnight.", 5400, 8200, 450000, 3700, HeroClass.Ranger,
                      "{0} found the head. The rider was very grateful.", "Hooves in the fog, then nothing."),
                    Q("h7", "Vampire Count", "A count throws parties nobody leaves.", 7200, 12000, 950000, 5600, HeroClass.Rogue,
                      "{0} opened the curtains at dawn. Party over.", "They stayed for the party. Bitten, not killed."),
                    Q("h8", "The Bone Colossus", "A giant made of a thousand skeletons.", 10800, 17500, 2000000, 8500, HeroClass.Warrior,
                      "{0} pulled out the one bone holding it together.", "The colossus stepped on the plan."),
                    Q("h9", "Witch Coven", "Thirteen witches meet on the stone circle.", 18000, 25000, 4500000, 13000, HeroClass.Mage,
                      "{0} broke the circle and the coven scattered like crows.", "Thirteen curses at once."),
                    Q("h10", "The Lich King of Ash", "The master of the moor rises from the crypt.", 28800, 36000, 14000000, 22000, HeroClass.Warrior,
                      "{0} shattered the Lich King's crown. Dawn came to the moor at last!", "The Lich King laughed and the dead marched on.", true),
                },
            },
        };

        static QuestDef Q(string id, string name, string blurb, int sec, double power, double gold, int xp, HeroClass fav, string win, string lose, bool boss = false)
            => new QuestDef { id = id, name = name, blurb = blurb, seconds = sec, power = power, gold = gold, xp = xp, favored = fav, win = win, lose = lose, boss = boss };

        public static Region Get(int i) => All[Mathf.Clamp(i, 0, All.Length - 1)];
    }

    public static class Names
    {
        public static readonly string[] Male =
        {
            "Bram", "Torvin", "Gareth", "Hob", "Corin", "Duncan", "Fennick", "Osric", "Brannoc", "Aldous", "Pip", "Thane",
            "Garrick", "Tobin", "Ulric", "Hal", "Rurik", "Edmund", "Bryn", "Cedric", "Alaric", "Roderick", "Jory", "Mattias",
        };
        public static readonly string[] Female =
        {
            "Elda", "Mira", "Sable", "Iris", "Wren", "Ysolde", "Rowena", "Talia", "Kestrel", "Nessa", "Liora", "Moira",
            "Seren", "Vesna", "Odette", "Saffi", "Calla", "Brienne", "Maren", "Elowen", "Isolde", "Rhoswen", "Tamsin", "Greta",
        };
        public static bool IsFemale(string first) => Array.IndexOf(Female, first) >= 0;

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
}
