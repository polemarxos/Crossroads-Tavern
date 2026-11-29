using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    /// <summary>Shared material + per-object tint/glow through property blocks.</summary>
    public static class Mat
    {
        static Material shared;
        static MaterialPropertyBlock mpb;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmId = Shader.PropertyToID("_Emission");

        public static Material Shared
        {
            get
            {
                if (shared != null) return shared;
                var sh = Resources.Load<Shader>("LowPoly");
                if (sh == null) sh = Shader.Find("GolemForge/LowPoly");
                if (sh == null) sh = Shader.Find("Diffuse");
                shared = new Material(sh) { enableInstancing = true };
                return shared;
            }
        }

        public static GameObject Make(string name, Mesh mesh, Transform parent = null, bool shadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Shared;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        public static void Set(Renderer r, Color tint, float glow)
        {
            if (r == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetColor(ColorId, tint);
            mpb.SetFloat(EmId, Mathf.Clamp01(glow));
            r.SetPropertyBlock(mpb);
        }
    }

    /// <summary>Every low-poly model in the game, built in code and cached.</summary>
    public static class Models
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Action<MB> build)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            var mb = new MB();
            build(mb);
            m = mb.Build(key);
            cache[key] = m;
            return m;
        }

        static Matrix4x4 T(float x, float y, float z, float sx, float sy, float sz) => Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity, new Vector3(sx, sy, sz));
        static Matrix4x4 TR(Vector3 p, Vector3 euler, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(euler), s);

        // ---------------- runes ----------------

        public static Mesh Rune(Elem e, int tier) => Cached("rune" + (int)e + "_" + tier, mb =>
        {
            Color c = Elems.Col[(int)e], d = Elems.Dark[(int)e];
            float s = 0.32f + tier * 0.07f;
            // base plinth
            Kit.Cone(mb, Matrix4x4.identity, 6, 0.42f, 0.36f, 0.1f, Pal.H("3A3631"), 0.08f, 3);
            switch (e)
            {
                case Elem.Stone:
                    Kit.Ico(mb, TR(new Vector3(0, 0.1f + s * 0.7f, 0), new Vector3(0, 20, 0), new Vector3(s, s * 0.85f, s)), 0, c, 0.22f, 0.18f, 11 + tier);
                    break;
                case Elem.Ember:
                    Kit.Ico(mb, T(0, 0.1f + s * 0.45f, 0, s * 0.8f, s * 0.6f, s * 0.8f), 0, d, 0.1f, 0.1f, 4);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.1f + s * 0.5f, 0), Quaternion.Euler(0, 15, 0), Vector3.one), 5, s * 0.62f, 0f, s * 2.0f, c, 0.15f, 5 + tier);
                    break;
                case Elem.Frost:
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.1f, 0), Quaternion.identity, Vector3.one), 6, s * 0.15f, s * 0.55f, s * 0.9f, d, 0.08f, 6);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.1f + s * 0.9f, 0), Quaternion.identity, Vector3.one), 6, s * 0.55f, 0f, s * 1.3f, c, 0.12f, 7 + tier);
                    break;
                default:
                    Kit.Ico(mb, T(0, 0.1f + s * 0.7f, 0, s, s * 0.9f, s), 1, c, 0.12f, 0.2f, 8 + tier);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f;
                        Kit.Cone(mb, TR(new Vector3(0, 0.1f + s * 1.4f, 0), new Vector3(35, a, 0), Vector3.one), 3, s * 0.25f, 0f, s * 0.7f, d, 0.1f, 9 + i);
                    }
                    break;
            }
            // tier pips around the plinth
            for (int i = 0; i < tier; i++)
            {
                float a = (i - (tier - 1) * 0.5f) * 0.55f - Mathf.PI * 0.5f;
                Kit.Box(mb, T(Mathf.Cos(a) * 0.38f, 0.12f, Mathf.Sin(a) * 0.38f, 0.1f, 0.06f, 0.1f), Pal.H("FFE37A"));
            }
            if (tier >= 4)
                Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.1f + s * 2.3f, 0), Quaternion.identity, Vector3.one), 5, 0.12f, 0f, 0.2f, Pal.H("FFE37A"), 0.05f, 1);
        });

        public static Mesh Tile() => Cached("tile", mb =>
        {
            Kit.Box(mb, T(0, -0.05f, 0, 1.08f, 0.1f, 1.08f), Pal.H("4A4540"));
            Kit.Box(mb, T(0, 0.005f, 0, 0.94f, 0.02f, 0.94f), Pal.H("5A544D"));
        });

        public static Mesh Curse() => Cached("curse", mb =>
        {
            Color c = Pal.H("9C4DFF");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Kit.Box(mb, TR(new Vector3(Mathf.Cos(a) * 0.36f, 0.45f, Mathf.Sin(a) * 0.36f), new Vector3(0, -a * Mathf.Rad2Deg, 0), new Vector3(0.07f, 0.9f, 0.07f)), c);
            }
            Kit.Cone(mb, T(0, 0.9f, 0, 1, 1, 1), 4, 0.52f, 0f, 0.3f, c, 0.1f, 2);
        });

        // ---------------- golems ----------------

        /// <summary>variant: 0 normal, 1 armored, 2 aura, 3 giant, 4 elite</summary>
        public static Mesh Golem(Elem e, int variant) => Cached("golem" + (int)e + "_" + variant, mb =>
        {
            Color c = Elems.Col[(int)e], d = Elems.Dark[(int)e];
            Color body = e == Elem.Stone ? c : Color.Lerp(Pal.H("8C8273"), c, 0.35f);
            int seed = 20 + (int)e * 7;
            // legs
            Kit.Box(mb, T(-0.22f, 0.25f, 0, 0.24f, 0.5f, 0.26f), Color.Lerp(body, Color.black, 0.2f));
            Kit.Box(mb, T(0.22f, 0.25f, 0, 0.24f, 0.5f, 0.26f), Color.Lerp(body, Color.black, 0.2f));
            // torso
            Kit.Ico(mb, T(0, 0.85f, 0, 0.55f, 0.5f, 0.42f), 1, body, 0.16f, 0.14f, seed);
            // glowing core
            Kit.Ico(mb, T(0, 0.88f, 0.34f, 0.15f, 0.15f, 0.1f), 0, c, 0f, 0f, 1);
            // head
            Kit.Box(mb, TR(new Vector3(0, 1.42f, 0.04f), new Vector3(0, 0, 0), new Vector3(0.34f, 0.28f, 0.32f)), body);
            Kit.Box(mb, T(-0.08f, 1.45f, 0.2f, 0.07f, 0.05f, 0.03f), Pal.H("FFF3B0"));
            Kit.Box(mb, T(0.08f, 1.45f, 0.2f, 0.07f, 0.05f, 0.03f), Pal.H("FFF3B0"));
            // arms
            Kit.Box(mb, TR(new Vector3(-0.62f, 0.78f, 0.05f), new Vector3(0, 0, -8), new Vector3(0.22f, 0.62f, 0.24f)), body);
            Kit.Box(mb, TR(new Vector3(0.62f, 0.78f, 0.05f), new Vector3(0, 0, 8), new Vector3(0.22f, 0.62f, 0.24f)), body);
            Kit.Ico(mb, T(-0.66f, 0.42f, 0.07f, 0.17f, 0.17f, 0.17f), 0, Color.Lerp(body, Color.black, 0.15f), 0.1f, 0.1f, seed + 1);
            Kit.Ico(mb, T(0.66f, 0.42f, 0.07f, 0.17f, 0.17f, 0.17f), 0, Color.Lerp(body, Color.black, 0.15f), 0.1f, 0.1f, seed + 2);

            // element accents on the shoulders
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 sh = new Vector3(side * 0.45f, 1.15f, 0);
                switch (e)
                {
                    case Elem.Stone: Kit.Ico(mb, Matrix4x4.TRS(sh, Quaternion.identity, Vector3.one * 0.22f), 0, d, 0.25f, 0.15f, seed + side + 5); break;
                    case Elem.Ember:
                        Kit.Cone(mb, TR(sh, new Vector3(0, 0, -side * 15), Vector3.one), 5, 0.12f, 0f, 0.42f, c, 0.12f, seed + side);
                        break;
                    case Elem.Frost:
                        Kit.Cone(mb, TR(sh, new Vector3(0, 0, -side * 25), Vector3.one), 4, 0.08f, 0f, 0.5f, Pal.H("D8F3FF"), 0.08f, seed + side);
                        Kit.Cone(mb, TR(sh + new Vector3(0, 0, -0.12f), new Vector3(-20, 0, -side * 40), Vector3.one), 4, 0.06f, 0f, 0.34f, c, 0.08f, seed + side + 3);
                        break;
                    default:
                        Kit.Ico(mb, Matrix4x4.TRS(sh + Vector3.up * 0.05f, Quaternion.identity, Vector3.one * 0.2f), 1, c, 0.2f, 0.25f, seed + side + 9);
                        break;
                }
            }

            if (variant == 1) // armor plates
            {
                Kit.Box(mb, T(0, 0.9f, 0.3f, 0.62f, 0.5f, 0.12f), Pal.H("6E7279"));
                Kit.Box(mb, T(-0.45f, 1.12f, 0, 0.3f, 0.1f, 0.34f), Pal.H("7D828A"));
                Kit.Box(mb, T(0.45f, 1.12f, 0, 0.3f, 0.1f, 0.34f), Pal.H("7D828A"));
            }
            if (variant == 2) // banner pole for the war aura
            {
                Kit.Box(mb, T(0, 1.55f, -0.32f, 0.05f, 1.1f, 0.05f), Pal.H("5D4632"));
                Kit.Box(mb, T(0.18f, 1.85f, -0.32f, 0.32f, 0.36f, 0.02f), c);
            }
            if (variant == 4) // crown
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.15f, 1.56f, Mathf.Sin(a) * 0.15f + 0.04f), Quaternion.identity, Vector3.one), 3, 0.06f, 0f, 0.2f, Pal.H("FFD54F"), 0.05f, i);
                }
            }
        });

        // ---------------- enemies ----------------

        public static Mesh Enemy(EnemyKind k) => Cached("enemy" + (int)k, mb =>
        {
            Color skin = Pal.H("4B3A5E"), dark = Pal.H("2B2236"), eye = Pal.H("FF3B3B");
            switch (k)
            {
                case EnemyKind.Swarmling:
                    Kit.Ico(mb, T(0, 0.32f, 0, 0.32f, 0.3f, 0.34f), 1, skin, 0.15f, 0.12f, 31);
                    Kit.Cone(mb, TR(new Vector3(-0.18f, 0.52f, 0), new Vector3(0, 0, 30), Vector3.one), 3, 0.08f, 0f, 0.3f, dark, 0.1f, 1);
                    Kit.Cone(mb, TR(new Vector3(0.18f, 0.52f, 0), new Vector3(0, 0, -30), Vector3.one), 3, 0.08f, 0f, 0.3f, dark, 0.1f, 2);
                    Kit.Box(mb, T(-0.1f, 0.38f, 0.28f, 0.07f, 0.06f, 0.04f), eye);
                    Kit.Box(mb, T(0.1f, 0.38f, 0.28f, 0.07f, 0.06f, 0.04f), eye);
                    break;
                case EnemyKind.Shieldbearer:
                    Kit.Ico(mb, T(0, 0.6f, 0, 0.42f, 0.55f, 0.38f), 1, skin, 0.14f, 0.12f, 32);
                    Kit.Ico(mb, T(0, 1.2f, 0.02f, 0.25f, 0.24f, 0.25f), 1, skin, 0.1f, 0.12f, 33);
                    Kit.Box(mb, T(-0.08f, 1.22f, 0.22f, 0.06f, 0.05f, 0.03f), eye);
                    Kit.Box(mb, T(0.08f, 1.22f, 0.22f, 0.06f, 0.05f, 0.03f), eye);
                    Kit.Box(mb, T(0, 0.7f, 0.5f, 0.85f, 1.0f, 0.1f), Pal.H("6B5B45"));
                    Kit.Box(mb, T(0, 0.7f, 0.56f, 0.25f, 0.25f, 0.06f), Pal.H("A88B4A"));
                    break;
                case EnemyKind.Hexer:
                    Kit.Cone(mb, Matrix4x4.identity, 7, 0.38f, 0.18f, 0.95f, Pal.H("3A2650"), 0.1f, 34);
                    Kit.Ico(mb, T(0, 1.08f, 0, 0.22f, 0.22f, 0.22f), 1, skin, 0.1f, 0.12f, 35);
                    Kit.Cone(mb, TR(new Vector3(0, 1.2f, 0), new Vector3(-12, 0, 0), Vector3.one), 6, 0.3f, 0f, 0.6f, Pal.H("2A1A3D"), 0.1f, 36);
                    Kit.Box(mb, T(-0.07f, 1.1f, 0.19f, 0.05f, 0.04f, 0.03f), Pal.H("C77DFF"));
                    Kit.Box(mb, T(0.07f, 1.1f, 0.19f, 0.05f, 0.04f, 0.03f), Pal.H("C77DFF"));
                    Kit.Box(mb, T(0.42f, 0.75f, 0.1f, 0.05f, 1.4f, 0.05f), Pal.H("5D4632"));
                    Kit.Ico(mb, T(0.42f, 1.5f, 0.1f, 0.13f, 0.13f, 0.13f), 0, Pal.H("B25DFF"), 0f, 0f, 1);
                    break;
                case EnemyKind.Brute:
                    Kit.Box(mb, T(-0.25f, 0.3f, 0, 0.3f, 0.6f, 0.32f), dark);
                    Kit.Box(mb, T(0.25f, 0.3f, 0, 0.3f, 0.6f, 0.32f), dark);
                    Kit.Ico(mb, T(0, 1.05f, 0, 0.72f, 0.6f, 0.55f), 1, skin, 0.16f, 0.12f, 37);
                    Kit.Ico(mb, T(0, 1.65f, 0.15f, 0.28f, 0.25f, 0.28f), 1, skin, 0.1f, 0.1f, 38);
                    Kit.Box(mb, T(-0.1f, 1.68f, 0.4f, 0.08f, 0.06f, 0.04f), eye);
                    Kit.Box(mb, T(0.1f, 1.68f, 0.4f, 0.08f, 0.06f, 0.04f), eye);
                    Kit.Cone(mb, TR(new Vector3(0.75f, 0.6f, 0.25f), new Vector3(20, 0, 0), Vector3.one), 6, 0.1f, 0.22f, 0.9f, Pal.H("6B5040"), 0.1f, 39);
                    Kit.Ico(mb, T(-0.75f, 0.7f, 0.1f, 0.22f, 0.22f, 0.22f), 0, dark, 0.1f, 0.1f, 40);
                    break;
                default: // Slag King
                    Color rock = Pal.H("2E2A2A"), lava = Pal.H("FF7A1A");
                    Kit.Ico(mb, T(0, 1.4f, 0, 1.25f, 1.15f, 1.0f), 1, rock, 0.22f, 0.12f, 41);
                    Kit.Ico(mb, T(0, 2.55f, 0.3f, 0.6f, 0.5f, 0.55f), 1, rock, 0.18f, 0.12f, 42);
                    Kit.Box(mb, T(-0.2f, 2.6f, 0.82f, 0.16f, 0.1f, 0.05f), lava);
                    Kit.Box(mb, T(0.2f, 2.6f, 0.82f, 0.16f, 0.1f, 0.05f), lava);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 0.9f;
                        Kit.Ico(mb, T(Mathf.Cos(a) * 1.05f, 1.0f + (i % 3) * 0.45f, Mathf.Sin(a) * 0.85f, 0.2f, 0.2f, 0.2f), 0, lava, 0f, 0.1f, 50 + i);
                    }
                    for (int i = 0; i < 4; i++)
                        Kit.Cone(mb, Matrix4x4.TRS(new Vector3((i - 1.5f) * 0.22f, 2.9f, 0.3f), Quaternion.identity, Vector3.one), 4, 0.1f, 0f, 0.35f, lava, 0.05f, 60 + i);
                    Kit.Ico(mb, T(-1.35f, 1.1f, 0.3f, 0.5f, 0.6f, 0.5f), 1, rock, 0.2f, 0.1f, 43);
                    Kit.Ico(mb, T(1.35f, 1.1f, 0.3f, 0.5f, 0.6f, 0.5f), 1, rock, 0.2f, 0.1f, 44);
                    Kit.Box(mb, T(-0.45f, 0.3f, 0, 0.5f, 0.6f, 0.5f), rock);
                    Kit.Box(mb, T(0.45f, 0.3f, 0, 0.5f, 0.6f, 0.5f), rock);
                    break;
            }
        });

        // ---------------- effects ----------------

        public static Mesh Chip() => Cached("chip", mb => Kit.Box(mb, Matrix4x4.identity, Vector3.one, Color.white));
        public static Mesh Bolt() => Cached("bolt", mb => Kit.Ico(mb, Matrix4x4.identity, 0, Color.white, 0.2f, 0f, 3));
        public static Mesh Ring() => Cached("ring", mb =>
        {
            int n = 20;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Kit.Box(mb, TR(new Vector3(Mathf.Cos(a), 0.02f, Mathf.Sin(a)), new Vector3(0, -a * Mathf.Rad2Deg, 0), new Vector3(0.08f, 0.04f, 0.34f)), Color.white);
            }
        });

        // ---------------- scenery ----------------

        public static Mesh Scenery(int gridSize, float laneStart, float laneEnd, float gridZ, float cell) => Cached("scenery" + gridSize, mb =>
        {
            var r = new System.Random(7);
            Color ground = Pal.H("3B4A35"), path = Pal.H("6B5B45");
            // ground facets
            for (int gz = -14; gz < 30; gz += 2)
                for (int gx = -16; gx < 16; gx += 2)
                {
                    Color g = Color.Lerp(ground, Pal.H("455640"), (float)r.NextDouble());
                    mb.Tri(Matrix4x4.identity, new Vector3(gx, 0, gz), new Vector3(gx + 2, 0, gz), new Vector3(gx + 2, 0, gz + 2), g, Vector3.up);
                    g = Color.Lerp(ground, Pal.H("34422F"), (float)r.NextDouble());
                    mb.Tri(Matrix4x4.identity, new Vector3(gx, 0, gz), new Vector3(gx + 2, 0, gz + 2), new Vector3(gx, 0, gz + 2), g, Vector3.up);
                }
            // lane path
            for (float z = laneStart - 0.5f; z < laneEnd + 1f; z += 1f)
            {
                float w0 = 3.1f + (float)r.NextDouble() * 0.3f, w1 = 3.1f + (float)r.NextDouble() * 0.3f;
                Color p = Color.Lerp(path, Pal.H("7A6A52"), (float)r.NextDouble());
                mb.Tri(Matrix4x4.identity, new Vector3(-w0, 0.01f, z), new Vector3(w0, 0.01f, z), new Vector3(w1, 0.01f, z + 1), p, Vector3.up);
                mb.Tri(Matrix4x4.identity, new Vector3(-w0, 0.01f, z), new Vector3(w1, 0.01f, z + 1), new Vector3(-w1, 0.01f, z + 1), Color.Lerp(p, Color.black, 0.06f), Vector3.up);
            }
            // forge platform under the grid
            float half = gridSize * cell * 0.5f + 0.45f;
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.12f, gridZ), Quaternion.identity, new Vector3(half * 2, 0.24f, half * 2)), Pal.H("2F2B28"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.27f, gridZ), Quaternion.identity, new Vector3(half * 2 - 0.3f, 0.06f, half * 2 - 0.3f)), Pal.H("3B3632"));
            // braziers at the corners
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (half + 0.2f), z = gridZ + (i < 2 ? -1 : 1) * (half + 0.2f);
                Kit.Cone(mb, Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.identity, Vector3.one), 6, 0.3f, 0.2f, 0.8f, Pal.H("3D3833"), 0.1f, i);
                Kit.Cone(mb, Matrix4x4.TRS(new Vector3(x, 0.8f, z), Quaternion.identity, Vector3.one), 6, 0.22f, 0.4f, 0.2f, Pal.H("4D4740"), 0.1f, i + 4);
                Kit.Cone(mb, Matrix4x4.TRS(new Vector3(x, 0.95f, z), Quaternion.Euler(0, i * 30, 0), Vector3.one), 5, 0.25f, 0f, 0.55f, Pal.H("FF8A2B"), 0.2f, i + 8);
            }
            // the forge gate where golems march out
            float gz2 = laneStart - 0.2f;
            Color gate = Pal.H("5E5650");
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-3.3f, 1.2f, gz2), Quaternion.identity, new Vector3(0.7f, 2.4f, 0.7f)), gate);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(3.3f, 1.2f, gz2), Quaternion.identity, new Vector3(0.7f, 2.4f, 0.7f)), gate);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 2.55f, gz2), Quaternion.identity, new Vector3(7.4f, 0.4f, 0.8f)), Pal.H("6A615A"));
            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 2.6f, gz2 - 0.42f), Quaternion.identity, Vector3.one * 0.25f), 0, Pal.H("FFB74D"), 0f, 0f, 1);
            // enemy portal at the far end
            float pz = laneEnd + 0.6f;
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector3 p = new Vector3(Mathf.Cos(a) * 2.4f, 2.2f + Mathf.Sin(a) * 2.2f, pz);
                Kit.Ico(mb, Matrix4x4.TRS(p, Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), new Vector3(0.6f, 0.45f, 0.6f)), 0, Pal.H("2A2530"), 0.2f, 0.1f, 70 + i);
            }
            // rocks and dead pines along the lane
            for (int i = 0; i < 46; i++)
            {
                float side = r.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * (4.2f + (float)r.NextDouble() * 9f);
                float z = (float)(r.NextDouble() * 36 - 10);
                if (z < gridZ + half + 1.5f && Mathf.Abs(x) < half + 2.2f) continue;
                if (r.NextDouble() < 0.55) Kit.Rock(mb, Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.identity, Vector3.one), 100 + i, 0.6f + (float)r.NextDouble() * 1.2f);
                else Kit.PineTree(mb, Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.Euler(0, i * 47, 0), Vector3.one * 0.9f), 200 + i);
            }
        });

        public static Mesh PortalCore() => Cached("portal", mb =>
        {
            Kit.Ico(mb, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(2.0f, 1.9f, 0.15f)), 1, Pal.H("8E3CFF"), 0.05f, 0.25f, 5);
        });
    }
}
