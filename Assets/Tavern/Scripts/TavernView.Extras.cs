using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>0.7.0: the named sign over the door, room lamps at night, heroes asleep in their beds.</summary>
    public partial class TavernView
    {
        readonly List<KeyValuePair<Light, float>> roomLights = new List<KeyValuePair<Light, float>>();
        Transform signT;

        public Vector3 SignPoint => new Vector3(-W / 2 - Wall - 0.95f, 3.25f, Door.z - 1.2f);

        // ------------------------------------------------------------------ sign
        public void RefreshSign() { BuildSign(); }

        void BuildSign()
        {
            if (signT != null) Destroy(signT.gameObject);
            signT = new GameObject("Sign").transform;
            signT.SetParent(world, false);
            var mb = new MB();
            float x0 = -W / 2 - Wall;
            float z = Door.z - 1.24f;
            Color board = Sign.Board[Mathf.Clamp(S.signColor, 0, Sign.Board.Length - 1)];
            Color gold = Pal.H("E3B04A");
            Bx(mb, new Vector3(x0 - 1.5f, 2.2f, z), new Vector3(x0 - 0.4f, 2.95f, z + 0.06f), board);
            // a gilded rim
            Bx(mb, new Vector3(x0 - 1.53f, 2.17f, z + 0.01f), new Vector3(x0 - 0.37f, 2.22f, z + 0.05f), gold);
            Bx(mb, new Vector3(x0 - 1.53f, 2.93f, z + 0.01f), new Vector3(x0 - 0.37f, 2.98f, z + 0.05f), gold);
            // chains
            Bx(mb, new Vector3(x0 - 1.42f, 2.95f, z + 0.02f), new Vector3(x0 - 1.39f, 3.0f, z + 0.04f), Pal.H("2B2B2B"));
            Bx(mb, new Vector3(x0 - 0.51f, 2.95f, z + 0.02f), new Vector3(x0 - 0.48f, 3.0f, z + 0.04f), Pal.H("2B2B2B"));
            var c = new Vector3(x0 - 0.95f, 2.575f, z - 0.03f);
            switch (S.emblem)
            {
                case 1: // sword
                    Bx(mb, c + new Vector3(-0.035f, -0.12f, -0.03f), c + new Vector3(0.035f, 0.3f, 0f), Pal.H("D9DEE5"));
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(0, 0.3f, -0.015f), Quaternion.identity, new Vector3(1, 1, 0.4f)), 4, 0.05f, 0.0f, 0.08f, Pal.H("D9DEE5"), 0.02f, 3);
                    Bx(mb, c + new Vector3(-0.16f, -0.16f, -0.04f), c + new Vector3(0.16f, -0.11f, 0f), gold);
                    Bx(mb, c + new Vector3(-0.03f, -0.3f, -0.04f), c + new Vector3(0.03f, -0.16f, 0f), Pal.H("5A3A22"));
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0, -0.32f, -0.02f), Quaternion.identity, Vector3.one * 0.045f), 1, gold, 0f, 0.04f, 4);
                    break;
                case 2: // dragon: body, head and two wings
                    Color red = Pal.H("C8483A");
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0, -0.06f, -0.04f), Quaternion.identity, new Vector3(0.16f, 0.1f, 0.05f)), 1, red, 0.05f, 0.06f, 7);
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0.2f, 0.06f, -0.04f), Quaternion.identity, new Vector3(0.07f, 0.06f, 0.05f)), 1, red, 0.05f, 0.06f, 8);
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(-0.05f, 0.0f, -0.03f), Quaternion.Euler(0, 0, 35), new Vector3(1, 1, 0.2f)), 3, 0.13f, 0.0f, 0.3f, red * 0.85f, 0.04f, 9);
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(0.06f, 0.0f, -0.03f), Quaternion.Euler(0, 0, -25), new Vector3(1, 1, 0.2f)), 3, 0.11f, 0.0f, 0.26f, red * 0.85f, 0.04f, 10);
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(-0.15f, -0.08f, -0.03f), Quaternion.Euler(0, 0, 100), new Vector3(1, 1, 0.3f)), 4, 0.03f, 0.0f, 0.2f, red, 0.04f, 11);
                    break;
                case 3: // crown
                    Bx(mb, c + new Vector3(-0.2f, -0.15f, -0.04f), c + new Vector3(0.2f, -0.02f, 0f), gold);
                    for (int i = 0; i < 3; i++)
                    {
                        var p = c + new Vector3(-0.15f + i * 0.15f, -0.02f, -0.02f);
                        Kit.Cone(mb, Kit.TRS(p, Quaternion.identity, new Vector3(1, 1, 0.4f)), 4, 0.06f, 0.0f, i == 1 ? 0.24f : 0.17f, gold, 0.03f, 12 + i);
                        Kit.Ico(mb, Kit.TRS(p + new Vector3(0, i == 1 ? 0.25f : 0.18f, 0), Quaternion.identity, Vector3.one * 0.03f), 1, Pal.H("C8483A"), 0f, 0.04f, 15 + i);
                    }
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0, -0.085f, -0.05f), Quaternion.identity, Vector3.one * 0.035f), 1, Pal.H("6FB7FF"), 0f, 0.04f, 18);
                    break;
                case 4: // moon: a pale disc with a board-coloured disc cutting the crescent
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(0, 0, -0.02f), Quaternion.Euler(90, 0, 0), Vector3.one), 16, 0.24f, 0.24f, 0.02f, Pal.H("F3E6B0"), 0.02f, 19);
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(0.1f, 0.06f, -0.04f), Quaternion.Euler(90, 0, 0), Vector3.one), 16, 0.21f, 0.21f, 0.02f, board, 0.0f, 20);
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0.28f, -0.2f, -0.03f), Quaternion.identity, Vector3.one * 0.025f), 0, Pal.H("FFF3C0"), 0f, 0.02f, 21);
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0.2f, 0.25f, -0.03f), Quaternion.identity, Vector3.one * 0.02f), 0, Pal.H("FFF3C0"), 0f, 0.02f, 22);
                    break;
                default: // tankard with foam
                    Kit.Cone(mb, Kit.TRS(c + new Vector3(0, -0.225f, 0), Quaternion.identity, Vector3.one), 7, 0.16f, 0.16f, 0.42f, Pal.H("E3A23A"), 0.05f, 5);
                    Kit.Ico(mb, Kit.TRS(c + new Vector3(0, 0.225f, 0), Quaternion.identity, new Vector3(0.2f, 0.1f, 0.2f)), 1, Color.white, 0.1f, 0.04f, 6);
                    break;
            }
            Obj(signT, "board", mb.Build("sign"));
        }

        // ------------------------------------------------------------------ night
        void RoomLightsAtNight(float night)
        {
            roomLights.RemoveAll(kv => kv.Key == null);
            foreach (var kv in roomLights)
            {
                kv.Key.intensity = kv.Value * Mathf.Lerp(0.85f, 1.9f, night);
                kv.Key.range = Mathf.Lerp(5.5f, 7f, night);
            }
        }

        /// <summary>Heroes go to bed between 23:00 and 06:00 (follows the sky preview too).</summary>
        static bool Sleeping { get { float h = DayTime.VisualHour; return h >= 23f || h < 6f; } }

        static Vector3 BedPoint(Vector3 o, int tier)
        {
            float bx = o.x + 0.25f;
            return tier <= 0 ? new Vector3(bx + 1.75f, o.y + 0.3f, D - 1.0f) : new Vector3(bx + 1.0f, o.y + 0.66f, D - (tier >= 3 ? 2.05f : 1.95f));
        }

        static readonly Quaternion LieBed = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 180, 0);       // head towards the pillow (+z), face up
        static readonly Quaternion LieCot = Quaternion.Euler(0, -90, 0) * LieBed;                            // head towards -x

        void Sleep(Fig f)
        {
            f.go.transform.position = f.target;
            f.go.transform.rotation = f.state <= 0 ? LieCot : LieBed;
        }
    }
}
