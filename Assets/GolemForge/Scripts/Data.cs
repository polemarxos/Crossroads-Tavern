using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    public enum ShapeKind { Line = 0, L = 1, T = 2, Square = 3, Cross = 4 }

    /// <summary>Summon shapes. Every rotation and mirror of each base shape is generated once.</summary>
    public static class Shapes
    {
        public static readonly string[] Names = { "Line", "L", "T", "Square", "Cross" };
        public static readonly string[] Effect = { "Golem", "Golem + armor", "Golem + war aura", "Giant golem", "Elite golem" };
        // Higher priority wins when a tapped rune is part of several shapes
        public static readonly int[] Priority = { 0, 1, 2, 3, 4 };

        static readonly Vector2Int[][] Base =
        {
            new[] { V(0, 0), V(1, 0), V(2, 0) },
            new[] { V(0, 0), V(0, 1), V(0, 2), V(1, 0) },
            new[] { V(0, 0), V(1, 0), V(2, 0), V(1, 1) },
            new[] { V(0, 0), V(1, 0), V(0, 1), V(1, 1) },
            new[] { V(1, 0), V(0, 1), V(1, 1), V(2, 1), V(1, 2) },
        };

        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        public struct Variant { public ShapeKind kind; public Vector2Int[] cells; }

        static List<Variant> all;
        public static List<Variant> All
        {
            get
            {
                if (all != null) return all;
                all = new List<Variant>();
                var seen = new HashSet<string>();
                for (int k = 0; k < Base.Length; k++)
                    for (int mirror = 0; mirror < 2; mirror++)
                        for (int rot = 0; rot < 4; rot++)
                        {
                            var pts = new Vector2Int[Base[k].Length];
                            for (int i = 0; i < pts.Length; i++)
                            {
                                var p = Base[k][i];
                                if (mirror == 1) p = new Vector2Int(-p.x, p.y);
                                for (int r = 0; r < rot; r++) p = new Vector2Int(-p.y, p.x);
                                pts[i] = p;
                            }
                            int mx = int.MaxValue, my = int.MaxValue;
                            foreach (var p in pts) { mx = Mathf.Min(mx, p.x); my = Mathf.Min(my, p.y); }
                            for (int i = 0; i < pts.Length; i++) pts[i] -= new Vector2Int(mx, my);
                            System.Array.Sort(pts, (a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
                            string key = k + ":" + string.Join(";", System.Array.ConvertAll(pts, p => p.x + "," + p.y));
                            if (seen.Add(key)) all.Add(new Variant { kind = (ShapeKind)k, cells = pts });
                        }
                return all;
            }
        }
    }

    public static class Tiers
    {
        // A tier-N rune is two tier-(N-1) runes merged, plus a small bonus for the effort.
        public static readonly float[] Value = { 0f, 1f, 2.3f, 5.3f, 12.2f };
        public const int Max = 4;
    }

    public class GolemStats
    {
        public float hp, dmg, cd, range, speed, splash, slow, heal;
        public bool taunt, ranged;
    }

    public static class Golems
    {
        public static GolemStats Base(Elem e)
        {
            switch (e)
            {
                case Elem.Stone: return new GolemStats { hp = 130, dmg = 8, cd = 1.0f, range = 1.3f, speed = 1.1f, taunt = true };
                case Elem.Ember: return new GolemStats { hp = 65, dmg = 13, cd = 1.1f, range = 1.4f, speed = 1.3f, splash = 1.5f };
                case Elem.Frost: return new GolemStats { hp = 70, dmg = 7, cd = 0.9f, range = 3.6f, speed = 1.15f, slow = 0.45f, ranged = true };
                default: return new GolemStats { hp = 75, dmg = 4, cd = 1.0f, range = 2.6f, speed = 1.1f, heal = 7f, ranged = true };
            }
        }

        public static readonly string[] Title = { "Bulwark", "Cinder Brute", "Rime Warden", "Thornkeeper" };
    }

    public enum EnemyKind { Swarmling = 0, Shieldbearer = 1, Hexer = 2, Brute = 3, SlagKing = 4 }

    public class EnemyStats
    {
        public float hp, dmg, cd, range, speed, splash;
        public int reward, breach;
        public bool ranged;
    }

    public static class Enemies
    {
        public static readonly string[] Names = { "Swarmling", "Shieldbearer", "Hexer", "Brute", "The Slag King" };

        public static EnemyStats Get(EnemyKind k, int wave)
        {
            EnemyStats s;
            switch (k)
            {
                case EnemyKind.Swarmling: s = new EnemyStats { hp = 18, dmg = 4, cd = 0.8f, range = 1.0f, speed = 1.9f, reward = 1, breach = 1 }; break;
                case EnemyKind.Shieldbearer: s = new EnemyStats { hp = 55, dmg = 7, cd = 1.1f, range = 1.1f, speed = 1.0f, reward = 3, breach = 1 }; break;
                case EnemyKind.Hexer: s = new EnemyStats { hp = 32, dmg = 5, cd = 1.2f, range = 3.2f, speed = 0.9f, reward = 3, breach = 1, ranged = true }; break;
                case EnemyKind.Brute: s = new EnemyStats { hp = 130, dmg = 14, cd = 1.5f, range = 1.3f, speed = 0.8f, reward = 5, breach = 2 }; break;
                default: s = new EnemyStats { hp = 1700, dmg = 28, cd = 2.0f, range = 1.8f, speed = 0.45f, splash = 1.8f, reward = 40, breach = 3 }; break;
            }
            float scale = 1f + 0.13f * (wave - 1);
            s.hp *= scale;
            s.dmg *= 1f + 0.06f * (wave - 1);
            return s;
        }
    }

    public static class Waves
    {
        public const int Total = 10;

        /// <summary>The enemies of a wave, in spawn order.</summary>
        public static List<EnemyKind> Build(int w, System.Random r)
        {
            var list = new List<EnemyKind>();
            if (w == Total)
            {
                for (int i = 0; i < 6; i++) list.Add(EnemyKind.Swarmling);
                list.Add(EnemyKind.Shieldbearer);
                list.Add(EnemyKind.SlagKing);
                list.Add(EnemyKind.Shieldbearer);
                list.Add(EnemyKind.Hexer);
                return list;
            }
            int swarm = 4 + w;
            int shields = w >= 2 ? w / 2 : 0;
            int hexers = w >= 4 ? (w - 1) / 3 : 0;
            int brutes = w >= 5 ? (w - 3) / 2 : 0;
            var rest = new List<EnemyKind>();
            for (int i = 0; i < shields; i++) rest.Add(EnemyKind.Shieldbearer);
            for (int i = 0; i < hexers; i++) rest.Add(EnemyKind.Hexer);
            for (int i = 0; i < brutes; i++) rest.Add(EnemyKind.Brute);
            for (int i = 0; i < swarm - 3; i++) rest.Add(EnemyKind.Swarmling);
            for (int i = rest.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var t = rest[i]; rest[i] = rest[j]; rest[j] = t; }
            // always open with a few swarmlings so the player has a moment to summon
            for (int i = 0; i < 3; i++) list.Add(EnemyKind.Swarmling);
            list.AddRange(rest);
            return list;
        }

        public static float SpawnGap(int w) => Mathf.Max(0.9f, 1.8f - w * 0.09f);
        public static float RuneGap(int w) => Mathf.Max(1.1f, 2.1f - w * 0.09f);
    }

    public enum BlessingId { StoneHeart, EmberHeart, FrostHeart, MossHeart, QuickHands, Sturdy, Sharp, LuckyMerge, ShapeMaster, Repair, Legion }

    public static class Blessings
    {
        public static readonly string[] Names = { "Stone Heart", "Ember Heart", "Frost Heart", "Moss Heart", "Quick Hands", "Sturdy Clay", "Sharp Runes", "Lucky Merge", "Shape Master", "Forge Repair", "Legion" };
        public static readonly string[] Desc =
        {
            "Stone runes drop as tier 2 25% of the time",
            "Ember runes drop as tier 2 25% of the time",
            "Frost runes drop as tier 2 25% of the time",
            "Moss runes drop as tier 2 25% of the time",
            "Runes drop 20% faster",
            "All golems +25% HP",
            "All golems +25% damage",
            "15% chance a merge jumps two tiers",
            "L and T shapes summon elite golems",
            "Restore 1 forge core",
            "+2 golems on the field",
        };

        public static List<BlessingId> Offer(System.Random r, HashSet<BlessingId> owned, int cores, int maxCores)
        {
            var pool = new List<BlessingId>();
            for (int i = 0; i < Names.Length; i++)
            {
                var b = (BlessingId)i;
                if (b == BlessingId.MossHeart && !Save.MossUnlocked) continue;
                if (b == BlessingId.Repair) { if (cores < maxCores) pool.Add(b); continue; }
                if (owned.Contains(b) && b != BlessingId.Legion && b != BlessingId.Sturdy && b != BlessingId.Sharp) continue;
                pool.Add(b);
            }
            var pick = new List<BlessingId>();
            while (pick.Count < 3 && pool.Count > 0)
            {
                int i = r.Next(pool.Count);
                pick.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return pick;
        }
    }
}
