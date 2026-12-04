using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Tavern
{
    public enum Screen2 { None, Quests, QuestDetail, Heroes, HeroDetail, Gear, Tavern, Room, More }

    /// <summary>Owns the save state, the 3D view and the UI. Runs the idle simulation every frame.</summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        public State S;
        TavernView view;

        Screen2 screen = Screen2.None;
        int selKind, selQuest, selRoom, selHero, selSlot = -1, gearTab;
        readonly List<int> party = new List<int>();
        readonly Queue<QuestResult> reveals = new Queue<QuestResult>();
        QuestResult reveal;
        float revealT;
        AwayReport awayRep;
        float idleT;
        bool welcome;
        bool confirmSell;
        int confirmDismiss = -1;
        int confirmHorse, confirmRetire = -1;
        DiceGame dice;
        float saveT, achT;
        ActiveQuest dungeonChoice;
        QuestResult lastFloor;
        GameEvent evt;

        class Popup { public Vector3 world; public string text; public float t; public Color col; }
        readonly List<Popup> popups = new List<Popup>();
        readonly List<(string text, float t)> toasts = new List<(string, float)>();

        void Awake()
        {
            Instance = this;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = true;
            S = State.Load();

            gameObject.AddComponent<Sfx>();
            Sfx.I.Apply(S.sound);

            if (S.lastSave > 0)
            {
                double away = Clock.Now - S.lastSave;
                if (away > 30) { awayRep = Sim.Away(S, away); welcome = !awayRep.Empty; }
            }
            Notify.Init(S);
            if (S.heroes.Count == 0 && S.candidates.Count == 0) S.nextCandidate = Clock.Now + 2;
            if (S.nextEvent <= 0) S.nextEvent = Clock.Now + 420;
            Sim.News.Clear();

            view = new GameObject("Tavern View").AddComponent<TavernView>();
            view.Init();
            view.onTap = OnWorldTap;
            view.blocks = BlocksPointer;
        }

        bool Modal => reveal != null || welcome || confirmSell || dungeonChoice != null || evt != null || loginOpen || storyOpen != null || dice != null;

        void Update()
        {
            Sim.Tick(S, Time.deltaTime);
            foreach (var lu in Sim.RestLevelUps) { Toast(lu.first + " rested well and reached level " + lu.level + "!"); Sfx.I.Play("level", 0.4f); }
            Sim.RestLevelUps.Clear();
            foreach (var n in Sim.News) { Toast(n); Sfx.I.Play("bell", 0.4f); }
            Sim.News.Clear();
            AdvanceTutorial();
            achT -= Time.deltaTime;
            if (achT <= 0f) { achT = 0.5f; Achievements.Watch(S); }
            foreach (var a in Achievements.Unlocked) { Toast("Achievement: <b>" + a + "</b>! Claim it in MORE."); Sfx.I.Play("level", 0.5f); }
            Achievements.Unlocked.Clear();
            foreach (int r in Rank.RankUps)
            {
                Toast("Tavern rank " + r + "! <b>" + Rank.Title(r) + "</b>"); Sfx.I.Play("win", 0.5f); lbDirty = true;
                foreach (var pk in Rank.Perks) if (pk.rank == r) Toast("New perk: " + pk.perk);
                string chest = Rank.Chest(S, r);
                if (chest != null) { Toast("Rank chest: " + chest); Sfx.I.Play("chest", 0.6f); }
            }
            Rank.RankUps.Clear();
            NetUpdate(Time.unscaledDeltaTime);
            LifeUpdate(Time.unscaledDeltaTime);
            DiceUpdate(Time.unscaledDeltaTime);
            IdleUpdate(Time.unscaledDeltaTime);
            TipJarUpdate(Time.unscaledDeltaTime);

            // random events
            if (!Modal && screen == Screen2.None && S.heroes.Count > 0 && S.tut >= 99 && Clock.Now >= S.nextEvent)
            {
                S.nextEvent = Clock.Now + 480 + UnityEngine.Random.value * 360;
                evt = Events.Pick(S);
                if (evt != null) Sfx.I.Play("bell", 0.6f, 0.8f);
            }

            saveT += Time.unscaledDeltaTime;
            if (saveT > 10f) { saveT = 0; S.Save(); }

            if (reveal == null && reveals.Count > 0) { reveal = reveals.Dequeue(); revealT = 0; revealSfxPlayed = false; Sfx.I.Play("chest", 0.8f); }
            if (reveal != null) revealT += Time.unscaledDeltaTime;

            view.inputEnabled = screen == Screen2.None && !Modal;

            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t += Time.deltaTime; if (popups[i].t > 1.4f) popups.RemoveAt(i); }
            for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i] = (toasts[i].text, toasts[i].t + Time.deltaTime); if (toasts[i].t > 4f) toasts.RemoveAt(i); }

            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void Back()
        {
            if (reveal != null) { CloseReveal(); return; }
            if (welcome) { welcome = false; return; }
            if (confirmSell) { confirmSell = false; return; }
            if (dungeonChoice != null || evt != null) return;
            if (screen == Screen2.QuestDetail) { Open(Screen2.Quests); return; }
            if (screen == Screen2.HeroDetail) { if (selSlot >= 0) selSlot = -1; else Open(Screen2.Heroes); return; }
            if (screen != Screen2.None) { screen = Screen2.None; return; }
            S.Save();
            Application.Quit();
        }

        void OnApplicationPause(bool paused)
        {
            if (S == null) return;
            if (paused) { S.Save(); Notify.Schedule(S); }
            else if (S.lastSave > 0)
            {
                double away = Clock.Now - S.lastSave;
                if (away > 60)
                {
                    awayRep = Sim.Away(S, away);
                    welcome = !awayRep.Empty;
                }
                S.lastSave = Clock.Now;
                Notify.Clear();
            }
        }

        void OnApplicationQuit() { S?.Save(); if (S != null) Notify.Schedule(S); mq?.Close(); }

        // ------------------------------------------------------------------ helpers
        void Toast(string s) { toasts.Add((s, 0f)); if (toasts.Count > 3) toasts.RemoveAt(0); }

        void PopupWorld(Vector3 world, string text, Color col) => popups.Add(new Popup { world = world, text = text, col = col });

        void Bought(bool ok, string what = null)
        {
            if (ok) { Sfx.I.Play("hammer", 0.6f); Haptics.Buzz(); if (what != null) Toast(what); S.st.upgrades++; Rank.Add(S, 10); S.Save(); }
            else Sfx.I.Play("ui", 0.3f, 0.6f);
        }

        void Open(Screen2 sc) { screen = sc; scroll = 0; selSlot = -1; confirmDismiss = -1; pickHorse = false; }

        void OnWorldTap(string id)
        {
            if (id == "bar")
            {
                double tip = Sim.TapTip(S);
                Sim.AddGold(S, tip);
                S.taps++;
                Rank.Add(S, 0.5);
                Sfx.I.Play("coin", 0.6f, 0.9f + UnityEngine.Random.value * 0.25f);
                PopupWorld(view.CommonPoint + new Vector3(UnityEngine.Random.Range(-1f, 1f), -0.8f, 0), "+" + Num.F(tip), Pal.H("FFD36B"));
            }
            else if (id == "kitchen")
            {
                if (S.kitchen <= 0) { Open(Screen2.Tavern); return; }
                if (Sim.CookOne(S)) { S.st.cooked++; Rank.Add(S, 0.5); Sfx.I.Play("sizzle", 0.7f); PopupWorld(view.KitchenPoint + new Vector3(0, -0.8f, 0), "+1 meal", Pal.H("FFB36B")); }
                else PopupWorld(view.KitchenPoint + new Vector3(0, -0.8f, 0), "Pantry full", Color.white);
            }
            else if (id == "cellar") Open(Screen2.Tavern);
            else if (id == "board") Open(Screen2.Quests);
            else if (id == "smith" || id == "merchant") { Open(Screen2.Gear); gearTab = id == "smith" ? 1 : 2; }
            else if (id == "door") Open(Screen2.Heroes);
            else if (id == "stable" || id == "yard" || id == "wonder") Open(Screen2.Tavern);
            else if (id.StartsWith("room:"))
            {
                selRoom = int.Parse(id.Substring(5));
                Open(Screen2.Room);
                Sfx.I.Play("ui", 0.5f);
            }
        }

        QuestDef SelDef() => selKind == 1 ? Sim.BountyDef(S, selQuest) : selKind == 2 ? Sim.FloorDef(S, 1) : selKind == 3 ? (Seasons.Quest(S) ?? Sim.Reg(S).quests[0]) : selKind == 4 ? DayTime.NightDef(S, selQuest) : selKind == 5 ? WorldBoss.Def(S) : selKind == 6 ? Sim.PersonalFor(S, selQuest) : selKind == 7 ? Festival.Def(S, selQuest) : Sim.Reg(S).quests[selQuest];

        void OpenQuest(int kind, int qi)
        {
            selKind = kind;
            selQuest = qi;
            Open(Screen2.QuestDetail);
            AutoParty();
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
            var q = SelDef();
            var home = S.heroes.FindAll(h => h.Home);
            home.Sort((a, b) => (Sim.Power(b) * (b.cls == q.favored ? 1.25 : 1)).CompareTo(Sim.Power(a) * (a.cls == q.favored ? 1.25 : 1)));
            var pick = new List<Hero>();
            if (selKind == 6) { var ph = S.HeroById(selQuest); if (ph != null && ph.Home) { pick.Add(ph); home.Remove(ph); } }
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
            string name = SelDef().name;
            if (Sim.Start(S, selKind, selQuest, list))
            {
                if (selKind == 0 && S.questMaster && S.repeatDefault) S.active[S.active.Count - 1].repeat = true;
                if (selKind != 2) view.SendParty(list);
                Sfx.I.Play("door", 0.7f);
                Haptics.Buzz();
                Toast("The party sets off: " + name);
                screen = Screen2.None;
                party.Clear();
                S.Save();
            }
        }

        void Collect(ActiveQuest a)
        {
            if (a.kind == 2)
            {
                if (a.waiting) { dungeonChoice = a; return; }
                var res = Sim.ResolveFloor(S, a, out bool cleared);
                if (cleared) { dungeonChoice = a; lastFloor = res; Sfx.I.Play("win", 0.6f); }
                else reveals.Enqueue(res);
            }
            else if (a.kind == 5) { reveals.Enqueue(Sim.ResolveBoss(S, a)); bossDirty = true; }
            else reveals.Enqueue(Sim.Resolve(S, a));
            S.Save();
        }

        void CloseReveal()
        {
            if (reveal == null) return;
            bool boss = reveal.firstBossWin;
            var legends = reveal.legends;
            reveal = null;
            Sfx.I.Play("coins", 0.6f);
            foreach (var l in legends) Toast("The bard composed " + l + "!");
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
                case 1: if (S.heroes.Count > 0) S.tut = 2; break;
                case 2: if (S.active.Count > 0 || S.wins[0] > 0) S.tut = 3; break;
                case 3: if (S.bar >= 3) S.tut = 4; break;
                case 4: if (S.rooms[1] >= 0) S.tut = 5; break;
                case 5: if (S.kitchen >= 1) S.tut = 99; break;
            }
        }

        string TutorialText()
        {
            switch (S.tut)
            {
                case 0: return "Tap the <b>common room</b> to serve ale and earn tips!";
                case 1: return S.candidates.Count == 0 ? "An adventurer is on the way..." : "An adventurer is at the door! Open <b>HEROES</b> and give them your straw cot.";
                case 2: return "Open <b>QUESTS</b> and send your hero out. Quests are your best source of gold and gear.";
                case 3: return "Upgrade the <b>Common Room</b> in <b>TAVERN</b> for more gold.";
                case 4: return "Build a second guest room so another adventurer can stay.";
                case 5: return "Build the <b>Kitchen</b>: a hot meal before a quest makes it safer.";
            }
            return null;
        }
    }
}
