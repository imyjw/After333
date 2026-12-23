using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Localization;

namespace Project333.Runtime.Presentation.Battle
{
    // Sentences live in ui_ko/ui_en.json ("battle.log_*"). Korean particles are added to the arguments here,
    // so the Korean log text is unchanged; other languages receive the plain names.
    public static class BattleCombatLogEntryFormatter
    {
        public static string Format(
            BattleCombatLogEntryDto entry,
            Func<string, string> cardNameResolver)
        {
            var text = FormatBody(entry, cardNameResolver);
            // User decision 2026-12-03: fixed-count multi-trigger effects end with "(n/total)".
            // The numbers come from server-authored fields, never from the text.
            return string.IsNullOrEmpty(text) || !entry.HasTriggerProgress
                ? text
                : $"{text} ({entry.TriggerIndex}/{entry.TriggerCount})";
        }

        private static string FormatBody(
            BattleCombatLogEntryDto entry,
            Func<string, string> cardNameResolver)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            if (entry.EntryType == BattleCombatLogEntryType.TrapInstalled)
            {
                if (entry.SourceOwnerId != PlayerId.Player || string.IsNullOrWhiteSpace(entry.SourceCardId))
                    return After333Localization.Tf("battle.log_trap_set_hidden", FormatActor(entry.SourceOwnerId));
                var installedName = ResolveCardName(entry.SourceCardId, cardNameResolver);
                return After333Localization.Tf("battle.log_trap_set", FormatActor(entry.SourceOwnerId), AppendObjectParticle(installedName));
            }

            var sourceName = ResolveCardName(entry.SourceCardId, cardNameResolver);
            var targetName = ResolveCardName(entry.TargetCardId, cardNameResolver);
            switch (entry.EntryType)
            {
                case BattleCombatLogEntryType.TimedBombCountdown:
                    return After333Localization.Tf("battle.log_countdown", FormatPossessiveOwner(entry.SourceOwnerId), sourceName);

                case BattleCombatLogEntryType.PersistentEffectTriggered:
                    return After333Localization.Tf("battle.log_triggered", FormatPossessiveOwner(entry.SourceOwnerId), sourceName);

                case BattleCombatLogEntryType.EndureTriggered:
                    return After333Localization.Tf("battle.log_endure", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.TrapTriggered:
                    if (entry.SourceCardId == Project333.Runtime.Infrastructure.Data.TrapMirrorFieldCardRules.CardId)
                        return After333Localization.Tf("battle.log_trap_reflect", FormatPossessiveOwner(entry.SourceOwnerId), sourceName, targetName);
                    if (entry.SourceCardId == Project333.Runtime.Infrastructure.Data.ReboundingQiCardRules.CardId)
                        return After333Localization.Tf("battle.log_trap_physical", FormatPossessiveOwner(entry.SourceOwnerId), sourceName, targetName);
                    if (entry.SourceCardId == Project333.Runtime.Infrastructure.Data.IllusionArrayCardRules.CardId)
                        return After333Localization.Tf("battle.log_trap_redirect", FormatPossessiveOwner(entry.SourceOwnerId), sourceName, AppendSubjectParticle(targetName));
                    return After333Localization.Tf("battle.log_trap_return", FormatPossessiveOwner(entry.SourceOwnerId), sourceName, targetName);

                case BattleCombatLogEntryType.ActiveEffectActivated:
                    // Shared with the server, so the sentence arrives in Korean and is matched to its template.
                    return After333Localization.LocalizeKoreanMessage(
                        CombatLogFormatter.FormatActiveEffect(entry.SourceOwnerId, entry.SourceCardId,
                            entry.SourceCoord == null ? (TileCoord?)null :
                                new TileCoord(entry.SourceCoord.Column, entry.SourceCoord.Row), cardNameResolver),
                        "battle.log_active", "battle.possessive");

                case BattleCombatLogEntryType.BattleStarted:
                    return After333Localization.Tf("battle.log_battle_started", FormatOwner(entry.SourceOwnerId));

                case BattleCombatLogEntryType.UnitSummoned:
                    return After333Localization.Tf("battle.log_summoned", FormatActor(entry.SourceOwnerId), AppendObjectParticle(sourceName), FormatCoord(entry.TargetCoord));

                case BattleCombatLogEntryType.BuildingConstructed:
                    return After333Localization.Tf("battle.log_built", FormatActor(entry.SourceOwnerId), AppendObjectParticle(sourceName), FormatCoord(entry.TargetCoord));

                case BattleCombatLogEntryType.UpgradeApplied:
                    return string.Empty;

                case BattleCombatLogEntryType.OccupantMoved:
                    return After333Localization.Tf("battle.log_moved", FormatPossessiveOwner(entry.SourceOwnerId), AppendSubjectParticle(sourceName),
                        FormatCoord(entry.SourceCoord), FormatCoord(entry.TargetCoord));

                case BattleCombatLogEntryType.OccupantsSwapped:
                    return After333Localization.Tf("battle.log_swapped", FormatPossessiveOwner(entry.SourceOwnerId), sourceName, FormatCoord(entry.SourceCoord),
                        targetName, FormatCoord(entry.TargetCoord));

                case BattleCombatLogEntryType.Attack:
                    return FormatAttack(entry, sourceName, targetName);

                case BattleCombatLogEntryType.ShielderRedirected:
                    return After333Localization.Tf("battle.log_shielder", FormatPossessiveOwner(entry.SourceOwnerId), sourceName,
                        FormatHpHistory(entry.SourceHpHistory, entry.SourceRemoved, entry.SourceDamagePrevented),
                        FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.SpellCast:
                    if (!string.IsNullOrWhiteSpace(entry.TargetCardId))
                    {
                        return After333Localization.Tf("battle.log_spell_target", FormatActor(entry.SourceOwnerId), FormatPossessiveOwner(entry.TargetOwnerId),
                            targetName, FormatCoord(entry.TargetCoord), sourceName);
                    }

                    return After333Localization.Tf("battle.log_spell", FormatActor(entry.SourceOwnerId), sourceName);

                case BattleCombatLogEntryType.AttackBuffApplied:
                    return After333Localization.Tf("battle.log_attack_buff", sourceName, FormatPossessiveOwner(entry.TargetOwnerId), targetName, Math.Max(0, entry.AttackBonus));

                case BattleCombatLogEntryType.DestructionMarked:
                    return After333Localization.Tf("battle.log_marked", sourceName, FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.Damage:
                    return FormatDamage(entry, sourceName, targetName);

                case BattleCombatLogEntryType.Healing:
                    return FormatHealing(entry, targetName);

                case BattleCombatLogEntryType.ResourceGained:
                    return After333Localization.Tf("battle.log_resource_gained", sourceName, FormatOwner(entry.SourceOwnerId),
                        FormatResource(entry.ResourceType), Math.Max(0, entry.Amount));

                case BattleCombatLogEntryType.ResourceSpent:
                    return After333Localization.Tf("battle.log_resource_spent", sourceName, FormatOwner(entry.SourceOwnerId),
                        FormatResource(entry.ResourceType), Math.Max(0, entry.Amount));

                case BattleCombatLogEntryType.DestroyedByMark:
                    return After333Localization.Tf("battle.log_destroyed_by_mark", sourceName, FormatPossessiveOwner(entry.TargetOwnerId), AppendSubjectParticle(targetName));

                case BattleCombatLogEntryType.OccupantRemoved:
                    return After333Localization.Tf("battle.log_removed", FormatPossessiveOwner(entry.TargetOwnerId), AppendSubjectParticle(targetName));

                case BattleCombatLogEntryType.DrainedApplied:
                    return After333Localization.Tf("battle.log_drained", FormatPossessiveOwner(entry.TargetOwnerId), AppendSubjectParticle(targetName));

                case BattleCombatLogEntryType.DrainedCleared:
                    return After333Localization.Tf("battle.log_drained_cleared", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.StunApplied:
                    return After333Localization.Tf("battle.log_stunned", FormatPossessiveOwner(entry.TargetOwnerId), AppendSubjectParticle(targetName));

                case BattleCombatLogEntryType.StunCleared:
                    return After333Localization.Tf("battle.log_stun_cleared", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.FreezeApplied:
                    return After333Localization.Tf("battle.log_frozen", FormatPossessiveOwner(entry.TargetOwnerId), AppendSubjectParticle(targetName));

                case BattleCombatLogEntryType.FreezeCleared:
                    return After333Localization.Tf("battle.log_freeze_cleared", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.ErasureApplied:
                    return After333Localization.Tf("battle.log_erasure", FormatPossessiveOwner(entry.TargetOwnerId), AppendSubjectParticle(targetName));

                case BattleCombatLogEntryType.ErasureCleared:
                    return After333Localization.Tf("battle.log_erasure_cleared", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.TurnEnded:
                    return After333Localization.Tf("battle.log_turn_ended", FormatActor(entry.SourceOwnerId));

                case BattleCombatLogEntryType.TurnTimedOut:
                    return After333Localization.Tf("battle.log_turn_timeout", FormatPossessiveOwner(entry.SourceOwnerId));

                case BattleCombatLogEntryType.TurnStarted:
                    return After333Localization.Tf("battle.log_turn_started", Math.Max(1, entry.TurnNumber), FormatPossessiveOwner(entry.SourceOwnerId));

                case BattleCombatLogEntryType.BattleEnded:
                    if (entry.IsDraw)
                    {
                        return After333Localization.T("battle.log_end_draw");
                    }

                    return After333Localization.T(entry.TargetOwnerId == PlayerId.Player
                        ? "battle.log_end_win"
                        : "battle.log_end_loss");

                case BattleCombatLogEntryType.CardGenerated:
                    if (string.Equals(entry.SourceCardId, GigaFactoryRules.CardId, StringComparison.Ordinal))
                    {
                        return string.IsNullOrWhiteSpace(entry.TargetCardId)
                            ? After333Localization.T("battle.log_giga_hidden")
                            : After333Localization.Tf("battle.log_giga", AppendObjectParticle(targetName));
                    }
                    return string.IsNullOrWhiteSpace(entry.TargetCardId)
                        ? After333Localization.T("battle.log_robot_hidden")
                        : After333Localization.Tf("battle.log_robot", targetName);

                case BattleCombatLogEntryType.HandFullDiscarded:
                    return After333Localization.Tf("battle.log_hand_full_discard", FormatPossessiveOwner(entry.SourceOwnerId), sourceName);

                case BattleCombatLogEntryType.WeaponEquipped:
                    return After333Localization.Tf("battle.log_weapon_equipped", FormatPossessiveOwner(entry.TargetOwnerId), targetName, sourceName, Math.Max(0, entry.AttackBonus), Math.Max(0, entry.Amount));

                case BattleCombatLogEntryType.WeaponBroken:
                    return After333Localization.Tf("battle.log_weapon_broken", FormatPossessiveOwner(entry.TargetOwnerId), sourceName);

                case BattleCombatLogEntryType.CardDrawn:
                    return After333Localization.Tf("battle.log_drawn", sourceName, FormatOwner(entry.SourceOwnerId), Math.Max(1, entry.Amount));

                case BattleCombatLogEntryType.SealboundApplied:
                    return After333Localization.Tf("battle.log_sealed", FormatPossessiveOwner(entry.TargetOwnerId), targetName, Math.Max(1, entry.Amount));

                case BattleCombatLogEntryType.SealboundReleased:
                    return After333Localization.Tf("battle.log_seal_released", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.DemonKingRevivalStarted:
                    return After333Localization.Tf("battle.log_revival_started", FormatPossessiveOwner(entry.TargetOwnerId), targetName, Math.Max(1, entry.Amount));

                case BattleCombatLogEntryType.DemonKingRevived:
                    return After333Localization.Tf("battle.log_revived", FormatPossessiveOwner(entry.TargetOwnerId), targetName, Math.Max(0, entry.AttackBonus));

                case BattleCombatLogEntryType.HeroGrowth:
                    return entry.AttackBonus > 0
                        ? After333Localization.Tf("battle.log_growth_attack", FormatPossessiveOwner(entry.TargetOwnerId), targetName, Math.Max(0, entry.AttackBonus))
                        : After333Localization.Tf("battle.log_growth_hp", FormatPossessiveOwner(entry.TargetOwnerId), targetName, Math.Max(0, entry.HpBonus));

                case BattleCombatLogEntryType.HidingApplied:
                    return After333Localization.Tf("battle.log_stealth", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.HidingRevealed:
                    return After333Localization.Tf("battle.log_stealth_revealed", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.OccupantControlled:
                    return After333Localization.Tf("battle.log_controlled", FormatActor(entry.SourceOwnerId), FormatPossessiveOwner(entry.TargetOwnerId), AppendObjectParticle(sourceName));

                case BattleCombatLogEntryType.HuanShuApplied:
                    return After333Localization.Tf("battle.log_huanshu", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.HuanShuCleared:
                    return After333Localization.Tf("battle.log_huanshu_cleared", FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                case BattleCombatLogEntryType.HuanShuRedirected:
                    return After333Localization.Tf("battle.log_huanshu_redirected", FormatPossessiveOwner(entry.SourceOwnerId), sourceName,
                        FormatPossessiveOwner(entry.TargetOwnerId), targetName);

                default:
                    return string.Empty;
            }
        }

        private static string FormatAttack(
            BattleCombatLogEntryDto entry,
            string sourceName,
            string targetName)
        {
            var sourceHpText = entry.SourceHpHistory == null || entry.SourceHpHistory.Count < 2
                ? string.Empty
                : $"({FormatHpHistory(entry.SourceHpHistory, entry.SourceRemoved, entry.SourceDamagePrevented)})";
            var targetHpText = $"({FormatHpHistory(entry.TargetHpHistory, entry.TargetRemoved, entry.TargetDamagePrevented, entry.TargetInvinciblePrevented)})";
            var attackerText = $"{FormatPossessiveOwner(entry.SourceOwnerId)} {sourceName}{sourceHpText}";
            var targetText = $"{FormatPossessiveOwner(entry.TargetOwnerId)} {targetName}{targetHpText}";
            var attackText = FormatNormalAttack(entry.AttackType, entry.DamageType);
            var counterText = entry.HasCounterattack ? After333Localization.T("battle.log_attack_countered") : string.Empty;
            return After333Localization.Tf("battle.log_attack", AppendSubjectParticle(attackerText), targetText, attackText, counterText);
        }

        private static string FormatNormalAttack(AttackType attackType, DamageType damageType)
        {
            var rangeText = attackType == AttackType.Ranged ? After333Localization.T("battle.log_attack_ranged") : string.Empty;
            var damageText = damageType switch
            {
                DamageType.Physical => After333Localization.T("battle.log_attack_physical"),
                DamageType.Magic => After333Localization.T("battle.log_attack_magic"),
                DamageType.Fixed => After333Localization.T("battle.log_attack_fixed"),
                _ => string.Empty
            };

            return After333Localization.Tf("battle.log_attack_kind", rangeText, damageText);
        }

        private static string FormatDamage(
            BattleCombatLogEntryDto entry,
            string sourceName,
            string targetName)
        {
            var causeText = entry.ValueCause switch
            {
                BattleValueChangeCause.RedDragon => After333Localization.T("battle.cause_red_dragon"),
                BattleValueChangeCause.Firewall => After333Localization.T("battle.cause_firewall"),
                BattleValueChangeCause.Piercing => After333Localization.T("battle.cause_piercing"),
                BattleValueChangeCause.NuclearPowerPlant => After333Localization.T("battle.cause_nuclear"),
                BattleValueChangeCause.Fallout => After333Localization.T("battle.cause_fallout"),
                BattleValueChangeCause.BiochemicalBomb => After333Localization.T("battle.cause_biochemical"),
                BattleValueChangeCause.DeckExhaustion => After333Localization.T("battle.cause_deck_empty"),
                BattleValueChangeCause.Deploy => After333Localization.Tf("battle.cause_deploy", sourceName),
                BattleValueChangeCause.Spell => After333Localization.Tf("battle.cause_named", sourceName),
                _ => After333Localization.T("battle.cause_card")
            };
            return After333Localization.Tf("battle.log_damage",
                AppendSubjectParticle($"{FormatPossessiveOwner(entry.TargetOwnerId)} {targetName}"),
                causeText,
                Math.Max(0, entry.Amount),
                FormatDamageType(entry.DamageType),
                FormatHpHistory(entry.TargetHpHistory, entry.TargetRemoved, entry.TargetDamagePrevented, entry.TargetInvinciblePrevented));
        }

        private static string FormatHealing(BattleCombatLogEntryDto entry, string targetName)
        {
            var causeText = entry.ValueCause switch
            {
                BattleValueChangeCause.LifeSteal => After333Localization.T("battle.cause_lifesteal"),
                BattleValueChangeCause.BlueDragon => After333Localization.T("battle.cause_blue_dragon"),
                BattleValueChangeCause.GreenDragon => After333Localization.T("battle.cause_green_dragon"),
                BattleValueChangeCause.Spell when string.Equals(entry.SourceCardId, NanoMachineRules.CardId, StringComparison.OrdinalIgnoreCase) => After333Localization.T("battle.cause_nano"),
                BattleValueChangeCause.Spell when string.Equals(entry.SourceCardId, HPPotionRules.CardId, StringComparison.OrdinalIgnoreCase) => After333Localization.T("battle.cause_hp_potion"),
                BattleValueChangeCause.Spell when string.Equals(entry.SourceCardId, FastingPillRules.CardId, StringComparison.OrdinalIgnoreCase) => After333Localization.T("battle.cause_fasting_pill"),
                BattleValueChangeCause.Spell when string.Equals(entry.SourceCardId, R320Rules.CardId, StringComparison.OrdinalIgnoreCase) => After333Localization.T("battle.cause_r320"),
                _ => After333Localization.T("battle.cause_card")
            };
            return After333Localization.Tf("battle.log_healed",
                causeText,
                FormatPossessiveOwner(entry.TargetOwnerId),
                targetName,
                FormatHpHistory(entry.TargetHpHistory, removed: false, damagePrevented: false));
        }

        private static string FormatHpHistory(
            IReadOnlyList<int> hpHistory,
            bool removed,
            bool damagePrevented,
            bool invinciblePrevented = false)
        {
            if (hpHistory == null || hpHistory.Count == 0)
            {
                return "-";
            }

            var values = new string[hpHistory.Count];
            for (var index = 0; index < hpHistory.Count; index++)
            {
                values[index] = Math.Max(0, hpHistory[index]).ToString();
            }

            var text = string.Join("→", values);
            if (removed || hpHistory[hpHistory.Count - 1] <= 0)
            {
                return After333Localization.Tf("battle.log_hp_defeated", text);
            }

            // User decision 2026-12-08: an Invincible stop reads "무적"; other prevented cases keep "방어됨".
            if (!damagePrevented) return text;
            return After333Localization.Tf(invinciblePrevented ? "battle.log_hp_invincible" : "battle.log_hp_blocked", text);
        }

        private static string ResolveCardName(string cardId, Func<string, string> resolver)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return After333Localization.T("battle.card_generic");
            }

            if (string.Equals(cardId, "Master", StringComparison.OrdinalIgnoreCase))
            {
                return After333Localization.T("battle.master");
            }

            var resolved = resolver?.Invoke(cardId);
            return string.IsNullOrWhiteSpace(resolved) ? cardId : resolved;
        }

        private static string FormatOwner(PlayerId ownerId) =>
            After333Localization.T(ownerId == PlayerId.Player ? "battle.owner_player" : "battle.owner_opponent");

        private static string FormatActor(PlayerId ownerId) =>
            After333Localization.T(ownerId == PlayerId.Player ? "battle.actor_player" : "battle.actor_opponent");

        private static string FormatPossessiveOwner(PlayerId ownerId) =>
            After333Localization.T(ownerId == PlayerId.Player ? "battle.possessive_player" : "battle.possessive_opponent");

        private static string FormatCoord(TileCoordDto coord) =>
            coord == null ? "(-,-)" : $"({coord.Column},{coord.Row})";

        private static string FormatResource(BattleCombatLogResourceType resourceType)
        {
            return resourceType switch
            {
                BattleCombatLogResourceType.Mana => After333Localization.T("battle.resource_mana"),
                BattleCombatLogResourceType.Qi => After333Localization.T("battle.resource_qi"),
                BattleCombatLogResourceType.Power => After333Localization.T("battle.resource_power"),
                BattleCombatLogResourceType.Gold => After333Localization.T("battle.resource_gold"),
                _ => After333Localization.T("battle.resource_generic")
            };
        }

        private static string FormatDamageType(DamageType damageType)
        {
            return damageType switch
            {
                DamageType.Physical => After333Localization.T("battle.damage_type_physical"),
                DamageType.Magic => After333Localization.T("battle.damage_type_magic"),
                DamageType.Fixed => After333Localization.T("battle.damage_type_fixed"),
                _ => After333Localization.T("battle.damage_type_effect")
            };
        }

        private static string AppendSubjectParticle(string text) => AppendKoreanParticle(text, '\uC774', '\uAC00');

        private static string AppendObjectParticle(string text) => AppendKoreanParticle(text, '\uC744', '\uB97C');

        // 이/가 and 을/를 belong to the Korean sentences only.
        private static string AppendKoreanParticle(string text, char afterConsonant, char afterVowel) =>
            After333Localization.CurrentLanguage == GameLanguage.Korean
                ? $"{text}{(HasFinalConsonant(text) ? afterConsonant : afterVowel)}"
                : text;

        private static bool HasFinalConsonant(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            for (var index = text.Length - 1; index >= 0; index--)
            {
                var character = text[index];
                if (char.IsWhiteSpace(character))
                {
                    continue;
                }

                return character >= '\uAC00' && character <= '\uD7A3' &&
                       (character - '\uAC00') % 28 != 0;
            }

            return false;
        }
    }
}
