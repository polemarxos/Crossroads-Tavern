using UnityEngine;

namespace GolemForge
{
    /// <summary>All screens and the HUD (IMGUI, drawn on a 720-wide virtual canvas).</summary>
    public partial class Game
    {
        float ui = 1f;
        float VW => Screen.width / ui;
        float VH => Screen.height / ui;
        float TopInset => Mathf.Max(0f, (Screen.height - Screen.safeArea.yMax) / ui);
        float BottomInset => Mathf.Max(0f, Screen.safeArea.yMin / ui);

        GUIStyle sHuge, sBig, sMid, sText, sSmall, sTiny, sBtn, sBtnOff, sBtnAlt, sPanel, sLeft;
        Texture2D tWhite, tRound, tPanel, tBtn, tBtnHover, tBtnDown, tBtnOff, tBtnAlt;
        float stylesFor = -1f;

        static readonly Color Gold = new Color(1f, 0.89f, 0.48f);

        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);
        int F(float px) => Mathf.Max(8, Mathf.RoundToInt(px * ui));

        static Texture2D Rounded(Color c, int size = 48, int rad = 16, bool bevel = true)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (size - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (size - rad)));
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    float shade = bevel ? (y < 6 ? 0.72f : (y > size - 6 ? 1.12f : 1f)) : 1f;
                    px[y * size + x] = new Color(Mathf.Min(1, c.r * shade), Mathf.Min(1, c.g * shade), Mathf.Min(1, c.b * shade), c.a * a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        void BuildStyles()
        {
            ui = Mathf.Min(Screen.width / 720f, Screen.height / 1280f);
            if (Mathf.Approximately(stylesFor, ui) && sText != null) return;
            stylesFor = ui;
            if (tWhite == null)
            {
                tWhite = new Texture2D(1, 1); tWhite.SetPixel(0, 0, Color.white); tWhite.Apply();
                tRound = Rounded(Color.white, 32, 10, false);
                tPanel = Rounded(new Color(0.13f, 0.11f, 0.10f, 0.93f), 48, 18, false);
                tBtn = Rounded(Pal.H("D9661E"));
                tBtnHover = Rounded(Pal.H("E8762A"));
                tBtnDown = Rounded(Pal.H("B8521A"));
                tBtnOff = Rounded(Pal.H("55504B"));
                tBtnAlt = Rounded(Pal.H("4A5568"));
            }
            var border = new RectOffset(16, 16, 16, 16);
            sText = new GUIStyle(GUI.skin.label) { fontSize = F(28), wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
            sText.normal.textColor = Color.white;
            sLeft = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft };
            sSmall = new GUIStyle(sText) { fontSize = F(23) };
            sTiny = new GUIStyle(sText) { fontSize = F(19) };
            sMid = new GUIStyle(sText) { fontSize = F(40), fontStyle = FontStyle.Bold };
            sBig = new GUIStyle(sText) { fontSize = F(70), fontStyle = FontStyle.Bold };
            sHuge = new GUIStyle(sText) { fontSize = F(108), fontStyle = FontStyle.Bold };
            sPanel = new GUIStyle { border = new RectOffset(18, 18, 18, 18) };
            sPanel.normal.background = tPanel;
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = F(32), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = border, wordWrap = true, richText = true };
            sBtn.normal.background = tBtn; sBtn.hover.background = tBtnHover; sBtn.active.background = tBtnDown; sBtn.focused.background = tBtn;
            sBtn.normal.textColor = sBtn.hover.textColor = sBtn.active.textColor = sBtn.focused.textColor = Color.white;
            sBtnOff = new GUIStyle(sBtn);
            sBtnOff.normal.background = sBtnOff.hover.background = sBtnOff.active.background = sBtnOff.focused.background = tBtnOff;
            sBtnOff.normal.textColor = sBtnOff.hover.textColor = sBtnOff.active.textColor = new Color(0.8f, 0.8f, 0.8f);
            sBtnAlt = new GUIStyle(sBtn);
            sBtnAlt.normal.background = sBtnAlt.focused.background = tBtnAlt;
            sBtnAlt.hover.background = Rounded(Pal.H("566378"));
        }

        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            string plain = s.IndexOf('<') < 0 ? s : System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
            st.normal.textColor = new Color(0, 0, 0, 0.6f);
            float o = Mathf.Max(1f, 1.6f * ui);
            GUI.Label(new Rect(r.x - o, r.y, r.width, r.height), plain, st);
            GUI.Label(new Rect(r.x + o, r.y, r.width, r.height), plain, st);
            GUI.Label(new Rect(r.x, r.y - o, r.width, r.height), plain, st);
            GUI.Label(new Rect(r.x, r.y + o + 1.5f * ui, r.width, r.height), plain, st);
            st.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        bool Btn(Rect r, string s, GUIStyle st = null)
        {
            if (GUI.Button(r, s, st ?? sBtn)) { Sfx.I.Play("ui", 0.5f); return true; }
            return false;
        }

        void Box(Rect r, Color c, bool round = true)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, round ? tRound : tWhite);
            GUI.color = old;
        }

        void Panel(Rect r) => GUI.Box(r, GUIContent.none, sPanel);

        void Dim(float a)
        {
            var old = GUI.color;
            GUI.color = new Color(0.05f, 0.04f, 0.06f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tWhite);
            GUI.color = old;
        }

        Vector2 ToGui(Vector3 world, out bool visible)
        {
            var p = cam.WorldToScreenPoint(world);
            visible = p.z > 0f;
            return new Vector2(p.x / ui, (Screen.height - p.y) / ui);
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        void OnGUI()
        {
            BuildStyles();
            if (state == State.Play || state == State.Paused || state == State.Blessing || state == State.Over) DrawWorldUI();
            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Tree: DrawTree(); break;
                case State.Settings: DrawSettings(); break;
                case State.Help: DrawHelp(); break;
                case State.Play: DrawHud(); break;
                case State.Paused: DrawHud(); DrawPaused(); break;
                case State.Blessing: DrawHud(); DrawBlessing(); break;
                case State.Over: DrawOver(); break;
            }
        }

        // ---------------- in-world UI: HP bars and floating text ----------------

        void DrawWorldUI()
        {
            foreach (var u in battle.golems) HpBar(u);
            foreach (var u in battle.enemies) HpBar(u);
            foreach (var t in fx.texts)
            {
                var p = ToGui(t.pos, out bool vis);
                if (!vis) continue;
                float a = Mathf.Clamp01(t.life / (t.max * 0.4f));
                var st = new GUIStyle(sSmall) { fontStyle = FontStyle.Bold, fontSize = F(26 * t.size), wordWrap = false };
                var c = t.c; c.a = a;
                Label(R(p.x - 200, p.y - 20, 400, 40), t.s, st, c);
            }
        }

        void HpBar(Unit u)
        {
            if (!u.Alive) return;
            float h = (u.golem ? 1.9f : (u.kind == EnemyKind.SlagKing ? 3.4f : (u.kind == EnemyKind.Swarmling ? 0.9f : 1.6f))) * u.scale;
            var p = ToGui(u.pos + Vector3.up * h, out bool vis);
            if (!vis) return;
            bool boss = !u.golem && u.kind == EnemyKind.SlagKing;
            float w = boss ? 120f : (u.golem ? 54f : 40f) * Mathf.Max(1f, u.scale * 0.8f);
            float k = Mathf.Clamp01(u.hp / u.maxHp);
            if (!boss && k >= 0.999f && !u.golem) return;
            var bg = R(p.x - w * 0.5f, p.y, w, boss ? 12 : 8);
            Box(bg, new Color(0, 0, 0, 0.6f), false);
            var fg = new Rect(bg.x + ui, bg.y + ui, (bg.width - 2 * ui) * k, bg.height - 2 * ui);
            Color c = u.golem ? Color.Lerp(Pal.H("FF5252"), Pal.H("7CFC6A"), k) : Pal.H(boss ? "FF7A1A" : "E04848");
            Box(fg, c, false);
            if (u.golem && u.elite) Label(R(p.x - 40, p.y - 26, 80, 24), "★", sTiny, Gold);
        }

        // ---------------- HUD ----------------

        void DrawHud()
        {
            float top = TopInset + 14f;
            // wave
            Panel(R(16, top, 230, 104));
            Label(R(16, top + 6, 230, 50), "WAVE " + wave + "<size=" + F(24) + ">/" + Waves.Total + "</size>", sMid, Gold);
            int left = battle.LivingEnemies() + spawnQueue.Count;
            Label(R(16, top + 56, 230, 36), left + " enemies left", sSmall, new Color(0.85f, 0.85f, 0.85f));

            // cores
            Panel(R(262, top, 196, 104));
            Label(R(262, top + 4, 196, 34), "FORGE CORES", sTiny, new Color(0.8f, 0.8f, 0.8f));
            float cw = Mathf.Min(34f, 160f / Mathf.Max(1, maxCores) - 6f);
            float cx = 262 + 98 - (maxCores * (cw + 6) - 6) * 0.5f;
            for (int i = 0; i < maxCores; i++)
                Box(R(cx + i * (cw + 6), top + 46, cw, cw + 10), i < cores ? Pal.H("FF8A2B") : new Color(0.3f, 0.28f, 0.27f));

            // golems on the field
            Panel(R(474, top, 130, 104));
            Label(R(474, top + 4, 130, 34), "GOLEMS", sTiny, new Color(0.8f, 0.8f, 0.8f));
            Label(R(474, top + 38, 130, 56), battle.LivingGolems() + "<size=" + F(24) + ">/" + golemCap + "</size>", sMid);

            if (Btn(R(VW - 104, top, 88, 104), "II", sBtnAlt) && state == State.Play) { state = State.Paused; CancelDrag(); }

            DrawForgeBar();

            // wave banner
            if (phase == Phase.Intro && state == State.Play)
            {
                var p = ToGui(new Vector3(0, 1.5f, (LaneStart + LaneEnd) * 0.5f), out _);
                float a = Mathf.Clamp01(phaseT * 2f);
                bool boss = wave == Waves.Total;
                Label(R(0, p.y - 80, VW, 110), boss ? "FINAL WAVE" : "WAVE " + wave, sBig, new Color(1f, 0.89f, 0.48f, a));
                string sub = boss ? "The Slag King rises" : (wave % 3 == 0 ? "Survive for a blessing" : spawnQueue.Count + " enemies incoming");
                Label(R(0, p.y + 20, VW, 44), sub, sText, new Color(1, 1, 1, a));
            }

            // hints for new players
            if (hintT > 0f) hintT -= Time.deltaTime;
            if (state == State.Play && (Save.Runs <= 2 && wave <= 2 || hintT > 0f))
            {
                string h;
                if (hintT > 0f) h = "No shape here. Line up 3 runes of one element, then tap them.";
                else if (summons == 0 && forge.AnyShape()) h = "Glowing runes form a shape: <b>tap one to summon a golem!</b>";
                else if (merges == 0) h = "Drag a rune onto an identical rune to <b>merge</b> it into a stronger tier.";
                else if (summons == 0) h = "Drag runes of one element into a line of 3 (or an L, T, square or cross).";
                else h = "Bigger shapes and higher tiers make stronger golems.";
                Label(R(30, VH - BottomInset - 92, VW - 60, 80), h, sSmall, new Color(1f, 0.95f, 0.85f));
            }
        }

        /// <summary>Next runes and the forge heat bar, drawn just above the grid.</summary>
        void DrawForgeBar()
        {
            float half = forge.N * Cell * 0.5f;
            var a = ToGui(new Vector3(-half, 0.3f, forge.centerZ + half + 0.15f), out _);
            var b = ToGui(new Vector3(half, 0.3f, forge.centerZ + half + 0.15f), out _);
            float y = a.y - 62f;
            float x0 = a.x, x1 = b.x;

            int n = PreviewCount;
            Label(R(x0, y, 80, 52), "NEXT", sTiny, new Color(0.85f, 0.85f, 0.85f));
            for (int i = 0; i < n && i < upcoming.Count; i++)
            {
                var r = upcoming[i];
                float s = i == 0 ? 46f : 36f;
                var rr = R(x0 + 76 + i * 54, y + (52 - s) * 0.5f, s, s);
                Box(rr, Color.Lerp(Elems.Col[(int)r.e], Color.black, 0.15f));
                Label(rr, r.tier > 1 ? "II" : "I", new GUIStyle(sTiny) { fontStyle = FontStyle.Bold }, Color.white);
            }

            // heat = how full the grid is
            float cells = forge.N * forge.N;
            float heat = forge.Filled() / cells;
            float bx = x0 + 76 + n * 54 + 12, bw = Mathf.Max(60f, x1 - bx);
            Label(R(bx, y - 4, bw, 26), overheatT > 0f ? "OVERHEAT " + overheatT.ToString("0.0") + "s" : "HEAT", sTiny, overheatT > 0f ? Pal.H("FF6A4D") : new Color(0.85f, 0.85f, 0.85f));
            var bar = R(bx, y + 26, bw, 16);
            Box(bar, new Color(0, 0, 0, 0.55f));
            Color hc = overheatT > 0f ? Pal.H("FF3D2E") : Color.Lerp(Pal.H("FFB74D"), Pal.H("FF3D2E"), Mathf.InverseLerp(0.6f, 1f, heat));
            float fill = overheatT > 0f ? overheatT / 5f : heat;
            if (fill > 0.01f) Box(new Rect(bar.x + 2 * ui, bar.y + 2 * ui, (bar.width - 4 * ui) * fill, bar.height - 4 * ui), hc);

            if (overheatT > 0f)
            {
                var c = ToGui(new Vector3(0, 0.3f, forge.centerZ), out _);
                float pulse = 0.6f + 0.4f * Mathf.Sin(time * 10f);
                Label(R(0, c.y - 40, VW, 80), "OVERHEAT", sBig, new Color(1f, 0.35f, 0.2f, pulse));
                Label(R(0, c.y + 34, VW, 40), "Merge runes to cool the forge", sSmall);
            }
        }

        // ---------------- screens ----------------

        void DrawTitle()
        {
            Dim(0.35f);
            float top = TopInset + 120f;
            Label(R(0, top, VW, 130), "GOLEM", sHuge, Gold);
            Label(R(0, top + 110, VW, 130), "FORGE", sHuge, Pal.H("FF8A2B"));
            Label(R(0, top + 240, VW, 44), GameInfo.Tagline, sText, new Color(0.92f, 0.9f, 0.85f));

            float bw = 440, x = (VW - bw) * 0.5f, y = VH * 0.5f + 20f;
            if (Btn(R(x, y, bw, 104), "PLAY")) StartRun();
            y += 124;
            if (Btn(R(x, y, bw, 88), "Forge Tree  <size=" + F(24) + ">◆ " + Save.Shards + "</size>", sBtnAlt)) state = State.Tree;
            y += 104;
            if (Btn(R(x, y, bw * 0.5f - 8, 80), "How to play", sBtnAlt)) { afterHelp = State.Title; state = State.Help; }
            if (Btn(R(x + bw * 0.5f + 8, y, bw * 0.5f - 8, 80), "Settings", sBtnAlt)) state = State.Settings;

            string stats = "Best wave " + Save.BestWave + "/" + Waves.Total + "   ·   Victories " + Save.Wins;
            Label(R(0, VH - BottomInset - 70, VW, 40), stats, sSmall, new Color(0.8f, 0.8f, 0.8f));
        }


        void DrawTree()
        {
            Dim(0.75f);
            float top = TopInset + 30f;
            Label(R(0, top, VW, 80), "FORGE TREE", sBig, Gold);
            Label(R(0, top + 78, VW, 44), "◆ " + Save.Shards + " shards", sMid, Pal.H("9FE0FF"));

            float y = top + 150, h = 150, x = 30, w = VW - 60;
            for (int i = 0; i < Upgrades.Count; i++)
            {
                int lvl = Save.Up(i), max = Upgrades.Max(i);
                Panel(R(x, y, w, h - 14));
                Label(R(x + 24, y + 8, w - 250, 50), "<b>" + Upgrades.Names[i] + "</b>", new GUIStyle(sLeft) { fontSize = F(30) }, Gold);
                Label(R(x + 24, y + 54, w - 250, 70), Upgrades.Desc[i], new GUIStyle(sLeft) { fontSize = F(22) }, new Color(0.88f, 0.88f, 0.88f));
                for (int k = 0; k < max; k++)
                    Box(R(x + w - 220 + k * 30, y + 16, 22, 22), k < lvl ? Pal.H("FF8A2B") : new Color(0.3f, 0.28f, 0.27f));
                var br = R(x + w - 222, y + 50, 200, 70);
                if (lvl >= max) GUI.Label(br, "MAXED", new GUIStyle(sBtnOff) { fontSize = F(26) });
                else
                {
                    int cost = Upgrades.Cost[i][lvl];
                    bool can = Save.Shards >= cost;
                    if (Btn(br, "◆ " + cost, can ? sBtn : sBtnOff) && can)
                    {
                        Save.Shards -= cost;
                        Save.SetUp(i, lvl + 1);
                        Sfx.I.Play("merge", 0.7f, 1.1f);
                        if (i == Upgrades.Grid) { BuildWorld(); FitCamera(); }
                    }
                }
                y += h;
            }
            if (Btn(R((VW - 300) * 0.5f, Mathf.Min(y + 10, VH - BottomInset - 110), 300, 90), "Back", sBtnAlt)) state = State.Title;
        }

        void DrawSettings()
        {
            Dim(0.75f);
            float top = TopInset + 60f;
            Label(R(0, top, VW, 80), "SETTINGS", sBig, Gold);
            float bw = 460, x = (VW - bw) * 0.5f, y = top + 160;
            if (Btn(R(x, y, bw, 90), "Sound: " + (Save.Sound ? "On" : "Off"), Save.Sound ? sBtn : sBtnOff)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
            y += 110;
            if (Btn(R(x, y, bw, 90), "Vibration: " + (Save.Vibrate ? "On" : "Off"), Save.Vibrate ? sBtn : sBtnOff)) Save.Vibrate = !Save.Vibrate;
            y += 110;
            if (Btn(R(x, y, bw, 90), "Shadows: " + (Save.Shadows ? "On" : "Off"), Save.Shadows ? sBtn : sBtnOff)) { Save.Shadows = !Save.Shadows; ApplyShadows(); }
            y += 140;
            if (Btn(R(x, y, bw, 90), "Back", sBtnAlt)) state = State.Title;
            Label(R(0, VH - BottomInset - 60, VW, 40), GameInfo.Name + " v" + Application.version, sTiny, new Color(0.6f, 0.6f, 0.6f));
        }


        void DrawHelp()
        {
            Dim(0.8f);
            float top = TopInset + 30f;
            Label(R(0, top, VW, 80), "HOW TO PLAY", sBig, Gold);
            var st = new GUIStyle(sLeft) { fontSize = F(25), alignment = TextAnchor.UpperLeft };
            string e0 = Hex(Elems.Col[0]), e1 = Hex(Elems.Col[1]), e2 = Hex(Elems.Col[2]), e3 = Hex(Elems.Col[3]);
            string txt =
                "<b>1. Merge.</b> Runes drop onto the forge grid. Drag a rune onto an <b>identical</b> rune (same element, same tier) to merge them into a stronger tier, up to tier 4.\n\n" +
                "<b>2. Make a shape.</b> Arrange runes of one element into a shape. Complete shapes glow.\n" +
                "   Line of 3 → golem      L → armored golem\n" +
                "   T → golem with a war aura      Square → giant\n" +
                "   Cross → elite golem with a special power\n\n" +
                "<b>3. Tap to summon.</b> Tap a glowing rune and the golem marches out to fight. Higher tiers = stronger golems.\n\n" +
                "<b>Elements</b>\n" +
                "<color=#" + e0 + ">Stone</color>: tank, enemies attack it first\n" +
                "<color=#" + e1 + ">Ember</color>: hits all enemies around the target\n" +
                "<color=#" + e2 + ">Frost</color>: ranged, slows and freezes\n" +
                (Save.MossUnlocked ? "<color=#" + e3 + ">Moss</color>: heals golems nearby\n" : "<color=#" + e3 + ">Moss</color>: unlock it in the Forge Tree\n") +
                "Ember + Frost side by side make <b>Steam</b> (enemies miss). Stone next to Moss gets <b>Overgrowth</b> (regrows).\n\n" +
                "<b>Watch out.</b> A full grid <b>overheats</b>: no summons for 5 s. Enemies that reach the gate break a forge core. Lose all cores and the forge falls. Hexers lock runes in purple cages.\n\n" +
                "Clear 10 waves and beat the Slag King. Earn shards for the Forge Tree.";
            Panel(R(24, top + 100, VW - 48, VH - top - 100 - BottomInset - 140));
            GUI.Label(R(50, top + 120, VW - 100, VH - top - 140 - BottomInset - 140), txt, st);
            string label = afterHelp == State.Play ? "Let's forge!" : "Back";
            if (Btn(R((VW - 340) * 0.5f, VH - BottomInset - 120, 340, 96), label))
            {
                if (afterHelp == State.Play) { afterHelp = State.Title; StartRun(); }
                else state = State.Title;
            }
        }

        void DrawPaused()
        {
            Dim(0.6f);
            float bw = 440, x = (VW - bw) * 0.5f, y = VH * 0.35f;
            Label(R(0, y - 130, VW, 100), "PAUSED", sBig, Gold);
            if (Btn(R(x, y, bw, 100), "Resume")) state = State.Play;
            y += 120;
            if (Btn(R(x, y, bw, 90), "Restart", sBtnAlt)) { EndRunSilently(); StartRun(); }
            y += 110;
            if (Btn(R(x, y, bw, 90), "Give up", sBtnAlt)) QuitRun();
            y += 110;
            if (Btn(R(x, y, bw, 90), Save.Sound ? "Sound: On" : "Sound: Off", Save.Sound ? sBtnAlt : sBtnOff)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
        }

        void EndRunSilently()
        {
            if (!runActive) return;
            runActive = false;
            int cleared = wave - 1;
            Save.Shards += killShards / 2 + cleared * 4;
            if (cleared > Save.BestWave) Save.BestWave = cleared;
        }

        void DrawBlessing()
        {
            Dim(0.7f);
            float top = TopInset + 140f;
            Label(R(0, top, VW, 80), "WAVE " + wave + " CLEARED", sMid, Gold);
            Label(R(0, top + 60, VW, 60), "Choose a blessing", sBig);
            float y = top + 170, w = VW - 80;
            for (int i = 0; i < offer.Count; i++)
            {
                var b = offer[i];
                var r = R(40, y, w, 170);
                if (Btn(r, "", sBtnAlt)) { ChooseBlessing(b); return; }
                Label(R(40, y + 22, w, 56), Blessings.Names[(int)b], new GUIStyle(sMid) { fontSize = F(36) }, Gold);
                Label(R(70, y + 80, w - 60, 70), Blessings.Desc[(int)b], sText);
                y += 196;
            }
        }

        void DrawOver()
        {
            Dim(0.55f);
            float top = TopInset + 150f;
            Label(R(0, top, VW, 120), victory ? "VICTORY!" : "THE FORGE FELL", sBig, victory ? Gold : Pal.H("FF6A4D"));
            Label(R(0, top + 100, VW, 50), victory ? "The Slag King is broken." : "Reached wave " + wave + " of " + Waves.Total, sText);

            Panel(R(80, top + 180, VW - 160, 250));
            Label(R(80, top + 200, VW - 160, 44), "Enemies defeated: " + kills, sText);
            Label(R(80, top + 250, VW - 160, 44), "Golems summoned: " + summons + "    Merges: " + merges, sSmall);
            Label(R(80, top + 310, VW - 160, 70), "◆ +" + shardsAwarded + " shards", sMid, Pal.H("9FE0FF"));
            Label(R(80, top + 375, VW - 160, 40), "Total ◆ " + Save.Shards, sSmall, new Color(0.8f, 0.8f, 0.8f));

            float bw = 440, x = (VW - bw) * 0.5f, y = top + 470;
            if (Btn(R(x, y, bw, 100), "Play again")) StartRun();
            y += 120;
            if (Btn(R(x, y, bw, 88), "Forge Tree", sBtnAlt)) state = State.Tree;
            y += 104;
            if (Btn(R(x, y, bw, 88), "Title", sBtnAlt)) state = State.Title;
        }
    }
}
