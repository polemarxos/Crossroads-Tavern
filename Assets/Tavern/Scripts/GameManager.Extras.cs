using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>UI for 0.7.0: dice with patrons, personal hero quests, mentors, the tavern's name and hero portraits.</summary>
    public partial class GameManager
    {
        static Texture2D pip;
        bool renaming;
        string tavEdit = "";

        static Texture2D Pip()
        {
            if (pip != null) return pip;
            const int n = 32;
            pip = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - n / 2f) * (x + 0.5f - n / 2f) + (y + 0.5f - n / 2f) * (y + 0.5f - n / 2f));
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(n / 2f - 1 - d));
                }
            pip.SetPixels(px);
            pip.Apply();
            return pip;
        }

        // ------------------------------------------------------------------ dice
        void StartDice(int level)
        {
            double stake = DiceGame.Stake(S, level);
            if (!Sim.Pay(S, stake)) { Toast("Not enough gold for that stake."); return; }
            var opp = DiceGame.Opponents[Random.Range(0, DiceGame.Opponents.Length)];
            dice = new DiceGame(stake, opp);
            S.diceGames++;
            Sfx.I.Play("coins", 0.4f);
            S.Save();
        }

        void DiceUpdate(float dt)
        {
            if (dice == null) return;
            dice.rollAnim = Mathf.Max(0, dice.rollAnim - dt);
            if (dice.over || dice.myTurn) return;
            dice.wait -= dt;
            if (dice.wait > 0) return;
            dice.FoeMove();
            Sfx.I.Play("hammer", 0.25f, 1.8f);
        }

        float DiceSection(float y)
        {
            y = Section(y + 6, "Knucklebones", "dice with the patrons");
            Card("dice_rules", y, "star", "A game of bones", new[]
            {
                "Take turns placing a rolled die in one of your three columns. Matching dice in a column multiply. Place a number where your opponent has the same one and you knock theirs off the table.",
                "Win to double your stake. Won " + S.diceWins + " of " + S.diceGames + " games.",
            }, 10, out float h);
            y += h + 8;
            float bw = (LW - 8 - 2 * 10) / 3f;
            string[] lvl = { "Friendly", "Serious", "High stakes" };
            for (int i = 0; i < 3; i++)
            {
                double st = DiceGame.Stake(S, i);
                bool can = S.gold >= st;
                if (Btn(L(4 + i * (bw + 10), y, bw, 84), lvl[i] + "\n<size=" + F(17) + ">" + Num.F(st) + " gold</size>", can ? (i == 2 ? sBtnR : sBtn) : sBtnOff) && can) StartDice(i);
            }
            return y + 96;
        }

        void Die(Rect r, int v, bool hi, bool dim = false)
        {
            var c = GUI.color;
            GUI.color = dim ? new Color(1, 1, 1, 0.35f) : Color.white;
            GUI.Box(r, GUIContent.none, hi ? sTagHi : sParch);
            GUI.color = c;
            if (v <= 0) return;
            float p = r.width * 0.18f;
            Color pc = hi ? new Color(0.55f, 0.12f, 0.08f) : new Color(0.22f, 0.13f, 0.06f);
            if (dim) pc.a = 0.4f;
            void Dot(float fx, float fy) { var old = GUI.color; GUI.color = pc; GUI.DrawTexture(new Rect(r.x + r.width * fx - p / 2, r.y + r.height * fy - p / 2, p, p), Pip()); GUI.color = old; }
            bool odd = v % 2 == 1;
            if (odd) Dot(0.5f, 0.5f);
            if (v >= 2) { Dot(0.27f, 0.27f); Dot(0.73f, 0.73f); }
            if (v >= 4) { Dot(0.73f, 0.27f); Dot(0.27f, 0.73f); }
            if (v == 6) { Dot(0.27f, 0.5f); Dot(0.73f, 0.5f); }
        }

        static int Count(int[] col, int v) { int n = 0; foreach (int d in col) if (d == v) n++; return n; }

        void DiceDialog()
        {
            var g = dice;
            float h = Mathf.Min(VH - TopInset - 40, 1180);
            DialogBox(h, out float y, "Knucklebones", null);
            DT(y + 92, "Against <b>" + g.opponent + "</b> · stake <color=#FFD36B><b>" + Num.F(g.stake) + "</b></color>", TextStyle(fBody, 21, TextAnchor.UpperCenter, cMuted));
            float cell = Mathf.Min(104, (h - 490) / 7f);
            float gw = cell * 3 + 24 * 2;
            float gx = VW / 2 - gw / 2;
            float top = y + 136;

            // the patron's board (slot 0 nearest the middle)
            Label(R(60, top, VW - 120, 30), g.opponent + "  <b>" + DiceGame.Score(g.foe) + "</b>", TextStyle(fBold, 22, TextAnchor.MiddleCenter, cRed));
            float fy = top + 36;
            for (int c = 0; c < 3; c++)
            {
                float cx = gx + c * (cell + 24);
                Label(R(cx, fy, cell, 26), DiceGame.ColScore(g.foe[c]).ToString(), TextStyle(fBold, 19, TextAnchor.MiddleCenter, cMuted));
                for (int i = 0; i < 3; i++)
                {
                    int v = g.foe[c][i];
                    Die(R(cx, fy + 30 + (2 - i) * (cell + 6), cell, cell), v, v > 0 && Count(g.foe[c], v) > 1, v == 0);
                }
            }
            float mid = fy + 30 + 3 * (cell + 6) + 8;

            // the roll in the middle
            float dsz = cell * 0.95f;
            float shake = g.rollAnim > 0 ? Mathf.Sin(g.rollAnim * 60) * 6 * g.rollAnim : 0;
            string turn = g.over ? g.msg : g.myTurn ? "Your roll: tap a column" : g.opponent + " is thinking…";
            Die(R(VW / 2 - dsz / 2 + shake, mid, dsz, dsz), g.over ? 0 : (g.rollAnim > 0 ? Random.Range(1, 7) : g.roll), false, g.over);
            Label(R(60, mid + dsz + 4, VW - 120, 34), turn, TextStyle(fBold, 24, TextAnchor.MiddleCenter, g.over ? (g.Result > 0 ? cGreen : g.Result < 0 ? cRed : cGold) : g.myTurn ? cGold : cMuted));
            float my = mid + dsz + 46;

            // the player's board (slot 0 nearest the middle)
            for (int c = 0; c < 3; c++)
            {
                float cx = gx + c * (cell + 24);
                var colR = R(cx - 6, my - 6, cell + 12, 3 * (cell + 6) + 12);
                bool can = !g.over && g.myTurn && g.rollAnim <= 0 && g.CanPlace(g.me, c);
                if (can) GUI.Box(colR, GUIContent.none, sCardHi);
                for (int i = 0; i < 3; i++)
                {
                    int v = g.me[c][i];
                    Die(R(cx, my + i * (cell + 6), cell, cell), v, v > 0 && Count(g.me[c], v) > 1, v == 0);
                }
                Label(R(cx, my + 3 * (cell + 6), cell, 26), DiceGame.ColScore(g.me[c]).ToString(), TextStyle(fBold, 19, TextAnchor.MiddleCenter, cMuted));
                if (can && GUI.Button(colR, GUIContent.none, GUIStyle.none))
                {
                    int knocked = 0; foreach (int d in g.foe[c]) if (d == g.roll) knocked++;
                    g.Place(c);
                    Sfx.I.Play(knocked > 0 ? "hammer" : "ui", knocked > 0 ? 0.5f : 0.4f, knocked > 0 ? 1.3f : 1.6f);
                    if (knocked > 0) Haptics.Buzz();
                }
            }
            Label(R(60, my + 3 * (cell + 6) + 28, VW - 120, 30), "You  <b>" + DiceGame.Score(g.me) + "</b>", TextStyle(fBold, 22, TextAnchor.MiddleCenter, cBlue));

            if (g.over)
            {
                int res = g.Result;
                string lbl = res > 0 ? "Take " + Num.F(g.stake * 2) + " gold" : res == 0 ? "Take back the stake" : "Leave the table";
                if (Btn(R(VW / 2 - 200, y + h - 104, 400, 84), lbl, res >= 0 ? sBtnG : sBtnDark))
                {
                    if (res > 0) { Sim.AddGold(S, g.stake * 2); S.diceWins++; Sfx.I.Play("coins", 0.7f); Rank.Add(S, 10); }
                    else if (res == 0) Sim.AddGold(S, g.stake);
                    dice = null;
                    S.Save();
                }
            }
            else if (Btn(R(VW - 210, y + h - 92, 150, 64), "Fold", sBtnOff)) { Toast(g.opponent + " pockets the stake."); dice = null; S.Save(); }
        }

        // ------------------------------------------------------------------ personal quests
        float PersonalSection(float y)
        {
            var ready = new List<Hero>();
            foreach (var h in S.heroes) if (Personal.Available(h) && h.Home) ready.Add(h);
            if (ready.Count == 0) return y;
            y = Section(y + 4, "Personal quests", "a hero's own story");
            foreach (var h in ready)
            {
                var q = Personal.Def(S, h);
                Card("pq" + h.id, y, "_", "<color=#FFB347>" + Personal.Name(h) + "</color>  ·  " + Personal.StepName(h) + "  <color=#C9B79A>(" + (h.personal + 1) + "/3)</color>",
                    new[] { Personal.StepBlurb(h), Num.Dur(q.seconds) + "  ·  power <b>" + Num.F(q.power) + "</b>  ·  " + h.first + " must go" + (h.personal == 2 ? "  ·  <color=#FFB347>legendary heirloom</color>" : "") }, 190, out float ch, null, null, 96);
                Portrait(h, L(16, y + 14, 70, 70));
                if (Btn(RightBtn(y, ch), "View")) OpenQuest(6, h.id);
                y += ch + 10;
            }
            return y;
        }

        void Portrait(Hero h, Rect r)
        {
            if (h == null) return;
            GUI.DrawTexture(r, Portraits.Get(h), ScaleMode.ScaleToFit, true);
            float s = r.width * 0.42f;
            Icon(ClassIcon(h.cls), new Rect(r.xMax - s * 0.8f, r.yMax - s * 0.8f, s, s));
        }

        // ------------------------------------------------------------------ mentors
        float RetireRow(float y, Hero h)
        {
            if (S.mentors.Count >= Mentors.Max) return y;
            if (h.level < Mentors.MinLevel)
            {
                y += Txt(10, y, LW - 20, "<color=#C9B79A>At level " + Mentors.MinLevel + ", " + h.first + " can retire and stay on as a mentor.</color>", sSmall) + 12;
                return y;
            }
            Card("retire", y, "trophy", "Retire as a mentor", new[] { h.first + " hangs up their gear and teaches the others: <b>+4% XP</b> for every quest, and <b>+3% power</b> for every " + ClassInfo.Name(h.cls).ToLower() + ". Gear goes to the stash." }, 190, out float ch);
            bool sure = confirmRetire == h.id;
            if (Btn(RightBtn(y, ch), sure ? "Sure?" : "Retire", sure ? sBtnR : sBtnDark) && h.Home)
            {
                if (sure)
                {
                    string n = h.Name;
                    if (Mentors.Retire(S, h)) { Toast(n + " retires and becomes a mentor."); Sfx.I.Play("win", 0.5f); screen = Screen2.Heroes; S.Save(); }
                    confirmRetire = -1;
                }
                else confirmRetire = h.id;
            }
            return y + ch + 10;
        }

        float MentorsSection(float y)
        {
            if (S.mentors.Count == 0) return y;
            y = Section(y + 6, "Mentors", S.mentors.Count + "/" + Mentors.Max + " · +" + Mathf.RoundToInt(Mentors.Xp(S) * 100) + "% XP on quests");
            var lines = new List<string>();
            foreach (var m in S.mentors) lines.Add("<b>" + m.name + "</b>  <color=#C9B79A>retired " + m.cls.ToLower() + ", level " + m.level + "</color>");
            Card("mentors", y, "trophy", "By the fire, telling stories", lines.ToArray(), 10, out float h);
            return y + h + 10;
        }

        // ------------------------------------------------------------------ tavern name
        float NameSection(float y)
        {
            y = Section(y + 6, "Your tavern", "name, sign and emblem");
            if (!renaming)
            {
                Card("tname", y, "tavern", S.tavernName, new[] { "Sign: " + Sign.Emblem[S.emblem].ToLower() + " on " + new[] { "oak", "wine red", "teal", "navy", "green" }[S.signColor] }, 180, out float h);
                if (Btn(RightBtn(y, h, 170, 66), "Rename", sBtnDark)) { renaming = true; tavEdit = S.tavernName; }
                y += h + 10;
            }
            else
            {
                GUI.Box(L(4, y, LW - 8, 160), GUIContent.none, sCard);
                var st = TextStyle(fBold, 28, TextAnchor.MiddleLeft, cCream);
                GUI.SetNextControlName("tname");
                tavEdit = GUI.TextField(L(20, y + 16, LW - 40, 60), tavEdit, 28, st);
                float bw = (LW - 8 - 10 - 32) / 2;
                if (Btn(L(20, y + 86, bw, 60), "Cancel", sBtnOff)) renaming = false;
                if (Btn(L(30 + bw, y + 86, bw, 60), "Save", sBtnG))
                {
                    var n = tavEdit.Trim();
                    if (n.Length > 0) { S.tavernName = n; S.Save(); view.RefreshSign(); lbDirty = true; Toast("Welcome to " + n + "!"); }
                    renaming = false;
                }
                y += 170;
            }
            float cw = (LW - 8 - 4 * 10) / 5f;
            for (int i = 0; i < Sign.Board.Length; i++)
            {
                var r = L(4 + i * (cw + 10), y, cw, 56);
                GUI.Box(r, GUIContent.none, i == S.signColor ? sTagHi : sCard);
                var old = GUI.color; GUI.color = Sign.Board[i];
                GUI.DrawTexture(new Rect(r.x + 10 * ui, r.y + 10 * ui, r.width - 20 * ui, r.height - 20 * ui), Pip(), ScaleMode.StretchToFill);
                GUI.color = old;
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { S.signColor = i; S.Save(); view.RefreshSign(); Sfx.I.Play("ui", 0.4f); }
            }
            y += 66;
            for (int i = 0; i < Sign.Emblem.Length; i++)
                if (Btn(L(4 + i * (cw + 10), y, cw, 56), Sign.Emblem[i], i == S.emblem ? sBtn : sBtnDark)) { S.emblem = i; S.Save(); view.RefreshSign(); Sfx.I.Play("ui", 0.4f); }
            return y + 68;
        }
    
        // ------------------------------------------------------------------ training yard
        float YardSection(float y)
        {
            y = Section(y + 6, "Training Yard", S.yard > 0 ? "heroes rest " + Mathf.RoundToInt((Yard.RestMul(S) - 1) * 100) + "% faster · recruits +" + Yard.RecruitBonus(S) + " levels" : "train your heroes");
            y = UpgradeCard("yard", y, "dummy", S.yard <= 0 ? "Build the Training Yard" : "Training Yard  ·  Lv " + S.yard + "/" + Yard.MaxLevel,
                S.yard <= 0 ? "Dummies, targets and a sparring ring. Heroes at home gain XP faster, recruits arrive stronger, and heroes can spar (hero page)."
                            : "+25% rest XP and +2 recruit levels per level. Sparring gives more XP.",
                S.yard < Yard.MaxLevel ? "Rest XP ×" + (1 + 0.25f * (S.yard + 1)).ToString("0.00") : null,
                Yard.Cost(S), S.yard >= Yard.MaxLevel, () => Yard.Build(S), S.yard <= 0 ? "The training yard is open!" : null);
            return y;
        }

        float SparRow(float y, Hero h)
        {
            if (S.yard <= 0) return y;
            bool maxed = h.level >= Sim.MaxLevel(S);
            bool can = Yard.CanSpar(S, h) && S.gold >= Yard.SparCost(S);
            string state = maxed ? "Max level for this region." : !h.Home ? h.first + " isn't home." : Clock.Now < h.sparAt ? "Resting after sparring: " + Num.Time(h.sparAt - Clock.Now) : "+" + Num.F(Yard.SparXp(S, h)) + " XP · once an hour";
            Card("spar", y, "dummy", "Spar in the yard", new[] { state }, 196, out float ch);
            if (PriceBtn(RightBtn(y, ch, 186, 66), Yard.SparCost(S), can))
            {
                int up = Yard.Spar(S, h);
                if (up >= 0) { Toast(up > 0 ? h.first + " sparred hard and reached level " + h.level + "!" : h.first + " sparred: +" + Yard.SparXp(S, h) + " XP"); Sfx.I.Play("hammer", 0.5f, 1.2f); S.Save(); }
            }
            return y + ch + 10;
        }

        // ------------------------------------------------------------------ caravans
        Hero EscortFor()
        {
            Hero best = null;
            foreach (var h in S.heroes) if (h.Home && (best == null || h.level < best.level)) best = h;
            return best;
        }

        float CaravanSection(float y)
        {
            y = Section(y + 6, "Trade Caravans", S.wagons > 0 ? S.caravans.Count + "/" + Caravans.Wagons(S) + " wagons on the road" : "trade with far markets");
            y = UpgradeCard("wagons", y, "wagon", S.wagons <= 0 ? "Build a Caravan Yard" : "Caravan Yard  ·  " + S.wagons + "/" + Caravans.MaxLevel + " wagons",
                S.wagons <= 0 ? "Load a wagon with gold and goods and send it to a far market. It comes back with more gold, scrap and sometimes rare wares. Beware of bandits."
                              : "One more wagon per level: run several routes at once.",
                S.wagons < Caravans.MaxLevel ? (S.wagons == 0 ? "1 wagon" : (S.wagons + 1) + " wagons") : null,
                Caravans.Cost(S), S.wagons >= Caravans.MaxLevel, () => Caravans.Build(S), S.wagons <= 0 ? "The first wagon is ready!" : null);
            if (S.wagons <= 0) return y;
            foreach (var c in S.caravans)
            {
                float p = (float)((Clock.Now - c.start) / System.Math.Max(1, c.end - c.start));
                var esc = c.escort != 0 ? S.HeroById(c.escort) : null;
                Card("car" + c.seed, y, "wagon", "On the road to the " + Caravans.Route[c.route].ToLower(), new[]
                {
                    "Back in " + Num.Time(c.end - Clock.Now) + (esc != null ? " · guarded by <b>" + esc.first + "</b>" : " · no guard"),
                    BAR,
                }, 10, out float ch);
                Bar(L(84, Slot("car" + c.seed, 0), LW - 120, 14), p, cGold);
                y += ch + 8;
            }
            var guard = EscortFor();
            for (int r = 0; r < Caravans.Route.Length; r++)
            {
                if (!Caravans.RouteOpen(S, r) || S.caravans.Exists(c => c.route == r)) continue;
                double inv = Caravans.Invest(S, r);
                bool can = Caravans.Free(S) && S.gold >= inv;
                Card("route" + r, y, "wagon", Caravans.Route[r], new[]
                {
                    Caravans.Goods[r] + " · " + Num.Dur((int)Caravans.Seconds(r)),
                    "Invest <color=#FFD36B>" + Num.F(inv) + "</color> → about <color=#9BE07A>" + Num.F(Caravans.Return(S, r)) + "</color> · bandits " + Mathf.RoundToInt(Caravans.RiskOf(S, r, false) * 100) + "% (" + Mathf.RoundToInt(Caravans.RiskOf(S, r, true) * 100) + "% guarded)",
                    Gap(64),
                }, 10, out float ch);
                float gy = Slot("route" + r, 0);
                float bw = (LW - 120 - 10) / 2;
                if (Btn(L(84, gy, bw, 58), "Send", can ? sBtn : sBtnOff) && can) { if (Caravans.Send(S, r, null)) { Toast("The wagon rolls out to the " + Caravans.Route[r].ToLower() + "."); view.SendWagon(); Sfx.I.Play("door", 0.6f); S.Save(); } }
                bool cg = can && guard != null;
                if (Btn(L(94 + bw, gy, bw, 58), guard != null ? "Send + " + guard.first + " guards" : "No guard home", cg ? sBtnG : sBtnOff) && cg)
                    if (Caravans.Send(S, r, guard)) { Toast(guard.first + " guards the wagon to the " + Caravans.Route[r].ToLower() + "."); view.SendWagon(); Sfx.I.Play("door", 0.6f); S.Save(); }
                y += ch + 8;
            }
            if (!Caravans.Free(S)) y += Txt(10, y, LW - 20, "<color=#C9B79A>All wagons are on the road.</color>", sSmall) + 8;
            return y;
        }

        // ------------------------------------------------------------------ bestiary
        float BestiaryTab(float y)
        {
            int seen = 0, studied = 0, mastered = 0, total = 0;
            for (int r = 0; r < Regions.All.Length; r++) { seen += Bestiary.Count(S, r, 1); studied += Bestiary.Count(S, r, Bestiary.Studied); mastered += Bestiary.Count(S, r, Bestiary.Mastered); total += Regions.All[r].quests.Length; }
            Card("beast_sum", y, "beast", "Bestiary  ·  " + seen + "/" + total, new[]
            {
                "Beat a quest to record what you fought. <b>Studied</b> (" + Bestiary.Studied + " wins): +0.5% quest gold each. <b>Mastered</b> (" + Bestiary.Mastered + " wins): +10% power against it. A full page: +3% power on every quest.",
                "Studied " + studied + " · mastered " + mastered + " · gold +" + Mathf.RoundToInt(Bestiary.Gold(S) * 1000) / 10f + "%",
            }, 10, out float h);
            y += h + 10;
            for (int r = 0; r < Regions.All.Length; r++)
            {
                var reg = Regions.All[r];
                int n = Bestiary.Count(S, r, 1);
                y = Section(y + 4, reg.name, n + "/10" + (Bestiary.PageDone(S, r) ? " · page complete" : ""));
                if (Bestiary.PageDone(S, r) && !Bestiary.PageClaimed(S, r))
                {
                    if (Btn(L(4, y, LW - 8, 66), "Claim the page reward", sBtnG)) { string got = Bestiary.ClaimPage(S, r); if (got != null) { Toast("Bestiary page: " + got); Sfx.I.Play("chest", 0.7f); S.Save(); } }
                    y += 76;
                }
                foreach (var q in reg.quests)
                {
                    int k = Bestiary.Kills(S, q.id);
                    string tier = Bestiary.Tier(k);
                    string col = k >= Bestiary.Mastered ? "#FFB347" : k >= Bestiary.Studied ? "#9BE07A" : k > 0 ? "#F5E9D3" : "#7A6E62";
                    string line = k > 0 ? "<color=" + col + "><b>" + q.name + "</b></color>  <color=#C9B79A>" + tier + " · " + k + " won</color>" : "<color=#7A6E62>???  ·  not met yet</color>";
                    y += Txt(14, y, LW - 28, line, sSmall) + 2;
                    if (k > 0) y += Txt(30, y, LW - 44, "<i>" + q.blurb + "</i>", sTiny) + 6; else y += 4;
                }
            }
            return y;
        }

        // ------------------------------------------------------------------ weddings
        float WeddingRow(float y, Hero h, Bond b, Hero other)
        {
            if (!Weddings.CanWed(S, b)) return y;
            double c = Weddings.Cost(S);
            bool can = h.Home && other.Home && S.gold >= c;
            Card("wed" + other.id, y, "rings", "A wedding for " + h.first + " & " + other.first + "?", new[]
            {
                "They're inseparable. Throw them a wedding: married heroes give +15% party power and -30% death risk when they quest together, and the feast doubles income for an hour.",
                !h.Home || !other.Home ? "<color=#FF9A6B>Both must be at home.</color>" : null,
            }, 196, out float ch);
            if (PriceBtn(RightBtn(y, ch, 186, 66), c, can) && Weddings.Wed(S, b))
            {
                Toast("Wedding bells! " + h.first + " & " + other.first + " are married. Income ×2 for an hour!");
                Sfx.I.Play("bell", 0.8f); Sfx.I.Play("win", 0.5f);
                view.Celebrate();
                S.Save();
            }
            return y + ch + 10;
        }

        float AutoAllButton(float y)
        {
            if (Btn(L(4, y, LW - 8, 66), "Auto-equip all heroes", sBtnG))
            {
                int n = Gear.AutoEquipAll(S);
                Toast(n > 0 ? "Gear shared out, strongest heroes first: " + n + " item" + (n == 1 ? "" : "s") + " and horses equipped." : "Everyone already wears the best gear in the stash.");
                Sfx.I.Play("hammer", 0.4f); S.Save();
            }
            return y + 76;
        }
}
}
