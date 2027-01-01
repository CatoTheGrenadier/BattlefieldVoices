using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    internal static class VanillaVoicePatch
    {
        private static readonly object Sync = new object();
        private static readonly Random Rng = new Random();
        private static bool _patched;

        public static void EnsurePatched()
        {
            if (_patched)
                return;

            try
            {
                _patched = true;
                var harmony = new Harmony("com.battlefieldvoices.vanillavoice");
                MethodInfo target = typeof(Agent).GetMethod(
                    "MakeVoice",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[]
                    {
                        typeof(SkinVoiceManager.SkinVoiceType),
                        typeof(SkinVoiceManager.CombatVoiceNetworkPredictionType)
                    },
                    null);

                if (target == null)
                {
                    HeroVoicePlayer.Log("VanillaVoicePatch: Agent.MakeVoice not found.");
                    return;
                }

                MethodInfo prefix = typeof(VanillaVoicePatch).GetMethod(
                    nameof(MakeVoicePrefix),
                    BindingFlags.NonPublic | BindingFlags.Static);

                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                HeroVoicePlayer.Log("VanillaVoicePatch: patched Agent.MakeVoice cleanly.");
            }
            catch (Exception ex)
            {
                HeroVoicePlayer.Log("VanillaVoicePatch error: " + ex.Message);
            }
        }

        private static bool MakeVoicePrefix(
            Agent __instance,
            SkinVoiceManager.SkinVoiceType voiceType,
            SkinVoiceManager.CombatVoiceNetworkPredictionType predictionType)
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission == null || mission.CombatType != Mission.MissionCombatType.Combat)
                    return true;

                if (__instance == null || __instance.IsMainAgent)
                    return true;

                int pct = BattlefieldVoicesSettings.VanillaVoicePercentClamped;
                if (pct <= 0)
                    return false;

                bool ducking = MovingVoiceTracker.IsNearOrPriorityPlaying();
                if (ducking)
                    pct = Math.Max(5, pct / 4);
                else if (pct >= 100)
                    return true;

                lock (Sync)
                {
                    return Rng.Next(100) < pct;
                }
            }
            catch
            {
                return true;
            }
        }
    }
}
