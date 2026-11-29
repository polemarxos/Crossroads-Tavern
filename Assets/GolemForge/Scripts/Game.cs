using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    public enum State { Title, Tree, Settings, Help, Play, Blessing, Paused, Over }

    /// <summary>Owns the world, the run, input and the game flow. UI lives in Game.UI.cs.</summary>
    public partial class Game : MonoBehaviour
    {
        public static Game I;

        public const float Cell = 1.2f;
        public const float LaneStart = 1.4f;
        public const float LaneEnd = 19f;

        public State state = State.Title;
        Camera cam;
        Light sun;
        Transform world;
        GameObject scenery, portal;
        Forge forge;
        Battle battle;
        Fx fx;
        float shake;
        Vector2 lastScreen;
        float time;

        // ---------------- run ----------------
        enum Phase { Intro, Spawning, Clearing }
        Phase phase;
        float phaseT;
        int wave;
        int cores, maxCores;
        int kills, killShards;
        int shardsAwarded;
        bool victory;
        int golemCap;
        float runeT, overheatT;
        float runeGapMul = 1f;
        readonly List<EnemyKind> spawnQueue = new List<EnemyKind>();
        float spawnT;
        readonly HashSet<BlessingId> blessings = new HashSet<BlessingId>();
        List<BlessingId> offer = new List<BlessingId>();
        readonly List<(Elem e, int tier)> upcoming = new List<(Elem, int)>();
        readonly List<Elem> bag = new List<Elem>();
        System.Random rng = new System.Random();
        int merges, summons;
        State afterHelp = State.Title;
        bool runActive;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = false;
            DontDestroyOnLoad(gameObject);
            gameObject.AddComponent<Sfx>();

            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

            var camGo = new GameObject("Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pal.H("1C2230");
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = Pal.H("FFE2C0");
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Pal.H("5A6378");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Pal.H("1C2230");
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 60f;
            ApplyShadows();

            world = new GameObject("World").transform;
            world.SetParent(transform, false);
            fx = new Fx(world);
            BuildWorld();
            FitCamera();
        }

        public void ApplyShadows()
        {
            bool on = Save.Shadows;
            QualitySettings.shadows = on ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            if (sun != null) { sun.shadows = on ? LightShadows.Soft : LightShadows.None; sun.shadowStrength = 0.6f; }
        }

        float GridZ(int n) => LaneStart - 0.9f - n * Cell * 0.5f - 0.4f;

        void BuildWorld()
        {
            int n = Save.GridSize;
            if (scenery != null) Destroy(scenery);
            if (forge != null) forge.Destroy();
            scenery = Mat.Make("Scenery", Models.Scenery(n, LaneStart, LaneEnd, GridZ(n), Cell), world);
            if (portal == null)
            {
                portal = Mat.Make("Portal", Models.PortalCore(), world, false);
                portal.transform.position = new Vector3(0, 2.2f, LaneEnd + 0.6f);
            }
            forge = new Forge(world, n, Cell, GridZ(n));
            if (battle == null) battle = new Battle(world, fx, LaneStart, LaneEnd);
            battle.OnBreach = Breach;
            battle.OnKill = u => { kills++; killShards += u.reward; };
            battle.OnHex = Hex;
            battle.OnSlam = () => { shake = 0.5f; Haptics.Buzz(); };
        }

        // ---------------- camera ----------------

        /// <summary>Finds the closest camera position that shows the whole lane and the forge grid on any aspect ratio.</summary>
        void FitCamera()
        {
            lastScreen = new Vector2(Screen.width, Screen.height);
            int n = forge.N;
            float half = n * Cell * 0.5f;
            float gz = forge.centerZ;
            var pts = new[]
            {
                new Vector3(-half - 0.2f, 0.3f, gz - half - 0.3f), new Vector3(half + 0.2f, 0.3f, gz - half - 0.3f),
                new Vector3(-half - 0.2f, 0.3f, gz + half), new Vector3(half + 0.2f, 0.3f, gz + half),
                new Vector3(-3.2f, 0f, LaneEnd), new Vector3(3.2f, 0f, LaneEnd), new Vector3(0f, 3.2f, LaneEnd + 0.5f),
            };
            Quaternion rot = Quaternion.Euler(56f, 0f, 0f);
            Vector3 fwd = rot * Vector3.forward;
            float bestD = 200f; Vector3 bestPivot = Vector3.zero;
            for (float pz = gz - 2f; pz < LaneEnd; pz += 0.25f)
            {
                float lo = 5f, hi = 120f;
                if (!Fits(new Vector3(0, 0, pz) - fwd * hi, rot, pts)) continue;
                for (int it = 0; it < 22; it++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (Fits(new Vector3(0, 0, pz) - fwd * mid, rot, pts)) hi = mid; else lo = mid;
                }
                if (hi < bestD) { bestD = hi; bestPivot = new Vector3(0, 0, pz); }
            }
            cam.transform.rotation = rot;
            cam.transform.position = bestPivot - fwd * bestD;
            camBase = cam.transform.position;
        }

        Vector3 camBase;

        bool Fits(Vector3 camPos, Quaternion rot, Vector3[] pts)
        {
            cam.transform.SetPositionAndRotation(camPos, rot);
            foreach (var p in pts)
            {
                var v = cam.WorldToViewportPoint(p);
                if (v.z <= 0f || v.x < 0.03f || v.x > 0.97f || v.y < 0.085f || v.y > 0.86f) return false;
            }
            return true;
        }

        // ---------------- run flow ----------------

        public void StartRun()
        {
            if (!Save.SeenHelp) { Save.SeenHelp = true; afterHelp = State.Play; state = State.Help; return; }
            if (Save.GridSize != forge.N) { BuildWorld(); FitCamera(); }
            battle.Clear();
            fx.Clear();
            forge.ResetAll();
            rng = new System.Random();
            blessings.Clear();
            wave = 0;
            maxCores = 3 + Save.Up(Upgrades.Core);
            cores = maxCores;
            kills = killShards = merges = summons = 0;
            golemCap = 6 + Save.Up(Upgrades.Army);
            runeGapMul = 1f;
            battle.hpMul = battle.dmgMul = 1f;
            overheatT = 0f;
            upcoming.Clear();
            bag.Clear();
            for (int i = 0; i < 3; i++) upcoming.Add(NextRune());
            // a small starting hand
            for (int i = 0; i < 5; i++) DropRune();
            victory = false;
            runActive = true;
            Save.Runs++;
            NextWave();
            state = State.Play;
        }

        void NextWave()
        {
            wave++;
            phase = Phase.Intro;
            phaseT = wave == 1 ? 4f : 3f;
            spawnQueue.Clear();
            spawnQueue.AddRange(Waves.Build(wave, rng));
            spawnT = 0f;
            Sfx.I.Play("horn", 0.6f, wave == Waves.Total ? 0.75f : 1f);
        }

        (Elem, int) NextRune()
        {
            if (bag.Count == 0)
            {
                for (int k = 0; k < 2; k++) for (int e = 0; e < Elems.Count; e++) bag.Add((Elem)e);
                for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = bag[i]; bag[i] = bag[j]; bag[j] = t; }
            }
            Elem el = bag[bag.Count - 1];
            bag.RemoveAt(bag.Count - 1);
            float t2 = Save.Up(Upgrades.Start) * 0.1f;
            if (blessings.Contains((BlessingId)(int)el)) t2 += 0.25f; // StoneHeart..MossHeart line up with Elem
            int tier = rng.NextDouble() < t2 ? 2 : 1;
            return (el, tier);
        }

        int PreviewCount => Save.Up(Upgrades.Preview) > 0 ? 3 : 2;

        void DropRune()
        {
            var r = upcoming[0];
            if (forge.Spawn(r.Item1, r.Item2, rng))
            {
                upcoming.RemoveAt(0);
                upcoming.Add(NextRune());
            }
        }

        void Breach(Unit u)
        {
            if (!runActive) return;
            cores = Mathf.Max(0, cores - u.breach);
            shake = 0.6f;
            Sfx.I.Play("breach", 0.9f);
            Haptics.Buzz();
            fx.Say(new Vector3(0, 2.5f, LaneStart), "-" + u.breach + " core" + (u.breach > 1 ? "s" : ""), Pal.H("FF5252"), 1.3f, 1.4f);
            if (cores <= 0) EndRun(false);
        }

        void Hex(Unit u)
        {
            var opts = new List<Vector2Int>();
            for (int x = 0; x < forge.N; x++)
                for (int y = 0; y < forge.N; y++)
                    if (forge.cells[x, y].tier > 0 && forge.cells[x, y].curse <= 0f && forge.dragFrom != new Vector2Int(x, y)) opts.Add(new Vector2Int(x, y));
            if (opts.Count == 0) return;
            var p = opts[rng.Next(opts.Count)];
            forge.Curse(p, 8f);
            fx.Shoot(u.Center + Vector3.up * 0.8f, () => forge.Pos(p.x, p.y) + Vector3.up * 0.5f, Pal.H("B25DFF"), 14f, null, 0.25f);
            fx.Say(forge.Pos(p.x, p.y) + Vector3.up * 1.2f, "HEXED", Pal.H("D39BFF"), 0.9f);
            Sfx.I.Play("curse", 0.6f);
        }

        void EndRun(bool won)
        {
            if (!runActive) return;
            runActive = false;
            victory = won;
            int cleared = won ? Waves.Total : wave - 1;
            shardsAwarded = killShards / 2 + cleared * 4 + (won ? 30 : 0);
            Save.Shards += shardsAwarded;
            if (cleared > Save.BestWave) Save.BestWave = cleared;
            if (won) Save.Wins++;
            Sfx.I.Play(won ? "win" : "lose", 0.8f);
            forge.dragFrom = new Vector2Int(-1, -1);
            state = State.Over;
        }

        public void QuitRun()
        {
            EndRun(false);
        }

        void ChooseBlessing(BlessingId b)
        {
            blessings.Add(b);
            switch (b)
            {
                case BlessingId.QuickHands: runeGapMul *= 0.8f; break;
                case BlessingId.Sturdy: battle.hpMul *= 1.25f; break;
                case BlessingId.Sharp: battle.dmgMul *= 1.25f; break;
                case BlessingId.Repair: cores = Mathf.Min(maxCores, cores + 1); break;
                case BlessingId.Legion: golemCap += 2; break;
            }
            Sfx.I.Play("merge", 0.6f, 0.8f);
            NextWave();
            state = State.Play;
        }

        // ---------------- update ----------------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            if (Screen.width != (int)lastScreen.x || Screen.height != (int)lastScreen.y) FitCamera();

            if (Input.GetKeyDown(KeyCode.Escape)) Back();

            bool live = state == State.Play;
            if (live) UpdateRun(dt);
            if (live || state == State.Over || state == State.Title || state == State.Tree || state == State.Settings || state == State.Help)
            {
                // the world keeps idling on menus (golems/enemies freeze only while paused or choosing)
                float wdt = live ? dt : (state == State.Over ? dt * 0.3f : 0f);
                if (wdt > 0f) battle.Update(wdt);
                fx.Update(live ? dt : dt * 0.5f);
            }
            forge.Update(state == State.Play ? dt : 0f, time);

            if (portal != null)
            {
                portal.transform.rotation = Quaternion.Euler(0, 0, time * 25f);
                float s = 1f + 0.05f * Mathf.Sin(time * 3f);
                portal.transform.localScale = new Vector3(s, s, 1f);
                Mat.Set(portal.GetComponent<Renderer>(), Color.white, 0.55f + 0.2f * Mathf.Sin(time * 2f));
            }

            // camera shake
            shake = Mathf.Max(0f, shake - dt);
            Vector3 off = shake > 0f ? new Vector3(Mathf.PerlinNoise(time * 30f, 0f) - 0.5f, Mathf.PerlinNoise(0f, time * 30f) - 0.5f, 0f) * shake * 0.8f : Vector3.zero;
            cam.transform.position = camBase + off;
        }

        void UpdateRun(float dt)
        {
            HandleInput();

            // runes
            if (overheatT > 0f)
            {
                overheatT -= dt;
                if (overheatT <= 0f) runeT = 0.5f;
            }
            else
            {
                runeT -= dt;
                if (runeT <= 0f)
                {
                    runeT = Waves.RuneGap(wave) * runeGapMul;
                    if (forge.FreeSlots() == 0)
                    {
                        overheatT = 5f;
                        shake = 0.3f;
                        Sfx.I.Play("overheat", 0.8f);
                        fx.Say(forge.Pos(forge.N / 2, forge.N / 2) + Vector3.up * 1.5f, "OVERHEAT!", Pal.H("FF5A36"), 1.4f, 1.6f);
                        Haptics.Buzz();
                    }
                    else { DropRune(); Sfx.I.Play("spawn", 0.25f, 1f + rng.Next(5) * 0.05f); }
                }
            }

            // waves
            switch (phase)
            {
                case Phase.Intro:
                    phaseT -= dt;
                    if (phaseT <= 0f) phase = Phase.Spawning;
                    break;
                case Phase.Spawning:
                    spawnT -= dt;
                    if (spawnT <= 0f && spawnQueue.Count > 0)
                    {
                        var k = spawnQueue[0];
                        spawnQueue.RemoveAt(0);
                        battle.SpawnEnemy(k, wave);
                        if (k == EnemyKind.SlagKing) { shake = 0.7f; Sfx.I.Play("stomp", 1f, 0.5f); fx.Say(new Vector3(0, 4f, LaneEnd), "THE SLAG KING", Pal.H("FF8A3B"), 1.6f, 2.5f); }
                        spawnT = Waves.SpawnGap(wave) * (k == EnemyKind.Brute || k == EnemyKind.SlagKing ? 1.6f : 1f);
                    }
                    if (spawnQueue.Count == 0) phase = Phase.Clearing;
                    break;
                case Phase.Clearing:
                    if (battle.LivingEnemies() == 0 && battle.pendingBrood.Count == 0)
                    {
                        if (wave >= Waves.Total) { EndRun(true); return; }
                        killShards += 4;
                        if (wave % 3 == 0)
                        {
                            offer = Blessings.Offer(rng, blessings, cores, maxCores);
                            if (offer.Count > 0) { state = State.Blessing; return; }
                        }
                        NextWave();
                    }
                    break;
            }
            foreach (var p in battle.pendingBrood) battle.SpawnEnemy(EnemyKind.Swarmling, wave, p);
            battle.pendingBrood.Clear();
        }

        // ---------------- input ----------------

        bool pressing, dragging;
        Vector2Int pressCell = new Vector2Int(-1, -1);
        Vector3 pressWorld;

        bool Pointer(out Vector2 p, out bool down, out bool up)
        {
            p = Vector2.zero; down = up = false;
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                p = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                return true;
            }
            p = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            up = Input.GetMouseButtonUp(0);
            return Input.GetMouseButton(0) || up;
        }

        bool Ground(Vector2 screen, out Vector3 w)
        {
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, new Vector3(0, 0.3f, 0));
            if (plane.Raycast(ray, out float d)) { w = ray.GetPoint(d); return true; }
            w = Vector3.zero;
            return false;
        }

        void HandleInput()
        {
            if (!Pointer(out var sp, out bool down, out bool up)) { CancelDrag(); return; }
            if (!Ground(sp, out var w)) return;
            // the top bar belongs to the UI
            if (down && Screen.height - sp.y < 150f * ui) return;

            if (down)
            {
                var c = forge.CellAt(w);
                if (forge.CanUse(c))
                {
                    pressing = true; dragging = false;
                    pressCell = c; pressWorld = w;
                }
                else if (forge.In(c.x, c.y) && forge.cells[c.x, c.y].curse > 0f) Sfx.I.Play("curse", 0.2f, 1.6f);
            }
            if (!pressing) return;

            if (!forge.CanUse(pressCell)) { CancelDrag(); return; } // got hexed mid-drag
            if (!dragging && Vector3.Distance(w, pressWorld) > Cell * 0.35f)
            {
                dragging = true;
                forge.dragFrom = pressCell;
                Sfx.I.Play("pick", 0.4f);
            }
            if (dragging) forge.dragPos = w;

            if (up)
            {
                if (dragging)
                {
                    var target = forge.CellAt(w);
                    bool lucky = blessings.Contains(BlessingId.LuckyMerge) && rng.NextDouble() < 0.15;
                    var res = forge.Drop(pressCell, target, lucky, out int nt);
                    if (res == Forge.DropResult.Merge)
                    {
                        merges++;
                        var cel = forge.cells[target.x, target.y];
                        Sfx.I.Play("merge", 0.6f, 0.85f + nt * 0.12f);
                        fx.Burst(forge.Pos(target.x, target.y) + Vector3.up * 0.4f, Elems.Col[(int)cel.elem], 8, 0.1f, 2.5f, 0.5f);
                        fx.Say(forge.Pos(target.x, target.y) + Vector3.up * 1f, (lucky && nt > 2 ? "LUCKY! " : "") + "Tier " + nt, Pal.H("FFE37A"), 0.9f, 0.8f);
                    }
                    else if (res != Forge.DropResult.None) Sfx.I.Play("drop", 0.45f);
                }
                else TrySummon(pressCell);
                CancelDrag();
            }
        }

        void CancelDrag()
        {
            pressing = dragging = false;
            forge.dragFrom = new Vector2Int(-1, -1);
        }

        void TrySummon(Vector2Int c)
        {
            if (overheatT > 0f)
            {
                fx.Say(forge.Pos(c.x, c.y) + Vector3.up, "Too hot!", Pal.H("FF5A36"), 0.9f, 0.8f);
                Sfx.I.Play("overheat", 0.3f, 1.5f);
                return;
            }
            if (!forge.BestAt(c, out var m))
            {
                Sfx.I.Play("tap", 0.3f);
                hintT = 3f;
                return;
            }
            foreach (var p in m.cells)
            {
                fx.Burst(forge.Pos(p.x, p.y) + Vector3.up * 0.4f, Elems.Col[(int)m.elem], 4, 0.12f, 3f, Elems.Glow[(int)m.elem]);
                fx.Shoot(forge.Pos(p.x, p.y) + Vector3.up * 0.4f, () => new Vector3(0, 1f, LaneStart), Elems.Col[(int)m.elem], 16f, null, 0.18f);
                forge.Clear(p.x, p.y);
            }
            var g = battle.SummonGolem(m.elem, m.kind, m.power, blessings.Contains(BlessingId.ShapeMaster), golemCap);
            summons++;
            fx.Say(new Vector3(0, 2.6f, LaneStart + 0.5f), g.name + "!", Elems.Col[(int)m.elem], 1.1f, 1.3f);
            Sfx.I.Play("summon", 0.75f, m.kind == ShapeKind.Square ? 0.8f : 1f);
            shake = Mathf.Max(shake, m.kind == ShapeKind.Square || m.kind == ShapeKind.Cross ? 0.3f : 0.12f);
        }

        float hintT;

        public void Back()
        {
            switch (state)
            {
                case State.Play: state = State.Paused; CancelDrag(); break;
                case State.Paused: state = State.Play; break;
                case State.Tree: case State.Settings: state = State.Title; break;
                case State.Help: state = afterHelp == State.Play ? State.Title : afterHelp; afterHelp = State.Title; break;
                case State.Over: state = State.Title; break;
                case State.Title: Application.Quit(); break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && state == State.Play) { state = State.Paused; CancelDrag(); }
        }
    }
}
