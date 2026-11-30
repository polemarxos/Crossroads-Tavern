using System.Globalization;
using UnityEngine;

namespace Tavern
{
    public static class GameInfo
    {
        public const string Name = "The Tavern at the Crossroads";
        public const string Short = "Crossroads Tavern";
        public const string Tagline = "Rest, feast, and seek glory.";
    }

    /// <summary>Starts the game automatically in any scene: no scene setup or prefabs needed.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameManager.Instance != null) return;
            new GameObject(GameInfo.Short).AddComponent<GameManager>();
        }
    }

    public static class Pal
    {
        public static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }

    /// <summary>Number formatting for idle-sized numbers: 1.2K, 34.5M, 1.00B ...</summary>
    public static class Num
    {
        static readonly string[] Suf = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        public static string F(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "∞";
            if (v < 0) return "-" + F(-v);
            var ci = CultureInfo.InvariantCulture;
            if (v < 1000) return v < 10 && v % 1 > 0.05 ? v.ToString("0.0", ci) : System.Math.Floor(v).ToString("0", ci);
            int i = 0;
            while (v >= 1000 && i < Suf.Length - 1) { v /= 1000; i++; }
            return (v < 10 ? v.ToString("0.00", ci) : v < 100 ? v.ToString("0.0", ci) : v.ToString("0", ci)) + Suf[i];
        }

        public static string Time(double seconds)
        {
            if (seconds < 0) seconds = 0;
            long s = (long)System.Math.Ceiling(seconds);
            if (s >= 3600) return (s / 3600) + "h " + (s % 3600 / 60).ToString("00") + "m";
            if (s >= 60) return (s / 60) + ":" + (s % 60).ToString("00");
            return s + "s";
        }

        public static string Dur(int seconds)
        {
            if (seconds >= 3600) return seconds % 3600 == 0 ? (seconds / 3600) + " h" : (seconds / 3600f).ToString("0.#", CultureInfo.InvariantCulture) + " h";
            return (seconds / 60) + " min";
        }
    }

    public static class Clock
    {
        /// <summary>Unix time in seconds (UTC). Quests and offline progress use real time.</summary>
        public static double Now => (System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds;
    }

    public static class Haptics
    {
        public static void Buzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (GameManager.Instance != null && GameManager.Instance.S.vibrate) Handheld.Vibrate();
#endif
        }
    }
}
