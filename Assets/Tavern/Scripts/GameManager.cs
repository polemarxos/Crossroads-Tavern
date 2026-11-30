using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    public enum Screen2 { None, Quests, QuestDetail, Heroes, Tavern, Room, More }

    /// <summary>Owns the save state, the 3D view and the UI. Runs the idle simulation every frame.</summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        public State S;
        TavernView view;

        Screen2 screen = Screen2.None;
        int selQuest, selRoom;
        readonly List<int> party = new List<int>();
        readonly Queue<QuestResult> reveals = new Queue<QuestResult>();
        QuestResult reveal;
        float revealT;
        double welcomeGold, welcomeSecs;
        bool welcome;
        bool confirmSell;
        int confirmDismiss = -1;
        float saveT;

        class Popup { public Vector2 screen; public Vector3 world; public bool useWorld; public string text; public float t; public Color col; }
        readonly List<Popup> popups = new List<Popup>();
        readonly List<(string text, float t)> toasts = new List<(string, float)>();

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = true;
            S = State.Load();

            gameObject.AddComponent<Sfx>();
            Sfx.I.Apply(S.sound);

            if (S.lastSave > 0)
            {
                double away = Clock.Now - S.lastSave;
                welcomeGold = Sim.Offline(S, away);
                welcomeSecs = System.Math.Min(away, Sim.OfflineCap);
                welcome = welcomeGold > 0;
            }
            if (S.heroes.Count == 0 && S.nextArrival <= 0) S.nextArrival = Clock.Now + 2.5;

            view = new GameObject("Tavern View").AddComponent<TavernView>();
            view.Init();
            view.onTap = OnWorldTap;
            view.blocks = BlocksPointer;
        }

        void Update()
        {
            double dt = Time.deltaTime;
            var h = Sim.Tick(S, dt);
            if (h != null)
            {
                Toast(h.Name + " (" + ClassInfo.Name(h.cls) + " Lv " + h.level + ") took room " + (h.room + 1) + "!");
                Sfx.I.Play("bell", 0.5f);
            }
            foreach (var lu in Sim.RestLevelUps) { Toast(lu.first + " rested well and reached level " + lu.level + "!"); Sfx.I.Play("level", 0.4f); }
            Sim.RestLevelUps.Clear();
            AdvanceTutorial();

            saveT += Time.unscaledDeltaTime;
            if (saveT > 10f) { saveT = 0; S.Save(); }

            if (reveal == null && reveals.Count > 0) { reveal = reveals.Dequeue(); revealT = 0; Sfx.I.Play("chest", 0.8f); }
            if (reveal != null) revealT += Time.unscaledDeltaTime;

            view.inputEnabled = screen == Screen2.None && reveal == null && !welcome && !confirmSell;

            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t += Time.deltaTime; if (popups[i].t > 1.4f) popups.RemoveAt(i); }
            for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i] = (toasts[i].text, toasts[i].t + Time.deltaTime); if (toasts[i].t > 4f) toasts.RemoveAt(i); }

            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void Back()
        {
            if (reveal != null) { CloseReveal(); return; }
            if (welcome) { welcome = false; return; }
            if (confirmSell) { confirmSell = false; return; }
            if (screen == Screen2.QuestDetail) { screen = Screen2.Quests; return; }
            if (screen != Screen2.None) { screen = Screen2.None; return; }
            S.Save();
            Application.Quit();
        }

        void OnApplicationPause(bool paused)
        {
            if (S == null) return;
            if (paused) S.Save();
            else if (S.lastSave > 0)
            {
                double away = Clock.Now - S.lastSave;
                if (away > 60)
                {
                    welcomeGold = Sim.Offline(S, away);
                    welcomeSecs = System.Math.Min(away, Sim.OfflineCap);
                    welcome = welcomeGold > 0;
                }
                S.lastSave = Clock.Now;
            }
        }

        void OnApplicationQuit() { S?.Save(); }

        // ------------------------------------------------------------------ helpers
        void Toast(string s) { toasts.Add((s, 0f)); if (toasts.Count > 3) toasts.RemoveAt(0); }

        void PopupAt(Vector2 guiPos, string text, Color col) => popups.Add(new Popup { screen = guiPos, text = text, col = col });
        void PopupWorld(Vector3 world, string text, Color col) => popups.Add(new Popup { world = world, useWorld = true, text = text, col = col });

        void Bought(bool ok, string what = null)
        {
            if (ok) { Sfx.I.Play("hammer", 0.6f); Haptics.Buzz(); if (what != null) Toast(what); S.Save(); }
            else Sfx.I.Play("ui", 0.3f, 0.6f);
        }

        void OnWorldTap(string id)
        {
            if (id == "bar")
            {
                double tip = Sim.TapTip(S);
                Sim.AddGold(S, tip);
                S.taps++;
                Sfx.I.Play("coin", 0.6f, 0.9f + Random.value * 0.25f);
                PopupWorld(view.CommonPoint + new Vector3(Random.Range(-1f, 1f), -0.8f, 0), "+" + Num.F(tip), Pal.H("FFD36B"));
            }
            else if (id == "kitchen")
            {
                if (S.kitchen <= 0) { screen = Screen2.Tavern; scroll = 0; return; }
                if (Sim.CookOne(S)) { Sfx.I.Play("sizzle", 0.7f); PopupWorld(view.KitchenPoint + new Vector3(0, -0.8f, 0), "+1 meal", Pal.H("FFB36B")); }
                else PopupWorld(view.KitchenPoint + new Vector3(0, -0.8f, 0), "Pantry full", Color.white);
            }
            else if (id == "cellar") { screen = Screen2.Tavern; scroll = 0; }
            else if (id == "board") { screen = Screen2.Quests; scroll = 0; }
            else if (id.StartsWith("room:"))
            {
                selRoom = int.Parse(id.Substring(5));
                screen = Screen2.Room;
                Sfx.I.Play("ui", 0.5f);
            }
        }

        void OpenQuest(int qi)
        {
            selQuest = qi;
            party.Clear();
            AutoParty();
            screen = Screen2.QuestDetail;
            scroll = 0;
        }

        List<Hero> PartyHeroes()
        {
            var list = new List<Hero>();
            foreach (int id in party) { var h = S.HeroById(id); if (h != null && h.Home) list.Add(h); }
            return list;
        }

        void AutoParty()
        {
            party.Clear();
            var q = Sim.Reg(S).quests[selQuest];
            var home = S.heroes.FindAll(h => h.Home);
            home.Sort((a, b) => (Sim.Power(b) * (b.cls == q.favored ? 1.25 : 1)).CompareTo(Sim.Power(a) * (a.cls == q.favored ? 1.25 : 1)));
            // take the fewest heroes that are already safe; otherwise the 3 strongest
            var pick = new List<Hero>();
            foreach (var h in home)
            {
                if (pick.Count >= 3) break;
                pick.Add(h);
                if (Sim.PartyPower(S, q, pick, Sim.MealFor(S, pick.Count)) >= q.power * 1.25) break;
            }
            foreach (var h in pick) party.Add(h.id);
        }

        void StartSelected()
        {
            var list = PartyHeroes();
            if (Sim.StartQuest(S, selQuest, list))
            {
                view.SendParty(list);
                Sfx.I.Play("door", 0.7f);
                Haptics.Buzz();
                Toast("The party sets off: " + Sim.Reg(S).quests[selQuest].name);
                screen = Screen2.None;
                party.Clear();
                S.Save();
            }
        }

        void Collect(ActiveQuest a)
        {
            var res = Sim.Resolve(S, a);
            reveals.Enqueue(res);
            S.Save();
        }

        void CloseReveal()
        {
            if (reveal == null) return;
            bool boss = reveal.firstBossWin;
            reveal = null;
            Sfx.I.Play("coins", 0.6f);
            if (boss) Toast(Sim.CanSell(S) ? "A legend is born! You can now sell the tavern (MORE) for Reputation." : "A legend is born!");
        }

        void DoSell()
        {
            int gain = Sim.RepGain(S);
            string region = Regions.Get(Sim.NextRegion(S)).name;
            Sim.Sell(S);
            S.Save();
            confirmSell = false;
            screen = Screen2.None;
            Sfx.I.Play("win", 0.8f);
            Toast("+" + gain + " Reputation! A new tavern opens at the " + region + ".");
            view.focus = new Vector3(-0.8f, 5f, 2.5f);
        }

        void AdvanceTutorial()
        {
            switch (S.tut)
            {
                case 0: if (S.taps >= 3) S.tut = 1; break;
                case 1: if (S.active.Count > 0 || S.wins[0] > 0) S.tut = 2; break;
                case 2: if (S.bar >= 3) S.tut = 3; break;
                case 3: if (S.rooms[1] >= 0) S.tut = 4; break;
                case 4: if (S.kitchen >= 1) S.tut = 99; break;
            }
        }

        string TutorialText()
        {
            switch (S.tut)
            {
                case 0: return "Tap the <b>common room</b> to serve ale and earn tips!";
                case 1: return S.heroes.Count == 0 ? "An adventurer is on the way to your straw cot..." : "A guest has arrived! Open <b>QUESTS</b> and send them on a quest.";
                case 2: return "Gold keeps flowing while they're away. Upgrade the <b>Common Room</b> in <b>TAVERN</b>.";
                case 3: return "Build a second guest room so another adventurer can stay.";
                case 4: return "Build the <b>Kitchen</b>: a hot meal before a quest makes it safer.";
            }
            return null;
        }
    }
}
