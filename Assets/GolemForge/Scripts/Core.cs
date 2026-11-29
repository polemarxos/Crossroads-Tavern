using System;
using UnityEngine;

namespace GolemForge
{
    public static class GameInfo
    {
        public const string Name = "Golem Forge";
        public const string Tagline = "Merge the runes. Wake the golems.";
    }

    /// <summary>Starts the game automatically in any scene: no scene setup or prefabs needed.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Game.I != null) return;
            new GameObject(GameInfo.Name).AddComponent<Game>();
        }
    }

    public static class Pal
    {
        public static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out var c);
            return c;
        }
    }

    public enum Elem { Stone = 0, Ember = 1, Frost = 2, Moss = 3 }

    public static class Elems
    {
        public static readonly string[] Names = { "Stone", "Ember", "Frost", "Moss" };
        public static readonly Color[] Col = { Pal.H("B9A88E"), Pal.H("FF6A2B"), Pal.H("7FD3FF"), Pal.H("6CCB4E") };
        public static readonly Color[] Dark = { Pal.H("6F6352"), Pal.H("B23A12"), Pal.H("3C82B8"), Pal.H("2F7A2C") };
        public static readonly float[] Glow = { 0.05f, 0.45f, 0.3f, 0.15f };
        public static readonly string[] Role = { "Tank: lots of HP, enemies attack it first", "Damage: hits everything around the target", "Control: ranged, slows enemies", "Support: heals golems nearby" };
        public static int Count => Save.MossUnlocked ? 4 : 3;
    }

    /// <summary>Permanent progress, kept in PlayerPrefs.</summary>
    public static class Save
    {
        static int I(string k, int d = 0) => PlayerPrefs.GetInt(k, d);
        static void SI(string k, int v) { PlayerPrefs.SetInt(k, v); PlayerPrefs.Save(); }
        static bool B(string k, bool d) => PlayerPrefs.GetInt(k, d ? 1 : 0) == 1;
        static void SB(string k, bool v) => SI(k, v ? 1 : 0);

        public static int Shards { get => I("shards"); set => SI("shards", Mathf.Max(0, value)); }
        public static int BestWave { get => I("bestwave"); set => SI("bestwave", value); }
        public static int Wins { get => I("wins"); set => SI("wins", value); }
        public static int Runs { get => I("runs"); set => SI("runs", value); }
        public static bool Sound { get => B("snd", true); set => SB("snd", value); }
        public static bool Vibrate { get => B("vib", true); set => SB("vib", value); }
        public static bool Shadows { get => B("shadows", true); set => SB("shadows", value); }
        public static bool SeenHelp { get => B("help", false); set => SB("help", value); }

        public static int Up(int id) => I("up" + id);
        public static void SetUp(int id, int lvl) => SI("up" + id, lvl);

        public static bool MossUnlocked => Up(Upgrades.Moss) > 0;
        public static int GridSize => Up(Upgrades.Grid) > 0 ? 6 : 5;
    }

    /// <summary>Forge Tree: permanent upgrades bought with shards.</summary>
    public static class Upgrades
    {
        public const int Moss = 0, Start = 1, Core = 2, Army = 3, Grid = 4, Preview = 5;
        public static readonly string[] Names = { "Moss Runes", "Strong Start", "Extra Core", "Bigger Army", "Wide Forge", "Far Sight" };
        public static readonly string[] Desc =
        {
            "Unlock Moss, the healing element",
            "+10% chance per level that a rune drops as tier 2",
            "+1 forge core (life) per level",
            "+1 golem on the field per level",
            "Forge grid grows from 5x5 to 6x6",
            "See 3 upcoming runes instead of 2",
        };
        public static readonly int[][] Cost =
        {
            new[] { 60 },
            new[] { 40, 90, 160 },
            new[] { 100, 240 },
            new[] { 50, 120, 250 },
            new[] { 300 },
            new[] { 80 },
        };
        public static int Max(int id) => Cost[id].Length;
        public static int Count => Names.Length;
    }

    public static class Haptics
    {
        public static void Buzz()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Save.Vibrate) Handheld.Vibrate();
#endif
        }
    }
}
