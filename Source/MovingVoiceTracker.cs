using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    /// <summary>
    /// Tracks active 3D SoundEvents and updates their world position every frame
    /// so voices physically follow moving soldiers, galloping cavalry, and heroes.
    /// </summary>
    internal static class MovingVoiceTracker
    {
        private sealed class ActiveVoice
        {
            public SoundEvent Event;
            public Agent Speaker;
            public float ExpireTime;
        }

        private const int MaxTrackedEvents = 32;
        private const float MaxLifetimeSec = 9.0f;

        private static readonly object Sync = new object();
        private static readonly List<ActiveVoice> Active = new List<ActiveVoice>(MaxTrackedEvents);

        public static void PlayAttached(Mission mission, int soundId, Agent speaker)
        {
            if (mission == null || soundId < 0 || speaker == null || !speaker.IsActive())
                return;

            Vec3 pos = speaker.GetEyeGlobalPosition();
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
                                    ExpireTime = mission.CurrentTime + MaxLifetimeSec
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
