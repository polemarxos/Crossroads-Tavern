using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>
    /// The 3D dollhouse: a cutaway tavern on a little diorama island at the crossroads.
    /// Cellar below, common room + kitchen on the ground floor, six guest rooms above.
    /// Everything is generated from code and rebuilt when the matching part of the state changes.
    /// </summary>
    public partial class TavernView : MonoBehaviour
    {
        public const float W = 10f, D = 5f, H = 3.2f, Wall = 0.25f;
        public const float SplitX = 1.5f;            // common room | kitchen on the ground floor
        public static readonly Vector3 Door = new Vector3(-5.6f, 0, 1.6f);
        public static readonly Vector3 Cross = new Vector3(-10.5f, 0, 1.6f);
        public static readonly Vector3 RoadEnd = new Vector3(-10.5f, 0, -9.5f);

        Material mLow, mGlow;
        Camera cam;
        Transform world, rooms, common, kitchen, cellar, board, people, smithT, merchantT, doorT, decorT, seasonT;
        readonly GameObject[] roomGo = new GameObject[RoomTier.Slots];
        readonly int[] roomKey = new int[RoomTier.Slots];
        int regionKey = -1, commonKey = -1, kitchenKey = -1, cellarKey = -1, boardKey = -1, smithKey = -1, merchantKey = -1, doorKey = -1, decorKey = -1, seasonKey = -2;
        readonly List<Transform> flicker = new List<Transform>();
        readonly List<Light> fireLights = new List<Light>();
        Light sun;
        readonly List<Transform> clouds = new List<Transform>();

        class Fig { public GameObject go; public Vector3 home, target; public float phase, yaw, timer; public int key, state; }
        readonly Dictionary<int, Fig> heroFigs = new Dictionary<int, Fig>();
        readonly List<Fig> patrons = new List<Fig>();
        Fig cookFig, brewerFig, keeperFig, bardFig, smithFig;
        readonly List<Fig> doorFigs = new List<Fig>();
        Transform smithGlow;

        class Walker { public GameObject go; public Vector3[] path; public int seg; public float t; public bool inbound; public ActiveQuest quest; }
        readonly List<Walker> walkers = new List<Walker>();

        // camera
        public Vector3 focus = new Vector3(-0.8f, 5.0f, 2.5f);
        public float zoom = 12.5f;
        Vector2 lastPointer, downPos;
        bool dragging, pointerDown;
        float lastPinch;
        public bool inputEnabled = true;
        public System.Func<Vector2, bool> blocks;
        public System.Action<string> onTap;
        Transform skyQuad;
        Mesh skyMesh, starMesh;
        Material mSky, mStars;
        Region curReg;
        int dayKey = -1;
        Color[] starCols;

        State S => GameManager.Instance.S;

        public void Init()
        {
            mLow = new Material(Shader.Find("Tavern/LowPoly")) { enableInstancing = true };
            mGlow = new Material(Shader.Find("Tavern/Glow"));

            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Main Camera") { tag = "MainCamera" }; cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 200f;
            cam.allowMSAA = true;

            var oldSun = GameObject.Find("Sun");
            if (oldSun != null) Destroy(oldSun);
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(42, 48, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            QualitySettings.shadowDistance = 120;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.3f;
            cam.gameObject.AddComponent<PostFX>();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 72;
            RenderSettings.fogEndDistance = 140;

            zoom = Mathf.Max(12.5f, 6.6f / Mathf.Max(0.3f, cam.aspect));
            cam.orthographicSize = zoom;
            world = new GameObject("World").transform;
            rooms = Child(world, "Rooms");
            common = Child(world, "Common Room");
            kitchen = Child(world, "Kitchen");
            cellar = Child(world, "Cellar");
            board = Child(world, "Quest Board");
            people = Child(world, "People");
            smithT = Child(world, "Blacksmith");
            merchantT = Child(world, "Merchant");
            doorT = Child(world, "Door");
            decorT = Child(world, "Decorations");
            seasonT = Child(world, "Season");

            // sky gradient behind everything (follows the camera)
            var sk = new GameObject("Sky");
            skyQuad = sk.transform;
            sk.AddComponent<MeshFilter>();
            mSky = new Material(mGlow);
            sk.AddComponent<MeshRenderer>().sharedMaterial = mSky;
            BuildStars();
            for (int i = 0; i < roomKey.Length; i++) roomKey[i] = int.MinValue;
        }

        static void AddLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = pos;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        static Transform Child(Transform p, string n) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }

        GameObject Obj(Transform parent, string name, Mesh mesh, Material mat = null, bool collider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat ?? mLow;
            if (mat == mGlow) { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; }
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        void HitBox(Transform parent, string id, Vector3 center, Vector3 size)
        {
            var go = new GameObject("hit:" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ------------------------------------------------------------------ geometry helpers
        static void Bx(MB mb, Vector3 min, Vector3 max, Color c) => Kit.Box(mb, Matrix4x4.Translate((min + max) * 0.5f), max - min, c);

        static void Planks(MB mb, Vector3 min, Vector3 max, Color c, int seed, bool alongX = true)
        {
            var r = new System.Random(seed);
            float len = alongX ? max.z - min.z : max.x - min.x;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.45f));
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1) / (float)n;
                Color cc = c * (0.86f + (float)r.NextDouble() * 0.22f); cc.a = 1;
                if (alongX) Bx(mb, new Vector3(min.x, min.y, Mathf.Lerp(min.z, max.z, a) + 0.01f), new Vector3(max.x, max.y, Mathf.Lerp(min.z, max.z, b) - 0.01f), cc);
                else Bx(mb, new Vector3(Mathf.Lerp(min.x, max.x, a) + 0.01f, min.y, min.z), new Vector3(Mathf.Lerp(min.x, max.x, b) - 0.01f, max.y, max.z), cc);
            }
        }

        Transform Glow(Transform parent, Vector3 pos, float size, Color c, bool flick = true)
        {
            var mb = new MB();
            int seg = 12;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                var cc = c; var edge = new Color(c.r, c.g, c.b, 0);
                // two triangles fading to the edge (vertex colours: centre bright, rim transparent)
                mb.Tri(Matrix4x4.identity, Vector3.zero, p0, p1, cc, Vector3.back);
            }
            var mesh = mb.Build("glow");
            // fade rim: rewrite colours so outer vertices are transparent
            var cols = mesh.colors;
            for (int i = 0; i < cols.Length; i++) if (i % 3 != 0) cols[i].a = 0;
            mesh.colors = cols;
            var go = Obj(parent, "glow", mesh, mGlow);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<Billboard>();
            if (flick) flicker.Add(go.transform);
            return go.transform;
        }

        static void Cactus(MB mb, Matrix4x4 m, int seed)
        {
            var r = new System.Random(seed);
            Color g = Color.Lerp(Pal.H("5E8A4A"), Pal.H("7AA35A"), (float)r.NextDouble());
            float h = 1.6f + (float)r.NextDouble() * 1.2f;
            Kit.Cone(mb, m, 7, 0.28f, 0.24f, h, g, 0.08f, seed);
            Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, h, 0), Quaternion.identity, Vector3.one * 0.24f), 1, g, 0.05f, 0.05f, seed);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1 : -1, ay = h * (0.35f + 0.2f * k);
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(side * 0.42f, ay, 0)), new Vector3(0.5f, 0.2f, 0.2f), g);
                Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(side * 0.62f, ay, 0)), 6, 0.13f, 0.12f, 0.7f, g, 0.08f, seed + k);
            }
        }

        static void Palm(MB mb, Matrix4x4 m, int seed)
        {
            var r = new System.Random(seed);
            float h = 3.2f + (float)r.NextDouble() * 1.2f;
            for (int k = 0; k < 6; k++)
                Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(k * 0.06f, k * h / 6f, 0), Quaternion.Euler(0, 0, -4), Vector3.one), 6, 0.2f - k * 0.015f, 0.18f - k * 0.015f, h / 6f + 0.05f, Pal.H("8A6A44"), 0.12f, seed + k);
            Vector3 top = new Vector3(0.36f, h, 0);
            for (int k = 0; k < 6; k++)
            {
                var q = Quaternion.Euler(0, k * 60 + seed % 30, 0) * Quaternion.Euler(0, 0, 70);
                Kit.Cone(mb, m * Matrix4x4.TRS(top, q, new Vector3(0.6f, 1f, 0.25f)), 4, 0.35f, 0f, 1.8f, Pal.H("5E9A3A"), 0.15f, seed + 10 + k);
            }
        }

        static void DeadTree(MB mb, Matrix4x4 m, int seed)
        {
            var r = new System.Random(seed);
            Color c = Pal.H("3A3230");
            float h = 2.4f + (float)r.NextDouble();
            Kit.Cone(mb, m, 5, 0.22f, 0.08f, h, c, 0.1f, seed);
            for (int k = 0; k < 4; k++)
            {
                float y = h * (0.45f + 0.13f * k);
                var q = Quaternion.Euler(0, k * 95 + seed % 40, 0) * Quaternion.Euler(0, 0, 55 + r.Next(25));
                Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, y, 0), q, Vector3.one), 4, 0.07f, 0.01f, 1.0f + (float)r.NextDouble() * 0.6f, c, 0.1f, seed + k);
            }
        }

        static void Grave(MB mb, Vector3 p, int seed)
        {
            var r = new System.Random(seed);
            var m = Matrix4x4.TRS(p, Quaternion.Euler((float)r.NextDouble() * 10 - 5, (float)r.NextDouble() * 30 - 15, (float)r.NextDouble() * 12 - 6), Vector3.one);
            Color c = Color.Lerp(Pal.H("8A8D91"), Pal.H("6F7275"), (float)r.NextDouble());
            if (r.NextDouble() < 0.5)
            {
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.45f, 0)), new Vector3(0.6f, 0.9f, 0.16f), c);
                Kit.Cone(mb, m * Matrix4x4.TRS(new Vector3(0, 0.9f, 0), Quaternion.Euler(90, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(0, -0.08f, 0)), 8, 0.3f, 0.3f, 0.16f, c, 0.03f, seed);
            }
            else
            {
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.55f, 0)), new Vector3(0.12f, 1.1f, 0.12f), c);
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.8f, 0)), new Vector3(0.55f, 0.12f, 0.12f), c);
            }
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0, 0.03f, -0.6f)), new Vector3(0.7f, 0.08f, 1.0f), Pal.H("4A3E30"));
        }

        // ------------------------------------------------------------------ world (island, shell, outside)
        void BuildWorld(Region reg)
        {
            for (int i = world.childCount - 1; i >= 0; i--)
            {
                var c = world.GetChild(i);
                if (c == rooms || c == common || c == kitchen || c == cellar || c == board || c == people || c == smithT || c == merchantT || c == doorT || c == decorT || c == seasonT) continue;
                Destroy(c.gameObject);
            }
            flicker.Clear();
            foreach (var l in fireLights) if (l != null) Destroy(l.gameObject);
            fireLights.Clear();

            var mb = new MB();
            var r = new System.Random(5);
            var lanternAt = new List<Vector3>();
            Color soil = reg.snow ? Pal.H("6E6A66") : reg.biome == 2 ? Pal.H("B88A50") : reg.biome == 3 ? Pal.H("3E3630") : Pal.H("6B4A30"), soilDark = soil * 0.75f; soilDark.a = 1;
            Color stone = Pal.H("8D8A84"), stoneDark = Pal.H("6F6C67");

            // island: top at y = 0, hollow under the building (the cellar) with an open trench in front of it
            float x0 = -15, x1 = 11, z0 = -10, z1 = 15, bottom = -5f;
            float bx0 = -W / 2 - Wall, bx1 = W / 2 + Wall, bz1 = D + Wall, pFloor = -H - 0.25f;
            Bx(mb, new Vector3(x0, bottom, bz1), new Vector3(x1, 0, z1), soil);                    // behind the building
            Bx(mb, new Vector3(x0, bottom, z0), new Vector3(bx0, 0, bz1), soil);                   // left
            Bx(mb, new Vector3(bx1, bottom, z0), new Vector3(x1, 0, bz1), soil);                   // right
            Bx(mb, new Vector3(bx0, bottom, z0), new Vector3(bx1, pFloor, bz1), soilDark);         // trench floor + under the cellar
            // grass layer on top
            Color g = reg.ground;
            Bx(mb, new Vector3(x0, -0.05f, bz1), new Vector3(x1, 0.04f, z1), g);
            Bx(mb, new Vector3(x0, -0.05f, z0), new Vector3(bx0, 0.04f, bz1), g);
            Bx(mb, new Vector3(bx1, -0.05f, z0), new Vector3(x1, 0.04f, bz1), g);
            // stones in the front face of the island
            for (int i = 0; i < 40; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)r.NextDouble()), y = Mathf.Lerp(bottom + 0.5f, -0.8f, (float)r.NextDouble());
                if (x > bx0 - 0.4f && x < bx1 + 0.4f && y > pFloor - 0.5f) continue; // the trench opening
                Kit.Rock(mb, Kit.TRS(new Vector3(x, y, z0 - 0.1f), Quaternion.Euler(90, 0, 0), Vector3.one), r.Next(), 0.5f + (float)r.NextDouble() * 0.6f);
            }
            // trench walls: rough stones
            for (int i = 0; i < 14; i++)
            {
                float z = Mathf.Lerp(z0 + 0.5f, -0.4f, (float)r.NextDouble()), y = Mathf.Lerp(pFloor, -0.6f, (float)r.NextDouble());
                Kit.Rock(mb, Kit.TRS(new Vector3(bx0 + 0.05f, y, z), Quaternion.Euler(0, 0, -90), Vector3.one), r.Next(), 0.45f);
                Kit.Rock(mb, Kit.TRS(new Vector3(bx1 - 0.05f, y, z), Quaternion.Euler(0, 0, 90), Vector3.one), r.Next(), 0.45f);
            }
            // a few lanterns on posts along the trench edge
            for (int i = 0; i < 2; i++)
            {
                Vector3 lp = new Vector3(i == 0 ? bx0 - 0.5f : bx1 + 0.5f, 0, -1.2f);
                Kit.Cone(mb, Matrix4x4.Translate(lp), 5, 0.07f, 0.06f, 1.6f, Pal.H("4A4A4A"), 0.05f, i);
                Bx(mb, lp + new Vector3(-0.14f, 1.55f, -0.14f), lp + new Vector3(0.14f, 1.85f, 0.14f), Pal.H("FFC36B"));
                lanternAt.Add(lp + new Vector3(0, 1.7f, -0.2f));
            }

            // roads: one from the door to the crossroads, the crossroads running north-south and off to the west
            Color road = reg.snow ? Pal.H("C9C2B8") : reg.biome == 2 ? Pal.H("F0D9A0") : reg.biome == 3 ? Pal.H("5E5046") : Pal.H("B59766");
            Bx(mb, new Vector3(Cross.x - 1.1f, 0.03f, z0), new Vector3(Cross.x + 1.1f, 0.07f, z1), road);
            Bx(mb, new Vector3(x0, 0.031f, Cross.z - 1.0f), new Vector3(-5.1f, 0.071f, Cross.z + 1.0f), road);
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = i < 13 ? new Vector3(Cross.x + (float)(r.NextDouble() * 2 - 1), 0.08f, Mathf.Lerp(z0, z1, (float)r.NextDouble()))
                                   : new Vector3(Mathf.Lerp(x0, -5.5f, (float)r.NextDouble()), 0.08f, Cross.z + (float)(r.NextDouble() * 1.6 - 0.8));
                Kit.Rock(mb, Kit.TRS(p, Quaternion.identity, Vector3.one), r.Next(), 0.12f);
            }

            // signpost at the crossroads
            Vector3 sp = Cross + new Vector3(1.6f, 0, 1.6f);
            Kit.Cone(mb, Matrix4x4.Translate(sp), 6, 0.1f, 0.08f, 2.6f, Pal.H("6B4423"), 0.05f, 3);
            string[] dirs = { "west", "north", "south" };
            for (int i = 0; i < 3; i++)
            {
                float yaw = i == 0 ? 0 : i == 1 ? 90 : -90;
                var m = Matrix4x4.TRS(sp + new Vector3(0, 2.2f - i * 0.4f, 0), Quaternion.Euler(0, yaw, 0), Vector3.one);
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(-0.55f, 0, 0)), new Vector3(1.1f, 0.26f, 0.06f), Pal.H("A9773F"));
                Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(-1.15f, 0, 0)), new Vector3(0.14f, 0.18f, 0.06f), Pal.H("A9773F"));
            }

            // fences, trees, rocks, flowers around
            for (int i = 0; i < 9; i++)
            {
                float z = 4.5f + i * 1.1f;
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(Cross.x + 1.6f, 0, z)), 5, 0.07f, 0.06f, 0.8f, Pal.H("7A5232"), 0.05f, i);
                if (i < 8) Bx(mb, new Vector3(Cross.x + 1.56f, 0.5f, z), new Vector3(Cross.x + 1.64f, 0.6f, z + 1.1f), Pal.H("8A6038"));
            }
            for (int i = 0; i < 46; i++)
            {
                Vector3 p = new Vector3(Mathf.Lerp(x0 + 0.8f, x1 - 0.8f, (float)r.NextDouble()), 0, Mathf.Lerp(z0 + 0.8f, z1 - 0.8f, (float)r.NextDouble()));
                if (p.x > -7.0f && p.x < 10.8f && p.z < 7.5f) continue;                      // building, pit, forge
                if (p.x < -11.4f && p.z < -1.2f) continue;                                    // stable meadow
                if (p.x < -11.6f && p.z > 2.9f && p.z < 8.6f) continue;                       // training yard
                if (WonderClear(p)) continue;                                                 // wonder plots
                if (Mathf.Abs(p.x - Cross.x) < 2.2f || (p.x < -5 && Mathf.Abs(p.z - Cross.z) < 2.0f)) continue; // roads
                bool pine = reg.snow || r.NextDouble() < 0.35;
                var m = Kit.TRS(p, (float)r.NextDouble() * 360, 1f + (float)r.NextDouble() * 0.4f);
                if (reg.biome == 2) { if (r.NextDouble() < 0.6) Cactus(mb, m, r.Next()); else Palm(mb, m, r.Next()); continue; }
                if (reg.biome == 3) { if (r.NextDouble() < 0.6) DeadTree(mb, m, r.Next()); else Kit.PineTree(mb, m * Matrix4x4.Scale(new Vector3(0.8f, 1.1f, 0.8f)), r.Next()); continue; }
                if (pine) Kit.PineTree(mb, m, r.Next()); else Kit.RoundTree(mb, m, r.Next());
                if (reg.snow && pine) Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(0, 2.75f, 0)), 7, 0.55f, 0f, 0.75f, Color.white, 0.04f, i);
            }
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = new Vector3(Mathf.Lerp(x0 + 0.5f, x1 - 0.5f, (float)r.NextDouble()), 0.03f, Mathf.Lerp(z0 + 0.5f, z1 - 0.5f, (float)r.NextDouble()));
                if (p.x > -6.5f && p.x < 6f && p.z < 6.5f) continue;
                if (p.x < -11.4f && p.z < -1.2f) continue;
                if (p.x < -11.6f && p.z > 2.9f && p.z < 8.6f) continue;
                if (WonderClear(p)) continue;
                if (Mathf.Abs(p.x - Cross.x) < 1.3f) continue;
                if (reg.biome == 3 && r.NextDouble() < 0.5) { Grave(mb, p, r.Next()); continue; }
                if (r.NextDouble() < (reg.biome == 2 ? 0.7 : 0.4)) Kit.Rock(mb, Kit.TRS(p, 0, 1), r.Next(), 0.4f + (float)r.NextDouble() * 0.5f);
                else Kit.Bush(mb, Kit.TRS(p, 0, 0.8f), r.Next(), reg.snow ? Pal.H("5E7A6A") : reg.biome == 2 ? Pal.H("8A9A4A") : reg.biome == 3 ? Pal.H("4A5A40") : (Color?)null);
                if (reg.biome == 0) for (int k = 0; k < 4; k++) Kit.Flower(mb, p + new Vector3((float)r.NextDouble() * 1.4f - 0.7f, 0, (float)r.NextDouble() * 1.4f - 0.7f), r.Next());
            }
            // a well and a cart by the road
            Vector3 well = new Vector3(-8.0f, 0, 6.5f);
            Kit.Cone(mb, Matrix4x4.Translate(well), 8, 0.8f, 0.8f, 0.8f, stone, 0.12f, 4);
            Kit.Cone(mb, Matrix4x4.Translate(well + Vector3.up * 0.79f), 8, 0.62f, 0.62f, 0.02f, Pal.H("1F3550"), 0f, 4);
            Bx(mb, well + new Vector3(-0.75f, 0.8f, -0.06f), well + new Vector3(-0.63f, 2.0f, 0.06f), Pal.H("6B4423"));
            Bx(mb, well + new Vector3(0.63f, 0.8f, -0.06f), well + new Vector3(0.75f, 2.0f, 0.06f), Pal.H("6B4423"));
            Kit.Cone(mb, Kit.TRS(well + new Vector3(0, 2.0f, 0), Quaternion.identity, new Vector3(1, 0.6f, 0.8f)), 4, 1.15f, 0f, 0.8f, reg.roof, 0.05f, 4);

            // background hills / mountains
            for (int i = 0; i < 9; i++)
            {
                float x = -30 + i * 8 + (float)r.NextDouble() * 3, z = 34 + (float)r.NextDouble() * 10;
                float h = reg.snow ? 14 + (float)r.NextDouble() * 12 : 7 + (float)r.NextDouble() * 6;
                Color hc = reg.snow ? Pal.H("7D8FB0") : reg.biome == 2 ? Pal.H("D9A55E") : reg.biome == 3 ? Pal.H("2E3346") : Pal.H("3F6B4A");
                if (reg.snow || reg.biome == 3) Kit.Cone(mb, Matrix4x4.Translate(new Vector3(x, -6, z)), 6, h * 0.8f, 0f, h + 6, hc, 0.08f, i);
                else Kit.Ico(mb, Kit.TRS(new Vector3(x, -6, z), Quaternion.identity, new Vector3(h * 1.1f, h + 5, h * 0.8f)), 1, hc, 0.12f, 0.08f, i);
                if (reg.snow) Kit.Cone(mb, Matrix4x4.Translate(new Vector3(x, -6 + (h + 6) * 0.68f, z)), 6, h * 0.8f * 0.32f, 0f, (h + 6) * 0.32f, Color.white, 0.03f, i);
            }

            BuildShell(mb, reg, stone, stoneDark);
            var mesh = mb.Build("world");
            Obj(world, "Island + Shell", mesh).GetComponent<MeshRenderer>().receiveShadows = true;

            // snow on the ground in the mountains
            if (reg.snow)
            {
                var sm = new MB();
                for (int i = 0; i < 30; i++)
                {
                    Vector3 p = new Vector3(Mathf.Lerp(x0, x1, (float)r.NextDouble()), 0.02f, Mathf.Lerp(z0, z1, (float)r.NextDouble()));
                    if (p.x > -6 && p.x < 6 && p.z < 6) continue;
                    Kit.Ico(sm, Kit.TRS(p, Quaternion.identity, new Vector3(1.4f, 0.25f, 1.1f)), 1, Color.white, 0.2f, 0.04f, i);
                }
                Obj(world, "Snowdrifts", sm.Build("snow"));
            }

            // sky + light colours
            var skm = new Mesh();
            skm.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
            skm.colors = new[] { reg.skyLow, reg.skyLow, reg.sky, reg.sky };
            skm.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            skyQuad.GetComponent<MeshFilter>().sharedMesh = skm;
            skyMesh = skm;
            curReg = reg;
            dayKey = -1;
            RenderSettings.ambientSkyColor = reg.snow ? Pal.H("8A9AB8") : Pal.H("8C8AA8");
            RenderSettings.ambientEquatorColor = reg.snow ? Pal.H("7E8794") : Pal.H("8A6E5C");
            RenderSettings.ambientGroundColor = Pal.H("3A2E28");
            sun.color = reg.snow ? Pal.H("E8EEFF") : reg.biome == 2 ? Pal.H("FFE0B0") : reg.biome == 3 ? Pal.H("B8B0E0") : Pal.H("FFD8A8");
            sun.intensity = reg.biome == 3 ? 0.75f : 1.05f;
            RenderSettings.fogColor = Color.Lerp(reg.sky, reg.skyLow, 0.55f);

            // grass tufts all over the island
            if (reg.biome != 2)
            {
                var gm = new MB();
                Color gc = reg.snow ? Pal.H("C9D6DE") : reg.biome == 3 ? Pal.H("6E7A5A") : Pal.H("7DB34A");
                for (int i = 0; i < (reg.snow ? 120 : 700); i++)
                {
                    Vector3 p = new Vector3(Mathf.Lerp(x0 + 0.4f, x1 - 0.4f, (float)r.NextDouble()), 0.04f, Mathf.Lerp(z0 + 0.4f, z1 - 0.4f, (float)r.NextDouble()));
                    if (p.x > -5.6f && p.x < 5.6f && p.z < 5.6f) continue;
                    if (p.x < -11.6f && p.z < -1.6f) continue;
                    if (Mathf.Abs(p.x - Cross.x) < 1.2f || (p.x < -5 && Mathf.Abs(p.z - Cross.z) < 1.1f)) continue;
                    if (p.x > 6f && p.x < 10.2f && p.z > 0.2f && p.z < 4.2f) continue;
                    if (WonderClear(p)) continue;
                    Kit.Grass(gm, p, r.Next(), gc);
                }
                var go = Obj(world, "Grass", gm.Build("grass"));
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // drifting clouds
            clouds.Clear();
            for (int i = 0; i < 5; i++)
            {
                var cm = new MB();
                Kit.Cloud(cm, Matrix4x4.Scale(Vector3.one * (0.9f + (float)r.NextDouble() * 0.6f)), r.Next());
                var cg = Obj(world, "Cloud", cm.Build("cloud"));
                cg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cg.transform.position = new Vector3(-30 + i * 14 + (float)r.NextDouble() * 6, 24 + (float)r.NextDouble() * 6, 22 + (float)r.NextDouble() * 10);
                clouds.Add(cg.transform);
            }

            foreach (var lp in lanternAt) Glow(world, lp, 0.8f, new Color(1f, 0.7f, 0.3f, 0.7f));
            // the lantern by the door
            Glow(world, Door + new Vector3(0.1f, 2.75f, -0.85f), 0.9f, new Color(1f, 0.7f, 0.3f, 0.8f));
            BuildSign();
        }

        void BuildShell(MB mb, Region reg, Color stone, Color stoneDark)
        {
            float x0 = -W / 2, x1 = W / 2;
            Color plaster = Pal.H("E9DCC0"), beam = Pal.H("5A3A22"), wood = Pal.H("8A5A33");
            float top = H * 4;

            // cellar stone walls (back + sides), ground floor stone, upper floors timber framing
            Bx(mb, new Vector3(x0 - Wall, -H, D), new Vector3(x1 + Wall, H, D + Wall), stone);
            Bx(mb, new Vector3(x0 - Wall, H, D), new Vector3(x1 + Wall, top, D + Wall), plaster);
            Bx(mb, new Vector3(x0 - Wall, -H, 0), new Vector3(x0, H, D), stone);
            Bx(mb, new Vector3(x1, -H, 0), new Vector3(x1 + Wall, H, D), stone);
            Bx(mb, new Vector3(x0 - Wall, H, 0), new Vector3(x0, top, D), plaster);
            Bx(mb, new Vector3(x1, H, 0), new Vector3(x1 + Wall, top, D), plaster);
            // stone blocks texture on the outside of the left wall (ground floor)
            var r = new System.Random(77);
            for (int row = 0; row < 6; row++)
                for (int k = 0; k < 6; k++)
                {
                    float y = row * 0.53f, z = k * 0.85f + (row % 2) * 0.42f;
                    if (z + 0.8f > D) continue;
                    if (z > Door.z - 0.75f && z < Door.z + 0.75f && y < 2.3f) continue; // door gap
                    Color cc = Color.Lerp(stone, stoneDark, (float)r.NextDouble()); cc.a = 1;
                    Bx(mb, new Vector3(x0 - Wall - 0.06f, y + 0.02f, z + 0.02f), new Vector3(x0 - Wall + 0.01f, y + 0.5f, z + 0.8f), cc);
                }
            // timber framing on the outside of the left wall + window frames
            for (int f = 1; f < 4; f++)
            {
                float y0 = f * H;
                Bx(mb, new Vector3(x0 - Wall - 0.08f, y0 - 0.1f, -0.05f), new Vector3(x0 - Wall, y0 + 0.12f, D + 0.05f), beam);
                Bx(mb, new Vector3(x0 - Wall - 0.08f, y0, -0.05f), new Vector3(x0 - Wall, y0 + H, 0.15f), beam);
                Bx(mb, new Vector3(x0 - Wall - 0.08f, y0, D - 0.15f), new Vector3(x0 - Wall, y0 + H, D + 0.05f), beam);
                // diagonal braces
                Vector3 a = new Vector3(x0 - Wall - 0.06f, y0 + 0.1f, 0.2f), b = new Vector3(x0 - Wall - 0.06f, y0 + H - 0.1f, 1.4f);
                Kit.Box(mb, Matrix4x4.TRS((a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one), new Vector3(0.1f, (b - a).magnitude, 0.12f), beam);
                a.z = D - 0.2f; b.z = D - 1.4f;
                Kit.Box(mb, Matrix4x4.TRS((a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one), new Vector3(0.1f, (b - a).magnitude, 0.12f), beam);
                // window with warm light
                Bx(mb, new Vector3(x0 - Wall - 0.1f, y0 + 1.0f, 2.0f), new Vector3(x0 - Wall - 0.02f, y0 + 2.2f, 3.0f), beam);
                Bx(mb, new Vector3(x0 - Wall - 0.12f, y0 + 1.1f, 2.1f), new Vector3(x0 - Wall - 0.09f, y0 + 2.1f, 2.9f), Pal.H("FFC36B"));
                Bx(mb, new Vector3(x0 - Wall - 0.14f, y0 + 1.58f, 2.0f), new Vector3(x0 - Wall - 0.1f, y0 + 1.62f, 3.0f), beam);
                Bx(mb, new Vector3(x0 - Wall - 0.14f, y0 + 1.0f, 2.48f), new Vector3(x0 - Wall - 0.1f, y0 + 2.2f, 2.52f), beam);
                // flower box
                Bx(mb, new Vector3(x0 - Wall - 0.4f, y0 + 0.82f, 1.95f), new Vector3(x0 - Wall - 0.05f, y0 + 1.0f, 3.05f), wood);
                for (int k = 0; k < 4; k++) Kit.Flower(mb, new Vector3(x0 - Wall - 0.22f, y0 + 1.0f, 2.1f + k * 0.27f), f * 10 + k);
            }
            // door frame + open door
            Bx(mb, new Vector3(x0 - Wall - 0.1f, 0, Door.z - 0.75f), new Vector3(x0 - Wall + 0.02f, 2.4f, Door.z - 0.6f), beam);
            Bx(mb, new Vector3(x0 - Wall - 0.1f, 0, Door.z + 0.6f), new Vector3(x0 - Wall + 0.02f, 2.4f, Door.z + 0.75f), beam);
            Bx(mb, new Vector3(x0 - Wall - 0.1f, 2.3f, Door.z - 0.75f), new Vector3(x0 - Wall + 0.02f, 2.5f, Door.z + 0.75f), beam);
            Bx(mb, new Vector3(x0 - Wall - 0.06f, 0, Door.z - 0.6f), new Vector3(x0 - Wall + 0.01f, 2.3f, Door.z + 0.6f), Pal.H("2A1C12")); // dark doorway
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(x0 - Wall - 0.65f, 1.15f, Door.z - 0.95f), Quaternion.Euler(0, -70, 0), Vector3.one), new Vector3(1.2f, 2.3f, 0.08f), wood);
            // steps
            Bx(mb, new Vector3(x0 - Wall - 0.9f, 0, Door.z - 0.8f), new Vector3(x0 - Wall, 0.15f, Door.z + 0.8f), stone);

            // hanging tavern sign
            Bx(mb, new Vector3(x0 - Wall - 1.6f, 3.0f, Door.z - 1.25f), new Vector3(x0 - Wall, 3.08f, Door.z - 1.17f), Pal.H("2B2B2B"));
            // (the board itself is built by BuildSign, so it can be renamed and repainted)

            // floors (slabs with thick front beams)
            for (int f = -1; f <= 4; f++)
            {
                float y = f * H;
                Bx(mb, new Vector3(x0 - Wall, y - 0.22f, 0), new Vector3(x1 + Wall, y, D + Wall), f == -1 ? stoneDark : Pal.H("6B4A2E"));
                Bx(mb, new Vector3(x0 - Wall - 0.05f, y - 0.3f, -0.12f), new Vector3(x1 + Wall + 0.05f, y + 0.02f, 0.12f), f == -1 ? stoneDark : beam);
            }
            // corner posts on the front
            Bx(mb, new Vector3(x0 - Wall - 0.06f, -H, -0.12f), new Vector3(x0 + 0.08f, top, 0.14f), beam);
            Bx(mb, new Vector3(x1 - 0.08f, -H, -0.12f), new Vector3(x1 + Wall + 0.06f, top, 0.14f), beam);
            // interior dividers
            for (int f = 1; f < 4; f++)
                Bx(mb, new Vector3(-0.12f, f * H, 0.1f), new Vector3(0.12f, (f + 1) * H - 0.2f, D), Pal.H("7A5232"));
            Bx(mb, new Vector3(SplitX - 0.12f, 0, 0.1f), new Vector3(SplitX + 0.12f, H - 0.2f, D), Pal.H("7A5232"));
            // a doorway in the kitchen divider
            Bx(mb, new Vector3(SplitX - 0.14f, 0, 3.3f), new Vector3(SplitX + 0.14f, 2.1f, 4.3f), Pal.H("2A1C12"));

            // roof: gable along X with overhang, chimney
            float rb = top, rh = 4.2f, ov = 0.8f;
            Color roof = reg.roof;
            for (int side = 0; side < 2; side++)
            {
                float zEdge = side == 0 ? -ov : D + Wall + ov;
                float zMid = (D + Wall) / 2f;
                int rows = 7;
                for (int k = 0; k < rows; k++)
                {
                    float t0 = k / (float)rows, t1 = (k + 1) / (float)rows;
                    Vector3 a = new Vector3(0, rb + rh * t0, Mathf.Lerp(zEdge, zMid, t0));
                    Vector3 b = new Vector3(0, rb + rh * t1 + 0.12f, Mathf.Lerp(zEdge, zMid, t1));
                    Vector3 mid = (a + b) / 2;
                    float len = (b - a).magnitude;
                    Color cc = roof * (k % 2 == 0 ? 1f : 0.88f); cc.a = 1;
                    Kit.Box(mb, Matrix4x4.TRS(mid, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one), new Vector3(W + Wall * 2 + ov * 2, len, 0.22f), cc);
                }
            }
            // gable ends (triangles) as stacked boxes
            for (int k = 0; k < 8; k++)
            {
                float t = k / 8f, y = rb + rh * t, half = (D + Wall) / 2f * (1 - t);
                Bx(mb, new Vector3(x0 - Wall, y, (D + Wall) / 2f - half), new Vector3(x0, y + rh / 8f, (D + Wall) / 2f + half), plaster);
                Bx(mb, new Vector3(x1, y, (D + Wall) / 2f - half), new Vector3(x1 + Wall, y + rh / 8f, (D + Wall) / 2f + half), plaster);
            }
            Bx(mb, new Vector3(x0 - Wall - 0.02f, rb - 0.15f, -0.2f), new Vector3(x1 + Wall + 0.02f, rb + 0.05f, D + Wall + 0.2f), beam);
            // chimney (from the fireplace at the back left)
            Bx(mb, new Vector3(-3.9f, rb, D - 0.9f), new Vector3(-3.0f, rb + rh + 1.4f, D + 0.1f), stone);
            Bx(mb, new Vector3(-4.0f, rb + rh + 1.3f, D - 1.0f), new Vector3(-2.9f, rb + rh + 1.5f, D + 0.2f), stoneDark);
            if (reg.snow)
            {
                Bx(mb, new Vector3(x0 - Wall - ov, rb + rh * 0.86f, D * 0.42f), new Vector3(x1 + Wall + ov, rb + rh + 0.3f, D * 0.62f), Color.white);
                for (int side = 0; side < 2; side++)
                    Bx(mb, new Vector3(x0 - Wall - ov, rb + 0.05f, side == 0 ? -ov - 0.05f : D + Wall + ov - 0.2f), new Vector3(x1 + Wall + ov, rb + 0.3f, side == 0 ? -ov + 0.2f : D + Wall + ov + 0.05f), Color.white);
            }
            // chimney smoke
            for (int i = 0; i < 4; i++) Glow(world, new Vector3(-3.45f, rb + rh + 2.2f + i * 0.9f, D - 0.4f), 0.45f + i * 0.2f, new Color(0.8f, 0.8f, 0.85f, 0.25f - i * 0.05f), false).gameObject.AddComponent<Smoke>().i = i;
        }

        // ------------------------------------------------------------------ rooms
        public static Vector3 RoomOrigin(int slot)
        {
            int floor = 1 + slot / 2;
            float x = slot % 2 == 0 ? -W / 2 : 0;
            return new Vector3(x, floor * H, 0);
        }

        public Vector3 RoomLabelPoint(int slot) => RoomOrigin(slot) + new Vector3(W / 4, H - 0.35f, 0.3f);
        public Vector3 CommonPoint => new Vector3(-1.8f, H - 0.35f, 0.3f);
        public Vector3 KitchenPoint => new Vector3(3.25f, H - 0.35f, 0.3f);
        public Vector3 CellarPoint => new Vector3(0f, -0.4f, 0.3f);
        public Vector3 BoardPoint => new Vector3(-5.4f, 2.9f, 3.9f);
        public Vector3 DoorPoint => new Vector3(-7.2f, 2.3f, -0.6f);
        public Vector3 SmithPoint => new Vector3(8.0f, 3.4f, 1.5f);
        public static readonly Vector3 CartPos = new Vector3(-8.2f, 0, -4.6f);
        public Vector3 MerchantPoint => CartPos + new Vector3(0, 3.0f, 0);

        static readonly Color[] WallByTier = { Pal.H("6E4E32"), Pal.H("D9C9A6"), Pal.H("C98D5B"), Pal.H("7A2335") };
        static readonly Color[] FloorByTier = { Pal.H("6B4A2E"), Pal.H("8A6038"), Pal.H("9A6A3E"), Pal.H("5A3420") };

        void BuildRoom(int slot)
        {
            if (roomGo[slot] != null) Destroy(roomGo[slot]);
            int tier = S.rooms[slot];
            var o = RoomOrigin(slot);
            var go = new GameObject("Room " + (slot + 1));
            go.transform.SetParent(rooms, false);
            roomGo[slot] = go;
            var mb = new MB();
            var glowsAt = new List<Vector3>();
            float w = W / 2;
            float inX0 = o.x + (slot % 2 == 0 ? 0.02f : 0.14f), inX1 = o.x + w - (slot % 2 == 0 ? 0.14f : 0.02f);
            var r = new System.Random(slot * 13 + tier);

            if (tier < 0)
            {
                // unbuilt: dark, dusty storage with boards across
                Bx(mb, new Vector3(inX0, o.y, D - 0.02f), new Vector3(inX1, o.y + H - 0.22f, D), Pal.H("3A2A1E"));
                Planks(mb, new Vector3(inX0, o.y, 0.1f), new Vector3(inX1, o.y + 0.02f, D), Pal.H("4A3524"), slot);
                for (int i = 0; i < 3; i++)
                {
                    var c = new Vector3(o.x + 0.9f + i * 1.2f + (float)r.NextDouble() * 0.3f, o.y, 3.6f + (float)r.NextDouble() * 0.6f);
                    float s = 0.6f + (float)r.NextDouble() * 0.3f;
                    Bx(mb, c + new Vector3(-s / 2, 0, -s / 2), c + new Vector3(s / 2, s, s / 2), Pal.H("8A6038"));
                    Bx(mb, c + new Vector3(-s / 2 - 0.01f, s * 0.45f, -s / 2 - 0.01f), c + new Vector3(s / 2 + 0.01f, s * 0.55f, s / 2 + 0.01f), Pal.H("5A3A22"));
                }
                // cobwebs
                for (int k = 0; k < 2; k++)
                {
                    float cx = k == 0 ? inX0 + 0.05f : inX1 - 0.05f, sgn = k == 0 ? 1 : -1;
                    Vector3 corner = new Vector3(cx, o.y + H - 0.25f, D - 0.05f);
                    mb.Tri(Matrix4x4.identity, corner, corner + new Vector3(sgn * 0.9f, 0, 0), corner + new Vector3(0, -0.9f, 0), new Color(0.85f, 0.85f, 0.85f), Vector3.back);
                }
                // boards across the front
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(o.x + w / 2, o.y + 1.5f, 0.05f), Quaternion.Euler(0, 0, 12), Vector3.one), new Vector3(w * 0.95f, 0.22f, 0.06f), Pal.H("9A7048"));
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(o.x + w / 2, o.y + 1.1f, 0.06f), Quaternion.Euler(0, 0, -9), Vector3.one), new Vector3(w * 0.95f, 0.22f, 0.06f), Pal.H("8A6038"));
            }
            else
            {
                Color wall = WallByTier[tier], floor = FloorByTier[tier];
                Bx(mb, new Vector3(inX0, o.y, D - 0.02f), new Vector3(inX1, o.y + H - 0.22f, D), wall);
                Planks(mb, new Vector3(inX0, o.y, 0.1f), new Vector3(inX1, o.y + 0.02f, D), floor, slot + 5);
                if (tier >= 2) // wainscot + trim
                {
                    Bx(mb, new Vector3(inX0, o.y, D - 0.06f), new Vector3(inX1, o.y + 0.9f, D - 0.01f), tier == 3 ? Pal.H("4A2414") : Pal.H("7A5232"));
                    Bx(mb, new Vector3(inX0, o.y + 0.9f, D - 0.08f), new Vector3(inX1, o.y + 0.98f, D - 0.01f), tier == 3 ? Pal.H("D9B35A") : Pal.H("5A3A22"));
                }
                if (tier >= 1) // window on the back wall
                {
                    float wx = o.x + w - 1.3f;
                    Bx(mb, new Vector3(wx - 0.55f, o.y + 1.2f, D - 0.06f), new Vector3(wx + 0.55f, o.y + 2.4f, D - 0.02f), Pal.H("5A3A22"));
                    Bx(mb, new Vector3(wx - 0.45f, o.y + 1.3f, D - 0.08f), new Vector3(wx + 0.45f, o.y + 2.3f, D - 0.05f), S.region == 1 ? Pal.H("AFC8E8") : Pal.H("F3B27A"));
                    Bx(mb, new Vector3(wx - 0.02f, o.y + 1.3f, D - 0.1f), new Vector3(wx + 0.02f, o.y + 2.3f, D - 0.07f), Pal.H("5A3A22"));
                    Bx(mb, new Vector3(wx - 0.45f, o.y + 1.78f, D - 0.1f), new Vector3(wx + 0.45f, o.y + 1.82f, D - 0.07f), Pal.H("5A3A22"));
                    glowsAt.Add(new Vector3(wx, o.y + 1.8f, D - 0.1f));
                }
                float bx = o.x + 0.25f;
                switch (tier)
                {
                    case 0: // straw cot
                        Kit.Ico(mb, Kit.TRS(new Vector3(bx + 1.0f, o.y + 0.12f, D - 1.0f), Quaternion.identity, new Vector3(1.0f, 0.22f, 0.65f)), 1, Pal.H("D9B95A"), 0.15f, 0.15f, slot);
                        Bx(mb, new Vector3(bx + 0.35f, o.y + 0.2f, D - 1.5f), new Vector3(bx + 1.4f, o.y + 0.27f, D - 0.6f), Pal.H("8A6F5A"));
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(o.x + w - 0.8f, o.y, 1.5f)), 6, 0.25f, 0.2f, 0.4f, Pal.H("7A5232"), 0.1f, slot); // bucket
                        glowsAt.Add(new Vector3(o.x + w - 1.6f, o.y + 0.25f, D - 0.5f));
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(o.x + w - 1.6f, o.y, D - 0.5f)), 6, 0.06f, 0.05f, 0.18f, Pal.H("F3E9D2"), 0.02f, 1); // candle
                        break;
                    case 1: // plain room: wooden bed, table, stool
                        Bed(mb, new Vector3(bx, o.y, D - 2.1f), Pal.H("8A5A33"), Pal.H("C8B9A0"), Pal.H("6F8FB0"), false);
                        Table(mb, new Vector3(o.x + w - 1.5f, o.y, 1.9f), 0.45f, Pal.H("8A5A33"));
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(o.x + w - 1.5f, o.y + 0.82f, 1.9f)), 6, 0.05f, 0.04f, 0.18f, Pal.H("F3E9D2"), 0.02f, 1);
                        glowsAt.Add(new Vector3(o.x + w - 1.5f, o.y + 1.08f, 1.9f));
                        break;
                    case 2: // cozy room
                        Rug(mb, new Vector3(o.x + w / 2, o.y + 0.03f, 2.4f), 1.6f, 1.2f, Pal.H("2F6B6B"), Pal.H("D9B35A"));
                        Bed(mb, new Vector3(bx, o.y, D - 2.1f), Pal.H("6B4423"), Pal.H("F1E6D0"), Pal.H("2F6B6B"), true);
                        Bx(mb, new Vector3(o.x + w - 1.0f, o.y, D - 0.75f), new Vector3(o.x + w - 0.2f, o.y + 2.0f, D - 0.1f), Pal.H("7A5232")); // wardrobe
                        Bx(mb, new Vector3(o.x + w - 0.62f, o.y + 0.9f, D - 0.78f), new Vector3(o.x + w - 0.58f, o.y + 1.2f, D - 0.74f), Pal.H("D9B35A"));
                        Table(mb, new Vector3(o.x + w - 1.4f, o.y, 1.4f), 0.4f, Pal.H("6B4423"));
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(o.x + w - 1.4f, o.y + 0.8f, 1.4f)), 6, 0.12f, 0.08f, 0.25f, Pal.H("B86B3A"), 0.05f, 2); // pot
                        Kit.Bush(mb, Kit.TRS(new Vector3(o.x + w - 1.4f, o.y + 1.0f, 1.4f), 0, 0.35f), slot);
                        glowsAt.Add(new Vector3(o.x + 0.4f, o.y + 1.9f, D - 0.2f));
                        Bx(mb, new Vector3(o.x + 0.3f, o.y + 1.6f, D - 0.2f), new Vector3(o.x + 0.5f, o.y + 1.8f, D - 0.05f), Pal.H("D9B35A")); // wall sconce
                        break;
                    default: // royal suite
                        Rug(mb, new Vector3(o.x + w / 2, o.y + 0.03f, 2.3f), 2.1f, 1.5f, Pal.H("7A1E2E"), Pal.H("D9B35A"));
                        Bed(mb, new Vector3(bx, o.y, D - 2.2f), Pal.H("4A2414"), Pal.H("F7F1E3"), Pal.H("8E1E3A"), true);
                        // canopy posts and top
                        for (int k = 0; k < 4; k++)
                        {
                            float px = bx + (k % 2 == 0 ? 0.05f : 1.95f), pz = D - 2.2f + (k < 2 ? 0.05f : 2.05f);
                            Bx(mb, new Vector3(px - 0.05f, o.y, pz - 0.05f), new Vector3(px + 0.05f, o.y + 2.3f, pz + 0.05f), Pal.H("D9B35A"));
                        }
                        Bx(mb, new Vector3(bx - 0.05f, o.y + 2.25f, D - 2.3f), new Vector3(bx + 2.05f, o.y + 2.4f, D - 0.1f), Pal.H("8E1E3A"));
                        Bx(mb, new Vector3(bx - 0.06f, o.y + 1.7f, D - 2.3f), new Vector3(bx + 0.02f, o.y + 2.3f, D - 0.1f), Pal.H("A8324E"));
                        // treasure chest + painting + chandelier
                        Bx(mb, new Vector3(o.x + w - 1.3f, o.y, 1.0f), new Vector3(o.x + w - 0.5f, o.y + 0.5f, 1.55f), Pal.H("7A4E2D"));
                        Bx(mb, new Vector3(o.x + w - 1.32f, o.y + 0.22f, 0.98f), new Vector3(o.x + w - 0.48f, o.y + 0.3f, 1.57f), Pal.H("D9B35A"));
                        Bx(mb, new Vector3(o.x + 0.6f, o.y + 2.0f, D - 0.08f), new Vector3(o.x + 0.62f + 0.01f, o.y + 2.01f, D - 0.07f), Pal.H("D9B35A"));
                        Bx(mb, new Vector3(o.x + 2.6f, o.y + 1.1f, D - 0.1f), new Vector3(o.x + 3.5f, o.y + 2.0f, D - 0.06f), Pal.H("D9B35A"));
                        Bx(mb, new Vector3(o.x + 2.7f, o.y + 1.2f, D - 0.12f), new Vector3(o.x + 3.4f, o.y + 1.9f, D - 0.1f), Pal.H("4A7A9A"));
                        Kit.Ico(mb, Kit.TRS(new Vector3(o.x + 3.05f, o.y + 1.4f, D - 0.13f), Quaternion.identity, new Vector3(0.3f, 0.15f, 0.02f)), 0, Pal.H("3F6B4A"), 0f, 0.1f, 1);
                        Vector3 ch = new Vector3(o.x + w / 2, o.y + 2.45f, 2.2f);
                        Kit.Cone(mb, Matrix4x4.Translate(ch), 8, 0.45f, 0.4f, 0.06f, Pal.H("D9B35A"), 0.05f, 3);
                        Bx(mb, ch + new Vector3(-0.02f, 0, -0.02f), ch + new Vector3(0.02f, H - 2.65f, 0.02f), Pal.H("2B2B2B"));
                        glowsAt.Add(ch + new Vector3(0, 0.2f, 0));
                        break;
                }
            }
            var m = mb.Build("room");
            Obj(go.transform, "mesh", m);
            if (tier >= 0)
            {
                // the lamp gets brighter at night (see UpdateDay)
                var rl = new GameObject("Room Light").AddComponent<Light>();
                rl.transform.SetParent(go.transform, false);
                rl.transform.position = o + new Vector3(W / 4, H * 0.7f, D * 0.45f);
                rl.type = LightType.Point;
                rl.color = tier == 3 ? Pal.H("FFC27A") : Pal.H("FFB36B");
                rl.range = 5.5f;
                rl.intensity = 0.55f + tier * 0.25f;
                rl.shadows = LightShadows.None;
                roomLights.Add(new KeyValuePair<Light, float>(rl, rl.intensity));
            }
            foreach (var p in glowsAt) Glow(go.transform, p + new Vector3(0, 0, -0.05f), tier == 3 ? 1.6f : 0.8f, new Color(1f, 0.75f, 0.35f, tier == 3 ? 0.55f : 0.45f));
            HitBox(go.transform, "room:" + slot, o + new Vector3(w / 2, H / 2, D / 2), new Vector3(w - 0.2f, H - 0.2f, D));
        }

        static void Bed(MB mb, Vector3 p, Color frame, Color sheet, Color blanket, bool headboard)
        {
            Bx(mb, p + new Vector3(0, 0, 0), p + new Vector3(2.0f, 0.45f, 2.1f), frame);
            Bx(mb, p + new Vector3(0.05f, 0.45f, 0.05f), p + new Vector3(1.95f, 0.62f, 2.05f), sheet);
            Bx(mb, p + new Vector3(0.03f, 0.5f, 0.0f), p + new Vector3(1.97f, 0.68f, 1.35f), blanket);
            Kit.Ico(mb, Kit.TRS(p + new Vector3(1.0f, 0.72f, 1.75f), Quaternion.identity, new Vector3(0.6f, 0.13f, 0.25f)), 1, Color.white, 0.05f, 0.05f, 2);
            Bx(mb, p + new Vector3(-0.05f, 0, 2.05f), p + new Vector3(2.05f, headboard ? 1.4f : 0.9f, 2.15f), frame);
        }

        static void Table(MB mb, Vector3 p, float rad, Color c)
        {
            Kit.Cone(mb, Matrix4x4.Translate(p + Vector3.up * 0.72f), 8, rad, rad, 0.08f, c, 0.06f, 3);
            Kit.Cone(mb, Matrix4x4.Translate(p), 6, 0.08f, 0.06f, 0.72f, c * 0.8f, 0.05f, 4);
            Kit.Cone(mb, Matrix4x4.Translate(p), 6, 0.3f, 0.25f, 0.06f, c * 0.8f, 0.05f, 5);
        }

        static void Rug(MB mb, Vector3 c, float hw, float hd, Color main, Color border)
        {
            Bx(mb, c + new Vector3(-hw, 0, -hd), c + new Vector3(hw, 0.02f, hd), border);
            Bx(mb, c + new Vector3(-hw + 0.12f, 0.005f, -hd + 0.12f), c + new Vector3(hw - 0.12f, 0.03f, hd - 0.12f), main);
        }

        static void Barrel(MB mb, Vector3 p, float s, int seed, bool lying = false)
        {
            var m = lying ? Matrix4x4.TRS(p + new Vector3(0, s * 0.42f, 0), Quaternion.Euler(0, 0, 90), Vector3.one * s) * Matrix4x4.Translate(new Vector3(0, -0.5f, 0))
                          : Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * s);
            Kit.Cone(mb, m, 9, 0.36f, 0.42f, 0.5f, Pal.H("9A6A3E"), 0.1f, seed);
            Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(0, 0.5f, 0)), 9, 0.42f, 0.36f, 0.5f, Pal.H("9A6A3E"), 0.1f, seed + 1);
            Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(0, 0.18f, 0)), 9, 0.405f, 0.405f, 0.06f, Pal.H("4A4A4A"), 0.02f, seed);
            Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(0, 0.76f, 0)), 9, 0.405f, 0.405f, 0.06f, Pal.H("4A4A4A"), 0.02f, seed);
        }

        // ------------------------------------------------------------------ common room, kitchen, cellar, board
        void BuildCommon()
        {
            Clear(common);
            foreach (var p in patrons) if (p.go != null) Destroy(p.go);
            patrons.Clear();
            var mb = new MB();
            float x0 = -W / 2 + 0.02f, x1 = SplitX - 0.12f;
            Bx(mb, new Vector3(x0, 0, D - 0.02f), new Vector3(x1, H - 0.22f, D), Pal.H("C9A97A"));
            Bx(mb, new Vector3(x0, 0, D - 0.06f), new Vector3(x1, 1.0f, D - 0.01f), Pal.H("6B4423"));
            Planks(mb, new Vector3(x0, 0, 0.1f), new Vector3(x1, 0.02f, D), Pal.H("7A5232"), 3);
            // ceiling beams
            for (int i = 0; i < 4; i++) Bx(mb, new Vector3(x0, H - 0.45f, 0.4f + i * 1.3f), new Vector3(x1, H - 0.22f, 0.65f + i * 1.3f), Pal.H("5A3A22"));
            // fireplace at the back left
            float fx = -3.45f;
            Bx(mb, new Vector3(fx - 1.0f, 0, D - 0.7f), new Vector3(fx + 1.0f, H - 0.22f, D - 0.02f), Pal.H("8D8A84"));
            Bx(mb, new Vector3(fx - 0.6f, 0.05f, D - 0.75f), new Vector3(fx + 0.6f, 1.0f, D - 0.25f), Pal.H("1E1410"));
            Bx(mb, new Vector3(fx - 1.15f, 1.2f, D - 0.85f), new Vector3(fx + 1.15f, 1.35f, D - 0.02f), Pal.H("5A3A22")); // mantel
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(fx - 0.2f, 0.15f, D - 0.5f), Quaternion.Euler(0, 20, 90), Vector3.one), new Vector3(0.14f, 0.7f, 0.14f), Pal.H("6B4423"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(fx + 0.15f, 0.15f, D - 0.5f), Quaternion.Euler(0, -25, 90), Vector3.one), new Vector3(0.14f, 0.7f, 0.14f), Pal.H("6B4423"));
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(fx, 0.2f, D - 0.5f)), 5, 0.25f, 0f, 0.55f, Pal.H("FF8A2A"), 0.2f, 1);
            Kit.Cone(mb, Matrix4x4.Translate(new Vector3(fx + 0.1f, 0.2f, D - 0.45f)), 5, 0.15f, 0f, 0.4f, Pal.H("FFD34A"), 0.2f, 2);
            // trophy over the mantel: grows with legend wins
            if (S.legendWins > 0) Kit.Ico(mb, Kit.TRS(new Vector3(fx, 1.9f, D - 0.1f), Quaternion.identity, new Vector3(0.55f, 0.4f, 0.1f)), 1, S.region == 1 ? Pal.H("DDEEFF") : Pal.H("6E8B3D"), 0.2f, 0.1f, 9);
            // the bar counter
            float bx0 = -1.6f, bx1 = 1.1f;
            Bx(mb, new Vector3(bx0, 0, 2.7f), new Vector3(bx1, 1.05f, 3.2f), Pal.H("7A4E2D"));
            Bx(mb, new Vector3(bx0 - 0.08f, 1.05f, 2.62f), new Vector3(bx1 + 0.08f, 1.15f, 3.28f), Pal.H("5A3420"));
            // shelf with bottles + barrels behind
            Bx(mb, new Vector3(bx0, 1.6f, D - 0.35f), new Vector3(bx1, 1.68f, D - 0.05f), Pal.H("5A3A22"));
            var r = new System.Random(4);
            for (int i = 0; i < 9; i++)
            {
                Color bc = new[] { Pal.H("3E7A4A"), Pal.H("8E3B2E"), Pal.H("D9B35A"), Pal.H("4F6FA8") }[r.Next(4)];
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(bx0 + 0.15f + i * 0.3f, 1.68f, D - 0.2f)), 6, 0.07f, 0.03f, 0.32f, bc, 0.05f, i);
            }
            Barrel(mb, new Vector3(bx0 + 0.45f, 0, D - 0.5f), 0.9f, 1, false);
            Barrel(mb, new Vector3(bx1 - 0.45f, 0, D - 0.5f), 0.9f, 2, false);
            // tables: more with every few bar levels
            int tables = Mathf.Clamp(1 + S.bar / 8 + (DayTime.Busy ? 1 : 0), 1, 4);
            Vector3[] tpos = { new Vector3(-3.2f, 0, 1.6f), new Vector3(-0.6f, 0, 1.3f), new Vector3(-4.1f, 0, 3.0f), new Vector3(0.7f, 0, 1.0f) };
            for (int i = 0; i < tables; i++)
            {
                Table(mb, tpos[i], 0.5f, Pal.H("8A5A33"));
                for (int k = 0; k < 2; k++)
                {
                    var sp = tpos[i] + new Vector3(k == 0 ? -0.75f : 0.75f, 0, 0);
                    Kit.Cone(mb, Matrix4x4.Translate(sp), 6, 0.2f, 0.2f, 0.45f, Pal.H("6B4423"), 0.06f, i * 3 + k);
                }
                Kit.Cone(mb, Matrix4x4.Translate(tpos[i] + new Vector3(0.1f, 0.8f, 0)), 6, 0.05f, 0.04f, 0.15f, Pal.H("F3E9D2"), 0.02f, i);
            }
            // banners for each region conquered
            for (int i = 0; i <= S.region; i++)
            {
                Color bc = i == 0 ? Pal.H("3E7A4A") : Pal.H("4F6FA8");
                float x = -1.2f + i * 0.8f;
                Bx(mb, new Vector3(x, 1.7f, D - 0.06f), new Vector3(x + 0.5f, 2.6f, D - 0.03f), bc);
                Bx(mb, new Vector3(x - 0.05f, 2.6f, D - 0.07f), new Vector3(x + 0.55f, 2.66f, D - 0.03f), Pal.H("D9B35A"));
            }
            Obj(common, "mesh", mb.Build("common"));
            // fire glow + light
            Glow(common, new Vector3(fx, 0.55f, D - 0.9f), 1.8f, new Color(1f, 0.55f, 0.15f, 0.6f));
            var fl = new GameObject("Fire Light").AddComponent<Light>();
            fl.transform.SetParent(common, false);
            fl.transform.position = new Vector3(fx, 0.9f, D - 1.4f);
            fl.type = LightType.Point; fl.color = Pal.H("FF9A4A"); fl.range = 7f; fl.intensity = 1.6f;
            fireLights.Add(fl);
            for (int i = 0; i < tables; i++) Glow(common, tpos[i] + new Vector3(0.1f, 1.02f, -0.05f), 0.6f, new Color(1f, 0.75f, 0.35f, 0.45f));
            HitBox(common, "bar", new Vector3((x0 + x1) / 2, H / 2, D / 2), new Vector3(x1 - x0, H - 0.2f, D));

            // innkeeper behind the bar
            if (keeperFig == null) keeperFig = NewFig(Figures.Staff(Figures.Worker.Innkeeper), new Vector3(-0.3f, 0, 3.75f));
            // the bard on a little stage by the fire
            if (bardFig != null) { Destroy(bardFig.go); bardFig = null; }
            if (S.bard > 0)
            {
                var bm = new MB();
                Kit.Cone(bm, Matrix4x4.Translate(new Vector3(-4.3f, 0, 1.0f)), 9, 0.7f, 0.65f, 0.25f, Pal.H("7A4E2D"), 0.05f, 31);
                Obj(common, "stage", bm.Build("stage"));
                bardFig = NewFig(Figures.Bard(), new Vector3(-4.3f, 0.25f, 1.0f));
                bardFig.yaw = 30;
            }
            // patrons at the tables
            int count = Mathf.Clamp(1 + S.bar / 4 + (DayTime.Busy ? 2 : 0), 1, tables * 2);
            for (int i = 0; i < count; i++)
            {
                int t = i / 2, k = i % 2;
                var p = tpos[t] + new Vector3(k == 0 ? -0.75f : 0.75f, 0.42f, 0);
                var f = NewFig(Figures.Patron(S.region * 100 + i * 7 + 3), p);
                f.yaw = k == 0 ? 60 : -60;
                f.go.transform.localScale = new Vector3(1, 0.85f, 1);
                patrons.Add(f);
            }
        }

        void BuildKitchen()
        {
            Clear(kitchen);
            if (cookFig != null) { Destroy(cookFig.go); cookFig = null; }
            var mb = new MB();
            float x0 = SplitX + 0.12f, x1 = W / 2 - 0.02f;
            int k = S.kitchen;
            if (k <= 0)
            {
                Bx(mb, new Vector3(x0, 0, D - 0.02f), new Vector3(x1, H - 0.22f, D), Pal.H("3A2A1E"));
                Planks(mb, new Vector3(x0, 0, 0.1f), new Vector3(x1, 0.02f, D), Pal.H("4A3524"), 9);
                Bx(mb, new Vector3(x0 + 0.5f, 0, 3.4f), new Vector3(x0 + 1.3f, 0.8f, 4.3f), Pal.H("8A6038"));
                Kit.Box(mb, Matrix4x4.TRS(new Vector3((x0 + x1) / 2, 1.4f, 0.05f), Quaternion.Euler(0, 0, 10), Vector3.one), new Vector3(x1 - x0, 0.22f, 0.06f), Pal.H("9A7048"));
                Kit.Box(mb, Matrix4x4.TRS(new Vector3((x0 + x1) / 2, 1.0f, 0.06f), Quaternion.Euler(0, 0, -8), Vector3.one), new Vector3(x1 - x0, 0.22f, 0.06f), Pal.H("8A6038"));
            }
            else
            {
                Bx(mb, new Vector3(x0, 0, D - 0.02f), new Vector3(x1, H - 0.22f, D), Pal.H("D8CBB0"));
                // tiles
                for (int i = 0; i < 7; i++)
                    for (int j = 0; j < 9; j++)
                        Bx(mb, new Vector3(x0 + i * 0.5f + 0.01f, 0, 0.1f + j * 0.55f + 0.01f), new Vector3(x0 + i * 0.5f + 0.49f, 0.025f, 0.1f + j * 0.55f + 0.54f), (i + j) % 2 == 0 ? Pal.H("B9A88A") : Pal.H("8E7F68"));
                // stove
                Bx(mb, new Vector3(3.3f, 0, D - 1.0f), new Vector3(4.8f, 1.0f, D - 0.05f), Pal.H("4A4A4A"));
                Bx(mb, new Vector3(3.5f, 0.15f, D - 1.02f), new Vector3(4.6f, 0.7f, D - 0.9f), Pal.H("1A1210"));
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(3.8f, 0.2f, D - 0.95f)), 5, 0.18f, 0f, 0.35f, Pal.H("FF8A2A"), 0.2f, 1);
                Bx(mb, new Vector3(4.2f, 1.0f, D - 0.5f), new Vector3(4.5f, H - 0.22f, D - 0.2f), Pal.H("4A4A4A"));
                // pot
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(3.75f, 1.0f, D - 0.55f)), 9, 0.3f, 0.34f, 0.45f, Pal.H("3A3A3A"), 0.05f, 2);
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(3.75f, 1.42f, D - 0.55f)), 9, 0.3f, 0.3f, 0.03f, Pal.H("B8762F"), 0.05f, 2);
                // counter with bowls (shows meals in stock)
                Bx(mb, new Vector3(x0 + 0.1f, 0, 1.0f), new Vector3(x0 + 0.8f, 0.95f, 3.0f), Pal.H("8A5A33"));
                Bx(mb, new Vector3(x0 + 0.05f, 0.95f, 0.95f), new Vector3(x0 + 0.85f, 1.02f, 3.05f), Pal.H("A9773F"));
                // shelves with jars, hanging ham + garlic
                Bx(mb, new Vector3(x0 + 0.2f, 1.9f, D - 0.35f), new Vector3(3.1f, 1.97f, D - 0.05f), Pal.H("5A3A22"));
                for (int i = 0; i < 4; i++) Kit.Cone(mb, Matrix4x4.Translate(new Vector3(x0 + 0.4f + i * 0.33f, 1.97f, D - 0.2f)), 6, 0.1f, 0.1f, 0.25f, new[] { Pal.H("C8483A"), Pal.H("D9B35A"), Pal.H("7E9B4A"), Pal.H("B86B3A") }[i], 0.05f, i);
                if (k >= 3) Kit.Ico(mb, Kit.TRS(new Vector3(2.5f, 2.3f, 2.5f), Quaternion.Euler(0, 0, 20), new Vector3(0.25f, 0.4f, 0.25f)), 1, Pal.H("B5554A"), 0.1f, 0.08f, 3);
                if (k >= 6) Kit.Ico(mb, Kit.TRS(new Vector3(2.9f, 2.4f, 3.5f), Quaternion.Euler(0, 0, -15), new Vector3(0.22f, 0.34f, 0.22f)), 1, Pal.H("B5554A"), 0.1f, 0.08f, 4);
                if (k >= 8)
                {   // a roast on a spit for the feast
                    Bx(mb, new Vector3(2.2f, 0.9f, 1.6f), new Vector3(3.0f, 0.95f, 1.66f), Pal.H("4A4A4A"));
                    Kit.Ico(mb, Kit.TRS(new Vector3(2.6f, 0.95f, 1.63f), Quaternion.identity, new Vector3(0.35f, 0.22f, 0.22f)), 1, Pal.H("A0522D"), 0.1f, 0.1f, 5);
                }
                Glow(kitchen, new Vector3(3.8f, 0.5f, D - 1.2f), 1.1f, new Color(1f, 0.55f, 0.15f, 0.55f));
                AddLight(kitchen, new Vector3(3.4f, 1.6f, 2.6f), Pal.H("FFB060"), 5.5f, 1.0f);
                Glow(kitchen, new Vector3(3.75f, 1.8f, D - 0.55f), 0.7f, new Color(0.95f, 0.95f, 1f, 0.18f), false).gameObject.AddComponent<Smoke>().i = 0;
            }
            Obj(kitchen, "mesh", mb.Build("kitchen"));
            meals = new GameObject("Meals").transform;
            meals.SetParent(kitchen, false);
            mealsShown = -1;
            HitBox(kitchen, "kitchen", new Vector3((x0 + x1) / 2, H / 2, D / 2), new Vector3(x1 - x0, H - 0.2f, D));
            if (S.cook && k > 0) cookFig = NewFig(Figures.Staff(Figures.Worker.Cook), new Vector3(3.2f, 0, 2.6f));
        }

        Transform meals;
        int mealsShown = -1;
        Mesh bowlMesh;

        void UpdateMeals()
        {
            if (meals == null || S.kitchen <= 0) return;
            int n = Mathf.Clamp((int)(S.meals / Mathf.Max(1, Sim.MealCap(S)) * 8 + 0.999f), 0, 8);
            if (S.meals < 1) n = 0;
            if (n == mealsShown) return;
            mealsShown = n;
            Clear(meals);
            if (bowlMesh == null)
            {
                var mb = new MB();
                Kit.Cone(mb, Matrix4x4.identity, 7, 0.09f, 0.15f, 0.1f, Pal.H("D8CBB0"), 0.05f, 1);
                Kit.Cone(mb, Matrix4x4.Translate(Vector3.up * 0.08f), 7, 0.13f, 0.13f, 0.02f, Pal.H("B5652F"), 0.05f, 2);
                bowlMesh = mb.Build("bowl");
            }
            float x = SplitX + 0.47f;
            for (int i = 0; i < n; i++)
            {
                var go = Obj(meals, "bowl", bowlMesh);
                go.transform.position = new Vector3(x + (i % 2) * 0.12f - 0.06f, 1.02f + (i / 4) * 0.11f, 1.25f + (i % 4) * 0.45f);
            }
        }

        void BuildCellar()
        {
            Clear(cellar);
            if (brewerFig != null) { Destroy(brewerFig.go); brewerFig = null; }
            var mb = new MB();
            float x0 = -W / 2 + 0.02f, x1 = W / 2 - 0.02f, y0 = -H;
            Bx(mb, new Vector3(x0, y0, D - 0.02f), new Vector3(x1, -0.22f, D), Pal.H("6F6C67"));
            var r = new System.Random(8);
            for (int row = 0; row < 5; row++)
                for (int k = 0; k < 9; k++)
                {
                    float x = x0 + k * 1.12f + (row % 2) * 0.56f, y = y0 + row * 0.58f;
                    if (x + 1.05f > x1) continue;
                    Color c = Color.Lerp(Pal.H("8D8A84"), Pal.H("75726C"), (float)r.NextDouble()); c.a = 1;
                    Bx(mb, new Vector3(x + 0.03f, y + 0.03f, D - 0.06f), new Vector3(x + 1.08f, y + 0.55f, D - 0.01f), c);
                }
            Bx(mb, new Vector3(x0, y0, 0.1f), new Vector3(x1, y0 + 0.03f, D), Pal.H("5E5A55"));
            // barrel racks: more barrels with cellar levels
            int barrels = Mathf.Clamp(3 + S.cellar, 3, 16);
            for (int i = 0; i < barrels; i++)
            {
                int row = i / 8, col = i % 8;
                var p = new Vector3(x0 + 0.65f + col * 1.15f, y0 + row * 0.95f, D - 0.75f - row * 0.05f);
                if (row == 1) p.x += 0.55f;
                if (p.x > x1 - 0.5f) continue;
                Barrel(mb, p, 0.95f, i, true);
            }
            // wine racks / sacks
            for (int i = 0; i < 3; i++) Kit.Ico(mb, Kit.TRS(new Vector3(x1 - 0.6f - i * 0.55f, y0 + 0.3f, 1.2f), Quaternion.identity, new Vector3(0.3f, 0.35f, 0.3f)), 1, Pal.H("C2A97A"), 0.15f, 0.1f, i);
            if (S.brewer)
            {
                // copper brewing vat with a pipe
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(-3.6f, y0, 1.8f)), 10, 0.8f, 0.7f, 1.5f, Pal.H("C47A3E"), 0.06f, 3);
                Kit.Cone(mb, Matrix4x4.Translate(new Vector3(-3.6f, y0 + 1.5f, 1.8f)), 10, 0.7f, 0.15f, 0.5f, Pal.H("D98C4E"), 0.06f, 4);
                Bx(mb, new Vector3(-3.65f, y0 + 1.9f, 1.75f), new Vector3(-2.2f, y0 + 2.0f, 1.85f), Pal.H("B86B3A"));
            }
            // stairs going up at the right
            for (int i = 0; i < 6; i++) Bx(mb, new Vector3(x1 - 1.1f, y0 + i * 0.5f, 0.3f + i * 0.0f), new Vector3(x1 - 0.1f, y0 + i * 0.5f + 0.12f, 1.0f), Pal.H("7A5232"));
            Obj(cellar, "mesh", mb.Build("cellar"));
            Glow(cellar, new Vector3(-0.5f, -1.0f, D - 0.2f), 1.0f, new Color(1f, 0.7f, 0.3f, 0.45f));
            AddLight(cellar, new Vector3(-1.5f, -1.2f, 2.4f), Pal.H("FFA850"), 7f, 0.9f);
            AddLight(cellar, new Vector3(3.0f, -1.2f, 2.4f), Pal.H("FFA850"), 6f, 0.7f);
            Glow(cellar, new Vector3(2.8f, -1.0f, D - 0.2f), 1.0f, new Color(1f, 0.7f, 0.3f, 0.45f));
            HitBox(cellar, "cellar", new Vector3(0, -H / 2, D / 2), new Vector3(W, H - 0.2f, D));
            if (S.brewer) brewerFig = NewFig(Figures.Staff(Figures.Worker.Brewer), new Vector3(-2.4f, y0, 1.6f));
        }

        void BuildBoard(int pins)
        {
            Clear(board);
            var mb = new MB();
            float x = -W / 2 - Wall - 0.08f;
            Vector3 c = new Vector3(x, 1.9f, 3.9f);
            Bx(mb, new Vector3(x - 0.06f, 1.2f, 3.2f), new Vector3(x, 2.6f, 4.6f), Pal.H("7A5232"));
            Bx(mb, new Vector3(x - 0.1f, 2.55f, 3.1f), new Vector3(x, 2.7f, 4.7f), Pal.H("5A3A22"));
            var r = new System.Random(pins + 3);
            for (int i = 0; i < pins; i++)
            {
                float zz = 3.35f + (i % 3) * 0.42f, yy = 1.35f + (i / 3) * 0.42f;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(x - 0.08f, yy + 0.16f, zz + 0.15f), Quaternion.Euler((float)r.NextDouble() * 16 - 8, 0, 0), Vector3.one), new Vector3(0.02f, 0.34f, 0.3f), Pal.H("F1E6C8"));
                Bx(mb, new Vector3(x - 0.1f, yy + 0.28f, zz + 0.13f), new Vector3(x - 0.08f, yy + 0.32f, zz + 0.17f), Pal.H("C8483A"));
            }
            Obj(board, "mesh", mb.Build("board"));
            HitBox(board, "board", c + new Vector3(-0.4f, 0, 0), new Vector3(1.2f, 2.0f, 2.0f));
        }

        void BuildSmith()
        {
            Clear(smithT);
            if (smithFig != null) { Destroy(smithFig.go); smithFig = null; }
            if (S.smith <= 0) return;
            var mb = new MB();
            Vector3 o = new Vector3(6.3f, 0, 0.4f);
            Color wood = Pal.H("6B4423"), stone = Pal.H("8D8A84");
            Bx(mb, o + new Vector3(0, 0, 0), o + new Vector3(3.6f, 0.15f, 3.6f), Pal.H("7E7A74"));
            for (int k = 0; k < 4; k++)
            {
                float px = k % 2 == 0 ? 0.15f : 3.45f, pz = k < 2 ? 0.15f : 3.45f;
                Bx(mb, o + new Vector3(px - 0.12f, 0, pz - 0.12f), o + new Vector3(px + 0.12f, 2.6f + (pz > 1 ? 0.5f : 0), pz + 0.12f), wood);
            }
            // sloped roof
            Kit.Box(mb, Matrix4x4.TRS(o + new Vector3(1.8f, 3.05f, 1.8f), Quaternion.Euler(-9, 0, 0), Vector3.one), new Vector3(4.2f, 0.18f, 4.3f), S.region == 2 ? Pal.H("C9733A") : Pal.H("5A4A3A"));
            // forge with chimney
            Bx(mb, o + new Vector3(2.2f, 0.15f, 2.3f), o + new Vector3(3.4f, 1.1f, 3.4f), stone);
            Bx(mb, o + new Vector3(2.35f, 0.5f, 2.25f), o + new Vector3(3.25f, 0.95f, 2.35f), Pal.H("1E1410"));
            Kit.Cone(mb, Matrix4x4.Translate(o + new Vector3(2.8f, 0.5f, 2.6f)), 5, 0.3f, 0f, 0.4f, Pal.H("FF8A2A"), 0.2f, 1);
            Bx(mb, o + new Vector3(2.55f, 1.1f, 2.6f), o + new Vector3(3.15f, 4.2f, 3.2f), stone);
            // anvil
            Bx(mb, o + new Vector3(1.0f, 0.15f, 1.5f), o + new Vector3(1.4f, 0.75f, 1.9f), Pal.H("6B4423"));
            Bx(mb, o + new Vector3(0.75f, 0.75f, 1.45f), o + new Vector3(1.75f, 1.0f, 1.95f), Pal.H("3A3D42"));
            Kit.Cone(mb, Matrix4x4.TRS(o + new Vector3(0.6f, 0.88f, 1.7f), Quaternion.Euler(0, 0, 90), Vector3.one), 5, 0.12f, 0f, 0.3f, Pal.H("3A3D42"), 0.05f, 2);
            // weapon rack with swords
            Bx(mb, o + new Vector3(0.2f, 0.15f, 3.2f), o + new Vector3(1.8f, 1.5f, 3.35f), wood);
            for (int k = 0; k < 4; k++) Bx(mb, o + new Vector3(0.4f + k * 0.38f, 0.4f, 3.1f), o + new Vector3(0.46f + k * 0.38f, 1.6f, 3.16f), Pal.H("C8CED6"));
            // sign
            Bx(mb, o + new Vector3(-0.3f, 1.9f, -0.05f), o + new Vector3(0.9f, 2.5f, 0.02f), Pal.H("A9773F"));
            Kit.Box(mb, Matrix4x4.TRS(o + new Vector3(0.3f, 2.2f, -0.08f), Quaternion.Euler(0, 0, 45), Vector3.one), new Vector3(0.08f, 0.5f, 0.02f), Pal.H("3A3D42"));
            Kit.Box(mb, Matrix4x4.TRS(o + new Vector3(0.3f, 2.2f, -0.08f), Quaternion.Euler(0, 0, -45), Vector3.one), new Vector3(0.08f, 0.5f, 0.02f), Pal.H("3A3D42"));
            // tool upgrades as the smithy grows
            for (int k = 1; k < S.smith; k++) Barrel(mb, o + new Vector3(3.9f, 0, 0.4f + k * 0.9f), 0.7f, k, false);
            Obj(smithT, "mesh", mb.Build("smith"));
            smithGlow = Glow(smithT, o + new Vector3(2.8f, 0.8f, 2.0f), 1.3f, new Color(1f, 0.5f, 0.15f, 0.6f), false);
            HitBox(smithT, "smith", o + new Vector3(1.8f, 1.5f, 1.8f), new Vector3(3.8f, 3.2f, 3.8f));
            smithFig = NewFig(Figures.Staff(Figures.Worker.Smith), o + new Vector3(1.3f, 0.15f, 1.0f));
            smithFig.yaw = -20;
        }

        readonly List<KeyValuePair<Transform, float>> seasonLights = new List<KeyValuePair<Transform, float>>();

        void BuildDecor()
        {
            Clear(decorT);
            var mb = new MB();
            var glows = new List<Vector3>();
            Color gold = Pal.H("D9B35A"), wood = Pal.H("6B4423"), iron = Pal.H("8C9199");
            foreach (int d in S.decor)
                switch (d)
                {
                    case 0: // stag trophy above the bar
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.3f, 2.35f, D - 0.08f)), new Vector3(0.6f, 0.7f, 0.06f), wood);
                        Kit.Cone(mb, Kit.TRS(new Vector3(-0.3f, 2.25f, D - 0.25f), Quaternion.Euler(-80, 0, 0), Vector3.one), 6, 0.14f, 0.07f, 0.35f, Pal.H("8A5A33"), 0.05f, 1);
                        for (int k = 0; k < 2; k++)
                        {
                            float sx = k == 0 ? -1 : 1;
                            Kit.Box(mb, Kit.TRS(new Vector3(-0.3f + sx * 0.2f, 2.6f, D - 0.25f), Quaternion.Euler(0, 0, -sx * 35), Vector3.one), new Vector3(0.05f, 0.45f, 0.05f), Pal.H("E8DCC0"));
                            Kit.Box(mb, Kit.TRS(new Vector3(-0.3f + sx * 0.33f, 2.8f, D - 0.25f), Quaternion.Euler(0, 0, sx * 20), Vector3.one), new Vector3(0.04f, 0.25f, 0.04f), Pal.H("E8DCC0"));
                        }
                        break;
                    case 1: // golden tankard on the bar
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.6f, 1.15f, 2.95f)), 8, 0.13f, 0.13f, 0.3f, gold, 0.05f, 2);
                        glows.Add(new Vector3(0.6f, 1.35f, 2.8f));
                        break;
                    case 2: // bear-skin rug
                        Kit.Ico(mb, Kit.TRS(new Vector3(-2.2f, 0.04f, 1.1f), Quaternion.identity, new Vector3(1.1f, 0.03f, 0.7f)), 1, Pal.H("4A3020"), 0.1f, 0.08f, 3);
                        Kit.Ico(mb, Kit.TRS(new Vector3(-1.05f, 0.1f, 1.1f), Quaternion.identity, new Vector3(0.22f, 0.12f, 0.2f)), 1, Pal.H("4A3020"), 0.05f, 0.05f, 4);
                        break;
                    case 3: // guild banners on the outside wall
                        for (int k = 0; k < 3; k++)
                        {
                            float y = H * (k + 1) + 0.6f;
                            Color bc = new[] { Pal.H("8E1E3A"), Pal.H("2F6B6B"), Pal.H("5B5FD6") }[k];
                            Bx(mb, new Vector3(-W / 2 - Wall - 0.2f, y + 1.4f, 3.7f), new Vector3(-W / 2 - Wall - 0.1f, y + 1.5f, 4.7f), wood);
                            Bx(mb, new Vector3(-W / 2 - Wall - 0.2f, y, 3.8f), new Vector3(-W / 2 - Wall - 0.14f, y + 1.4f, 4.6f), bc);
                            Bx(mb, new Vector3(-W / 2 - Wall - 0.22f, y + 0.5f, 4.05f), new Vector3(-W / 2 - Wall - 0.2f, y + 0.9f, 4.35f), gold);
                        }
                        break;
                    case 4: // map table by the road
                        Bx(mb, new Vector3(-8.6f, 0.75f, 2.9f), new Vector3(-7.4f, 0.85f, 3.9f), wood);
                        Bx(mb, new Vector3(-8.5f, 0.85f, 3.0f), new Vector3(-7.5f, 0.87f, 3.8f), Pal.H("E8D9B0"));
                        for (int k = 0; k < 4; k++) Bx(mb, new Vector3(k % 2 == 0 ? -8.55f : -7.55f, 0, k < 2 ? 2.95f : 3.75f), new Vector3(k % 2 == 0 ? -8.45f : -7.45f, 0.75f, k < 2 ? 3.05f : 3.85f), wood);
                        Kit.Ico(mb, Kit.TRS(new Vector3(-8.0f, 0.9f, 3.4f), Quaternion.identity, new Vector3(0.2f, 0.03f, 0.15f)), 0, Pal.H("7E9B4A"), 0.2f, 0.1f, 5);
                        break;
                    case 5: // suit of armour in the common room corner
                    {
                        var m = Matrix4x4.Translate(new Vector3(1.0f, 0, 1.0f));
                        Kit.Cone(mb, m, 6, 0.3f, 0.3f, 0.12f, wood, 0.05f, 6);
                        Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(0, 0.12f, 0)), 7, 0.15f, 0.25f, 0.8f, iron, 0.06f, 7);
                        Kit.Cone(mb, m * Matrix4x4.Translate(new Vector3(0, 0.92f, 0)), 7, 0.27f, 0.22f, 0.5f, Pal.H("B8BEC6"), 0.06f, 8);
                        Kit.Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 1.6f, 0), Quaternion.identity, new Vector3(0.22f, 0.26f, 0.22f)), 1, Pal.H("B8BEC6"), 0f, 0.05f, 9);
                        Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0.32f, 1.0f, -0.05f)), new Vector3(0.05f, 1.6f, 0.05f), iron);
                        break;
                    }
                    case 6: // herb garden planters
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 p = new Vector3(6.6f + k * 1.2f, 0, -1.6f);
                            Bx(mb, p + new Vector3(-0.5f, 0, -0.35f), p + new Vector3(0.5f, 0.35f, 0.35f), wood);
                            Bx(mb, p + new Vector3(-0.45f, 0.3f, -0.3f), p + new Vector3(0.45f, 0.38f, 0.3f), Pal.H("4A3524"));
                            for (int j = 0; j < 5; j++) Kit.Bush(mb, Kit.TRS(p + new Vector3(-0.35f + j * 0.18f, 0.35f, 0), 0, 0.22f), k * 10 + j);
                        }
                        break;
                    case 7: // stained-glass window on the gable
                    {
                        Vector3 c = new Vector3(-W / 2 - Wall - 0.06f, H * 4 + 1.4f, (D + Wall) / 2);
                        Kit.Cone(mb, Kit.TRS(c, Quaternion.Euler(0, 0, 90), Vector3.one), 12, 0.8f, 0.8f, 0.06f, Pal.H("5A3A22"), 0.02f, 10);
                        Color[] cs = { Pal.H("C8483A"), Pal.H("5B5FD6"), Pal.H("D9B35A"), Pal.H("4E9A3E") };
                        for (int k = 0; k < 8; k++)
                        {
                            float a0 = k * Mathf.PI / 4, a1 = (k + 1) * Mathf.PI / 4;
                            mb.Tri(Matrix4x4.identity, c + new Vector3(-0.04f, 0, 0), c + new Vector3(-0.04f, Mathf.Sin(a0) * 0.7f, Mathf.Cos(a0) * 0.7f), c + new Vector3(-0.04f, Mathf.Sin(a1) * 0.7f, Mathf.Cos(a1) * 0.7f), cs[k % 4], Vector3.left);
                        }
                        glows.Add(c + new Vector3(-0.2f, 0, 0));
                        break;
                    }
                    case 8: // wall of weapons in the cellar
                        for (int k = 0; k < 5; k++)
                        {
                            float x = 1.0f + k * 0.55f;
                            Kit.Box(mb, Kit.TRS(new Vector3(x, -1.6f, D - 0.1f), Quaternion.Euler(0, 0, k % 2 == 0 ? 25 : -25), Vector3.one), new Vector3(0.07f, 1.2f, 0.04f), Pal.H("D8DDE3"));
                        }
                        Kit.Cone(mb, Kit.TRS(new Vector3(2.1f, -1.6f, D - 0.14f), Quaternion.Euler(90, 0, 0), Vector3.one), 8, 0.35f, 0.3f, 0.06f, Pal.H("8E3B2E"), 0.05f, 11);
                        break;
                    case 9: // great chandelier
                    {
                        Vector3 ch = new Vector3(-2.0f, H - 0.7f, 2.0f);
                        Kit.Cone(mb, Matrix4x4.Translate(ch), 10, 0.9f, 0.85f, 0.08f, gold, 0.05f, 12);
                        Bx(mb, ch + new Vector3(-0.02f, 0, -0.02f), ch + new Vector3(0.02f, 0.5f, 0.02f), Pal.H("2B2B2B"));
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k * Mathf.PI / 3;
                            Vector3 cp = ch + new Vector3(Mathf.Cos(a) * 0.8f, 0.08f, Mathf.Sin(a) * 0.8f);
                            Kit.Cone(mb, Matrix4x4.Translate(cp), 5, 0.04f, 0.035f, 0.15f, Pal.H("F3E9D2"), 0.02f, k);
                            glows.Add(cp + Vector3.up * 0.25f);
                        }
                        break;
                    }
                    case 10: // hero statue by the crossroads
                    {
                        var m = Matrix4x4.Translate(new Vector3(-12.8f, 0, 6.2f));
                        Kit.Box(mb, m * Matrix4x4.Translate(new Vector3(0, 0.4f, 0)), new Vector3(1.2f, 0.8f, 1.2f), Pal.H("9A968E"));
                        var st = Figures.Hero(new Hero { cls = HeroClass.Warrior, look = 9 }, false);
                        var vs = st.vertices; var tr = st.triangles;
                        for (int k = 0; k < tr.Length; k += 3)
                            mb.Tri(m * Matrix4x4.TRS(new Vector3(0, 0.8f, 0), Quaternion.identity, Vector3.one * 1.8f), vs[tr[k]], vs[tr[k + 1]], vs[tr[k + 2]], Pal.H("B9B5AC"), Vector3.Cross(vs[tr[k + 1]] - vs[tr[k]], vs[tr[k + 2]] - vs[tr[k]]));
                        break;
                    }
                    case 11: // dragon skull on the roof ridge
                    {
                        Vector3 c = new Vector3(0, H * 4 + 4.4f, (D + Wall) / 2);
                        Kit.Ico(mb, Kit.TRS(c, Quaternion.identity, new Vector3(0.9f, 0.6f, 0.7f)), 1, Pal.H("E8DCC0"), 0.15f, 0.06f, 13);
                        Kit.Cone(mb, Kit.TRS(c + new Vector3(0, -0.1f, -0.5f), Quaternion.Euler(-90, 0, 0), Vector3.one), 6, 0.4f, 0.15f, 0.9f, Pal.H("E8DCC0"), 0.06f, 14);
                        for (int k = 0; k < 2; k++) Kit.Cone(mb, Kit.TRS(c + new Vector3(k == 0 ? -0.5f : 0.5f, 0.4f, 0.2f), Quaternion.Euler(30, 0, k == 0 ? 30 : -30), Vector3.one), 5, 0.12f, 0f, 0.9f, Pal.H("D8CBB0"), 0.06f, 15 + k);
                        glows.Add(c + new Vector3(-0.25f, 0.05f, -0.45f)); glows.Add(c + new Vector3(0.25f, 0.05f, -0.45f));
                        break;
                    }
                }
            if (mb.Count > 0) Obj(decorT, "decor", mb.Build("decor"));
            foreach (var g in glows) Glow(decorT, g, 0.6f, new Color(1f, 0.8f, 0.4f, 0.5f));
        }

        void BuildSeason(Season se)
        {
            Clear(seasonT);
            seasonLights.Clear();
            if (se == null) return;
            var mb = new MB();
            Color[] lights = se.name == "Winter Feast" ? new[] { Pal.H("FF5A4A"), Pal.H("8CE07A"), Pal.H("FFD36B"), Pal.H("6FB7FF") }
                : se.name == "All Hallows" ? new[] { Pal.H("FF8A2A"), Pal.H("B48CFF") }
                : new[] { se.col, Color.white };
            // a string of lights along the front eave and the left wall
            float top = H * 4;
            for (int i = 0; i <= 14; i++)
            {
                float x = Mathf.Lerp(-W / 2 - 0.6f, W / 2 + 0.6f, i / 14f);
                Vector3 p = new Vector3(x, top - 0.2f - Mathf.Sin(i / 14f * Mathf.PI * 7) * 0.05f, -0.75f);
                var g = Glow(seasonT, p, 0.35f, lights[i % lights.Length], false);
                seasonLights.Add(new KeyValuePair<Transform, float>(g, i * 0.7f));
            }
            for (int i = 0; i <= 8; i++)
            {
                Vector3 p = new Vector3(-W / 2 - Wall - 0.15f, H * 1 - 0.15f, Mathf.Lerp(0.2f, D - 0.2f, i / 8f));
                var g = Glow(seasonT, p, 0.3f, lights[(i + 1) % lights.Length], false);
                seasonLights.Add(new KeyValuePair<Transform, float>(g, i * 1.1f));
            }
            switch (se.name)
            {
                case "Winter Feast":
                    // wreath on the door + snowman + snow on the roof
                    Kit.Cone(mb, Kit.TRS(new Vector3(-W / 2 - Wall - 0.12f, 2.05f, Door.z), Quaternion.Euler(0, 0, 90), Vector3.one), 10, 0.32f, 0.32f, 0.08f, Pal.H("2F7D3A"), 0.1f, 1);
                    Kit.Ico(mb, Kit.TRS(new Vector3(-W / 2 - Wall - 0.2f, 1.8f, Door.z), Quaternion.identity, Vector3.one * 0.08f), 0, Pal.H("C8483A"), 0f, 0f, 2);
                    {
                        Vector3 sm = new Vector3(-7.4f, 0, -2.4f);
                        Kit.Ico(mb, Kit.TRS(sm + Vector3.up * 0.45f, Quaternion.identity, Vector3.one * 0.5f), 1, Color.white, 0.04f, 0.03f, 3);
                        Kit.Ico(mb, Kit.TRS(sm + Vector3.up * 1.05f, Quaternion.identity, Vector3.one * 0.35f), 1, Color.white, 0.04f, 0.03f, 4);
                        Kit.Ico(mb, Kit.TRS(sm + Vector3.up * 1.5f, Quaternion.identity, Vector3.one * 0.25f), 1, Color.white, 0.04f, 0.03f, 5);
                        Kit.Cone(mb, Kit.TRS(sm + new Vector3(0, 1.5f, -0.22f), Quaternion.Euler(-90, 0, 0), Vector3.one), 5, 0.05f, 0f, 0.25f, Pal.H("FF8A2A"), 0.02f, 6);
                        Kit.Cone(mb, Matrix4x4.Translate(sm + Vector3.up * 1.68f), 7, 0.2f, 0.18f, 0.25f, Pal.H("2B2B33"), 0.03f, 7);
                    }
                    if (!Sim.Reg(S).snow)
                        Bx(mb, new Vector3(-W / 2 - Wall - 0.8f, top + 4.0f, D * 0.42f), new Vector3(W / 2 + Wall + 0.8f, top + 4.5f, D * 0.62f), Color.white);
                    // a decorated tree by the door: the Yule Tree from the festival stall is bigger and has a star
                    bool yule = (S.festOwned & 1) != 0;
                    float ts = yule ? 1.15f : 0.7f;
                    Kit.PineTree(mb, Kit.TRS(new Vector3(-6.4f, 0, 3.6f), 0, ts), 42);
                    int nb = yule ? 14 : 6;
                    for (int k = 0; k < nb; k++) { float f = k / (float)nb; var bp = new Vector3(-6.4f + Mathf.Cos(k * 2.1f) * (0.75f - f * 0.5f) * ts / 0.7f * 0.7f, (0.9f + f * 1.5f) * ts / 0.7f, 3.6f + Mathf.Sin(k * 2.1f) * (0.75f - f * 0.5f) * ts / 0.7f * 0.7f); var g = Glow(seasonT, bp, 0.25f, lights[k % 4], false); seasonLights.Add(new KeyValuePair<Transform, float>(g, k)); }
                    if (yule)
                    {
                        var sp = new Vector3(-6.4f, 3.55f * ts / 1.15f + 0.3f, 3.6f);
                        Kit.Ico(mb, Kit.TRS(sp, Quaternion.identity, Vector3.one * 0.18f), 0, Pal.H("FFD36B"), 0f, 0.02f, 50);
                        Glow(seasonT, sp, 0.9f, Pal.H("FFE7A0"), true);
                        for (int k = 0; k < 3; k++) Kit.Box(mb, Matrix4x4.Translate(new Vector3(-6.0f - k * 0.45f, 0.14f, 3.0f + (k % 2) * 0.3f)), new Vector3(0.28f, 0.28f, 0.28f), new[] { Pal.H("C8483A"), Pal.H("3E7A4A"), Pal.H("2B3A67") }[k]);
                    }
                    if ((S.festOwned & 2) != 0)
                    {
                        // the ice knight: a sculpted figure on a plinth
                        Color ice = new Color(0.78f, 0.92f, 1f), iceD = new Color(0.62f, 0.8f, 0.95f);
                        var kp = new Vector3(-6.7f, 0, -0.9f);
                        Kit.Box(mb, Matrix4x4.Translate(kp + Vector3.up * 0.15f), new Vector3(0.8f, 0.3f, 0.8f), iceD);
                        Kit.Box(mb, Matrix4x4.Translate(kp + Vector3.up * 0.75f), new Vector3(0.42f, 0.9f, 0.3f), ice);
                        Kit.Ico(mb, Kit.TRS(kp + Vector3.up * 1.4f, Quaternion.identity, Vector3.one * 0.2f), 1, ice, 0.03f, 0.03f, 51);
                        Kit.Cone(mb, Matrix4x4.Translate(kp + Vector3.up * 1.5f), 6, 0.2f, 0.05f, 0.3f, iceD, 0.03f, 52);
                        Kit.Box(mb, Kit.TRS(kp + new Vector3(0.32f, 1.0f, -0.12f), Quaternion.Euler(0, 0, -12), Vector3.one), new Vector3(0.06f, 1.2f, 0.04f), ice);
                        Kit.Box(mb, Matrix4x4.Translate(kp + new Vector3(-0.3f, 0.8f, -0.12f)), new Vector3(0.08f, 0.5f, 0.36f), iceD);
                        Glow(seasonT, kp + Vector3.up * 0.9f, 1.2f, new Color(0.6f, 0.85f, 1f, 0.5f), true);
                    }
                    break;
                case "All Hallows":
                case "Harvest Moon":
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 p = new Vector3(-6.3f - (k % 2) * 0.6f, 0, -0.2f - k * 0.7f);
                        Kit.Ico(mb, Kit.TRS(p + Vector3.up * 0.25f, Quaternion.identity, new Vector3(0.38f, 0.28f, 0.38f)), 1, Pal.H("E87A2A"), 0.05f, 0.08f, k);
                        Kit.Cone(mb, Matrix4x4.Translate(p + Vector3.up * 0.5f), 5, 0.04f, 0.03f, 0.12f, Pal.H("4C8C2B"), 0.05f, k);
                        if (se.name == "All Hallows") { var g = Glow(seasonT, p + new Vector3(0, 0.28f, -0.4f), 0.4f, Pal.H("FFB347"), true); }
                    }
                    if (se.name == "Harvest Moon")
                        for (int k = 0; k < 2; k++) Kit.Cone(mb, Kit.TRS(new Vector3(7.0f + k * 1.3f, 0.45f, -3.6f), Quaternion.Euler(0, 0, 90), Vector3.one), 8, 0.45f, 0.45f, 1.0f, Pal.H("D9B95A"), 0.12f, k);
                    break;
                default: // spring / midsummer: bunting flags along the eave
                    for (int i = 0; i < 16; i++)
                    {
                        float x = Mathf.Lerp(-W / 2 - 0.5f, W / 2 + 0.5f, i / 15f);
                        Vector3 a = new Vector3(x - 0.2f, top - 0.35f, -0.78f), b = new Vector3(x + 0.2f, top - 0.35f, -0.78f), c = new Vector3(x, top - 0.75f, -0.78f);
                        Color fc = new[] { Pal.H("F48FB1"), Pal.H("FFD36B"), Pal.H("8CE07A"), Pal.H("6FB7FF") }[i % 4];
                        mb.Tri(Matrix4x4.identity, a, b, c, fc, Vector3.back);
                    }
                    for (int k = 0; k < 12; k++) Kit.Flower(mb, new Vector3(-6.2f - (k % 3) * 0.3f, 0.03f, 0.6f + k * 0.25f), 100 + k);
                    break;
            }
            if (mb.Count > 0) Obj(seasonT, "season", mb.Build("season"));
        }

        void BuildMerchant(bool here)
        {
            Clear(merchantT);
            if (!here) return;
            var mb = new MB();
            Vector3 c = CartPos;
            Bx(mb, c + new Vector3(-1.1f, 0.5f, -0.7f), c + new Vector3(1.1f, 1.1f, 0.7f), Pal.H("8A5A33"));
            for (int k = 0; k < 4; k++)
            {
                float wx = k % 2 == 0 ? -0.75f : 0.75f, wz = k < 2 ? -0.78f : 0.78f;
                Kit.Cone(mb, Matrix4x4.TRS(c + new Vector3(wx, 0.42f, wz), Quaternion.Euler(90, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(0, -0.05f, 0)), 10, 0.42f, 0.42f, 0.1f, Pal.H("5A3A22"), 0.05f, k);
            }
            // striped canopy
            for (int k = 0; k < 6; k++)
                Bx(mb, c + new Vector3(-1.2f + k * 0.4f, 2.1f, -0.85f), c + new Vector3(-0.8f + k * 0.4f, 2.25f, 0.85f), k % 2 == 0 ? Pal.H("C8483A") : Pal.H("F1E6C8"));
            for (int k = 0; k < 4; k++) Bx(mb, c + new Vector3(k % 2 == 0 ? -1.15f : 1.05f, 1.1f, k < 2 ? -0.8f : 0.7f), c + new Vector3(k % 2 == 0 ? -1.05f : 1.15f, 2.1f, k < 2 ? -0.7f : 0.8f), Pal.H("6B4423"));
            // wares: pots, rolls of cloth, a shiny shield
            Kit.Cone(mb, Matrix4x4.Translate(c + new Vector3(-0.6f, 1.1f, -0.2f)), 7, 0.2f, 0.12f, 0.4f, Pal.H("B86B3A"), 0.05f, 1);
            Kit.Cone(mb, Kit.TRS(c + new Vector3(0.1f, 1.25f, -0.2f), Quaternion.Euler(0, 0, 90), Vector3.one), 7, 0.15f, 0.15f, 0.8f, Pal.H("5B5FD6"), 0.05f, 2);
            Kit.Cone(mb, Kit.TRS(c + new Vector3(0.7f, 1.45f, -0.55f), Quaternion.Euler(80, 0, 0), Vector3.one), 8, 0.3f, 0.26f, 0.06f, Pal.H("D9B35A"), 0.05f, 3);
            Obj(merchantT, "mesh", mb.Build("cart"));
            var f = Obj(merchantT, "merchant", Figures.Merchant());
            f.transform.position = c + new Vector3(1.5f, 0, -0.9f);
            f.transform.rotation = Quaternion.Euler(0, -20, 0);
            Glow(merchantT, c + new Vector3(0.7f, 1.5f, -0.65f), 0.7f, new Color(1f, 0.9f, 0.5f, 0.5f));
            HitBox(merchantT, "merchant", c + new Vector3(0.2f, 1.2f, 0), new Vector3(3.2f, 2.6f, 2.2f));
        }

        void BuildDoor()
        {
            Clear(doorT);
            foreach (var f in doorFigs) if (f.go != null) Destroy(f.go);
            doorFigs.Clear();
            var c = S.candidates;
            for (int i = 0; i < c.Count && i < 3; i++)
            {
                var f = NewFig(Figures.Hero(c[i], false), new Vector3(-6.8f - i * 0.55f, 0.02f, 0.4f - i * 0.9f));
                f.yaw = 25;
                doorFigs.Add(f);
            }
            HitBox(doorT, "door", new Vector3(-6.9f, 1.2f, 0.2f), new Vector3(2.4f, 2.4f, 3.6f));
        }

        // ------------------------------------------------------------------ people
        Fig NewFig(Mesh m, Vector3 pos)
        {
            var go = Obj(people, "fig", m);
            go.transform.position = pos;
            return new Fig { go = go, home = pos, phase = Random.value * 10 };
        }

        void SyncHeroes()
        {
            var seen = new HashSet<int>();
            foreach (var h in S.heroes)
            {
                if (h.status == 1 || h.status == 3 || h.room < 0) continue;
                seen.Add(h.id);
                int key = h.room * 1000 + h.level * 3 + h.status + (int)h.cls * 7 + (h.pet + 1) * 100000 + (S.rooms[h.room] + 1) * 10000000 + h.petStage * 300000000;
                if (heroFigs.TryGetValue(h.id, out var f) && f.key == key) continue;
                if (f != null) Destroy(f.go);
                var o = RoomOrigin(h.room);
                var pos = o + new Vector3(W / 2 - (S.rooms[h.room] >= 2 ? 2.1f : 2.6f), 0.02f, 2.0f);
                f = NewFig(Figures.Hero(h, h.status == 2, h.pet), pos);
                f.key = key;
                f.state = S.rooms[h.room];
                f.target = BedPoint(o, S.rooms[h.room]);
                heroFigs[h.id] = f;
            }
            var gone = new List<int>();
            foreach (var kv in heroFigs) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { Destroy(heroFigs[id].go); heroFigs.Remove(id); }
        }

        /// <summary>Party walks out of the door, to the crossroads and off down the road.</summary>
        public void SendParty(List<Hero> party)
        {
            for (int i = 0; i < party.Count; i++)
            {
                var go = Obj(people, "walker", Figures.Hero(party[i], false));
                var off = new Vector3(0, 0, -i * 0.7f);
                var path = new[] { Door + off * 0.3f, Cross + new Vector3(0.4f, 0, 0) + off * 0.3f, RoadEnd + off };
                go.transform.position = path[0] + new Vector3(i * 0.6f, 0, 0);
                walkers.Add(new Walker { go = go, path = path, t = -i * 0.6f });
            }
        }

        /// <summary>A returning party walks in from the road to the door.</summary>
        public void ReturnParty(ActiveQuest a)
        {
            int i = 0;
            foreach (int id in a.heroes)
            {
                var h = S.HeroById(id);
                if (h == null) continue;
                var go = Obj(people, "walker", Figures.Hero(h, false));
                var off = new Vector3(0, 0, i * 0.7f);
                var path = new[] { RoadEnd + off, Cross + new Vector3(0.4f, 0, 0) + off * 0.3f, Door };
                go.transform.position = path[0];
                walkers.Add(new Walker { go = go, path = path, t = -i * 0.6f, inbound = true, quest = i == 0 ? a : null });
                i++;
            }
            if (i == 0) a.walkedIn = true;
        }

        void UpdateWalkers(float dt)
        {
            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var w = walkers[i];
                w.t += dt * 1.4f;
                if (w.t < 0) { w.go.SetActive(false); continue; }
                w.go.SetActive(true);
                // move along path segments at constant speed
                float dist = w.t * 1.6f;
                int s = 0;
                Vector3 pos = w.path[0];
                bool done = true;
                for (s = 0; s < w.path.Length - 1; s++)
                {
                    float len = Vector3.Distance(w.path[s], w.path[s + 1]);
                    if (dist <= len) { pos = Vector3.Lerp(w.path[s], w.path[s + 1], dist / len); done = false; break; }
                    dist -= len;
                }
                if (done)
                {
                    if (w.inbound && w.quest != null) { w.quest.walkedIn = true; Sfx.I.Play("door", 0.6f); }
                    Destroy(w.go);
                    walkers.RemoveAt(i);
                    continue;
                }
                Vector3 dir = w.path[Mathf.Min(s + 1, w.path.Length - 1)] - w.path[s];
                dir.y = 0;
                w.go.transform.position = pos + Vector3.up * Mathf.Abs(Mathf.Sin(w.t * 9f)) * 0.08f;
                if (dir.sqrMagnitude > 0.001f) w.go.transform.rotation = Quaternion.LookRotation(-dir.normalized);
            }
        }

        public bool Walking(ActiveQuest a)
        {
            foreach (var w in walkers) if (w.quest == a) return true;
            return false;
        }

        // ------------------------------------------------------------------ per frame
        void LateUpdate()
        {
            if (cam == null || GameManager.Instance == null || GameManager.Instance.S == null) return;
            var s = S;
            float dt = Time.deltaTime;

            int rk = s.region + (Festival.Active ? 100 : 0) + Wonders.StartedMask(s) * 1000;
            if (regionKey != rk)
            {
                regionKey = rk;
                BuildWorld(Festival.Active ? Regions.Get(s.region).Frosted() : Regions.Get(s.region));
                commonKey = kitchenKey = cellarKey = boardKey = -1;
                for (int i = 0; i < roomKey.Length; i++) roomKey[i] = int.MinValue;
            }
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                int k = s.rooms[i] * 10 + s.region;
                if (roomKey[i] != k) { roomKey[i] = k; BuildRoom(i); }
            }
            int ck = Mathf.Clamp(1 + s.bar / 8, 1, 4) * 100 + Mathf.Clamp(1 + s.bar / 4, 1, 8) + s.legendWins * 1000 + s.region * 100000 + s.bard * 10000000 + (DayTime.Busy ? 200000000 : 0);
            if (ck != commonKey) { commonKey = ck; BuildCommon(); }
            int kk = s.kitchen * 2 + (s.cook ? 1 : 0);
            if (kk != kitchenKey) { kitchenKey = kk; BuildKitchen(); }
            int lk = Mathf.Clamp(3 + s.cellar, 3, 16) * 2 + (s.brewer ? 1 : 0);
            if (lk != cellarKey) { cellarKey = lk; BuildCellar(); }
            int pins = 0;
            for (int i = 0; i < 10; i++) if (Sim.Unlocked(s, i) && s.wins[i] == 0) pins++;
            pins = Mathf.Clamp(pins + s.active.Count, 1, 6);
            if (pins != boardKey) { boardKey = pins; BuildBoard(pins); }
            if (s.smith != smithKey) { smithKey = s.smith; BuildSmith(); }
            int deck = 0;
            foreach (int d in s.decor) deck |= 1 << d;
            deck += s.region << 20;
            if (deck != decorKey) { decorKey = deck; BuildDecor(); }
            var season = Seasons.Current();
            int sk = season == null ? -1 : System.Array.IndexOf(Seasons.All, season) + s.region * 10;
            if (sk != seasonKey) { seasonKey = sk; BuildSeason(season); }
            foreach (var l in seasonLights) if (l.Key != null) l.Key.GetComponent<Billboard>().pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 2.5f + l.Value);
            int mk = Sim.MerchantHere(s) ? 1 : 0;
            if (mk != merchantKey) { merchantKey = mk; BuildMerchant(mk == 1); }
            int dk = 0;
            foreach (var c in s.candidates) dk = dk * 31 + c.id;
            if (dk != doorKey) { doorKey = dk; BuildDoor(); }
            if (smithFig != null) { Bob(smithFig, Time.time, 3f); smithGlow.GetComponent<Billboard>().pulse = 0.8f + Mathf.PerlinNoise(Time.time * 3, 1) * 0.5f; }
            foreach (var f in doorFigs) Bob(f, Time.time, 0.7f);
            if (bardFig != null) Bob(bardFig, Time.time, 2.5f);

            UpdateMeals();
            UpdateDay();
            UpdateLife(dt);
            UpdateExtras(dt);
            SyncHeroes();
            UpdateWalkers(dt);

            // returning parties
            foreach (var a in s.active)
                if (Sim.Done(a) && !a.walkedIn && !Walking(a)) ReturnParty(a);

            // idle animation
            float t = Time.time;
            foreach (var f in heroFigs.Values) Pace(f, t);
            if (cookFig != null) { Bob(cookFig, t, 2f); cookFig.go.transform.position = cookFig.home + new Vector3(Mathf.Sin(t * 0.6f) * 0.5f, 0, 0); }
            if (brewerFig != null) Bob(brewerFig, t, 1.2f);
            if (keeperFig != null) { Bob(keeperFig, t, 1f); keeperFig.go.transform.position = keeperFig.home + new Vector3(Mathf.Sin(t * 0.35f) * 0.9f, 0, 0); }

            foreach (var g in flicker)
            {
                if (g == null) continue;
                var bb = g.GetComponent<Billboard>();
                if (bb != null) bb.pulse = 0.88f + Mathf.PerlinNoise(g.GetInstanceID() * 0.37f, t * 3f) * 0.25f;
            }
            foreach (var l in fireLights) if (l != null) l.intensity = 1.4f + Mathf.PerlinNoise(t * 4f, 0.3f) * 0.6f;
            foreach (var c in clouds) if (c != null) { var p = c.position; p.x += dt * 0.6f; if (p.x > 40) p.x = -40; c.position = p; }

            UpdateCamera(dt);
            Sfx.I.crowdLevel = Mathf.Clamp01(patrons.Count / 8f);
        }

        void Bob(Fig f, float t, float speed, float baseY = 0f)
        {
            float y = Mathf.Abs(Mathf.Sin((t + f.phase) * speed * 2f)) * 0.04f;
            var p = f.go.transform.position;
            f.go.transform.position = new Vector3(p.x, f.home.y + y, p.z);
            f.go.transform.rotation = Quaternion.Euler(0, f.yaw + Mathf.Sin((t + f.phase) * 0.5f) * 18f, 0);
        }

        // ------------------------------------------------------------------ day and night (phone clock)
        struct Key { public float h; public Color top, low, sun, amb, eq, gr; public float si; }
        static Key K(float h, string top, string low, string sun, float si, string amb, string eq, string gr) =>
            new Key { h = h, top = Pal.H(top), low = Pal.H(low), sun = Pal.H(sun), si = si, amb = Pal.H(amb), eq = Pal.H(eq), gr = Pal.H(gr) };

        static readonly Key[] Keys =
        {
            K(0f,    "070B1E", "16213E", "7F92D0", 0.32f, "2A3458", "1E2438", "100C0A"),
            K(4.5f,  "0A1026", "1E2848", "7F92D0", 0.30f, "2A3458", "1E2438", "100C0A"),
            K(6f,    "2A3460", "E88A6A", "FF9A6A", 0.55f, "5A5A80", "6A5050", "2A1E18"),
            K(8.5f,  "4F8FD4", "CFE5F2", "FFE8C8", 0.88f, "7E90AC", "847A6C", "34291F"),
            K(13f,   "3B82D6", "BFE0F8", "FFF6E6", 0.92f, "8494B0", "86806E", "382C24"),
            K(17f,   "4A6FB0", "F0C890", "FFD8A0", 0.85f, "7E82A0", "8A725E", "3A2E28"),
            K(19f,   "2B3A67", "E8946B", "FFB070", 0.85f, "8C8AA8", "8A6E5C", "3A2E28"),
            K(20.5f, "171C40", "6A3E62", "FF8A60", 0.45f, "4A4A70", "4A3A40", "1E1612"),
            K(22f,   "070B1E", "16213E", "7F92D0", 0.32f, "2A3458", "1E2438", "100C0A"),
            K(24f,   "070B1E", "16213E", "7F92D0", 0.32f, "2A3458", "1E2438", "100C0A"),
        };

        void BuildStars()
        {
            var go = new GameObject("Stars");
            var mf = go.AddComponent<MeshFilter>();
            mStars = new Material(mGlow);
            go.AddComponent<MeshRenderer>().sharedMaterial = mStars;
            var rot = Quaternion.Euler(24f, 28f, 0f);
            Vector3 fw = rot * Vector3.forward, rt = rot * Vector3.right, up = rot * Vector3.up;
            Vector3 c = new Vector3(-1.5f, 6f, 2.5f) + fw * 105f;
            var verts = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
            var r = new System.Random(12);
            void Quad(Vector3 p, float sz, Color col, bool soft)
            {
                int i = verts.Count;
                verts.Add(p); cols.Add(col);
                int seg = soft ? 10 : 4;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * Mathf.PI * 2 / seg;
                    verts.Add(p + (rt * Mathf.Cos(a) + up * Mathf.Sin(a)) * sz);
                    cols.Add(soft ? new Color(col.r, col.g, col.b, 0) : col);
                }
                for (int k = 0; k < seg; k++) { tris.Add(i); tris.Add(i + 1 + k); tris.Add(i + 1 + (k + 1) % seg); }
            }
            for (int n = 0; n < 160; n++)
            {
                float x = (float)(r.NextDouble() * 2 - 1) * 45f, y = (float)(r.NextDouble() * 2 - 1) * 34f + 6f;
                float b = 0.35f + (float)r.NextDouble() * 0.65f;
                Quad(c + rt * x + up * y, 0.08f + (float)r.NextDouble() * 0.12f, new Color(1f, 0.97f, 0.9f, b), false);
            }
            // the moon with a halo
            Vector3 moon = c + rt * 14f + up * 24f;
            Quad(moon, 4.5f, new Color(0.7f, 0.78f, 1f, 0.35f), true);
            Quad(moon, 1.6f, new Color(1f, 0.98f, 0.9f, 1f), false);
            starMesh = new Mesh { name = "stars" };
            starMesh.SetVertices(verts); starMesh.SetColors(cols); starMesh.SetTriangles(tris, 0);
            starMesh.bounds = new Bounds(c, Vector3.one * 200);
            mf.sharedMesh = starMesh;
        }

        void UpdateDay()
        {
            if (curReg == null || skyMesh == null) return;
            float h = DayTime.VisualHour;
            int k = 0;
            while (k < Keys.Length - 2 && h >= Keys[k + 1].h) k++;
            var a = Keys[k]; var b = Keys[k + 1];
            float t = Mathf.Clamp01((h - a.h) / Mathf.Max(0.01f, b.h - a.h));
            t = t * t * (3 - 2 * t);
            Color top = Color.Lerp(a.top, b.top, t), low = Color.Lerp(a.low, b.low, t);
            // a touch of the region's own colours
            top = Color.Lerp(top, curReg.sky, 0.2f); low = Color.Lerp(low, curReg.skyLow, 0.15f);
            float night = DayTime.Night01(h);

            var wx = Weather.Now(S);
            float gloom = wx == Wx.Cloudy ? 0.25f : wx == Wx.Rain ? 0.45f : wx == Wx.Fog ? 0.35f : wx == Wx.Storm ? 0.65f : wx == Wx.Snow ? 0.35f : 0f;
            int key = Mathf.RoundToInt(h * 60f) + (int)wx * 100000;
            if (key != dayKey)
            {
                dayKey = key;
                Color grey = new Color(0.42f, 0.45f, 0.5f) * Mathf.Lerp(1f, 0.35f, night);
                top = Color.Lerp(top, grey, gloom); low = Color.Lerp(low, grey * 1.15f, gloom);
                skyMesh.colors = new[] { low, low, top, top };
                RenderSettings.fogStartDistance = wx == Wx.Fog ? 30 : wx == Wx.Rain || wx == Wx.Storm || wx == Wx.Snow ? 55 : 72;
                RenderSettings.fogEndDistance = wx == Wx.Fog ? 95 : wx == Wx.Rain || wx == Wx.Storm || wx == Wx.Snow ? 120 : 140;
                sun.color = Color.Lerp(a.sun, b.sun, t);
                float bi = curReg.biome == 3 ? 0.8f : 1f;
                sun.intensity = baseSun = Mathf.Lerp(a.si, b.si, t) * bi * (1f - gloom * 0.75f);
                // sun arcs from the left in the morning to the right in the evening; the moon hangs high at night
                float dayT = Mathf.Clamp01((h - 5f) / 16f);
                float elev = Mathf.Lerp(18f, 58f, Mathf.Sin(dayT * Mathf.PI));
                float yaw = Mathf.Lerp(18f, 78f, dayT);
                var daySun = Quaternion.Euler(elev, yaw, 0);
                var moon = Quaternion.Euler(42f, 30f, 0);
                sun.transform.rotation = Quaternion.Slerp(daySun, moon, night);
                sun.shadowStrength = Mathf.Lerp(0.6f, 0.35f, night);
                RenderSettings.ambientSkyColor = Color.Lerp(a.amb, b.amb, t);
                RenderSettings.ambientEquatorColor = Color.Lerp(a.eq, b.eq, t);
                RenderSettings.ambientGroundColor = Color.Lerp(a.gr, b.gr, t);
                RenderSettings.ambientSkyColor *= 1f - gloom * 0.3f;
                RenderSettings.ambientEquatorColor *= 1f - gloom * 0.25f;
                RenderSettings.fogColor = Color.Lerp(top, low, 0.55f);
                // lanterns, candles and windows glow more at night
                mGlow.color = new Color(1, 1, 1, Mathf.Lerp(0.6f, 1.15f, night));
                mStars.color = new Color(1, 1, 1, night * (1f - gloom));
                foreach (var l in fireLights) if (l != null) l.range = Mathf.Lerp(7f, 9f, night);
                RoomLightsAtNight(night);
            }
        }

        // ------------------------------------------------------------------ camera + input
        void UpdateCamera(float dt)
        {
            HandleInput();
            focus.x = Mathf.Clamp(focus.x, -9f, 6f);
            focus.y = Mathf.Clamp(focus.y, -1.5f, 13f);
            zoom = Mathf.Clamp(zoom, 6f, 17f);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize <= 0 ? zoom : cam.orthographicSize, zoom, 1f - Mathf.Exp(-dt * 12f));
            var rot = Quaternion.Euler(24f, 28f, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = focus - rot * Vector3.forward * 60f;
            // sky quad fills the view, far behind
            float h = cam.orthographicSize * 1.2f, w = h * cam.aspect;
            skyQuad.position = cam.transform.position + cam.transform.forward * 190f;
            skyQuad.rotation = cam.transform.rotation;
            skyQuad.localScale = new Vector3(w, h, 1);
        }

        void HandleInput()
        {
            if (!inputEnabled) { pointerDown = false; dragging = false; return; }
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float d = Vector2.Distance(a.position, b.position);
                if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began || lastPinch <= 0) lastPinch = d;
                zoom *= lastPinch / Mathf.Max(1f, d);
                lastPinch = d;
                dragging = true; pointerDown = false;
                return;
            }
            lastPinch = 0;
            zoom -= Input.mouseScrollDelta.y * 0.8f;

            bool down, held, up;
            Vector2 pos;
            if (Input.touchCount == 1)
            {
                var tch = Input.GetTouch(0);
                pos = tch.position;
                down = tch.phase == TouchPhase.Began;
                up = tch.phase == TouchPhase.Ended || tch.phase == TouchPhase.Canceled;
                held = !up;
            }
            else
            {
                pos = Input.mousePosition;
                down = Input.GetMouseButtonDown(0);
                held = Input.GetMouseButton(0);
                up = Input.GetMouseButtonUp(0);
                if (Input.touchSupported && Input.touchCount == 0 && !up) { held = false; }
            }

            if (down)
            {
                if (blocks != null && blocks(pos)) return;
                pointerDown = true; dragging = false; downPos = pos; lastPointer = pos;
            }
            if (pointerDown && held)
            {
                if (!dragging && (pos - downPos).magnitude > Screen.dpi * 0.08f + 8) dragging = true;
                if (dragging)
                {
                    Vector2 d = pos - lastPointer;
                    float unitsPerPx = cam.orthographicSize * 2f / Screen.height;
                    focus -= (cam.transform.right * d.x + cam.transform.up * d.y) * unitsPerPx;
                }
                lastPointer = pos;
            }
            if (pointerDown && up)
            {
                pointerDown = false;
                if (!dragging) Tap(pos);
                dragging = false;
            }
        }

        void Tap(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            if (Physics.Raycast(ray, out var hit, 500f))
            {
                string n = hit.collider.gameObject.name;
                if (n.StartsWith("hit:")) { onTap?.Invoke(n.Substring(4)); return; }
            }
        }

        public Vector3 ToScreen(Vector3 world) => cam != null ? cam.WorldToScreenPoint(world) : Vector3.zero;

        public void FocusOn(Vector3 p) { focus = new Vector3(p.x, p.y, 2.5f); }
    }

    /// <summary>Keeps glow sprites facing the camera, with a gentle flicker.</summary>
    public class Billboard : MonoBehaviour
    {
        public float pulse = 1f;
        Vector3 baseScale;
        void Start() { baseScale = transform.localScale; }
        void LateUpdate()
        {
            var c = Camera.main;
            if (c == null) return;
            transform.rotation = c.transform.rotation;
            transform.localScale = baseScale * pulse;
        }
    }

    /// <summary>Slowly rising, fading puffs (chimney smoke, steam).</summary>
    public class Smoke : MonoBehaviour
    {
        public int i;
        Vector3 start;
        void Start() { start = transform.position - Vector3.up * i * 0.9f; }
        void Update()
        {
            float t = (Time.time * 0.22f + i * 0.25f) % 1f;
            transform.position = start + new Vector3(Mathf.Sin(t * 3f + i) * 0.3f, t * 3.6f, 0);
        }
    }
}
