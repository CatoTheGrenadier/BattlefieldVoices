using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    /// <summary>
    /// Full ambient chatter system for towns, villages, taverns, lord's halls, prisons,
    /// town stealth, hideouts, and tournament arenas.
    /// Completely silent during regular field/siege battles and conversations.
    /// Routes strictly by location, role/occupation, faction/culture, gender (agent.IsFemale),
    /// and age (skipping Age &lt; 16; young 16-34 vs older 35+).
    /// </summary>
    public sealed class PeacefulChatterBehavior : MissionBehavior
    {
        private sealed class ScheduledLine
        {
            public float FireTime;
            public string Clip;
            public Agent Speaker;
        }

        private static string[] Range(string prefix, int from, int to)
        {
            var arr = new string[to - from + 1];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = $"{prefix}{(from + i):00}";
            return arr;
        }

        private static string[] Grid(string prefix, int gFrom, int gTo, int iFrom, int iTo)
        {
            var list = new List<string>((gTo - gFrom + 1) * (iTo - iFrom + 1));
            for (int g = gFrom; g <= gTo; g++)
                for (int i = iFrom; i <= iTo; i++)
                    list.Add($"{prefix}{g:00}_{i:00}");
            return list.ToArray();
        }

        // P1: Town civilians (gender + age)
        private static readonly string[] TownMY = Range("p1_town_civ_m_y_", 1, 20);
        private static readonly string[] TownMO = Range("p1_town_civ_m_o_", 1, 20);
        private static readonly string[] TownFY = Range("p1_town_civ_f_y_", 1, 20);
        private static readonly string[] TownFO = Range("p1_town_civ_f_o_", 1, 20);

        // P2: Peace guards
        private static readonly string[] Guards = Range("p2_guard_", 1, 60);

        // P3: Village civilians (gender + age)
        private static readonly string[] VillMY = Range("p3_vill_m_y_", 1, 20);
        private static readonly string[] VillMO = Range("p3_vill_m_o_", 1, 20);
        private static readonly string[] VillFY = Range("p3_vill_f_y_", 1, 20);
        private static readonly string[] VillFO = Range("p3_vill_f_o_", 1, 20);

        // P4 & P4b: Tavern patrons & Tavern Maids + Flirting
        private static readonly string[] TavMY = Range("p4_tav_m_y_", 1, 30);
        private static readonly string[] TavMO = Range("p4_tav_m_o_", 1, 30);
        private static readonly string[] TavFlirtMY = Range("p4_tav_flirt_m_y_", 1, 10);
        private static readonly string[] TavFlirtMO = Range("p4_tav_flirt_m_o_", 1, 5);
        private static readonly string[] MaidFY = Range("p4_maid_f_y_", 1, 20);
        private static readonly string[] MaidFO = Range("p4_maid_f_o_", 1, 20);
        private static readonly string[] MaidFlirtFY = Range("p4_maid_flirt_f_y_", 1, 10);
        private static readonly string[] MaidFlirtFO = Range("p4_maid_flirt_f_o_", 1, 5);

        // P5: Lord's hall nobles (gender + age)
        private static readonly string[] HallMY = Range("p5_hall_nob_m_y_", 1, 20);
        private static readonly string[] HallMO = Range("p5_hall_nob_m_o_", 1, 15);
        private static readonly string[] HallFY = Range("p5_hall_nob_f_y_", 1, 20);
        private static readonly string[] HallFO = Range("p5_hall_nob_f_o_", 1, 15);

        // P6: Prison break
        private static readonly string[] JailGuard = Range("p6_jail_grd_m_", 1, 25);
        private static readonly string[] JailAlert = Range("p6_jail_alt_m_", 1, 20);
        private static readonly string[] JailLord = Range("p6_jail_lrd_m_", 1, 15);

        // P7: Town stealth
        private static readonly string[] SneakSusp = Range("p7_snk_sus_m_", 1, 35);
        private static readonly string[] SneakAlert = Range("p7_snk_alt_m_", 1, 25);

        // P8: Tournament / Arena
        private static readonly string[] ArenaFighter = Grid("p8_trn_fgt_m_", 1, 2, 1, 10).Concat(Grid("p8_trn_fgt_m_", 3, 3, 1, 5)).ToArray();
        private static readonly string[] ArenaCrowdMY = Grid("p8_trn_crd_m_y_", 1, 1, 1, 10);
        private static readonly string[] ArenaCrowdMO = Grid("p8_trn_crd_m_o_", 1, 1, 1, 10);
        private static readonly string[] ArenaCrowdFY = Grid("p8_trn_crd_f_y_", 1, 1, 1, 10);
        private static readonly string[] ArenaCrowdFO = Grid("p8_trn_crd_f_o_", 1, 1, 1, 5);

        // P9: Hideout
        private static readonly string[] HideoutIdle = Grid("p9_hdo_grd_", 1, 3, 1, 10);
        private static readonly string[] HideoutAmbush = Grid("p9_hdo_amb_", 1, 2, 1, 10);

        // P10: Alley / Gangsters
        private static readonly string[] Gangsters = Grid("p10_ally_", 1, 4, 1, 10);

        // P11: Besieged / wartime civilians
        private static readonly string[] SiegeCivMY = Grid("p11_sgcv_m_y_", 1, 1, 1, 10);
        private static readonly string[] SiegeCivMO = Grid("p11_sgcv_m_o_", 1, 1, 1, 10);
        private static readonly string[] SiegeCivFY = Grid("p11_sgcv_f_y_", 1, 1, 1, 10);
        private static readonly string[] SiegeCivFO = Grid("p11_sgcv_f_o_", 1, 1, 1, 10);

        // P12: Night patrol
        private static readonly string[] NightPatrol = Grid("p12_ntpt_", 1, 4, 1, 10);

        // P13: Royal / Great Noble nearby
        private static readonly string[] RoyalMY = Grid("p13_royl_m_y_", 1, 1, 1, 8);
        private static readonly string[] RoyalMO = Grid("p13_royl_m_o_", 1, 1, 1, 7);
        private static readonly string[] RoyalFY = Grid("p13_royl_f_y_", 1, 1, 1, 8);
        private static readonly string[] RoyalFO = Grid("p13_royl_f_o_", 1, 1, 1, 7);

        // P14: Market hawkers
        private static readonly string[] MarketMY = Grid("p14_mkt_m_y_", 1, 1, 1, 10);
        private static readonly string[] MarketMO = Grid("p14_mkt_m_o_", 1, 1, 1, 10);
        private static readonly string[] MarketFY = Grid("p14_mkt_f_y_", 1, 1, 1, 10);
        private static readonly string[] MarketFO = Grid("p14_mkt_f_o_", 1, 1, 1, 10);

        // P15: Faction/culture-specific peaceful chatter (never mixed across realms!)
        private static readonly string[] FactionYorkM = Grid("p15_york_m_", 1, 2, 1, 10);
        private static readonly string[] FactionYorkF = Grid("p15_york_f_", 1, 2, 1, 10);
        private static readonly string[] FactionLancM = Grid("p15_lanc_m_", 1, 2, 1, 10);
        private static readonly string[] FactionLancF = Grid("p15_lanc_f_", 1, 2, 1, 10);
        private static readonly string[] FactionScotM = Grid("p15_scot_m_", 1, 2, 1, 10);
        private static readonly string[] FactionScotF = Grid("p15_scot_f_", 1, 1, 1, 10).Concat(Grid("p15_scot_f_", 2, 2, 1, 5)).ToArray();
        private static readonly string[] FactionIslesM = Grid("p15_isles_m_", 1, 1, 1, 10).Concat(Grid("p15_isles_m_", 2, 2, 1, 5)).ToArray();
        private static readonly string[] FactionIslesF = Grid("p15_isles_f_", 1, 1, 1, 10);
        private static readonly string[] FactionWelshM = Grid("p15_welsh_m_", 1, 1, 1, 10);
        private static readonly string[] FactionWelshF = Grid("p15_welsh_f_", 1, 1, 1, 10);

        // P16: Gate guards & peaceful prison guards
        private static readonly string[] GateGuards = Grid("p16_gate_", 1, 3, 1, 10).Concat(Grid("p16_gate_", 4, 4, 1, 5)).ToArray();
        private static readonly string[] PrisonGuards = Grid("p16_pris_", 1, 2, 1, 10).Concat(Grid("p16_pris_", 3, 3, 1, 5)).ToArray();

        // P17: Dock / waterfront
        private static readonly string[] DockMY = Grid("p17_dock_m_y_", 1, 1, 1, 10);
        private static readonly string[] DockMO = Grid("p17_dock_m_o_", 1, 1, 1, 10).Concat(Grid("p17_dock_m_o_", 2, 2, 1, 5)).ToArray();
        private static readonly string[] DockFY = Grid("p17_dock_f_y_", 1, 1, 1, 10);
        private static readonly string[] DockFO = Grid("p17_dock_f_o_", 1, 1, 1, 10).Concat(Grid("p17_dock_f_o_", 2, 2, 1, 5)).ToArray();

        // P18: Prisoners (commoners + nobles)
        private static readonly string[] PrisComM = Grid("p18_pris_com_m_", 1, 1, 1, 10).Concat(Grid("p18_pris_com_m_", 2, 2, 1, 5)).ToArray();
        private static readonly string[] PrisComF = Grid("p18_pris_com_f_", 1, 1, 1, 10);
        private static readonly string[] PrisNobM = Grid("p18_pris_nob_m_", 1, 1, 1, 10);
        private static readonly string[] PrisNobF = Grid("p18_pris_nob_f_", 1, 1, 1, 10);

        // P19: Notables (shopkeepers, village headmen, preachers)
        private static readonly string[] ShopM = Grid("p19_ntb_shop_m_", 1, 1, 1, 10).Concat(Grid("p19_ntb_shop_m_", 2, 2, 1, 5)).ToArray();
        private static readonly string[] ShopF = Grid("p19_ntb_shop_f_", 1, 1, 1, 10);
        private static readonly string[] HeadM = Grid("p19_ntb_head_m_", 1, 1, 1, 10);
        private static readonly string[] HeadF = Grid("p19_ntb_head_f_", 1, 1, 1, 10);
        private static readonly string[] PreacherM = Grid("p19_ntb_prch_m_", 1, 1, 1, 10).Concat(Grid("p19_ntb_prch_m_", 2, 2, 1, 5)).ToArray();

        private static readonly Dictionary<string, int> SoundCache = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly object CacheLock = new object();

        private readonly Random _rng = new Random();
        private readonly Dictionary<int, float> _lastSpoken = new Dictionary<int, float>(128);
        private readonly Dictionary<string, int> _lastPick = new Dictionary<string, int>(StringComparer.Ordinal);
        private sealed class ScheduledLookClear
        {
            public float ClearTime;
            public Agent Agent;
        }

        private readonly List<ScheduledLine> _scheduled = new List<ScheduledLine>(8);
        private readonly List<ScheduledLookClear> _lookClears = new List<ScheduledLookClear>(16);
        private readonly List<Vec3> _gatePositions = new List<Vec3>(4);
        private readonly List<Vec3> _dockPositions = new List<Vec3>(4);
        private bool _landmarksScanned;
        private bool _entryLogged;
        private int _playLogs;
        private float _nextChatterTime = 3.0f;
        private float _lastPlayerAmbientShoutTime = -10f;

        public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                if (Mission == null || Mission.Mode == MissionMode.Conversation)
                    return;

                float now = Mission.CurrentTime;
                MovingVoiceTracker.Tick(Mission);
                ProcessScheduled(now);

                if (!IsSupportedScene(out bool isStealth, out bool isHideout, out bool isArena, out bool isPrison))
                    return;

                if (!_landmarksScanned)
                {
                    _landmarksScanned = true;
                    SafeScanTownLandmarks();
                }

                if (!_entryLogged)
                {
                    _entryLogged = true;
                    string loc = CampaignMission.Current?.Location?.StringId ?? "";
                    int enemyCount = Mission.PlayerEnemyTeam?.ActiveAgents?.Count ?? 0;
                    HeroVoicePlayer.Log($"PeacefulChatter active: scene={Mission.SceneName} loc={loc} mode={Mission.Mode} settlement={Settlement.CurrentSettlement?.StringId} agents={Mission.Agents?.Count ?? 0} enemies={enemyCount}");
                }

                if (!BattlefieldVoicesSettings.AmbientEnabled)
                    return;

                string locId = CampaignMission.Current?.Location?.StringId ?? string.Empty;
                string sceneName = Mission.SceneName ?? string.Empty;
                bool isTavern = string.Equals(locId, "tavern", StringComparison.OrdinalIgnoreCase)
                    || sceneName.IndexOf("tavern", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isHall = string.Equals(locId, "lordshall", StringComparison.OrdinalIgnoreCase)
                    || sceneName.IndexOf("hall", StringComparison.OrdinalIgnoreCase) >= 0
                    || sceneName.IndexOf("keep", StringComparison.OrdinalIgnoreCase) >= 0;

                // 'V' key (short tap = smart random, hold >= 0.22s = radial wheel) is now owned by VoiceWheelMissionView.

                if (now < _nextChatterTime)
                    return;
                float density = GetScenarioDensity(isStealth, isHideout, isArena, isPrison, isTavern, isHall);
                if (density <= 0.001f)
                {
                    _nextChatterTime = now + 3.0f;
                    return;
                }

                float baseGap = isArena ? 4.5f : (isStealth ? 7.0f : 6.5f);
                float jitter = isArena ? 3.5f : 5.0f;
                float scaledGap = Math.Max(0.9f, (baseGap + (float)(_rng.NextDouble() * jitter)) / Math.Max(0.25f, density));
                _nextChatterTime = now + scaledGap;

                // Calm default: 1 speaker at 100% density; scales up cleanly if the user raises the MCM slider!
                bool isOpenScene = !isTavern && !isHall && !isPrison && !isStealth && !isHideout;
                int waveCount = 1;
                if (isOpenScene && density >= 1.8f)
                    waveCount = Math.Max(1, Math.Min(5, (int)Math.Floor(density * 0.75)));
                else if ((isTavern || isHall) && density >= 2.2f)
                    waveCount = Math.Max(1, Math.Min(3, (int)Math.Floor(density * 0.6)));

                // Don't start random single chatter or a second group conv while a group conversation still has queued turns!
                if (_scheduled.Count > 0)
                {
                    _nextChatterTime = now + 1.5f;
                    return;
                }

                TryPlayAmbientWave(now, isStealth, isHideout, isArena, isPrison, isTavern, isHall, waveCount);
            }
            catch (Exception ex)
            {
                if (_playLogs++ < 5)
                    HeroVoicePlayer.Log("PeacefulChatter tick error: " + ex.Message);
            }
        }

        public override void OnRemoveBehavior()
        {
            _lastSpoken.Clear();
            _scheduled.Clear();
            for (int i = 0; i < _lookClears.Count; i++)
            {
                try
                {
                    if (_lookClears[i].Agent != null && _lookClears[i].Agent.IsActive())
                        _lookClears[i].Agent.SetLookAgent(null);
                }
                catch { }
            }
            _lookClears.Clear();
            _gatePositions.Clear();
            _dockPositions.Clear();
            _landmarksScanned = false;
            base.OnRemoveBehavior();
        }

        private bool IsSupportedScene(out bool isStealth, out bool isHideout, out bool isArena, out bool isPrison)
        {
            isStealth = false;
            isHideout = false;
            isArena = false;
            isPrison = false;
            if (Mission == null)
                return false;

            string scene = Mission.SceneName ?? string.Empty;
            string locId = CampaignMission.Current?.Location?.StringId ?? string.Empty;
            isArena = string.Equals(locId, "arena", StringComparison.OrdinalIgnoreCase)
                || scene.IndexOf("arena", StringComparison.OrdinalIgnoreCase) >= 0
                || scene.IndexOf("tournament", StringComparison.OrdinalIgnoreCase) >= 0;
            isPrison = string.Equals(locId, "prison", StringComparison.OrdinalIgnoreCase)
                || scene.IndexOf("dungeon", StringComparison.OrdinalIgnoreCase) >= 0
                || scene.IndexOf("prison", StringComparison.OrdinalIgnoreCase) >= 0;
            isHideout = scene.IndexOf("hideout", StringComparison.OrdinalIgnoreCase) >= 0;
            isStealth = Mission.Mode == MissionMode.Stealth;

            // Regular field/siege battles are handled by BattlefieldVoicesBehavior, not here.
            // Note: Bannerlord sometimes allocates an EMPTY PlayerEnemyTeam even in peaceful scenes
            // (such as lordshall / town_keep), so only block when there are actual active enemy agents!
            if (!isArena && !isPrison && !isHideout && !isStealth)
            {
                var mode = Mission.Mode;
                if (mode == MissionMode.Battle || mode == MissionMode.Deployment || mode == MissionMode.Duel)
                    return false;
                if (Mission.PlayerEnemyTeam != null && Mission.PlayerEnemyTeam.ActiveAgents != null
                    && Mission.PlayerEnemyTeam.ActiveAgents.Count > 0)
                    return false;
                if (Settlement.CurrentSettlement == null)
                    return false;
            }
            return true;
        }

        private void SafeScanTownLandmarks()
        {
            if (Mission?.Scene == null)
                return;
            var settlement = Settlement.CurrentSettlement;
            if (settlement == null || settlement.IsVillage)
                return;
            string locId = CampaignMission.Current?.Location?.StringId ?? string.Empty;
            if (!string.Equals(locId, "center", StringComparison.OrdinalIgnoreCase))
                return;

            string[] gateTags = { "sp_guard_gate", "gate", "outer_gate", "portcullis" };
            for (int t = 0; t < gateTags.Length && _gatePositions.Count < 6; t++)
            {
                try
                {
                    foreach (var we in Mission.Scene.FindWeakEntitiesWithTag(gateTags[t]))
                    {
                        if (we.IsValid && _gatePositions.Count < 6)
                            _gatePositions.Add(we.GlobalPosition);
                    }
                }
                catch { }
            }

            string[] dockTags = { "dock", "pier", "harbor", "ship" };
            for (int t = 0; t < dockTags.Length && _dockPositions.Count < 6; t++)
            {
                try
                {
                    foreach (var we in Mission.Scene.FindWeakEntitiesWithTag(dockTags[t]))
                    {
                        if (we.IsValid && _dockPositions.Count < 6)
                            _dockPositions.Add(we.GlobalPosition);
                    }
                }
                catch { }
            }
        }

        private bool IsNearAny(Vec3 pos, List<Vec3> list, float radius)
        {
            float rSq = radius * radius;
            for (int i = 0; i < list.Count; i++)
            {
                if (pos.DistanceSquared(list[i]) <= rSq)
                    return true;
            }
            return false;
        }

        private bool IsNightTime()
        {
            try
            {
                if (Mission?.Scene == null) return false;
                float tod = Mission.Scene.TimeOfDay;
                return tod < 5.5f || tod > 20.0f;
            }
            catch
            {
                return false;
            }
        }

        private bool IsNearRoyaltyOrGreatNoble(Agent speaker)
        {
            try
            {
                const float rSq = 14.0f * 14.0f;
                Vec3 pos = speaker.Position;
                var agents = Mission.Agents;
                for (int i = 0; i < agents.Count; i++)
                {
                    Agent a = agents[i];
                    if (a == null || !a.IsActive() || a == speaker) continue;
                    if (!(a.Character is CharacterObject co) || co.HeroObject == null) continue;
                    var h = co.HeroObject;
                    if (h.Clan != null && ((h.Clan.Kingdom != null && h.Clan.Kingdom.Leader == h) || h.Clan.Tier >= 5))
                    {
                        if (a.Position.DistanceSquared(pos) <= rSq)
                            return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        private float GetScenarioDensity(bool isStealth, bool isHideout, bool isArena, bool isPrison, bool isTavern, bool isHall)
        {
            if (isStealth || isHideout) return BattlefieldVoicesSettings.StealthDensityScale;
            if (isPrison) return BattlefieldVoicesSettings.PrisonDensityScale;
            if (isArena) return BattlefieldVoicesSettings.ArenaDensityScale;
            if (isTavern) return BattlefieldVoicesSettings.TavernDensityScale;
            if (isHall) return BattlefieldVoicesSettings.HallDensityScale;
            if (Settlement.CurrentSettlement != null && Settlement.CurrentSettlement.IsVillage)
                return BattlefieldVoicesSettings.VillageDensityScale;
            return BattlefieldVoicesSettings.TownDensityScale;
        }

        private bool TryStartGroupConversation(float now, bool isTavern, bool isHall, bool isPrison, List<Agent> candidates)
        {
            var settlement = Settlement.CurrentSettlement;
            bool isVillage = settlement != null && settlement.IsVillage;
            string facId = settlement?.MapFaction?.StringId ?? string.Empty;
            string culId = settlement?.Culture?.StringId ?? string.Empty;
            bool isYork = string.Equals(facId, "vlandia", StringComparison.OrdinalIgnoreCase);
            bool isLanc = string.Equals(facId, "sturgia", StringComparison.OrdinalIgnoreCase);
            bool isScot = string.Equals(facId, "khuzait", StringComparison.OrdinalIgnoreCase)
                || string.Equals(culId, "khuzait", StringComparison.OrdinalIgnoreCase);

            // Shuffle a quick sample of Wave T & T2 groups matching the current scene
            var all = AmbientConversations.All;
            var matchedGroups = new List<ConvGroup>(64);
            for (int i = 0; i < all.Length; i++)
            {
                var g = all[i];
                if (isPrison)
                {
                    if (g.Batch == "batchT10") matchedGroups.Add(g);
                }
                else if (isTavern)
                {
                    if (g.Batch == "batchT4" || g.Batch == "batchT7") matchedGroups.Add(g);
                }
                else if (isHall)
                {
                    if (g.Batch == "batchT5" || g.Batch == "batchT11") matchedGroups.Add(g);
                }
                else if (isVillage)
                {
                    if (g.Batch == "batchT2") matchedGroups.Add(g);
                }
                else
                {
                    if (g.Batch == "batchT1" || g.Batch == "batchT3" || g.Batch == "batchT8" || g.Batch == "batchT9" || g.Batch == "batchT12")
                        matchedGroups.Add(g);
                    else if (g.Batch == "batchT6")
                    {
                        if (g.Id.StartsWith("t6_yk", StringComparison.Ordinal) && isYork) matchedGroups.Add(g);
                        else if (g.Id.StartsWith("t6_ln", StringComparison.Ordinal) && isLanc) matchedGroups.Add(g);
                        else if (g.Id.StartsWith("t6_sc", StringComparison.Ordinal) && isScot) matchedGroups.Add(g);
                    }
                }
            }

            if (matchedGroups.Count == 0)
                return false;

            // Try up to 16 candidate clusters to find an exact gender/age/role match within 4.5m
            const float clusterDistSq = 4.5f * 4.5f;
            int tries = Math.Min(16, matchedGroups.Count);
            for (int attempt = 0; attempt < tries; attempt++)
            {
                ConvGroup g = matchedGroups[_rng.Next(matchedGroups.Count)];
                if (g.Roles == null || g.Roles.Count < 2 || g.Roles.Count > candidates.Count)
                    continue;

                // Pick anchor near any candidate
                Agent anchor = candidates[_rng.Next(candidates.Count)];
                var local = new List<Agent>(8);
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].Position.DistanceSquared(anchor.Position) <= clusterDistSq)
                        local.Add(candidates[i]);
                }
                if (local.Count < g.Roles.Count)
                    continue;

                var assigned = new Dictionary<string, Agent>(StringComparer.Ordinal);
                var used = new HashSet<int>();
                bool allOk = true;
                foreach (var kv in g.Roles)
                {
                    Agent found = null;
                    for (int i = 0; i < local.Count; i++)
                    {
                        Agent a = local[i];
                        if (used.Contains(a.Index)) continue;
                        if (MatchesRoleSpec(a, kv.Value))
                        {
                            found = a;
                            break;
                        }
                    }
                    if (found == null)
                    {
                        allOk = false;
                        break;
                    }
                    assigned[kv.Key] = found;
                    used.Add(found.Index);
                }

                if (!allOk)
                    continue;

                // Only gently turn stationary NPCs to face each other, and always release the gaze
                // once the conversation finishes so walking NPCs never twist backward staring!
                float totalDur = 0f;
                for (int ti = 0; ti < g.Turns.Length; ti++)
                    totalDur += Math.Max(0.9f, g.Turns[ti].Duration) + 0.5f;

                var list = new List<Agent>(assigned.Values);
                for (int i = 0; i < list.Count; i++)
                {
                    Agent a = list[i];
                    _lastSpoken[a.Index] = now + 10.0f;
                    bool isStationary = a.Velocity.LengthSquared < 0.08f;
                    if (isStationary)
                    {
                        Agent target = list[(i + 1) % list.Count];
                        try
                        {
                            a.SetLookAgent(target);
                            _lookClears.Add(new ScheduledLookClear { ClearTime = now + totalDur + 0.5f, Agent = a });
                        }
                        catch { }
                    }
                }

                // Schedule exact back-and-forth turn-by-turn timing using each clip's measured duration!
                float tCursor = now;
                for (int ti = 0; ti < g.Turns.Length; ti++)
                {
                    ConvTurn turn = g.Turns[ti];
                    Agent sp = null;
                    if (!assigned.TryGetValue(turn.Slot, out sp))
                        sp = list[ti % list.Count];

                    if (ti == 0)
                        EmitLine(sp, turn.ClipId, now);
                    else
                        _scheduled.Add(new ScheduledLine { FireTime = tCursor, Clip = turn.ClipId, Speaker = sp });

                    tCursor += Math.Max(0.9f, turn.Duration) + 0.35f + (float)(_rng.NextDouble() * 0.25);
                }

                if (_playLogs < 25)
                    HeroVoicePlayer.Log($"Started group conv: {g.Id} ({g.Turns.Length} turns, {list.Count} speakers)");
                return true;
            }
            return false;
        }

        private static bool MatchesRoleSpec(Agent a, string spec)
        {
            if (a == null || string.IsNullOrEmpty(spec))
                return false;
            string s = spec.ToLowerInvariant();
            bool needFemale = s.Contains("_f_");
            bool needMale = s.Contains("_m_");
            if (needFemale && !a.IsFemale) return false;
            if (needMale && a.IsFemale) return false;

            if (s.EndsWith("_y") && a.Age >= 35f) return false;
            if (s.EndsWith("_o") && a.Age < 35f) return false;

            var co = a.Character as CharacterObject;
            var occ = co != null ? co.Occupation : Occupation.NotAssigned;
            string name = a.Name ?? string.Empty;
            bool isGuard = occ == Occupation.Guard || occ == Occupation.Soldier
                || name.StartsWith("Captain ", StringComparison.OrdinalIgnoreCase);

            if (s.StartsWith("grd") || s.StartsWith("gate") || s.StartsWith("pris"))
                return isGuard;
            if (s.StartsWith("maid"))
                return a.IsFemale;
            if (s.StartsWith("tav"))
                return !a.IsFemale;
            if (s.StartsWith("civ") || s.StartsWith("shop") || s.StartsWith("vill") || s.StartsWith("head"))
                return !isGuard;
            return true;
        }

        private void TryPlayAmbientWave(float now, bool isStealth, bool isHideout, bool isArena, bool isPrison, bool isTavern, bool isHall, int waveCount)
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive() || Mission?.Agents == null)
                return;

            // Open sparse villages: let villagers speak from much farther away across fields (75m+)
            // Dense towns: keep compact default (32m) unless raised in MCM
            bool isVillageScene = Settlement.CurrentSettlement != null && Settlement.CurrentSettlement.IsVillage;
            float maxRad = isVillageScene
                ? Math.Max(75.0f, BattlefieldVoicesSettings.AmbientRadiusMeters)
                : Math.Max(10.0f, BattlefieldVoicesSettings.AmbientRadiusMeters);
            if (isTavern || isHall || isPrison)
                maxRad = Math.Min(maxRad, 35.0f);
            float radiusSq = maxRad * maxRad;
            Vec3 mainPos = main.Position;
            var candidates = new List<Agent>(48);

            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent)
                    continue;
                if (a.Character == null || a.Age < 16f)
                    continue;
                if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                    continue;
                if (a.Position.DistanceSquared(mainPos) > radiusSq)
                    continue;
                if (_lastSpoken.TryGetValue(a.Index, out float last) && now - last < (isArena ? 14.0f : 18.0f))
                    continue;
                candidates.Add(a);
            }

            if (candidates.Count == 0)
                return;

            // Prioritize real 2-4 person group conversations (Wave T & T2) when nearby NPCs match!
            if (!isStealth && !isHideout && !isArena && candidates.Count >= 2 && _rng.NextDouble() < 0.70)
            {
                if (TryStartGroupConversation(now, isTavern, isHall, isPrison, candidates))
                    return;
            }

            int take = Math.Min(waveCount, candidates.Count);
            for (int k = 0; k < take; k++)
            {
                int idx = _rng.Next(candidates.Count);
                Agent speaker = candidates[idx];
                candidates.RemoveAt(idx);

                string clip = PickClip(speaker, isStealth, isHideout, isArena, isPrison, isTavern, isHall, out bool isFlirtFromMale);
                if (string.IsNullOrEmpty(clip))
                    continue;

                float stagger = k == 0 ? 0f : (0.18f * k + (float)(_rng.NextDouble() * 0.45));
                if (stagger <= 0.01f)
                    EmitLine(speaker, clip, now);
                else
                {
                    _lastSpoken[speaker.Index] = now;
                    _scheduled.Add(new ScheduledLine { FireTime = now + stagger, Clip = clip, Speaker = speaker });
                }

                // Tavern flirt pairing: find a nearby tavern maid to respond 1.8-2.6s later!
                if (isTavern && isFlirtFromMale)
                {
                    Agent maid = FindNearbyTavernMaid(speaker, 10.0f);
                    if (maid != null)
                    {
                        bool young = maid.Age < 35f;
                        string reply = young ? Pick(MaidFlirtFY, "p4_mf_y") : Pick(MaidFlirtFO, "p4_mf_o");
                        if (!string.IsNullOrEmpty(reply))
                        {
                            _scheduled.Add(new ScheduledLine
                            {
                                FireTime = now + stagger + 1.8f + (float)(_rng.NextDouble() * 0.8),
                                Clip = reply,
                                Speaker = maid
                            });
                        }
                    }
                }
            }
        }

        private string PickClip(
            Agent speaker,
            bool isStealth,
            bool isHideout,
            bool isArena,
            bool isPrison,
            bool isTavern,
            bool isHall,
            out bool isFlirtFromMale)
        {
            isFlirtFromMale = false;
            bool f = speaker.IsFemale;
            bool y = speaker.Age < 35f;
            var co = speaker.Character as CharacterObject;
            var hero = co?.HeroObject;
            var occ = co != null ? co.Occupation : Occupation.NotAssigned;
            bool inCombat = Mission.PlayerEnemyTeam != null || Mission.Mode == MissionMode.Battle;

            // 1. Hideout
            if (isHideout)
                return f ? null : (inCombat ? Pick(HideoutAmbush, "p9_amb") : Pick(HideoutIdle, "p9_idl"));

            // 2. Town stealth
            if (isStealth)
                return f ? null : (inCombat ? Pick(SneakAlert, "p7_alt") : Pick(SneakSusp, "p7_sus"));

            // 3. Prison / dungeon
            if (isPrison)
            {
                if (hero != null && hero.IsLord)
                    return inCombat && !f ? Pick(JailLord, "p6_lrd") : (f ? Pick(PrisNobF, "p18_nf") : Pick(PrisNobM, "p18_nm"));
                if (occ == Occupation.PrisonGuard || occ == Occupation.Guard || occ == Occupation.Soldier)
                {
                    if (f) return null;
                    if (inCombat) return _rng.NextDouble() < 0.45 ? Pick(JailAlert, "p6_alt") : Pick(JailGuard, "p6_grd");
                    return Pick(PrisonGuards, "p16_pris");
                }
                return f ? Pick(PrisComF, "p18_cf") : Pick(PrisComM, "p18_cm");
            }

            // 4. Arena / tournament
            if (isArena)
            {
                if (speaker.Team != null && speaker.Team.Side != BattleSideEnum.None && !f)
                    return Pick(ArenaFighter, "p8_fgt");
                return f ? (y ? Pick(ArenaCrowdFY, "p8_cfy") : Pick(ArenaCrowdFO, "p8_cfo"))
                         : (y ? Pick(ArenaCrowdMY, "p8_cmy") : Pick(ArenaCrowdMO, "p8_cmo"));
            }

            // 5. Tavern (men + Tavern Maids + flirting!)
            if (isTavern)
            {
                if (f)
                {
                    if (_rng.NextDouble() < 0.25)
                        return y ? Pick(MaidFlirtFY, "p4_mf_y") : Pick(MaidFlirtFO, "p4_mf_o");
                    return y ? Pick(MaidFY, "p4_my") : Pick(MaidFO, "p4_mo");
                }
                if (_rng.NextDouble() < 0.22)
                {
                    isFlirtFromMale = true;
                    return y ? Pick(TavFlirtMY, "p4_tf_y") : Pick(TavFlirtMO, "p4_tf_o");
                }
                return y ? Pick(TavMY, "p4_ty") : Pick(TavMO, "p4_to");
            }

            // 6. Lord's hall
            if (isHall)
            {
                if (occ == Occupation.Guard || occ == Occupation.Soldier)
                    return f ? null : (IsNightTime() ? Pick(NightPatrol, "p12_ngt") : Pick(Guards, "p2_grd"));
                if (_rng.NextDouble() < 0.30)
                {
                    string fc = TryPickFactionPeaceClip(f);
                    if (fc != null) return fc;
                }
                return f ? (y ? Pick(HallFY, "p5_fy") : Pick(HallFO, "p5_fo"))
                         : (y ? Pick(HallMY, "p5_my") : Pick(HallMO, "p5_mo"));
            }

            // 7. Town / Village center
            if (IsNearRoyaltyOrGreatNoble(speaker) && _rng.NextDouble() < 0.45)
                return f ? (y ? Pick(RoyalFY, "p13_fy") : Pick(RoyalFO, "p13_fo"))
                         : (y ? Pick(RoyalMY, "p13_my") : Pick(RoyalMO, "p13_mo"));

            string spName = speaker.Name ?? string.Empty;
            bool looksLikeSoldier = occ == Occupation.Guard || occ == Occupation.Soldier
                || spName.StartsWith("Captain ", StringComparison.OrdinalIgnoreCase);

            if (looksLikeSoldier)
            {
                if (f) return null;
                if (IsNightTime()) return Pick(NightPatrol, "p12_ngt");
                if (IsNearAny(speaker.Position, _gatePositions, 12.0f)) return Pick(GateGuards, "p16_gate");
                return Pick(Guards, "p2_grd");
            }

            if (occ == Occupation.Gangster || (hero != null && hero.IsGangLeader))
                return f ? null : Pick(Gangsters, "p10_aly");

            if (hero != null && hero.IsPreacher && !f)
                return Pick(PreacherM, "p19_prc");

            if (hero != null && (hero.IsHeadman || hero.IsRuralNotable))
                return f ? Pick(HeadF, "p19_hf") : Pick(HeadM, "p19_hm");

            if (hero != null && (hero.IsMerchant || hero.IsArtisan) || occ == Occupation.ShopWorker || occ == Occupation.Blacksmith)
                return f ? Pick(ShopF, "p19_sf") : Pick(ShopM, "p19_sm");

            // Faction/culture-locked political flavor (strictly matches settlement owner/culture)
            if (_rng.NextDouble() < 0.22)
            {
                string fc = TryPickFactionPeaceClip(f);
                if (fc != null) return fc;
            }

            // Dock / waterfront (best-effort)
            if (_dockPositions.Count > 0 && IsNearAny(speaker.Position, _dockPositions, 18.0f))
                return f ? (y ? Pick(DockFY, "p17_fy") : Pick(DockFO, "p17_fo"))
                         : (y ? Pick(DockMY, "p17_my") : Pick(DockMO, "p17_mo"));

            var settlement = Settlement.CurrentSettlement;
            if (settlement != null && settlement.IsUnderSiege)
                return f ? (y ? Pick(SiegeCivFY, "p11_fy") : Pick(SiegeCivFO, "p11_fo"))
                         : (y ? Pick(SiegeCivMY, "p11_my") : Pick(SiegeCivMO, "p11_mo"));

            if (settlement != null && settlement.IsVillage)
                return f ? (y ? Pick(VillFY, "p3_fy") : Pick(VillFO, "p3_fo"))
                         : (y ? Pick(VillMY, "p3_my") : Pick(VillMO, "p3_mo"));

            if (_rng.NextDouble() < 0.25)
                return f ? (y ? Pick(MarketFY, "p14_fy") : Pick(MarketFO, "p14_fo"))
                         : (y ? Pick(MarketMY, "p14_my") : Pick(MarketMO, "p14_mo"));

            return f ? (y ? Pick(TownFY, "p1_fy") : Pick(TownFO, "p1_fo"))
                     : (y ? Pick(TownMY, "p1_my") : Pick(TownMO, "p1_mo"));
        }

        private string TryPickFactionPeaceClip(bool isFemale)
        {
            var s = Settlement.CurrentSettlement;
            if (s == null) return null;
            string facId = s.MapFaction?.StringId ?? string.Empty;
            string culId = s.Culture?.StringId ?? string.Empty;

            if (string.Equals(facId, "vlandia", StringComparison.OrdinalIgnoreCase))
                return isFemale ? Pick(FactionYorkF, "p15_ykf") : Pick(FactionYorkM, "p15_ykm");
            if (string.Equals(facId, "sturgia", StringComparison.OrdinalIgnoreCase))
                return isFemale ? Pick(FactionLancF, "p15_lnf") : Pick(FactionLancM, "p15_lnm");
            if (string.Equals(facId, "khuzait", StringComparison.OrdinalIgnoreCase)
                || string.Equals(culId, "khuzait", StringComparison.OrdinalIgnoreCase))
                return isFemale ? Pick(FactionScotF, "p15_scf") : Pick(FactionScotM, "p15_scm");
            if (string.Equals(facId, "battania", StringComparison.OrdinalIgnoreCase)
                || string.Equals(culId, "battania", StringComparison.OrdinalIgnoreCase))
                return isFemale ? Pick(FactionIslesF, "p15_isf") : Pick(FactionIslesM, "p15_ism");
            if (culId.IndexOf("welsh", StringComparison.OrdinalIgnoreCase) >= 0)
                return isFemale ? Pick(FactionWelshF, "p15_wlf") : Pick(FactionWelshM, "p15_wlm");
            return null;
        }

        private Agent FindNearbyTavernMaid(Agent origin, float maxDist)
        {
            float maxDistSq = maxDist * maxDist;
            Vec3 pos = origin.Position;
            Agent best = null;
            float bestDistSq = maxDistSq;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || a == origin || !a.IsActive() || !a.IsHuman || !a.IsFemale || a.Age < 16f)
                    continue;
                if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                    continue;
                float dSq = a.Position.DistanceSquared(pos);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = a;
                }
            }
            return best;
        }

        private void ProcessScheduled(float now)
        {
            for (int i = _scheduled.Count - 1; i >= 0; i--)
            {
                ScheduledLine s = _scheduled[i];
                if (now >= s.FireTime)
                {
                    _scheduled.RemoveAt(i);
                    if (s.Speaker != null && s.Speaker.IsActive())
                        EmitLine(s.Speaker, s.Clip, now);
                }
            }

            for (int i = _lookClears.Count - 1; i >= 0; i--)
            {
                ScheduledLookClear lc = _lookClears[i];
                if (now >= lc.ClearTime || lc.Agent == null || !lc.Agent.IsActive() || lc.Agent.Velocity.LengthSquared >= 0.20f)
                {
                    _lookClears.RemoveAt(i);
                    try
                    {
                        if (lc.Agent != null && lc.Agent.IsActive())
                            lc.Agent.SetLookAgent(null);
                    }
                    catch { }
                }
            }
        }

        internal bool HasFemaleNpcNearby(Agent center, float maxDist)
        {
            return FindNearestFemaleNpc(center, maxDist) != null;
        }

        private Agent FindNearestFemaleNpc(Agent center, float maxDist)
        {
            if (center == null || Mission?.Agents == null)
                return null;
            float bestSq = maxDist * maxDist;
            float bestMaidSq = maxDist * maxDist;
            Agent best = null;
            Agent bestMaid = null;
            Vec3 pos = center.Position;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent || !a.IsFemale || a.Age < 16f)
                    continue;
                if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                    continue;
                float dSq = a.Position.DistanceSquared(pos);
                string n = a.Name ?? string.Empty;
                bool isMaid = n.IndexOf("maid", StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("wench", StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("tavern", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isMaid && dSq < bestMaidSq)
                {
                    bestMaidSq = dSq;
                    bestMaid = a;
                }
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = a;
                }
            }
            return bestMaid ?? best;
        }

        internal void TriggerPlayerAmbientByIntent(string intent)
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive())
                return;
            if (!IsSupportedScene(out bool isStealth, out bool isHideout, out bool isArena, out bool isPrison))
                return;

            string locId = CampaignMission.Current?.Location?.StringId ?? string.Empty;
            string sceneName = Mission.SceneName ?? string.Empty;
            bool isTavern = string.Equals(locId, "tavern", StringComparison.OrdinalIgnoreCase)
                || sceneName.IndexOf("tavern", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isHall = string.Equals(locId, "lordshall", StringComparison.OrdinalIgnoreCase)
                || sceneName.IndexOf("hall", StringComparison.OrdinalIgnoreCase) >= 0
                || sceneName.IndexOf("keep", StringComparison.OrdinalIgnoreCase) >= 0;

            float now = Mission.CurrentTime;
            if (intent == "auto" && now - _lastPlayerAmbientShoutTime < 1.2f)
                return;
            _lastPlayerAmbientShoutTime = now;

            bool f = main.IsFemale;
            bool y = main.Age < 35f;
            string clip = null;
            switch (intent)
            {
                case "flirt":
                    clip = f ? (y ? Pick(MaidFlirtFY, "pl_mf_y") : Pick(MaidFlirtFO, "pl_mf_o"))
                             : (y ? Pick(TavFlirtMY, "pl_tf_y") : Pick(TavFlirtMO, "pl_tf_o"));
                    // Guaranteed tavern maid reply AFTER the player finishes speaking (measured duration + 0.45s beat)!
                    Agent maid = FindNearestFemaleNpc(main, 8.5f);
                    if (maid != null && !f)
                    {
                        string reply = maid.Age < 35f ? Pick(MaidFlirtFY, "rp_mf_y") : Pick(MaidFlirtFO, "rp_mf_o");
                        if (!string.IsNullOrEmpty(reply))
                        {
                            float playerDur = Math.Max(1.0f, VoiceSubtitles.Get(clip).Duration);
                            float replyDelay = playerDur + 0.45f;
                            _scheduled.Add(new ScheduledLine { FireTime = now + replyDelay, Clip = reply, Speaker = maid });
                            try
                            {
                                if (maid.Velocity.LengthSquared < 0.08f)
                                {
                                    maid.SetLookAgent(main);
                                    _lookClears.Add(new ScheduledLookClear { ClearTime = now + replyDelay + 3.5f, Agent = maid });
                                }
                            }
                            catch { }
                        }
                    }
                    break;
                case "drink":
                    clip = isTavern
                        ? (f ? (y ? Pick(MaidFY, "pl_my") : Pick(MaidFO, "pl_mo")) : (y ? Pick(TavMY, "pl_ty") : Pick(TavMO, "pl_to")))
                        : PickClip(main, isStealth, isHideout, isArena, isPrison, isTavern, isHall, out _);
                    // In tavern, a nearby patron/maid naturally responds after you finish your toast!
                    if (isTavern && !string.IsNullOrEmpty(clip))
                    {
                        Agent drinker = FindNearestOtherAdult(main, 8.5f, wantGuard: false);
                        if (drinker != null)
                        {
                            string dReply = drinker.IsFemale
                                ? (drinker.Age < 35f ? Pick(MaidFY, "rp_d_fy") : Pick(MaidFO, "rp_d_fo"))
                                : (drinker.Age < 35f ? Pick(TavMY, "rp_d_my") : Pick(TavMO, "rp_d_mo"));
                            ScheduleReplyAfter(drinker, dReply, clip, now, main);
                        }
                    }
                    break;
                case "rumour":
                    clip = Pick(Range("c5_rum_", 1, 120), "pl_rum");
                    break;
                case "praise":
                    clip = f ? (y ? Pick(RoyalFY, "pl_ryfy") : Pick(RoyalFO, "pl_ryfo"))
                             : (y ? Pick(RoyalMY, "pl_rymy") : Pick(RoyalMO, "pl_rymo"));
                    break;
                case "regional":
                    clip = Pick(Range("c6_reg_", 1, 100), "pl_reg");
                    break;
                case "loyalty":
                    clip = TryPickFactionPeaceClip(f) ?? PickClip(main, isStealth, isHideout, isArena, isPrison, isTavern, isHall, out _);
                    if (!string.IsNullOrEmpty(clip))
                    {
                        Agent guard = FindNearestOtherAdult(main, 10.0f, wantGuard: true);
                        if (guard != null)
                        {
                            string gReply = TryPickFactionPeaceClip(guard.IsFemale) ?? Pick(Guards, "rp_loy_g");
                            ScheduleReplyAfter(guard, gReply, clip, now, main);
                        }
                    }
                    break;
                case "greet":
                default:
                    clip = PickClip(main, isStealth, isHideout, isArena, isPrison, isTavern, isHall, out _);
                    break;
            }

            if (string.IsNullOrEmpty(clip))
                return;
            int soundId = GetSoundId(clip);
            if (soundId < 0)
                return;
            Vec3 pos = main.GetEyeGlobalPosition();
            if (MovingVoiceTracker.PlayAttached(Mission, soundId, main, isPriority: true, isAmbient: true))
            {
                SpeakerLabelTracker.Notify(main, pos, clip, false);
                HeroVoicePlayer.Log($"Play player ambient ({intent}): bv/{clip} (id={soundId}, speaker={main.Name}, age={main.Age:0}, fem={main.IsFemale})");
            }
        }

        private Agent FindNearestOtherAdult(Agent center, float maxDist, bool wantGuard)
        {
            if (center == null || Mission?.Agents == null)
                return null;
            float bestSq = maxDist * maxDist;
            Agent best = null;
            Vec3 pos = center.Position;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent || a.Age < 16f)
                    continue;
                if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                    continue;
                if (wantGuard)
                {
                    var co = a.Character as CharacterObject;
                    var occ = co != null ? co.Occupation : Occupation.NotAssigned;
                    string n = a.Name ?? string.Empty;
                    bool isG = occ == Occupation.Guard || occ == Occupation.Soldier
                        || n.StartsWith("Captain ", StringComparison.OrdinalIgnoreCase);
                    if (!isG) continue;
                }
                float dSq = a.Position.DistanceSquared(pos);
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = a;
                }
            }
            return best;
        }

        private void ScheduleReplyAfter(Agent responder, string replyClip, string playerClip, float now, Agent player)
        {
            if (responder == null || string.IsNullOrEmpty(replyClip))
                return;
            float playerDur = Math.Max(1.0f, VoiceSubtitles.Get(playerClip).Duration);
            float delay = playerDur + 0.45f;
            _scheduled.Add(new ScheduledLine { FireTime = now + delay, Clip = replyClip, Speaker = responder });
            try
            {
                if (responder.Velocity.LengthSquared < 0.08f)
                {
                    responder.SetLookAgent(player);
                    _lookClears.Add(new ScheduledLookClear { ClearTime = now + delay + 3.5f, Agent = responder });
                }
            }
            catch { }
        }

        private void TriggerPlayerAmbientLine(float now, bool isStealth, bool isHideout, bool isArena, bool isPrison, bool isTavern, bool isHall)
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive())
                return;
            _lastPlayerAmbientShoutTime = now;
            string clip = PickClip(main, isStealth, isHideout, isArena, isPrison, isTavern, isHall, out _);
            if (string.IsNullOrEmpty(clip))
                return;
            int soundId = GetSoundId(clip);
            if (soundId < 0)
                return;
            Vec3 pos = main.GetEyeGlobalPosition();
            if (MovingVoiceTracker.PlayAttached(Mission, soundId, main, isPriority: true, isAmbient: true))
            {
                SpeakerLabelTracker.Notify(main, pos, clip, false);
                HeroVoicePlayer.Log($"Play player ambient: bv/{clip} (id={soundId}, speaker={main.Name}, age={main.Age:0}, fem={main.IsFemale})");
            }
        }

        private void EmitLine(Agent speaker, string clip, float now)
        {
            int soundId = GetSoundId(clip);
            if (soundId < 0)
                return;

            _lastSpoken[speaker.Index] = now;
            Vec3 pos = speaker.GetEyeGlobalPosition();
            if (BattlefieldVoicesSettings.NearPriorityRadiusMeters > 0f)
            {
                if (!MovingVoiceTracker.PlayAttached(Mission, soundId, speaker, isPriority: false, isAmbient: true))
                    return;
            }
            SpeakerLabelTracker.Notify(speaker, pos, clip, false);

            if (_playLogs++ < 25)
            {
                HeroVoicePlayer.Log($"Play ambient: bv/{clip} (id={soundId}, speaker={speaker.Name}, age={speaker.Age:0}, fem={speaker.IsFemale})");
            }

            if (BattlefieldVoicesSettings.ConsoleLogsEnabled)
            {
                string spokenText = VoiceSubtitles.Get(clip).Text;
                if (string.IsNullOrEmpty(spokenText))
                    spokenText = clip;
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Ambient] {speaker.Name}: {spokenText}",
                    new Color(0.86f, 0.86f, 0.72f)));
            }
        }

        private string Pick(string[] pool, string key)
        {
            if (pool == null || pool.Length == 0)
                return null;
            if (pool.Length == 1)
                return pool[0];
            int last = _lastPick.TryGetValue(key, out int v) ? v : -1;
            int idx = _rng.Next(pool.Length);
            if (idx == last)
                idx = (idx + 1 + _rng.Next(pool.Length - 1)) % pool.Length;
            _lastPick[key] = idx;
            return pool[idx];
        }

        private static int GetSoundId(string stem)
        {
            lock (CacheLock)
            {
                if (!SoundCache.TryGetValue(stem, out int id))
                {
                    id = SoundEvent.GetEventIdFromString("bv/" + stem);
                    SoundCache[stem] = id;
                }
                return id;
            }
        }
    }
}
