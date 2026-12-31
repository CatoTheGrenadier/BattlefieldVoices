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

        private const int MaxTrackedEvents = 16;
        private const float MaxLifetimeSec = 9.0f;
        private const float MinTrooperStartGapSec = 0.45f;
        private const float PriorityDuckDurationSec = 1.2f;

        private static readonly object Sync = new object();
        private static readonly List<ActiveVoice> Active = new List<ActiveVoice>(MaxTrackedEvents);
        private static float _lastTrooperStartTime = -10f;
        private static float _duckTroopersUntil = -10f;

        public static void PlayAttached(Mission mission, int soundId, Agent speaker, bool isPriority = false)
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

                    // Stagger trooper starts so two voices never mash on the exact same frame
                    if (now - _lastTrooperStartTime < MinTrooperStartGapSec)
                        return;

                    int maxTroopers = BattlefieldVoicesSettings.MaxSimultaneousVoices;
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

                    if (activeTroopers >= maxTroopers)
                    {
                        float newDistSq = pos.DistanceSquared(refPos);
                        // Preempt farthest active trooper only if the new speaker is meaningfully closer (~4m hysteresis)
                        float preemptThreshold = Math.Max(0f, (float)Math.Sqrt(farthestDistSq) - 4.0f);
                        if (farthestIdx >= 0 && newDistSq < preemptThreshold * preemptThreshold)
                        {
                            ReleaseEntry(Active[farthestIdx]);
                            Active.RemoveAt(farthestIdx);
                        }
                        else
                        {
                            return;
                        }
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
