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
            public float ExpireTime;
            public bool IsPriority;
        }

        private const int MaxTrackedEvents = 24;
        private const float MaxLifetimeSec = 14.0f;
        private const float MinTrooperStartGapSec = 0.45f;
        private const float MinAmbientStartGapSec = 0.18f;
        private const float PriorityDuckDurationSec = 1.2f;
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
        private static float _duckTroopersUntil = -10f;

        public static void PlayAttached(Mission mission, int soundId, Agent speaker, bool isPriority = false, bool isAmbient = false)
        {
            if (mission == null || soundId < 0 || speaker == null || !speaker.IsActive())
                return;

            float now = mission.CurrentTime;
            Vec3 pos = speaker.GetEyeGlobalPosition();
            Vec3 refPos = (Agent.Main != null && Agent.Main.IsActive()) ? Agent.Main.Position : pos;

            lock (Sync)
            {
                // Prune finished entries first so our budget count is exact
                PruneFinishedLocked(now);

                if (isPriority)
                {
                    _duckTroopersUntil = Math.Max(_duckTroopersUntil, now + PriorityDuckDurationSec);
                }
                else
                {
                    // Let recent player / Ellie / Beth voice breathe cleanly
                    if (now < _duckTroopersUntil)
                        return;

                    // Stagger starts gently so voices never mash on the exact same frame
                    float minGap = isAmbient ? MinAmbientStartGapSec : MinTrooperStartGapSec;
                    if (now - _lastTrooperStartTime < minGap)
                        return;

                    int maxVoices = isAmbient
                        ? BattlefieldVoicesSettings.MaxAmbientVoices
                        : BattlefieldVoicesSettings.MaxSimultaneousVoices;
                    int activeTroopers = 0;
                    int farthestIdx = -1;
                    float farthestDistSq = -1f;

                    for (int i = 0; i < Active.Count; i++)
                    {
                        ActiveVoice v = Active[i];
                        if (v.IsPriority)
                            continue;
                        activeTroopers++;
                        float dSq = (v.Speaker != null && v.Speaker.IsActive())
                            ? v.Speaker.Position.DistanceSquared(refPos)
                            : float.MaxValue;
                        if (dSq > farthestDistSq)
                        {
                            farthestDistSq = dSq;
                            farthestIdx = i;
                        }
                    }

                    if (activeTroopers >= maxVoices)
                    {
                        // Gate at start only — never kick an already-playing voice mid-sentence!
                        return;
                    }

                    _lastTrooperStartTime = now;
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
                                    ExpireTime = now + MaxLifetimeSec,
                                    IsPriority = isPriority
                                });
                            }
                            return;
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
            }
            catch
            {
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
                    ReleaseEntry(v);
                    Active.RemoveAt(i);
                }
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
                _duckTroopersUntil = -10f;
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
