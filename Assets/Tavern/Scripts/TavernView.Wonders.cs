using UnityEngine;

namespace Tavern
{
    /// <summary>The four Tavern Wonders on the island, growing stage by stage, with scaffolding while a stage is built.</summary>
    public partial class TavernView
    {
        public static readonly Vector3[] WonderO =
        {
            new Vector3(3.4f, 0, 11.8f),     // Castle Keep, behind the tavern
            new Vector3(-4.6f, 0, 11.8f),    // Cathedral, behind the tavern on the left
            new Vector3(8.9f, 0, 11.6f),     // Sky Harbour, the back-right edge
            new Vector3(-13.6f, 0, 12.2f),   // Wizard Tower, left of the north road
        };
        static readonly Vector2[] WonderHalf = { new Vector2(3.2f, 2.8f), new Vector2(3.0f, 2.8f), new Vector2(2.4f, 3.4f), new Vector2(1.7f, 2.4f) };

        Transform wondersT;
        int wonderKey = -1;

        public Vector3 WonderPoint(int w) => WonderO[w] + new Vector3(0, w == Wonders.Harbour ? 3.0f : 4.5f + 0.6f * Wonders.Lv(S, w), 0);

        /// <summary>Trees and grass stay off a wonder's plot once it's started.</summary>
        bool WonderClear(Vector3 p)
        {
            int mask = Wonders.StartedMask(S);
            for (int w = 0; w < Wonders.Count; w++)
                if ((mask & (1 << w)) != 0 && Mathf.Abs(p.x - WonderO[w].x) < WonderHalf[w].x + 0.4f && Mathf.Abs(p.z - WonderO[w].z) < WonderHalf[w].y + 0.4f) return true;
            return false;
        }

        void UpdateWonders()
        {
            int key = 0;
            for (int w = 0; w < Wonders.Count; w++) key = key * 7 + Wonders.Lv(S, w);
            key = key * 8 + (S.wonderBuild + 1);
            if (key == wonderKey && wondersT != null) return;
            wonderKey = key;
            if (wondersT != null) Destroy(wondersT.gameObject);
            wondersT = new GameObject("Wonders").transform;
            wondersT.SetParent(world, false);
            var mb = new MB();
            for (int w = 0; w < Wonders.Count; w++)
            {
                int lv = Wonders.Lv(S, w);
                bool building = S.wonderBuild == w;
                if (lv == 0 && !building) continue;
                var o = WonderO[w];
                // a cleared, paved plot
                Bx(mb, o + new Vector3(-WonderHalf[w].x, 0.01f, -WonderHalf[w].y), o + new Vector3(WonderHalf[w].x, 0.06f, WonderHalf[w].y), Pal.H("A89C88"));
                switch (w)
                {
                    case Wonders.Castle: Castle(mb, o, lv); break;
                    case Wonders.Cathedral: Cathedral(mb, o, lv); break;
                    case Wonders.Harbour: Harbour(mb, o, lv); break;
                    default: Tower(mb, o, lv); break;
                }
                if (building) Scaffold(mb, o, WonderHalf[w] * 0.8f, 1.6f + lv * 1.3f);
                HitBox(wondersT, "wonder", o + new Vector3(0, 2f, 0), new Vector3(WonderHalf[w].x * 2, 4f, WonderHalf[w].y * 2));
            }
            Obj(wondersT, "wonders", mb.Build("wonders"));
            // lights for finished stages
            if (Wonders.Lv(S, Wonders.Cathedral) >= 4) Glow(wondersT, WonderO[1] + new Vector3(0, 3.6f, -2.75f), 1.1f, new Color(1f, 0.75f, 0.4f, 0.8f), true);
            if (Wonders.Lv(S, Wonders.Tower) >= 3) for (int k = 0; k < 3; k++) Glow(wondersT, WonderO[3] + new Vector3(0, 2.4f + k * 1.6f, -1.06f), 0.5f, new Color(0.7f, 0.5f, 1f, 0.8f), true);
            if (Wonders.Lv(S, Wonders.Tower) >= 5) Glow(wondersT, WonderO[3] + new Vector3(0, 10.3f, 0), 2.2f, new Color(0.6f, 0.4f, 1f, 0.9f), true);
            if (Wonders.Lv(S, Wonders.Harbour) >= 4) Glow(wondersT, WonderO[2] + new Vector3(1.6f, 4.3f, -2.6f), 1.2f, new Color(1f, 0.8f, 0.4f, 0.9f), true);
            if (Wonders.Lv(S, Wonders.Castle) >= 5) Glow(wondersT, WonderO[0] + new Vector3(0, 7.2f, 0), 1.0f, new Color(1f, 0.85f, 0.4f, 0.8f), true);
        }

        static readonly Color Stone = new Color(0.62f, 0.6f, 0.56f), StoneD = new Color(0.48f, 0.46f, 0.43f), Slate = new Color(0.3f, 0.32f, 0.4f), Gold = new Color(0.9f, 0.72f, 0.3f), Timber = new Color(0.45f, 0.3f, 0.18f);

        static void Crenels(MB mb, Vector3 a, Vector3 b, float y, Color c)
        {
            var d = b - a; int n = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / 0.6f));
            for (int i = 0; i <= n; i += 2)
            {
                var p = Vector3.Lerp(a, b, i / (float)n);
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0, y + 0.18f, 0)), new Vector3(0.35f, 0.36f, 0.35f), c);
            }
        }

        void Castle(MB mb, Vector3 o, int lv)
        {
            float wallH = lv >= 2 ? 2.4f : lv >= 1 ? 1.2f : 0f;
            if (wallH > 0)
            {
                float hx = 2.8f, hz = 2.4f, t = 0.35f;
                Bx(mb, o + new Vector3(-hx, 0, -hz), o + new Vector3(hx, wallH, -hz + t), Stone);
                Bx(mb, o + new Vector3(-hx, 0, hz - t), o + new Vector3(hx, wallH, hz), Stone);
                Bx(mb, o + new Vector3(-hx, 0, -hz), o + new Vector3(-hx + t, wallH, hz), StoneD);
                Bx(mb, o + new Vector3(hx - t, 0, -hz), o + new Vector3(hx, wallH, hz), StoneD);
                if (lv >= 2)
                {
                    Crenels(mb, o + new Vector3(-hx, 0, -hz + 0.17f), o + new Vector3(hx, 0, -hz + 0.17f), wallH, Stone);
                    Bx(mb, o + new Vector3(-0.6f, 0, -hz - 0.02f), o + new Vector3(0.6f, 1.5f, -hz + 0.4f), Timber);   // gate
                }
            }
            if (lv >= 3)
            {
                Bx(mb, o + new Vector3(-1.2f, 0, -1.0f), o + new Vector3(1.2f, 5.0f, 1.4f), Stone);
                Crenels(mb, o + new Vector3(-1.2f, 0, -1.0f), o + new Vector3(1.2f, 0, -1.0f), 5.0f, Stone);
                for (int k = 0; k < 3; k++) Bx(mb, o + new Vector3(-0.8f + k * 0.7f, 3.4f, -1.04f), o + new Vector3(-0.6f + k * 0.7f, 4.0f, -0.98f), new Color(0.15f, 0.12f, 0.1f));
            }
            if (lv >= 4)
                for (int k = 0; k < 4; k++)
                {
                    var c = o + new Vector3(k % 2 == 0 ? -2.7f : 2.7f, 0, k < 2 ? -2.3f : 2.3f);
                    Kit.Cone(mb, Matrix4x4.Translate(c), 8, 0.6f, 0.6f, 3.4f, StoneD, 0.04f, 60 + k);
                    Kit.Cone(mb, Matrix4x4.Translate(c + Vector3.up * 3.4f), 8, 0.75f, 0f, 1.4f, Slate, 0.04f, 64 + k);
                }
            if (lv >= 5)
            {
                Color flag = Sign.Board[Mathf.Clamp(S.signColor, 0, Sign.Board.Length - 1)];
                Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(0, 5.0f, 0.2f)), 5, 0.05f, 0.05f, 2.2f, Timber, 0.02f, 70);
                Bx(mb, o + new Vector3(0.05f, 6.3f, 0.18f), o + new Vector3(1.2f, 7.0f, 0.22f), flag);
                Kit.Ico(mb, Kit.TRS(o + new Vector3(0, 7.25f, 0.2f), Quaternion.identity, Vector3.one * 0.15f), 0, Gold, 0f, 0.02f, 71);
            }
        }

        void Cathedral(MB mb, Vector3 o, int lv)
        {
            Color wall = new Color(0.82f, 0.78f, 0.7f);
            float h = lv >= 2 ? 3.0f : lv >= 1 ? 1.5f : 0f;
            if (h > 0)
            {
                Bx(mb, o + new Vector3(-1.6f, 0, -2.4f), o + new Vector3(1.6f, h, 2.4f), wall);
                if (lv >= 2)
                {
                    // pitched roof: a 4-sided cone squashed along x
                    Kit.Cone(mb, Kit.TRS(o + new Vector3(0, h, 0), Quaternion.Euler(0, 45, 0), new Vector3(1.0f, 1, 1.45f)), 4, 2.6f, 0f, 1.8f, Slate, 0.04f, 80);
                    for (int k = 0; k < 4; k++) Bx(mb, o + new Vector3(-1.64f, 1.0f, -1.6f + k * 1.1f), o + new Vector3(-1.58f, 2.4f, -1.2f + k * 1.1f), new Color(0.35f, 0.45f, 0.7f));
                }
            }
            if (lv >= 3) Bx(mb, o + new Vector3(-1.0f, 0, -3.0f), o + new Vector3(1.0f, 6.0f, -1.8f), wall);
            if (lv >= 4)
            {
                Kit.Cone(mb, Kit.TRS(o + new Vector3(0, 6.0f, -2.4f), Quaternion.Euler(0, 45, 0), Vector3.one), 4, 1.4f, 0f, 3.0f, Slate, 0.04f, 81);
                Kit.Cone(mb, Kit.TRS(o + new Vector3(0, 3.6f, -3.02f), Quaternion.Euler(90, 0, 0), Vector3.one), 12, 0.5f, 0.5f, 0.04f, new Color(0.9f, 0.55f, 0.35f), 0.03f, 82);
            }
            if (lv >= 5)
            {
                Bx(mb, o + new Vector3(-0.05f, 9.0f, -2.45f), o + new Vector3(0.05f, 9.9f, -2.35f), Gold);
                Bx(mb, o + new Vector3(-0.3f, 9.5f, -2.45f), o + new Vector3(0.3f, 9.6f, -2.35f), Gold);
                Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(0, 4.9f, -2.4f)), 8, 0.35f, 0.15f, 0.45f, Gold, 0.03f, 83);   // the bell
            }
        }

        void Harbour(MB mb, Vector3 o, int lv)
        {
            if (lv >= 1)
            {
                // a timber pier reaching past the island's edge
                Bx(mb, o + new Vector3(-0.8f, 0.05f, -1.0f), o + new Vector3(4.8f, 0.22f, 0.4f), Timber);
                for (int k = 0; k < 4; k++) Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(0.4f + k * 1.4f, -1.4f, -0.9f)), 5, 0.1f, 0.1f, 1.7f, Timber * 0.8f, 0.03f, 90 + k);
            }
            if (lv >= 2)
            {
                Bx(mb, o + new Vector3(-2.2f, 0, 0.8f), o + new Vector3(0.6f, 2.0f, 3.2f), new Color(0.55f, 0.4f, 0.28f));
                Kit.Cone(mb, Kit.TRS(o + new Vector3(-0.8f, 2.0f, 2.0f), Quaternion.Euler(0, 45, 0), new Vector3(1.0f, 1, 0.85f)), 4, 2.0f, 0f, 1.0f, new Color(0.6f, 0.25f, 0.2f), 0.04f, 95);
            }
            if (lv >= 3)
            {
                // a crane and crates
                Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(1.0f, 0, -1.5f)), 5, 0.1f, 0.1f, 3.4f, Timber, 0.03f, 96);
                Bx(mb, o + new Vector3(1.0f, 3.3f, -1.55f), o + new Vector3(3.4f, 3.45f, -1.45f), Timber);
                for (int k = 0; k < 3; k++) Kit.Box(mb, Matrix4x4.Translate(o + new Vector3(-1.6f + k * 0.55f, 0.25f + (k == 1 ? 0.5f : 0), -1.6f)), Vector3.one * 0.5f, new Color(0.65f, 0.5f, 0.3f));
            }
            if (lv >= 4)
            {
                // a beacon on a stone post at the end of the pier
                Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(1.6f, 0, -2.6f)), 6, 0.35f, 0.25f, 4.0f, Stone, 0.04f, 97);
                Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(1.6f, 4.0f, -2.6f)), 6, 0.4f, 0.0f, 0.6f, new Color(0.6f, 0.25f, 0.2f), 0.04f, 98);
            }
            if (lv >= 5)
            {
                // a sky ship moored at the pier
                var sp = o + new Vector3(5.8f, 0.8f, -0.3f);
                Kit.Box(mb, Matrix4x4.Translate(sp), new Vector3(1.4f, 0.9f, 4.2f), new Color(0.5f, 0.32f, 0.18f));
                Kit.Cone(mb, Kit.TRS(sp + new Vector3(0, -0.45f, 2.1f), Quaternion.Euler(90, 0, 0), new Vector3(1, 1, 0.6f)), 4, 0.7f, 0.0f, 1.0f, new Color(0.5f, 0.32f, 0.18f), 0.04f, 99);
                Kit.Cone(mb, Matrix4x4.Translate(sp + new Vector3(0, 0.45f, 0)), 5, 0.08f, 0.06f, 3.6f, Timber, 0.03f, 100);
                Kit.Box(mb, Matrix4x4.Translate(sp + new Vector3(0, 2.6f, 0.1f)), new Vector3(0.05f, 2.2f, 2.6f), new Color(0.95f, 0.92f, 0.85f));
                Kit.Ico(mb, Kit.TRS(sp + new Vector3(0, 4.4f, 0), Quaternion.identity, new Vector3(1.0f, 0.55f, 2.2f)), 1, new Color(0.85f, 0.4f, 0.35f), 0.03f, 0.04f, 101);   // the balloon
            }
        }

        void Tower(MB mb, Vector3 o, int lv)
        {
            Color st = new Color(0.45f, 0.42f, 0.55f);
            float h = Mathf.Min(lv, 3) * 2.2f;
            if (h > 0) Kit.Cone(mb, Matrix4x4.Translate(o), 10, 1.3f, 1.05f, h, st, 0.05f, 110);
            if (lv >= 4)
            {
                Kit.Cone(mb, Matrix4x4.Translate(o + Vector3.up * h), 10, 1.4f, 0f, 3.0f, new Color(0.35f, 0.25f, 0.6f), 0.04f, 111);
                Kit.Ico(mb, Kit.TRS(o + Vector3.up * (h + 3.1f), Quaternion.identity, Vector3.one * 0.14f), 0, Gold, 0f, 0.02f, 112);
            }
            if (lv >= 5) Kit.Ico(mb, Kit.TRS(o + Vector3.up * 10.3f, Quaternion.Euler(0, 30, 20), new Vector3(0.35f, 0.6f, 0.35f)), 0, new Color(0.75f, 0.6f, 1f), 0f, 0.05f, 113);
        }

        static void Scaffold(MB mb, Vector3 o, Vector2 half, float h)
        {
            Color wood = new Color(0.6f, 0.45f, 0.28f);
            for (int k = 0; k < 4; k++)
            {
                var c = o + new Vector3(k % 2 == 0 ? -half.x : half.x, 0, k < 2 ? -half.y : half.y);
                Kit.Cone(mb, Matrix4x4.Translate(c), 4, 0.06f, 0.06f, h, wood, 0.03f, 120 + k);
            }
            for (float y = 1f; y < h; y += 1.2f)
            {
                Bx(mb, o + new Vector3(-half.x, y, -half.y - 0.05f), o + new Vector3(half.x, y + 0.08f, -half.y + 0.05f), wood);
                Bx(mb, o + new Vector3(-half.x - 0.05f, y, -half.y), o + new Vector3(-half.x + 0.05f, y + 0.08f, half.y), wood);
                Bx(mb, o + new Vector3(half.x - 0.05f, y, -half.y), o + new Vector3(half.x + 0.05f, y + 0.08f, half.y), wood);
            }
            Kit.Box(mb, Matrix4x4.Translate(o + new Vector3(half.x + 0.6f, 0.3f, -half.y - 0.4f)), new Vector3(0.9f, 0.6f, 0.6f), new Color(0.7f, 0.68f, 0.64f));   // stone blocks waiting
        }
    }
}
