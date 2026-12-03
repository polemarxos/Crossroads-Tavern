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
    
        // ------------------------------------------------------------------ training yard
        static readonly Vector3 YardO = new Vector3(-14.7f, 0, 3.3f);   // left of the north road
        public Vector3 YardPoint => YardO + new Vector3(1.4f, 2.6f, 2.4f);
        Transform yardT;
        int yardKey = -1;
        readonly List<Transform> confetti = new List<Transform>();
        readonly List<Vector3> confettiV = new List<Vector3>();
        Fig sparA, sparB;

        void UpdateExtras(float dt)
        {
            if (S.yard != yardKey || (S.yard > 0 && yardT == null)) { yardKey = S.yard; BuildYard(); }
            UpdateWonders();
            // two heroes sparring in the yard while anyone is home
            if (sparA != null)
            {
                float t = Time.time;
                sparA.go.transform.position = sparA.home + new Vector3(Mathf.Sin(t * 2.2f) * 0.25f, Mathf.Abs(Mathf.Sin(t * 6f)) * 0.04f, 0);
                sparB.go.transform.position = sparB.home + new Vector3(Mathf.Sin(t * 2.2f + 0.6f) * 0.25f, Mathf.Abs(Mathf.Sin(t * 6f + 1f)) * 0.04f, 0);
                bool show = !Sleeping;
                sparA.go.SetActive(show); sparB.go.SetActive(show);
            }
            for (int i = confetti.Count - 1; i >= 0; i--)
            {
                var c = confetti[i];
                if (c == null) { confetti.RemoveAt(i); confettiV.RemoveAt(i); continue; }
                var v = confettiV[i];
                v.y -= 3.5f * dt; v *= 1f - 0.8f * dt;
                confettiV[i] = v;
                c.position += v * dt;
                c.Rotate(200 * dt, 140 * dt, 0);
                if (c.position.y < 0.02f) { Destroy(c.gameObject); confetti.RemoveAt(i); confettiV.RemoveAt(i); }
            }
        }

        void BuildYard()
        {
            if (yardT != null) Destroy(yardT.gameObject);
            if (sparA != null) { Destroy(sparA.go); Destroy(sparB.go); sparA = sparB = null; }
            if (S.yard <= 0) return;
            yardT = new GameObject("Yard").transform;
            yardT.SetParent(world, false);
            var mb = new MB();
            Color wood = Pal.H("7A5232"), straw = Pal.H("D9B95A"), sand = Pal.H("C9B48A");
            float w = 2.8f, len = 4.8f;
            // sand floor + fence
            Bx(mb, YardO + new Vector3(0, 0.02f, 0), YardO + new Vector3(w, 0.05f, len), sand);
            for (int k = 0; k <= 6; k++)
            {
                float z = k * len / 6f;
                Kit.Cone(mb, Matrix4x4.Translate(YardO + new Vector3(w, 0, z)), 5, 0.06f, 0.05f, 0.7f, wood, 0.05f, k);
                Kit.Cone(mb, Matrix4x4.Translate(YardO + new Vector3(0.02f, 0, z)), 5, 0.06f, 0.05f, 0.7f, wood, 0.05f, k + 10);
                if (k < 6)
                {
                    Bx(mb, YardO + new Vector3(w - 0.03f, 0.45f, z), YardO + new Vector3(w + 0.03f, 0.53f, z + len / 6f), wood * 1.1f);
                    Bx(mb, YardO + new Vector3(-0.01f, 0.45f, z), YardO + new Vector3(0.05f, 0.53f, z + len / 6f), wood * 1.1f);
                }
            }
            Bx(mb, YardO + new Vector3(0, 0.45f, len - 0.03f), YardO + new Vector3(w, 0.53f, len + 0.03f), wood * 1.1f);
            // straw dummies, one per level (up to three), at the back
            int dummies = Mathf.Min(3, S.yard);
            for (int i = 0; i < dummies; i++)
            {
                var p = YardO + new Vector3(0.6f + i * 0.8f, 0, len - 0.6f);
                Kit.Cone(mb, Matrix4x4.Translate(p), 5, 0.05f, 0.05f, 1.3f, wood, 0.05f, 20 + i);
                Bx(mb, p + new Vector3(-0.3f, 0.85f, -0.03f), p + new Vector3(0.3f, 0.92f, 0.03f), wood);
                Kit.Ico(mb, Kit.TRS(p + new Vector3(0, 0.85f, 0), Quaternion.identity, new Vector3(0.2f, 0.3f, 0.16f)), 1, straw, 0.05f, 0.08f, 23 + i);
                Kit.Ico(mb, Kit.TRS(p + new Vector3(0, 1.3f, 0), Quaternion.identity, Vector3.one * 0.13f), 1, straw, 0.04f, 0.08f, 26 + i);
            }
            // an archery target from level 2
            if (S.yard >= 2)
            {
                var t = YardO + new Vector3(w - 0.4f, 0, 1.0f);
                Bx(mb, t + new Vector3(-0.04f, 0, -0.04f), t + new Vector3(0.04f, 0.6f, 0.04f), wood);
                Kit.Cone(mb, Kit.TRS(t + new Vector3(-0.05f, 0.85f, 0), Quaternion.Euler(0, 0, 90), Vector3.one), 12, 0.38f, 0.38f, 0.06f, straw, 0.03f, 30);
                Kit.Cone(mb, Kit.TRS(t + new Vector3(-0.06f, 0.85f, 0), Quaternion.Euler(0, 0, 90), Vector3.one), 12, 0.26f, 0.26f, 0.02f, Pal.H("C8483A"), 0.02f, 31);
                Kit.Cone(mb, Kit.TRS(t + new Vector3(-0.07f, 0.85f, 0), Quaternion.Euler(0, 0, 90), Vector3.one), 12, 0.13f, 0.13f, 0.02f, Pal.H("F2E6C8"), 0.02f, 32);
            }
            // a weapon rack from level 3
            if (S.yard >= 3)
            {
                var rk = YardO + new Vector3(0.4f, 0, 0.5f);
                Bx(mb, rk, rk + new Vector3(0.08f, 1.0f, 0.08f), wood);
                Bx(mb, rk + new Vector3(0, 0, 1.0f), rk + new Vector3(0.08f, 1.0f, 1.08f), wood);
                Bx(mb, rk + new Vector3(0, 0.9f, 0), rk + new Vector3(0.08f, 0.98f, 1.08f), wood);
                for (int k = 0; k < 4; k++) Kit.Box(mb, Kit.TRS(rk + new Vector3(0.1f, 0.5f, 0.2f + k * 0.22f), Quaternion.Euler(0, 0, 8), Vector3.one), new Vector3(0.03f, 0.9f, 0.05f), k % 2 == 0 ? Pal.H("C8CDD4") : wood * 1.2f);
            }
            // a banner from level 5
            if (S.yard >= 5)
            {
                var bp = YardO + new Vector3(w - 0.2f, 0, len - 0.2f);
                Kit.Cone(mb, Matrix4x4.Translate(bp), 5, 0.04f, 0.04f, 2.2f, wood, 0.05f, 40);
                Bx(mb, bp + new Vector3(-0.62f, 1.4f, -0.01f), bp + new Vector3(-0.02f, 2.1f, 0.02f), Sign.Board[Mathf.Clamp(S.signColor, 0, Sign.Board.Length - 1)]);
            }
            Obj(yardT, "yard", mb.Build("yard"));
            HitBox(yardT, "yard", YardO + new Vector3(w / 2, 0.8f, len / 2), new Vector3(w, 1.6f, len));
            // two sparring figures facing each other
            sparA = NewFig(Figures.Hero(new Hero { cls = HeroClass.Warrior, look = 4242, gender = 1 }, false), YardO + new Vector3(1.0f, 0.05f, 2.2f));
            sparB = NewFig(Figures.Hero(new Hero { cls = HeroClass.Rogue, look = 777, gender = 2 }, false), YardO + new Vector3(1.9f, 0.05f, 2.2f));
            sparA.go.transform.rotation = Quaternion.Euler(0, -90, 0);
            sparB.go.transform.rotation = Quaternion.Euler(0, 90, 0);
        }

        // ------------------------------------------------------------------ caravans
        static Mesh wagonMesh;

        static Mesh Wagon()
        {
            if (wagonMesh != null) return wagonMesh;
            var mb = new MB();
            Color wood = Pal.H("8A5A33");
            // body, canvas cover, wheels (front is -z, like the figures)
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.55f, 0.4f)), new Vector3(0.9f, 0.35f, 1.4f), wood);
            Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.72f, -0.28f), Quaternion.Euler(90, 0, 0), new Vector3(1, 1, 1)), 10, 0.46f, 0.46f, 1.36f, Pal.H("EDE3C8"), 0.04f, 3);
            for (int k = 0; k < 4; k++)
            {
                float x = k % 2 == 0 ? -0.5f : 0.5f, z = k < 2 ? -0.1f : 0.9f;
                Kit.Cone(mb, Kit.TRS(new Vector3(x - (x < 0 ? 0.04f : -0.04f) * 0, 0.3f, z), Quaternion.Euler(0, 0, 90), Vector3.one), 10, 0.28f, 0.28f, 0.08f, Pal.H("5A3A22"), 0.03f, 4 + k);
            }
            // a pony pulling it
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.6f, -0.85f)), new Vector3(0.32f, 0.32f, 0.75f), Pal.H("8A6A4A"));
            Kit.Box(mb, Kit.TRS(new Vector3(0, 0.88f, -1.25f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.2f, 0.42f, 0.22f), Pal.H("8A6A4A"));
            for (int k = 0; k < 4; k++) Kit.Box(mb, Matrix4x4.Translate(new Vector3(k % 2 == 0 ? -0.1f : 0.1f, 0.22f, k < 2 ? -1.1f : -0.6f)), new Vector3(0.08f, 0.44f, 0.08f), Pal.H("6B4F36"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.62f, -0.4f)), new Vector3(0.6f, 0.05f, 0.05f), wood);
            wagonMesh = mb.Build("wagon");
            return wagonMesh;
        }

        /// <summary>A wagon leaves by the door and rolls off down the road.</summary>
        public void SendWagon()
        {
            var go = Obj(people, "wagon", Wagon());
            var path = new[] { Door + new Vector3(-0.8f, 0, -0.8f), Cross + new Vector3(0.2f, 0, 0), RoadEnd };
            go.transform.position = path[0];
            walkers.Add(new Walker { go = go, path = path, t = 0 });
        }

        // ------------------------------------------------------------------ wedding confetti
        public void Celebrate()
        {
            Color[] cols = { Pal.H("FF8FB0"), Pal.H("FFD36B"), Pal.H("8FD8FF"), Pal.H("9BE07A"), Color.white };
            for (int i = 0; i < 60; i++)
            {
                var m2 = new MB();
                Kit.Box(m2, Matrix4x4.identity, new Vector3(0.12f, 0.12f, 0.02f), cols[i % cols.Length]);
                var go = Obj(people, "confetti", m2.Build("confetti"));
                go.transform.position = Door + new Vector3(-1.2f + Random.value * 0.4f, 2.6f, -1.2f + Random.value * 0.4f);
                confetti.Add(go.transform);
                confettiV.Add(new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2f, 5f), Random.Range(-2.5f, 1f)));
            }
        }

        /// <summary>Rebuilds the seasonal decorations (after buying from the festival stall).</summary>
        public void RefreshFestival() { seasonKey = -3; }
}
}
