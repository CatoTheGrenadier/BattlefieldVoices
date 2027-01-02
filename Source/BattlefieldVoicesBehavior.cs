using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattlefieldVoices
{
    public sealed class BattlefieldVoicesBehavior : MissionBehavior
    {
        private sealed class PendingShout
        {
            public float FireTime;
            public string Stem;
            public Agent Speaker;
        }

        /// <summary>
        /// Shuffle-Bag + Global LRU picker so any two duplicate plays stay as far apart as possible,
        /// scaling cleanly from 200 to 1,000+ clips.
        /// </summary>
        private sealed class LruShufflePool
        {
            private readonly string[] _items;
            private readonly Queue<string> _bag = new Queue<string>();
            private readonly Random _rng;
            private readonly Dictionary<string, int> _globalLastUse;

            public LruShufflePool(string[] items, Random rng, Dictionary<string, int> globalLastUse)
            {
                _items = items ?? Array.Empty<string>();
                _rng = rng;
                _globalLastUse = globalLastUse;
                Refill();
            }

            private void Refill()
            {
                if (_items.Length == 0)
                    return;
                var list = new List<string>(_items);
                // Sort oldest-used first (LRU) with light random jitter within ties/buckets
                list.Sort((a, b) =>
                {
                    int ua = _globalLastUse.TryGetValue(a, out int va) ? va : int.MinValue;
                    int ub = _globalLastUse.TryGetValue(b, out int vb) ? vb : int.MinValue;
                    if (ua != ub)
                        return ua.CompareTo(ub);
                    return _rng.Next(-1, 2);
                });
                // Lightly shuffle within the least-recently-used half so order still feels organic
                int half = Math.Max(1, list.Count / 2);
                for (int i = half - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    string tmp = list[i];
                    list[i] = list[j];
                    list[j] = tmp;
                }
                for (int i = 0; i < list.Count; i++)
                    _bag.Enqueue(list[i]);
            }

            public string Next(ref int globalCounter, HashSet<string> waveUsed)
            {
                if (_items.Length == 0)
                    return null;

                if (_bag.Count == 0)
                    Refill();

                string chosen = null;
                int attempts = Math.Min(_bag.Count, 8);
                for (int i = 0; i < attempts; i++)
                {
                    string cand = _bag.Dequeue();
                    if (waveUsed == null || waveUsed.Add(cand))
                    {
                        chosen = cand;
                        break;
                    }
                    _bag.Enqueue(cand);
                }

                if (chosen == null)
                {
                    if (_bag.Count == 0) Refill();
                    chosen = _bag.Dequeue();
                }

                globalCounter++;
                _globalLastUse[chosen] = globalCounter;
                return chosen;
            }
        }

        private static string[] Range(string prefix, int from, int to)
        {
            var arr = new string[to - from + 1];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = $"{prefix}{(from + i):00}";
            return arr;
        }

        private static string[] Grid(string prefix, int groupFrom, int groupTo, int itemFrom, int itemTo)
        {
            var list = new List<string>((groupTo - groupFrom + 1) * (itemTo - itemFrom + 1));
            for (int g = groupFrom; g <= groupTo; g++)
                for (int i = itemFrom; i <= itemTo; i++)
                    list.Add($"{prefix}{g:00}_{i:00}");
            return list.ToArray();
        }

        private static readonly string[] AckClips = new[]
        {
            "bv_ack_command_sire_v3", "bv_ack_as_command_sire_v3", "bv_ack_by_leave_sire_v3",
            "bv_ack_heard_obeyed_sire_v3", "bv_ack_aye_sire_order_v3", "bv_ack_right_away_sire_v3",
            "bv_ack_shall_be_done_sire_v3", "bv_ack_orders_received_sire_v3",
            "bv_ack_aye_sire_v2", "bv_ack_command_sire_v2"
        }.Concat(Range("b2_bv_ack_", 1, 10)).Concat(Grid("d11_ack_", 1, 5, 1, 10)).ToArray();

        private static readonly string[] PreBattleClips = Range("b2_bv_pre_", 1, 10);

        private static readonly string[] CavChargeClips = new[]
        {
            "bv_cav_ride_knights_v1", "bv_cav_couched_lances_v1", "bv_cav_spurs_in_v1",
            "bv_cav_honour_crown_v1", "bv_cav_thunder_england_v1"
        }
        .Concat(Range("b4_bv_cav_", 1, 18))
        .Concat(Range("b8_bv_cav_chg_", 1, 10))
        .Concat(Range("b8_bv_cav_flank_", 1, 10))
        .Concat(Range("b8_bv_cav_chase_", 1, 10))
        .Concat(Range("b8_bv_cav_dismount_", 1, 10))
        .Concat(Range("b8_bv_cav_warn_", 1, 10))
        .Concat(Range("b8_bv_cav_rally_", 1, 10))
        .Concat(Range("b22_cav_", 1, 50))
        .ToArray();

        private static readonly string[] InfChargeClips = new[]
        {
            "bv_chg_into_them_v1", "bv_chg_for_realm_v1", "bv_chg_st_george_v1",
            "bv_chg_st_george_v2", "bv_chg_cold_steel_v4", "bv_chg_no_mercy_v4",
            "bv_chg_swords_bills_v4", "bv_chg_into_them_v4", "bv_chg_into_them_v6"
        }.Concat(Range("b8_bv_arc_mel_", 1, 10)).ToArray();

        private static readonly string[] AdvanceClips = new[]
        {
            "bv_adv_forward_men_v1", "bv_adv_forward_men_v2", "bv_adv_forward_men_v4",
            "bv_adv_forward_men_v6", "bv_adv_press_back_v2", "bv_adv_press_back_v4",
            "bv_adv_step_by_step_v2"
        }.Concat(Range("b2_bv_adv_", 1, 18)).Concat(Range("b9_bv_frm_adv_", 1, 10)).ToArray();

        private static readonly string[] HoldClips = new[]
        {
            "bv_hold_bend_never_break_v2", "bv_hold_not_one_step_v2", "bv_hold_not_one_step_v4",
            "bv_hold_plant_feet_v2", "bv_hold_stand_fast_v2",
            "bv_form_shield_wall_v2", "bv_form_shield_wall_v4", "bv_form_raise_shields_v2", "bv_form_oak_iron_v2"
        }
        .Concat(Range("b2_bv_hold_", 1, 10))
        .Concat(Range("b4_bv_form_", 1, 20))
        .Concat(Range("b9_bv_frm_wall_", 1, 10))
        .Concat(Range("b9_bv_frm_sq_", 1, 10))
        .Concat(Range("b9_bv_frm_wdg_", 1, 10))
        .ToArray();

        private static readonly string[] StandardClips = new[]
        {
            "bv_std_look_standard_v1", "bv_std_look_standard_v3", "bv_std_banner_stands_v1",
            "bv_std_banner_flies_v3", "bv_std_rally_banner_v3", "bv_std_defend_standard_v3", "bv_std_to_colours_v3"
        }.Concat(Range("b4_bv_std_", 1, 16)).ToArray();

        private static readonly string[] VictoryClips = new[]
        {
            "bv_vic_day_is_ours_v1", "bv_vic_day_is_ours_v4", "bv_vic_breaking_run_v4",
            "bv_vic_god_st_george_v4", "bv_vic_run_them_down_v1"
        }.Concat(Range("b2_bv_vic_", 1, 18)).ToArray();

        private static readonly string[] BattleCries = new[]
        {
            "bv_cry_for_england_v1", "bv_cry_for_england_v4", "bv_cry_for_england_v6",
            "bv_cry_huzzah_v4", "bv_cry_huzzah_v6", "bv_cry_yaaah_v2",
            "bv_chg_st_george_v1", "bv_chg_swords_bills_v4", "bv_std_rally_banner_v3",
            "bv_hold_bend_never_break_v2"
        }.Concat(Range("b2_bv_cry_", 1, 12)).Concat(Range("b23_gen_", 1, 100)).ToArray();

        private static readonly string[] EnemyWarnings = new[]
        {
            "bv_warn_cavalry_v2", "bv_warn_cavalry_v6", "bv_warn_arrows_v6",
            "bv_warn_flank_v6", "bv_warn_horsemen_flank_v6", "bv_warn_rear_v6",
            "bv_warn_volley_v6"
        }.Concat(Range("b2_bv_warn_", 1, 12)).Concat(Range("b8_bv_arc_warn_", 1, 10)).ToArray();

        private static readonly string[] EnemyRoutClips = new[]
        {
            "bv_rout_fall_back_run_v6", "bv_rout_line_broken_v6",
            "bv_rout_surrounded_v6", "bv_rout_too_many_v6", "bv_rout_rally_cowards_v2"
        }
        .Concat(Range("b4_bv_rout_", 1, 15))
        .Concat(Range("b10_bv_scot_vic_", 7, 10))
        .Concat(Range("b10_bv_isles_vic_", 7, 10))
        .Concat(Range("b11_bv_welsh_vic_", 7, 10))
        .Concat(Range("b11_bv_merc_rout_", 1, 10))
        .Concat(Range("b11_bv_outlaw_rout_", 1, 10))
        .ToArray();

        private static readonly string[] VolleyClips = Range("b2_bv_vol_", 1, 10)
            .Concat(Range("b8_bv_arc_vol_", 1, 10))
            .Concat(Range("b8_bv_arc_rel_", 1, 10))
            .Concat(Range("b8_bv_arc_stk_", 1, 10))
            .Concat(Range("b22_arc_", 1, 50))
            .ToArray();
        private static readonly string[] KillClips = Range("b2_bv_kill_", 1, 12)
            .Concat(Range("b8_bv_arc_kill_", 1, 10))
            .ToArray();
        private static readonly string[] SiegeAttackClips = Range("b2_bv_siege_", 1, 12)
            .Concat(Range("b9_bv_sge_lad_", 1, 10))
            .Concat(Range("b9_bv_sge_gate_", 1, 10))
            .Concat(Range("b9_bv_sge_wall_", 1, 10))
            .Concat(Range("b9_bv_sge_push_", 1, 10))
            .Concat(Range("b21_atk_", 1, 50))
            .Concat(Grid("d12_satk_", 1, 6, 1, 10))
            .Concat(Grid("d2_brka_", 1, 4, 1, 10))
            .Concat(Grid("d3_bmba_", 1, 3, 1, 10))
            .Concat(Grid("d4_lada_", 1, 3, 1, 10))
            .ToArray();
        private static readonly string[] SiegeDefenseClips = Range("b9_bv_sge_def_", 1, 10)
            .Concat(Range("b9_bv_sge_warn_", 1, 10))
            .Concat(Range("b21_def_", 1, 50))
            .Concat(Grid("d12_sdef_", 1, 9, 1, 10))
            .Concat(Grid("d2_brkd_", 1, 4, 1, 10))
            .Concat(Grid("d3_bmbd_", 1, 3, 1, 10))
            .Concat(Grid("d4_ladd_", 1, 3, 1, 10))
            .Concat(Grid("d5_keep_", 1, 6, 1, 10))
            .Concat(Grid("d6_sally_", 1, 4, 1, 10))
            .ToArray();
        private static readonly string[] FallBackClips = new[] { "bv_fall_order_v2", "bv_fall_slowly_v2" }
            .Concat(Range("b2_bv_fall_", 1, 10))
            .Concat(Range("b9_bv_frm_ret_", 1, 10))
            .Concat(Grid("d11_fbk_", 1, 3, 1, 10))
            .Concat(Grid("d11_fbk_", 4, 4, 1, 5))
            .ToArray();
        private static readonly string[] FollowClips = new[] { "bv_follow_on_me_v3", "bv_follow_keep_close_v2" }
            .Concat(Range("b2_bv_follow_", 1, 8))
            .Concat(Range("b9_bv_frm_flw_", 1, 10))
            .Concat(Grid("d11_flw_", 1, 3, 1, 10))
            .Concat(Grid("d11_flw_", 4, 4, 1, 5))
            .ToArray();
        private static readonly string[] ChargeChoruses = { "bv_chorus_charge_into_them", "bv_chorus_st_george_charge", "bv_chorus_for_england" };
        private static readonly string[] HoldChoruses = { "bv_chorus_shield_wall", "bv_chorus_hold_line" };

        // Batch 3 + Batch 6: Faction-specific positive (rally/pride) & negative (taunt/curse) pools
        private static readonly string[] YorkPos = {
            "b3_bv_std_york_pos_01", "b3_bv_vic_york_pos_01", "b3_bv_hold_york_pos_01", "b3_bv_chg_york_pos_01", "b3_bv_cry_york_pos_01",
            "b3_bv_std_york_pos_02", "b3_bv_chg_york_pos_02", "b3_bv_hold_york_pos_02", "b3_bv_vic_york_pos_02", "b3_bv_cry_york_pos_02",
            "b6_bv_chg_york_pos_03", "b6_bv_chg_york_pos_04", "b6_bv_chg_york_pos_05", "b6_bv_chg_york_pos_06", "b6_bv_chg_york_pos_07",
            "b6_bv_adv_york_pos_01", "b6_bv_adv_york_pos_02", "b6_bv_adv_york_pos_03", "b6_bv_adv_york_pos_04", "b6_bv_adv_york_pos_05",
            "b6_bv_hold_york_pos_01", "b6_bv_hold_york_pos_02", "b6_bv_hold_york_pos_03", "b6_bv_hold_york_pos_04", "b6_bv_hold_york_pos_05",
            "b6_bv_std_york_pos_03", "b6_bv_std_york_pos_04", "b6_bv_std_york_pos_05", "b6_bv_std_york_pos_06",
            "b6_bv_vol_york_pos_01", "b6_bv_vol_york_pos_02", "b6_bv_vol_york_pos_03", "b6_bv_vol_york_pos_04",
            "b6_bv_kill_york_pos_01", "b6_bv_kill_york_pos_02", "b6_bv_kill_york_pos_03", "b6_bv_kill_york_pos_04", "b6_bv_kill_york_pos_05",
            "b6_bv_warn_york_pos_01", "b6_bv_warn_york_pos_02", "b6_bv_warn_york_pos_03", "b6_bv_warn_york_pos_04",
            "b6_bv_vic_york_pos_03", "b6_bv_vic_york_pos_04", "b6_bv_vic_york_pos_05", "b6_bv_vic_york_pos_06",
            "b6_bv_rout_york_pos_01", "b6_bv_rout_york_pos_02", "b6_bv_rout_york_pos_03", "b6_bv_rout_york_pos_04"
        };
        private static readonly string[] YorkNeg = {
            "b3_bv_cry_york_neg_01", "b3_bv_chg_york_neg_02", "b3_bv_kill_york_neg_01", "b3_bv_cry_york_neg_03", "b3_bv_chg_york_neg_04",
            "b3_bv_cry_york_neg_05", "b3_bv_vic_york_neg_01", "b3_bv_hold_york_neg_01", "b3_bv_cry_york_neg_06", "b3_bv_chg_york_neg_07",
            "b6_bv_chg_york_neg_08", "b6_bv_chg_york_neg_09", "b6_bv_chg_york_neg_10", "b6_bv_chg_york_neg_11", "b6_bv_chg_york_neg_12",
            "b6_bv_adv_york_neg_01", "b6_bv_adv_york_neg_02", "b6_bv_adv_york_neg_03", "b6_bv_adv_york_neg_04", "b6_bv_adv_york_neg_05",
            "b6_bv_hold_york_neg_01", "b6_bv_hold_york_neg_02", "b6_bv_hold_york_neg_03", "b6_bv_hold_york_neg_04", "b6_bv_hold_york_neg_05",
            "b6_bv_std_york_neg_01", "b6_bv_std_york_neg_02", "b6_bv_std_york_neg_03", "b6_bv_std_york_neg_04",
            "b6_bv_vol_york_neg_01", "b6_bv_vol_york_neg_02", "b6_bv_vol_york_neg_03", "b6_bv_vol_york_neg_04",
            "b6_bv_kill_york_neg_02", "b6_bv_kill_york_neg_03", "b6_bv_kill_york_neg_04", "b6_bv_kill_york_neg_05", "b6_bv_kill_york_neg_06",
            "b6_bv_warn_york_neg_01", "b6_bv_warn_york_neg_02", "b6_bv_warn_york_neg_03", "b6_bv_warn_york_neg_04",
            "b6_bv_vic_york_neg_02", "b6_bv_vic_york_neg_03", "b6_bv_vic_york_neg_04", "b6_bv_vic_york_neg_05",
            "b6_bv_rout_york_neg_01", "b6_bv_rout_york_neg_02", "b6_bv_rout_york_neg_03", "b6_bv_rout_york_neg_04"
        };
        private static readonly string[] LancPos = {
            "b3_bv_std_lanc_pos_01", "b3_bv_hold_lanc_pos_01", "b3_bv_vic_lanc_pos_01", "b3_bv_chg_lanc_pos_01", "b3_bv_cry_lanc_pos_01",
            "b3_bv_std_lanc_pos_02", "b3_bv_chg_lanc_pos_02", "b3_bv_hold_lanc_pos_02", "b3_bv_vic_lanc_pos_02", "b3_bv_cry_lanc_pos_02",
            "b7_bv_chg_lanc_pos_03", "b7_bv_chg_lanc_pos_04", "b7_bv_chg_lanc_pos_05", "b7_bv_chg_lanc_pos_06", "b7_bv_chg_lanc_pos_07",
            "b7_bv_adv_lanc_pos_01", "b7_bv_adv_lanc_pos_02", "b7_bv_adv_lanc_pos_03", "b7_bv_adv_lanc_pos_04", "b7_bv_adv_lanc_pos_05",
            "b7_bv_hold_lanc_pos_01", "b7_bv_hold_lanc_pos_02", "b7_bv_hold_lanc_pos_03", "b7_bv_hold_lanc_pos_04", "b7_bv_hold_lanc_pos_05",
            "b7_bv_std_lanc_pos_03", "b7_bv_std_lanc_pos_04", "b7_bv_std_lanc_pos_05", "b7_bv_std_lanc_pos_06",
            "b7_bv_vol_lanc_pos_01", "b7_bv_vol_lanc_pos_02", "b7_bv_vol_lanc_pos_03", "b7_bv_vol_lanc_pos_04",
            "b7_bv_kill_lanc_pos_01", "b7_bv_kill_lanc_pos_02", "b7_bv_kill_lanc_pos_03", "b7_bv_kill_lanc_pos_04", "b7_bv_kill_lanc_pos_05",
            "b7_bv_warn_lanc_pos_01", "b7_bv_warn_lanc_pos_02", "b7_bv_warn_lanc_pos_03", "b7_bv_warn_lanc_pos_04",
            "b7_bv_vic_lanc_pos_03", "b7_bv_vic_lanc_pos_04", "b7_bv_vic_lanc_pos_05", "b7_bv_vic_lanc_pos_06",
            "b7_bv_rout_lanc_pos_01", "b7_bv_rout_lanc_pos_02", "b7_bv_rout_lanc_pos_03", "b7_bv_rout_lanc_pos_04"
        };
        private static readonly string[] LancNeg = {
            "b3_bv_cry_lanc_neg_01", "b3_bv_chg_lanc_neg_02", "b3_bv_kill_lanc_neg_01", "b3_bv_cry_lanc_neg_03", "b3_bv_chg_lanc_neg_04",
            "b3_bv_cry_lanc_neg_05", "b3_bv_vic_lanc_neg_01", "b3_bv_hold_lanc_neg_01", "b3_bv_cry_lanc_neg_06", "b3_bv_chg_lanc_neg_07",
            "b7_bv_chg_lanc_neg_08", "b7_bv_chg_lanc_neg_09", "b7_bv_chg_lanc_neg_10", "b7_bv_chg_lanc_neg_11", "b7_bv_chg_lanc_neg_12",
            "b7_bv_adv_lanc_neg_01", "b7_bv_adv_lanc_neg_02", "b7_bv_adv_lanc_neg_03", "b7_bv_adv_lanc_neg_04", "b7_bv_adv_lanc_neg_05",
            "b7_bv_hold_lanc_neg_01", "b7_bv_hold_lanc_neg_02", "b7_bv_hold_lanc_neg_03", "b7_bv_hold_lanc_neg_04", "b7_bv_hold_lanc_neg_05",
            "b7_bv_std_lanc_neg_01", "b7_bv_std_lanc_neg_02", "b7_bv_std_lanc_neg_03", "b7_bv_std_lanc_neg_04",
            "b7_bv_vol_lanc_neg_01", "b7_bv_vol_lanc_neg_02", "b7_bv_vol_lanc_neg_03", "b7_bv_vol_lanc_neg_04",
            "b7_bv_kill_lanc_neg_02", "b7_bv_kill_lanc_neg_03", "b7_bv_kill_lanc_neg_04", "b7_bv_kill_lanc_neg_05", "b7_bv_kill_lanc_neg_06",
            "b7_bv_warn_lanc_neg_01", "b7_bv_warn_lanc_neg_02", "b7_bv_warn_lanc_neg_03", "b7_bv_warn_lanc_neg_04",
            "b7_bv_vic_lanc_neg_02", "b7_bv_vic_lanc_neg_03", "b7_bv_vic_lanc_neg_04", "b7_bv_vic_lanc_neg_05",
            "b7_bv_rout_lanc_neg_01", "b7_bv_rout_lanc_neg_02", "b7_bv_rout_lanc_neg_03", "b7_bv_rout_lanc_neg_04"
        };
        private static readonly string[] ScotPos = new[] {
            "b3_bv_std_scot_pos_01", "b3_bv_hold_scot_pos_01", "b3_bv_cry_scot_pos_01", "b3_bv_chg_scot_pos_01",
            "b3_bv_std_scot_pos_02", "b3_bv_hold_scot_pos_02", "b3_bv_vic_scot_pos_01", "b3_bv_cry_scot_pos_02"
        }
        .Concat(Range("b10_bv_scot_chg_", 1, 10))
        .Concat(Range("b10_bv_scot_pike_", 1, 10))
        .Concat(Range("b10_bv_scot_std_", 1, 10))
        .Concat(Range("b10_bv_scot_vic_", 1, 6))
        .ToArray();
        private static readonly string[] ScotNeg = new[] {
            "b3_bv_cry_scot_neg_01", "b3_bv_chg_scot_neg_01", "b3_bv_kill_scot_neg_01", "b3_bv_cry_scot_neg_02",
            "b3_bv_vic_scot_neg_01", "b3_bv_hold_scot_neg_01", "b3_bv_chg_scot_neg_02"
        }
        .Concat(Range("b10_bv_scot_kill_", 1, 10))
        .ToArray();
        private static readonly string[] IslesPos = new[] {
            "b3_bv_cry_isles_pos_01", "b3_bv_chg_isles_pos_01", "b3_bv_std_isles_pos_01", "b3_bv_hold_isles_pos_01", "b3_bv_vic_isles_pos_01", "b3_bv_cry_isles_pos_02"
        }
        .Concat(Range("b10_bv_isles_chg_", 1, 10))
        .Concat(Range("b10_bv_isles_hold_", 1, 10))
        .Concat(Range("b10_bv_isles_vic_", 1, 6))
        .ToArray();
        private static readonly string[] IslesNeg = new[] {
            "b3_bv_chg_isles_neg_01", "b3_bv_cry_isles_neg_01", "b3_bv_kill_isles_neg_01", "b3_bv_cry_isles_neg_02", "b3_bv_vic_isles_neg_01", "b3_bv_hold_isles_neg_01"
        }
        .Concat(Range("b10_bv_isles_kill_", 1, 10))
        .Concat(Range("b10_bv_isles_warn_", 1, 10))
        .ToArray();
        private static readonly string[] WelshClips = new[] {
            "b3_bv_vol_welsh_01", "b3_bv_cry_welsh_01", "b3_bv_vol_welsh_02", "b3_bv_kill_welsh_01",
            "b3_bv_chg_welsh_01", "b3_bv_hold_welsh_01", "b3_bv_vic_welsh_01", "b3_bv_warn_welsh_01"
        }
        .Concat(Range("b11_bv_welsh_vol_", 1, 10))
        .Concat(Range("b11_bv_welsh_chg_", 1, 10))
        .Concat(Range("b11_bv_welsh_hold_", 1, 10))
        .Concat(Range("b11_bv_welsh_vic_", 1, 6))
        .ToArray();
        private static readonly string[] MercClips = new[] {
            "b3_bv_cry_merc_01", "b3_bv_chg_merc_01", "b3_bv_hold_merc_01", "b3_bv_cry_merc_02",
            "b3_bv_kill_merc_01", "b3_bv_vic_merc_01", "b3_bv_warn_merc_01"
        }
        .Concat(Range("b11_bv_merc_chg_", 1, 10))
        .Concat(Range("b11_bv_merc_hold_", 1, 10))
        .Concat(Range("b11_bv_merc_kill_", 1, 10))
        .ToArray();
        private static readonly string[] OutlawClips = new[] {
            "b3_bv_cry_outlaw_01", "b3_bv_chg_outlaw_01", "b3_bv_kill_outlaw_01", "b3_bv_cry_outlaw_02", "b3_bv_hold_outlaw_01",
            "b3_bv_vic_outlaw_01", "b3_bv_cry_outlaw_03", "b3_bv_rout_outlaw_01", "b3_bv_chg_outlaw_02", "b3_bv_kill_outlaw_02"
        }
        .Concat(Range("b11_bv_outlaw_chg_", 1, 10))
        .Concat(Range("b11_bv_outlaw_hold_", 1, 10))
        .Concat(Range("b11_bv_outlaw_kill_", 1, 10))
        .ToArray();

        private static readonly Dictionary<string, int> SoundCache = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly object CacheLock = new object();

        // Cross-battle LRU history so consecutive small battles also stay varied.
        private static readonly Dictionary<string, int> GlobalClipLastUse = new Dictionary<string, int>(512, StringComparer.Ordinal);
        private static int _globalPlayCounter;

        private const int MaxPendingShouts = 10;
        private const int MaxShoutsPerWave = 6;
        private const float PerAgentCooldown = 18.0f;

        private readonly Random _rng = new Random();
        private readonly List<PendingShout> _pending = new List<PendingShout>(MaxPendingShouts);
        private readonly List<float> _enemyPanics = new List<float>(16);
        private readonly List<float> _recentCasualties = new List<float>(32);
        private readonly Dictionary<int, float> _lastSpokenByAgent = new Dictionary<int, float>(256);
        private readonly List<Agent> _scratchCandidates = new List<Agent>(128);
        private readonly HashSet<string> _waveUsedClips = new HashSet<string>(StringComparer.Ordinal);

        private readonly LruShufflePool _ackPool;
        private readonly LruShufflePool _prePool;
        private readonly LruShufflePool _cavPool;
        private readonly LruShufflePool _chgPool;
        private readonly LruShufflePool _advPool;
        private readonly LruShufflePool _holdPool;
        private readonly LruShufflePool _stdPool;
        private readonly LruShufflePool _vicPool;
        private readonly LruShufflePool _cryPool;
        private readonly LruShufflePool _warnPool;
        private readonly LruShufflePool _routPool;
        private readonly LruShufflePool _volPool;
        private readonly LruShufflePool _killPool;
        private readonly LruShufflePool _siegeAtkPool;
        private readonly LruShufflePool _siegeDefPool;
        private readonly LruShufflePool _fallPool;
        private readonly LruShufflePool _followPool;
        private readonly LruShufflePool _chgChorusPool;
        private readonly LruShufflePool _holdChorusPool;

        // Linear O(N) architecture:
        // - _factionPosPools[speakerFaction] = pride/rally lines FOR the speaker's faction
        // - _antiFactionPools[enemyFaction]  = taunt/insult lines AGAINST the enemy's faction
        private readonly Dictionary<string, LruShufflePool> _factionPosPools = new Dictionary<string, LruShufflePool>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, LruShufflePool> _antiFactionPools = new Dictionary<string, LruShufflePool>(StringComparer.OrdinalIgnoreCase);

        // Linear O(N) Great Houses (Clan) pools keyed by real dadg_clans.xml StringId
        private readonly Dictionary<string, LruShufflePool> _clanPosPools = new Dictionary<string, LruShufflePool>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, LruShufflePool> _antiClanPools = new Dictionary<string, LruShufflePool>(StringComparer.OrdinalIgnoreCase);

        // Crown & Great Noble presence proximity pools (15m radius)
        private readonly LruShufflePool _crownEdwardPosPool;
        private readonly LruShufflePool _antiCrownEdwardPool;
        private readonly LruShufflePool _crownHenryPosPool;
        private readonly LruShufflePool _antiCrownHenryPool;
        private readonly LruShufflePool _greatNobleHerePool;
        private readonly LruShufflePool _antiGreatNoblePool;

        // Module B context pools (Batches 14-18)
        private readonly LruShufflePool _levyPool;
        private readonly LruShufflePool _elitePool;
        private readonly LruShufflePool _wxColdPool;
        private readonly LruShufflePool _wxMudPool;
        private readonly LruShufflePool _wxNightPool;
        private readonly LruShufflePool _woundedPool;
        private readonly LruShufflePool _lastStandPool;
        private readonly LruShufflePool _callInfArcPool;
        private readonly LruShufflePool _callArcInfPool;
        private readonly LruShufflePool _callCavInfPool;
        private readonly LruShufflePool _aftermathPool;

        // Wave D niche tactical, siege, heavy melee, dying & comrade-down pools (batches D1-D17)
        private readonly LruShufflePool _antiCavPool;
        private readonly LruShufflePool _flankedPool;
        private readonly LruShufflePool _flankingPool;
        private readonly LruShufflePool _underVolleyPool;
        private readonly LruShufflePool _cmdDownPosPool;
        private readonly LruShufflePool _cmdDownNegPool;
        private readonly LruShufflePool _dismountPool;
        private readonly LruShufflePool _reformPool;
        private readonly LruShufflePool _highGroundPool;
        private readonly LruShufflePool _riverPool;
        private readonly LruShufflePool _heavyMeleePool;
        private readonly LruShufflePool _dyingPool;
        private readonly LruShufflePool _sgeBreachAtk;
        private readonly LruShufflePool _sgeBreachDef;
        private readonly LruShufflePool _sgeBombAtk;
        private readonly LruShufflePool _sgeBombDef;
        private readonly LruShufflePool _sgeLadAtk;
        private readonly LruShufflePool _sgeLadDef;
        private readonly LruShufflePool _sgeKeepDef;
        private readonly LruShufflePool _sgeSallyDef;
        private readonly LruShufflePool _sgeGenAtk;
        private readonly LruShufflePool _sgeGenDef;
        private readonly LruShufflePool _navalPool;
        private readonly LruShufflePool _navSailPool;
        private readonly LruShufflePool _navBoardPool;
        private readonly LruShufflePool _navHullPool;
        private readonly LruShufflePool _navVolleyPool;
        private readonly LruShufflePool _mercFrPool;
        private readonly LruShufflePool _mercSwPool;
        private readonly LruShufflePool _mercHnPool;
        private readonly LruShufflePool _mercIrPool;
        private readonly LruShufflePool _rumorPool;
        private readonly LruShufflePool _regionalPool;
        private readonly LruShufflePool _comradeDownPool;
        private float _lastDyingShoutTime = -10f;
        private float _lastComradeDownTime = -10f;
        private float _lastHeroDownTime = -10f;
        private float _lastAntiCavAlertTime = -10f;
        private float _nextSiegePollTime = 2.0f;
        private float _ladderEventUntil = -10f;
        private float _breachEventUntil = -10f;
        private readonly List<float> _recentMissileHits = new List<float>(32);
        private readonly HashSet<int> _laddersOnWall = new HashSet<int>();
        private readonly HashSet<int> _brokenGates = new HashSet<int>();
        private bool _isRiverSceneCached;
        private bool _riverSceneChecked;

        private OrderController _subscribed;
        private float _lastOrderShoutTime = -20f;
        private float _nextWaveTime = 4.5f;
        private float _nextRandomChatterTime = 2.5f;
        private float _lastEnemyRoutTime = -10f;
        private float _lastKillShoutTime = -10f;
        private float _lastPlayerManualShoutTime = -10f;
        private float _drasticCombatUntil = -10f;
        private bool _victoryPlayed;
        private bool _diagLogged;
        private int _playLogs;

        public BattlefieldVoicesBehavior()
        {
            _ackPool = new LruShufflePool(AckClips, _rng, GlobalClipLastUse);
            _prePool = new LruShufflePool(PreBattleClips, _rng, GlobalClipLastUse);
            _cavPool = new LruShufflePool(CavChargeClips, _rng, GlobalClipLastUse);
            _chgPool = new LruShufflePool(InfChargeClips, _rng, GlobalClipLastUse);
            _advPool = new LruShufflePool(AdvanceClips, _rng, GlobalClipLastUse);
            _holdPool = new LruShufflePool(HoldClips, _rng, GlobalClipLastUse);
            _stdPool = new LruShufflePool(StandardClips, _rng, GlobalClipLastUse);
            _vicPool = new LruShufflePool(VictoryClips, _rng, GlobalClipLastUse);
            _cryPool = new LruShufflePool(BattleCries, _rng, GlobalClipLastUse);
            _warnPool = new LruShufflePool(EnemyWarnings, _rng, GlobalClipLastUse);
            _routPool = new LruShufflePool(EnemyRoutClips, _rng, GlobalClipLastUse);
            _volPool = new LruShufflePool(VolleyClips, _rng, GlobalClipLastUse);
            _killPool = new LruShufflePool(KillClips, _rng, GlobalClipLastUse);
            _siegeAtkPool = new LruShufflePool(SiegeAttackClips, _rng, GlobalClipLastUse);
            _siegeDefPool = new LruShufflePool(SiegeDefenseClips, _rng, GlobalClipLastUse);
            _fallPool = new LruShufflePool(FallBackClips, _rng, GlobalClipLastUse);
            _followPool = new LruShufflePool(FollowClips, _rng, GlobalClipLastUse);
            _chgChorusPool = new LruShufflePool(ChargeChoruses, _rng, GlobalClipLastUse);
            _holdChorusPool = new LruShufflePool(HoldChoruses, _rng, GlobalClipLastUse);

            // Positive pools keyed by speaker's own faction
            _factionPosPools["vlandia"] = new LruShufflePool(YorkPos.Concat(Range("b19_yk_", 1, 100)).ToArray(), _rng, GlobalClipLastUse);
            _factionPosPools["sturgia"] = new LruShufflePool(LancPos.Concat(Range("b20_ln_", 1, 100)).ToArray(), _rng, GlobalClipLastUse);
            _factionPosPools["khuzait"] = new LruShufflePool(ScotPos.Concat(ScotNeg).Concat(Range("b24_sc_", 1, 20)).ToArray(), _rng, GlobalClipLastUse);
            _factionPosPools["battania"] = new LruShufflePool(IslesPos.Concat(IslesNeg).Concat(Range("b24_is_", 1, 20)).ToArray(), _rng, GlobalClipLastUse);
            _factionPosPools["welsh"] = new LruShufflePool(WelshClips.Concat(Range("b24_wl_", 1, 20)).ToArray(), _rng, GlobalClipLastUse);
            _factionPosPools["merc"] = new LruShufflePool(MercClips.Concat(Range("b24_mc_", 1, 20)).ToArray(), _rng, GlobalClipLastUse);
            _factionPosPools["outlaw"] = new LruShufflePool(OutlawClips.Concat(Range("b24_ol_", 1, 20)).ToArray(), _rng, GlobalClipLastUse);

            // Anti-faction pools keyed by the ENEMY's faction (O(N) scaling: anyone fighting X can use anti-X!)
            // LancNeg + b25_ay mock York/White Rose/Edward -> anti-vlandia
            // YorkNeg + b25_al mock Lancaster/Red Rose/Henry -> anti-sturgia
            _antiFactionPools["vlandia"] = new LruShufflePool(LancNeg.Concat(Range("b25_ay_", 1, 50)).ToArray(), _rng, GlobalClipLastUse);
            _antiFactionPools["sturgia"] = new LruShufflePool(YorkNeg.Concat(Range("b25_al_", 1, 50)).ToArray(), _rng, GlobalClipLastUse);
            _antiFactionPools["khuzait"] = new LruShufflePool(Range("b12_bv_anti_scot_", 1, 60), _rng, GlobalClipLastUse);
            _antiFactionPools["battania"] = new LruShufflePool(Range("b12_bv_anti_isles_", 1, 50), _rng, GlobalClipLastUse);
            _antiFactionPools["welsh"] = new LruShufflePool(Range("b13_bv_anti_welsh_", 1, 50), _rng, GlobalClipLastUse);
            _antiFactionPools["merc"] = new LruShufflePool(Range("b13_bv_anti_merc_", 1, 60), _rng, GlobalClipLastUse);
            _antiFactionPools["outlaw"] = new LruShufflePool(Range("b13_bv_anti_outlaw_", 1, 60), _rng, GlobalClipLastUse);

            // Module B pools (Batches 14-18): Rank, Weather/Night, Wounded, Last Stand, Cross-Unit Calls, Aftermath
            _levyPool = new LruShufflePool(Range("b14_bv_levy_", 1, 100), _rng, GlobalClipLastUse);
            _elitePool = new LruShufflePool(Range("b15_bv_elite_", 1, 100), _rng, GlobalClipLastUse);
            _wxColdPool = new LruShufflePool(Range("b16_bv_wx_cold_", 1, 30), _rng, GlobalClipLastUse);
            _wxMudPool = new LruShufflePool(Range("b16_bv_wx_mud_", 1, 40), _rng, GlobalClipLastUse);
            _wxNightPool = new LruShufflePool(Range("b16_bv_wx_night_", 1, 30), _rng, GlobalClipLastUse);
            _woundedPool = new LruShufflePool(Range("b17_wnd_", 1, 50), _rng, GlobalClipLastUse);
            _lastStandPool = new LruShufflePool(Range("b17_lst_", 1, 50), _rng, GlobalClipLastUse);
            _callInfArcPool = new LruShufflePool(Range("b18_ia_", 1, 30), _rng, GlobalClipLastUse);
            _callArcInfPool = new LruShufflePool(Range("b18_ai_", 1, 30), _rng, GlobalClipLastUse);
            _callCavInfPool = new LruShufflePool(Range("b18_ci_", 1, 20), _rng, GlobalClipLastUse);
            _aftermathPool = new LruShufflePool(Range("b18_aft_", 1, 40), _rng, GlobalClipLastUse);

            // Wave D pools (batches D1, D7-D11, D13, D15-D17)
            _antiCavPool = new LruShufflePool(Grid("d1_acav_", 1, 6, 1, 10), _rng, GlobalClipLastUse);
            _flankedPool = new LruShufflePool(Grid("d7_flkd_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _flankingPool = new LruShufflePool(Grid("d7_flkg_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _underVolleyPool = new LruShufflePool(Grid("d8_uvol_", 1, 5, 1, 10), _rng, GlobalClipLastUse);
            _cmdDownPosPool = new LruShufflePool(Grid("d9_cmdp_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _cmdDownNegPool = new LruShufflePool(Grid("d9_cmdn_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _dismountPool = new LruShufflePool(Grid("d10_dism_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _reformPool = new LruShufflePool(Grid("d11_ref_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _highGroundPool = new LruShufflePool(Grid("d13_hg_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _riverPool = new LruShufflePool(Grid("d13_riv_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _heavyMeleePool = new LruShufflePool(Grid("d15_hvy_", 1, 10, 1, 10), _rng, GlobalClipLastUse);
            _dyingPool = new LruShufflePool(Grid("d16_die_", 1, 6, 1, 10), _rng, GlobalClipLastUse);
            _sgeBreachAtk = new LruShufflePool(Grid("d2_brka_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _sgeBreachDef = new LruShufflePool(Grid("d2_brkd_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _sgeBombAtk = new LruShufflePool(Grid("d3_bmba_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _sgeBombDef = new LruShufflePool(Grid("d3_bmbd_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _sgeLadAtk = new LruShufflePool(Grid("d4_lada_", 1, 3, 1, 10).Concat(Range("b9_bv_sge_lad_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _sgeLadDef = new LruShufflePool(Grid("d4_ladd_", 1, 3, 1, 10), _rng, GlobalClipLastUse);
            _sgeKeepDef = new LruShufflePool(Grid("d5_keep_", 1, 6, 1, 10), _rng, GlobalClipLastUse);
            _sgeSallyDef = new LruShufflePool(Grid("d6_sally_", 1, 4, 1, 10), _rng, GlobalClipLastUse);
            _sgeGenAtk = new LruShufflePool(Grid("d12_satk_", 1, 9, 1, 10).Concat(Range("b21_atk_", 1, 50)).ToArray(), _rng, GlobalClipLastUse);
            _sgeGenDef = new LruShufflePool(Grid("d12_sdef_", 1, 9, 1, 10).Concat(Range("b21_def_", 1, 50)).ToArray(), _rng, GlobalClipLastUse);
            _navalPool = new LruShufflePool(
                Range("n1_nav_sail_", 1, 40)
                .Concat(Range("n2_nav_brd_", 1, 60))
                .Concat(Range("n3_nav_hull_", 1, 50))
                .Concat(Range("n4_nav_vol_", 1, 40)).ToArray(), _rng, GlobalClipLastUse);
            _navSailPool = new LruShufflePool(Range("n1_nav_sail_", 1, 40), _rng, GlobalClipLastUse);
            _navBoardPool = new LruShufflePool(Range("n2_nav_brd_", 1, 60), _rng, GlobalClipLastUse);
            _navHullPool = new LruShufflePool(Range("n3_nav_hull_", 1, 50), _rng, GlobalClipLastUse);
            _navVolleyPool = new LruShufflePool(Range("n4_nav_vol_", 1, 40), _rng, GlobalClipLastUse);
            _mercFrPool = new LruShufflePool(Range("m1_fr_", 1, 50), _rng, GlobalClipLastUse);
            _mercSwPool = new LruShufflePool(Range("m2_sw_", 1, 45), _rng, GlobalClipLastUse);
            _mercHnPool = new LruShufflePool(Range("m3_hn_", 1, 25), _rng, GlobalClipLastUse);
            _mercIrPool = new LruShufflePool(Range("m3_ir_", 1, 20), _rng, GlobalClipLastUse);
            _rumorPool = new LruShufflePool(Range("c5_rum_", 1, 120), _rng, GlobalClipLastUse);
            _regionalPool = new LruShufflePool(Range("c6_reg_", 1, 100), _rng, GlobalClipLastUse);
            _comradeDownPool = new LruShufflePool(Grid("d17_down_", 1, 5, 1, 10), _rng, GlobalClipLastUse);

            // Batch C1-C3: Great Houses (Clan) pools (linear O(N) scaling)
            var nevillePos = new LruShufflePool(
                Range("c1_neville_pos_01_", 1, 10)
                .Concat(Range("c1_neville_pos_02_", 1, 10))
                .Concat(Range("c1_neville_pos_03_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            var nevilleAnti = new LruShufflePool(
                Range("c1_anti_neville_01_", 1, 10)
                .Concat(Range("c1_anti_neville_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            foreach (var cid in new[] { "clan_neville_of_middleham", "clan_neville_of_bergavenny", "clan_neville_of_raby" })
            {
                _clanPosPools[cid] = nevillePos;
                _antiClanPools[cid] = nevilleAnti;
            }

            _clanPosPools["clan_percy"] = new LruShufflePool(
                Range("c1_percy_pos_01_", 1, 10)
                .Concat(Range("c1_percy_pos_02_", 1, 10))
                .Concat(Range("c1_percy_pos_03_", 1, 5)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_percy"] = new LruShufflePool(
                Range("c1_anti_percy_01_", 1, 10)
                .Concat(Range("c1_anti_percy_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_stanley"] = new LruShufflePool(
                Range("c1_stanley_pos_01_", 1, 10)
                .Concat(Range("c1_stanley_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_stanley"] = new LruShufflePool(
                Range("c1_anti_stanley_01_", 1, 10)
                .Concat(Range("c1_anti_stanley_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_clifford"] = new LruShufflePool(
                Range("c1_clifford_pos_01_", 1, 10)
                .Concat(Range("c1_clifford_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_clifford"] = new LruShufflePool(
                Range("c1_anti_clifford_01_", 1, 10)
                .Concat(Range("c1_anti_clifford_02_", 1, 5))
                .Concat(Grid("d14_clan_", 12, 12, 6, 10)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_beaufort"] = new LruShufflePool(
                Range("c2_beaufort_pos_01_", 1, 10)
                .Concat(Range("c2_beaufort_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_beaufort"] = new LruShufflePool(
                Range("c2_anti_beaufort_01_", 1, 10)
                .Concat(Range("c2_anti_beaufort_02_", 1, 5))
                .Concat(Grid("d14_clan_", 13, 13, 1, 5)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_tudor"] = new LruShufflePool(
                Range("c2_tudor_pos_01_", 1, 10)
                .Concat(Range("c2_tudor_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_tudor"] = new LruShufflePool(
                Range("c2_anti_tudor_01_", 1, 10)
                .Concat(Range("c2_anti_tudor_02_", 1, 5))
                .Concat(Grid("d14_clan_", 13, 13, 6, 10)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_howard"] = new LruShufflePool(
                Range("c2_howard_pos_01_", 1, 10)
                .Concat(Range("c2_howard_pos_02_", 1, 10))
                .Concat(Grid("d14_clan_", 6, 6, 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_howard"] = new LruShufflePool(
                Range("c2_anti_howard_01_", 1, 10)
                .Concat(Grid("d14_clan_", 7, 7, 1, 10))
                .Concat(Grid("d14_clan_", 11, 11, 1, 5)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_woodville"] = new LruShufflePool(
                Range("c2_woodville_pos_01_", 1, 10)
                .Concat(Range("c2_woodville_pos_02_", 1, 5)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_woodville"] = new LruShufflePool(
                Range("c2_anti_woodville_01_", 1, 10)
                .Concat(Range("c2_anti_woodville_02_", 1, 5))
                .Concat(Grid("d14_clan_", 14, 14, 1, 5)).ToArray(), _rng, GlobalClipLastUse);

            _clanPosPools["clan_de_vere"] = new LruShufflePool(
                Range("c2_de_vere_pos_01_", 1, 10)
                .Concat(Grid("d14_clan_", 1, 1, 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_de_vere"] = new LruShufflePool(
                Grid("d14_clan_", 2, 3, 1, 10), _rng, GlobalClipLastUse);

            _clanPosPools["clan_stewart"] = new LruShufflePool(
                Range("c3_stewart_pos_01_", 1, 10)
                .Concat(Range("c3_stewart_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_stewart"] = new LruShufflePool(
                Range("c3_anti_stewart_01_", 1, 10)
                .Concat(Range("c3_anti_stewart_02_", 1, 5))
                .Concat(Grid("d14_clan_", 14, 14, 6, 10)).ToArray(), _rng, GlobalClipLastUse);

            var douglasPos = new LruShufflePool(
                Range("c3_douglas_pos_01_", 1, 10)
                .Concat(Range("c3_douglas_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            var douglasAnti = new LruShufflePool(
                Range("c3_anti_douglas_01_", 1, 10)
                .Concat(Grid("d14_clan_", 10, 10, 1, 10))
                .Concat(Grid("d14_clan_", 12, 12, 1, 5)).ToArray(), _rng, GlobalClipLastUse);
            foreach (var cid in new[] { "clan_douglas_angus", "clan_douglas_lochleven" })
            {
                _clanPosPools[cid] = douglasPos;
                _antiClanPools[cid] = douglasAnti;
            }

            _clanPosPools["clan_campbell"] = new LruShufflePool(
                Range("c3_campbell_pos_01_", 1, 10)
                .Concat(Grid("d14_clan_", 4, 4, 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiClanPools["clan_campbell"] = new LruShufflePool(
                Range("c3_campbell_pos_02_anti_", 1, 10)
                .Concat(Grid("d14_clan_", 5, 5, 1, 10)).ToArray(), _rng, GlobalClipLastUse);

            var macPos = new LruShufflePool(
                Range("c3_macdonald_pos_01_", 1, 10)
                .Concat(Range("c3_macdonald_pos_02_", 1, 5))
                .Concat(Grid("d14_clan_", 8, 8, 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            var macAnti = new LruShufflePool(
                Range("c3_anti_macdonald_01_", 1, 10)
                .Concat(Grid("d14_clan_", 9, 9, 1, 10))
                .Concat(Grid("d14_clan_", 11, 11, 6, 10)).ToArray(), _rng, GlobalClipLastUse);
            foreach (var cid in new[] { "clan_macdonald_isles", "clan_macdonald_sleat", "clan_clanranald", "clan_keppoch" })
            {
                _clanPosPools[cid] = macPos;
                _antiClanPools[cid] = macAnti;
            }

            // Batch C4: Crown presence proximity pools (15m radius)
            _crownEdwardPosPool = new LruShufflePool(
                Range("c4_crown_edward_pos_01_", 1, 10)
                .Concat(Range("c4_crown_edward_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiCrownEdwardPool = new LruShufflePool(
                Range("c4_anti_crown_edward_01_", 1, 10)
                .Concat(Range("c4_anti_crown_edward_02_", 1, 5)).ToArray(), _rng, GlobalClipLastUse);
            _crownHenryPosPool = new LruShufflePool(
                Range("c4_crown_henry_pos_01_", 1, 10)
                .Concat(Range("c4_crown_henry_pos_02_", 1, 10)).ToArray(), _rng, GlobalClipLastUse);
            _antiCrownHenryPool = new LruShufflePool(
                Range("c4_anti_crown_henry_01_", 1, 10)
                .Concat(Range("c4_anti_crown_henry_02_", 1, 5)).ToArray(), _rng, GlobalClipLastUse);
            _greatNobleHerePool = new LruShufflePool(
                Range("c4_great_noble_here_01_", 1, 10)
                .Concat(Range("c4_great_noble_here_02_", 1, 5)).ToArray(), _rng, GlobalClipLastUse);
            _antiGreatNoblePool = new LruShufflePool(
                Range("c4_anti_great_noble_01_", 1, 10)
                .Concat(Range("c4_anti_great_noble_02_", 1, 5)).ToArray(), _rng, GlobalClipLastUse);
        }

        private string TryPickCrownProximityClip(Agent speaker, HashSet<string> waveUsed)
        {
            if (speaker == null || !speaker.IsActive() || Mission?.Agents == null || speaker.Team == null)
                return null;
            try
            {
                const float maxDistSq = 15.0f * 15.0f;
                var spPos = speaker.Position;
                var agents = Mission.Agents;
                string nobleFallback = null;
                for (int i = 0; i < agents.Count; i++)
                {
                    Agent a = agents[i];
                    if (a == null || !a.IsActive() || a == speaker || a.Team == null)
                        continue;
                    if (!(a.Character is TaleWorlds.CampaignSystem.CharacterObject co) || co.HeroObject == null)
                        continue;
                    var hero = co.HeroObject;
                    var clan = hero.Clan;
                    if (clan == null)
                        continue;
                    if (a.Position.DistanceSquared(spPos) > maxDistSq)
                        continue;

                    bool isFriendly = a.Team == speaker.Team || a.Team.IsFriendOf(speaker.Team);
                    var kingdom = clan.Kingdom;
                    if (kingdom != null && kingdom.Leader == hero)
                    {
                        string kId = kingdom.StringId;
                        if (string.Equals(kId, "vlandia", StringComparison.OrdinalIgnoreCase))
                            return (isFriendly ? _crownEdwardPosPool : _antiCrownEdwardPool).Next(ref _globalPlayCounter, waveUsed);
                        if (string.Equals(kId, "sturgia", StringComparison.OrdinalIgnoreCase))
                            return (isFriendly ? _crownHenryPosPool : _antiCrownHenryPool).Next(ref _globalPlayCounter, waveUsed);
                    }

                    if (nobleFallback == null && clan.Tier >= 4)
                    {
                        nobleFallback = (isFriendly ? _greatNobleHerePool : _antiGreatNoblePool).Next(ref _globalPlayCounter, waveUsed);
                    }
                }
                return nobleFallback;
            }
            catch
            {
            }
            return null;
        }

        private string TryPickWeatherClip(HashSet<string> waveUsed)
        {
            try
            {
                if (Mission?.Scene == null)
                    return null;
                float tod = Mission.Scene.TimeOfDay;
                if (tod < 5.5f || tod > 20.0f)
                    return _wxNightPool.Next(ref _globalPlayCounter, waveUsed);

                string sceneName = Mission.SceneName ?? string.Empty;
                if (sceneName.IndexOf("snow", StringComparison.OrdinalIgnoreCase) >= 0
                    || sceneName.IndexOf("winter", StringComparison.OrdinalIgnoreCase) >= 0)
                    return _wxColdPool.Next(ref _globalPlayCounter, waveUsed);

                float rain = Mission.Scene.GetRainDensity();
                if (rain > 0.25f)
                    return _wxMudPool.Next(ref _globalPlayCounter, waveUsed);

                // Campaign winter fallback (matches snowy War of the Roses battles)
                var season = TaleWorlds.CampaignSystem.CampaignTime.Now.GetSeasonOfYear;
                if (season == TaleWorlds.CampaignSystem.CampaignTime.Seasons.Winter)
                    return _wxColdPool.Next(ref _globalPlayCounter, waveUsed);
                if (season == TaleWorlds.CampaignSystem.CampaignTime.Seasons.Autumn)
                    return _rng.NextDouble() < 0.5 ? _wxMudPool.Next(ref _globalPlayCounter, waveUsed) : null;
            }
            catch
            {
            }
            return null;
        }

        private bool IsTeamOutnumbered(Team team)
        {
            if (team == null || Mission?.Teams == null)
                return false;
            try
            {
                int own = 0;
                int opp = 0;
                for (int i = 0; i < Mission.Teams.Count; i++)
                {
                    Team t = Mission.Teams[i];
                    if (t == null || t.ActiveAgents == null) continue;
                    if (t == team || t.IsFriendOf(team)) own += t.ActiveAgents.Count;
                    else opp += t.ActiveAgents.Count;
                }
                return own > 0 && opp > 0 && own < opp * 0.60f;
            }
            catch
            {
                return false;
            }
        }

        private string TryPickContextClip(Agent speaker, bool drastic, HashSet<string> waveUsed)
        {
            if (speaker == null)
                return null;

            // 1. Wounded soldier — critical (<15%) heavily boosted, wounded (<=35%) normal priority
            if (speaker.HealthLimit > 0f)
            {
                float hpRatio = speaker.Health / speaker.HealthLimit;
                if (hpRatio <= 0.15f && _rng.NextDouble() < 0.85)
                    return _woundedPool.Next(ref _globalPlayCounter, waveUsed);
                if (hpRatio <= 0.35f && _rng.NextDouble() < 0.45)
                    return _woundedPool.Next(ref _globalPlayCounter, waveUsed);
            }

            // 1b. Heavy melee visceral screams during drastic combat
            if (drastic && _rng.NextDouble() < 0.35)
                return _heavyMeleePool.Next(ref _globalPlayCounter, waveUsed);

            // 1c. P0: Real arrow volley sliding window (works in BOTH sieges AND field battles!)
            float now = Mission != null ? Mission.CurrentTime : 0f;
            if (IsUnderVolley(now) && _rng.NextDouble() < 0.50)
                return _underVolleyPool.Next(ref _globalPlayCounter, waveUsed);

            // 1d. P0: Active anti-cavalry alert when enemy cavalry charges close to infantry
            if (!Mission.IsSiegeBattle && !speaker.HasMount && now - _lastAntiCavAlertTime >= 15.0f
                && IsEnemyCavChargingNear(speaker, 35f))
            {
                _lastAntiCavAlertTime = now;
                return _antiCavPool.Next(ref _globalPlayCounter, waveUsed);
            }

            // 1e. Tactical flavor: flanked / flanking / verified terrain (NO blind high-ground/river guesses)
            if (!Mission.IsSiegeBattle && _rng.NextDouble() < 0.14)
            {
                double tr = _rng.NextDouble();
                if (tr < 0.35) return _flankedPool.Next(ref _globalPlayCounter, waveUsed);
                if (tr < 0.70) return _flankingPool.Next(ref _globalPlayCounter, waveUsed);
                if (tr < 0.85 && IsOnHighGround(speaker)) return _highGroundPool.Next(ref _globalPlayCounter, waveUsed);
                if (IsRiverScene()) return _riverPool.Next(ref _globalPlayCounter, waveUsed);
            }

            // 0. Naval battle lines (War Sails / sea battles) — staged by phase/proximity
            if (IsNavalBattle() && _rng.NextDouble() < 0.70)
            {
                if (IsUnderVolley(now)) return _navVolleyPool.Next(ref _globalPlayCounter, waveUsed);
                if (drastic) return (_rng.NextDouble() < 0.65 ? _navBoardPool : _navHullPool).Next(ref _globalPlayCounter, waveUsed);
                if (now < 75f) return _navSailPool.Next(ref _globalPlayCounter, waveUsed);
                return _navalPool.Next(ref _globalPlayCounter, waveUsed);
            }

            // 2. Heavily outnumbered / desperate last stand — always relevant
            if (IsTeamOutnumbered(speaker.Team) && _rng.NextDouble() < (drastic ? 0.40 : 0.25))
                return _lastStandPool.Next(ref _globalPlayCounter, waveUsed);

            // 3. Weather / cold / mud / night — ONLY when marching / not in drastic melee!
            if (!drastic && _rng.NextDouble() < 0.30)
            {
                string wx = TryPickWeatherClip(waveUsed);
                if (wx != null) return wx;
            }

            // 4. Cross-unit tactical calls — always relevant (skip cavalry calls in sieges)
            if (_rng.NextDouble() < (drastic ? 0.22 : 0.16))
            {
                if (speaker.HasMount)
                {
                    if (!Mission.IsSiegeBattle)
                        return _callCavInfPool.Next(ref _globalPlayCounter, waveUsed);
                }
                else if (speaker.Character != null && speaker.Character.IsRanged)
                    return _callArcInfPool.Next(ref _globalPlayCounter, waveUsed);
                else
                    return _callInfArcPool.Next(ref _globalPlayCounter, waveUsed);
            }

            // 5. Troop Rank: T1-T2 nervous levies vs T5-T6 disciplined elites (higher weight before heavy melee)
            if (speaker.Character is TaleWorlds.CampaignSystem.CharacterObject co)
            {
                double rankChance = drastic ? 0.20 : 0.40;
                if (co.Tier <= 2 && _rng.NextDouble() < rankChance)
                    return _levyPool.Next(ref _globalPlayCounter, waveUsed);
                if (co.Tier >= 5 && _rng.NextDouble() < rankChance)
                    return _elitePool.Next(ref _globalPlayCounter, waveUsed);
            }

            return null;
        }

        private bool IsNavalBattle()
        {
            string s = Mission?.SceneName;
            if (string.IsNullOrEmpty(s))
                return false;
            return s.IndexOf("naval", StringComparison.OrdinalIgnoreCase) >= 0
                || s.IndexOf("sea_battle", StringComparison.OrdinalIgnoreCase) >= 0
                || s.IndexOf("ship", StringComparison.OrdinalIgnoreCase) >= 0
                || s.IndexOf("ocean", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsUnderVolley(float now)
        {
            while (_recentMissileHits.Count > 0 && now - _recentMissileHits[0] > 4.0f)
                _recentMissileHits.RemoveAt(0);
            return _recentMissileHits.Count >= 3;
        }

        private bool IsEnemyCavChargingNear(Agent speaker, float maxDist)
        {
            if (Mission?.Agents == null || speaker?.Team == null)
                return false;
            float maxDistSq = maxDist * maxDist;
            Vec3 pos = speaker.Position;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || !a.HasMount)
                    continue;
                if (a.Team == null || !a.Team.IsEnemyOf(speaker.Team))
                    continue;
                if (a.Velocity.LengthSquared >= 36f && a.Position.DistanceSquared(pos) <= maxDistSq)
                    return true;
            }
            return false;
        }

        private bool IsOnHighGround(Agent speaker)
        {
            if (Mission?.Agents == null || speaker?.Team == null)
                return false;
            float sumZ = 0f;
            int cnt = 0;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count && cnt < 24; i += 4)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.Team == null)
                    continue;
                if (!a.Team.IsEnemyOf(speaker.Team))
                    continue;
                sumZ += a.Position.z;
                cnt++;
            }
            return cnt >= 4 && (speaker.Position.z - (sumZ / cnt)) >= 4.0f;
        }

        private bool IsRiverScene()
        {
            if (!_riverSceneChecked)
            {
                _riverSceneChecked = true;
                string s = Mission?.SceneName ?? string.Empty;
                _isRiverSceneCached = s.IndexOf("river", StringComparison.OrdinalIgnoreCase) >= 0
                    || s.IndexOf("bridge", StringComparison.OrdinalIgnoreCase) >= 0
                    || s.IndexOf("ford", StringComparison.OrdinalIgnoreCase) >= 0
                    || s.IndexOf("crossing", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return _isRiverSceneCached;
        }

        private float GetDefenderSurvivalRatio()
        {
            if (Mission == null)
                return 1f;
            int defAlive = 0, atkAlive = 0;
            var agents = Mission.Agents;
            if (agents == null)
                return 1f;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.Team == null)
                    continue;
                if (a.Team.Side == BattleSideEnum.Defender) defAlive++;
                else if (a.Team.Side == BattleSideEnum.Attacker) atkAlive++;
            }
            int total = defAlive + atkAlive;
            if (total < 10) return 1f;
            return (float)defAlive / total;
        }

        private void PollSiegeEvents(float now)
        {
            if (Mission == null || !Mission.IsSiegeBattle || Mission.ActiveMissionObjects == null)
                return;

            try
            {
                foreach (var obj in Mission.ActiveMissionObjects)
                {
                    if (obj is SiegeLadder ladder)
                    {
                        int key = ladder.Id.Id;
                        bool onWall = ladder.State == SiegeLadder.LadderState.OnWall
                            || ladder.State == SiegeLadder.LadderState.BeingRaisedStopped;
                        if (onWall && _laddersOnWall.Add(key))
                        {
                            _ladderEventUntil = now + 20.0f;
                            Vec3 lp = ladder.GameEntity != null ? ladder.GameEntity.GlobalPosition : Vec3.Zero;
                            Agent defSp = FindNearestTeamAgent(BattleSideEnum.Defender, lp, 35f);
                            Agent atkSp = FindNearestTeamAgent(BattleSideEnum.Attacker, lp, 35f);
                            if (defSp != null) Schedule(0.2f, _sgeLadDef.Next(ref _globalPlayCounter, null), defSp);
                            if (atkSp != null) Schedule(0.9f, _sgeLadAtk.Next(ref _globalPlayCounter, null), atkSp);
                            HeroVoicePlayer.Log($"Siege event P0: ladder reached wall (id={key})");
                        }
                    }
                    else if (obj is CastleGate gate)
                    {
                        int key = gate.Id.Id;
                        if (gate.IsDestroyed && _brokenGates.Add(key))
                        {
                            _breachEventUntil = now + 20.0f;
                            Vec3 gp = gate.GameEntity != null ? gate.GameEntity.GlobalPosition : Vec3.Zero;
                            Agent atkSp = FindNearestTeamAgent(BattleSideEnum.Attacker, gp, 45f);
                            Agent defSp = FindNearestTeamAgent(BattleSideEnum.Defender, gp, 45f);
                            if (atkSp != null) Schedule(0.2f, _sgeBreachAtk.Next(ref _globalPlayCounter, null), atkSp);
                            if (defSp != null) Schedule(1.0f, _sgeBreachDef.Next(ref _globalPlayCounter, null), defSp);
                            HeroVoicePlayer.Log($"Siege event P0: gate destroyed (id={key})");
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private Agent FindNearestTeamAgent(BattleSideEnum side, Vec3 pos, float maxDist)
        {
            if (Mission?.Agents == null)
                return null;
            float bestSq = maxDist * maxDist;
            Agent best = null;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent || a.Team == null || a.Team.Side != side)
                    continue;
                if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                    continue;
                float dSq = a.Position.DistanceSquared(pos);
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = a;
                }
            }
            return best;
        }

        public override void OnMissileCollisionReaction(Mission.MissileCollisionReaction collisionReaction, Agent attackerAgent, Agent attachedAgent, sbyte attachedBoneIndex)
        {
            base.OnMissileCollisionReaction(collisionReaction, attackerAgent, attachedAgent, attachedBoneIndex);
            try
            {
                if (!IsRealCombatBattle())
                    return;
                if (collisionReaction == Mission.MissileCollisionReaction.Stick
                    || collisionReaction == Mission.MissileCollisionReaction.BecomeInvisible)
                {
                    float now = Mission.CurrentTime;
                    _recentMissileHits.Add(now);
                    while (_recentMissileHits.Count > 24)
                        _recentMissileHits.RemoveAt(0);
                }
            }
            catch
            {
            }
        }

        private string PickSiegeClip(Agent speaker, HashSet<string> waveUsed)
        {
            bool isDef = speaker?.Team != null && speaker.Team.Side == BattleSideEnum.Defender;
            float now = Mission != null ? Mission.CurrentTime : 0f;

            // P0: Active arrow volley raining on walls/battlements
            if (IsUnderVolley(now) && _rng.NextDouble() < 0.55)
                return _underVolleyPool.Next(ref _globalPlayCounter, waveUsed);

            // P0: Ladder just reached the wall
            if (now < _ladderEventUntil && _rng.NextDouble() < 0.55)
                return (isDef ? _sgeLadDef : _sgeLadAtk).Next(ref _globalPlayCounter, waveUsed);

            // P0: Gate/wall breach just happened
            if (now < _breachEventUntil && _rng.NextDouble() < 0.55)
                return (isDef ? _sgeBreachDef : _sgeBreachAtk).Next(ref _globalPlayCounter, waveUsed);

            // P1: Defender keep last stand ONLY when outnumbered/late siege (< 35% of active troops)
            if (isDef && GetDefenderSurvivalRatio() < 0.35f && _rng.NextDouble() < 0.35)
                return _sgeKeepDef.Next(ref _globalPlayCounter, waveUsed);

            // P1: Early bombardment phase
            if (now < 90f && _rng.NextDouble() < 0.40)
                return (isDef ? _sgeBombDef : _sgeBombAtk).Next(ref _globalPlayCounter, waveUsed);

            // P1: Clean siege assault/defense chatter (no random sally/keep spam on full-health walls!)
            return (isDef ? _sgeGenDef : _sgeGenAtk).Next(ref _globalPlayCounter, waveUsed);
        }

        private string TryPickFactionClip(Agent speaker, bool wantNegative, HashSet<string> waveUsed)
        {
            if (speaker == null)
                return null;

            try
            {
                string id = speaker.Character?.StringId ?? string.Empty;
                string name = speaker.Name ?? string.Empty;

                // Foreign mercenary accent/language overrides (Wave M)
                if ((id.IndexOf("swiss", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("swiss", StringComparison.OrdinalIgnoreCase) >= 0) && _rng.NextDouble() < 0.65)
                    return _mercSwPool.Next(ref _globalPlayCounter, waveUsed);
                if ((id.IndexOf("hanse", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("hanse", StringComparison.OrdinalIgnoreCase) >= 0) && _rng.NextDouble() < 0.65)
                    return _mercHnPool.Next(ref _globalPlayCounter, waveUsed);
                if ((id.IndexOf("hiberno", StringComparison.OrdinalIgnoreCase) >= 0
                    || id.IndexOf("irish", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("irish", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("hiberno", StringComparison.OrdinalIgnoreCase) >= 0) && _rng.NextDouble() < 0.65)
                    return _mercIrPool.Next(ref _globalPlayCounter, waveUsed);
                if ((id.IndexOf("routier", StringComparison.OrdinalIgnoreCase) >= 0
                    || id.IndexOf("western_mercenary", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("routier", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("french", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("burgund", StringComparison.OrdinalIgnoreCase) >= 0) && _rng.NextDouble() < 0.65)
                    return _mercFrPool.Next(ref _globalPlayCounter, waveUsed);

                // Occasional Wars of the Roses rumors / regional flavor (Wave C5/C6)
                double rFlavor = _rng.NextDouble();
                if (rFlavor < 0.08)
                    return _rumorPool.Next(ref _globalPlayCounter, waveUsed);
                if (rFlavor < 0.13)
                    return _regionalPool.Next(ref _globalPlayCounter, waveUsed);

                string speakerKey = null;
                if (id.IndexOf("welsh", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("welsh", StringComparison.OrdinalIgnoreCase) >= 0)
                    speakerKey = "welsh";
                else if (id.IndexOf("bandit", StringComparison.OrdinalIgnoreCase) >= 0
                    || id.IndexOf("looter", StringComparison.OrdinalIgnoreCase) >= 0
                    || id.IndexOf("raider", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("bandit", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("outlaw", StringComparison.OrdinalIgnoreCase) >= 0)
                    speakerKey = "outlaw";
                else if (id.IndexOf("merc", StringComparison.OrdinalIgnoreCase) >= 0
                    || id.IndexOf("routier", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("routier", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("french", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("burgund", StringComparison.OrdinalIgnoreCase) >= 0)
                    speakerKey = "merc";

                string enemyKey = null;
                string speakerClanId = null;
                string enemyClanId = null;
                var mapEvent = TaleWorlds.CampaignSystem.MapEvents.MapEvent.PlayerMapEvent;
                if (speaker.Team?.TeamIndex >= 0 && mapEvent != null)
                {
                    var side = speaker.Team.Side;
                    var oppSide = side == BattleSideEnum.Attacker ? BattleSideEnum.Defender : BattleSideEnum.Attacker;
                    var ownLeader = mapEvent.GetLeaderParty(side);
                    var oppLeader = mapEvent.GetLeaderParty(oppSide);
                    speakerClanId = ownLeader?.LeaderHero?.Clan?.StringId;
                    enemyClanId = oppLeader?.LeaderHero?.Clan?.StringId;
                    if (speakerKey == null)
                        speakerKey = ownLeader?.MapFaction?.StringId;
                    var oppFaction = oppLeader?.MapFaction;
                    enemyKey = oppFaction?.StringId;
                    if (oppFaction != null && oppFaction.IsBanditFaction)
                        enemyKey = "outlaw";
                    else if (!string.IsNullOrEmpty(enemyKey) && (enemyKey.IndexOf("forest_people", StringComparison.OrdinalIgnoreCase) >= 0
                        || enemyKey.IndexOf("company_of_the_boar", StringComparison.OrdinalIgnoreCase) >= 0
                        || enemyKey.IndexOf("brotherhood_of_woods", StringComparison.OrdinalIgnoreCase) >= 0))
                        enemyKey = "merc";
                }

                // 0. If speaker is within 15m of Edward IV / Henry VI, prioritize Crown proximity lines!
                if (_rng.NextDouble() < 0.65)
                {
                    string crownClip = TryPickCrownProximityClip(speaker, waveUsed);
                    if (crownClip != null)
                        return crownClip;
                }

                // 1. Great House anti-clan taunt (e.g. "Which king today, Stanley?" / Percy vs Neville!)
                if (wantNegative && !string.IsNullOrEmpty(enemyClanId)
                    && _antiClanPools.TryGetValue(enemyClanId, out var antiClanPool)
                    && _rng.NextDouble() < 0.55)
                {
                    return antiClanPool.Next(ref _globalPlayCounter, waveUsed);
                }

                // 2. Anti-faction taunt
                if (wantNegative && !string.IsNullOrEmpty(enemyKey)
                    && _antiFactionPools.TryGetValue(enemyKey, out var antiPool))
                {
                    return antiPool.Next(ref _globalPlayCounter, waveUsed);
                }

                // 3. Great House pride/rally cry
                if (!string.IsNullOrEmpty(speakerClanId)
                    && _clanPosPools.TryGetValue(speakerClanId, out var clanPosPool)
                    && _rng.NextDouble() < 0.50)
                {
                    return clanPosPool.Next(ref _globalPlayCounter, waveUsed);
                }

                // 4. Otherwise draw a pride/rally line for the speaker's own faction.
                if (!string.IsNullOrEmpty(speakerKey)
                    && _factionPosPools.TryGetValue(speakerKey, out var posPool))
                {
                    return posPool.Next(ref _globalPlayCounter, waveUsed);
                }
            }
            catch
            {
            }

            return null;
        }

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

        private bool IsBattleWon()
        {
            if (_victoryPlayed)
                return true;
            if (Mission?.MissionResult != null && Mission.MissionResult.BattleResolved && Mission.MissionResult.PlayerVictory)
                return true;
            return false;
        }

        public override void AfterStart()
        {
            base.AfterStart();
            if (!_diagLogged && IsRealCombatBattle())
            {
                _diagLogged = true;
                try
                {
                    int idCav = GetSoundId("bv_cav_ride_knights_v1");
                    int idB2 = GetSoundId("b2_bv_vic_01");
                    int idVol = GetSoundId("b2_bv_vol_01");
                    HeroVoicePlayer.Log($"AfterStart trooper sound check: bv_cav={idCav}, b2_vic={idB2}, b2_vol={idVol}");
                }
                catch (Exception ex)
                {
                    HeroVoicePlayer.Log("AfterStart trooper check error: " + ex.Message);
                }
            }
        }

        public override void OnDeploymentFinished()
        {
            base.OnDeploymentFinished();
            try
            {
                if (!IsRealCombatBattle())
                    return;

                EnsureOrderController();
                _lastSpokenByAgent.Clear();
                _nextWaveTime = Mission.CurrentTime + 5.5f;
                _nextRandomChatterTime = Mission.CurrentTime + 3.0f;

                TriggerFormationWave(Mission.CurrentTime, forceInitial: true);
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
                if (!IsRealCombatBattle())
                    return;

                float now = Mission.CurrentTime;
                EnsureOrderController();
                MovingVoiceTracker.Tick(Mission);
                ProcessPending(now);

                if (Mission.IsSiegeBattle && now >= _nextSiegePollTime)
                {
                    _nextSiegePollTime = now + 1.5f;
                    PollSiegeEvents(now);
                }

                if (now >= _nextWaveTime)
                {
                    bool drastic = IsDrasticCombat(now);
                    float baseInterval = drastic
                        ? 3.5f + (float)(_rng.NextDouble() * 2.0)
                        : 6.0f + (float)(_rng.NextDouble() * 3.0);
                    float freqScale = BattlefieldVoicesSettings.ModFrequencyScale;
                    float scaledInterval = Math.Max(0.8f, baseInterval / Math.Max(0.10f, freqScale));
                    _nextWaveTime = now + scaledInterval;
                    TriggerFormationWave(now, forceInitial: false);
                }

                if (now >= _nextRandomChatterTime)
                {
                    _nextRandomChatterTime = now + 2.5f;
                    TriggerIndividualChatter(now);
                }

                // 'V' key (short tap = smart random, hold >= 0.22s = radial wheel) is now owned by VoiceWheelMissionView.
            }
            catch
            {
            }
        }

        internal bool IsCombatActive()
        {
            return IsRealCombatBattle();
        }

        internal void TriggerPlayerVoiceByIntent(string intent)
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive() || !IsRealCombatBattle())
                return;

            float now = Mission.CurrentTime;
            if (intent == "auto" && now - _lastPlayerManualShoutTime < 1.2f)
                return;
            _lastPlayerManualShoutTime = now;

            string clip = null;
            switch (intent)
            {
                case "rally":
                    clip = TryPickFactionClip(main, wantNegative: false, null) ?? _cryPool.Next(ref _globalPlayCounter, null);
                    break;
                case "charge":
                    clip = main.HasMount ? _cavPool.Next(ref _globalPlayCounter, null) : _chgPool.Next(ref _globalPlayCounter, null);
                    break;
                case "hold":
                    clip = (_rng.NextDouble() < 0.65 ? _holdPool : _stdPool).Next(ref _globalPlayCounter, null);
                    break;
                case "taunt":
                    clip = TryPickFactionClip(main, wantNegative: true, null) ?? _warnPool.Next(ref _globalPlayCounter, null);
                    break;
                case "warn":
                    if (Mission.IsSiegeBattle) clip = PickSiegeClip(main, null);
                    else if (IsUnderVolley(now)) clip = _underVolleyPool.Next(ref _globalPlayCounter, null);
                    else if (!main.HasMount && IsEnemyCavChargingNear(main, 40f)) clip = _antiCavPool.Next(ref _globalPlayCounter, null);
                    else clip = _warnPool.Next(ref _globalPlayCounter, null);
                    break;
                case "praise":
                    clip = TryPickCrownProximityClip(main, null) ?? _elitePool.Next(ref _globalPlayCounter, null);
                    break;
                case "rumour":
                    clip = (_rng.NextDouble() < 0.55 ? _rumorPool : _regionalPool).Next(ref _globalPlayCounter, null);
                    break;
                case "victory":
                    clip = (_rng.NextDouble() < 0.60 ? _vicPool : _aftermathPool).Next(ref _globalPlayCounter, null);
                    break;
                default:
                    TriggerPlayerManualShout(now);
                    return;
            }

            if (!string.IsNullOrEmpty(clip))
                PlayStem(clip, main);
        }

        private void TriggerPlayerManualShout(float now)
        {
            Agent main = Agent.Main;
            if (main == null || !main.IsActive())
                return;

            _lastPlayerManualShoutTime = now;
            bool won = IsBattleWon();
            bool drastic = IsDrasticCombat(now);
            string clip = null;

            if (won)
            {
                double wr = _rng.NextDouble();
                if (wr < 0.35) clip = _aftermathPool.Next(ref _globalPlayCounter, null);
                else if (wr < 0.70) clip = TryPickFactionClip(main, false, null);
                if (clip == null) clip = _vicPool.Next(ref _globalPlayCounter, null);
            }
            else if (Mission.IsSiegeBattle)
            {
                if (_rng.NextDouble() < 0.80)
                    clip = PickSiegeClip(main, null);
                else
                    clip = TryPickFactionClip(main, wantNegative: _rng.NextDouble() < (drastic ? 0.65 : 0.45), null)
                        ?? PickSiegeClip(main, null);
            }
            else if (!drastic && _rng.NextDouble() < 0.22)
            {
                clip = TryPickWeatherClip(null);
            }

            if (clip == null && _rng.NextDouble() < 0.65)
            {
                clip = TryPickFactionClip(main, wantNegative: _rng.NextDouble() < (drastic ? 0.65 : 0.45), null);
            }

            if (clip == null)
            {
                if (Mission.IsSiegeBattle && !won)
                    clip = PickSiegeClip(main, null);
                else if (main.HasMount)
                    clip = (_rng.NextDouble() < 0.65 ? _cavPool : _stdPool).Next(ref _globalPlayCounter, null);
                else
                    clip = (_rng.NextDouble() < 0.45 ? _chgPool : (_rng.NextDouble() < 0.65 ? _cryPool : _stdPool)).Next(ref _globalPlayCounter, null);
            }

            PlayStem(clip, main);
        }

        public override void OnAgentRemoved(
            Agent affectedAgent,
            Agent affectorAgent,
            AgentState agentState,
            KillingBlow blow)
        {
            try
            {
                if (!IsRealCombatBattle() || IsBattleWon())
                    return;

                float now = Mission.CurrentTime;
                if (affectedAgent != null && affectedAgent.IsHuman)
                {
                    _recentCasualties.Add(now);
                    while (_recentCasualties.Count > 0 && now - _recentCasualties[0] > 5.0f)
                        _recentCasualties.RemoveAt(0);
                    if (_recentCasualties.Count >= 4)
                        _drasticCombatUntil = now + 7.0f;

                    // 1. Hero/Commander down reaction (highest drama!)
                    bool isHeroDown = affectedAgent.Character is TaleWorlds.CampaignSystem.CharacterObject aco && aco.HeroObject != null;
                    if (isHeroDown && now - _lastHeroDownTime >= 6.0f && affectedAgent.Team != null)
                    {
                        _lastHeroDownTime = now;
                        Agent friend = FindNearbyAgent(affectedAgent, friendly: true, maxDist: 28f);
                        Agent enemy = FindNearbyAgent(affectedAgent, friendly: false, maxDist: 28f);
                        if (friend != null)
                            Schedule(0.25f, _cmdDownPosPool.Next(ref _globalPlayCounter, null), friend);
                        if (enemy != null)
                            Schedule(0.55f, _cmdDownNegPool.Next(ref _globalPlayCounter, null), enemy);
                    }
                    else
                    {
                        // 2. Dying soldier's own last breath/words (throttled)
                        if (!affectedAgent.IsMainAgent && now - _lastDyingShoutTime >= 4.5f)
                        {
                            double dieChance = Math.Min(0.85, 0.22 * BattlefieldVoicesSettings.ModFrequencyScale);
                            if (_rng.NextDouble() < dieChance)
                            {
                                _lastDyingShoutTime = now;
                                PlayStem(_dyingPool.Next(ref _globalPlayCounter, null), affectedAgent);
                            }
                        }

                        // 3. Nearby comrade witnessing the fall (throttled)
                        if (now - _lastComradeDownTime >= 7.0f && affectedAgent.Team != null)
                        {
                            double downChance = Math.Min(0.85, 0.20 * BattlefieldVoicesSettings.ModFrequencyScale);
                            if (_rng.NextDouble() < downChance)
                            {
                                Agent witness = FindNearbyAgent(affectedAgent, friendly: true, maxDist: 12f);
                                if (witness != null && !witness.IsMainAgent
                                    && !HeroVoicePlayer.IsEllieAgent(witness) && !HeroVoicePlayer.IsElizabethAgent(witness))
                                {
                                    _lastComradeDownTime = now;
                                    _lastSpokenByAgent[witness.Index] = now;
                                    Schedule(0.35f, _comradeDownPool.Next(ref _globalPlayCounter, null), witness);
                                }
                            }
                        }
                    }
                }

                if (affectorAgent == null || affectedAgent == null || !affectedAgent.IsHuman)
                    return;
                if (affectorAgent.IsMainAgent || HeroVoicePlayer.IsEllieAgent(affectorAgent) || HeroVoicePlayer.IsElizabethAgent(affectorAgent))
                    return;

                if (now - _lastKillShoutTime < 5.5f)
                    return;
                double killChance = Math.Min(0.95, 0.25 * BattlefieldVoicesSettings.ModFrequencyScale);
                if (_rng.NextDouble() > killChance)
                    return;
                if (_lastSpokenByAgent.TryGetValue(affectorAgent.Index, out float last) && now - last < PerAgentCooldown)
                    return;

                _lastKillShoutTime = now;
                _lastSpokenByAgent[affectorAgent.Index] = now;
                PlayStem(_killPool.Next(ref _globalPlayCounter, null), affectorAgent);
            }
            catch
            {
            }
        }

        private void TriggerIndividualChatter(float now)
        {
            if (Mission?.Agents == null || _pending.Count >= MaxPendingShouts)
                return;

            bool won = IsBattleWon();
            var agents = Mission.Agents;
            int triggered = 0;
            const int maxPerPass = 1;
            double perSoldierChance = Math.Min(0.02, 0.002 * BattlefieldVoicesSettings.ModFrequencyScale);

            int agentCount = agents.Count;
            if (agentCount == 0)
                return;
            int startIdx = _rng.Next(agentCount);

            for (int step = 0; step < agentCount && triggered < maxPerPass; step++)
            {
                if (_pending.Count >= MaxPendingShouts)
                    break;

                Agent a = agents[(startIdx + step) % agentCount];
                if (a == null || !a.IsActive() || !a.IsHuman || a.IsMainAgent || a.Team == null || a.Team.Side == BattleSideEnum.None)
                    continue;
                if (a.Character == null || a.Age < 16f)
                    continue;
                if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                    continue;
                if (won && a.Team.IsPlayerEnemy)
                    continue;
                if (_lastSpokenByAgent.TryGetValue(a.Index, out float last) && now - last < PerAgentCooldown)
                    continue;
                if (_rng.NextDouble() >= perSoldierChance)
                    continue;

                string clip;
                if (won)
                {
                    clip = _vicPool.Next(ref _globalPlayCounter, null);
                }
                else if (Mission.IsSiegeBattle)
                {
                    clip = _rng.NextDouble() < 0.80
                        ? PickSiegeClip(a, null)
                        : _cryPool.Next(ref _globalPlayCounter, null);
                }
                else if (a.HasMount)
                {
                    clip = (_rng.NextDouble() < 0.5 ? _cavPool : _cryPool).Next(ref _globalPlayCounter, null);
                }
                else if (a.Team.IsPlayerEnemy)
                {
                    clip = (_rng.NextDouble() < 0.35 ? _warnPool : _cryPool).Next(ref _globalPlayCounter, null);
                }
                else
                {
                    clip = (_rng.NextDouble() < 0.55 ? _cryPool : _chgPool).Next(ref _globalPlayCounter, null);
                }

                _lastSpokenByAgent[a.Index] = now;
                Schedule(0.05f + (float)(_rng.NextDouble() * 0.9), clip, a);
                triggered++;
            }
        }

        private bool IsDrasticCombat(float now)
        {
            return BattlefieldVoicesSettings.DynamicIntensityEnabled && !IsBattleWon() && now < _drasticCombatUntil;
        }

        private void TriggerFormationWave(float now, bool forceInitial)
        {
            if (Mission?.Teams == null)
                return;

            bool won = IsBattleWon();
            bool drastic = IsDrasticCombat(now);
            int maxWave = drastic ? 8 : MaxShoutsPerWave;
            double chance = drastic ? 0.85 : 0.65;
            _waveUsedClips.Clear();
            int waveQueued = 0;

            // Shuffle (team, formation) pairs so allied & enemy teams have an equal shot
            // instead of Mission.Teams[0] consuming the entire wave budget every time.
            var candidates = new List<Formation>(16);
            for (int ti = 0; ti < Mission.Teams.Count; ti++)
            {
                Team team = Mission.Teams[ti];
                if (team == null)
                    continue;
                if (won && team.IsPlayerEnemy)
                    continue;

                var formations = team.FormationsIncludingEmpty;
                if (formations == null)
                    continue;

                for (int fi = 0; fi < formations.Count; fi++)
                {
                    Formation f = formations[fi];
                    if (f != null && f.CountOfUnits >= 3)
                        candidates.Add(f);
                }
            }

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                Formation tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            for (int ci = 0; ci < candidates.Count; ci++)
            {
                Formation f = candidates[ci];
                Team team = f.Team;
                if (team == null)
                    continue;
                bool isEnemy = team.IsPlayerEnemy;

                if (waveQueued >= maxWave || _pending.Count >= MaxPendingShouts)
                    return;

                if (!forceInitial && _rng.NextDouble() > chance)
                    continue;

                var picked = PickDistinctAgentsInFormation(f, 1, now);
                if (picked.Count == 0)
                    continue;

                Agent speaker = picked[0];
                bool isMounted = speaker.HasMount;

                string clip = null;
                if (won)
                {
                    double wr = _rng.NextDouble();
                    if (wr < 0.40)
                        clip = _aftermathPool.Next(ref _globalPlayCounter, _waveUsedClips);
                    else if (wr < 0.72)
                        clip = TryPickFactionClip(speaker, _rng.NextDouble() < 0.30, _waveUsedClips);
                    if (clip == null) clip = _vicPool.Next(ref _globalPlayCounter, _waveUsedClips);
                }
                else if (forceInitial)
                {
                    if (isMounted) clip = _cavPool.Next(ref _globalPlayCounter, _waveUsedClips);
                    else
                    {
                        clip = _rng.NextDouble() < 0.50 ? TryPickFactionClip(speaker, wantNegative: false, _waveUsedClips) : null;
                        if (clip == null) clip = (_rng.NextDouble() < 0.55 ? _prePool : _stdPool).Next(ref _globalPlayCounter, _waveUsedClips);
                    }
                }
                else if (Mission.IsSiegeBattle)
                {
                    double sr = _rng.NextDouble();
                    if (sr < 0.75)
                        clip = PickSiegeClip(speaker, _waveUsedClips);
                    else if (sr < 0.90)
                        clip = TryPickFactionClip(speaker, wantNegative: _rng.NextDouble() < (drastic ? 0.72 : 0.55), _waveUsedClips);
                    else
                        clip = TryPickContextClip(speaker, drastic, _waveUsedClips);
                    if (clip == null)
                        clip = PickSiegeClip(speaker, _waveUsedClips);
                }
                else
                {
                    double roll = _rng.NextDouble();
                    if (roll < 0.35)
                        clip = TryPickContextClip(speaker, drastic, _waveUsedClips);
                    if (clip == null && roll < (drastic ? 0.80 : 0.70))
                        clip = TryPickFactionClip(speaker, wantNegative: _rng.NextDouble() < (drastic ? 0.72 : 0.55), _waveUsedClips);
                }

                if (clip == null)
                {
                    if (Mission.IsSiegeBattle)
                    {
                        clip = (_rng.NextDouble() < 0.75 ? PickSiegeClip(speaker, _waveUsedClips) : _cryPool.Next(ref _globalPlayCounter, _waveUsedClips));
                    }
                    else if (isMounted)
                    {
                        double r = _rng.NextDouble();
                        clip = (r < 0.45 ? _cavPool : (r < 0.80 ? _cryPool : _stdPool)).Next(ref _globalPlayCounter, _waveUsedClips);
                    }
                    else if (isEnemy)
                    {
                        double r = _rng.NextDouble();
                        clip = (r < 0.30 ? _warnPool : (r < 0.65 ? _cryPool : _chgPool)).Next(ref _globalPlayCounter, _waveUsedClips);
                    }
                    else
                    {
                        double r = _rng.NextDouble();
                        clip = (r < 0.40 ? _cryPool : (r < 0.70 ? _chgPool : _holdPool)).Next(ref _globalPlayCounter, _waveUsedClips);
                    }
                }

                float delay = 0.15f + (float)(_rng.NextDouble() * 3.2);
                Schedule(delay, clip, speaker);
                _lastSpokenByAgent[speaker.Index] = now;
                waveQueued++;
            }
        }

        private List<Agent> PickDistinctAgentsInFormation(Formation formation, int count, float now)
        {
            _scratchCandidates.Clear();
            var result = new List<Agent>(count);

            try
            {
                foreach (IFormationUnit u in formation.Arrangement.GetAllUnits())
                {
                    if (!(u is Agent a) || !a.IsActive() || !a.IsHuman || a.IsMainAgent)
                        continue;
                    if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                        continue;
                    if (_lastSpokenByAgent.TryGetValue(a.Index, out float last) && now - last < PerAgentCooldown)
                        continue;
                    _scratchCandidates.Add(a);
                }

                if (_scratchCandidates.Count == 0)
                {
                    foreach (IFormationUnit u in formation.Arrangement.GetAllUnits())
                    {
                        if (!(u is Agent a) || !a.IsActive() || !a.IsHuman || a.IsMainAgent)
                            continue;
                        if (HeroVoicePlayer.IsEllieAgent(a) || HeroVoicePlayer.IsElizabethAgent(a))
                            continue;
                        _scratchCandidates.Add(a);
                    }
                }

                Agent main = Agent.Main;
                bool hasLook = main != null && main.IsActive();
                Vec3 mainPos = hasLook ? main.Position : Vec3.Zero;
                Vec2 lookFwd = hasLook ? main.LookDirection.AsVec2.Normalized() : Vec2.Zero;

                int take = Math.Min(count, _scratchCandidates.Count);
                for (int i = 0; i < take; i++)
                {
                    int bestIdx = _rng.Next(_scratchCandidates.Count);
                    if (hasLook && _scratchCandidates.Count > 1)
                    {
                        float bestScore = float.MinValue;
                        int samples = Math.Min(4, _scratchCandidates.Count);
                        for (int s = 0; s < samples; s++)
                        {
                            int candIdx = _rng.Next(_scratchCandidates.Count);
                            Agent c = _scratchCandidates[candIdx];
                            Vec2 toC = (c.Position - mainPos).AsVec2;
                            float dist = toC.Length;
                            float dot = dist > 0.5f ? Vec2.DotProduct(lookFwd, toC / dist) : 1f;
                            float score = dot * 1.5f - (dist / 80f);
                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestIdx = candIdx;
                            }
                        }
                    }
                    result.Add(_scratchCandidates[bestIdx]);
                    _scratchCandidates.RemoveAt(bestIdx);
                }
            }
            catch
            {
            }

            return result;
        }

        public override void OnAgentPanicked(Agent affectedAgent)
        {
            try
            {
                if (Mission == null || Mission.CombatType != Mission.MissionCombatType.Combat)
                    return;
                if (affectedAgent == null || !affectedAgent.IsHuman || Mission.PlayerEnemyTeam == null)
                    return;
                if (affectedAgent.Team != Mission.PlayerEnemyTeam)
                    return;

                float now = Mission.CurrentTime;
                _enemyPanics.Add(now);
                while (_enemyPanics.Count > 0 && now - _enemyPanics[0] > 7f)
                    _enemyPanics.RemoveAt(0);

                if (now - _lastEnemyRoutTime >= 3.5f && _rng.NextDouble() < 0.50)
                {
                    _lastEnemyRoutTime = now;
                    PlayStem(_routPool.Next(ref _globalPlayCounter, null), affectedAgent);
                }

                if (!_victoryPlayed && _enemyPanics.Count >= 5)
                {
                    _victoryPlayed = true;
                    _pending.Clear(); // drop stale charge/hold shouts on victory!
                    foreach (Formation f in Mission.PlayerTeam.FormationsIncludingEmpty)
                    {
                        if (f == null || f.CountOfUnits < 1) continue;
                        var speakers = PickDistinctAgentsInFormation(f, Math.Min(2, f.CountOfUnits), now);
                        for (int i = 0; i < speakers.Count; i++)
                        {
                            Schedule(0.4f + i * 0.8f, _vicPool.Next(ref _globalPlayCounter, null), speakers[i]);
                        }
                    }
                    Agent mainNearby = FindAnyFriendly(Mission.PlayerTeam);
                    if (mainNearby != null)
                        Schedule(1.8f, "bv_chorus_victory_day_ours", mainNearby);
                }
            }
            catch
            {
            }
        }

        public override void OnRemoveBehavior()
        {
            Unsubscribe();
            _pending.Clear();
            _lastSpokenByAgent.Clear();
            base.OnRemoveBehavior();
        }

        private void EnsureOrderController()
        {
            OrderController oc = Mission?.PlayerTeam?.PlayerOrderController;
            if (oc == null || ReferenceEquals(oc, _subscribed))
                return;
            Unsubscribe();
            oc.OnOrderIssued += OnOrderIssued;
            _subscribed = oc;
        }

        private void Unsubscribe()
        {
            if (_subscribed != null)
            {
                try { _subscribed.OnOrderIssued -= OnOrderIssued; } catch { }
                _subscribed = null;
            }
        }

        private void OnOrderIssued(
            OrderType orderType,
            MBReadOnlyList<Formation> appliedFormations,
            OrderController orderController,
            object[] delegateParams)
        {
            try
            {
                if (Mission == null || Mission.CombatType != Mission.MissionCombatType.Combat)
                    return;
                if (appliedFormations == null || appliedFormations.Count == 0)
                    return;

                float now = Mission.CurrentTime;
                if (now - _lastOrderShoutTime < 1.0f)
                    return;
                _lastOrderShoutTime = now;

                for (int i = 0; i < appliedFormations.Count; i++)
                {
                    Formation f = appliedFormations[i];
                    if (f == null || f.CountOfUnits < 1)
                        continue;

                    var speakers = PickDistinctAgentsInFormation(f, Math.Min(2, f.CountOfUnits), now);
                    if (speakers.Count == 0)
                        continue;

                    bool isCav = !Mission.IsSiegeBattle && speakers[0].HasMount;
                    bool isSiege = Mission.IsSiegeBattle;

                    switch (orderType)
                    {
                        case OrderType.Charge:
                        case OrderType.ChargeWithTarget:
                            if (isSiege)
                            {
                                Schedule(0.15f, _ackPool.Next(ref _globalPlayCounter, null), speakers[0]);
                                if (speakers.Count > 1) Schedule(0.75f, PickSiegeClip(speakers[1], null), speakers[1]);
                            }
                            else if (isCav)
                            {
                                Schedule(0.15f, _cavPool.Next(ref _globalPlayCounter, null), speakers[0]);
                                if (speakers.Count > 1) Schedule(0.95f, "bv_chorus_cavalry_roar", speakers[1]);
                            }
                            else
                            {
                                Schedule(0.15f, _ackPool.Next(ref _globalPlayCounter, null), speakers[0]);
                                if (speakers.Count > 1) Schedule(0.75f, _chgPool.Next(ref _globalPlayCounter, null), speakers[1]);
                            }
                            break;

                        case OrderType.Advance:
                            Schedule(0.15f, _ackPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            if (speakers.Count > 1)
                            {
                                bool isDefSiege = isSiege && speakers[1].Team != null && speakers[1].Team.Side == BattleSideEnum.Defender;
                                Schedule(0.75f, isDefSiege ? _sgeSallyDef.Next(ref _globalPlayCounter, null) : (isSiege ? PickSiegeClip(speakers[1], null) : _advPool.Next(ref _globalPlayCounter, null)), speakers[1]);
                            }
                            break;

                        case OrderType.StandYourGround:
                        case OrderType.ArrangementCloseOrder:
                            Schedule(0.15f, isSiege ? PickSiegeClip(speakers[0], null) : _holdPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            if (speakers.Count > 1) Schedule(0.85f, isSiege ? PickSiegeClip(speakers[1], null) : _holdChorusPool.Next(ref _globalPlayCounter, null), speakers[1]);
                            break;

                        case OrderType.FireAtWill:
                        case OrderType.HoldFire:
                            Schedule(0.15f, _volPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            break;

                        case OrderType.ArrangementLine:
                            Schedule(0.15f, _rng.NextDouble() < 0.50 ? _reformPool.Next(ref _globalPlayCounter, null) : "bv_form_line_v2", speakers[0]);
                            break;
                        case OrderType.ArrangementSchiltron:
                            Schedule(0.15f, !isSiege && _rng.NextDouble() < 0.60 ? _antiCavPool.Next(ref _globalPlayCounter, null) : "bv_form_square_v2", speakers[0]);
                            break;
                        case OrderType.ArrangementCircular:
                            Schedule(0.15f, !isSiege && _rng.NextDouble() < 0.45 ? _antiCavPool.Next(ref _globalPlayCounter, null) : "bv_form_circle_v2", speakers[0]);
                            break;
                        case OrderType.ArrangementVee:
                            Schedule(0.15f, "bv_form_wedge_v3", speakers[0]);
                            break;
                        case OrderType.ArrangementColumn:
                            Schedule(0.15f, "bv_form_column_v2", speakers[0]);
                            break;
                        case OrderType.ArrangementLoose:
                            Schedule(0.15f, _rng.NextDouble() < 0.45 ? _underVolleyPool.Next(ref _globalPlayCounter, null) : "bv_form_loose_v5", speakers[0]);
                            break;
                        case OrderType.Mount:
                        case OrderType.Dismount:
                            Schedule(0.15f, _dismountPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            break;

                        case OrderType.FallBack:
                        case OrderType.Retreat:
                            Schedule(0.15f, _fallPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            if (speakers.Count > 1) Schedule(0.75f, _fallPool.Next(ref _globalPlayCounter, null), speakers[1]);
                            break;

                        case OrderType.FollowMe:
                            Schedule(0.15f, _followPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            if (speakers.Count > 1) Schedule(0.75f, _followPool.Next(ref _globalPlayCounter, null), speakers[1]);
                            break;

                        default:
                            Schedule(0.15f, _ackPool.Next(ref _globalPlayCounter, null), speakers[0]);
                            break;
                    }
                }
            }
            catch
            {
            }
        }

        private Agent FindNearbyAgent(Agent origin, bool friendly, float maxDist)
        {
            if (origin == null || origin.Team == null || Mission?.Agents == null)
                return null;
            float maxDistSq = maxDist * maxDist;
            Vec3 pos = origin.Position;
            Agent best = null;
            float bestDistSq = maxDistSq;
            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a == null || a == origin || !a.IsActive() || !a.IsHuman || a.Team == null)
                    continue;
                bool isFriend = a.Team == origin.Team || a.Team.IsFriendOf(origin.Team);
                if (isFriend != friendly)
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

        private Agent FindAnyFriendly(Team team)
        {
            if (team == null) return null;
            var agents = team.ActiveAgents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent a = agents[i];
                if (a != null && a.IsActive() && a.IsHuman && !a.IsMainAgent)
                    return a;
            }
            return null;
        }

        private void Schedule(float delay, string stem, Agent speaker)
        {
            if (Mission == null || string.IsNullOrEmpty(stem) || speaker == null)
                return;
            if (_pending.Count >= MaxPendingShouts)
                return;
            _pending.Add(new PendingShout
            {
                FireTime = Mission.CurrentTime + Math.Max(0.05f, delay),
                Stem = stem,
                Speaker = speaker
            });
        }

        private void ProcessPending(float now)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingShout p = _pending[i];
                if (now >= p.FireTime)
                {
                    _pending.RemoveAt(i);
                    if (p.Speaker != null && p.Speaker.IsActive())
                    {
                        PlayStem(p.Stem, p.Speaker);
                    }
                }
            }
        }

        private void PlayStem(string stem, Agent speaker)
        {
            if (Mission == null || string.IsNullOrEmpty(stem) || speaker == null || !speaker.IsActive())
                return;

            try
            {
                int soundId = GetSoundId(stem);
                if (soundId >= 0)
                {
                    Vec3 pos = speaker.GetEyeGlobalPosition();
                    Agent main = Agent.Main;
                    float nearRad = BattlefieldVoicesSettings.NearPriorityRadiusMeters;
                    float preloadRad = MovingVoiceTracker.GetEffectivePreloadRadius();
                    bool shouldPlayAudio = speaker.IsMainAgent
                        || (preloadRad > 0f && (main == null || !main.IsActive() || pos.DistanceSquared(main.Position) <= preloadRad * preloadRad));
                    bool playedAudio = speaker.IsMainAgent;
                    if (shouldPlayAudio)
                    {
                        playedAudio = MovingVoiceTracker.PlayAttached(Mission, soundId, speaker, isPriority: speaker.IsMainAgent);
                    }
                    if (!playedAudio)
                        return;
                    SpeakerLabelTracker.Notify(speaker, pos, stem, false);

                    if (BattlefieldVoicesSettings.ConsoleLogsEnabled
                        && main != null && main.IsActive() && pos.DistanceSquared(main.Position) <= Math.Max(45f, nearRad) * Math.Max(45f, nearRad))
                    {
                        Color logCol = new Color(0.49f, 0.91f, 0.56f);
                        if (speaker.Team != null && Mission.PlayerTeam != null && speaker.Team != Mission.PlayerTeam)
                        {
                            if (speaker.Team.IsPlayerAlly)
                                logCol = new Color(0.36f, 0.72f, 1.0f);
                            else if (speaker.Team.IsPlayerEnemy)
                                logCol = new Color(1.0f, 0.35f, 0.35f);
                        }
                        string spokenText = VoiceSubtitles.Get(stem).Text;
                        if (string.IsNullOrEmpty(spokenText))
                            spokenText = stem;
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Voice] {speaker.Name}: {spokenText}",
                            logCol));
                    }

                    if (speaker.IsMainAgent || _playLogs++ < 60)
                    {
                        HeroVoicePlayer.Log($"Play {(speaker.IsMainAgent ? "player" : "trooper")}: bv/{stem} (id={soundId}, speaker={speaker.Name}, team={speaker.Team?.Side})");
                    }
                }
            }
            catch
            {
            }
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
