using System;
using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    internal static class SpeakerLabelTracker
    {
        public sealed class Entry
        {
            public Agent Speaker;
            public Vec3 FallbackPos;
            public string DisplayText;
            public Color LabelColor;
            public float ExpireTime;
            public float TotalDuration;
        }

        public const int MaxActiveLabels = 28;

        // Green = Player's own troop | Blue = Ally | Red = Enemy
        private static readonly Color OwnTroopColor = Color.FromUint(0xFF5CE65C);
        private static readonly Color AllyColor = Color.FromUint(0xFF5CB8FF);
        private static readonly Color EnemyColor = Color.FromUint(0xFFFF5555);

        private static readonly object Sync = new object();
        private static readonly List<Entry> Entries = new List<Entry>(MaxActiveLabels);

        public static void Clear()
        {
            lock (Sync)
            {
                Entries.Clear();
            }
        }

        public static void Notify(Agent speaker, Vec3 worldPos, string clipId, bool forceOwnTeam = false)
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission == null)
                    return;

                if (HeroVoicePlayer.IsEllieAgent(speaker))
                {
                    if (!BattlefieldVoicesSettings.EllieFloatingEnabled)
                        return;
                }
                else if (HeroVoicePlayer.IsElizabethAgent(speaker))
                {
                    if (!BattlefieldVoicesSettings.BethFloatingEnabled)
                        return;
                }
                else
                {
                    if (!BattlefieldVoicesSettings.SoldierFloatingEnabled)
                        return;
                }

                var (subtitle, dur) = VoiceSubtitles.Get(clipId);
                if (string.IsNullOrEmpty(subtitle))
                {
                    subtitle = clipId;
                    dur = 2.6f;
                }

                Color color = ResolveColor(mission, speaker, forceOwnTeam);
                string displayText = subtitle;
                float now = mission.CurrentTime;
                float duration = Math.Max(2.0f, dur + 0.55f);

                lock (Sync)
                {
                    // Replace any existing active label for the same speaker
                    if (speaker != null)
                    {
                        for (int i = Entries.Count - 1; i >= 0; i--)
                        {
                            if (Entries[i].Speaker == speaker)
                                Entries.RemoveAt(i);
                        }
                    }

                    // Prune expired
                    for (int i = Entries.Count - 1; i >= 0; i--)
                    {
                        if (now >= Entries[i].ExpireTime)
                            Entries.RemoveAt(i);
                    }

                    if (Entries.Count >= MaxActiveLabels)
                        Entries.RemoveAt(0);

                    Entries.Add(new Entry
                    {
                        Speaker = speaker,
                        FallbackPos = worldPos,
                        DisplayText = displayText,
                        LabelColor = color,
                        ExpireTime = now + duration,
                        TotalDuration = duration
                    });
                }
            }
            catch (Exception ex)
            {
                HeroVoicePlayer.Log("SpeakerLabelTracker.Notify error: " + ex.Message);
            }
        }

        public static int Snapshot(float now, List<Entry> target)
        {
            target.Clear();
            lock (Sync)
            {
                for (int i = Entries.Count - 1; i >= 0; i--)
                {
                    if (now >= Entries[i].ExpireTime)
                    {
                        Entries.RemoveAt(i);
                        continue;
                    }
                    target.Add(Entries[i]);
                }
            }
            return target.Count;
        }

        private static Color ResolveColor(Mission mission, Agent speaker, bool forceOwnTeam)
        {
            if (forceOwnTeam || speaker == null || speaker.Team == null)
                return OwnTroopColor;

            Team playerTeam = mission.PlayerTeam;
            if (playerTeam != null)
            {
                if (speaker.Team == playerTeam)
                    return OwnTroopColor;
                if (speaker.Team.IsPlayerAlly)
                    return AllyColor;
                if (speaker.Team.IsPlayerEnemy)
                    return EnemyColor;
            }
            return OwnTroopColor;
        }

        private static string ResolveSpeakerName(Agent speaker, string clipId)
        {
            if (speaker != null)
            {
                string n = speaker.Name;
                if (!string.IsNullOrEmpty(n))
                    return n;
            }
            if (clipId != null && clipId.StartsWith("bv_chorus_", StringComparison.Ordinal))
                return "Squad";
            return "Soldier";
        }
    }
}
