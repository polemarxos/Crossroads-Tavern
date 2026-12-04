using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    // ================================================================== knucklebones (dice game with patrons)
    public class DiceGame
    {
        public int[][] me = { new int[3], new int[3], new int[3] };    // [column][slot], 0 = empty
        public int[][] foe = { new int[3], new int[3], new int[3] };
        public int roll;
        public bool myTurn = true, over;
        public double stake;
        public string opponent, msg = "";
        public float wait, rollAnim;
        readonly System.Random r = new System.Random();

        public DiceGame(double stake, string opponent)
        {
            this.stake = stake;
            this.opponent = opponent;
            Roll();
        }

        public void Roll() { roll = r.Next(1, 7); rollAnim = 0.6f; }

        public static int ColScore(int[] col)
        {
            int s = 0;
            for (int v = 1; v <= 6; v++)
            {
                int n = 0;
                foreach (int d in col) if (d == v) n++;
                s += v * n * n;
            }
            return s;
        }

        public static int Score(int[][] b) => ColScore(b[0]) + ColScore(b[1]) + ColScore(b[2]);
        static bool ColFull(int[] c) => c[0] != 0 && c[1] != 0 && c[2] != 0;
        public static bool Full(int[][] b) => ColFull(b[0]) && ColFull(b[1]) && ColFull(b[2]);
        public bool CanPlace(int[][] b, int col) => !ColFull(b[col]);

        static void Put(int[][] mine, int[][] theirs, int col, int v)
        {
            for (int i = 0; i < 3; i++) if (mine[col][i] == 0) { mine[col][i] = v; break; }
            // knock out the opponent's matching dice in the same column
            var keep = new List<int>();
            foreach (int d in theirs[col]) if (d != 0 && d != v) keep.Add(d);
            for (int i = 0; i < 3; i++) theirs[col][i] = i < keep.Count ? keep[i] : 0;
        }

        public bool Place(int col)
        {
            if (over || !myTurn || !CanPlace(me, col)) return false;
            Put(me, foe, col, roll);
            myTurn = false;
            wait = 0.9f;
            if (Full(me)) Finish(); else Roll();
            return true;
        }

        /// <summary>The patron's move: score as much as possible, knock out the player's dice when it pays.</summary>
        public void FoeMove()
        {
            int best = -1; double bestV = double.MinValue;
            for (int c = 0; c < 3; c++)
            {
                if (!CanPlace(foe, c)) continue;
                var test = (int[])foe[c].Clone();
                for (int i = 0; i < 3; i++) if (test[i] == 0) { test[i] = roll; break; }
                double gain = ColScore(test) - ColScore(foe[c]);
                int hits = 0; foreach (int d in me[c]) if (d == roll) hits++;
                double knock = hits > 0 ? ColScore(me[c]) - ColScoreWithout(me[c], roll) : 0;
                double v = gain + knock * 0.9 + r.NextDouble() * 2.0;
                if (v > bestV) { bestV = v; best = c; }
            }
            if (best < 0) { Finish(); return; }
            Put(foe, me, best, roll);
            myTurn = true;
            if (Full(foe)) Finish(); else Roll();
        }

        static int ColScoreWithout(int[] col, int v)
        {
            var c = new int[3]; int k = 0;
            foreach (int d in col) if (d != v) c[k++] = d;
            return ColScore(c);
        }

        void Finish()
        {
            over = true;
            int a = Score(me), b = Score(foe);
            msg = a > b ? "You win!" : a < b ? opponent + " wins." : "A draw.";
        }

        public int Result => !over ? 0 : Score(me) > Score(foe) ? 1 : Score(me) < Score(foe) ? -1 : 0;

        public static readonly string[] Opponents = { "Old Jeb", "Lady Rosamund", "A dwarven trader", "Pip the Pickpocket", "A sleepy monk", "Captain Hollis" };
        public static double Stake(State s, int level) => Math.Floor(Math.Max(50 * Sim.CM(s), Sim.Income(s) * (level == 0 ? 30 : level == 1 ? 120 : 400)));
    }

    // ================================================================== personal hero quests
    public static class Personal
    {
        public static readonly int[] Levels = { 8, 16, 24 };
        static readonly string[] Title = { "The Broken Oath", "The White Stag", "The Lost Grimoire", "The Silent Bell", "The Stolen Crown" };
        static readonly string[][] Step =
        {
            new[] { "The Old Banner", "Duel of the Traitor Knight", "Reforging the Oathblade" },
            new[] { "Tracks in the Snow", "The Poachers' Camp", "Heart of the Wood" },
            new[] { "Whispers in the Library", "The Mad Archivist", "The Grimoire's Guardian" },
            new[] { "The Bell That Stopped", "The Fallen Abbot", "Dawn over the Abbey" },
            new[] { "An Old Debt", "The Guildmaster's Vault", "The Crown of Thieves" },
        };
        static readonly string[][] Blurb =
        {
            new[] { "{0}'s family banner was stolen the night their order fell. A pedlar swears he saw it in a bandit hall.", "The knight who betrayed {0}'s order still lives, and he still carries their broken sword.", "Only the dragon-fire forge in the hills can mend an oathblade. {0} has to hold the line while it burns." },
            new[] { "{0} has dreamed of a white stag for years. Last night its tracks appeared outside the tavern.", "Poachers are hunting the white stag. {0} won't let them.", "The stag leads {0} to the oldest tree in the forest, where something waits." },
            new[] { "A grimoire {0} lost as an apprentice has been seen in a ruined library.", "The ruin's keeper, half mad and wholly dangerous, won't give up the book.", "The grimoire is bound to a guardian of living ink. {0} must defeat it to claim the book again." },
            new[] { "The bell of {0}'s old abbey has not rung in ten years. Tonight, something rings it from inside.", "The abbot who raised {0} has risen again, and he does not remember mercy.", "To bless the abbey once more, {0} must hold the chapel until the sun comes up." },
            new[] { "Someone from {0}'s past wants an old debt paid, with interest, in blood.", "The thieves' guild that cast {0} out keeps a vault no one has ever opened. Until now.", "The guild's crown passes to whoever takes it. {0} means to take it." },
        };
        static readonly string[] Item = { "Oathblade", "Starbow", "Grimoire Staff", "Abbey Bellhammer", "Crown-Cutter" };

        public static string Name(Hero h) => Title[(int)h.cls];
        public static bool Available(Hero h) => h.personal < 3 && h.level >= Levels[h.personal];
        public static string StepName(Hero h) => h.personal < 3 ? Step[(int)h.cls][h.personal] : "Complete";
        public static string StepBlurb(Hero h) => h.personal < 3 ? string.Format(Blurb[(int)h.cls][h.personal], h.first) : "";

        public static QuestDef Def(State s, Hero h)
        {
            int st = Mathf.Clamp(h.personal, 0, 2);
            double top = Goals.TopPower(s);
            return new QuestDef
            {
                id = "personal", name = h.first + ": " + Step[(int)h.cls][st], blurb = string.Format(Blurb[(int)h.cls][st], h.first),
                seconds = 1800 + 1200 * st, power = top * (0.85 + 0.15 * st), gold = Sim.Reg(s).quests[Mathf.Clamp(st * 3, 0, 9)].gold * 2,
                xp = 300 + 300 * st, favored = h.cls, rarityBoost = 1, tag = Title[(int)h.cls],
                win = "{0} stood beside " + h.first + " as another chapter of their story closed.", lose = h.first + "'s past was not ready to be faced. Not yet.",
            };
        }

        /// <summary>Called on a won personal quest. Returns the extra lines for the reveal.</summary>
        public static List<string> Advance(State s, Hero h, System.Random r)
        {
            var lines = new List<string>();
            h.personal++;
            if (h.personal >= 3)
            {
                s.personalDone++;
                var it = Gear.Make(s, Goals.TopPower(s) * 1.3, r, 3, 4, (int)h.cls);
                it.slot = 0; it.cls = (int)h.cls; it.set = -1;
                it.power = Mathf.RoundToInt(it.power * 1.25f);
                it.name = h.first + "'s " + Item[(int)h.cls];
                Gear.Roll(it, r);
                s.items.Add(it);
                Gear.Equip(s, h, it);
                lines.Add("<color=#FFB347><b>" + it.name + "</b> is " + h.first + "'s at last! (equipped)</color>");
            }
            else lines.Add("<color=#FFD36B>" + h.first + "'s story continues at level " + Levels[h.personal] + "</color>");
            return lines;
        }
    }

    // ================================================================== retired heroes become mentors
    [Serializable]
    public class Mentor
    {
        public string name, cls;
        public int level, clsId;
    }

    public static class Mentors
    {
        public const int MinLevel = 20, Max = 6;
        public static float Xp(State s) => 0.04f * Mathf.Min(Max, s.mentors.Count);
        public static float ClassPower(State s, HeroClass c)
        {
            int n = 0;
            foreach (var m in s.mentors) if (m.clsId == (int)c) n++;
            return 0.03f * Mathf.Min(3, n);
        }

        public static bool Retire(State s, Hero h)
        {
            if (h.level < MinLevel || !h.Home || s.mentors.Count >= Max) return false;
            Gear.Unequip(s, h);
            Fame.Add(s, h, "Retired as a mentor");
            Bonds.Forget(s, h.id);
            s.heroes.Remove(h);
            s.mentors.Add(new Mentor { name = h.Name, cls = ClassInfo.Name(h.cls), clsId = (int)h.cls, level = h.level });
            return true;
        }
    }

    // ================================================================== hero portraits (drawn in code)
    public static class Portraits
    {
        static readonly Dictionary<long, Texture2D> cache = new Dictionary<long, Texture2D>();
        static readonly Color[] Skins = { Pal.H("F2C9A0"), Pal.H("E0AC80"), Pal.H("C68A5E"), Pal.H("8D5A3B"), Pal.H("F5D7B8") };
        static readonly Color[] Hair = { Pal.H("3B2416"), Pal.H("6B4423"), Pal.H("D9B35A"), Pal.H("A34A28"), Pal.H("1E1E1E"), Pal.H("BDBDBD") };
        const int N = 96;

        public static Texture2D Get(Hero h)
        {
            long key = ((long)h.look * 10 + (int)h.cls) * 3 + h.gender;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            t = Draw(h);
            cache[key] = t;
            return t;
        }

        static void Blend(Color[] px, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= N || y >= N || a <= 0) return;
            int i = y * N + x;
            var d = px[i];
            float na = a * c.a;
            px[i] = new Color(Mathf.Lerp(d.r, c.r, na), Mathf.Lerp(d.g, c.g, na), Mathf.Lerp(d.b, c.b, na), Mathf.Max(d.a, na));
        }

        delegate float Shape(float x, float y);   // signed distance, < 0 inside

        static void Fill(Color[] px, Shape sd, Color c)
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = sd(x + 0.5f, y + 0.5f);
                    if (d < 1f) Blend(px, x, y, c, Mathf.Clamp01(0.5f - d));
                }
        }

        static Shape Circle(float cx, float cy, float r) => (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        static Shape Ellipse(float cx, float cy, float rx, float ry) => (x, y) => (Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry)) - 1f) * Mathf.Min(rx, ry);
        static Shape Box(float x0, float y0, float x1, float y1) => (x, y) => Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(y0 - y, y - y1));
        static Shape Tri(Vector2 a, Vector2 b, Vector2 c) => (x, y) =>
        {
            var p = new Vector2(x, y);
            float e0 = Edge(a, b, p), e1 = Edge(b, c, p), e2 = Edge(c, a, p);
            bool inside = (e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0);
            float m = Mathf.Min(SegD(a, b, p), Mathf.Min(SegD(b, c, p), SegD(c, a, p)));
            return inside ? -m : m;
        };
        static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        static float SegD(Vector2 a, Vector2 b, Vector2 p) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); return (a + ab * t - p).magnitude; }

        static Texture2D Draw(Hero h)
        {
            var r = new System.Random(h.look);
            Color skin = Skins[r.Next(Skins.Length)], hair = Hair[r.Next(Hair.Length)];
            Color cc = ClassInfo.Col(h.cls);
            var px = new Color[N * N];
            // background: class colour vignette (y grows upwards in Unity textures)
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Sqrt((x - N / 2f) * (x - N / 2f) + (y - N * 0.55f) * (y - N * 0.55f)) / (N * 0.7f);
                    var c = Color.Lerp(cc * 0.75f, cc * 0.3f, d); c.a = 1;
                    px[y * N + x] = c;
                }
            bool fem = h.Female;
            int hairStyle = fem ? (r.NextDouble() < 0.75 ? 1 : 2) : r.Next(4);   // women: long hair or a bun; men: short, long, topknot or bald
            if (!fem && hairStyle == 1 && r.NextDouble() < 0.5) hairStyle = 0;
            bool beard = !fem && r.NextDouble() < 0.45;
            // shoulders
            Fill(px, Ellipse(48, 4, 40, 26), cc * 0.95f);
            Fill(px, Ellipse(48, 4, 34, 20), Color.Lerp(cc, Color.white, 0.12f));
            Fill(px, Box(42, 18, 54, 34), skin * 0.9f);
            // hair behind (long styles)
            if (hairStyle == 1) Fill(px, fem ? (Shape)((x, y) => Mathf.Max(Ellipse(48, 44, 27, 34)(x, y), 12 - y)) : Ellipse(48, 46, 25, 30), hair * 0.85f);
            // head
            Fill(px, fem ? Ellipse(48, 51, 19.5f, 24) : Ellipse(48, 52, 21, 25), skin);
            Fill(px, Circle(27, 52, 5), skin * 0.95f); Fill(px, Circle(69, 52, 5), skin * 0.95f);
            // hair on top
            if (hairStyle != 3) Fill(px, (x, y) => Mathf.Max(Ellipse(48, 62, 23, 18)(x, y), 66 - y), hair);
            if (fem && hairStyle == 1) { Fill(px, Ellipse(30, 44, 6, 20), hair); Fill(px, Ellipse(66, 44, 6, 20), hair); }   // locks framing the face
            if (hairStyle == 2) Fill(px, Circle(48, 80, 8), hair);
            // eyes + brows
            Fill(px, Ellipse(40, 54, 3.2f, 3.6f), Color.white); Fill(px, Ellipse(56, 54, 3.2f, 3.6f), Color.white);
            Fill(px, Circle(40.5f, 53.5f, 2f), Pal.H("2A1E14")); Fill(px, Circle(56.5f, 53.5f, 2f), Pal.H("2A1E14"));
            if (fem)
            {
                // thin arched brows, lashes and lips
                Fill(px, Tri(new Vector2(35, 59), new Vector2(45, 60.5f), new Vector2(40, 61.5f)), hair * 0.75f);
                Fill(px, Tri(new Vector2(51, 60.5f), new Vector2(61, 59), new Vector2(56, 61.5f)), hair * 0.75f);
                Fill(px, Box(36, 57, 44, 57.8f), Pal.H("2A1E14")); Fill(px, Box(52, 57, 60, 57.8f), Pal.H("2A1E14"));
            }
            else { Fill(px, Box(35, 59, 45, 61), hair * 0.8f); Fill(px, Box(51, 59, 61, 61), hair * 0.8f); }
            // nose, mouth, cheeks
            Fill(px, Ellipse(48, 47, 2.5f, 4f), skin * 0.85f);
            if (fem) { Fill(px, Ellipse(48, 39.2f, 5f, 2.2f), Pal.H("C2475A")); Fill(px, Ellipse(48, 39.8f, 3.4f, 0.8f), Pal.H("E07A88")); }
            else Fill(px, Ellipse(48, 39, 6f, 1.6f), Pal.H("8A3A30"));
            Fill(px, Circle(36, 45, 3.5f), new Color(1f, 0.5f, 0.45f, 0.25f)); Fill(px, Circle(60, 45, 3.5f), new Color(1f, 0.5f, 0.45f, 0.25f));
            if (beard) Fill(px, (x, y) => Mathf.Max(Ellipse(48, 38, 19, 15)(x, y), y - 44), hair);
            if (beard) Fill(px, Ellipse(48, 39, 6f, 1.6f), Pal.H("8A3A30"));
            if (h.quirk == Quirk.Brave) { Fill(px, Ellipse(56, 54, 4.5f, 4.5f), Pal.H("1E1E1E")); Fill(px, Box(30, 57, 66, 58.5f), Pal.H("1E1E1E")); }
            // class headwear
            switch (h.cls)
            {
                case HeroClass.Warrior:
                    Fill(px, (x, y) => Mathf.Max(Ellipse(48, 60, 24, 22)(x, y), 60 - y), Pal.H("A9AFB8"));
                    Fill(px, Box(24, 58, 72, 62), Pal.H("8C9199"));
                    Fill(px, Box(46.5f, 44, 49.5f, 62), Pal.H("8C9199"));
                    Fill(px, Tri(new Vector2(48, 92), new Vector2(43, 80), new Vector2(53, 80)), Pal.H("C8483A"));
                    break;
                case HeroClass.Ranger:
                    Fill(px, (x, y) => { float o = Ellipse(48, 56, 29, 34)(x, y); float i = Ellipse(48, 50, 21, 26)(x, y); return Mathf.Max(o, Mathf.Min(-i, y - 72)); }, cc * 0.8f);
                    break;
                case HeroClass.Cleric:
                    // white hood with a golden sun on the brow
                    Fill(px, (x, y) => { float o = Ellipse(48, 55, 28, 33)(x, y); float i = Ellipse(48, 50, 20, 25)(x, y); return Mathf.Max(o, Mathf.Min(-i, y - 70)); }, Pal.H("EDE6D6"));
                    Fill(px, Box(30, 64, 66, 67), Pal.H("D9B35A"));
                    Fill(px, Circle(48, 70, 4.5f), Pal.H("FFD36B"));
                    for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; Fill(px, Circle(48 + Mathf.Cos(a) * 7, 70 + Mathf.Sin(a) * 7, 1.4f), Pal.H("FFD36B")); }
                    break;
                case HeroClass.Rogue:
                    // dark hood and a mask over the lower face
                    Fill(px, (x, y) => { float o = Ellipse(48, 56, 28, 33)(x, y); float i = Ellipse(48, 52, 20, 24)(x, y); return Mathf.Max(o, Mathf.Min(-i, y - 66)); }, Pal.H("2E2438"));
                    Fill(px, (x, y) => Mathf.Max(Ellipse(48, 40, 20, 12)(x, y), y - 48), Pal.H("3A2E48"));
                    break;
                default:
                    Fill(px, Ellipse(48, 68, 30, 5), cc * 0.7f);
                    Fill(px, Tri(new Vector2(36, 68), new Vector2(60, 68), new Vector2(54, 95)), cc * 0.7f);
                    Fill(px, Circle(53, 80, 2.5f), Pal.H("FFD36B"));
                    break;
            }
            // frame ring
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - N / 2f) * (x + 0.5f - N / 2f) + (y + 0.5f - N / 2f) * (y + 0.5f - N / 2f));
                    if (d > N / 2f) px[y * N + x] = new Color(0, 0, 0, 0);
                    else if (d > N / 2f - 4) px[y * N + x] = Color.Lerp(Pal.H("C99A45"), Pal.H("6B4410"), (d - (N / 2f - 4)) / 4f);
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }

    // ================================================================== tavern name + sign
    public static class Sign
    {
        public static readonly string[] Emblem = { "Tankard", "Sword", "Dragon", "Crown", "Moon" };
        public static readonly Color[] Board = { Pal.H("A9773F"), Pal.H("8E1E3A"), Pal.H("2F6B6B"), Pal.H("2B3A67"), Pal.H("3E7A4A") };
    }
}
