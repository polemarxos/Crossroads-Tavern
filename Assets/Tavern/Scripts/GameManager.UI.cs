using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>All screens (IMGUI, laid out on a 720-wide portrait canvas and scaled to the phone).</summary>
    public partial class GameManager
    {
        float ui = 1f, stylesFor = -1f;
        GUIStyle sText, sSmall, sTiny, sMid, sBig, sLeft, sLeftSmall, sRight, sBtn, sBtnSmall, sBtnOff, sBtnSel, sPanel, sCard, sBadge, sNav, sNavSel;
        Texture2D tWhite, tPanel, tCard, tBtn, tBtnDown, tBtnOff, tBtnSel, tRound, tNav, tGold, tParch;

        float VW => UnityEngine.Screen.width / ui;
        float VH => UnityEngine.Screen.height / ui;
        float TopInset => (UnityEngine.Screen.height - UnityEngine.Screen.safeArea.yMax) / ui;
        float BottomInset => UnityEngine.Screen.safeArea.yMin / ui;
        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);
        int F(float px) => Mathf.Max(8, Mathf.RoundToInt(px * ui));

        const float TopH = 132, NavH = 116, ChipH = 78;
        float NavY => VH - NavH - BottomInset;
        float PanelTop => TopInset + TopH + 8;
        float PanelBottom => NavY - (S.active.Count > 0 ? ChipH + 12 : 8);

        // list scrolling (drag anywhere inside a panel)
        float scroll, contentH, viewH;
        bool listDragged;
        Vector2 dragStart;

        static Texture2D Rounded(Color c, int size = 48, int rad = 18, bool shade = true)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (size - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (size - rad)));
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    float s = shade && y < 6 ? 0.78f : 1f;
                    px[y * size + x] = new Color(c.r * s, c.g * s, c.b * s, c.a * a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        void BuildStyles()
        {
            ui = Mathf.Min(UnityEngine.Screen.width / 720f, UnityEngine.Screen.height / 1280f);
            if (Mathf.Approximately(stylesFor, ui) && sText != null) return;
            stylesFor = ui;
            if (tWhite == null)
            {
                tWhite = new Texture2D(1, 1); tWhite.SetPixel(0, 0, Color.white); tWhite.Apply();
                tPanel = Rounded(new Color(0.16f, 0.1f, 0.06f, 0.94f));
                tCard = Rounded(new Color(0.32f, 0.21f, 0.13f, 0.96f));
                tParch = Rounded(Pal.H("EAD9B5"));
                tBtn = Rounded(Pal.H("D9962E"));
                tBtnDown = Rounded(Pal.H("A8701E"));
                tBtnOff = Rounded(new Color(0.36f, 0.32f, 0.28f, 1f));
                tBtnSel = Rounded(Pal.H("4E8F3A"));
                tRound = Rounded(Color.white, 64, 32, false);
                tNav = Rounded(new Color(0.12f, 0.07f, 0.04f, 0.95f), 48, 18, false);
                tGold = Rounded(Pal.H("FFD36B"), 64, 32, false);
            }
            var border = new RectOffset(18, 18, 18, 18);
            sText = new GUIStyle(GUI.skin.label) { fontSize = F(28), wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
            sText.normal.textColor = Color.white;
            sSmall = new GUIStyle(sText) { fontSize = F(23) };
            sTiny = new GUIStyle(sText) { fontSize = F(19) };
            sMid = new GUIStyle(sText) { fontSize = F(38), fontStyle = FontStyle.Bold };
            sBig = new GUIStyle(sText) { fontSize = F(62), fontStyle = FontStyle.Bold };
            sLeft = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft };
            sLeftSmall = new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft };
            sRight = new GUIStyle(sText) { alignment = TextAnchor.MiddleRight };
            sPanel = new GUIStyle { border = border };
            sPanel.normal.background = tPanel;
            sCard = new GUIStyle { border = border };
            sCard.normal.background = tCard;
            sBadge = new GUIStyle(sText) { fontSize = F(26), fontStyle = FontStyle.Bold, border = new RectOffset(30, 30, 30, 30) };
            sBadge.normal.background = tRound;
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = F(30), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = border, wordWrap = true, richText = true };
            sBtn.normal.background = tBtn; sBtn.hover.background = tBtn; sBtn.active.background = tBtnDown; sBtn.focused.background = tBtn;
            sBtn.normal.textColor = sBtn.hover.textColor = sBtn.active.textColor = sBtn.focused.textColor = Color.white;
            sBtnSmall = new GUIStyle(sBtn) { fontSize = F(24) };
            sBtnOff = new GUIStyle(sBtnSmall);
            sBtnOff.normal.background = sBtnOff.hover.background = sBtnOff.active.background = sBtnOff.focused.background = tBtnOff;
            sBtnOff.normal.textColor = sBtnOff.hover.textColor = sBtnOff.active.textColor = new Color(1, 1, 1, 0.6f);
            sBtnSel = new GUIStyle(sBtnSmall);
            sBtnSel.normal.background = sBtnSel.hover.background = sBtnSel.focused.background = tBtnSel;
            sNav = new GUIStyle(sBtnSmall) { fontSize = F(25) };
            sNav.normal.background = sNav.hover.background = sNav.focused.background = tNav;
            sNav.active.background = tBtnDown;
            sNavSel = new GUIStyle(sNav);
            sNavSel.normal.background = sNavSel.hover.background = sNavSel.focused.background = tBtn;
        }

        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
            st.normal.textColor = new Color(0, 0, 0, 0.55f);
            float o = Mathf.Max(1f, 2f * ui);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), plain, st);
            st.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        bool Btn(Rect r, string s, GUIStyle st = null)
        {
            if (GUI.Button(r, s, st ?? sBtn) && !listDragged) { Sfx.I.Play("ui", 0.5f); return true; }
            return false;
        }

        void Bar(Rect r, float t, Color fill)
        {
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(r, tRound);
            GUI.color = fill;
            if (t > 0.01f) GUI.DrawTexture(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(t)), r.height), tRound);
            GUI.color = Color.white;
        }

        void Badge(Rect r, HeroClass c)
        {
            GUI.color = ClassInfo.Col(c);
            GUI.DrawTexture(r, tRound);
            GUI.color = Color.white;
            Label(r, ClassInfo.Letter(c), sBadge);
        }

        void Dim(float a)
        {
            GUI.color = new Color(0.03f, 0.02f, 0.01f, a);
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), tWhite);
            GUI.color = Color.white;
        }

        /// <summary>Points the world view should ignore (HUD, nav and chips).</summary>
        bool BlocksPointer(Vector2 screenPos)
        {
            float y = (UnityEngine.Screen.height - screenPos.y) / ui;
            if (y < TopInset + TopH) return true;
            if (y > PanelBottom) return true;
            return false;
        }

        // ------------------------------------------------------------------ main
        void OnGUI()
        {
            if (S == null) return;
            BuildStyles();
            GUI.depth = 0;

            if (Event.current.type == EventType.MouseDown) listDragged = false;

            if (screen == Screen2.None) WorldLabels();
            Popups();
            TopBar();
            Tutorial();
            Toasts();

            switch (screen)
            {
                case Screen2.Quests: QuestsScreen(); break;
                case Screen2.QuestDetail: QuestDetailScreen(); break;
                case Screen2.Heroes: HeroesScreen(); break;
                case Screen2.Tavern: TavernScreen(); break;
                case Screen2.Room: RoomScreen(); break;
                case Screen2.More: MoreScreen(); break;
            }

            Chips();
            Nav();

            if (confirmSell) SellDialog();
            if (welcome) WelcomeDialog();
            if (reveal != null) RevealDialog();
        }

        void TopBar()
        {
            float y = TopInset;
            GUI.Box(R(-20, -40, VW + 40, y + TopH + 40), GUIContent.none, sPanel);
            var reg = Sim.Reg(S);
            Label(R(24, y + 6, VW - 48, 30), reg.name.ToUpper() + (S.rep > 0 ? "   ·   <color=#FFD36B>★ " + S.rep + " Reputation</color>" : ""), sTiny, new Color(1, 0.9f, 0.75f, 0.85f));
            GUI.color = Pal.H("FFD36B");
            GUI.DrawTexture(R(26, y + 50, 52, 52), tRound);
            GUI.color = Color.white;
            Label(R(26, y + 50, 52, 52), "g", sMid, Pal.H("8A5A10"));
            var big = new GUIStyle(sBig) { alignment = TextAnchor.MiddleLeft, fontSize = F(54) };
            Label(R(92, y + 36, 380, 70), Num.F(S.gold), big, Pal.H("FFE7A3"));
            Label(R(92, y + 94, 380, 30), "+" + Num.F(Sim.Income(S)) + " gold / sec", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft }, new Color(1, 1, 1, 0.8f));
            // right: meals + heroes
            var rs = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight };
            string meals = S.kitchen > 0 ? "Meals <b>" + Mathf.FloorToInt((float)S.meals) + "/" + Sim.MealCap(S) + "</b>" : "<color=#bbbbbb>No kitchen</color>";
            Label(R(VW - 300, y + 44, 276, 34), meals, rs);
            int home = S.heroes.FindAll(h => h.Home).Count;
            Label(R(VW - 300, y + 80, 276, 34), "Heroes <b>" + home + "</b> home / " + S.heroes.Count, rs);
        }

        void Tutorial()
        {
            string t = TutorialText();
            if (t == null || screen != Screen2.None || reveal != null) return;
            float y = TopInset + TopH + 12;
            float pulse = 0.85f + Mathf.Sin(Time.time * 4f) * 0.15f;
            GUI.color = new Color(1, 1, 1, pulse);
            GUI.Box(R(30, y, VW - 60, 84), GUIContent.none, sCard);
            GUI.color = Color.white;
            Label(R(46, y, VW - 92, 84), t, sSmall, Pal.H("FFE7A3"));
        }

        void Toasts()
        {
            float y = TopInset + TopH + (TutorialText() != null && screen == Screen2.None ? 106 : 14);
            if (screen != Screen2.None) y = PanelBottom - 70 * toasts.Count - 10;
            foreach (var t in toasts)
            {
                float a = Mathf.Clamp01(Mathf.Min(t.t * 5f, (4f - t.t) * 2f));
                GUI.color = new Color(1, 1, 1, a);
                GUI.Box(R(50, y, VW - 100, 62), GUIContent.none, sPanel);
                Label(R(64, y, VW - 128, 62), t.text, sSmall, new Color(1f, 0.95f, 0.85f, a));
                GUI.color = Color.white;
                y += 70;
            }
        }

        void Popups()
        {
            foreach (var p in popups)
            {
                Vector2 pos = p.screen;
                if (p.useWorld) { var sp = view.ToScreen(p.world); pos = new Vector2(sp.x / ui, (UnityEngine.Screen.height - sp.y) / ui); }
                float a = Mathf.Clamp01((1.4f - p.t) * 2f);
                var st = new GUIStyle(sMid) { fontSize = F(36) };
                Label(R(pos.x - 160, pos.y - 30 - p.t * 90, 320, 60), p.text, st, new Color(p.col.r, p.col.g, p.col.b, a));
            }
        }

        void WorldLabels()
        {
            if (reveal != null || welcome) return;
            var st = new GUIStyle(sTiny) { fontSize = F(19) };
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                int t = S.rooms[i];
                bool canBuild = t < 0 && (i == 0 || S.rooms[i - 1] >= 0);
                if (t < 0 && !canBuild) continue;
                string txt;
                if (t < 0) txt = "<b>+ Build room</b>\n" + Num.F(Sim.RoomCost(S, i)) + "g";
                else
                {
                    var h = S.InRoom(i);
                    txt = "<b>" + RoomTier.All[t].name + "</b>\n" + (h == null ? "<color=#bbbbbb>vacant</color>" : h.status == 1 ? "<color=#bbbbbb>" + h.first + " (away)</color>" : h.first + " · Lv " + h.level);
                }
                WorldTag(view.RoomLabelPoint(i), txt, st, t < 0 && S.gold >= Sim.RoomCost(S, i));
            }
            WorldTag(view.CommonPoint, "<b>Common Room</b> · Lv " + S.bar, st, false);
            WorldTag(view.KitchenPoint, S.kitchen > 0 ? "<b>Kitchen</b> · Lv " + S.kitchen : "<b>+ Kitchen</b>\n" + Num.F(Sim.KitchenCost(S)) + "g", st, S.kitchen <= 0 && S.gold >= Sim.KitchenCost(S));
            WorldTag(view.CellarPoint, "<b>Cellar</b> · Lv " + S.cellar, st, false);
            bool ret = S.active.Exists(a => Sim.Done(a));
            WorldTag(view.BoardPoint, ret ? "<b>Party back!</b>" : "<b>Quests</b>", st, ret);
        }

        void WorldTag(Vector3 world, string txt, GUIStyle st, bool highlight)
        {
            var sp = view.ToScreen(world);
            if (sp.z < 0) return;
            float x = sp.x / ui, y = (UnityEngine.Screen.height - sp.y) / ui;
            if (y < TopInset + TopH || y > NavY) return;
            bool two = txt.Contains("\n");
            float w = 200, h = two ? 54 : 32;
            GUI.color = highlight ? new Color(1f, 0.85f, 0.4f, 0.75f + 0.25f * Mathf.Sin(Time.time * 5f)) : new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(R(x - w / 2, y - h / 2, w, h), tRound);
            GUI.color = Color.white;
            Label(R(x - w / 2, y - h / 2, w, h), txt, st, highlight ? Pal.H("3A2208") : Color.white);
        }

        void Nav()
        {
            float y = NavY;
            GUI.Box(R(-20, y - 6, VW + 40, NavH + BottomInset + 40), GUIContent.none, sPanel);
            string[] names = { "QUESTS", "HEROES", "TAVERN", "MORE" };
            Screen2[] scr = { Screen2.Quests, Screen2.Heroes, Screen2.Tavern, Screen2.More };
            float w = (VW - 50) / 4f;
            for (int i = 0; i < 4; i++)
            {
                bool sel = screen == scr[i] || (i == 0 && screen == Screen2.QuestDetail) || (i == 2 && screen == Screen2.Room);
                string label = names[i];
                if (i == 0 && S.active.Exists(a => Sim.Done(a))) label = "QUESTS <color=#FFE066>●</color>";
                if (i == 2 && CheapestUpgrade() <= S.gold) label = "TAVERN <color=#FFE066>●</color>";
                if (Btn(R(10 + i * (w + 10), y + 8, w, NavH - 22), label, sel ? sNavSel : sNav))
                {
                    screen = sel ? Screen2.None : scr[i];
                    scroll = 0;
                    confirmDismiss = -1;
                }
            }
        }

        double CheapestUpgrade()
        {
            double c = Sim.BarCost(S);
            if (S.kitchen < Sim.MaxKitchen) c = System.Math.Min(c, Sim.KitchenCost(S));
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                if (i > 0 && S.rooms[i - 1] < 0) break;
                double rc = Sim.RoomCost(S, i);
                if (rc >= 0) c = System.Math.Min(c, rc);
            }
            return c;
        }

        void Chips()
        {
            if (S.active.Count == 0) return;
            float y = NavY - ChipH - 6;
            int n = S.active.Count;
            float w = (VW - 20 - 10 * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var a = S.active[i];
                var q = Sim.Reg(S).quests[a.quest];
                bool done = Sim.Done(a);
                var r = R(10 + i * (w + 10), y, w, ChipH);
                if (done)
                {
                    GUI.color = new Color(1, 1, 1, 0.85f + 0.15f * Mathf.Sin(Time.time * 6f));
                    if (Btn(r, "<b>RETURNED!</b>\n<size=" + F(20) + ">" + q.name + "</size>", sBtnSel)) { GUI.color = Color.white; Collect(a); return; }
                    GUI.color = Color.white;
                }
                else
                {
                    GUI.Box(r, GUIContent.none, sCard);
                    float prog = (float)((Clock.Now - a.start) / System.Math.Max(1, a.end - a.start));
                    Bar(R(r.x / ui + 12, y + ChipH - 22, w - 24, 12), prog, Pal.H("D9962E"));
                    Label(R(r.x / ui + 8, y + 4, w - 16, 30), q.name, new GUIStyle(sTiny) { clipping = TextClipping.Clip });
                    Label(R(r.x / ui + 8, y + 28, w - 16, 26), Num.Time(a.end - Clock.Now), sSmall, Pal.H("FFE7A3"));
                }
            }
        }

        // ------------------------------------------------------------------ list panel helpers
        Rect PanelRect() => R(14, PanelTop, VW - 28, PanelBottom - PanelTop);

        float BeginPanel(string title, string subtitle = null)
        {
            var pr = PanelRect();
            GUI.Box(pr, GUIContent.none, sPanel);
            float x = 14, y = PanelTop;
            Label(R(x + 20, y + 10, VW - 120, 50), title, new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft, fontSize = F(34) }, Pal.H("FFE7A3"));
            if (Btn(R(VW - 14 - 84, y + 10, 70, 56), "X", sBtnSmall)) { screen = screen == Screen2.QuestDetail ? Screen2.Quests : Screen2.None; scroll = 0; }
            float head = 70;
            if (subtitle != null) { Label(R(x + 20, y + 58, VW - 68, 34), subtitle, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft }, new Color(1, 1, 1, 0.75f)); head = 100; }

            // scrollable area
            var area = R(x + 6, y + head, VW - 40, PanelBottom - PanelTop - head - 8);
            viewH = area.height / ui;
            var e = Event.current;
            if (area.Contains(e.mousePosition))
            {
                if (e.type == EventType.MouseDown) dragStart = e.mousePosition;
                if (e.type == EventType.MouseDrag)
                {
                    scroll -= e.delta.y / ui;
                    if ((e.mousePosition - dragStart).magnitude > 18 * ui) listDragged = true;
                }
                if (e.type == EventType.ScrollWheel) scroll += e.delta.y * 20;
            }
            scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, contentH - viewH));
            GUI.BeginGroup(area);
            return -scroll;
        }

        void EndPanel(float y)
        {
            contentH = y + scroll + 20;
            GUI.EndGroup();
            if (contentH > viewH)
            {
                var pr = PanelRect();
                float frac = viewH / contentH, pos = scroll / Mathf.Max(1, contentH - viewH);
                float trackH = viewH - 20, barH = Mathf.Max(40, trackH * frac);
                GUI.color = new Color(1, 1, 1, 0.25f);
                GUI.DrawTexture(R(VW - 30, PanelBottom - 8 - viewH + 10 + (trackH - barH) * pos, 6, barH), tRound);
                GUI.color = Color.white;
            }
        }

        // inside a group, coordinates are local (0..width)
        float LW => VW - 40;
        Rect L(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);

        // ------------------------------------------------------------------ quests
        void QuestsScreen()
        {
            var reg = Sim.Reg(S);
            float y = BeginPanel("Quest Board", reg.name + "   ·   parties out " + S.active.Count + " / " + S.board);
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                bool open = Sim.Unlocked(S, i);
                float h = open ? 168 : 92;
                var card = L(6, y, LW - 12, h);
                GUI.Box(card, GUIContent.none, sCard);
                if (!open)
                {
                    Label(L(26, y, LW - 50, h), "<color=#bbbbbb>???  —  complete <b>" + reg.quests[i - 1].name + "</b> to reveal</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                    y += h + 10;
                    continue;
                }
                string title = (q.boss ? "<color=#FF9A6B>BOSS · </color>" : "") + q.name + (S.wins[i] > 0 ? "  <color=#8CE07A>✓" + (S.wins[i] > 1 ? "×" + S.wins[i] : "") + "</color>" : "");
                Label(L(26, y + 8, LW - 200, 40), title, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold });
                Label(L(26, y + 46, LW - 200, 34), q.blurb, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft }, new Color(1, 1, 1, 0.75f));
                string info = Num.Dur(q.seconds) + "   ·   power <b>" + Num.F(q.power) + "</b>   ·   favours <color=#" + ClassInfo.Hex(q.favored) + ">" + ClassInfo.Name(q.favored) + "</color>";
                Label(L(26, y + 82, LW - 50, 34), info, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                Label(L(26, y + 118, LW - 200, 36), "Reward ~<color=#FFD36B><b>" + Num.F(Sim.QuestGold(S, q)) + "</b> gold</color> + " + q.xp + " XP", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                if (Btn(L(LW - 186, y + 20, 160, 70), "VIEW", sBtnSmall)) OpenQuest(i);
                y += h + 10;
            }
            if (S.board < Sim.MaxBoard)
                Label(L(20, y + 4, LW - 40, 60), "Upgrade the Quest Board in TAVERN to send more parties at once.", sSmall, new Color(1, 1, 1, 0.6f));
            y += 70;
            EndPanel(y);
        }

        void QuestDetailScreen()
        {
            var reg = Sim.Reg(S);
            var q = reg.quests[selQuest];
            float y = BeginPanel(q.name, Num.Dur(q.seconds) + " · power " + Num.F(q.power) + " · favours " + ClassInfo.Name(q.favored));
            Label(L(20, y, LW - 40, 60), "<i>" + q.blurb + "</i>", sSmall, Pal.H("F1E6C8"));
            y += 64;

            var list = PartyHeroes();
            party.RemoveAll(id => { var h = S.HeroById(id); return h == null || !h.Home; });
            int meal = Sim.MealFor(S, list.Count);
            double pw = Sim.PartyPower(S, q, list, meal);
            double ch = Sim.Chance(S, q, list, meal);
            bool danger = list.Count > 0 && pw < q.power;

            // summary card
            GUI.Box(L(6, y, LW - 12, 214), GUIContent.none, sCard);
            Label(L(26, y + 10, LW - 52, 36), "Party power  <b>" + Num.F(pw) + "</b>  /  " + Num.F(q.power), new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
            Bar(L(26, y + 52, LW - 52, 20), (float)(pw / (q.power * 1.5)), pw >= q.power ? Pal.H("8CE07A") : Pal.H("FF9A6B"));
            Color cc = ch > 0.75 ? Pal.H("8CE07A") : ch > 0.45 ? Pal.H("FFD36B") : Pal.H("FF7A6B");
            Label(L(26, y + 82, LW - 52, 40), "Success chance  <b><color=#" + ColorUtility.ToHtmlStringRGB(cc) + ">" + (list.Count == 0 ? "—" : Mathf.RoundToInt((float)ch * 100) + "%") + "</color></b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
            string mealTxt = S.kitchen <= 0 ? "<color=#bbbbbb>No kitchen: no meal before leaving</color>"
                : meal > 0 ? "<color=#FFB36B>" + Sim.MealName[meal] + " for everyone</color>  (" + list.Count + " meals)"
                : "<color=#bbbbbb>Not enough meals (" + Mathf.FloorToInt((float)S.meals) + "/" + list.Count + ")</color>";
            Label(L(26, y + 122, LW - 52, 36), mealTxt, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
            Label(L(26, y + 160, LW - 52, 44), danger ? "<color=#FF7A6B><b>Danger!</b> The party is too weak. Heroes may die if this fails.</color>" : list.Count > 0 ? "<color=#bbbbbb>If it fails, heroes come back wounded.</color>" : "Pick up to 3 heroes below.", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
            y += 224;

            bool full = S.active.Count >= S.board;
            if (full) { Label(L(20, y, LW - 40, 60), "<color=#FF9A6B>All parties are out. Wait for one to return, or upgrade the Quest Board.</color>", sSmall); y += 64; }
            if (Btn(L(6, y, (LW - 22) * 0.4f, 84), "BEST PARTY", sBtnSmall)) AutoParty();
            bool can = !full && list.Count > 0;
            if (Btn(L(6 + (LW - 22) * 0.4f + 10, y, (LW - 22) * 0.6f, 84), can ? "SEND THE PARTY" : "SEND", can ? sBtn : sBtnOff) && can) { StartSelected(); EndPanel(y); return; }
            y += 96;

            Label(L(20, y, LW - 40, 40), "Your heroes", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Pal.H("FFE7A3"));
            y += 44;
            if (S.heroes.Count == 0) { Label(L(20, y, LW - 40, 60), "No heroes yet. Build guest rooms and adventurers will come.", sSmall); y += 64; }
            var sorted = new List<Hero>(S.heroes);
            sorted.Sort((a, b) => (b.Home ? 1 : 0).CompareTo(a.Home ? 1 : 0) != 0 ? (b.Home ? 1 : 0).CompareTo(a.Home ? 1 : 0) : Sim.Power(b).CompareTo(Sim.Power(a)));
            foreach (var h in sorted)
            {
                bool sel = party.Contains(h.id);
                var card = L(6, y, LW - 12, 104);
                GUI.color = sel ? Pal.H("9FE08A") : Color.white;
                GUI.Box(card, GUIContent.none, sCard);
                GUI.color = Color.white;
                Badge(L(20, y + 20, 64, 64), h.cls);
                string fav = h.cls == q.favored ? " <color=#8CE07A>+25%</color>" : "";
                Label(L(98, y + 8, LW - 330, 40), "<b>" + h.Name + "</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip });
                Label(L(98, y + 50, LW - 330, 40), ClassInfo.Name(h.cls) + " Lv " + h.level + "  ·  power " + Num.F(Sim.Power(h)) + fav, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                string stat;
                if (h.status == 1) stat = "<color=#bbbbbb>On a quest</color>";
                else if (h.status == 2) stat = "<color=#FF9A6B>Wounded " + Num.Time(h.woundedUntil - Clock.Now) + "</color>";
                else stat = null;
                if (stat != null) Label(L(LW - 230, y, 210, 104), stat, sSmall);
                else if (Btn(L(LW - 210, y + 18, 180, 68), sel ? "IN PARTY" : "ADD", sel ? sBtnSel : sBtnSmall))
                {
                    if (sel) party.Remove(h.id);
                    else if (party.Count < 3) party.Add(h.id);
                    else Toast("A party has at most 3 heroes.");
                }
                y += 112;
            }
            EndPanel(y);
        }

        // ------------------------------------------------------------------ heroes
        void HeroesScreen()
        {
            int built = 0;
            foreach (int t in S.rooms) if (t >= 0) built++;
            float y = BeginPanel("Heroes", S.heroes.Count + " heroes   ·   " + built + " guest rooms");
            if (S.heroes.Count == 0) { Label(L(20, y, LW - 40, 80), "No heroes yet. An adventurer moves into every empty guest room.", sSmall); y += 90; }
            foreach (var h in S.heroes)
            {
                float hh = confirmDismiss == h.id ? 276 : 206;
                GUI.Box(L(6, y, LW - 12, hh), GUIContent.none, sCard);
                Badge(L(20, y + 18, 72, 72), h.cls);
                Label(L(108, y + 10, LW - 130, 40), "<b>" + h.Name + "</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
                string room = h.room >= 0 && S.rooms[h.room] >= 0 ? "Room " + (h.room + 1) + " · " + RoomTier.All[S.rooms[h.room]].name : "";
                Label(L(108, y + 48, LW - 130, 34), "<color=#" + ClassInfo.Hex(h.cls) + ">" + ClassInfo.Name(h.cls) + "</color>  Lv <b>" + h.level + "</b>   ·   power <b>" + Num.F(Sim.Power(h)) + "</b>   ·   " + room, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                bool maxed = h.level >= Sim.MaxLevel(S);
                Bar(L(108, y + 88, LW - 300, 16), maxed ? 1 : h.xp / (float)Sim.XpNeed(h.level), Pal.H("7FC8FF"));
                Label(L(LW - 186, y + 80, 170, 30), maxed ? "MAX" : h.xp + " / " + Sim.XpNeed(h.level) + " XP", sTiny);
                string gear = string.IsNullOrEmpty(h.gearName) ? "<color=#bbbbbb>No gear yet</color>" : h.gearName + " <color=#8CE0FF>+" + h.gear + "</color>";
                Label(L(26, y + 114, LW - 52, 30), "Gear: " + gear, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                string quirk = h.quirk == Quirk.None ? "<color=#bbbbbb>No quirk</color>" : "<b>" + QuirkInfo.Name(h.quirk) + "</b>: " + QuirkInfo.Desc(h.quirk);
                Label(L(26, y + 144, LW - 250, 30), quirk, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                string stat = h.status == 1 ? "<color=#bbbbbb>On a quest</color>" : h.status == 2 ? "<color=#FF9A6B>Wounded " + Num.Time(h.woundedUntil - Clock.Now) + "</color>" : "<color=#8CE07A>At home</color>";
                Label(L(26, y + 172, LW - 250, 30), stat + "   ·   quests " + h.wins + "/" + h.quests + " won", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                if (h.Home && confirmDismiss != h.id && Btn(L(LW - 200, y + 140, 176, 56), "DISMISS", sBtnOff)) confirmDismiss = h.id;
                if (confirmDismiss == h.id)
                {
                    Label(L(26, y + 206, LW - 400, 60), "Send " + h.first + " away for good?", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                    if (Btn(L(LW - 370, y + 206, 160, 56), "YES", sBtnSmall)) { S.heroes.Remove(h); confirmDismiss = -1; S.nextArrival = Clock.Now + Sim.ArrivalGap; S.Save(); EndPanel(y); return; }
                    if (Btn(L(LW - 200, y + 206, 176, 56), "NO", sBtnOff)) confirmDismiss = -1;
                }
                y += hh + 10;
            }
            if (S.fallen.Count > 0)
            {
                y += 10;
                Label(L(20, y, LW - 40, 44), "Memorial Wall", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Pal.H("FFE7A3"));
                y += 46;
                foreach (var f in S.fallen)
                {
                    Label(L(26, y, LW - 52, 34), "† <b>" + f.name + "</b>, " + f.cls + " Lv " + f.level + "  —  fell at " + f.quest, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft }, new Color(1, 1, 1, 0.75f));
                    y += 36;
                }
            }
            EndPanel(y);
        }

        // ------------------------------------------------------------------ tavern upgrades
        float UpgradeCard(float y, string title, string desc, string next, double cost, bool maxed, System.Func<bool> buy, string doneToast = null)
        {
            GUI.Box(L(6, y, LW - 12, 150), GUIContent.none, sCard);
            Label(L(26, y + 8, LW - 250, 40), "<b>" + title + "</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
            Label(L(26, y + 46, LW - 250, 54), desc, new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft }, new Color(1, 1, 1, 0.78f));
            if (next != null) Label(L(26, y + 104, LW - 250, 36), next, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft }, Pal.H("8CE07A"));
            if (maxed) Label(L(LW - 212, y + 30, 190, 90), "<b>MAX</b>", sText, Pal.H("FFD36B"));
            else
            {
                bool can = S.gold >= cost;
                if (Btn(L(LW - 212, y + 30, 190, 90), "<size=" + F(20) + ">" + (cost <= 0 ? "FREE" : "BUY") + "</size>\n" + Num.F(cost) + "g", can ? sBtn : sBtnOff)) Bought(can && buy(), doneToast);
            }
            return y + 160;
        }

        void TavernScreen()
        {
            float y = BeginPanel("Your Tavern", "Income " + Num.F(Sim.Income(S)) + "/s  ·  bar " + Num.F(Sim.BarIncome(S)) + "/s  ·  rent " + Num.F(Sim.Rent(S)) + "/s");
            int bl = S.bar;
            double now = Sim.BarIncome(S); S.bar++; double nxt = Sim.BarIncome(S); S.bar = bl;
            y = UpgradeCard(y, "Common Room  ·  Lv " + S.bar, "Patrons drink, sing and pay. Every 25 levels income doubles.", "+" + Num.F(nxt - now) + " gold/s", Sim.BarCost(S), false, () => Sim.BuyBar(S));
            y = UpgradeCard(y, "Cellar  ·  Lv " + S.cellar + "/" + Sim.MaxCellar, "Better ale: +25% common room income per level.", S.cellar < Sim.MaxCellar ? "Bar income x" + (1 + 0.25 * (S.cellar + 1)).ToString("0.00") : null, Sim.CellarCost(S), S.cellar >= Sim.MaxCellar, () => Sim.BuyCellar(S));
            string kd = S.kitchen <= 0 ? "Tap the kitchen to cook meals. Each hero eats one before a quest." : "Pantry " + Sim.MealCap(S) + " meals. Dish: " + Sim.MealName[Sim.MealTier(S)] + ". Roast Boar at Lv 4, Royal Feast at Lv 8.";
            string kn = S.kitchen >= Sim.MaxKitchen ? null : S.kitchen == 0 ? "Hearty Stew: +10% quest success" : S.kitchen == 3 ? "Unlocks Roast Boar (+20%, more loot)" : S.kitchen == 7 ? "Unlocks Royal Feast (+30%, much more loot)" : "+5 pantry space";
            y = UpgradeCard(y, S.kitchen <= 0 ? "Build the Kitchen" : "Kitchen  ·  Lv " + S.kitchen + "/" + Sim.MaxKitchen, kd, kn, Sim.KitchenCost(S), S.kitchen >= Sim.MaxKitchen, () => Sim.BuyKitchen(S), S.kitchen <= 0 ? "The kitchen is open! Tap it to cook." : null);
            y = UpgradeCard(y, "Quest Board  ·  " + S.board + "/" + Sim.MaxBoard + " parties", "How many parties can be out on quests at the same time.", S.board < Sim.MaxBoard ? "+1 party slot" : null, Sim.BoardCost(S), S.board >= Sim.MaxBoard, () => Sim.BuyBoard(S));
            if (S.kitchen > 0)
                y = UpgradeCard(y, "Hire a Cook", S.cook ? "Your cook keeps the pantry stocked, even while you're away (" + (Sim.CookRate(S) * 60).ToString("0.#") + " meals/min)." : "Cooks meals automatically, even while you're away.", null, Sim.CookCost, S.cook, () => Sim.BuyCook(S), "The cook is hired!");
            y = UpgradeCard(y, "Hire a Brewer", S.brewer ? "Your brewer doubles the common room income." : "Doubles the common room income.", S.brewer ? null : "Bar income x2", Sim.BrewerCost, S.brewer, () => Sim.BuyBrewer(S), "The brewer is hired!");

            y += 6;
            Label(L(20, y, LW - 40, 44), "Guest rooms", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Pal.H("FFE7A3"));
            y += 48;
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                if (i > 0 && S.rooms[i - 1] < 0) { Label(L(26, y, LW - 52, 40), "<color=#bbbbbb>More rooms unlock as you build.</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft }); y += 44; break; }
                y = RoomCard(y, i);
            }
            EndPanel(y);
        }

        float RoomCard(float y, int i)
        {
            int t = S.rooms[i];
            var h = S.InRoom(i);
            string title = t < 0 ? "Room " + (i + 1) + "  ·  not built" : "Room " + (i + 1) + "  ·  " + RoomTier.All[t].name;
            string desc;
            if (t < 0) desc = "Build a straw cot: a level 1-3 adventurer will move in and pay rent.";
            else
            {
                var tier = RoomTier.All[t];
                desc = (h == null ? "Vacant, a guest is on the way." : "Guest: " + h.Name + " (Lv " + h.level + ")") + "\nAttracts Lv " + (tier.minLvl + S.region * 12) + "-" + (tier.maxLvl + S.region * 12) + " heroes · rent " + Num.F(tier.rent * (1 + S.region) * Sim.RepMul(S)) + "/s · rest " + Mathf.RoundToInt(tier.restXp * (1 + S.region) * 60) + " XP/min";
            }
            string next = t < 0 ? "Straw Cot" : t < RoomTier.All.Length - 1 ? "Upgrade to " + RoomTier.All[t + 1].name + " (better heroes, more rent)" : null;
            return UpgradeCard(y, title, desc, next, Sim.RoomCost(S, i), t >= RoomTier.All.Length - 1, () => Sim.BuyRoom(S, i), t < 0 ? "Room " + (i + 1) + " built!" : "Room " + (i + 1) + " is now a " + RoomTier.All[Mathf.Min(t + 1, 3)].name + "!");
        }

        void RoomScreen()
        {
            int t = S.rooms[selRoom];
            float y = BeginPanel("Guest Room " + (selRoom + 1), t < 0 ? "Dusty storage" : RoomTier.All[t].name);
            if (selRoom > 0 && S.rooms[selRoom - 1] < 0)
            {
                Label(L(20, y, LW - 40, 80), "Build room " + selRoom + " first.", sText);
                y += 90;
            }
            else y = RoomCard(y, selRoom);
            var h = S.InRoom(selRoom);
            if (h != null)
            {
                GUI.Box(L(6, y, LW - 12, 120), GUIContent.none, sCard);
                Badge(L(20, y + 24, 72, 72), h.cls);
                Label(L(108, y + 14, LW - 130, 40), "<b>" + h.Name + "</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
                Label(L(108, y + 56, LW - 130, 50), ClassInfo.Name(h.cls) + " Lv " + h.level + " · power " + Num.F(Sim.Power(h)) + (h.quirk != Quirk.None ? " · " + QuirkInfo.Name(h.quirk) : ""), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                y += 130;
            }
            Label(L(20, y, LW - 40, 120), "<color=#cccccc>Better rooms attract stronger adventurers, pay more rent, and heroes resting in them gain XP faster. When a hero leaves or falls, a new guest moves in.</color>", sSmall);
            y += 120;
            EndPanel(y);
        }

        // ------------------------------------------------------------------ more: prestige, stats, settings
        void MoreScreen()
        {
            float y = BeginPanel("More");
            var reg = Sim.Reg(S);
            // prestige
            GUI.Box(L(6, y, LW - 12, 300), GUIContent.none, sCard);
            Label(L(26, y + 10, LW - 52, 44), "<b>Sell the Tavern</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft }, Pal.H("FFD36B"));
            var next = Regions.Get(Sim.NextRegion(S));
            string body = "Sell everything and open a new tavern" + (next != reg ? " at the <b>" + next.name + "</b> (" + next.sub.ToLower() + ")" : " here, with a bigger reputation") +
                ". You keep your Reputation (+10% gold each) and your best hero comes along.";
            Label(L(26, y + 54, LW - 52, 120), body, new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft });
            if (Sim.CanSell(S))
            {
                Label(L(26, y + 172, LW - 52, 40), "You'd gain <color=#FFD36B><b>+" + Sim.RepGain(S) + " Reputation</b></color> (from " + Num.F(S.runGold) + " gold earned)", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
                if (Btn(L(26, y + 214, LW - 52, 72), "SELL THE TAVERN")) confirmSell = true;
            }
            else
            {
                Label(L(26, y + 172, LW - 52, 70), "<color=#FF9A6B>Defeat <b>" + reg.quests[9].name + "</b> to make your tavern famous enough to sell.</color>", new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft });
                Label(L(26, y + 240, LW - 52, 40), "Reputation now: <b>" + S.rep + "</b>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft });
            }
            y += 310;

            // stats
            GUI.Box(L(6, y, LW - 12, 236), GUIContent.none, sCard);
            Label(L(26, y + 10, LW - 52, 40), "<b>Tavern records</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft }, Pal.H("FFE7A3"));
            int wins = 0; foreach (int w in S.wins) wins += w;
            string st = "Gold earned here: " + Num.F(S.runGold) + "\nGold earned ever: " + Num.F(S.totalGold) + "\nQuests won here: " + wins + "   ·   legends slain: " + S.legendWins +
                        "\nTaverns sold: " + S.sells + "   ·   heroes fallen: " + S.fallen.Count;
            Label(L(26, y + 52, LW - 52, 180), st, new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft });
            y += 246;

            // settings
            GUI.Box(L(6, y, LW - 12, 120), GUIContent.none, sCard);
            float bw = (LW - 64) / 2;
            if (Btn(L(26, y + 24, bw, 72), S.sound ? "SOUND: ON" : "SOUND: OFF", S.sound ? sBtnSel : sBtnOff)) { S.sound = !S.sound; Sfx.I.Apply(S.sound); S.Save(); }
            if (Btn(L(38 + bw, y + 24, bw, 72), S.vibrate ? "VIBRATION: ON" : "VIBRATION: OFF", S.vibrate ? sBtnSel : sBtnOff)) { S.vibrate = !S.vibrate; S.Save(); }
            y += 130;

            // how to play
            GUI.Box(L(6, y, LW - 12, 430), GUIContent.none, sCard);
            Label(L(26, y + 10, LW - 52, 40), "<b>How to run a tavern</b>", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft }, Pal.H("FFE7A3"));
            string help =
                "• Gold flows in all the time, even while the game is closed (up to 8 hours).\n" +
                "• Tap the common room for tips. Tap the kitchen to cook meals.\n" +
                "• Every built guest room attracts an adventurer. Better rooms bring stronger ones, and heroes resting at home slowly gain XP (faster in better rooms).\n" +
                "• Send parties of up to 3 heroes on quests. Each class does better on the quests it is favoured for.\n" +
                "• Feed them first: a meal for everyone raises the success chance.\n" +
                "• A failed quest wounds the party. If it was too hard for them, heroes can die.\n" +
                "• Slay the boss of the region, then sell the tavern for Reputation and move on.";
            Label(L(26, y + 52, LW - 52, 370), help, new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft });
            y += 440;
            Label(L(20, y, LW - 40, 40), GameInfo.Name + "  ·  v" + Application.version, sTiny, new Color(1, 1, 1, 0.5f));
            y += 50;
            EndPanel(y);
        }

        // ------------------------------------------------------------------ dialogs
        Rect Dialog(float h)
        {
            Dim(0.6f);
            float y = (VH - h) / 2;
            var r = R(40, y, VW - 80, h);
            GUI.Box(r, GUIContent.none, sPanel);
            return r;
        }

        void SellDialog()
        {
            float h = 460, y = (VH - h) / 2;
            Dialog(h);
            Label(R(60, y + 20, VW - 120, 60), "Sell the tavern?", sMid, Pal.H("FFD36B"));
            var keep = Sim.BestHero(S);
            string txt = "All gold, rooms, upgrades and heroes are sold.\n\nYou gain <color=#FFD36B><b>+" + Sim.RepGain(S) + " Reputation</b></color> (total " + (S.rep + Sim.RepGain(S)) + ": +" + ((S.rep + Sim.RepGain(S)) * 10) + "% gold)." +
                         (keep != null ? "\n<b>" + keep.Name + "</b> comes with you." : "");
            Label(R(70, y + 90, VW - 140, 220), txt, sSmall);
            float bw = (VW - 140 - 20) / 2;
            if (Btn(R(70, y + h - 110, bw, 84), "CANCEL", sBtnOff)) confirmSell = false;
            if (Btn(R(90 + bw, y + h - 110, bw, 84), "SELL")) DoSell();
        }

        void WelcomeDialog()
        {
            float h = 470, y = (VH - h) / 2;
            Dialog(h);
            Label(R(60, y + 24, VW - 120, 60), "Welcome back!", sMid, Pal.H("FFD36B"));
            Label(R(70, y + 96, VW - 140, 60), "While you were away (" + Num.Time(welcomeSecs) + "), your tavern earned", sSmall);
            Label(R(60, y + 160, VW - 120, 90), Num.F(welcomeGold) + " gold", sBig, Pal.H("FFE7A3"));
            int back = S.active.FindAll(a => Sim.Done(a)).Count;
            if (back > 0) Label(R(70, y + 254, VW - 140, 60), back == 1 ? "A party has returned from its quest!" : back + " parties have returned!", sSmall, Pal.H("8CE07A"));
            if (Btn(R(VW / 2 - 170, y + h - 120, 340, 90), "WONDERFUL")) { welcome = false; Sfx.I.Play("coins", 0.6f); }
        }

        void RevealDialog()
        {
            var res = reveal;
            float h = 780, y = Mathf.Max(TopInset + 20, (VH - h) / 2);
            Dim(Mathf.Clamp01(revealT * 3f) * 0.7f);
            float pop = Mathf.Clamp01(revealT * 4f);
            float scale = 0.85f + 0.15f * pop;
            var pivot = new Vector2(UnityEngine.Screen.width / 2f, (y + h / 2) * ui);
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), pivot);
            GUI.Box(R(30, y, VW - 60, h), GUIContent.none, sPanel);

            // chest that opens
            float cx = VW / 2, cy = y + 140;
            float open = Mathf.Clamp01((revealT - 0.25f) * 3f);
            GUI.color = Pal.H("7A4E2D"); GUI.DrawTexture(R(cx - 90, cy, 180, 90), tCard);
            GUI.color = Pal.H("D9B35A"); GUI.DrawTexture(R(cx - 92, cy + 30, 184, 14), tWhite); GUI.DrawTexture(R(cx - 14, cy + 20, 28, 34), tWhite);
            if (open > 0.3f)
            {
                GUI.color = new Color(1f, 0.85f, 0.35f, open * (0.6f + 0.4f * Mathf.Sin(Time.time * 6)));
                GUI.DrawTexture(R(cx - 130 * open, cy - 70 * open, 260 * open, 120 * open), tRound);
            }
            var mm = GUI.matrix;
            GUIUtility.RotateAroundPivot(-35f * open, new Vector2((cx - 90) * ui, cy * ui));
            GUI.color = Pal.H("8A5A33"); GUI.DrawTexture(R(cx - 94, cy - 44, 188, 46), tCard);
            GUI.color = Pal.H("D9B35A"); GUI.DrawTexture(R(cx - 94, cy - 12, 188, 10), tWhite);
            GUI.matrix = mm;
            GUI.color = Color.white;

            Label(R(50, y + 20, VW - 100, 80), res.success ? "VICTORY!" : "DEFEAT", sBig, res.success ? Pal.H("FFD36B") : Pal.H("FF7A6B"));
            Label(R(50, y + 248, VW - 100, 40), res.quest.name, sText, new Color(1, 1, 1, 0.8f));

            float ty = y + 292;
            if (revealT > 0.6f)
            {
                float k = Mathf.Clamp01((revealT - 0.6f) * 1.5f);
                Label(R(50, ty, VW - 100, 60), "+" + Num.F(res.gold * k) + " gold", new GUIStyle(sMid) { fontSize = F(44) }, Pal.H("FFE7A3"));
                Label(R(50, ty + 56, VW - 100, 34), "+" + res.xp + " XP for each hero", sSmall);
            }
            ty += 100;
            if (revealT > 1.1f)
            {
                Label(R(70, ty, VW - 140, 110), "<i>“" + res.story + "”</i>", sSmall, Pal.H("F1E6C8"));
                ty += 112;
                int show = Mathf.Min(res.lines.Count, Mathf.FloorToInt((revealT - 1.3f) * 3f));
                for (int i = 0; i < show && i < 6; i++) { Label(R(60, ty, VW - 120, 36), res.lines[i], sSmall); ty += 38; }
            }
            if (revealT > 0.9f && Btn(R(VW / 2 - 170, y + h - 116, 340, 90), res.success ? "COLLECT" : "CONTINUE")) { GUI.matrix = m; CloseReveal(); return; }
            GUI.matrix = m;

            // sound cue once the chest opens
            if (!revealSfxPlayed && revealT > 0.5f) { revealSfxPlayed = true; Sfx.I.Play(res.success ? "win" : "lose", 0.8f); if (res.lines.Exists(l => l.Contains("reached level"))) Sfx.I.Play("level", 0.5f); }
            if (revealT < 0.1f) revealSfxPlayed = false;
        }

        bool revealSfxPlayed;
    }
}
