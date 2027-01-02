using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    /// <summary>
    /// Tracks active 3D SoundEvents so voices physically follow moving speakers every frame,
    /// AND enforces a clean voice budget, minimum start staggering, distance preemption,
    /// and hero/player priority ducking so battles stay loud yet intelligible.
    /// </summary>
    internal static class MovingVoiceTracker
    {
        private sealed class ActiveVoice
        {
            public SoundEvent Event;
            public Agent Speaker;
            public string ClipTag;
            public float StartTime;
            public float ExpireTime;
            public bool IsPriority;
            public bool IsNearField;
        }

        private const int MaxTrackedEvents = 24;
        private const int ReservedNearFieldSlots = 2;
        private const float NearFieldRadiusMeters = 15.0f;
        private const float NearFieldRadiusSq = NearFieldRadiusMeters * NearFieldRadiusMeters;
        private const float MaxLifetimeSec = 14.0f;
        private const float MinTrooperStartGapSec = 0.45f;
        private const float MinNearFieldStartGapSec = 0.10f;
        private const float MinAmbientStartGapSec = 0.18f;
        private const float PriorityDuckDurationSec = 1.2f;
        private const float NearFieldPriorityDuckSec = 0.30f;
        private const float MaxAutoPreloadRadiusMeters = 150.0f;
        private const float DistanceCullHysteresisMeters = 15.0f;

        internal static float GetEffectivePreloadRadius()
        {
            float nearRad = BattlefieldVoicesSettings.NearPriorityRadiusMeters;
            if (nearRad <= 0f)
                return 0f;
            float textRad = Math.Min(MaxAutoPreloadRadiusMeters, (float)BattlefieldVoicesSettings.FloatingVisibleRadiusMeters);
            float baseRad = Math.Max(nearRad, textRad);
            try
            {
                var s = TaleWorlds.CampaignSystem.Settlements.Settlement.CurrentSettlement;
                if (s != null && s.IsVillage)
                    baseRad = Math.Max(baseRad, 90.0f);
            }
            catch { }
            return baseRad;
        }

        private static readonly object Sync = new object();
        private static readonly List<ActiveVoice> Active = new List<ActiveVoice>(MaxTrackedEvents);
        private static float _lastTrooperStartTime = -10f;
        private static float _lastNearFieldStartTime = -10f;
        private static float _duckMidFieldUntil = -10f;
        private static float _duckNearFieldUntil = -10f;
        private static float _nextSizeCheckTime = -10f;
        private static int _cachedAliveHumans = 0;

        private static void GetBattleScaledBudgets(Mission mission, float now, bool isAmbient, out int nearSlots, out int midSlots)
        {
            nearSlots = ReservedNearFieldSlots;
            if (isAmbient)
            {
                midSlots = BattlefieldVoicesSettings.MaxAmbientVoices;
                return;
            }

            if (now >= _nextSizeCheckTime || now < _nextSizeCheckTime - 2f)
            {
                _nextSizeCheckTime = now + 1.0f;
                int count = 0;
                try
                {
                    var agents = mission.Agents;
                    if (agents != null)
                    {
                        for (int i = 0; i < agents.Count; i++)
                        {
                            Agent a = agents[i];
                            if (a != null && a.IsActive() && a.IsHuman)
                                count++;
                        }
                    }
                }
                catch { }
                _cachedAliveHumans = count;
            }

            int baseMid = BattlefieldVoicesSettings.MaxSimultaneousVoices;
            int bonus = 0;
            if (_cachedAliveHumans >= 800) { bonus = 4; nearSlots = ReservedNearFieldSlots + 1; }
            else if (_cachedAliveHumans >= 500) bonus = 3;
            else if (_cachedAliveHumans >= 250) bonus = 2;
            else if (_cachedAliveHumans >= 80) bonus = 1;

            midSlots = Math.Min(10, baseMid + bonus);
        }

        /// <summary>
        /// Plays a 3D voice event attached to a moving speaker using a two-tier voice budget:
        /// - Near-field (<= 15m): dedicated reserved slots + short gap + mild hero ducking.
        /// - Mid-field (> 15m): separate MCM-sized pool so distant voices fade in naturally
        ///   as you walk through them without starving nearby speakers or cutting mid-sentence.
        /// Returns true if audio was actually started (so subtitles stay strictly in sync).
        /// </summary>
        public static bool PlayAttached(Mission mission, int soundId, Agent speaker, bool isPriority = false, bool isAmbient = false)
        {
            if (mission == null || soundId < 0 || speaker == null || !speaker.IsActive())
                return false;

            float now = mission.CurrentTime;
            Vec3 pos = speaker.GetEyeGlobalPosition();
            Vec3 refPos = (Agent.Main != null && Agent.Main.IsActive()) ? Agent.Main.Position : pos;
            bool isNearField = !isPriority && speaker.Position.DistanceSquared(refPos) <= NearFieldRadiusSq;

            lock (Sync)
            {
                // Prune finished entries first so our budget count is exact
                PruneFinishedLocked(now);

                if (isPriority)
                {
                    _duckMidFieldUntil = Math.Max(_duckMidFieldUntil, now + PriorityDuckDurationSec);
                    _duckNearFieldUntil = Math.Max(_duckNearFieldUntil, now + NearFieldPriorityDuckSec);
                }
                else
                {
                    // Softened priority ducking: keep mid-field quiet longer so hero lines breathe,
                    // while near-field speakers recover quickly and don't feel muted right beside you.
                    if (isNearField)
                    {
                        if (now < _duckNearFieldUntil)
                            return false;
                        if (now - _lastNearFieldStartTime < MinNearFieldStartGapSec)
                            return false;
                    }
                    else
                    {
                        if (now < _duckMidFieldUntil)
                            return false;
                        float minGap = isAmbient ? MinAmbientStartGapSec : MinTrooperStartGapSec;
                        if (now - _lastTrooperStartTime < minGap)
                            return false;
                    }

                    GetBattleScaledBudgets(mission, now, isAmbient, out int maxNearVoices, out int maxMidVoices);
                    int activeNear = 0;
                    int activeMid = 0;

                    for (int i = 0; i < Active.Count; i++)
                    {
                        ActiveVoice v = Active[i];
                        if (v.IsPriority)
                            continue;
                        if (v.IsNearField)
                            activeNear++;
                        else
                            activeMid++;
                    }

                    // Gate at start only — never kick an already-playing voice mid-sentence!
                    if (isNearField)
                    {
                        if (activeNear >= maxNearVoices)
                            return false;
                        _lastNearFieldStartTime = now;
                    }
                    else
                    {
                        if (activeMid >= maxMidVoices)
                            return false;
                        _lastTrooperStartTime = now;
                    }
                }
            }

            try
            {
                if (mission.Scene != null)
                {
                    SoundEvent ev = SoundEvent.CreateEvent(soundId, mission.Scene);
                    if (ev != null && ev.IsValid)
                    {
                        ev.SetPosition(pos);
                        if (ev.Play())
                        {
                            lock (Sync)
                            {
                                if (Active.Count >= MaxTrackedEvents)
                                {
                                    ReleaseEntry(Active[0]);
                                    Active.RemoveAt(0);
                                }
                                Active.Add(new ActiveVoice
                                {
                                    Event = ev,
                                    Speaker = speaker,
                                    ClipTag = $"id={soundId}",
                                    StartTime = now,
                                    ExpireTime = now + MaxLifetimeSec,
                                    IsPriority = isPriority,
                                    IsNearField = isNearField
                                });
                            }
                            return true;
                        }
                        ev.Release();
                    }
                }
            }
            catch
            {
            }

            // Safe fallback if SoundEvent creation fails for any reason
            try
            {
                mission.MakeSound(soundId, pos, false, true, speaker.Index, -1);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void Tick(Mission mission)
        {
            if (mission == null)
                return;

            float now = mission.CurrentTime;
            Agent main = Agent.Main;
            bool hasMain = main != null && main.IsActive();
            Vec3 mainPos = hasMain ? main.Position : Vec3.Zero;
            float preloadRad = GetEffectivePreloadRadius();
            float cullDistSq = (preloadRad > 0f)
                ? (preloadRad + DistanceCullHysteresisMeters) * (preloadRad + DistanceCullHysteresisMeters)
                : 0f;

            lock (Sync)
            {
                for (int i = Active.Count - 1; i >= 0; i--)
                {
                    ActiveVoice v = Active[i];
                    try
                    {
                        if (v.Event != null && v.Event.IsValid && v.Event.IsPlaying() && now < v.ExpireTime)
                        {
                            if (v.Speaker != null && v.Speaker.IsActive())
                            {
                                // Real-time distance culling: drop non-priority speakers once they drift well beyond preload range
                                if (!v.IsPriority && hasMain && cullDistSq > 0f
                                    && v.Speaker.Position.DistanceSquared(mainPos) > cullDistSq)
                                {
                                    ReleaseEntry(v);
                                    Active.RemoveAt(i);
                                    continue;
                                }
                                v.Event.SetPosition(v.Speaker.GetEyeGlobalPosition());
                            }
                            continue;
                        }
                    }
                    catch
                    {
                    }
                    float elapsed = now - v.StartTime;
                    if (elapsed > 0.05f && elapsed < 1.2f)
                    {
                        HeroVoicePlayer.Log($"Voice ended early: {v.ClipTag} elapsed={elapsed:0.00}s near={v.IsNearField} prio={v.IsPriority}");
                    }
                    ReleaseEntry(v);
                    Active.RemoveAt(i);
                }
            }
        }

        public static bool IsNearOrPriorityPlaying()
        {
            lock (Sync)
            {
                for (int i = 0; i < Active.Count; i++)
                {
                    ActiveVoice v = Active[i];
                    if (!v.IsPriority && !v.IsNearField)
                        continue;
                    try
                    {
                        if (v.Event != null && v.Event.IsValid && v.Event.IsPlaying())
                            return true;
                    }
                    catch
                    {
                    }
                }
                return false;
            }
        }

        public static void Clear()
        {
            lock (Sync)
            {
                for (int i = 0; i < Active.Count; i++)
                {
                    ReleaseEntry(Active[i]);
                }
                Active.Clear();
                _lastTrooperStartTime = -10f;
                _lastNearFieldStartTime = -10f;
                _duckMidFieldUntil = -10f;
                _duckNearFieldUntil = -10f;
                _nextSizeCheckTime = -10f;
                _cachedAliveHumans = 0;
            }
        }

        private static void PruneFinishedLocked(float now)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                ActiveVoice v = Active[i];
                bool alive = false;
                try
                {
                    alive = v.Event != null && v.Event.IsValid && v.Event.IsPlaying() && now < v.ExpireTime;
                }
                catch
                {
                }
                if (!alive)
                {
                    float elapsed = now - v.StartTime;
                    if (elapsed > 0.05f && elapsed < 1.2f)
                    {
                        HeroVoicePlayer.Log($"Voice ended early: {v.ClipTag} elapsed={elapsed:0.00}s near={v.IsNearField} prio={v.IsPriority}");
                    }
                    ReleaseEntry(v);
                    Active.RemoveAt(i);
                }
            }
        }

        private static void ReleaseEntry(ActiveVoice v)
        {
            try
            {
                if (v?.Event != null && v.Event.IsValid)
                {
                    if (v.Event.IsPlaying())
                        v.Event.Stop();
                    v.Event.Release();
                }
            }
            catch
            {
            }
        }
    }
}
