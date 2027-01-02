using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    public sealed class BattlefieldVoicesSubModule : MBSubModuleBase
    {
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            VanillaVoicePatch.EnsurePatched();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            try
            {
                if (gameStarterObject is CampaignGameStarter campaignStarter)
                {
                    campaignStarter.AddBehavior(new HeroVoicesCampaignBehavior());
                }
            }
            catch
            {
                // Never disrupt campaign startup.
            }
        }

        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);

            try
            {
                if (mission == null)
                    return;

                string scene = mission.SceneName ?? string.Empty;
                bool isArena = scene.IndexOf("arena", StringComparison.OrdinalIgnoreCase) >= 0
                    || scene.IndexOf("tournament", StringComparison.OrdinalIgnoreCase) >= 0;

                if (mission.GetMissionBehavior<PeacefulChatterBehavior>() == null)
                {
                    mission.AddMissionBehavior(new PeacefulChatterBehavior());
                }

                if (mission.GetMissionBehavior<SpeakerLabelMissionView>() == null)
                {
                    mission.AddMissionBehavior(new SpeakerLabelMissionView());
                }

                if (mission.GetMissionBehavior<VoiceWheelMissionView>() == null)
                {
                    mission.AddMissionBehavior(new VoiceWheelMissionView());
                }

                if (isArena)
                    return;

                // Always attach BattlefieldVoicesBehavior on combat-capable missions,
                // because Bannerlord sometimes sets Mission.Mode after OnMissionBehaviorInitialize.
                // BattlefieldVoicesBehavior itself strictly gates shouting to MissionMode.Battle/Deployment
                // with an active enemy team (so peaceful villages/towns/keeps never trigger shouts).
                if (mission.CombatType == Mission.MissionCombatType.Combat
                    && mission.GetMissionBehavior<BattlefieldVoicesBehavior>() == null)
                {
                    mission.AddMissionBehavior(new BattlefieldVoicesBehavior());
                }

                if (mission.GetMissionBehavior<HeroVoicesMissionBehavior>() == null)
                {
                    mission.AddMissionBehavior(new HeroVoicesMissionBehavior());
                }

                if (mission.GetMissionBehavior<PeacefulChatterBehavior>() == null)
                {
                    mission.AddMissionBehavior(new PeacefulChatterBehavior());
                }

                if (mission.GetMissionBehavior<SpeakerLabelMissionView>() == null)
                {
                    mission.AddMissionBehavior(new SpeakerLabelMissionView());
                }
            }
            catch
            {
                // Never disrupt mission initialization.
            }
        }
    }
}
