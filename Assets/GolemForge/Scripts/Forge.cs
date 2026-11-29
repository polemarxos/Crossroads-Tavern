using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    /// <summary>The rune grid: spawning, moving, merging, shape detection and the rune visuals.</summary>
    public class Forge
    {
        public class Cell
        {
            public int tier; // 0 = empty
            public Elem elem;
            public float curse;
            public bool glow;
            public float pop = 1f;
            public GameObject rune, tile, cage;
            public Renderer runeR, tileR;
        }

        public readonly int N;
        public readonly float cellSize;
        public readonly float centerZ;
        public readonly Cell[,] cells;
        readonly Transform root;
        public Vector2Int dragFrom = new Vector2Int(-1, -1);
        public Vector3 dragPos;

        public Forge(Transform parent, int n, float cell, float centerZ)
        {
            N = n; cellSize = cell; this.centerZ = centerZ;
            root = new GameObject("Forge").transform;
            root.SetParent(parent, false);
            cells = new Cell[n, n];
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                {
                    var c = new Cell();
                    c.tile = Mat.Make("tile", Models.Tile(), root, false);
                    c.tile.transform.position = Pos(x, y);
                    c.tile.transform.localScale = Vector3.one * cell;
                    c.tileR = c.tile.GetComponent<Renderer>();
                    cells[x, y] = c;
                }
        }

        public void Destroy() => Object.Destroy(root.gameObject);

        /// <summary>World position of a cell's surface. y = N-1 is the row nearest the battle lane.</summary>
        public Vector3 Pos(int x, int y) => new Vector3((x - (N - 1) * 0.5f) * cellSize, 0.3f, centerZ + (y - (N - 1) * 0.5f) * cellSize);

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < N && y < N;

        public Vector2Int CellAt(Vector3 w)
        {
            int x = Mathf.RoundToInt(w.x / cellSize + (N - 1) * 0.5f);
            int y = Mathf.RoundToInt((w.z - centerZ) / cellSize + (N - 1) * 0.5f);
            if (!In(x, y)) return new Vector2Int(-1, -1);
            // forgive taps slightly outside the grid edge
            if (Mathf.Abs(w.x) > (N * 0.5f + 0.4f) * cellSize) return new Vector2Int(-1, -1);
            return new Vector2Int(x, y);
        }

        public int FreeSlots()
        {
            int n = 0;
            foreach (var c in cells) if (c.tier == 0 && c.curse <= 0f) n++;
            return n;
        }

        public int Filled()
        {
            int n = 0;
            foreach (var c in cells) if (c.tier > 0) n++;
            return n;
        }

        public bool Spawn(Elem e, int tier, System.Random r)
        {
            var free = new List<Vector2Int>();
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                    if (cells[x, y].tier == 0 && cells[x, y].curse <= 0f) free.Add(new Vector2Int(x, y));
            if (free.Count == 0) return false;
            var p = free[r.Next(free.Count)];
            Set(p.x, p.y, e, tier);
            cells[p.x, p.y].pop = 0f;
            return true;
        }

        public void Set(int x, int y, Elem e, int tier)
        {
            var c = cells[x, y];
            if (c.rune != null) Object.Destroy(c.rune);
            c.rune = null; c.runeR = null;
            c.tier = tier;
            c.elem = e;
            if (tier > 0)
            {
                c.rune = Mat.Make("rune", Models.Rune(e, tier), root);
                c.rune.transform.position = Pos(x, y);
                c.runeR = c.rune.GetComponent<Renderer>();
            }
            Dirty = true;
        }

        public void Clear(int x, int y) => Set(x, y, Elem.Stone, 0);

        public void ResetAll()
        {
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                {
                    Clear(x, y);
                    var c = cells[x, y];
                    c.curse = 0f; c.glow = false;
                    if (c.cage != null) Object.Destroy(c.cage);
                    c.cage = null;
                }
            dragFrom = new Vector2Int(-1, -1);
        }

        public bool Dirty = true;

        public bool CanUse(Vector2Int p) => In(p.x, p.y) && cells[p.x, p.y].tier > 0 && cells[p.x, p.y].curse <= 0f;

        public enum DropResult { None, Move, Merge, Swap }

        /// <summary>Drop the rune from a onto b: merge if identical, move if empty, otherwise swap.</summary>
        public DropResult Drop(Vector2Int a, Vector2Int b, bool lucky, out int newTier)
        {
            newTier = 0;
            if (!CanUse(a) || !In(b.x, b.y) || a == b) return DropResult.None;
            var ca = cells[a.x, a.y];
            var cb = cells[b.x, b.y];
            if (cb.curse > 0f) return DropResult.None;
            if (cb.tier == 0)
            {
                Set(b.x, b.y, ca.elem, ca.tier);
                Clear(a.x, a.y);
                return DropResult.Move;
            }
            if (cb.tier == ca.tier && cb.elem == ca.elem && ca.tier < Tiers.Max)
            {
                int t = Mathf.Min(Tiers.Max, ca.tier + (lucky ? 2 : 1));
                Set(b.x, b.y, ca.elem, t);
                Clear(a.x, a.y);
                cells[b.x, b.y].pop = 0f;
                newTier = t;
                return DropResult.Merge;
            }
            Elem e = ca.elem; int tier = ca.tier;
            Set(a.x, a.y, cb.elem, cb.tier);
            Set(b.x, b.y, e, tier);
            return DropResult.Swap;
        }

        public struct Match { public ShapeKind kind; public List<Vector2Int> cells; public Elem elem; public float power; }

        bool Fits(Shapes.Variant v, int ox, int oy, out Elem e)
        {
            e = Elem.Stone;
            bool first = true;
            foreach (var o in v.cells)
            {
                int x = ox + o.x, y = oy + o.y;
                if (!In(x, y)) return false;
                var c = cells[x, y];
                if (c.tier == 0 || c.curse > 0f) return false;
                if (first) { e = c.elem; first = false; }
                else if (c.elem != e) return false;
            }
            return true;
        }

        /// <summary>Marks every rune that is part of at least one complete shape.</summary>
        public void RefreshGlow()
        {
            if (!Dirty) return;
            Dirty = false;
            foreach (var c in cells) c.glow = false;
            foreach (var v in Shapes.All)
                for (int ox = 0; ox < N; ox++)
                    for (int oy = 0; oy < N; oy++)
                        if (Fits(v, ox, oy, out _))
                            foreach (var o in v.cells) cells[ox + o.x, oy + o.y].glow = true;
        }

        /// <summary>The best shape containing the tapped rune: highest priority, then most power.</summary>
        public bool BestAt(Vector2Int p, out Match best)
        {
            best = default;
            bool found = false;
            foreach (var v in Shapes.All)
                foreach (var o in v.cells)
                {
                    int ox = p.x - o.x, oy = p.y - o.y;
                    if (!Fits(v, ox, oy, out Elem e)) continue;
                    float power = 0f;
                    var list = new List<Vector2Int>();
                    foreach (var q in v.cells)
                    {
                        list.Add(new Vector2Int(ox + q.x, oy + q.y));
                        power += Tiers.Value[cells[ox + q.x, oy + q.y].tier];
                    }
                    power /= 3f;
                    bool better = !found
                        || Shapes.Priority[(int)v.kind] > Shapes.Priority[(int)best.kind]
                        || (v.kind == best.kind && power > best.power);
                    if (better) { best = new Match { kind = v.kind, cells = list, elem = e, power = power }; found = true; }
                }
            return found;
        }

        public bool AnyShape()
        {
            foreach (var c in cells) if (c.glow) return true;
            return false;
        }

        public void Curse(Vector2Int p, float dur)
        {
            var c = cells[p.x, p.y];
            c.curse = dur;
            if (c.cage == null)
            {
                c.cage = Mat.Make("cage", Models.Curse(), root, false);
                c.cage.transform.position = Pos(p.x, p.y);
                Mat.Set(c.cage.GetComponent<Renderer>(), Color.white, 0.6f);
            }
            Dirty = true;
        }

        public void Update(float dt, float time)
        {
            RefreshGlow();
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                {
                    var c = cells[x, y];
                    if (c.curse > 0f)
                    {
                        c.curse -= dt;
                        if (c.curse <= 0f)
                        {
                            c.curse = 0f;
                            if (c.cage != null) Object.Destroy(c.cage);
                            c.cage = null;
                            Dirty = true;
                        }
                        else if (c.cage != null) c.cage.transform.rotation = Quaternion.Euler(0, time * 40f, 0);
                    }
                    float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f + x * 0.4f + y * 0.3f);
                    if (c.glow) Mat.Set(c.tileR, Color.Lerp(Color.white, Elems.Col[(int)c.elem] * 1.6f, 0.35f + 0.25f * pulse), 0.25f + 0.35f * pulse);
                    else if (c.curse > 0f) Mat.Set(c.tileR, Pal.H("B58CFF"), 0.2f);
                    else Mat.Set(c.tileR, Color.white, 0f);

                    if (c.rune == null) continue;
                    c.pop = Mathf.Min(1f, c.pop + dt * 4f);
                    float s = c.pop < 1f ? EaseBack(c.pop) : 1f;
                    var tr = c.rune.transform;
                    bool dragged = dragFrom.x == x && dragFrom.y == y;
                    Vector3 home = Pos(x, y);
                    if (dragged)
                    {
                        tr.position = Vector3.Lerp(tr.position, dragPos + Vector3.up * 0.7f, 1f - Mathf.Exp(-dt * 25f));
                        s *= 1.2f;
                    }
                    else
                    {
                        tr.position = Vector3.Lerp(tr.position, home + (c.glow ? Vector3.up * 0.06f * pulse : Vector3.zero), 1f - Mathf.Exp(-dt * 18f));
                    }
                    tr.localScale = Vector3.one * cellSize * 0.9f * s;
                    tr.rotation = Quaternion.Euler(0, (c.glow ? time * 30f : 0f) + x * 13 + y * 7, 0);
                    float glow = Elems.Glow[(int)c.elem] + (c.glow ? 0.2f + 0.2f * pulse : 0f) + (c.tier - 1) * 0.05f;
                    Mat.Set(c.runeR, c.curse > 0f ? Pal.H("8A7AA8") : Color.white, glow);
                }
        }

        static float EaseBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
