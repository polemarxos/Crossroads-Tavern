using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>UI basics, HUD, nav and the tavern/quest screens (IMGUI on a 720-wide portrait canvas).</summary>
    public partial class GameManager
    {
        float ui = 1f, stylesFor = -1f;
        GUIStyle sText, sSmall, sTiny, sMid, sBig, sL, sLS, sLT, sBold, sBtn, sBtnSmall, sBtnOff, sBtnSel, sPanel, sCard, sBadge, sNav, sNavSel;
        Texture2D tWhite, tPanel, tCard, tBtn, tBtnDown, tBtnOff, tBtnSel, tRound, tNav;

        float VW => UnityEngine.Screen.width / ui;
        float VH => UnityEngine.Screen.height / ui;
        float TopInset => (UnityEngine.Screen.height - UnityEngine.Screen.safeArea.yMax) / ui;
        float BottomInset => UnityEngine.Screen.safeArea.yMin / ui;
        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);
        int F(float px) => Mathf.Max(8, Mathf.RoundToInt(px * ui));

        const float TopH = 132, NavH = 112, ChipH = 78;
        float NavY => VH - NavH - BottomInset;
        float PanelTop => TopInset + TopH + 8;
        float PanelBottom => NavY - (S.active.Count > 0 ? ChipH + 12 : 8);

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
                tPanel = Rounded(new Color(0.16f, 0.1f, 0.06f, 0.95f));
                tCard = Rounded(new Color(0.32f, 0.21f, 0.13f, 0.97f));
                tBtn = Rounded(Pal.H("D9962E"));
                tBtnDown = Rounded(Pal.H("A8701E"));
                tBtnOff = Rounded(new Color(0.36f, 0.32f, 0.28f, 1f));
                tBtnSel = Rounded(Pal.H("4E8F3A"));
                tRound = Rounded(Color.white, 64, 32, false);
                tNav = Rounded(new Color(0.12f, 0.07f, 0.04f, 0.95f), 48, 18, false);
            }
            var border = new RectOffset(18, 18, 18, 18);
            sText = new GUIStyle(GUI.skin.label) { fontSize = F(27), wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            sText.normal.textColor = Color.white;
            sSmall = new GUIStyle(sText) { fontSize = F(22) };
            sTiny = new GUIStyle(sText) { fontSize = F(19) };
            sMid = new GUIStyle(sText) { fontSize = F(36), fontStyle = FontStyle.Bold };
            sBig = new GUIStyle(sText) { fontSize = F(60), fontStyle = FontStyle.Bold };
            sL = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft };
            sBold = new GUIStyle(sL) { fontStyle = FontStyle.Bold };
            sLS = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft };
            sLT = new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft };
            sPanel = new GUIStyle { border = border };
            sPanel.normal.background = tPanel;
            sCard = new GUIStyle { border = border };
            sCard.normal.background = tCard;
            sBadge = new GUIStyle(sText) { fontSize = F(26), fontStyle = FontStyle.Bold };
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = F(28), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = border, wordWrap = true, richText = true };
            sBtn.normal.background = tBtn; sBtn.hover.background = tBtn; sBtn.active.background = tBtnDown; sBtn.focused.background = tBtn;
            sBtn.normal.textColor = sBtn.hover.textColor = sBtn.active.textColor = sBtn.focused.textColor = Color.white;
            sBtnSmall = new GUIStyle(sBtn) { fontSize = F(22) };
            sBtnOff = new GUIStyle(sBtnSmall);
            sBtnOff.normal.background = sBtnOff.hover.background = sBtnOff.active.background = sBtnOff.focused.background = tBtnOff;
            sBtnOff.normal.textColor = sBtnOff.hover.textColor = sBtnOff.active.textColor = new Color(1, 1, 1, 0.6f);
            sBtnSel = new GUIStyle(sBtnSmall);
            sBtnSel.normal.background = sBtnSel.hover.background = sBtnSel.focused.background = tBtnSel;
            sNav = new GUIStyle(sBtnSmall) { fontSize = F(21) };
            sNav.normal.background = sNav.hover.background = sNav.focused.background = tNav;
            sNav.active.background = tBtnDown;
            sNavSel = new GUIStyle(sNav);
            sNavSel.normal.background = sNavSel.hover.background = sNavSel.focused.background = tBtn;
        }

        /// <summary>Text with a drop shadow. The shadow keeps bold/size tags so both layers line up exactly.</summary>
        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");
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

        void Badge(Rect r, HeroClass c, bool alert = false)
        {
            GUI.color = ClassInfo.Col(c);
            GUI.DrawTexture(r, tRound);
            GUI.color = Color.white;
            Label(r, ClassInfo.Letter(c), sBadge);
            if (alert)
            {
                var d = new Rect(r.xMax - r.width * 0.35f, r.y - r.height * 0.1f, r.width * 0.42f, r.width * 0.42f);
                GUI.color = Pal.H("FFD36B"); GUI.DrawTexture(d, tRound); GUI.color = Color.white;
                Label(d, "!", new GUIStyle(sBadge) { fontSize = F(20) }, Pal.H("3A2208"));
            }
        }

        void Dim(float a)
        {
            GUI.color = new Color(0.03f, 0.02f, 0.01f, a);
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), tWhite);
            GUI.color = Color.white;
        }

        bool BlocksPointer(Vector2 screenPos)
        {
            float y = (UnityEngine.Screen.height - screenPos.y) / ui;
            return y < TopInset + TopH || y > PanelBottom;
        }

        // ------------------------------------------------------------------ main
        void OnGUI()
        {
            if (S == null) return;
            BuildStyles();
            if (Event.current.type == EventType.MouseDown) listDragged = false;

            if (screen == Screen2.None && !Modal) WorldLabels();
            Popups();
            TopBar();
            Tutorial();
            Toasts();

            switch (screen)
            {
                case Screen2.Quests: QuestsScreen(); break;
                case Screen2.QuestDetail: QuestDetailScreen(); break;
                case Screen2.Heroes: HeroesScreen(); break;
                case Screen2.HeroDetail: HeroDetailScreen(); break;
                case Screen2.Gear: GearScreen(); break;
                case Screen2.Tavern: TavernScreen(); break;
                case Screen2.Room: RoomScreen(); break;
                case Screen2.More: MoreScreen(); break;
            }

            Chips();
            Nav();

            if (confirmSell) SellDialog();
            else if (welcome) WelcomeDialog();
            else if (reveal != null) RevealDialog();
            else if (dungeonChoice != null) DungeonDialog();
            else if (evt != null) EventDialog();
        }

        void TopBar()
        {
            float y = TopInset;
            GUI.Box(R(-20, -40, VW + 40, y + TopH + 40), GUIContent.none, sPanel);
            var reg = Sim.Reg(S);
            string sub = reg.name.ToUpper() + (S.rep > 0 ? "   ·   <color=#FFD36B>★ " + S.rep + "</color>" : "") + (S.scrap > 0 ? "   ·   scrap " + S.scrap : "");
            Label(R(24, y + 6, VW - 48, 30), sub, sTiny, new Color(1, 0.9f, 0.75f, 0.85f));
            GUI.color = Pal.H("FFD36B");
            GUI.DrawTexture(R(26, y + 50, 52, 52), tRound);
            GUI.color = Color.white;
            Label(R(26, y + 50, 52, 52), "g", sMid, Pal.H("8A5A10"));
            Label(R(92, y + 36, 380, 70), Num.F(S.gold), new GUIStyle(sBig) { alignment = TextAnchor.MiddleLeft, fontSize = F(52) }, Pal.H("FFE7A3"));
            string inc = "+" + Num.F(Sim.Income(S)) + " gold / sec";
            if (Sim.Buff(S) != 1.0) inc += Sim.Buff(S) > 1 ? "  <color=#8CE07A>x" + Sim.Buff(S).ToString("0.##") + "</color>" : "  <color=#FF7A6B>x" + Sim.Buff(S).ToString("0.##") + "</color>";
            Label(R(92, y + 94, 420, 30), inc, sLS, new Color(1, 1, 1, 0.85f));
            var rs = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight };
            string meals = S.kitchen > 0 ? "Meals <b>" + Mathf.FloorToInt((float)S.meals) + "/" + Sim.MealCap(S) + "</b>" : "<color=#bbbbbb>No kitchen</color>";
            Label(R(VW - 300, y + 44, 276, 34), meals, rs);
            int home = S.heroes.FindAll(h => h.Home).Count;
            Label(R(VW - 300, y + 80, 276, 34), "Heroes <b>" + home + "</b> home / " + S.heroes.Count, rs);
        }

        void Tutorial()
        {
            string t = TutorialText();
            if (t == null || screen != Screen2.None || Modal) return;
            float y = TopInset + TopH + 12;
            GUI.color = new Color(1, 1, 1, 0.85f + Mathf.Sin(Time.time * 4f) * 0.15f);
            GUI.Box(R(30, y, VW - 60, 84), GUIContent.none, sCard);
            GUI.color = Color.white;
            Label(R(46, y, VW - 92, 84), t, sSmall, Pal.H("FFE7A3"));
        }

        void Toasts()
        {
            float y = TopInset + TopH + (TutorialText() != null && screen == Screen2.None ? 106 : 14);
            if (screen != Screen2.None) y = PanelBottom - 74 * toasts.Count - 10;
            foreach (var t in toasts)
            {
                float a = Mathf.Clamp01(Mathf.Min(t.t * 5f, (4f - t.t) * 2f));
                GUI.color = new Color(1, 1, 1, a);
                GUI.Box(R(40, y, VW - 80, 66), GUIContent.none, sPanel);
                Label(R(54, y, VW - 108, 66), t.text, sSmall, new Color(1f, 0.95f, 0.85f, a));
                GUI.color = Color.white;
                y += 74;
            }
        }

        void Popups()
        {
            foreach (var p in popups)
            {
                var sp = view.ToScreen(p.world);
                Vector2 pos = new Vector2(sp.x / ui, (UnityEngine.Screen.height - sp.y) / ui);
                float a = Mathf.Clamp01((1.4f - p.t) * 2f);
                Label(R(pos.x - 160, pos.y - 30 - p.t * 90, 320, 60), p.text, sMid, new Color(p.col.r, p.col.g, p.col.b, a));
            }
        }

        void WorldLabels()
        {
            var st = new GUIStyle(sTiny) { wordWrap = false };
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                int t = S.rooms[i];
                bool canBuild = t < 0 && (i == 0 || S.rooms[i - 1] >= 0);
                if (t < 0 && !canBuild) continue;
                string txt;
                if (t < 0) txt = "<b>+ Build room</b>\n" + Num.F(Sim.RoomCost(S, i)) + " gold";
                else
                {
                    var h = S.InRoom(i);
                    txt = "<b>" + RoomTier.All[t].name + "</b>\n" + (h == null ? "<color=#bbbbbb>vacant</color>" : !h.Home && h.status != 2 ? "<color=#bbbbbb>" + h.first + " (away)</color>" : h.first + " · Lv " + h.level);
                }
                WorldTag(view.RoomLabelPoint(i), txt, st, t < 0 && S.gold >= Sim.RoomCost(S, i));
            }
            WorldTag(view.CommonPoint, "<b>Common Room</b> · Lv " + S.bar + (S.requests.Count > 0 ? "\n<color=#FFE066>" + S.requests.Count + " guest request" + (S.requests.Count > 1 ? "s" : "") + "</color>" : ""), st, false);
            WorldTag(view.KitchenPoint, S.kitchen > 0 ? "<b>Kitchen</b> · Lv " + S.kitchen : "<b>+ Kitchen</b>\n" + Num.F(Sim.KitchenCost(S)) + " gold", st, S.kitchen <= 0 && S.gold >= Sim.KitchenCost(S));
            WorldTag(view.CellarPoint, "<b>Cellar</b> · Lv " + S.cellar, st, false);
            bool ret = S.active.Exists(a => Sim.Done(a));
            WorldTag(view.BoardPoint, ret ? "<b>Party back!</b>" : "<b>Quest board</b>", st, ret);
            if (S.candidates.Count > 0 && Sim.FreeRoom(S) >= 0) WorldTag(view.DoorPoint, "<b>" + S.candidates.Count + " at the door</b>", st, true);
            if (S.smith > 0) WorldTag(view.SmithPoint, "<b>Blacksmith</b> · Lv " + S.smith, st, false);
            if (Sim.MerchantHere(S)) WorldTag(view.MerchantPoint, "<b>Merchant</b>\n" + Num.Time(S.merchantUntil - Clock.Now), st, true);
        }

        void WorldTag(Vector3 world, string txt, GUIStyle st, bool highlight)
        {
            var sp = view.ToScreen(world);
            if (sp.z < 0) return;
            float x = sp.x / ui, y = (UnityEngine.Screen.height - sp.y) / ui;
            if (y < TopInset + TopH || y > NavY) return;
            var size = st.CalcSize(new GUIContent(txt)) / ui;
            float w = Mathf.Max(120, size.x + 34), h = size.y + 10;
            x = Mathf.Clamp(x, w / 2 + 4, VW - w / 2 - 4);
            GUI.color = highlight ? new Color(1f, 0.85f, 0.4f, 0.75f + 0.25f * Mathf.Sin(Time.time * 5f)) : new Color(0, 0, 0, 0.5f);
            GUI.DrawTexture(R(x - w / 2, y - h / 2, w, h), tRound);
            GUI.color = Color.white;
            Label(R(x - w / 2, y - h / 2, w, h), txt, st, highlight ? Pal.H("3A2208") : Color.white);
        }

        void Nav()
        {
            float y = NavY;
            GUI.Box(R(-20, y - 6, VW + 40, NavH + BottomInset + 40), GUIContent.none, sPanel);
            string[] names = { "QUESTS", "HEROES", "GEAR", "TAVERN", "MORE" };
            Screen2[] scr = { Screen2.Quests, Screen2.Heroes, Screen2.Gear, Screen2.Tavern, Screen2.More };
            float w = (VW - 20 - 8 * 4) / 5f;
            for (int i = 0; i < 5; i++)
            {
                bool sel = screen == scr[i] || (i == 0 && screen == Screen2.QuestDetail) || (i == 1 && screen == Screen2.HeroDetail) || (i == 3 && screen == Screen2.Room);
                bool dot = i == 0 ? S.active.Exists(a => Sim.Done(a))
                    : i == 1 ? (S.candidates.Count > 0 && Sim.FreeRoom(S) >= 0) || S.heroes.Exists(h => Skills.Pending(h) >= 0)
                    : i == 2 ? Sim.MerchantHere(S)
                    : i == 3 ? CheapestUpgrade() <= S.gold || S.requests.Exists(r => Sim.CanFulfil(S, r))
                    : Sim.CanSell(S);
                string label = names[i] + (dot ? "\n<color=#FFE066>●</color>" : "");
                if (Btn(R(10 + i * (w + 8), y + 8, w, NavH - 20), label, sel ? sNavSel : sNav))
                {
                    if (sel) screen = Screen2.None; else Open(scr[i]);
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
                var q = Sim.DefFor(S, a);
                bool done = Sim.Done(a);
                var r = R(10 + i * (w + 10), y, w, ChipH);
                string nm = "<size=" + F(18) + ">" + q.name + "</size>";
                if (a.kind == 2 && a.waiting)
                {
                    if (Btn(r, "<b>FLOOR " + a.floor + " CLEARED</b>\n" + nm, sBtnSel)) { dungeonChoice = a; return; }
                }
                else if (done)
                {
                    GUI.color = new Color(1, 1, 1, 0.85f + 0.15f * Mathf.Sin(Time.time * 6f));
                    bool hit = Btn(r, (a.kind == 2 ? "<b>FLOOR " + a.floor + " DONE</b>\n" : "<b>RETURNED!</b>\n") + nm, sBtnSel);
                    GUI.color = Color.white;
                    if (hit) { Collect(a); return; }
                }
                else
                {
                    GUI.Box(r, GUIContent.none, sCard);
                    float prog = (float)((Clock.Now - a.start) / System.Math.Max(1, a.end - a.start));
                    Bar(R(r.x / ui + 12, y + ChipH - 22, w - 24, 12), prog, Pal.H("D9962E"));
                    Label(R(r.x / ui + 8, y + 4, w - 16, 30), q.name, new GUIStyle(sTiny) { clipping = TextClipping.Clip, wordWrap = false });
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
            Label(R(x + 20, y + 10, VW - 140, 50), title, new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft, fontSize = F(32) }, Pal.H("FFE7A3"));
            if (Btn(R(VW - 14 - 84, y + 10, 70, 56), "X", sBtnSmall))
            {
                if (screen == Screen2.QuestDetail) Open(Screen2.Quests);
                else if (screen == Screen2.HeroDetail) Open(Screen2.Heroes);
                else screen = Screen2.None;
                scroll = 0;
            }
            float head = 70;
            if (subtitle != null) { Label(R(x + 20, y + 58, VW - 68, 34), subtitle, sLS, new Color(1, 1, 1, 0.75f)); head = 100; }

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
                float frac = viewH / contentH, pos = scroll / Mathf.Max(1, contentH - viewH);
                float trackH = viewH - 20, barH = Mathf.Max(40, trackH * frac);
                GUI.color = new Color(1, 1, 1, 0.25f);
                GUI.DrawTexture(R(VW - 30, PanelBottom - 8 - viewH + 10 + (trackH - barH) * pos, 6, barH), tRound);
                GUI.color = Color.white;
            }
        }

        float LW => VW - 40;
        Rect L(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);

        float Section(float y, string title)
        {
            Label(L(20, y, LW - 40, 44), title, sBold, Pal.H("FFE7A3"));
            return y + 48;
        }

        float Card(float y, float h) { GUI.Box(L(6, y, LW - 12, h), GUIContent.none, sCard); return y; }

        // ------------------------------------------------------------------ quests
        void QuestsScreen()
        {
            var reg = Sim.Reg(S);
            float y = BeginPanel("Quest Board", reg.name + "   ·   parties out " + S.active.Count + " / " + S.board);

            // daily bounties
            y = Section(y, "Daily bounties  <size=" + F(19) + "><color=#bbbbbb>new ones every day</color></size>");
            for (int i = 0; i < 3; i++)
            {
                var b = Sim.BountyDef(S, i);
                bool done = (S.bountyDone & (1 << i)) != 0;
                Card(y, 128);
                Label(L(26, y + 8, LW - 230, 40), "<color=#FFB36B>" + b.tag + "</color>  " + Sim.Reg(S).quests[S.bountyQuest[i]].name, sBold);
                Label(L(26, y + 46, LW - 230, 32), Sim.BountyDesc[S.bountyMod[i]], sLS, new Color(1, 1, 1, 0.75f));
                Label(L(26, y + 80, LW - 230, 34), Num.Dur(b.seconds) + " · power <b>" + Num.F(b.power) + "</b> · ~<color=#FFD36B>" + Num.F(Sim.QuestGold(S, b)) + "g</color>", sLS);
                if (done) Label(L(LW - 186, y + 24, 160, 80), "<color=#8CE07A><b>DONE</b></color>\n<size=" + F(18) + ">back tomorrow</size>", sSmall);
                else if (Btn(L(LW - 186, y + 26, 160, 74), "VIEW", sBtnSmall)) OpenQuest(1, i);
                y += 138;
            }

            // dungeon
            y = Section(y + 4, "Expedition");
            Card(y, 128);
            if (Sim.DungeonOpen(S))
            {
                Label(L(26, y + 8, LW - 230, 40), reg.dungeon, sBold, Pal.H("C58CFF"));
                Label(L(26, y + 46, LW - 230, 70), "Floor after floor, deeper is richer and deadlier. Stop any time and bring the loot home." + (S.deepest > 0 ? " Deepest: floor " + S.deepest + "." : ""), sLT, new Color(1, 1, 1, 0.8f));
                if (Btn(L(LW - 186, y + 26, 160, 74), "VIEW", sBtnSmall)) OpenQuest(2, 0);
            }
            else Label(L(26, y, LW - 52, 128), "<color=#bbbbbb>" + reg.dungeon + " opens after you beat <b>" + reg.quests[4].name + "</b>.</color>", sLS);
            y += 138;

            y = Section(y + 4, "Quests");
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                bool open = Sim.Unlocked(S, i);
                float h = open ? 162 : 80;
                Card(y, h);
                if (!open)
                {
                    Label(L(26, y, LW - 50, h), "<color=#bbbbbb>???  —  beat <b>" + reg.quests[i - 1].name + "</b> to reveal</color>", sLS);
                    y += h + 10;
                    continue;
                }
                string title = (q.boss ? "<color=#FF9A6B>BOSS · </color>" : "") + q.name + (S.wins[i] > 0 ? "  <color=#8CE07A>✓" + (S.wins[i] > 1 ? "×" + S.wins[i] : "") + "</color>" : "");
                Label(L(26, y + 8, LW - 220, 40), title, sBold);
                Label(L(26, y + 46, LW - 220, 32), q.blurb, sLS, new Color(1, 1, 1, 0.75f));
                Label(L(26, y + 80, LW - 50, 32), Num.Dur(q.seconds) + "  ·  power <b>" + Num.F(q.power) + "</b>  ·  favours <color=#" + ClassInfo.Hex(q.favored) + ">" + ClassInfo.Name(q.favored) + "</color>", sLS);
                Label(L(26, y + 114, LW - 50, 34), "Reward ~<color=#FFD36B><b>" + Num.F(Sim.QuestGold(S, q)) + "</b> gold</color> + gear + " + q.xp + " XP", sLS);
                if (Btn(L(LW - 186, y + 16, 160, 64), "VIEW", sBtnSmall)) OpenQuest(0, i);
                y += h + 10;
            }
            if (S.board < Sim.MaxBoard) { Label(L(20, y + 4, LW - 40, 60), "Upgrade the Quest Board in TAVERN to send more parties at once.", sSmall, new Color(1, 1, 1, 0.6f)); y += 70; }
            EndPanel(y);
        }

        void QuestDetailScreen()
        {
            var q = SelDef();
            float y = BeginPanel(q.name, Num.Dur(q.seconds) + " · power " + Num.F(q.power) + " · favours " + ClassInfo.Name(q.favored));
            Label(L(20, y, LW - 40, 60), "<i>" + q.blurb + "</i>", sSmall, Pal.H("F1E6C8"));
            y += 64;

            party.RemoveAll(id => { var h = S.HeroById(id); return h == null || !h.Home; });
            var list = PartyHeroes();
            var m = Skills.For(S, list);
            int meal = Sim.MealFor(S, list.Count);
            double pw = Sim.PartyPower(S, q, list, meal, m);
            double ch = Sim.Chance(S, q, list, meal, m);
            bool danger = list.Count > 0 && pw < q.power;

            Card(y, 254);
            Label(L(26, y + 10, LW - 52, 36), "Party power  <b>" + Num.F(pw) + "</b>  /  " + Num.F(q.power), sL);
            Bar(L(26, y + 52, LW - 52, 20), (float)(pw / (q.power * 1.5)), pw >= q.power ? Pal.H("8CE07A") : Pal.H("FF9A6B"));
            Color cc = ch > 0.75 ? Pal.H("8CE07A") : ch > 0.45 ? Pal.H("FFD36B") : Pal.H("FF7A6B");
            Label(L(26, y + 82, LW - 52, 40), "Success chance  <b><color=#" + ColorUtility.ToHtmlStringRGB(cc) + ">" + (list.Count == 0 ? "—" : Mathf.RoundToInt((float)ch * 100) + "%") + "</color></b>" +
                (list.Count > 0 ? "   ·   time " + Num.Time(Sim.Seconds(q, m)) : ""), sL);
            string mealTxt = S.kitchen <= 0 ? "<color=#bbbbbb>No kitchen: no meal before leaving</color>"
                : meal > 0 ? "<color=#FFB36B>" + Sim.MealName[meal] + " for everyone</color>  (" + list.Count + " meals)"
                : "<color=#bbbbbb>Not enough meals (" + Mathf.FloorToInt((float)S.meals) + "/" + list.Count + ")</color>";
            Label(L(26, y + 122, LW - 52, 34), mealTxt, sLS);
            string bonus = "";
            if (m.gold > 0.001f) bonus += "+" + Mathf.RoundToInt(m.gold * 100) + "% gold  ";
            if (m.xp > 0.001f) bonus += "+" + Mathf.RoundToInt(m.xp * 100) + "% XP  ";
            if (m.rarity > 0) bonus += "better loot  ";
            if (m.loot > 0.001f) bonus += "+" + Mathf.RoundToInt(m.loot * 100) + "% extra loot  ";
            Label(L(26, y + 156, LW - 52, 34), bonus.Length > 0 ? "<color=#8CE0FF>" + bonus + "</color>" : "<color=#bbbbbb>No skill or gear bonuses</color>", sLS);
            Label(L(26, y + 192, LW - 52, 50), danger ? "<color=#FF7A6B><b>Danger!</b> The party is too weak. Heroes may die if this fails.</color>" : list.Count > 0 ? "<color=#bbbbbb>If it fails, heroes come back wounded.</color>" : "Pick up to 3 heroes below.", sLS);
            y += 264;

            if (selKind == 2) { Label(L(20, y, LW - 40, 60), "<color=#C58CFF>After each floor you choose: go deeper or come home with the loot. A failed floor loses half of it.</color>", sSmall); y += 64; }
            bool full = S.active.Count >= S.board;
            if (full) { Label(L(20, y, LW - 40, 60), "<color=#FF9A6B>All parties are out. Wait for one to return, or upgrade the Quest Board.</color>", sSmall); y += 64; }
            if (Btn(L(6, y, (LW - 22) * 0.4f, 84), "BEST PARTY", sBtnSmall)) AutoParty();
            bool can = !full && list.Count > 0;
            if (Btn(L(6 + (LW - 22) * 0.4f + 10, y, (LW - 22) * 0.6f, 84), "SEND THE PARTY", can ? sBtn : sBtnOff) && can) { StartSelected(); EndPanel(y); return; }
            y += 96;

            y = Section(y, "Your heroes");
            if (S.heroes.Count == 0) { Label(L(20, y, LW - 40, 60), "No heroes yet. Hire adventurers in HEROES.", sSmall); y += 64; }
            var sorted = new List<Hero>(S.heroes);
            sorted.Sort((a, b) => a.Home != b.Home ? (b.Home ? 1 : -1) : Sim.Power(b).CompareTo(Sim.Power(a)));
            foreach (var h in sorted)
            {
                bool sel = party.Contains(h.id);
                GUI.color = sel ? Pal.H("9FE08A") : Color.white;
                Card(y, 104);
                GUI.color = Color.white;
                Badge(L(20, y + 20, 64, 64), h.cls);
                string fav = h.cls == q.favored ? " <color=#8CE07A>+25%</color>" : "";
                Label(L(98, y + 8, LW - 330, 40), "<b>" + h.Name + "</b>", new GUIStyle(sL) { clipping = TextClipping.Clip, wordWrap = false });
                Label(L(98, y + 50, LW - 330, 40), ClassInfo.Name(h.cls) + " Lv " + h.level + "  ·  power " + Num.F(Sim.Power(h)) + fav, sLS);
                string stat = h.status == 1 ? "<color=#bbbbbb>On a quest</color>" : h.status == 2 ? "<color=#FF9A6B>Wounded " + Num.Time(h.woundedUntil - Clock.Now) + "</color>" : h.status == 3 ? "<color=#bbbbbb>Busy " + Num.Time(h.busyUntil - Clock.Now) + "</color>" : null;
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

        // ------------------------------------------------------------------ tavern upgrades + requests
        float UpgradeCard(float y, string title, string desc, string next, double cost, bool maxed, System.Func<bool> buy, string doneToast = null)
        {
            Card(y, 150);
            Label(L(26, y + 8, LW - 250, 40), "<b>" + title + "</b>", sL);
            Label(L(26, y + 46, LW - 250, 56), desc, sLT, new Color(1, 1, 1, 0.78f));
            if (next != null) Label(L(26, y + 104, LW - 250, 36), next, sLS, Pal.H("8CE07A"));
            if (maxed) Label(L(LW - 212, y + 30, 190, 90), "<b>MAX</b>", sText, Pal.H("FFD36B"));
            else
            {
                bool can = S.gold >= cost;
                if (Btn(L(LW - 212, y + 30, 190, 90), "<size=" + F(19) + ">BUY</size>\n" + Num.F(cost), can ? sBtn : sBtnOff)) Bought(can && buy(), doneToast);
            }
            return y + 160;
        }

        void TavernScreen()
        {
            float y = BeginPanel("Your Tavern", "Income " + Num.F(Sim.Income(S)) + "/s  ·  bar " + Num.F(Sim.BarIncome(S)) + "/s  ·  rent " + Num.F(Sim.Rent(S)) + "/s");
            if (Sim.Buff(S) != 1.0) { Label(L(20, y, LW - 40, 40), (Sim.Buff(S) > 1 ? "<color=#8CE07A>" : "<color=#FF7A6B>") + S.buffName + ": income x" + Sim.Buff(S).ToString("0.##") + " for " + Num.Time(S.buffUntil - Clock.Now) + "</color>", sLS); y += 44; }

            y = Section(y, "Guest requests");
            if (S.requests.Count == 0) { Label(L(26, y, LW - 52, 50), "<color=#bbbbbb>No requests right now. Guests ask for things every few minutes.</color>", sLS); y += 56; }
            foreach (var r in S.requests.ToArray())
            {
                Card(y, 150);
                Label(L(26, y + 8, LW - 250, 90), "<b>" + r.who + "</b> " + r.text, sLT);
                string reward = (r.gold > 0 ? "<color=#FFD36B>" + Num.F(r.gold) + " gold</color>  " : "") + (r.scrap > 0 ? r.scrap + " scrap  " : "") + (r.item > 0 ? "<color=#" + Gear.RarityHex[r.item - 1] + ">" + Gear.RarityName[r.item - 1] + " item</color>" : "");
                Label(L(26, y + 100, LW - 250, 40), "Reward: " + reward + "   <color=#bbbbbb>" + Num.Time(r.expires - Clock.Now) + "</color>", sLS);
                bool can = Sim.CanFulfil(S, r);
                string btn = r.kind == 1 ? "SEND" : r.kind == 2 ? "CLAIM" : r.kind == 4 ? "PAY" : "SERVE";
                if (Btn(L(LW - 212, y + 30, 190, 90), btn, can ? sBtn : sBtnOff) && can)
                {
                    string got = Sim.Fulfil(S, r);
                    if (got != null) { Toast("Thank you! " + got); Sfx.I.Play("coins", 0.6f); S.Save(); }
                }
                y += 160;
            }

            y = Section(y + 6, "Upgrades");
            int bl = S.bar;
            double now = Sim.BarIncome(S); S.bar++; double nxt = Sim.BarIncome(S); S.bar = bl;
            y = UpgradeCard(y, "Common Room  ·  Lv " + S.bar, "Patrons drink, sing and pay. Every 25 levels income doubles.", "+" + Num.F(nxt - now) + " gold/s", Sim.BarCost(S), false, () => Sim.BuyBar(S));
            y = UpgradeCard(y, "Cellar  ·  Lv " + S.cellar + "/" + Sim.MaxCellar, "Better ale: +15% common room income per level.", S.cellar < Sim.MaxCellar ? "Bar income x" + (1 + 0.15 * (S.cellar + 1)).ToString("0.00") : null, Sim.CellarCost(S), S.cellar >= Sim.MaxCellar, () => Sim.BuyCellar(S));
            string kd = S.kitchen <= 0 ? "Tap the kitchen to cook meals. Each hero eats one before a quest." : "Pantry " + Sim.MealCap(S) + " meals. Dish: " + Sim.MealName[Sim.MealTier(S)] + ". Roast Boar at Lv 4, Royal Feast at Lv 8.";
            string kn = S.kitchen >= Sim.MaxKitchen ? null : S.kitchen == 0 ? "Hearty Stew: +10% quest power" : S.kitchen == 3 ? "Unlocks Roast Boar (+20%, more loot)" : S.kitchen == 7 ? "Unlocks Royal Feast (+30%, better loot)" : "+5 pantry space";
            y = UpgradeCard(y, S.kitchen <= 0 ? "Build the Kitchen" : "Kitchen  ·  Lv " + S.kitchen + "/" + Sim.MaxKitchen, kd, kn, Sim.KitchenCost(S), S.kitchen >= Sim.MaxKitchen, () => Sim.BuyKitchen(S), S.kitchen <= 0 ? "The kitchen is open! Tap it to cook." : null);
            y = UpgradeCard(y, "Quest Board  ·  " + S.board + "/" + Sim.MaxBoard + " parties", "How many parties can be out at the same time.", S.board < Sim.MaxBoard ? "+1 party slot" : null, Sim.BoardCost(S), S.board >= Sim.MaxBoard, () => Sim.BuyBoard(S));
            y = UpgradeCard(y, S.smith <= 0 ? "Build the Blacksmith" : "Blacksmith  ·  Lv " + S.smith + "/" + Sim.MaxSmith, S.smith <= 0 ? "A forge next to the tavern: upgrade gear with scrap and gold." : "Upgrades gear up to +" + Gear.MaxUp(S) + "." + (S.smith >= 2 ? " Reforges bonus stats." : " Reforging at Lv 2."), S.smith < Sim.MaxSmith ? "Gear up to +" + (S.smith + 1) * 2 + (S.smith == 1 ? ", reforging" : "") : null, Sim.SmithCost(S), S.smith >= Sim.MaxSmith, () => Sim.BuySmith(S), S.smith <= 0 ? "The forge is lit! (GEAR)" : null);
            y = UpgradeCard(y, "Bard Stage", S.bard > 0 ? "The bard turns your victories into Legends (see MORE)." : "A bard composes Legends about quests you beat 3 times (bosses once): permanent gold and success bonuses.", null, Sim.BardPrice(S), S.bard > 0, () => { bool ok = Sim.BuyBard(S); if (ok) foreach (var l in Legends.Check(S)) Toast("The bard composed " + l + "!"); return ok; }, "The bard takes the stage!");
            if (S.kitchen > 0)
                y = UpgradeCard(y, "Hire a Cook", S.cook ? "Keeps the pantry stocked, even while you're away (" + (Sim.CookRate(S) * 60).ToString("0.#") + " meals/min)." : "Cooks meals automatically, even while you're away.", null, Sim.CookPrice(S), S.cook, () => Sim.BuyCook(S), "The cook is hired!");
            y = UpgradeCard(y, "Hire a Brewer", S.brewer ? "Your brewer makes the common room earn 50% more." : "+50% common room income.", S.brewer ? null : "Bar income x1.5", Sim.BrewerPrice(S), S.brewer, () => Sim.BuyBrewer(S), "The brewer is hired!");

            y = Section(y + 6, "Guest rooms");
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                if (i > 0 && S.rooms[i - 1] < 0) { Label(L(26, y, LW - 52, 40), "<color=#bbbbbb>More rooms unlock as you build.</color>", sLS); y += 44; break; }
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
            if (t < 0) desc = "Build a straw cot so an adventurer can stay.";
            else
            {
                var tier = RoomTier.All[t];
                desc = (h == null ? "Vacant: hire someone at the door." : "Guest: " + h.Name + " (Lv " + h.level + ")") + "\nRent " + Num.F(tier.rent * Sim.CM(S) * Sim.RepMul(S)) + "/s · rest " + Mathf.RoundToInt(tier.restXp * (1 + S.region) * 60) + " XP/min";
            }
            string next = t < 0 ? "Straw Cot" : t < RoomTier.All.Length - 1 ? "Upgrade to " + RoomTier.All[t + 1].name : null;
            return UpgradeCard(y, title, desc, next, Sim.RoomCost(S, i), t >= RoomTier.All.Length - 1, () => Sim.BuyRoom(S, i), t < 0 ? "Room " + (i + 1) + " built!" : "Room " + (i + 1) + " is now a " + RoomTier.All[Mathf.Min(t + 1, 3)].name + "!");
        }

        void RoomScreen()
        {
            int t = S.rooms[selRoom];
            float y = BeginPanel("Guest Room " + (selRoom + 1), t < 0 ? "Dusty storage" : RoomTier.All[t].name);
            if (selRoom > 0 && S.rooms[selRoom - 1] < 0) { Label(L(20, y, LW - 40, 80), "Build room " + selRoom + " first.", sText); y += 90; }
            else y = RoomCard(y, selRoom);
            var h = S.InRoom(selRoom);
            if (h != null)
            {
                Card(y, 120);
                Badge(L(20, y + 24, 72, 72), h.cls, Skills.Pending(h) >= 0);
                Label(L(108, y + 14, LW - 300, 40), "<b>" + h.Name + "</b>", sL);
                Label(L(108, y + 56, LW - 300, 50), ClassInfo.Name(h.cls) + " Lv " + h.level + " · power " + Num.F(Sim.Power(h)), sLS);
                if (Btn(L(LW - 190, y + 26, 166, 68), "HERO", sBtnSmall)) { selHero = h.id; Open(Screen2.HeroDetail); }
                y += 130;
            }
            Label(L(20, y, LW - 40, 120), "<color=#cccccc>Better rooms attract stronger adventurers, pay more rent, and heroes resting in them gain XP faster.</color>", sSmall);
            y += 120;
            EndPanel(y);
        }

        // ------------------------------------------------------------------ more: prestige, legends, stats, settings
        void MoreScreen()
        {
            float y = BeginPanel("More");
            var reg = Sim.Reg(S);
            Card(y, 300);
            Label(L(26, y + 10, LW - 52, 44), "<b>Sell the Tavern</b>", sL, Pal.H("FFD36B"));
            var next = Regions.Get(Sim.NextRegion(S));
            string body = "Sell everything and open a new tavern" + (next != reg ? " at the <b>" + next.name + "</b> (" + next.sub.ToLower() + ")" : " here, with a bigger reputation") +
                ". You keep your Reputation (+10% gold each), your Legends, and your best hero with their gear.";
            Label(L(26, y + 54, LW - 52, 120), body, sLT);
            if (Sim.CanSell(S))
            {
                Label(L(26, y + 172, LW - 52, 40), "You'd gain <color=#FFD36B><b>+" + Sim.RepGain(S) + " Reputation</b></color> (from " + Num.F(S.runGold) + " gold earned)", sLS);
                if (Btn(L(26, y + 214, LW - 52, 72), "SELL THE TAVERN")) confirmSell = true;
            }
            else
            {
                Label(L(26, y + 172, LW - 52, 70), "<color=#FF9A6B>Defeat <b>" + reg.quests[9].name + "</b> to make your tavern famous enough to sell.</color>", sLT);
                Label(L(26, y + 240, LW - 52, 40), "Reputation now: <b>" + S.rep + "</b>", sLS);
            }
            y += 310;

            // legends
            y = Section(y, "Legends  <size=" + F(19) + "><color=#bbbbbb>+" + Mathf.RoundToInt((float)Legends.Gold(S) * 100) + "% gold · +" + (Legends.Success(S) * 100).ToString("0.#") + "% success</color></size>");
            if (S.bard <= 0) { Label(L(26, y, LW - 52, 60), "<color=#bbbbbb>Build the Bard Stage (TAVERN) and the bard will sing of your victories.</color>", sLS); y += 64; }
            for (int i = 0; i < reg.quests.Length; i++)
            {
                var q = reg.quests[i];
                bool has = S.legends.Contains(q.id);
                if (!Sim.Unlocked(S, i) && !has) continue;
                string bonus = q.boss ? "+10% gold, +2% success" : "+3% gold, +0.5% success";
                string txt = has ? "<color=#FFD36B>♪ The Ballad of " + q.name + "</color>  <color=#bbbbbb>" + bonus + "</color>" : "<color=#bbbbbb>" + q.name + ": " + Mathf.Min(S.wins[i], Legends.Need(q)) + "/" + Legends.Need(q) + " wins</color>";
                Label(L(26, y, LW - 52, 36), txt, sLS);
                y += 38;
            }
            int other = 0;
            foreach (var id in S.legends) { bool here = false; foreach (var q in reg.quests) if (q.id == id) here = true; if (!here) other++; }
            if (other > 0) { Label(L(26, y, LW - 52, 36), "<color=#FFD36B>+ " + other + " legends from earlier taverns</color>", sLS); y += 40; }
            y += 10;

            Card(y, 236);
            Label(L(26, y + 10, LW - 52, 40), "<b>Tavern records</b>", sL, Pal.H("FFE7A3"));
            int wins = 0; foreach (int w in S.wins) wins += w;
            string st = "Gold earned here: " + Num.F(S.runGold) + "\nGold earned ever: " + Num.F(S.totalGold) + "\nQuests won here: " + wins + "   ·   bosses slain: " + S.legendWins +
                        "\nTaverns sold: " + S.sells + "   ·   heroes fallen: " + S.fallen.Count + "   ·   deepest floor: " + S.deepest;
            Label(L(26, y + 52, LW - 52, 180), st, sLT);
            y += 246;

            Card(y, 120);
            float bw = (LW - 64) / 2;
            if (Btn(L(26, y + 24, bw, 72), S.sound ? "SOUND: ON" : "SOUND: OFF", S.sound ? sBtnSel : sBtnOff)) { S.sound = !S.sound; Sfx.I.Apply(S.sound); S.Save(); }
            if (Btn(L(38 + bw, y + 24, bw, 72), S.vibrate ? "VIBRATION: ON" : "VIBRATION: OFF", S.vibrate ? sBtnSel : sBtnOff)) { S.vibrate = !S.vibrate; S.Save(); }
            y += 130;

            Card(y, 560);
            Label(L(26, y + 10, LW - 52, 40), "<b>How to run a tavern</b>", sL, Pal.H("FFE7A3"));
            string help =
                "• Gold flows in all the time. While the game is closed you earn 60% of it, for up to 8 hours.\n" +
                "• Quests are the best source of gold and the only source of gear. Bounties change every day.\n" +
                "• Adventurers wait at the door: hire the ones you like into free rooms. Better rooms bring stronger ones, and heroes resting at home slowly gain XP.\n" +
                "• Equip weapons, armour and trinkets in HEROES. Sell or salvage the rest, and upgrade the best at the blacksmith.\n" +
                "• At levels 5, 10, 15, 20 and 25 heroes learn a skill: pick one of two.\n" +
                "• A failed quest wounds the party. If it was too hard for them, heroes can die.\n" +
                "• Slay the region boss, then sell the tavern for Reputation and move on.";
            Label(L(26, y + 52, LW - 52, 500), help, sLT);
            y += 570;
            Label(L(20, y, LW - 40, 40), GameInfo.Name + "  ·  v" + Application.version, sTiny, new Color(1, 1, 1, 0.5f));
            y += 50;
            EndPanel(y);
        }
    }
}
