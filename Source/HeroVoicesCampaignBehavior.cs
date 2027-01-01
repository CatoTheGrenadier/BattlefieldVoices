using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace BattlefieldVoices
{
    public sealed class HeroVoicesCampaignBehavior : CampaignBehaviorBase
    {
        private enum ActiveHeroKind
        {
            None,
            Ellie,
            Elizabeth
        }

        private static readonly (string Substring, string ClipId)[] DialogueLineMap =
        {
            // Ellie Williams — 9 custom Q&A replies
            ("wet, walled, and always hungry", "ellie_qa_city"),
            ("in a flooded mall", "ellie_qa_bite"),
            ("bad man who was good to me", "ellie_qa_joel"),
            ("too late to finish the sentence", "ellie_qa_lie"),
            ("grief is a poor accountant", "ellie_qa_abby"),
            ("you do not let it go", "ellie_qa_let"),
            ("quiet with a bow", "ellie_qa_bow"),
            ("your dead are buried and stay buried", "ellie_qa_dead"),
            ("work i am good at", "ellie_qa_want"),

            // Elizabeth of York — 7 custom Q&A replies
            ("crown's bargain before they see a person", "eliz_qa_father"),
            ("bewitched my father", "eliz_qa_mother"),
            ("both drink the same blood", "eliz_qa_roses"),
            ("nights in abbey stone", "eliz_qa_court"),
            ("does not burn every ten winters", "eliz_qa_future"),
            ("say in whose ring she wears", "eliz_qa_betrothed"),
            ("sisters' laughter in the solar", "eliz_qa_married"),
        };

        private static readonly string[] EllieGreetings =
        {
            "ellie_party_01", "ellie_party_02", "ellie_party_03",
            "ellie_greet_plan", "ellie_greet_walkup", "ellie_greet_breathing"
        };
        private static readonly string[] ElliePartyReplies =
        {
            "ellie_party_02", "ellie_party_03", "ellie_party_04", "ellie_party_05",
            "ellie_party_06", "ellie_party_08", "ellie_party_09", "ellie_party_10", "ellie_party_11"
        };
        private static readonly string[] EllieFarewells = { "ellie_party_07", "ellie_party_12", "ellie_bye_watchback", "ellie_bye_stabbed" };
        private static readonly string[] ElliePostVictory = { "ellie_post_made_it", "ellie_post_medieval", "ellie_vic_01", "ellie_vic_02", "ellie_vic_06" };

        private static readonly string[] ElizGreetings =
        {
            "eliz_party_01", "eliz_party_02",
            "eliz_greet_face", "eliz_greet_welcome", "eliz_greet_troubles"
        };
        private static readonly string[] ElizPartyReplies =
        {
            "eliz_party_03", "eliz_party_04", "eliz_party_05", "eliz_party_06",
            "eliz_party_07", "eliz_party_08", "eliz_party_09"
        };
        private static readonly string[] ElizFarewells = { "eliz_party_10", "eliz_bye_safely", "eliz_bye_god_watch" };
        private static readonly string[] ElizKeepHomecoming =
        {
            "eliz_keep_warm", "eliz_greet_welcome",
            "eliz_keep_01", "eliz_keep_02", "eliz_keep_04", "eliz_keep_12"
        };
        private static readonly string[] ElizPostVictory = { "eliz_victory_safe", "eliz_victory_doubted", "eliz_battle_08", "eliz_battle_10" };

        private readonly Random _rng = new Random();
        private readonly Dictionary<string, int> _lastPickIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        private ConversationManager _subscribedManager;
        private ActiveHeroKind _activeHeroKind = ActiveHeroKind.None;
        private DateTime _convStartUtc = DateTime.MinValue;
        private DateTime _lastConvReplyUtc = DateTime.MinValue;
        private DateTime _lastKeepGreetUtc = DateTime.MinValue;
        private DateTime _lastGiftUtc = DateTime.MinValue;
        private DateTime _lastLevelUpUtc = DateTime.MinValue;
        private bool _ellieVoicesOwnedByStandaloneMod;

        private static bool IsEllieVoiceBehaviorLoaded()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    if (assemblies[i].GetType("EllieWilliams.EllieConversationVoiceBehavior", false) != null)
                        return true;
                }
            }
            catch
            {
            }
            return false;
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(
                this, new Action<CampaignGameStarter>(this.OnSessionLaunched));
            CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(
                this, new Action<MapEvent>(this.OnPlayerBattleEnd));
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(
                this, new Action<MobileParty, Settlement, Hero>(this.OnAfterSettlementEntered));
            CampaignEvents.HeroOrPartyGaveItem.AddNonSerializedListener(
                this, new Action<(Hero, PartyBase), (Hero, PartyBase), ItemRosterElement, bool>(this.OnHeroOrPartyGaveItem));
            CampaignEvents.HeroLevelledUp.AddNonSerializedListener(
                this, new Action<Hero, bool>(this.OnHeroLevelledUp));
            CampaignEvents.OnChildConceivedEvent.AddNonSerializedListener(
                this, new Action<Hero>(this.OnChildConceived));
        }

        public override void SyncData(IDataStore dataStore)
        {
            // No persistent save data needed.
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            try
            {
                _ellieVoicesOwnedByStandaloneMod = IsEllieVoiceBehaviorLoaded();
                UnsubscribeConversationManager();
                ConversationManager cm = Campaign.Current?.ConversationManager;
                if (cm != null)
                {
                    cm.ConversationBegin += OnConversationBegin;
                    cm.ConversationContinued += OnConversationContinued;
                    cm.ConversationEnd += OnConversationEnd;
                    _subscribedManager = cm;
                }
            }
            catch
            {
            }
        }

        private void UnsubscribeConversationManager()
        {
            if (_subscribedManager != null)
            {
                try
                {
                    _subscribedManager.ConversationBegin -= OnConversationBegin;
                    _subscribedManager.ConversationContinued -= OnConversationContinued;
                    _subscribedManager.ConversationEnd -= OnConversationEnd;
                }
                catch
                {
                }
                _subscribedManager = null;
            }
        }

        private void OnConversationBegin()
        {
            try
            {
                Hero hero = Campaign.Current?.ConversationManager?.OneToOneConversationHero;
                _convStartUtc = DateTime.UtcNow;

                if (!_ellieVoicesOwnedByStandaloneMod && HeroVoicePlayer.IsEllie(hero))
                {
                    _activeHeroKind = ActiveHeroKind.Ellie;
                    HeroVoicePlayer.Play2D(PickRandom(EllieGreetings));
                }
                else if (HeroVoicePlayer.IsElizabeth(hero))
                {
                    _activeHeroKind = ActiveHeroKind.Elizabeth;
                    HeroVoicePlayer.Play2D(PickRandom(ElizGreetings));
                }
                else
                {
                    _activeHeroKind = ActiveHeroKind.None;
                }
            }
            catch
            {
            }
        }

        private void OnConversationContinued()
        {
            try
            {
                if (_activeHeroKind == ActiveHeroKind.None)
                    return;

                string text = Campaign.Current?.ConversationManager?.CurrentSentenceText;
                if (string.IsNullOrEmpty(text))
                {
                    HeroVoicePlayer.Stop2D();
                    return;
                }

                string lower = text.ToLowerInvariant();
                for (int i = 0; i < DialogueLineMap.Length; i++)
                {
                    if (lower.Contains(DialogueLineMap[i].Substring))
                    {
                        HeroVoicePlayer.Play2D(DialogueLineMap[i].ClipId);
                        return;
                    }
                }

                // Fallback for general Party/hub dialogue choices so clicking options still responds with voice.
                if ((DateTime.UtcNow - _lastConvReplyUtc).TotalSeconds >= 1.2)
                {
                    _lastConvReplyUtc = DateTime.UtcNow;
                    if (_activeHeroKind == ActiveHeroKind.Ellie)
                        HeroVoicePlayer.Play2D(PickRandom(ElliePartyReplies, "ellie_reply"));
                    else if (_activeHeroKind == ActiveHeroKind.Elizabeth)
                        HeroVoicePlayer.Play2D(PickRandom(ElizPartyReplies, "eliz_reply"));
                }
            }
            catch
            {
            }
        }

        private void OnConversationEnd()
        {
            try
            {
                HeroVoicePlayer.Stop2D();
                if (_activeHeroKind != ActiveHeroKind.None)
                {
                    double elapsedSec = (DateTime.UtcNow - _convStartUtc).TotalSeconds;
                    if (elapsedSec >= 1.5)
                    {
                        if (_activeHeroKind == ActiveHeroKind.Ellie)
                        {
                            HeroVoicePlayer.Play2D(PickRandom(EllieFarewells));
                        }
                        else if (_activeHeroKind == ActiveHeroKind.Elizabeth)
                        {
                            HeroVoicePlayer.Play2D(PickRandom(ElizFarewells));
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                _activeHeroKind = ActiveHeroKind.None;
            }
        }

        private void OnPlayerBattleEnd(MapEvent mapEvent)
        {
            try
            {
                if (!BattlefieldVoicesSettings.PostBattleHeroMapLineEnabled)
                    return;

                if (mapEvent == null || !mapEvent.HasWinner || mapEvent.WinningSide != mapEvent.PlayerSide)
                    return;

                MobileParty mainParty = MobileParty.MainParty;
                if (mainParty?.MemberRoster == null)
                    return;

                bool hasEliz = false;
                bool hasEllie = false;
                var roster = mainParty.MemberRoster.GetTroopRoster();
                for (int i = 0; i < roster.Count; i++)
                {
                    Hero h = roster[i].Character?.HeroObject;
                    if (h == null)
                        continue;
                    if (HeroVoicePlayer.IsElizabeth(h))
                        hasEliz = true;
                    else if (HeroVoicePlayer.IsEllie(h))
                        hasEllie = true;
                }

                if (hasEliz)
                    HeroVoicePlayer.Play2D(PickRandom(ElizPostVictory));
                else if (hasEllie)
                    HeroVoicePlayer.Play2D(PickRandom(ElliePostVictory));
            }
            catch
            {
            }
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            try
            {
                if (party == null || !party.IsMainParty || settlement == null)
                    return;

                if ((DateTime.UtcNow - _lastKeepGreetUtc).TotalSeconds < 60.0)
                    return;

                Hero eliz = FindElizabethInSettlement(settlement);
                if (eliz != null && eliz.PartyBelongedTo != MobileParty.MainParty)
                {
                    _lastKeepGreetUtc = DateTime.UtcNow;
                    HeroVoicePlayer.Play2D(PickRandom(ElizKeepHomecoming));
                }
            }
            catch
            {
            }
        }

        private void OnHeroOrPartyGaveItem(
            (Hero, PartyBase) giver,
            (Hero, PartyBase) receiver,
            ItemRosterElement item,
            bool showNotification)
        {
            try
            {
                bool fromPlayer = giver.Item1 == Hero.MainHero || (giver.Item2 != null && giver.Item2 == PartyBase.MainParty);
                if (!fromPlayer)
                    return;

                if ((DateTime.UtcNow - _lastGiftUtc).TotalSeconds < 4.0)
                    return;

                Hero target = receiver.Item1;
                if (HeroVoicePlayer.IsElizabeth(target))
                {
                    _lastGiftUtc = DateTime.UtcNow;
                    HeroVoicePlayer.Play2D("eliz_gift_spoil");
                }
                else if (!_ellieVoicesOwnedByStandaloneMod && HeroVoicePlayer.IsEllie(target))
                {
                    _lastGiftUtc = DateTime.UtcNow;
                    HeroVoicePlayer.Play2D("ellie_gift_thanks");
                }
            }
            catch
            {
            }
        }

        private void OnHeroLevelledUp(Hero hero, bool shouldNotify)
        {
            try
            {
                if ((DateTime.UtcNow - _lastLevelUpUtc).TotalSeconds < 6.0)
                    return;

                if (!_ellieVoicesOwnedByStandaloneMod && HeroVoicePlayer.IsEllie(hero))
                {
                    _lastLevelUpUtc = DateTime.UtcNow;
                    HeroVoicePlayer.Play2D("ellie_levelup_sharper");
                }
                else if (HeroVoicePlayer.IsElizabeth(hero))
                {
                    _lastLevelUpUtc = DateTime.UtcNow;
                    HeroVoicePlayer.Play2D("eliz_tender_strong");
                }
            }
            catch
            {
            }
        }

        private void OnChildConceived(Hero mother)
        {
            try
            {
                if (HeroVoicePlayer.IsElizabeth(mother))
                {
                    HeroVoicePlayer.Play2D("eliz_child_blessed");
                }
            }
            catch
            {
            }
        }

        private static Hero FindElizabethInSettlement(Settlement settlement)
        {
            var heroes = settlement.HeroesWithoutParty;
            if (heroes != null)
            {
                for (int i = 0; i < heroes.Count; i++)
                {
                    if (HeroVoicePlayer.IsElizabeth(heroes[i]))
                        return heroes[i];
                }
            }
            return null;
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
