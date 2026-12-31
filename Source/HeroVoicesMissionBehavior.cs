using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    public sealed class HeroVoicesMissionBehavior : MissionBehavior
    {
        private sealed class PendingCall
        {
            public float FireTime;
            public string ClipId;
            public Agent Speaker;
        }

        private static string[] Range(string prefix, int from, int to)
        {
            var arr = new string[to - from + 1];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = $"{prefix}{(from + i):00}";
            return arr;
        }

        private static readonly string[] EllieKeepGreets = AppendRange(new[]
        {
            "ellie_greet_walkup", "ellie_greet_plan",
            "ellie_peace_01", "ellie_peace_02", "ellie_peace_03", "ellie_peace_04", "ellie_peace_05",
            "ellie_peace_06", "ellie_peace_07", "ellie_peace_08", "ellie_peace_09", "ellie_peace_10",
            "ellie_peace_11", "ellie_peace_12", "ellie_peace_13", "ellie_peace_14", "ellie_peace_15"
        }, "b26_el_", 1, 25);

        private static string[] AppendRange(string[] baseArr, string prefix, int from, int to)
        {
            var extra = Range(prefix, from, to);
            var merged = new string[baseArr.Length + extra.Length];
            Array.Copy(baseArr, 0, merged, 0, baseArr.Length);
            Array.Copy(extra, 0, merged, baseArr.Length, extra.Length);
            return merged;
        }
        private static readonly string[] EllieBattleStart = { "ellie_battle_start", "ellie_battle_01", "ellie_battle_10" };
        private static readonly string[] EllieOrders = { "ellie_order_behind", "ellie_order_moving", "ellie_battle_02", "ellie_battle_03" };
        private static readonly string[] EllieKills = { "ellie_kill_got_one", "ellie_kill_between_eyes", "ellie_kill_one_less", "ellie_battle_04", "ellie_battle_05" };
        private static readonly string[] ElliePlayerHurt = { "ellie_warn_okay", "ellie_warn_flank", "ellie_battle_06", "ellie_battle_07", "ellie_battle_09" };
        private static readonly string[] EllieSelfHurt = { "ellie_hurt_scratch", "ellie_battle_08" };
        private static readonly string[] EllieVictory =
        {
            "ellie_post_made_it", "ellie_post_medieval",
            "ellie_vic_01", "ellie_vic_02", "ellie_vic_03", "ellie_vic_04", "ellie_vic_05", "ellie_vic_06"
        };

        private static readonly string[] ElizKeepGreets = AppendRange(new[]
        {
            "eliz_keep_warm", "eliz_keep_counting",
            "eliz_keep_01", "eliz_keep_02", "eliz_keep_03", "eliz_keep_04", "eliz_keep_05", "eliz_keep_06",
            "eliz_keep_07", "eliz_keep_08", "eliz_keep_09", "eliz_keep_10", "eliz_keep_11", "eliz_keep_12"
        }, "b27_ez_", 1, 25);
        private static readonly string[] ElizBattleStart = { "eliz_battle_stay_close", "eliz_battle_01", "eliz_battle_04" };
        private static readonly string[] ElizOrders = { "eliz_order_at_once", "eliz_order_hold_fast", "eliz_battle_white_rose", "eliz_battle_02", "eliz_battle_06" };
        private static readonly string[] ElizPlayerHurt = { "eliz_warn_hurt", "eliz_warn_guard", "eliz_battle_03", "eliz_battle_05" };
        private static readonly string[] ElizVictory = { "eliz_battle_won", "eliz_battle_07", "eliz_battle_08", "eliz_battle_09", "eliz_battle_10" };

        private readonly Random _rng = new Random();
        private readonly List<PendingCall> _pending = new List<PendingCall>(8);
        private readonly List<float> _enemyPanics = new List<float>(16);
        private readonly Dictionary<string, int> _lastPickIndex = new Dictionary<string, int>(StringComparer.Ordinal);

        private static readonly string[] EllieCombatChatter = AppendRange(new[]
        {
            "ellie_battle_01", "ellie_battle_04", "ellie_battle_05", "ellie_battle_06",
            "ellie_battle_07", "ellie_battle_09", "ellie_battle_10",
            "ellie_kill_got_one", "ellie_kill_between_eyes", "ellie_kill_one_less",
            "ellie_warn_okay", "ellie_warn_flank"
        }, "b26_el_", 26, 50);
        private static readonly string[] ElizCombatChatter = AppendRange(new[]
        {
            "eliz_battle_01", "eliz_battle_02", "eliz_battle_03", "eliz_battle_04",
            "eliz_battle_05", "eliz_battle_06", "eliz_battle_white_rose",
            "eliz_battle_stay_close", "eliz_warn_guard"
        }, "b27_ez_", 26, 50);

        private OrderController _subscribedOrderController;
        private float _lastProximityCheck = 0f;
        private float _nextElliePeaceTime = 0f;
        private float _nextElizPeaceTime = 0f;
        private float _nextHeroChatterCheck = 0f;
        private float _lastEllieSpokeTime = -30f;
        private float _lastElizSpokeTime = -30f;
        private float _lastAnyHeroSpokeTime = -30f;
        private bool _greetedEllieInScene = false;
        private bool _greetedElizInScene = false;
        private bool _victoryPlayed = false;
        private bool _diagLogged = false;

        private float _lastElizOrderTime = -20f;
        private float _lastEllieOrderTime = -20f;
        private float _lastEllieKillTime = -20f;
        private float _lastEllieHurtTime = -20f;
        private float _lastElizHurtTime = -20f;
        private float _lastPlayerWarnTime = -30f;

        public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

        private bool IsRealCombatBattle()
        {
            if (Mission == null || Mission.CombatType != Mission.MissionCombatType.Combat)
                return false;
            var mode = Mission.Mode;
            if (mode != MissionMode.Battle && mode != MissionMode.Deployment && mode != MissionMode.Duel)
                return false;
            if (Mission.PlayerEnemyTeam == null)
                return false;
            return true;
        }

        public override void AfterStart()
        {
            base.AfterStart();
            if (!_diagLogged && IsRealCombatBattle())
            {
                _diagLogged = true;
                try
                {
                    int idEllie = TaleWorlds.Engine.SoundEvent.GetEventIdFromString("hv/ellie_battle_start");
                    int idEliz = TaleWorlds.Engine.SoundEvent.GetEventIdFromString("hv/eliz_battle_stay_close");
                    HeroVoicePlayer.Log($"AfterStart hero sound check: hv_ellie={idEllie}, hv_eliz={idEliz}");
                }
                catch (Exception ex)
                {
                    HeroVoicePlayer.Log("AfterStart hero check error: " + ex.Message);
                }
            }
        }

        public override void OnRemoveBehavior()
        {
            try
            {
                UnsubscribeOrderController();
                MovingVoiceTracker.Clear();
                _pending.Clear();
            }
            catch
            {
            }
            base.OnRemoveBehavior();
        }

        public override void OnDeploymentFinished()
        {
            base.OnDeploymentFinished();
            try
            {
                if (!IsRealCombatBattle())
                    return;

                EnsureOrderControllerSubscribed();

                Agent eliz = FindFriendlyHeroAgent(true);
                Agent ellie = FindFriendlyHeroAgent(false);

                if (eliz != null)
                {
                    Schedule(2.6f, PickRandom(ElizBattleStart, "eliz_start"), eliz);
                }
                if (ellie != null)
                {
                    Schedule(eliz != null ? 6.2f : 3.4f, PickRandom(EllieBattleStart, "ellie_start"), ellie);
                }
            }
            catch
            {
            }
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                if (Mission == null)
                    return;

                float now = Mission.CurrentTime;
                MovingVoiceTracker.Tick(Mission);
                ProcessPending(now);

                if (IsRealCombatBattle())
                {
                    EnsureOrderControllerSubscribed();
                    if (now >= _nextHeroChatterCheck)
                    {
                        _nextHeroChatterCheck = now + 4.0f;
                        TryIndependentHeroCombatChatter(now);
                    }
                }
                else if (Mission.Mode != MissionMode.Conversation)
                {
                    if (now - _lastProximityCheck >= 0.6f)
                    {
                        _lastProximityCheck = now;
                        CheckPeacefulProximityGreeting();
                    }
                }
            }
            catch
            {
            }
        }

        public override void OnAgentRemoved(
            Agent affectedAgent,
            Agent affectorAgent,
            AgentState agentState,
            KillingBlow blow)
        {
            try
            {
                if (!IsRealCombatBattle())
                    return;
                if (affectorAgent == null || affectedAgent == null || !affectedAgent.IsHuman)
                    return;
                if (affectedAgent.Team == Mission.PlayerTeam)
                    return;

                if (HeroVoicePlayer.IsEllieAgent(affectorAgent))
                {
                    float now = Mission.CurrentTime;
                    if (now - _lastEllieKillTime >= 4.5f && now - _lastEllieSpokeTime >= 3.0f && IsNearMain(affectorAgent, 90f) && _rng.NextDouble() < 0.80)
                    {
                        _lastEllieKillTime = now;
                        _lastEllieSpokeTime = now;
                        _lastAnyHeroSpokeTime = now;
                        HeroVoicePlayer.Play3D(Mission, PickRandom(EllieKills, "ellie_kill"), affectorAgent);
                    }
                }
            }
            catch
            {
            }
        }

        public override void OnAgentHit(
            Agent affectedAgent,
            Agent affectorAgent,
            in MissionWeapon affectorWeapon,
            in Blow blow,
            in AttackCollisionData attackCollisionData)
        {
            try
            {
                if (!IsRealCombatBattle() || affectedAgent == null)
                    return;

                float now = Mission.CurrentTime;
                int dmg = blow.InflictedDamage;

                if (affectedAgent.IsMainAgent && dmg >= 10 && now - _lastPlayerWarnTime >= 9.0f)
                {
                    Agent eliz = FindFriendlyHeroAgent(true);
                    if (eliz != null && IsNearMain(eliz, 90f))
                    {
                        _lastPlayerWarnTime = now;
                        _lastElizSpokeTime = now;
                        _lastAnyHeroSpokeTime = now;
                        HeroVoicePlayer.Play3D(Mission, PickRandom(ElizPlayerHurt, "eliz_pwarn"), eliz);
                        return;
                    }

                    Agent ellie = FindFriendlyHeroAgent(false);
                    if (ellie != null && IsNearMain(ellie, 90f))
                    {
                        _lastPlayerWarnTime = now;
                        _lastEllieSpokeTime = now;
                        _lastAnyHeroSpokeTime = now;
                        HeroVoicePlayer.Play3D(Mission, PickRandom(ElliePlayerHurt, "ellie_pwarn"), ellie);
                        return;
                    }
                }
                else if (dmg >= 6 && HeroVoicePlayer.IsEllieAgent(affectedAgent) && now - _lastEllieHurtTime >= 7.0f && IsNearMain(affectedAgent, 90f))
                {
                    _lastEllieHurtTime = now;
                    _lastEllieSpokeTime = now;
                    _lastAnyHeroSpokeTime = now;
                    HeroVoicePlayer.Play3D(Mission, PickRandom(EllieSelfHurt, "ellie_hurt"), affectedAgent);
                }
                else if (dmg >= 6 && HeroVoicePlayer.IsElizabethAgent(affectedAgent) && now - _lastElizHurtTime >= 7.0f && IsNearMain(affectedAgent, 90f))
                {
                    _lastElizHurtTime = now;
                    _lastElizSpokeTime = now;
                    _lastAnyHeroSpokeTime = now;
                    HeroVoicePlayer.Play3D(Mission, "eliz_hurt_alright", affectedAgent);
                }
            }
            catch
            {
            }
        }

        public override void OnAgentPanicked(Agent affectedAgent)
        {
            try
            {
                if (!IsRealCombatBattle() || _victoryPlayed)
                    return;
                if (affectedAgent == null || !affectedAgent.IsHuman || Mission.PlayerEnemyTeam == null)
                    return;
                if (affectedAgent.Team != Mission.PlayerEnemyTeam)
                    return;

                float now = Mission.CurrentTime;
                _enemyPanics.Add(now);
                while (_enemyPanics.Count > 0 && now - _enemyPanics[0] > 7.0f)
                    _enemyPanics.RemoveAt(0);

                if (_enemyPanics.Count >= 5)
                {
                    _victoryPlayed = true;
                    Agent eliz = FindFriendlyHeroAgent(true);
                    if (eliz != null)
                    {
                        Schedule(2.8f, PickRandom(ElizVictory, "eliz_vic"), eliz);
                        return;
                    }
                    Agent ellie = FindFriendlyHeroAgent(false);
                    if (ellie != null)
                    {
                        Schedule(2.8f, PickRandom(EllieVictory, "ellie_vic"), ellie);
                    }
                }
            }
            catch
            {
            }
        }

        private bool IsBattleWon()
        {
            if (_victoryPlayed)
                return true;
            return Mission?.MissionResult != null && Mission.MissionResult.BattleResolved && Mission.MissionResult.PlayerVictory;
        }

        /// <summary>
        /// Special heroes (Ellie & Elizabeth) use their own probability-based chatter loop,
        /// completely independent from the general trooper wave/pending/cooldown limits.
        /// </summary>
        private void TryIndependentHeroCombatChatter(float now)
        {
            if (now - _lastAnyHeroSpokeTime < 2.2f)
                return;

            bool won = IsBattleWon();
            Agent ellie = FindFriendlyHeroAgent(false);
            Agent eliz = FindFriendlyHeroAgent(true);

            // Ellie: personal cooldown 9-14s, 35% chance per 4s check
            if (ellie != null && now - _lastEllieSpokeTime >= 9.0f && _rng.NextDouble() < 0.35)
            {
                _lastEllieSpokeTime = now + (float)(_rng.NextDouble() * 5.0);
                _lastAnyHeroSpokeTime = now;
                string clip = won
                    ? PickRandom(EllieVictory, "ellie_vic")
                    : PickRandom(EllieCombatChatter, "ellie_chatter");
                HeroVoicePlayer.Play3D(Mission, clip, ellie);
                return;
            }

            // Elizabeth: personal cooldown 10-16s, 30% chance per 4s check
            if (eliz != null && now - _lastElizSpokeTime >= 10.0f && _rng.NextDouble() < 0.30)
            {
                _lastElizSpokeTime = now + (float)(_rng.NextDouble() * 6.0);
                _lastAnyHeroSpokeTime = now;
                string clip = won
                    ? PickRandom(ElizVictory, "eliz_vic")
                    : PickRandom(ElizCombatChatter, "eliz_chatter");
                HeroVoicePlayer.Play3D(Mission, clip, eliz);
            }
        }

        private void CheckPeacefulProximityGreeting()
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive())
                return;

            var agents = Mission.Agents;
            if (agents == null)
                return;

            float now = Mission.CurrentTime;
            float maxDist = (_greetedEllieInScene && _greetedElizInScene) ? 15.0f : 8.0f;
            float maxDistSq = maxDist * maxDist;

            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent)
                    continue;

                if (a.Position.DistanceSquared(main.Position) > maxDistSq)
                    continue;

                if (HeroVoicePlayer.IsElizabethAgent(a) && now >= _nextElizPeaceTime)
                {
                    _greetedElizInScene = true;
                    _nextElizPeaceTime = now + 26.0f + (float)(_rng.NextDouble() * 16.0);
                    HeroVoicePlayer.Play3D(Mission, PickRandom(ElizKeepGreets, "eliz_peace"), a);
                    return;
                }

                if (HeroVoicePlayer.IsEllieAgent(a) && now >= _nextElliePeaceTime)
                {
                    _greetedEllieInScene = true;
                    _nextElliePeaceTime = now + 26.0f + (float)(_rng.NextDouble() * 16.0);
                    HeroVoicePlayer.Play3D(Mission, PickRandom(EllieKeepGreets, "ellie_peace"), a);
                    return;
                }
            }
        }

        private void EnsureOrderControllerSubscribed()
        {
            OrderController oc = Mission?.PlayerTeam?.PlayerOrderController;
            if (oc == null || ReferenceEquals(oc, _subscribedOrderController))
                return;

            UnsubscribeOrderController();
            oc.OnOrderIssued += HandleOrderIssued;
            _subscribedOrderController = oc;
        }

        private void UnsubscribeOrderController()
        {
            if (_subscribedOrderController != null)
            {
                try
                {
                    _subscribedOrderController.OnOrderIssued -= HandleOrderIssued;
                }
                catch
                {
                }
                _subscribedOrderController = null;
            }
        }

        private void HandleOrderIssued(
            OrderType orderType,
            MBReadOnlyList<Formation> appliedFormations,
            OrderController orderController,
            object[] delegateParams)
        {
            try
            {
                if (Mission == null || appliedFormations == null || appliedFormations.Count == 0)
                    return;

                float now = Mission.CurrentTime;
                Agent eliz = FindFriendlyHeroAgent(true);
                Agent ellie = FindFriendlyHeroAgent(false);

                bool elizInOrder = eliz != null && eliz.Formation != null && ContainsFormation(appliedFormations, eliz.Formation);
                bool ellieInOrder = ellie != null && ellie.Formation != null && ContainsFormation(appliedFormations, ellie.Formation);

                if (elizInOrder && now - _lastElizOrderTime >= 4.0f && IsNearMain(eliz, 110f) && _rng.NextDouble() < 0.90)
                {
                    _lastElizOrderTime = now;
                    _lastElizSpokeTime = now;
                    _lastAnyHeroSpokeTime = now;
                    Schedule(0.55f, PickRandom(ElizOrders, "eliz_order"), eliz);
                }
                else if (ellieInOrder && now - _lastEllieOrderTime >= 4.0f && IsNearMain(ellie, 110f) && _rng.NextDouble() < 0.85)
                {
                    _lastEllieOrderTime = now;
                    _lastEllieSpokeTime = now;
                    _lastAnyHeroSpokeTime = now;
                    Schedule(0.55f, PickRandom(EllieOrders, "ellie_order"), ellie);
                }
            }
            catch
            {
            }
        }

        private static bool ContainsFormation(MBReadOnlyList<Formation> list, Formation target)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == target)
                    return true;
            }
            return false;
        }

        private Agent FindFriendlyHeroAgent(bool elizabeth)
        {
            Team team = Mission?.PlayerTeam;
            if (team == null)
                return null;

            var agents = team.ActiveAgents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent)
                    continue;
                if (elizabeth ? HeroVoicePlayer.IsElizabethAgent(a) : HeroVoicePlayer.IsEllieAgent(a))
                    return a;
            }
            return null;
        }

        private static bool IsNearMain(Agent agent, float maxMeters)
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive())
                return true;
            return agent.Position.DistanceSquared(main.Position) <= maxMeters * maxMeters;
        }

        private void Schedule(float delaySec, string clipId, Agent speaker)
        {
            if (Mission == null || string.IsNullOrEmpty(clipId) || speaker == null)
                return;
            _pending.Add(new PendingCall
            {
                FireTime = Mission.CurrentTime + Math.Max(0.05f, delaySec),
                ClipId = clipId,
                Speaker = speaker
            });
        }

        private void ProcessPending(float now)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingCall call = _pending[i];
                if (now >= call.FireTime)
                {
                    _pending.RemoveAt(i);
                    if (call.Speaker != null && call.Speaker.IsActive())
                    {
                        HeroVoicePlayer.Play3D(Mission, call.ClipId, call.Speaker);
                    }
                }
            }
        }

        private string PickRandom(string[] pool, string key = null)
        {
            if (pool == null || pool.Length == 0)
                return null;
            if (pool.Length == 1)
                return pool[0];

            string k = key ?? pool[0];
            int last = _lastPickIndex.TryGetValue(k, out int v) ? v : -1;
            int idx = _rng.Next(pool.Length);
            if (idx == last)
                idx = (idx + 1 + _rng.Next(pool.Length - 1)) % pool.Length;
            _lastPickIndex[k] = idx;
            return pool[idx];
        }
    }
}
