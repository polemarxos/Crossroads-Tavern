using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>
    /// UI skin + layout helpers, the HUD, navigation, chips, world tags and dialogs.
    /// IMGUI on a 720-wide portrait canvas. Skin textures and icons live in Resources/UI (tools/make_ui.py),
    /// fonts in Resources/Fonts (Cardo for headings, Alegreya Sans for text).
    /// </summary>
    public partial class GameManager
    {
        float ui = 1f, stylesFor = -1f;
        Font fHead, fBody, fBold;
        readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, float> cardH = new Dictionary<string, float>();

        GUIStyle sTitle, sHead, sCardTitle, sBody, sSmall, sTiny, sBold, sBig, sCenter, sBadge;
        GUIStyle sBtn, sBtnSmall, sBtnG, sBtnR, sBtnOff, sBtnDark, sTabOn, sTabOff, sNav, sNavSel;
        GUIStyle sPanel, sCard, sCardHi, sParch, sTag, sTagHi, sPill, sTop, sNavBar, sToast, sBarBg, sBar;
        Texture2D tWhite;

        static readonly Color cCream = new Color(0.96f, 0.91f, 0.82f), cMuted = new Color(0.79f, 0.72f, 0.6f), cGold = new Color(1f, 0.83f, 0.42f);
        static readonly Color cGreen = new Color(0.6f, 0.88f, 0.48f), cRed = new Color(1f, 0.54f, 0.44f), cBlue = new Color(0.55f, 0.8f, 1f);

        float VW => UnityEngine.Screen.width / ui;
        float VH => UnityEngine.Screen.height / ui;
        float TopInset => (UnityEngine.Screen.height - UnityEngine.Screen.safeArea.yMax) / ui;
        float BottomInset => UnityEngine.Screen.safeArea.yMin / ui;
        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);
        int F(float px) => Mathf.Max(8, Mathf.RoundToInt(px * ui));

        const float TopH = 138, NavH = 118, ChipH = 84;
        float NavY => VH - NavH - BottomInset;
        float PanelTop => TopInset + TopH + 6;
        float PanelBottom => NavY - (S.active.Count > 0 ? ChipH + 12 : 8);

        float scroll, contentH, viewH;
        bool listDragged;
        Vector2 dragStart;

        // ------------------------------------------------------------------ skin
        Texture2D T(string n)
        {
            if (tex.TryGetValue(n, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("UI/" + n);
            if (t == null) { t = Texture2D.whiteTexture; }
            tex[n] = t;
            return t;
        }

        GUIStyle Skin(string t, int border, GUIStyle text = null, string down = null)
        {
            var s = text != null ? new GUIStyle(text) : new GUIStyle();
            s.border = new RectOffset(border, border, border, border);
            s.normal.background = s.hover.background = s.focused.background = T(t);
            s.active.background = down != null ? T(down) : T(t);
            return s;
        }

        GUIStyle TextStyle(Font f, int size, TextAnchor a = TextAnchor.UpperLeft, Color? c = null)
        {
            var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = F(size), alignment = a, wordWrap = true, richText = true, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            s.normal.textColor = c ?? cCream;
            return s;
        }

        void BuildStyles()
        {
            ui = Mathf.Min(UnityEngine.Screen.width / 720f, UnityEngine.Screen.height / 1280f);
            if (Mathf.Approximately(stylesFor, ui) && sBody != null) return;
            stylesFor = ui;
            if (fHead == null)
            {
                fHead = Resources.Load<Font>("Fonts/HeadFont");
                fBody = Resources.Load<Font>("Fonts/BodyFont");
                fBold = Resources.Load<Font>("Fonts/BodyBold");
                if (fBody == null) fBody = GUI.skin.label.font;
                if (fBold == null) fBold = fBody;
                if (fHead == null) fHead = fBold;
                tWhite = Texture2D.whiteTexture;
            }
            sTitle = TextStyle(fHead, 36, TextAnchor.MiddleLeft, cGold);
            sHead = TextStyle(fHead, 28, TextAnchor.UpperLeft, cGold);
            sCardTitle = TextStyle(fBold, 25);
            sBody = TextStyle(fBody, 23);
            sSmall = TextStyle(fBody, 20, TextAnchor.UpperLeft, cMuted);
            sTiny = TextStyle(fBody, 17, TextAnchor.UpperLeft, cMuted);
            sBold = TextStyle(fBold, 23);
            sBig = TextStyle(fBold, 54, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.7f));
            sCenter = TextStyle(fBody, 23, TextAnchor.MiddleCenter);
            sBadge = TextStyle(fBold, 24, TextAnchor.MiddleCenter, Color.white);

            var bt = TextStyle(fBold, 24, TextAnchor.MiddleCenter, new Color(0.24f, 0.13f, 0.03f));
            sBtn = Skin("btn", 18, bt, "btn_down");
            sBtnSmall = Skin("btn", 18, TextStyle(fBold, 20, TextAnchor.MiddleCenter, new Color(0.24f, 0.13f, 0.03f)), "btn_down");
            sBtnG = Skin("btn_green", 18, TextStyle(fBold, 21, TextAnchor.MiddleCenter, Color.white), "btn_down");
            sBtnR = Skin("btn_red", 18, TextStyle(fBold, 21, TextAnchor.MiddleCenter, Color.white), "btn_down");
            sBtnOff = Skin("btn_off", 18, TextStyle(fBold, 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f)));
            sBtnDark = Skin("btn_dark", 18, TextStyle(fBold, 20, TextAnchor.MiddleCenter, cCream), "btn_down");
            sTabOn = Skin("tab_on", 16, TextStyle(fBold, 19, TextAnchor.MiddleCenter, new Color(0.24f, 0.13f, 0.03f)));
            sTabOff = Skin("tab_off", 16, TextStyle(fBold, 19, TextAnchor.MiddleCenter, cMuted), "tab_on");
            sNav = Skin("btn_dark", 18, TextStyle(fBold, 17, TextAnchor.LowerCenter, cMuted), "tab_on");
            sNav.padding = new RectOffset(0, 0, 0, F(10));
            sNavSel = Skin("tab_on", 16, TextStyle(fBold, 17, TextAnchor.LowerCenter, new Color(0.24f, 0.13f, 0.03f)));
            sNavSel.padding = sNav.padding;
            foreach (var s in new[] { sBtn, sBtnSmall, sBtnG, sBtnR, sBtnOff, sBtnDark, sTabOn, sTabOff })
                s.padding = new RectOffset(F(8), F(8), F(4), F(6));

            sPanel = Skin("panel", 30);
            sCard = Skin("card", 18);
            sCardHi = Skin("card_hi", 18);
            sParch = Skin("parch", 16);
            sTag = Skin("tag", 26);
            sTagHi = Skin("tag_hi", 26);
            sPill = Skin("pill", 26);
            sTop = Skin("topbar", 6);
            sNavBar = Skin("navbar", 6);
            sToast = Skin("toast", 20);
            sBarBg = Skin("bar_bg", 22);
            sBar = Skin("bar", 22);
        }

        // ------------------------------------------------------------------ drawing helpers
        /// <summary>Text with a soft drop shadow (same layout for both layers).</summary>
        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");
            st.normal.textColor = new Color(0, 0, 0, 0.6f);
            float o = Mathf.Max(1f, 1.6f * ui);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), plain, st);
            st.normal.textColor = col ?? c;
            GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        /// <summary>Flowing text at local (virtual) coordinates; returns its height so the next line can follow.</summary>
        float Txt(float x, float y, float w, string s, GUIStyle st, Color? c = null)
        {
            float h = st.CalcHeight(new GUIContent(s), w * ui) / ui;
            Label(L(x, y, w, h + 2), s, st, c);
            return h;
        }

        void Icon(string n, Rect r, Color? tint = null)
        {
            GUI.color = tint ?? Color.white;
            GUI.DrawTexture(r, T("i_" + n), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }

        GUIStyle sPriceOn, sPriceOff;

        /// <summary>A button showing a coin and a price. The label has no background, so there's no box inside the box.</summary>
        bool PriceBtn(Rect r, double cost, bool can, string prefix = "")
        {
            if (sPriceOn == null)
            {
                sPriceOn = TextStyle(fBold, 24, TextAnchor.MiddleCenter, new Color(0.24f, 0.13f, 0.03f));
                sPriceOff = TextStyle(fBold, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f));
            }
            bool hit = Btn(r, "", can ? sBtn : sBtnOff);
            Icon("coin", new Rect(r.x + 14 * ui, r.y + r.height / 2 - 15 * ui, 30 * ui, 30 * ui), can ? Color.white : new Color(1, 1, 1, 0.5f));
            GUI.Label(new Rect(r.x + 46 * ui, r.y, r.width - 54 * ui, r.height), prefix + Num.F(cost), can ? sPriceOn : sPriceOff);
            return hit && can;
        }

        bool Btn(Rect r, string s, GUIStyle st = null)
        {
            if (GUI.Button(r, s, st ?? sBtn) && !listDragged) { Sfx.I.Play("ui", 0.5f); return true; }
            return false;
        }

        void Bar(Rect r, float t, Color fill)
        {
            GUI.Box(r, GUIContent.none, sBarBg);
            t = Mathf.Clamp01(t);
            if (t > 0.01f)
            {
                GUI.color = fill;
                GUI.Box(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * t), r.height), GUIContent.none, sBar);
                GUI.color = Color.white;
            }
        }

        static string ClassIcon(HeroClass c) => c == HeroClass.Warrior ? "warrior" : c == HeroClass.Ranger ? "ranger" : c == HeroClass.Cleric ? "cleric" : c == HeroClass.Rogue ? "rogue" : "mage";

        void Badge(Rect r, HeroClass c, bool alert = false)
        {
            GUI.color = ClassInfo.Col(c) * 0.9f + new Color(0, 0, 0, 0.1f);
            GUI.DrawTexture(r, T("round"));
            GUI.color = new Color(0, 0, 0, 0.25f);
            GUI.DrawTexture(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.08f, r.width * 0.84f, r.height * 0.84f), T("round"));
            GUI.color = Color.white;
            Icon(ClassIcon(c), new Rect(r.x + r.width * 0.18f, r.y + r.height * 0.18f, r.width * 0.64f, r.height * 0.64f));
            if (alert)
            {
                var d = new Rect(r.xMax - r.width * 0.36f, r.y - r.height * 0.08f, r.width * 0.44f, r.width * 0.44f);
                Icon("star", d);
            }
        }

        void Dim(float a)
        {
            GUI.color = new Color(0.03f, 0.02f, 0.01f, a);
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), tWhite);
            GUI.color = Color.white;
        }

        void Divider(float x, float y, float w)
        {
            GUI.DrawTexture(L(x, y, w, w / 16f), T("divider"), ScaleMode.StretchToFill);
        }

        bool BlocksPointer(Vector2 screenPos)
        {
            float y = (UnityEngine.Screen.height - screenPos.y) / ui;
            var gp = new Vector2(screenPos.x, UnityEngine.Screen.height - screenPos.y);
            foreach (var r in tagRects) if (r.Contains(gp)) return true;
            return y < TopInset + TopH || y > PanelBottom;
        }

        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ------------------------------------------------------------------ main
        void OnGUI()
        {
            if (S == null) return;
            BuildStyles();
            if (Event.current.type == EventType.MouseDown) listDragged = false;

            if (screen == Screen2.None && !Modal) { WorldLabels(); FlushTags(); }
            Popups();
            TopBar();
            Tutorial();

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
            TipJar();
            Nav();
            Toasts();

            if (confirmSell) SellDialog();
            else if (welcome) WelcomeDialog();
            else if (reveal != null) RevealDialog();
            else if (dungeonChoice != null) DungeonDialog();
            else if (evt != null) EventDialog();
            else if (loginOpen) LoginDialog();
            else if (storyOpen != null) StoryDialog();
            else if (dice != null) DiceDialog();
        }

        void TopBar()
        {
            float y = TopInset;
            GUI.Box(R(-10, -10, VW + 20, y + TopH + 10), GUIContent.none, sTop);
            GUI.color = new Color(0.79f, 0.6f, 0.27f);
            GUI.DrawTexture(R(0, y + TopH - 3, VW, 3), tWhite);
            GUI.color = Color.white;

            var reg = Sim.Reg(S);
            float hr = DayTime.Hour;
            var wx = Weather.Now(S);
            string sub = S.tavernName.ToUpper() + "  ·  " + DayTime.Phase(hr) + " " + System.DateTime.Now.ToString("HH:mm") + (wx != Wx.Clear ? " · " + Weather.Name(wx) : "") + "  ·  Rank " + S.rank;
            Label(R(20, y + 6, VW - 40, 26), sub, TextStyle(fBold, 16, TextAnchor.MiddleCenter, cMuted));

            Icon("coin", R(18, y + 40, 64, 64));
            Label(R(90, y + 30, 360, 62), Num.F(S.gold), sBig);
            string inc = "+" + Num.F(Sim.Income(S)) + " / sec";
            double b = Sim.Buff(S);
            if (DayTime.IncomeMul > 1) inc += "  <color=#FFB36B>" + (DayTime.Evening ? "evening rush" : "late crowd") + "</color>";
            var wxi = Weather.Now(S);
            if (Weather.IncomeMul(wxi) > 1) inc += "  <color=#8CC8FF>" + Weather.Name(wxi).ToLower() + " +" + Mathf.RoundToInt((float)(Weather.IncomeMul(wxi) - 1) * 100) + "%</color>";
            if (b != 1.0) inc += b > 1 ? "  <color=#9BE07A>x" + b.ToString("0.##") + "</color>" : "  <color=#FF8A70>x" + b.ToString("0.##") + "</color>";
            Label(R(92, y + 90, 360, 30), inc, TextStyle(fBody, 21, TextAnchor.MiddleLeft, cMuted));

            // resource pills on the right
            float px = VW - 16, py = y + 38;
            Pill(ref px, py, "hero", S.heroes.FindAll(h => h.Home).Count + "/" + S.heroes.Count);
            if (S.kitchen > 0) Pill(ref px, py, "meal", Mathf.FloorToInt((float)S.meals) + "/" + Sim.MealCap(S));
            px = VW - 16; py += 46;
            Pill(ref px, py, "scrap", S.scrap.ToString());
            if (S.rep > 0) Pill(ref px, py, "star", S.rep.ToString());
        }

        void Pill(ref float right, float y, string icon, string text)
        {
            var st = TextStyle(fBold, 21, TextAnchor.MiddleLeft, cCream);
            float w = st.CalcSize(new GUIContent(text)).x / ui + 62;
            var r = R(right - w, y, w, 40);
            GUI.Box(r, GUIContent.none, sPill);
            Icon(icon, R(right - w + 8, y + 4, 32, 32));
            Label(R(right - w + 44, y, w - 48, 40), text, st);
            right -= w + 8;
        }

        void Tutorial()
        {
            string t = TutorialText();
            if (t == null || screen != Screen2.None || Modal) return;
            float y = TopInset + TopH + 12;
            float h = sBody.CalcHeight(new GUIContent(t), (VW - 140) * ui) / ui + 26;
            GUI.color = new Color(1, 1, 1, 0.9f + Mathf.Sin(Time.time * 4f) * 0.1f);
            GUI.Box(R(24, y, VW - 48, h), GUIContent.none, sParch);
            GUI.color = Color.white;
            Icon("quest", R(36, y + h / 2 - 22, 44, 44));
            GUI.Label(R(92, y + 13, VW - 140, h - 20), t, TextStyle(fBody, 23, TextAnchor.MiddleLeft, new Color(0.25f, 0.15f, 0.07f)));
        }

        void Toasts()
        {
            float y = TopInset + TopH + (TutorialText() != null && screen == Screen2.None ? 120 : 14);
            foreach (var t in toasts)
            {
                float a = Mathf.Clamp01(Mathf.Min(t.t * 5f, (4f - t.t) * 2f));
                float h = sBody.CalcHeight(new GUIContent(t.text), (VW - 150) * ui) / ui + 26;
                GUI.color = new Color(1, 1, 1, a);
                GUI.Box(R(30, y, VW - 60, h), GUIContent.none, sToast);
                Icon("bell", R(42, y + h / 2 - 20, 40, 40), new Color(1, 1, 1, a));
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(R(92, y + 13, VW - 150, h - 20), t.text, TextStyle(fBody, 23, TextAnchor.MiddleLeft, cCream));
                GUI.color = Color.white;
                y += h + 8;
            }
        }

        void Popups()
        {
            var st = TextStyle(fBold, 34, TextAnchor.MiddleCenter);
            foreach (var p in popups)
            {
                var sp = view.ToScreen(p.world);
                Vector2 pos = new Vector2(sp.x / ui, (UnityEngine.Screen.height - sp.y) / ui);
                float a = Mathf.Clamp01((1.4f - p.t) * 2f);
                Label(R(pos.x - 160, pos.y - 30 - p.t * 90, 320, 60), p.text, st, new Color(p.col.r, p.col.g, p.col.b, a));
            }
        }

        // ------------------------------------------------------------------ world tags
        readonly List<Rect> tagRects = new List<Rect>();

        void WorldLabels()
        {
            if (Event.current.type == EventType.Repaint) tagRects.Clear();
            for (int i = 0; i < RoomTier.Slots; i++)
            {
                int t = S.rooms[i];
                bool canBuild = t < 0 && (i == 0 || S.rooms[i - 1] >= 0);
                if (t < 0 && !canBuild) continue;
                string txt;
                if (t < 0) txt = "<b>Build a room</b>\n" + Num.F(Sim.RoomCost(S, i)) + " gold";
                else
                {
                    var h = S.InRoom(i);
                    txt = "<b>" + RoomTier.All[t].name + "</b>\n" + (h == null ? "<color=#C9B79A>vacant</color>" : !h.Home && h.status != 2 ? "<color=#C9B79A>" + h.first + " is away</color>" : h.first + " · Lv " + h.level);
                }
                int slot = i;
                if (WorldTag(view.RoomLabelPoint(i), txt, t < 0 ? "tavern" : null, t < 0 && S.gold >= Sim.RoomCost(S, i))) { selRoom = slot; Open(Screen2.Room); }
            }
            WorldTag(view.CommonPoint, "<b>Common Room</b> · Lv " + S.bar, null, false);
            WorldTag(view.SignPoint + new Vector3(0, 0.5f, 0), "<color=#FFD36B><b>" + S.tavernName + "</b></color>", null, false);
            if (S.requests.Count > 0)
                if (WorldTag(view.CommonPoint + new Vector3(0, -0.75f, 0), "<b>" + S.requests.Count + (S.requests.Count == 1 ? " guest needs" : " guests need") + " you!</b>  Tap", "bell", true)) Open(Screen2.Tavern);
            if (WorldTag(view.KitchenPoint, S.kitchen > 0 ? "<b>Kitchen</b> · Lv " + S.kitchen : "<b>Build the kitchen</b>\n" + Num.F(Sim.KitchenCost(S)) + " gold", S.kitchen > 0 ? "meal" : "tavern", S.kitchen <= 0 && S.gold >= Sim.KitchenCost(S)) && S.kitchen <= 0) Open(Screen2.Tavern);
            WorldTag(view.CellarPoint, "<b>Cellar</b> · Lv " + S.cellar, null, false);
            bool ret = S.active.Exists(a => Sim.Done(a));
            if (WorldTag(view.BoardPoint, ret ? "<b>Party back!</b>" : "<b>Quest board</b>", "quest", ret)) Open(Screen2.Quests);
            if (S.candidates.Count > 0 && Sim.FreeRoom(S) >= 0)
                if (WorldTag(view.DoorPoint, "<b>" + S.candidates.Count + " at the door</b>", "hero", true)) Open(Screen2.Heroes);
            for (int w = 0; w < Wonders.Count; w++)
                if ((Wonders.Lv(S, w) > 0 || S.wonderBuild == w) && WorldTag(view.WonderPoint(w), "<b>" + Wonders.Name[w] + "</b>" + (S.wonderBuild == w ? " · building" : " · " + Wonders.Lv(S, w) + "/5"), Wonders.Icon[w], false)) Open(Screen2.Tavern);
            if (S.yard > 0 && WorldTag(view.YardPoint, "<b>Training Yard</b> · Lv " + S.yard, "dummy", false)) Open(Screen2.Tavern);
            if (WorldTag(view.StablePoint, S.stable > 0 ? "<b>Stable</b> · " + S.horses.Count + " horses" : "<b>Build a stable</b>", "star", false)) Open(Screen2.Tavern);
            if (S.smith > 0) if (WorldTag(view.SmithPoint, "<b>Blacksmith</b> · Lv " + S.smith, "scrap", false)) { Open(Screen2.Gear); gearTab = 1; }
            if (Sim.MerchantHere(S)) if (WorldTag(view.MerchantPoint, "<b>Merchant</b>  " + Num.Time(S.merchantUntil - Clock.Now), "chest", true)) { Open(Screen2.Gear); gearTab = 2; }
        }

        class Tag { public Vector2 p; public string txt, icon; public bool hi; public Rect r; }
        readonly List<Tag> tags = new List<Tag>();
        readonly Dictionary<string, int> tagHits = new Dictionary<string, int>();

        /// <summary>
        /// A label pinned to a point in the 3D tavern. Labels are collected first and drawn by FlushTags,
        /// which pushes overlapping ones apart. Returns true when the label was tapped (last frame's layout).
        /// </summary>
        bool WorldTag(Vector3 world, string txt, string icon, bool highlight)
        {
            var sp = view.ToScreen(world);
            if (sp.z < 0) return false;
            tags.Add(new Tag { p = new Vector2(sp.x / ui, (UnityEngine.Screen.height - sp.y) / ui), txt = txt, icon = icon, hi = highlight });
            string k = TagKey(txt);
            if (tagHits.TryGetValue(k, out int f) && f == Time.frameCount) { tagHits.Remove(k); return true; }
            return false;
        }

        static string TagKey(string t) => System.Text.RegularExpressions.Regex.Replace(t, "[0-9:.,]", "");

        void FlushTags()
        {
            var placed = new List<Rect>();
            tags.Sort((a, b) => a.p.y.CompareTo(b.p.y));
            foreach (var t in tags)
            {
                var st = TextStyle(fBody, 19, TextAnchor.MiddleCenter, t.hi ? new Color(0.24f, 0.13f, 0.03f) : cCream);
                st.wordWrap = false;
                var size = st.CalcSize(new GUIContent(t.txt)) / ui;
                float iw = t.icon != null ? 30 : 0;
                float w = Mathf.Max(110, size.x + 36 + iw), h = size.y + 14;
                float x = Mathf.Clamp(t.p.x, w / 2 + 4, VW - w / 2 - 4), y = t.p.y;
                var r = new Rect(x - w / 2, y - h / 2, w, h);
                for (int guard = 0; guard < 12; guard++)
                {
                    bool hit = false;
                    foreach (var o in placed)
                        if (o.Overlaps(new Rect(r.x - 4, r.y - 3, r.width + 8, r.height + 6))) { r.y = o.yMax + 4; hit = true; }
                    if (!hit) break;
                }
                if (r.y < TopInset + TopH + 6 || r.yMax > NavY - 6) continue;
                placed.Add(r);
                t.r = R(r.x, r.y, r.width, r.height);
                GUI.color = t.hi ? new Color(1, 1, 1, 0.85f + 0.15f * Mathf.Sin(Time.time * 5f)) : new Color(1, 1, 1, 0.92f);
                GUI.Box(t.r, GUIContent.none, t.hi ? sTagHi : sTag);
                GUI.color = Color.white;
                if (Event.current.type == EventType.Repaint) tagRects.Add(t.r);
                if (t.icon != null) Icon(t.icon, R(r.x + 12, r.y + h / 2 - 13, 26, 26));
                GUI.Label(R(r.x + iw + 6, r.y, r.width - iw - 12, h), t.txt, st);
                if (GUI.Button(t.r, GUIContent.none, GUIStyle.none)) tagHits[TagKey(t.txt)] = Time.frameCount + 1;
            }
            tags.Clear();
        }

        // ------------------------------------------------------------------ nav + chips
        void Nav()
        {
            float y = NavY;
            GUI.Box(R(-10, y - 8, VW + 20, NavH + BottomInset + 30), GUIContent.none, sNavBar);
            GUI.color = new Color(0.79f, 0.6f, 0.27f);
            GUI.DrawTexture(R(0, y - 8, VW, 3), tWhite);
            GUI.color = Color.white;
            string[] names = { "Quests", "Heroes", "Gear", "Tavern", "More" };
            string[] icons = { "quest", "hero", "gear", "tavern", "more" };
            Screen2[] scr = { Screen2.Quests, Screen2.Heroes, Screen2.Gear, Screen2.Tavern, Screen2.More };
            float w = (VW - 20 - 8 * 4) / 5f;
            for (int i = 0; i < 5; i++)
            {
                bool sel = screen == scr[i] || (i == 0 && screen == Screen2.QuestDetail) || (i == 1 && screen == Screen2.HeroDetail) || (i == 3 && screen == Screen2.Room);
                bool dot = i == 0 ? S.active.Exists(a => Sim.Done(a))
                    : i == 1 ? (S.candidates.Count > 0 && Sim.FreeRoom(S) >= 0) || S.heroes.Exists(h => Skills.Pending(h) >= 0)
                    : i == 2 ? Sim.MerchantHere(S)
                    : i == 3 ? S.requests.Exists(r => Sim.CanFulfil(S, r)) || CheapestUpgrade() <= S.gold
                    : Sim.CanSell(S) || Achievements.Claimable(S) > 0;
                var r = R(10 + i * (w + 8), y + 6, w, NavH - 16);
                if (Btn(r, names[i], sel ? sNavSel : sNav)) { if (sel) screen = Screen2.None; else Open(scr[i]); }
                Icon(icons[i], R(10 + i * (w + 8) + w / 2 - 25, y + 14, 50, 50));
                if (dot) { GUI.color = new Color(1, 1, 1, 0.75f + 0.25f * Mathf.Sin(Time.time * 5)); Icon("star", R(10 + i * (w + 8) + w - 34, y + 8, 28, 28)); GUI.color = Color.white; }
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
            float y = NavY - ChipH - 8;
            int n = S.active.Count;
            float w = (VW - 20 - 10 * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var a = S.active[i];
                var q = Sim.DefFor(S, a);
                bool done = Sim.Done(a);
                float x = 10 + i * (w + 10);
                var r = R(x, y, w, ChipH);
                var nameSt = TextStyle(fBody, 17, TextAnchor.MiddleCenter, Color.white);
                nameSt.wordWrap = false; nameSt.clipping = TextClipping.Clip;
                if ((a.kind == 2 && a.waiting) || done)
                {
                    GUI.color = new Color(1, 1, 1, 0.88f + 0.12f * Mathf.Sin(Time.time * 6f));
                    string head = a.kind == 2 ? (a.waiting ? "Floor " + a.floor + " cleared" : "Floor " + a.floor + " done") : "Party returned!";
                    bool hit = GUI.Button(r, GUIContent.none, sBtnG) && !listDragged;
                    GUI.color = Color.white;
                    Icon("chest", R(x + 8, y + ChipH / 2 - 22, 44, 44));
                    Label(R(x + 56, y + 8, w - 64, 34), "<b>" + head + "</b>", TextStyle(fBold, 21, TextAnchor.MiddleCenter, Color.white));
                    Label(R(x + 56, y + 42, w - 64, 30), q.name, nameSt);
                    if (hit) { Sfx.I.Play("ui", 0.5f); if (a.kind == 2 && a.waiting) dungeonChoice = a; else Collect(a); return; }
                }
                else
                {
                    GUI.Box(r, GUIContent.none, sCard);
                    float prog = (float)((Clock.Now - a.start) / System.Math.Max(1, a.end - a.start));
                    Icon("clock", R(x + 10, y + 12, 34, 34));
                    Label(R(x + 48, y + 8, w - 56, 26), q.name, new GUIStyle(nameSt) { alignment = TextAnchor.MiddleLeft, normal = { textColor = cMuted } });
                    Label(R(x + 48, y + 32, w - 56, 26), "<b>" + Num.Time(a.end - Clock.Now) + "</b>" + (a.repeat ? "  <color=#9BE07A>repeat</color>" : ""), TextStyle(fBold, 21, TextAnchor.MiddleLeft, cGold));
                    Bar(R(x + 12, y + ChipH - 24, w - 24, 14), prog, cGold);
                    if (a.kind == 0 && S.questMaster && GUI.Button(r, GUIContent.none, GUIStyle.none) && !listDragged)
                    {
                        a.repeat = !a.repeat;
                        Toast(a.repeat ? "The Quest Master will send them again: " + q.name : "This party will come home and stay: " + q.name);
                        Sfx.I.Play("ui", 0.5f); S.Save();
                    }
                }
            }
        }

        // ------------------------------------------------------------------ panels + cards
        Rect PanelRect() => R(10, PanelTop, VW - 20, PanelBottom - PanelTop);

        float BeginPanel(string title, string subtitle = null, string icon = null)
        {
            GUI.Box(PanelRect(), GUIContent.none, sPanel);
            float x = 10, y = PanelTop;
            float tx = x + 26;
            if (icon != null) { Icon(icon, R(x + 22, y + 14, 50, 50)); tx += 58; }
            Label(R(tx, y + 12, VW - tx - 110, 54), title, sTitle);
            if (Btn(R(VW - 10 - 86, y + 14, 66, 56), "X", sBtnDark))
            {
                if (screen == Screen2.QuestDetail) Open(Screen2.Quests);
                else if (screen == Screen2.HeroDetail) Open(Screen2.Heroes);
                else screen = Screen2.None;
                scroll = 0;
            }
            float head = 74;
            if (subtitle != null)
            {
                float sh = sSmall.CalcHeight(new GUIContent(subtitle), (VW - 72) * ui) / ui;
                Label(R(x + 26, y + 66, VW - 72, sh + 2), subtitle, sSmall);
                head = 74 + sh + 6;
            }
            Divider(x + 24, y + head - 4, VW - 68);
            head += 26;

            var area = R(x + 10, y + head, VW - 40, PanelBottom - PanelTop - head - 14);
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
            contentH = y + scroll + 16;
            GUI.EndGroup();
            if (contentH > viewH)
            {
                float frac = viewH / contentH, pos = scroll / Mathf.Max(1, contentH - viewH);
                float trackH = viewH - 20, barH = Mathf.Max(40, trackH * frac);
                GUI.color = new Color(0.79f, 0.6f, 0.27f, 0.5f);
                GUI.DrawTexture(R(VW - 22, PanelBottom - 14 - viewH + 10 + (trackH - barH) * pos, 5, barH), T("round"));
                GUI.color = Color.white;
            }
        }

        float LW => VW - 40;
        Rect L(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);

        float Section(float y, string title, string note = null)
        {
            float h = Txt(14, y + 6, LW - 28, title + (note != null ? "  <size=" + F(18) + "><color=#C9B79A>" + note + "</color></size>" : ""), sHead);
            return y + h + 14;
        }

        /// <summary>
        /// A list card: optional icon on the left, a bold title and wrapped lines, room on the right for buttons.
        /// Heights are measured, so long text never overlaps. Returns the card's top; height via out.
        /// </summary>
        /// <summary>Card line tokens: BAR reserves a row for a progress bar, Gap(px) reserves space for buttons/fields.</summary>
        const string BAR = "\u0001";
        static string Gap(int px) => "\u0002" + px;
        readonly Dictionary<string, List<float>> slots = new Dictionary<string, List<float>>();
        float Slot(string key, int i) => slots.TryGetValue(key, out var l) && i < l.Count ? l[i] : 0f;

        float Card(string key, float y, string icon, string title, IList<string> lines, float rightW, out float h, GUIStyle bg = null, Color? iconTint = null, float minH = 96)
        {
            if (!cardH.TryGetValue(key, out h)) h = minH;
            GUI.Box(L(4, y, LW - 8, h), GUIContent.none, bg ?? sCard);
            float x = 22;
            if (icon != null) { if (icon != "_") Icon(icon, L(18, y + 16, 54, 54), iconTint); x = 84; }
            float w = LW - x - rightW - 20;
            float ty = y + 14;
            if (!string.IsNullOrEmpty(title)) ty += Txt(x, ty, w, title, sCardTitle) + 2;
            if (!slots.TryGetValue(key, out var sl)) { sl = new List<float>(); slots[key] = sl; }
            sl.Clear();
            if (lines != null)
                foreach (var l in lines)
                {
                    if (string.IsNullOrEmpty(l)) continue;
                    if (l == BAR) { sl.Add(ty + 6); ty += 32; continue; }
                    if (l[0] == '\u0002') { sl.Add(ty + 4); ty += int.Parse(l.Substring(1)) + 8; continue; }
                    ty += Txt(x, ty, w, l, sSmall) + 2;
                }
            float nh = Mathf.Max(minH, ty - y + 14);
            cardH[key] = nh;
            h = nh;
            return y;
        }

        /// <summary>A button vertically centred on the right side of a card.</summary>
        Rect RightBtn(float top, float h, float w = 180, float bh = 74, int index = 0, int count = 1)
        {
            float total = count * bh + (count - 1) * 8;
            float y = top + (h - total) / 2 + index * (bh + 8);
            return L(LW - w - 18, y, w, bh);
        }

        // ------------------------------------------------------------------ dialogs
        Rect DialogBox(float h, out float y, string title, string icon = null)
        {
            Dim(0.65f);
            y = Mathf.Max(TopInset + 10, (VH - h) / 2);
            var r = R(30, y, VW - 60, h);
            GUI.Box(r, GUIContent.none, sPanel);
            float tx = 60;
            if (icon != null) { Icon(icon, R(VW / 2 - 32, y + 16, 64, 64)); }
            Label(R(50, y + (icon != null ? 82 : 22), VW - 100, 56), title, TextStyle(fHead, 34, TextAnchor.MiddleCenter, cGold));
            Divider(80, y + (icon != null ? 140 : 80), VW - 160);
            return r;
        }

        float DT(float y, string s, GUIStyle st = null, Color? c = null)
        {
            st = st ?? TextStyle(fBody, 23, TextAnchor.UpperCenter);
            float h = st.CalcHeight(new GUIContent(s), (VW - 140) * ui) / ui;
            Label(R(70, y, VW - 140, h + 2), s, st, c);
            return y + h + 8;
        }

        void SellDialog()
        {
            var lines = PrestigeLines(false);
            var st = TextStyle(fBody, 20, TextAnchor.UpperCenter);
            float listH = 0;
            foreach (var l in lines) listH += st.CalcHeight(new GUIContent(l), (VW - 140) * ui) / ui + 8;
            float h = Mathf.Min(VH - TopInset - 40, 330 + listH);
            DialogBox(h, out float y, "Sell the tavern?", "trophy");
            float ty = y + 120;
            foreach (var l in lines) ty = DT(ty, l, st);
            float bw = (VW - 140 - 20) / 2;
            if (Btn(R(70, y + h - 110, bw, 84), "Cancel", sBtnOff)) confirmSell = false;
            if (Btn(R(90 + bw, y + h - 110, bw, 84), "Sell")) DoSell();
        }

        void WelcomeDialog()
        {
            var rep = awayRep;
            if (rep == null) { welcome = false; return; }
            var lines = new List<string>();
            if (rep.won + rep.lost > 0) lines.Add("The Quest Master ran <b>" + (rep.won + rep.lost) + "</b> quest" + (rep.won + rep.lost == 1 ? "" : "s") + ": <color=#9BE07A>" + rep.won + " won</color>" + (rep.lost > 0 ? ", <color=#FF8A70>" + rep.lost + " lost</color>" : "") + (rep.items > 0 ? " · " + rep.items + " items" : ""));
            if (rep.levels > 0) lines.Add("<b>" + rep.levels + "</b> level-up" + (rep.levels == 1 ? "" : "s") + " from resting");
            int show = Mathf.Min(rep.lines.Count, 7);
            for (int i = 0; i < show; i++) lines.Add(rep.lines[i]);
            if (rep.lines.Count > show) lines.Add("<color=#C9B79A>…and " + (rep.lines.Count - show) + " more</color>");
            int back = S.active.FindAll(a => Sim.Done(a)).Count;
            if (back > 0) lines.Add("<color=#9BE07A>" + (back == 1 ? "A party is waiting at the door!" : back + " parties are waiting at the door!") + "</color>");
            var st = TextStyle(fBody, 21, TextAnchor.UpperCenter);
            float listH = 0;
            foreach (var l in lines) listH += st.CalcHeight(new GUIContent(l), (VW - 140) * ui) / ui + 8;
            float h = Mathf.Min(VH - TopInset - 40, 470 + listH);
            DialogBox(h, out float y, warpShown ? "Time flies!" : "Welcome back!", "coin");
            float ty = DT(y + 170, "In " + Num.Time(rep.secs) + " your tavern earned");
            Label(R(40, ty, VW - 80, 80), Num.F(rep.gold) + " gold", TextStyle(fBold, 60, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.7f)));
            ty += 92;
            foreach (var l in lines) ty = DT(ty, l, st);
            if (Btn(R(VW / 2 - 170, y + h - 112, 340, 88), "Wonderful")) { welcome = false; warpShown = false; Sfx.I.Play("coins", 0.6f); }
        }

        void EventDialog()
        {
            float h = 680;
            DialogBox(h, out float y, evt.title, "bell");
            if (evt.result == null)
            {
                DT(y + 170, evt.text);
                bool canA = evt.canA();
                if (Btn(R(70, y + h - 230, VW - 140, 96), evt.a, canA ? sBtn : sBtnOff) && canA) { evt.result = evt.doA(); S.events++; Rank.Add(S, 20); Sfx.I.Play("coins", 0.5f); S.Save(); }
                if (Btn(R(70, y + h - 122, VW - 140, 96), evt.b, sBtnDark)) { evt.result = evt.doB(); S.events++; Rank.Add(S, 20); S.Save(); }
            }
            else
            {
                DT(y + 180, evt.result, TextStyle(fBody, 25, TextAnchor.UpperCenter));
                if (Btn(R(VW / 2 - 150, y + h - 120, 300, 90), "OK")) evt = null;
            }
        }

        void DungeonDialog()
        {
            var a = dungeonChoice;
            if (a == null || !S.active.Contains(a)) { dungeonChoice = null; return; }
            float h = 820;
            DialogBox(h, out float y, "Floor " + a.floor + " cleared!", "chest");
            float ty = DT(y + 160, Sim.Reg(S).dungeon, TextStyle(fBold, 22, TextAnchor.UpperCenter, new Color(0.77f, 0.55f, 1f)));
            if (lastFloor != null)
            {
                foreach (var it in lastFloor.items) ty = DT(ty, "Found: " + Gear.Colored(it), TextStyle(fBold, 22, TextAnchor.UpperCenter));
                foreach (var l in lastFloor.lines) ty = DT(ty, l, TextStyle(fBody, 20, TextAnchor.UpperCenter));
            }
            ty = DT(ty + 6, "Loot so far: <color=#FFD36B><b>" + Num.F(a.pileGold) + " gold</b></color> and <b>" + a.pile.Count + "</b> items", TextStyle(fBody, 25, TextAnchor.UpperCenter));
            var party = new List<Hero>();
            foreach (int id in a.heroes) { var hh = S.HeroById(id); if (hh != null) party.Add(hh); }
            var next = Sim.FloorDef(S, a.floor + 1);
            var m = Skills.For(S, party);
            double ch = Sim.Chance(S, next, party, a.meal, m);
            bool danger = Sim.PartyPower(S, next, party, a.meal, m) < next.power;
            ty = DT(ty + 6, "Next: floor " + (a.floor + 1) + " · power " + Num.F(next.power) + " · " + Num.Time(Sim.Seconds(next, m)));
            ty = DT(ty, "Success chance <b>" + Mathf.RoundToInt((float)ch * 100) + "%</b>" + (danger ? "  <color=#FF8A70><b>Deadly!</b></color>" : ""));
            DT(ty, "If a floor fails, half the loot is lost.", TextStyle(fBody, 20, TextAnchor.UpperCenter, cMuted));
            float bw = (VW - 140 - 20) / 2;
            if (Btn(R(70, y + h - 118, bw, 92), "Go deeper", danger ? sBtnR : sBtn))
            {
                Sim.Deeper(S, a);
                dungeonChoice = null; lastFloor = null;
                Sfx.I.Play("door", 0.6f);
                S.Save();
            }
            if (Btn(R(90 + bw, y + h - 118, bw, 92), "Come home", sBtnG))
            {
                reveals.Enqueue(Sim.GoHome(S, a));
                dungeonChoice = null; lastFloor = null;
                S.Save();
            }
        }

        void RevealDialog()
        {
            var res = reveal;
            float h = Mathf.Min(VH - TopInset - 40, 860 + Mathf.Max(0, res.items.Count - 1) * 40);
            float y = Mathf.Max(TopInset + 20, (VH - h) / 2);
            Dim(Mathf.Clamp01(revealT * 3f) * 0.75f);
            float scale = 0.85f + 0.15f * Mathf.Clamp01(revealT * 4f);
            var pivot = new Vector2(UnityEngine.Screen.width / 2f, (y + h / 2) * ui);
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), pivot);
            GUI.Box(R(24, y, VW - 48, h), GUIContent.none, sPanel);

            // glow + chest
            float open = Mathf.Clamp01((revealT - 0.25f) * 3f);
            if (open > 0.2f)
            {
                GUI.color = res.success ? new Color(1f, 0.85f, 0.4f, open * (0.7f + 0.3f * Mathf.Sin(Time.time * 4))) : new Color(1f, 0.4f, 0.3f, open * 0.5f);
                GUI.DrawTexture(R(VW / 2 - 200, y + 20, 400, 260), T("glow"));
                GUI.color = Color.white;
            }
            float cs = 120 + 20 * open;
            Icon(res.success ? "chest" : "skull", R(VW / 2 - cs / 2, y + 120 - cs / 2 + 30, cs, cs));

            string title = res.title ?? (res.success ? "Victory!" : "Defeat");
            Label(R(40, y + 18, VW - 80, 70), title, TextStyle(fHead, 52, TextAnchor.MiddleCenter, res.success ? cGold : cRed));
            float ty = y + 230;
            Label(R(40, ty, VW - 80, 36), res.quest.name, TextStyle(fBold, 24, TextAnchor.MiddleCenter, cMuted));
            ty += 44;
            if (revealT > 0.6f)
            {
                float k = Mathf.Clamp01((revealT - 0.6f) * 1.5f);
                Icon("coin", R(VW / 2 - 150, ty + 4, 50, 50));
                Label(R(VW / 2 - 92, ty, 300, 60), "+" + Num.F(res.gold * k), TextStyle(fBold, 46, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.7f)));
                Label(R(40, ty + 58, VW - 80, 30), "+" + res.xp + " XP for each hero", TextStyle(fBody, 20, TextAnchor.MiddleCenter, cMuted));
            }
            ty += 100;
            if (revealT > 1.0f)
            {
                int shown = Mathf.Min(res.items.Count, Mathf.FloorToInt((revealT - 1.0f) * 4f));
                for (int i = 0; i < shown; i++)
                {
                    var it = res.items[i];
                    GUI.Box(R(70, ty, VW - 140, 40), GUIContent.none, sPill);
                    Label(R(84, ty, VW - 168, 40), "<b>" + Gear.Colored(it) + "</b>   <color=#C9B79A>" + Gear.SlotName[it.slot] + " · " + it.Power + " power</color>", TextStyle(fBody, 20, TextAnchor.MiddleCenter));
                    ty += 46;
                }
                if (res.items.Count > 0) ty += 6;
            }
            if (revealT > 1.3f)
            {
                ty = DT(ty, "<i>“" + res.story + "”</i>", TextStyle(fBody, 22, TextAnchor.UpperCenter, new Color(0.95f, 0.9f, 0.78f)));
                int show = Mathf.Min(res.lines.Count, Mathf.FloorToInt((revealT - 1.5f) * 3f));
                for (int i = 0; i < show && i < 7; i++) ty = DT(ty - 4, res.lines[i], TextStyle(fBody, 20, TextAnchor.UpperCenter));
            }
            if (revealT > 0.9f && Btn(R(VW / 2 - 170, y + h - 108, 340, 86), res.success ? "Collect" : "Continue", res.success ? sBtn : sBtnDark)) { GUI.matrix = m; CloseReveal(); return; }
            GUI.matrix = m;

            if (!revealSfxPlayed && revealT > 0.5f)
            {
                revealSfxPlayed = true;
                Sfx.I.Play(res.success ? "win" : "lose", 0.8f);
                if (res.lines.Exists(l => l.Contains("reached level"))) Sfx.I.Play("level", 0.5f);
            }
        }

        bool revealSfxPlayed;
    }
}
