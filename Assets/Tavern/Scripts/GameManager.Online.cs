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
                    if (topic.StartsWith(Base + "lb/"))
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

        // ------------------------------------------------------------------ UI (drawn in MORE > ONLINE)
        float OnlineTab(float y)
        {
            bool on = mq != null && mq.Connected;
            Label(L(20, y, LW - 40, 34), on ? "<color=#8CE07A>● Connected to the Games Hub server</color>" : "<color=#FF9A6B>● Connecting to the Games Hub server...</color>", sLS);
            y += 40;

            // name
            Card(y, 110);
            Label(L(26, y + 6, 200, 34), "Your name", sLS, new Color(1, 1, 1, 0.75f));
            if (nameEdit == null) nameEdit = S.playerName;
            var tf = new GUIStyle(GUI.skin.textField) { fontSize = F(28), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(F(12), F(12), 0, 0) };
            nameEdit = GUI.TextField(L(26, y + 42, LW - 260, 56), nameEdit, 16, tf);
            if (Btn(L(LW - 214, y + 36, 190, 64), "SAVE NAME", sBtnSmall) && nameEdit.Trim().Length >= 2) { S.playerName = nameEdit.Trim(); lbDirty = true; S.Save(); Toast("Name saved"); }
            y += 120;

            // leaderboard
            y = Section(y, "Innkeepers of the realm");
            string[] tabs = { "RANK", "DEEPEST", "GOLD" };
            float tw = (LW - 32) / 3;
            for (int t = 0; t < 3; t++) if (Btn(L(6 + t * (tw + 10), y, tw, 56), tabs[t], lbTab == t ? sBtnSel : sBtnOff)) lbTab = t;
            y += 66;
            var list = new List<KeyValuePair<string, LbEntry>>(lb);
            Func<LbEntry, double> key = e => lbTab == 0 ? e.r * 1000.0 + e.l : lbTab == 1 ? e.f : e.g;
            list.Sort((a, b) => key(b.Value).CompareTo(key(a.Value)));
            if (list.Count == 0) { Label(L(20, y, LW - 40, 60), "<color=#bbbbbb>" + (on ? "No innkeepers yet. You'll be the first!" : "The board appears once connected.") + "</color>", sSmall); y += 64; }
            int shown = 0, myPos = -1;
            for (int i = 0; i < list.Count; i++) if (list[i].Key == PlayerId) myPos = i;
            for (int i = 0; i < list.Count && shown < 20; i++, shown++)
            {
                var e = list[i].Value;
                bool me = list[i].Key == PlayerId;
                if (me) { GUI.color = new Color(1f, 0.85f, 0.4f, 0.25f); GUI.DrawTexture(L(6, y, LW - 12, 44), tRound); GUI.color = Color.white; }
                string val = lbTab == 0 ? "Rank " + e.r + "  ·  " + e.l + " legends" : lbTab == 1 ? "Floor " + e.f : Num.F(e.g) + " gold";
                Label(L(20, y, 60, 44), "#" + (i + 1), sLS, i < 3 ? Pal.H("FFD36B") : Color.white);
                Label(L(84, y, LW - 380, 44), (me ? "<b>" : "") + e.n + (me ? "</b>" : ""), new GUIStyle(sLS) { wordWrap = false, clipping = TextClipping.Clip });
                Label(L(LW - 300, y, 280, 44), val, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight });
                y += 46;
            }
            if (myPos >= 20) { Label(L(20, y, LW - 40, 40), "You are #" + (myPos + 1), sLS, Pal.H("FFD36B")); y += 44; }
            y += 10;

            // cloud save
            y = Section(y, "Cloud save");
            Card(y, 300);
            Label(L(26, y + 8, LW - 52, 36), "Your code: <b>" + PlayerId + "</b>   <color=#bbbbbb>last saved " + PlayerPrefs.GetString("cloud_at", "never") + "</color>", sLS);
            float bw = (LW - 64) / 2;
            if (Btn(L(26, y + 50, bw, 66), "SAVE NOW", sBtnSmall)) CloudSave(false);
            if (Btn(L(38 + bw, y + 50, bw, 66), "COPY CODE", sBtnSmall)) { GUIUtility.systemCopyBuffer = PlayerId; cloudStatus = "Code copied"; }
            restoreCode = GUI.TextField(L(26, y + 130, LW - 260, 60), restoreCode, 12, tf);
            if (Btn(L(LW - 214, y + 126, 190, 66), "RESTORE", sBtnOff)) CloudRestore(restoreCode);
            Label(L(26, y + 200, LW - 52, 90), cloudStatus != "" ? cloudStatus : "Saves itself every 5 minutes. On a new phone, type your code and tap RESTORE. Restoring replaces the progress on this phone.", sLT, new Color(0.85f, 0.9f, 1f));
            y += 310;
            return y;
        }
    }
}
