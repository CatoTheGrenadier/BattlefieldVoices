using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace BattlefieldVoices
{
    public sealed class BattlefieldVoicesSettings : AttributeGlobalSettings<BattlefieldVoicesSettings>
    {
        public override string Id => "BattlefieldVoices_v1";
        public override string DisplayName => "Battlefield Voices";
        public override string FolderName => "BattlefieldVoices";
        public override string FormatType => "json2";

        [SettingPropertyBool(
            "Show Voice Text in Console",
            Order = 0,
            RequireRestart = false,
            HintText = "Print spoken lines as [Voice] messages in the bottom-left game log.")]
        [SettingPropertyGroup("Display", GroupOrder = 0)]
        public bool ShowConsoleLogs { get; set; } = true;

        [SettingPropertyBool(
            "Floating Text on Soldiers",
            Order = 1,
            RequireRestart = false,
            HintText = "Show floating subtitle text above regular soldiers' heads when they speak.")]
        [SettingPropertyGroup("Display", GroupOrder = 0)]
        public bool ShowSoldierFloatingText { get; set; } = true;

        [SettingPropertyBool(
            "Floating Text Above Ellie",
            Order = 2,
            RequireRestart = false,
            HintText = "Show floating subtitle text above Ellie Williams' head when she speaks.")]
        [SettingPropertyGroup("Display", GroupOrder = 0)]
        public bool ShowEllieFloatingText { get; set; } = true;

        [SettingPropertyBool(
            "Floating Text Above Beth",
            Order = 3,
            RequireRestart = false,
            HintText = "Show floating subtitle text above Elizabeth of York's head when she speaks.")]
        [SettingPropertyGroup("Display", GroupOrder = 0)]
        public bool ShowBethFloatingText { get; set; } = true;

        [SettingPropertyInteger(
            "Floating Text Size",
            14,
            42,
            "0",
            Order = 4,
            RequireRestart = false,
            HintText = "Font size of floating subtitle text above characters' heads (default 24).")]
        [SettingPropertyGroup("Display", GroupOrder = 0)]
        public int FloatingTextSize { get; set; } = 24;

        [SettingPropertyInteger(
            "Floating Text Visible Radius (m)",
            0,
            500,
            "0'm'",
            Order = 5,
            RequireRestart = false,
            HintText = "Maximum distance from the camera where floating subtitle labels are visible (0 = hidden, 500 = entire battlefield). Does not affect audio.")]
        [SettingPropertyGroup("Display", GroupOrder = 0)]
        public int FloatingTextVisibleRadius { get; set; } = 60;

        [SettingPropertyInteger(
            "Vanilla Screams / Shouts (%)",
            0,
            100,
            "0'%'",
            Order = 0,
            RequireRestart = false,
            HintText = "Percentage of vanilla Bannerlord soldier battle shouts and screams allowed to play (0 = muted, 100 = vanilla). Does not affect Realistic Combat Sounds or Battlefield Voices.")]
        [SettingPropertyGroup("Audio", GroupOrder = 1)]
        public int VanillaVoicePercent { get; set; } = 35;

        [SettingPropertyBool(
            "Boost Shout Frequency in Heavy Combat",
            Order = 1,
            RequireRestart = false,
            HintText = "When casualties spike during intense melee, Battlefield Voices temporarily shouts more often with fiercer lines. Does not change vanilla screams.")]
        [SettingPropertyGroup("Audio", GroupOrder = 1)]
        public bool DynamicCombatIntensity { get; set; } = true;

        [SettingPropertyBool(
            "Post-Battle Map Line (Ellie/Beth)",
            Order = 2,
            RequireRestart = false,
            HintText = "Play a 2D Ellie or Beth victory remark when returning to the campaign map after clicking Done.")]
        [SettingPropertyGroup("Audio", GroupOrder = 1)]
        public bool PostBattleHeroMapLine { get; set; } = false;

        [SettingPropertyInteger(
            "Battlefield Voices Frequency (%)",
            10,
            1000,
            "0'%'",
            Order = 3,
            RequireRestart = false,
            HintText = "Overall frequency multiplier for Battlefield Voices soldier/faction/clan shouts (100% = default, up to 1000%). Does not affect Ellie & Beth.")]
        [SettingPropertyGroup("Audio", GroupOrder = 1)]
        public int ModVoiceFrequencyPercent { get; set; } = 100;

        [SettingPropertyInteger(
            "Near-Player Sound Radius (m)",
            0,
            500,
            "0'm'",
            Order = 4,
            RequireRestart = false,
            HintText = "Maximum distance from you where troops play 3D voice audio (0 = no voice audio, 500 = entire battlefield). Does not affect floating text.")]
        [SettingPropertyGroup("Audio", GroupOrder = 1)]
        public int NearPlayerPriorityRadius { get; set; } = 60;

        [SettingPropertyInteger(
            "Max Simultaneous Trooper Voices",
            1,
            8,
            "0",
            Order = 5,
            RequireRestart = false,
            HintText = "Maximum number of regular soldier voices allowed to play at the same time (default 3). Closer speakers preempt farther ones; Ellie, Beth, and Player (V) always have priority.")]
        [SettingPropertyGroup("Audio", GroupOrder = 1)]
        public int MaxSimultaneousTrooperVoices { get; set; } = 3;

        internal static bool ConsoleLogsEnabled => SafeGet(() => Instance?.ShowConsoleLogs ?? true);
        internal static bool SoldierFloatingEnabled => SafeGet(() => Instance?.ShowSoldierFloatingText ?? true);
        internal static bool EllieFloatingEnabled => SafeGet(() => Instance?.ShowEllieFloatingText ?? true);
        internal static bool BethFloatingEnabled => SafeGet(() => Instance?.ShowBethFloatingText ?? true);
        internal static int FloatingFontSize => SafeGetInt(() => Instance?.FloatingTextSize ?? 24, 24, 14, 42);
        internal static int FloatingVisibleRadiusMeters => SafeGetInt(() => Instance?.FloatingTextVisibleRadius ?? 60, 60, 0, 500);
        internal static int VanillaVoicePercentClamped => SafeGetInt(() => Instance?.VanillaVoicePercent ?? 35, 35, 0, 100);
        internal static bool DynamicIntensityEnabled => SafeGet(() => Instance?.DynamicCombatIntensity ?? true);
        internal static bool PostBattleHeroMapLineEnabled => SafeGet(() => Instance?.PostBattleHeroMapLine ?? false);
        internal static float ModFrequencyScale => SafeGetInt(() => Instance?.ModVoiceFrequencyPercent ?? 100, 100, 10, 1000) / 100f;
        internal static float NearPriorityRadiusMeters => SafeGetInt(() => Instance?.NearPlayerPriorityRadius ?? 60, 60, 0, 500);
        internal static int MaxSimultaneousVoices => SafeGetInt(() => Instance?.MaxSimultaneousTrooperVoices ?? 3, 3, 1, 8);

        private static bool SafeGet(System.Func<bool> getter)
        {
            try
            {
                return getter();
            }
            catch
            {
                return true;
            }
        }

        private static int SafeGetInt(System.Func<int> getter, int fallback, int min, int max)
        {
            try
            {
                int v = getter();
                if (v < min) return min;
                if (v > max) return max;
                return v;
            }
            catch
            {
                return fallback;
            }
        }
    }
}
