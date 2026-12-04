using UnityEngine;

namespace Tavern
{
    /// <summary>Little low-poly people: heroes (one look per class), patrons, the innkeeper, cook and brewer.</summary>
    public static class Figures
    {
        static readonly Color[] Skins = { Pal.H("F2C9A0"), Pal.H("E0AC80"), Pal.H("C68A5E"), Pal.H("8D5A3B"), Pal.H("F5D7B8") };
        static readonly Color[] Hair = { Pal.H("3B2416"), Pal.H("6B4423"), Pal.H("D9B35A"), Pal.H("A34A28"), Pal.H("1E1E1E"), Pal.H("BDBDBD") };
        static readonly Color[] Tunics = { Pal.H("B5652F"), Pal.H("4F7CA8"), Pal.H("7E9B4A"), Pal.H("A8486B"), Pal.H("C9A23B"), Pal.H("6B5B95"), Pal.H("3E8E8A") };

        static void Base(MB mb, Color legs, Color body, Color skin, Color hair, Color belt, bool robe, int seed)
        {
            var m = Matrix4x4.identity;
            if (robe)
                Kit.Cone(mb, m, 7, 0.3f, 0.2f, 0.75f, body, 0.08f, seed);
            else
            {
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.1f, 0.2f, 0)), new Vector3(0.14f, 0.4f, 0.16f), legs);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.1f, 0.2f, 0)), new Vector3(0.14f, 0.4f, 0.16f), legs);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.1f, 0.03f, -0.04f)), new Vector3(0.16f, 0.07f, 0.24f), Pal.H("3A2A1E"));
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.1f, 0.03f, -0.04f)), new Vector3(0.16f, 0.07f, 0.24f), Pal.H("3A2A1E"));
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.38f, 0)), 7, 0.24f, 0.2f, 0.4f, body, 0.08f, seed);
            }
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, robe ? 0.5f : 0.5f, 0)), 7, 0.22f, 0.22f, 0.06f, belt, 0.05f, seed);
            // arms
            Kit.Box(mb, Kit.TRS(new Vector3(-0.27f, 0.6f, 0), Quaternion.Euler(0, 0, -8), new Vector3(0.1f, 0.34f, 0.12f)), Vector3.one, body * 0.9f);
            Kit.Box(mb, Kit.TRS(new Vector3(0.27f, 0.6f, 0), Quaternion.Euler(0, 0, 8), new Vector3(0.1f, 0.34f, 0.12f)), Vector3.one, body * 0.9f);
            Kit.Ico(mb, Kit.TRS(new Vector3(-0.29f, 0.42f, 0), Quaternion.identity, Vector3.one * 0.065f), 0, skin, 0f, 0.02f, seed);
            Kit.Ico(mb, Kit.TRS(new Vector3(0.29f, 0.42f, 0), Quaternion.identity, Vector3.one * 0.065f), 0, skin, 0f, 0.02f, seed);
            // head
            Kit.Ico(mb, Kit.TRS(new Vector3(0, 0.98f, 0), Quaternion.identity, new Vector3(0.21f, 0.23f, 0.21f)), 1, skin, 0.03f, 0.03f, seed);
            Kit.Ico(mb, Kit.TRS(new Vector3(0, 1.05f, 0.05f), Quaternion.identity, new Vector3(0.22f, 0.18f, 0.2f)), 1, hair, 0.06f, 0.06f, seed + 1);
            // eyes
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.07f, 0.99f, -0.2f)), new Vector3(0.04f, 0.05f, 0.02f), Pal.H("1A1A1A"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.07f, 0.99f, -0.2f)), new Vector3(0.04f, 0.05f, 0.02f), Pal.H("1A1A1A"));
        }

        public static Mesh Hero(Hero h, bool wounded, int pet = -1)
        {
            var r = new System.Random(h.look);
            var mb = new MB();
            Color skin = Skins[r.Next(Skins.Length)], hair = Hair[r.Next(Hair.Length)];
            Color cc = ClassInfo.Col(h.cls);
            switch (h.cls)
            {
                case HeroClass.Warrior:
                    Base(mb, Pal.H("5A5F66"), cc, skin, hair, Pal.H("3A2A1E"), false, h.look);
                    // chest plate + helmet + sword
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.55f, -0.02f)), 7, 0.25f, 0.23f, 0.22f, Pal.H("B8BEC6"), 0.06f, 3);
                    Kit.Ico(mb, Kit.TRS(new Vector3(0, 1.06f, 0), Quaternion.identity, new Vector3(0.25f, 0.2f, 0.25f)), 1, Pal.H("A9AFB8"), 0f, 0.05f, 4);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 1.0f, -0.24f)), new Vector3(0.05f, 0.14f, 0.04f), Pal.H("8C9199"));
                    Kit.Box(mb, Kit.TRS(new Vector3(0.36f, 0.55f, -0.08f), Quaternion.Euler(-20, 0, 0), Vector3.one), new Vector3(0.06f, 0.75f, 0.03f), Pal.H("D8DDE3"));
                    Kit.Box(mb, Kit.TRS(new Vector3(0.36f, 0.25f, 0.02f), Quaternion.Euler(-20, 0, 0), Vector3.one), new Vector3(0.2f, 0.04f, 0.05f), Pal.H("B8862F"));
                    // round shield on the left arm
                    Kit.Cone(mb, Kit.TRS(new Vector3(-0.36f, 0.55f, -0.05f), Quaternion.Euler(90, 0, 0), Vector3.one), 8, 0.22f, 0.18f, 0.05f, Pal.H("8E3B2E"), 0.05f, 6);
                    Kit.Ico(mb, Kit.TRS(new Vector3(-0.36f, 0.55f, -0.12f), Quaternion.identity, Vector3.one * 0.06f), 0, Pal.H("D9B35A"), 0f, 0f, 7);
                    break;
                case HeroClass.Ranger:
                    Base(mb, Pal.H("5B4632"), cc, skin, hair, Pal.H("6B4423"), false, h.look);
                    // hood + cape + bow
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.97f, 0.03f)), 7, 0.26f, 0.0f, 0.42f, cc * 0.85f, 0.06f, 5);
                    Kit.Box(mb, Kit.TRS(new Vector3(0, 0.55f, 0.18f), Quaternion.Euler(8, 0, 0), Vector3.one), new Vector3(0.44f, 0.6f, 0.04f), cc * 0.7f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a0 = -60 + i * 30, a1 = a0 + 30;
                        Vector3 p0 = new Vector3(-0.38f, 0.6f, 0) + new Vector3(-Mathf.Cos(a0 * Mathf.Deg2Rad) * 0.12f, Mathf.Sin(a0 * Mathf.Deg2Rad) * 0.42f, 0);
                        Vector3 p1 = new Vector3(-0.38f, 0.6f, 0) + new Vector3(-Mathf.Cos(a1 * Mathf.Deg2Rad) * 0.12f, Mathf.Sin(a1 * Mathf.Deg2Rad) * 0.42f, 0);
                        Kit.Box(mb, Matrix4x4.TRS((p0 + p1) * 0.5f, Quaternion.FromToRotation(Vector3.up, p1 - p0), Vector3.one), new Vector3(0.04f, (p1 - p0).magnitude + 0.02f, 0.04f), Pal.H("8A5A2B"));
                    }
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.38f, 0.6f, 0)), new Vector3(0.01f, 0.82f, 0.01f), Pal.H("EEEEEE"));
                    // quiver
                    Kit.Cone(mb, Kit.TRS(new Vector3(0.12f, 0.55f, 0.2f), Quaternion.Euler(0, 0, -20), Vector3.one), 6, 0.07f, 0.07f, 0.45f, Pal.H("6B4423"), 0.05f, 8);
                    break;
                case HeroClass.Cleric:
                    Base(mb, Pal.H("EDE6D6"), Pal.H("EDE6D6"), skin, hair, Pal.H("D9B35A"), true, h.look);
                    // golden tabard with a sun, a white hood, a mace and a holy symbol
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.42f, -0.2f)), new Vector3(0.26f, 0.5f, 0.03f), cc);
                    Kit.Ico(mb, Kit.TRS(new Vector3(0, 0.55f, -0.23f), Quaternion.identity, new Vector3(0.07f, 0.07f, 0.02f)), 1, Pal.H("FFF3C0"), 0f, 0.02f, 30);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.9f, 0.04f)), 7, 0.27f, 0.12f, 0.3f, Pal.H("F5EFE0"), 0.04f, 31);
                    Kit.Box(mb, Kit.TRS(new Vector3(0.36f, 0.5f, -0.06f), Quaternion.Euler(-15, 0, 0), Vector3.one), new Vector3(0.05f, 0.6f, 0.05f), Pal.H("7A5232"));
                    Kit.Ico(mb, Kit.TRS(new Vector3(0.36f, 0.82f, -0.14f), Quaternion.identity, Vector3.one * 0.11f), 0, Pal.H("D9B35A"), 0.03f, 0.03f, 32);
                    Kit.Cone(mb, Kit.TRS(new Vector3(-0.32f, 0.45f, -0.08f), Quaternion.Euler(90, 0, 0), Vector3.one), 8, 0.1f, 0.1f, 0.03f, Pal.H("FFD36B"), 0.02f, 33);
                    break;
                case HeroClass.Rogue:
                    Base(mb, Pal.H("2E2A30"), cc, skin, hair, Pal.H("3A2A1E"), false, h.look);
                    // dark hood and cloak, a mask, two daggers
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.95f, 0.03f)), 7, 0.26f, 0.0f, 0.4f, Pal.H("2E2438"), 0.05f, 34);
                    Kit.Box(mb, Kit.TRS(new Vector3(0, 0.52f, 0.18f), Quaternion.Euler(8, 0, 0), Vector3.one), new Vector3(0.46f, 0.66f, 0.04f), Pal.H("2E2438"));
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.92f, -0.2f)), new Vector3(0.3f, 0.09f, 0.04f), Pal.H("1E1A24"));
                    Kit.Box(mb, Kit.TRS(new Vector3(0.34f, 0.42f, -0.08f), Quaternion.Euler(-30, 0, 0), Vector3.one), new Vector3(0.04f, 0.34f, 0.02f), Pal.H("D8DDE3"));
                    Kit.Box(mb, Kit.TRS(new Vector3(-0.34f, 0.42f, -0.08f), Quaternion.Euler(-30, 0, 0), Vector3.one), new Vector3(0.04f, 0.34f, 0.02f), Pal.H("D8DDE3"));
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.12f, 0.5f, -0.2f)), new Vector3(0.12f, 0.1f, 0.06f), Pal.H("8A5A33"));   // coin pouch
                    break;
                default:
                    Base(mb, Pal.H("3A3550"), cc, skin, hair, Pal.H("D9B35A"), true, h.look);
                    // beard (men), tall hat, staff with a glowing crystal
                    if (!h.Female) Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.72f, -0.1f)), 6, 0.04f, 0.16f, 0.22f, Hair[5], 0.05f, 9);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.08f, 0)), 8, 0.36f, 0.34f, 0.04f, cc * 0.8f, 0.05f, 10);
                    Kit.Cone(mb, Kit.TRS(new Vector3(0, 1.1f, 0), Quaternion.Euler(0, 0, 6), Vector3.one), 7, 0.2f, 0.0f, 0.55f, cc * 0.8f, 0.05f, 11);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.38f, 0f, -0.05f)), 5, 0.03f, 0.03f, 1.35f, Pal.H("7A5232"), 0.05f, 12);
                    Kit.Ico(mb, Kit.TRS(new Vector3(0.38f, 1.42f, -0.05f), Quaternion.identity, Vector3.one * 0.09f), 0, Pal.H("7FE3FF"), 0f, 0f, 13);
                    break;
            }
            // long hair down the back for women (not under a hood)
            if (h.Female && h.cls != HeroClass.Ranger && h.cls != HeroClass.Rogue && h.cls != HeroClass.Cleric)
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.62f, 0.1f)), 7, 0.17f, 0.21f, 0.42f, hair, 0.06f, 40);
            else if (h.Female) Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.7f, -0.02f)), 6, 0.2f, 0.22f, 0.16f, hair, 0.06f, 41);
            if (pet >= 0) Pet(mb, pet, new Vector3(0.55f, 0, -0.25f), h.petStage);
            if (wounded)
            {
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.06f, 0)), 8, 0.235f, 0.235f, 0.07f, Color.white, 0.03f, 14);
                Kit.Box(mb, Kit.TRS(new Vector3(-0.27f, 0.62f, -0.07f), Quaternion.Euler(0, 0, -30), Vector3.one), new Vector3(0.24f, 0.05f, 0.05f), Color.white);
            }
            return mb.Build("hero");
        }

        public static Mesh Patron(int seed)
        {
            var r = new System.Random(seed);
            var mb = new MB();
            Color skin = Skins[r.Next(Skins.Length)], hair = Hair[r.Next(Hair.Length)], tunic = Tunics[r.Next(Tunics.Length)];
            Base(mb, Pal.H("4A3B2E"), tunic, skin, hair, Pal.H("3A2A1E"), r.NextDouble() < 0.3, seed);
            int hat = r.Next(4);
            if (hat == 1) Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.1f, 0)), 7, 0.24f, 0.18f, 0.12f, Tunics[r.Next(Tunics.Length)] * 0.8f, 0.05f, seed);
            if (hat == 2) { Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.1f, 0)), 8, 0.36f, 0.36f, 0.03f, Pal.H("6B4423"), 0.05f, seed); Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.12f, 0)), 7, 0.2f, 0.17f, 0.16f, Pal.H("6B4423"), 0.05f, seed); }
            // a tankard
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.3f, 0.45f, -0.12f)), 6, 0.07f, 0.07f, 0.16f, Pal.H("9C6B3A"), 0.05f, seed);
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.3f, 0.6f, -0.12f)), 6, 0.072f, 0.072f, 0.03f, Pal.H("FFF4D6"), 0.02f, seed);
            return mb.Build("patron");
        }

        /// <summary>A small pet next to its hero.</summary>
        static void Pet(MB mb, int pet, Vector3 at, int stage = 0)
        {
            Color c = Pets.Col[pet];
            float grow = 1f + 0.3f * stage;
            if (stage >= 2) c = Color.Lerp(c, pet == 0 ? Pal.H("DDE6F5") : pet == 2 ? Pal.H("2A2330") : pet == 4 ? Pal.H("E3B04A") : c, 0.6f);
            if (pet == 1 || pet == 3)
            {   // raven / owl on a little perch (bigger as it grows)
                var bm = Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * grow);
                Kit.Cone(mb, bm, 5, 0.04f, 0.03f, 0.45f, Pal.H("6B4423"), 0.05f, 1);
                Kit.Ico(mb, bm * Matrix4x4.TRS(new Vector3(0, 0.58f, 0), Quaternion.identity, new Vector3(0.13f, 0.16f, 0.13f)), 1, c, 0.04f, 0.06f, 2);
                Kit.Ico(mb, bm * Matrix4x4.TRS(new Vector3(0, 0.76f, -0.02f), Quaternion.identity, Vector3.one * 0.09f), 1, c, 0.03f, 0.05f, 3);
                Kit.Cone(mb, bm * Matrix4x4.TRS(new Vector3(0, 0.75f, -0.1f), Quaternion.Euler(-90, 0, 0), Vector3.one), 4, 0.025f, 0f, 0.07f, Pal.H("E3A23A"), 0f, 4);
                if (pet == 3) { Kit.Box(mb, bm * Matrix4x4.Translate(new Vector3(-0.04f, 0.79f, -0.08f)), Vector3.one * 0.03f, Pal.H("FFD36B")); Kit.Box(mb, bm * Matrix4x4.Translate(new Vector3(0.04f, 0.79f, -0.08f)), Vector3.one * 0.03f, Pal.H("FFD36B")); }
                if (stage >= 2) Kit.Box(mb, bm * Matrix4x4.Translate(new Vector3(0, 0.88f, 0)), new Vector3(0.12f, 0.03f, 0.12f), Pal.H("FFD36B"));   // a tiny crown
                return;
            }
            float s = (pet == 4 ? 0.7f : pet == 5 ? 1.15f : 1f) * grow;
            var m = Matrix4x4.TRS(at, Quaternion.Euler(0, -30, 0), Vector3.one * s);
            Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.2f, 0)), new Vector3(0.2f, 0.16f, pet == 4 ? 0.5f : 0.38f), c);
            for (int k = 0; k < 4; k++) Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(k % 2 == 0 ? -0.07f : 0.07f, 0.06f, k < 2 ? -0.13f : 0.13f)), new Vector3(0.05f, 0.12f, 0.05f), c * 0.85f);
            Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 0.32f, -0.22f), Quaternion.identity, Vector3.one * 0.11f), 1, c, 0.03f, 0.05f, 5);
            Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, 0.28f, 0.2f), Quaternion.Euler(60, 0, 0), Vector3.one), 4, 0.04f, 0.01f, 0.25f, c, 0.05f, 6);
            if (stage >= 2) Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.27f, -0.15f)), new Vector3(0.22f, 0.04f, 0.06f), Pal.H("FFD36B"));   // a golden collar
            for (int k = 0; k < 2; k++) Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(k == 0 ? -0.06f : 0.06f, 0.4f, -0.22f)), 3, 0.035f, 0f, 0.09f, c * 0.8f, 0.05f, 7 + k);
            if (pet == 5)
            {   // little wings and a glowing belly
                for (int k = 0; k < 2; k++)
                {
                    float sx = k == 0 ? -1 : 1;
                    var wm = m * Matrix4x4.Translate(new Vector3(sx * 0.1f, 0.3f, 0));
                    mb.Tri(wm, Vector3.zero, new Vector3(sx * 0.3f, 0.2f, 0.05f), new Vector3(sx * 0.22f, 0f, 0.15f), Pal.H("8E1E2A"), Vector3.up);
                }
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.13f, 0)), new Vector3(0.16f, 0.03f, 0.3f), Pal.H("FFD36B"));
            }
        }

        public static Mesh Bard()
        {
            var mb = new MB();
            Base(mb, Pal.H("4A3B2E"), Pal.H("C9A23B"), Skins[4], Hair[2], Pal.H("8E1E3A"), false, 41);
            // feathered cap + lute
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.1f, 0)), 7, 0.25f, 0.15f, 0.14f, Pal.H("8E1E3A"), 0.05f, 42);
            Kit.Box(mb, Kit.TRS(new Vector3(0.12f, 1.3f, 0.05f), Quaternion.Euler(0, 0, -30), Vector3.one), new Vector3(0.04f, 0.4f, 0.08f), Pal.H("F1E6C8"));
            Kit.Ico(mb, Kit.TRS(new Vector3(0.05f, 0.55f, -0.24f), Quaternion.identity, new Vector3(0.22f, 0.26f, 0.08f)), 1, Pal.H("B8762F"), 0.02f, 0.05f, 43);
            Kit.Box(mb, Kit.TRS(new Vector3(-0.15f, 0.78f, -0.24f), Quaternion.Euler(0, 0, 40), Vector3.one), new Vector3(0.05f, 0.45f, 0.04f), Pal.H("6B4423"));
            return mb.Build("bard");
        }

        public static Mesh Merchant()
        {
            var mb = new MB();
            Base(mb, Pal.H("4A3B2E"), Pal.H("6B5B95"), Skins[2], Hair[5], Pal.H("D9B35A"), true, 51);
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.08f, 0)), 8, 0.26f, 0.24f, 0.18f, Pal.H("C8483A"), 0.05f, 52);   // fez-like hat
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.74f, -0.12f)), 6, 0.04f, 0.15f, 0.22f, Hair[5], 0.05f, 53);
            Kit.Ico(mb, Kit.TRS(new Vector3(0.32f, 0.45f, -0.1f), Quaternion.identity, new Vector3(0.16f, 0.2f, 0.16f)), 1, Pal.H("C2A97A"), 0.1f, 0.05f, 54); // coin sack
            return mb.Build("merchant");
        }

        public static Mesh Horse(int breed)
        {
            var mb = new MB();
            Color c = Stable.Coat[breed], mane = breed == 3 || breed == 4 ? Pal.H("F1E6D0") : Pal.H("2B1E14");
            float s = breed == 0 ? 0.75f : breed == 2 ? 1.12f : 1f;
            var m = Matrix4x4.Scale(Vector3.one * s);
            Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 1.0f, 0)), new Vector3(0.5f, 0.5f, 1.3f), c);                   // body
            for (int k = 0; k < 4; k++)
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(k % 2 == 0 ? -0.17f : 0.17f, 0.38f, k < 2 ? -0.5f : 0.5f)), new Vector3(0.13f, 0.76f, 0.13f), c * 0.9f);
            Kit.Box(mb, m * Matrix4x4.TRS(new Vector3(0, 1.45f, -0.72f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.28f, 0.7f, 0.32f), c);   // neck
            Kit.Box(mb, m * Matrix4x4.TRS(new Vector3(0, 1.75f, -1.0f), Quaternion.Euler(20, 0, 0), Vector3.one), new Vector3(0.26f, 0.28f, 0.55f), c);   // head
            Kit.Box(mb, m * Matrix4x4.TRS(new Vector3(0, 1.62f, -0.6f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.08f, 0.75f, 0.2f), mane);
            Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, 1.1f, 0.65f), Quaternion.Euler(150, 0, 0), Vector3.one), 5, 0.09f, 0.02f, 0.6f, mane, 0.05f, 3); // tail
            for (int k = 0; k < 2; k++) Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(k == 0 ? -0.08f : 0.08f, 1.9f, -0.85f)), 3, 0.04f, 0f, 0.14f, c, 0.05f, 4 + k);
            if (breed == 2) Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 1.27f, -0.05f)), new Vector3(0.54f, 0.06f, 0.6f), Pal.H("8E1E3A")); // caparison
            if (breed == 4) Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, 1.92f, -1.2f), Quaternion.Euler(-60, 0, 0), Vector3.one), 6, 0.05f, 0f, 0.4f, Pal.H("FFD36B"), 0.03f, 6); // horn
            return mb.Build("horse");
        }

        public enum Worker { Innkeeper, Cook, Brewer, Smith, Barmaid, Bouncer, Scout, Stablehand }

        public static Mesh Staff(Worker w)
        {
            var mb = new MB();
            switch (w)
            {
                case Worker.Innkeeper:
                    Base(mb, Pal.H("4A3B2E"), Pal.H("7A4E2D"), Skins[0], Hair[1], Pal.H("3A2A1E"), false, 21);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.45f, -0.2f)), new Vector3(0.36f, 0.5f, 0.03f), Pal.H("F1E6D0")); // apron
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.82f, -0.18f)), 6, 0.05f, 0.14f, 0.12f, Hair[1], 0.05f, 22);      // beard
                    break;
                case Worker.Cook:
                    Base(mb, Pal.H("4A3B2E"), Pal.H("EDEDED"), Skins[2], Hair[0], Pal.H("C8483A"), false, 23);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.1f, 0)), 8, 0.2f, 0.26f, 0.3f, Color.white, 0.03f, 24);         // chef hat
                    Kit.Box(mb, Kit.TRS(new Vector3(0.35f, 0.65f, -0.1f), Quaternion.Euler(0, 0, -30), Vector3.one), new Vector3(0.04f, 0.5f, 0.04f), Pal.H("8A5A2B")); // ladle
                    break;
                case Worker.Barmaid:
                    Base(mb, Pal.H("4A3B2E"), Pal.H("8E1E3A"), Skins[4], Hair[3], Pal.H("F1E6D0"), true, 61);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.45f, -0.2f)), new Vector3(0.34f, 0.42f, 0.03f), Pal.H("F1E6D0"));
                    Kit.Ico(mb, Kit.TRS(new Vector3(0, 1.0f, 0.18f), Quaternion.identity, new Vector3(0.15f, 0.2f, 0.15f)), 1, Hair[3], 0.05f, 0.05f, 62); // bun
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.33f, 0.62f, -0.12f)), 8, 0.22f, 0.22f, 0.03f, Pal.H("8A5A33"), 0.05f, 63);        // tray
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.3f, 0.65f, -0.12f)), 6, 0.06f, 0.06f, 0.14f, Pal.H("E3A23A"), 0.05f, 64);
                    break;
                case Worker.Bouncer:
                    Base(mb, Pal.H("2B2B33"), Pal.H("3A3D42"), Skins[3], Hair[4], Pal.H("6B4423"), false, 65);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.36f, 0)), 7, 0.3f, 0.32f, 0.48f, Pal.H("3A3D42"), 0.05f, 66);              // big chest
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.62f, -0.24f)), new Vector3(0.5f, 0.12f, 0.12f), Pal.H("3A3D42"));             // crossed arms
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.78f, -0.18f)), 6, 0.06f, 0.15f, 0.2f, Hair[4], 0.05f, 67);
                    break;
                case Worker.Scout:
                    Base(mb, Pal.H("4A3B2E"), Pal.H("5E7A4A"), Skins[1], Hair[1], Pal.H("6B4423"), false, 68);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.06f, 0)), 8, 0.32f, 0.3f, 0.03f, Pal.H("6B4423"), 0.05f, 69);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.08f, 0)), 7, 0.18f, 0.12f, 0.16f, Pal.H("6B4423"), 0.05f, 70);
                    Kit.Box(mb, Kit.TRS(new Vector3(0.3f, 0.72f, -0.12f), Quaternion.Euler(0, 0, -50), Vector3.one), new Vector3(0.05f, 0.34f, 0.05f), Pal.H("C9A23B")); // spyglass
                    break;
                case Worker.Stablehand:
                    Base(mb, Pal.H("4A3B2E"), Pal.H("A9773F"), Skins[0], Hair[2], Pal.H("6B4423"), false, 71);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.08f, 0)), 8, 0.3f, 0.26f, 0.12f, Pal.H("D9B95A"), 0.05f, 72);              // straw hat
                    Kit.Box(mb, Kit.TRS(new Vector3(0.36f, 0.6f, -0.05f), Quaternion.Euler(0, 0, -10), Vector3.one), new Vector3(0.04f, 1.1f, 0.04f), Pal.H("8A5A33")); // pitchfork
                    break;
                case Worker.Smith:
                    Base(mb, Pal.H("3A2A1E"), Pal.H("5A5F66"), Skins[3], Hair[4], Pal.H("3A2A1E"), false, 27);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.45f, -0.2f)), new Vector3(0.38f, 0.55f, 0.03f), Pal.H("5B3A1E"));
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.78f, -0.18f)), 6, 0.06f, 0.16f, 0.22f, Hair[4], 0.05f, 28);
                    Kit.Box(mb, Kit.TRS(new Vector3(0.36f, 0.7f, -0.1f), Quaternion.Euler(0, 0, -20), Vector3.one), new Vector3(0.05f, 0.45f, 0.05f), Pal.H("6B4423"));
                    Kit.Box(mb, Kit.TRS(new Vector3(0.42f, 0.92f, -0.1f), Quaternion.Euler(0, 0, -20), Vector3.one), new Vector3(0.2f, 0.12f, 0.12f), Pal.H("3A3D42"));
                    break;
                default:
                    Base(mb, Pal.H("4A3B2E"), Pal.H("8A6F3E"), Skins[1], Hair[3], Pal.H("3A2A1E"), false, 25);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.45f, -0.2f)), new Vector3(0.36f, 0.5f, 0.03f), Pal.H("5B3A1E"));
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.8f, -0.18f)), 6, 0.06f, 0.17f, 0.2f, Hair[3], 0.05f, 26);
                    break;
            }
            return mb.Build("staff");
        }
    }
}
