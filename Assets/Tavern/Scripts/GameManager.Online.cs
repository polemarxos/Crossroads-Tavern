using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    [Serializable] public class LbEntry { public string n; public int r, f, p, l, v; public double g; }

    /// <summary>
    /// Online features on the Games Hub server (MQTT, retained messages):
    /// bg/tavern/lb/&lt;id&gt; holds each innkeeper's board entry, bg/tavern/save/&lt;id&gt; their cloud save.
    /// </summary>
    public partial class GameManager
    {
        const string NetHost = "boardgamesagk.duckdns.org";
        const int NetPort = 1884;
        const string Base = "bg/tavern/";

        Mqtt mq;
        bool subscribed, lbDirty = true;
        float netRetry, cloudT = 240f, restoreWait;
        string pendingRestore, cloudStatus = "", restoreCode = "", nameEdit;
        int lbTab;
        readonly Dictionary<string, LbEntry> lb = new Dictionary<string, LbEntry>();

        public static string PlayerId
        {
            get
            {
                string id = PlayerPrefs.GetString("tv_id", "");
                if (id.Length < 8)
                {
                    const string a = "abcdefghjkmnpqrstuvwxyz23456789";
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < 10; i++) sb.Append(a[UnityEngine.Random.Range(0, a.Length)]);
                    id = sb.ToString();
                    PlayerPrefs.SetString("tv_id", id); PlayerPrefs.Save();
                }
                return id;
            }
        }

        void NetUpdate(float dt)
        {
            if (mq == null || mq.state == Mqtt.St.Failed || mq.state == Mqtt.St.Idle)
            {
                netRetry -= dt;
                if (netRetry <= 0f)
                {
                    netRetry = 30f;
                    mq?.Close();
                    mq = new Mqtt();
                    subscribed = false;
                    mq.Connect(NetHost, NetPort, "tav-" + PlayerId + "-" + UnityEngine.Random.Range(0, 9999), null);
                }
                return;
            }
            if (mq.Connected && !subscribed)
            {
                subscribed = true;
                mq.Subscribe(Base + "lb/+");
                lbDirty = true;
            }
            mq.Tick();
            if (lbDirty && mq.Connected) PublishLb();
            if (mq.Connected && subscribed && bossSubWeek != WorldBoss.Week)
            {
                if (bossSubWeek != 0) mq.Unsubscribe(Base + "boss/" + bossSubWeek + "/+");
                bossSubWeek = WorldBoss.Week;
                bossBoard.Clear();
                mq.Subscribe(Base + "boss/" + bossSubWeek + "/+");
                bossDirty = true;
            }
            if (bossDirty && mq.Connected && S.bossDmg > 0 && S.bossWeek == WorldBoss.Week)
            {
                bossDirty = false;
                mq.Publish(Base + "boss/" + S.bossWeek + "/" + PlayerId, JsonUtility.ToJson(new LbEntry { n = S.playerName, r = S.bossDmg, v = 1 }), true);
                bossBoard[PlayerId] = (S.playerName, S.bossDmg);
            }

            cloudT -= dt;
            if (cloudT <= 0f && mq.Connected) { cloudT = 300f; CloudSave(true); }

            if (pendingRestore != null)
            {
                restoreWait -= dt;
                if (restoreWait <= 0f) { cloudStatus = "No save found for that code"; mq.Unsubscribe(Base + "save/" + pendingRestore); pendingRestore = null; }
            }

            int guard = 0;
            while (guard++ < 300 && mq.TryGet(out string topic, out string text))
            {
                try
                {
                    if (topic.StartsWith(Base + "boss/" + bossSubWeek + "/"))
                    {
                        string id = topic.Substring((Base + "boss/" + bossSubWeek + "/").Length);
                        var e = string.IsNullOrEmpty(text) ? null : JsonUtility.FromJson<LbEntry>(text);
                        if (e == null) bossBoard.Remove(id); else bossBoard[id] = (e.n, e.r);
                    }
                    else if (topic.StartsWith(Base + "lb/"))
                    {
                        string id = topic.Substring((Base + "lb/").Length);
                        if (string.IsNullOrEmpty(text)) { lb.Remove(id); continue; }
                        var e = JsonUtility.FromJson<LbEntry>(text);
                        if (e != null && e.v == 1 && !string.IsNullOrEmpty(e.n)) lb[id] = e;
                    }
                    else if (pendingRestore != null && topic == Base + "save/" + pendingRestore && !string.IsNullOrEmpty(text)) ApplyRestore(text);
                }
                catch (Exception ex) { Debug.LogWarning("[Tavern] net: " + ex.Message); }
            }
        }

        void PublishLb()
        {
            lbDirty = false;
            var e = new LbEntry { n = S.playerName, r = S.rank, f = S.deepest, p = S.rep, l = S.legends.Count, g = Math.Floor(S.totalGold), v = 1 };
            mq.Publish(Base + "lb/" + PlayerId, JsonUtility.ToJson(e), true);
            lb[PlayerId] = e;
        }

        void CloudSave(bool quiet)
        {
            if (mq == null || !mq.Connected) { if (!quiet) cloudStatus = "Not connected yet. Try again in a moment."; return; }
            S.Save();
            mq.Publish(Base + "save/" + PlayerId, JsonUtility.ToJson(S), true);
            PlayerPrefs.SetString("cloud_at", DateTime.Now.ToString("d MMM HH:mm")); PlayerPrefs.Save();
            if (!quiet) cloudStatus = "Saved to the cloud!";
            bossDirty = true;
            lbDirty = true;
        }

        void CloudRestore(string code)
        {
            code = (code ?? "").Trim().ToLowerInvariant();
            if (code.Length < 8) { cloudStatus = "That code is too short"; return; }
            if (mq == null || !mq.Connected) { cloudStatus = "Not connected yet. Try again in a moment."; return; }
            pendingRestore = code;
            restoreWait = 8f;
            cloudStatus = "Looking for your save...";
            mq.Subscribe(Base + "save/" + code);
        }

        void ApplyRestore(string json)
        {
            var test = JsonUtility.FromJson<State>(json);
            if (test == null || test.version < 1) { cloudStatus = "That save could not be read"; pendingRestore = null; return; }
            mq.Unsubscribe(Base + "save/" + pendingRestore);
            PlayerPrefs.SetString("tv_id", pendingRestore);   // this phone now continues that save
            pendingRestore = null;
            JsonUtility.FromJsonOverwrite(json, S);
            S.Fix();
            S.Save();
            cloudStatus = "Progress restored!";
            Toast("Welcome back, " + S.playerName + "!");
            lbDirty = true;
        }

        // ------------------------------------------------------------------ UI (drawn in More > Online)
        float OnlineTab(float y)
        {
            bool on = mq != null && mq.Connected;
            y += Txt(20, y, LW - 40, on ? "<color=#9BE07A>● Connected to the Games Hub server</color>" : "<color=#FF9A6B>● Connecting to the Games Hub server…</color>", sSmall) + 12;

            var tf = new GUIStyle(GUI.skin.textField) { font = fBody, fontSize = F(26), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(F(14), F(14), 0, 0) };
            tf.normal.background = tf.focused.background = tf.hover.background = T("pill");
            tf.border = new RectOffset(26, 26, 26, 26);
            tf.normal.textColor = tf.focused.textColor = tf.hover.textColor = cCream;

            Card("name", y, "hero", "Your innkeeper name", new[] { Gap(64) }, 10, out float nh);
            if (nameEdit == null) nameEdit = S.playerName;
            float ny = Slot("name", 0);
            nameEdit = GUI.TextField(L(84, ny + 3, LW - 300, 58), nameEdit, 16, tf);
            if (Btn(L(LW - 200, ny, 180, 64), "Save", sBtn) && nameEdit.Trim().Length >= 2) { S.playerName = nameEdit.Trim(); lbDirty = true; S.Save(); Toast("Name saved"); }
            y += nh + 12;

            y = Section(y, "Innkeepers of the realm");
            string[] tabs = { "Rank", "Deepest", "Gold" };
            float tw = (LW - 28) / 3;
            for (int t = 0; t < 3; t++) if (Btn(L(4 + t * (tw + 10), y, tw, 56), tabs[t], lbTab == t ? sTabOn : sTabOff)) lbTab = t;
            y += 70;
            var list = new List<KeyValuePair<string, LbEntry>>(lb);
            Func<LbEntry, double> key = e => lbTab == 0 ? e.r * 1000.0 + e.l : lbTab == 1 ? e.f : e.g;
            list.Sort((a, b) => key(b.Value).CompareTo(key(a.Value)));
            if (list.Count == 0) y += Txt(20, y, LW - 40, on ? "No innkeepers yet. You'll be the first!" : "The board appears once connected.", sSmall) + 12;
            int myPos = -1;
            for (int i = 0; i < list.Count; i++) if (list[i].Key == PlayerId) myPos = i;
            var rowSt = TextStyle(fBody, 21, TextAnchor.MiddleLeft);
            rowSt.wordWrap = false; rowSt.clipping = TextClipping.Clip;
            for (int i = 0; i < list.Count && i < 20; i++)
            {
                var e = list[i].Value;
                bool me = list[i].Key == PlayerId;
                GUI.Box(L(4, y, LW - 8, 50), GUIContent.none, me ? sCardHi : sCard);
                if (i < 3) Icon("trophy", L(14, y + 9, 32, 32), i == 0 ? Color.white : i == 1 ? new Color(0.85f, 0.87f, 0.9f) : Pal.H("D9935A"));
                else Label(L(14, y, 40, 50), "#" + (i + 1), new GUIStyle(rowSt) { alignment = TextAnchor.MiddleCenter });
                string val = lbTab == 0 ? "Rank " + e.r + " · " + e.l + " legends" : lbTab == 1 ? "Floor " + e.f : Num.F(e.g) + " gold";
                Label(L(60, y, LW - 360, 50), (me ? "<b>" : "") + e.n + (me ? "</b>" : ""), rowSt);
                Label(L(LW - 300, y, 280, 50), val, new GUIStyle(rowSt) { alignment = TextAnchor.MiddleRight, normal = { textColor = cGold } });
                y += 56;
            }
            if (myPos >= 20) y += Txt(20, y, LW - 40, "You are #" + (myPos + 1), sBold, cGold) + 10;
            y += 10;

            y = Section(y, "Cloud save");
            Card("cloud", y, "chest", "Your code: " + PlayerId, new[] { "Last saved " + PlayerPrefs.GetString("cloud_at", "never") + ". Saves itself every 5 minutes.", Gap(64), Gap(64), cloudStatus != "" ? "<color=#8CC8FF>" + cloudStatus + "</color>" : "On a new phone, type your code and tap Restore. Restoring replaces the progress on this phone." }, 10, out float ch);
            float bw = (LW - 120) / 2;
            float c0 = Slot("cloud", 0), c1 = Slot("cloud", 1);
            if (Btn(L(84, c0, bw, 62), "Save now", sBtn)) CloudSave(false);
            if (Btn(L(96 + bw, c0, bw, 62), "Copy code", sBtnDark)) { GUIUtility.systemCopyBuffer = PlayerId; cloudStatus = "Code copied"; }
            restoreCode = GUI.TextField(L(84, c1 + 3, LW - 300, 58), restoreCode, 12, tf);
            if (Btn(L(LW - 200, c1, 180, 64), "Restore", sBtnDark)) CloudRestore(restoreCode);
            return y + ch + 12;
        }
    }
}
