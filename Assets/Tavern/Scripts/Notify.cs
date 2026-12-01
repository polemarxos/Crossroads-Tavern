using System;
using System.Collections.Generic;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

namespace Tavern
{
    /// <summary>
    /// Phone notifications (Android, Unity Mobile Notifications). Scheduled when the game goes to the background,
    /// cleared when it comes back: parties home, caravans back, the daily chest, a new world boss, full coffers.
    /// </summary>
    public static class Notify
    {
        const string Channel = "tavern";
        static bool ready;

        public static void Init(State s)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var ch = new AndroidNotificationChannel(Channel, "Tavern news", "Parties, caravans, daily chest and the world boss", Importance.Default);
                AndroidNotificationCenter.RegisterNotificationChannel(ch);
                ready = true;
                if (s.notify && !s.notifAsked) { s.notifAsked = true; Ask(); }
                Clear();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Notifications: " + e.Message); }
#endif
        }

        /// <summary>Android 13+ asks the player once for permission to post notifications.</summary>
        public static void Ask()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { if (AndroidNotificationCenter.UserPermissionToPost != PermissionStatus.Allowed) new PermissionRequest(); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Notifications: " + e.Message); }
#endif
        }

        public static void Clear()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!ready) return;
            try { AndroidNotificationCenter.CancelAllNotifications(); } catch { }
#endif
        }

        /// <summary>Every notification worth sending, as (seconds from now, title, text).</summary>
        public static List<(double secs, string title, string text)> Plan(State s)
        {
            var list = new List<(double, string, string)>();
            double now = Clock.Now;
            foreach (var a in s.active)
            {
                if (a.repeat && s.questMaster) continue;   // the Quest Master handles those
                var q = Sim.DefFor(s, a);
                double t = a.end - now;
                if (t > 20) list.Add((t, "A party is back!", q.name + ": open the chest and see what they found."));
            }
            foreach (var c in s.caravans)
            {
                double t = c.end - now;
                if (t > 20) list.Add((t, "The caravan is home", "Your wagon is back from the " + Caravans.Route[c.route].ToLower() + "."));
            }
            // daily chest: tomorrow at 09:00 if today's is claimed, otherwise in 3 hours
            var d = DateTime.Now;
            var next = Goals.LoginPending(s) ? d.AddHours(3) : d.Date.AddDays(1).AddHours(9);
            list.Add(((next - d).TotalSeconds, "Your daily chest is ready", "Day " + Goals.NextStreak(s) + " of your streak is waiting at the tavern."));
            // the next world boss arrives on Monday
            int toMonday = ((int)DayOfWeek.Monday - (int)d.DayOfWeek + 7) % 7;
            if (toMonday == 0) toMonday = 7;
            var mon = d.Date.AddDays(toMonday).AddHours(10);
            list.Add(((mon - d).TotalSeconds, "A new world boss!", "Every innkeeper's heroes are gathering. Send yours to fight."));
            // the coffers stop filling when the offline cap is reached
            double cap = Ledger.OfflineCap(s);
            list.Add((cap, "The coffers are full", "Your tavern has earned all it can while you're away. Come and collect!"));
            list.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            if (list.Count > 20) list.RemoveRange(20, list.Count - 20);
            return list;
        }

        public static void Schedule(State s)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!ready || !s.notify) return;
            try
            {
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                foreach (var n in Plan(s))
                {
                    var an = new AndroidNotification(n.title, n.text, DateTime.Now.AddSeconds(n.secs));
                    AndroidNotificationCenter.SendNotification(an, Channel);
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Notifications: " + e.Message); }
#endif
        }
    }
}
