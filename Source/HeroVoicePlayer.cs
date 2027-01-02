using System;
using System.Collections.Generic;
using System.IO;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    internal static class HeroVoicePlayer
    {
        public const string EllieTemplateId = "spc_ellie_williams";
        public const string ElizabethHeroId = "dadg_lord_1_5";

        private static readonly object LockObj = new object();
        private static readonly Dictionary<string, int> SoundIdCache3D = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly HashSet<string> LoggedUnresolved3D = new HashSet<string>(StringComparer.Ordinal);
        private static int _heroPlayLogs;
        private static string _hero2DDir;
        private static string _ellie2DDir;
        private static SoundEvent _active2DEvent;

        private static string Hero2DDir
        {
            get
            {
                if (_hero2DDir == null)
                {
                    try
                    {
                        string dllDir = System.IO.Path.GetDirectoryName(typeof(HeroVoicePlayer).Assembly.Location) ?? string.Empty;
                        // bin\Win64_Shipping_Client -> Module root -> ModuleSounds\HeroVoices
                        string modRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(dllDir, "..", ".."));
                        _hero2DDir = System.IO.Path.Combine(modRoot, "ModuleSounds", "HeroVoices");
                        // Companion-owned portable Ellie audio directory
                        string modulesRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(modRoot, ".."));
                        _ellie2DDir = System.IO.Path.Combine(modulesRoot, "EllieWilliams", "ModuleSounds", "HeroVoices");
                    }
                    catch
                    {
                        _hero2DDir = string.Empty;
                        _ellie2DDir = string.Empty;
                    }
                }
                return _hero2DDir;
            }
        }

        private static string Resolve2DPath(string clipId)
        {
            string defaultDir = Hero2DDir;
            if (!string.IsNullOrEmpty(_ellie2DDir))
            {
                string elliePath = System.IO.Path.Combine(_ellie2DDir, clipId + ".ogg");
                if (File.Exists(elliePath))
                    return elliePath;
            }
            if (!string.IsNullOrEmpty(defaultDir))
                return System.IO.Path.Combine(defaultDir, clipId + ".ogg");
            return string.Empty;
        }

        public static bool IsEllie(Hero hero)
        {
            if (hero == null)
                return false;
            try
            {
                if (hero.Template != null && string.Equals(hero.Template.StringId, EllieTemplateId, StringComparison.Ordinal))
                    return true;
                if (hero.CharacterObject != null && hero.CharacterObject.StringId != null
                    && hero.CharacterObject.StringId.StartsWith(EllieTemplateId, StringComparison.Ordinal))
                    return true;
            }
            catch
            {
            }
            return false;
        }

        public static bool IsElizabeth(Hero hero)
        {
            if (hero == null)
                return false;
            try
            {
                return string.Equals(hero.StringId, ElizabethHeroId, StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsEllieAgent(Agent agent)
        {
            if (agent == null || !agent.IsHuman)
                return false;
            try
            {
                if (agent.Character is CharacterObject co)
                {
                    if (co.HeroObject != null && IsEllie(co.HeroObject))
                        return true;
                    if (co.StringId != null && co.StringId.StartsWith(EllieTemplateId, StringComparison.Ordinal))
                        return true;
                }
            }
            catch
            {
            }
            return false;
        }

        public static bool IsElizabethAgent(Agent agent)
        {
            if (agent == null || !agent.IsHuman)
                return false;
            try
            {
                if (agent.Character is CharacterObject co)
                {
                    if (co.HeroObject != null && IsElizabeth(co.HeroObject))
                        return true;
                    if (string.Equals(co.StringId, ElizabethHeroId, StringComparison.Ordinal))
                        return true;
                }
            }
            catch
            {
            }
            return false;
        }

        public static void Play2D(string clipId)
        {
            if (string.IsNullOrEmpty(clipId))
                return;

            lock (LockObj)
            {
                Stop2DInternal();
                try
                {
                    string fullPath = Resolve2DPath(clipId);
                    if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                    {
                        Log($"Play2D missing file: {fullPath}");
                        return;
                    }

                    SoundEvent ev = SoundEvent.CreateEventFromExternalFile("event:/Extra/voiceover", fullPath, null, false, false);
                    if (ev != null && ev.IsValid)
                    {
                        if (ev.Play())
                        {
                            _active2DEvent = ev;
                            Log($"Play2D ok: {clipId}");
                        }
                        else
                        {
                            ev.Release();
                            Log($"Play2D failed to play: {clipId}");
                        }
                    }
                    else
                    {
                        Log($"Play2D invalid SoundEvent: {clipId}");
                    }
                }
                catch
                {
                }
            }
        }

        public static void Stop2D()
        {
            lock (LockObj)
            {
                Stop2DInternal();
            }
        }

        private static void Stop2DInternal()
        {
            if (_active2DEvent != null)
            {
                try
                {
                    if (_active2DEvent.IsValid)
                    {
                        _active2DEvent.Stop();
                        _active2DEvent.Release();
                    }
                }
                catch
                {
                }
                _active2DEvent = null;
            }
        }

        public static void Play3D(Mission mission, string clipId, Agent speaker)
        {
            if (mission == null || string.IsNullOrEmpty(clipId) || speaker == null || !speaker.IsActive())
                return;

            try
            {
                int soundId;
                lock (LockObj)
                {
                    if (!SoundIdCache3D.TryGetValue(clipId, out soundId))
                    {
                        soundId = SoundEvent.GetEventIdFromString("hv/" + clipId);
                        SoundIdCache3D[clipId] = soundId;
                    }
                }

                if (soundId >= 0)
                {
                    Vec3 pos = speaker.GetEyeGlobalPosition();
                    MovingVoiceTracker.PlayAttached(mission, soundId, speaker, isPriority: true);
                    SpeakerLabelTracker.Notify(speaker, pos, clipId, true);
                    if (BattlefieldVoicesSettings.ConsoleLogsEnabled)
                    {
                        string spokenText = VoiceSubtitles.Get(clipId).Text;
                        if (string.IsNullOrEmpty(spokenText))
                            spokenText = clipId;
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Voice] {speaker.Name}: {spokenText}",
                            new Color(1.0f, 0.84f, 0.40f)));
                    }
                    if (_heroPlayLogs++ < 30)
                    {
                        Log($"Play hero: hv/{clipId} (id={soundId}, speaker={speaker.Name})");
                    }
                }
                else
                {
                    bool shouldLog;
                    lock (LockObj)
                    {
                        shouldLog = LoggedUnresolved3D.Add(clipId);
                    }
                    if (shouldLog)
                    {
                        Log($"HeroVoicePlayer.Play3D unresolved sound: hv/{clipId}");
                    }
                }
            }
            catch
            {
            }
        }

        private static bool _logSizeChecked;

        internal static void Log(string message)
        {
            try
            {
                string path = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Mount and Blade II Bannerlord",
                    "BattlefieldVoices.log");
                if (!_logSizeChecked)
                {
                    _logSizeChecked = true;
                    var fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > 2 * 1024 * 1024)
                    {
                        File.WriteAllText(path, DateTime.Now.ToString("s") + "  [Log rotated: exceeded 2 MB]" + Environment.NewLine);
                    }
                }
                File.AppendAllText(path, DateTime.Now.ToString("s") + "  " + message + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
