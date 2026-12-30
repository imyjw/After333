using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    public sealed class SpellService
    {
        private const string DaehwandanEffectId = DaehwandanCardRules.EffectId;
        private const string CheonraJimangEffectId = "cheonra_jimang";
        private const string FirewallEffectId = "firewall";

        private static readonly object SharedRandomSync = new object();
        private static readonly Random SharedRandom = new Random();

        private readonly ICardDefinitionProvider _cardDefinitionProvider;
        private readonly ICardUpgradeLevelProvider _cardUpgradeLevelProvider = ZeroCardUpgradeLevelProvider.Instance;
        private readonly Func<int, int, int> _randomRange = DefaultRandomRange;
        private readonly SummonService _summonService = new SummonService();

        public SpellService()
        {
        }

        public SpellService(ICardDefinitionProvider cardDefinitionProvider)
            : this(cardDefinitionProvider, ZeroCardUpgradeLevelProvider.Instance, null)
        {
        }

        public SpellService(
            ICardDefinitionProvider cardDefinitionProvider,
            ICardUpgradeLevelProvider cardUpgradeLevelProvider,
            Func<int, int, int> randomRange = null)
        {
            _cardDefinitionProvider = cardDefinitionProvider ?? throw new ArgumentNullException(nameof(cardDefinitionProvider));
            _cardUpgradeLevelProvider = cardUpgradeLevelProvider ?? ZeroCardUpgradeLevelProvider.Instance;
            _randomRange = randomRange ?? DefaultRandomRange;
        }

        private static int DefaultRandomRange(int minInclusive, int maxExclusive)
        {
            lock (SharedRandomSync)
            {
                return SharedRandom.Next(minInclusive, maxExclusive);
            }
        }

        public void CastDamageSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId = null)
        {
            var definition = GetRequiredDefinition<DamageSpellCardDefinition>(cardId);
            CastResolvedDamageSpell(
                battleState,
                casterId,
                cardId,
                targetOwnerId,
                targetCoord,
                CardLevelSpellRules.ApplyDamageBonus(
                    definition.Damage,
                    _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId)),
                definition.DamageType,
                definition.Cost,
                handCardRuntimeId);
        }

        public void CastDamageSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            int damage,
            DamageType damageType = DamageType.Magic)
        {
            CastResolvedDamageSpell(
                battleState,
                casterId,
                cardId,
                targetOwnerId,
                targetCoord,
                damage,
                damageType,
                new ResourceSet(),
                handCardRuntimeId: null);
        }

        public void CastPersistentResourceSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            string handCardRuntimeId = null)
        {
            var definition = GetRequiredDefinition<PersistentResourceSpellCardDefinition>(cardId);
            CastResolvedPersistentResourceSpell(
                battleState,
                casterId,
                cardId,
                definition.EffectId,
                definition.TurnStartResourceGain,
                definition.EndConditionText,
                definition.Cost,
                definition.OwnerTurnStartsRemaining,
                handCardRuntimeId);
        }

        public void CastPersistentResourceSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            string effectId,
            ResourceSet turnStartResourceGain,
            string endConditionText,
            int ownerTurnStartsRemaining = 0)
        {
            CastResolvedPersistentResourceSpell(
                battleState,
                casterId,
                cardId,
                effectId,
                turnStartResourceGain,
                endConditionText,
                new ResourceSet(),
                ownerTurnStartsRemaining,
                handCardRuntimeId: null);
        }

        public void CastScriptedSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            string handCardRuntimeId = null)
        {
            CastResolvedScriptedSpell(
                battleState,
                casterId,
                cardId,
                hasTarget: false,
                PlayerId.Player,
                default(TileCoord),
                handCardRuntimeId);
        }

        public void CastScriptedSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId = null)
        {
            CastResolvedScriptedSpell(
                battleState,
                casterId,
                cardId,
                hasTarget: true,
                targetOwnerId,
                targetCoord,
                handCardRuntimeId);
        }

        public void CastWeaponSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId = null,
            bool hasDeployTarget = false,
            PlayerId deployTargetOwnerId = default,
            TileCoord deployTargetCoord = default)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Weapon card id is required.", nameof(cardId));
            }

            var definition = GetRequiredDefinition<WeaponSpellCardDefinition>(cardId);
            ValidateSpellCastPhase(battleState, casterId);

            if (!WeaponRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
            {
                throw new InvalidOperationException("자신의 마스터만 지정할 수 있습니다.");
            }

            DeployEffectService.ValidateTargetBeforePlay(
                battleState,
                casterId,
                definition.CardId,
                hasDeployTarget,
                deployTargetOwnerId,
                deployTargetCoord);

            var caster = battleState.GetPlayer(casterId);
            var targetMaster = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(caster, cardId, definition.Cost, handCardRuntimeId);

            var resolvedAttack = WeaponRules.ResolveAttack(
                definition.CardId,
                definition.Attack,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));

            var replacedWeapon = targetMaster.EquipWeapon(
                definition.CardId,
                resolvedAttack,
                definition.Durability,
                definition.AttackType,
                definition.DamageType,
                definition.SciencePowerUpkeep,
                definition.HasLifeSteal,
                definition.HasPurify);

            if (replacedWeapon != null)
            {
                battleState.RecordWeaponEvent(new BattleWeaponEvent(
                    BattleWeaponEventKind.Broken,
                    casterId,
                    replacedWeapon.CardId,
                    targetMaster.Position,
                    replacedWeapon.AttackBonus,
                    0,
                    replacedWeapon.MaxDurability,
                    replacedWeapon.AttackType,
                    replacedWeapon.DamageType,
                    wasReplaced: true));
            }

            battleState.RecordWeaponEvent(new BattleWeaponEvent(
                BattleWeaponEventKind.Equipped,
                casterId,
                definition.CardId,
                targetMaster.Position,
                resolvedAttack,
                definition.Durability,
                definition.Durability,
                definition.AttackType,
                definition.DamageType,
                wasReplaced: replacedWeapon != null));

            DeployEffectService.ResolveWeaponDeploy(
                battleState,
                casterId,
                definition.CardId,
                hasDeployTarget,
                deployTargetOwnerId,
                deployTargetCoord);
        }

        private static void ValidateSpellCastPhase(BattleState battleState, PlayerId casterId)
        {
            if (battleState == null)
            {
                throw new ArgumentNullException(nameof(battleState));
            }

            if (battleState.Phase != PhaseType.Main)
            {
                throw new InvalidOperationException("자신의 행동 턴에만 행동할 수 있습니다.");
            }

            if (battleState.ActivePlayerId != casterId)
            {
                throw new InvalidOperationException("자신의 턴에만 행동할 수 있습니다.");
            }
        }

        private void CastResolvedDamageSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            int damage,
            DamageType damageType,
            ResourceSet cost,
            string handCardRuntimeId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Spell card id is required.", nameof(cardId));
            }

            ValidateSpellCastPhase(battleState, casterId);

            var caster = battleState.GetPlayer(casterId);
            var targetBoard = battleState.GetBoard(targetOwnerId);
            var declaredTarget = targetBoard.GetOccupant(targetCoord);
            if (declaredTarget == null)
            {
                throw new InvalidOperationException("대상 타일이 비어있습니다.");
            }

            EnsureSingleTargetSpellCanTarget(casterId, targetOwnerId, declaredTarget);

            var resolvedDamage = SpellPowerRules.ApplyCurrent(
                battleState,
                casterId,
                damage,
                damageType);

            ConsumeSpellCard(caster, cardId, cost, handCardRuntimeId);

            var affectedTargets = new HashSet<OccupantState>();
            ApplyEffectDamageToDeclaredTarget(
                battleState,
                targetBoard,
                targetCoord,
                resolvedDamage,
                damageType,
                casterId,
                cardId,
                affectedTargets);

            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private void CastResolvedPersistentResourceSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            string effectId,
            ResourceSet turnStartResourceGain,
            string endConditionText,
            ResourceSet cost,
            int ownerTurnStartsRemaining,
            string handCardRuntimeId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Spell card id is required.", nameof(cardId));
            }

            if (string.IsNullOrWhiteSpace(effectId))
            {
                throw new ArgumentException("Persistent effect id is required.", nameof(effectId));
            }

            if (turnStartResourceGain == null)
            {
                throw new ArgumentNullException(nameof(turnStartResourceGain));
            }

            if (string.IsNullOrWhiteSpace(endConditionText))
            {
                throw new ArgumentException("Persistent spell end condition text is required.", nameof(endConditionText));
            }

            if (ownerTurnStartsRemaining < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ownerTurnStartsRemaining));
            }

            ValidateSpellCastPhase(battleState, casterId);

            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, cost, handCardRuntimeId);

            battleState.PersistentEffects.Add(new PersistentEffectState(
                sourceCardId: cardId,
                ownerId: casterId,
                effectId: effectId,
                appliedTurn: battleState.TurnNumber,
                endConditionText: endConditionText,
                turnStartResourceGain: turnStartResourceGain.Clone(),
                ownerTurnStartsRemaining: ownerTurnStartsRemaining,
                totalTriggers: ownerTurnStartsRemaining));
        }

        private void CastResolvedScriptedSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            bool hasTarget,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Spell card id is required.", nameof(cardId));
            }

            var definition = GetRequiredDefinition<ScriptedSpellCardDefinition>(cardId);
            ValidateSpellCastPhase(battleState, casterId);
            battleState.PersistentTriggerEvents.RemoveAll(trigger => trigger == null || !trigger.IsTurnEnd);

            switch (definition.EffectId)
            {
                case DaehwandanEffectId:
                    if (hasTarget)
                    {
                        throw new InvalidOperationException("This scripted spell does not use a board target.");
                    }

                    CastDaehwandan(battleState, casterId, definition, handCardRuntimeId);
                    return;

                case CheonraJimangEffectId:
                    if (!hasTarget)
                    {
                        throw new InvalidOperationException("This scripted spell requires a target.");
                    }

                    CastCheonraJimang(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        targetOwnerId,
                        targetCoord,
                        handCardRuntimeId);
                    return;

                case FirewallEffectId:
                    if (!hasTarget)
                    {
                        throw new InvalidOperationException("Firewall requires an enemy row target.");
                    }

                    CastFirewall(
                        battleState,
                        casterId,
                        cardId,
                        definition,
                        targetOwnerId,
                        targetCoord,
                        handCardRuntimeId);
                    return;

                case ClosedDoorTrainingRules.EffectId:
                {
                    if (hasTarget)
                        throw new InvalidOperationException("폐관수련은 대상을 지정하지 않습니다.");
                    ValidateSpellCastPhase(battleState, casterId);
                    var trainingMaster = battleState.GetPlayer(casterId).Master;
                    if (trainingMaster == null || !trainingMaster.IsAlive)
                        throw new InvalidOperationException("마스터가 살아있지 않습니다.");
                    if (trainingMaster.IsInClosedDoorTraining)
                        throw new InvalidOperationException("이미 폐관수련 중입니다.");
                    ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
                    trainingMaster.StartClosedDoorTraining(ClosedDoorTrainingRules.TurnEnds);
                    return;
                }

                case ManaPotionRules.EffectId:
                    if (hasTarget)
                        throw new InvalidOperationException("Mana Potion does not use a board target.");
                    var manaPotionBonus = ManaPotionRules.GetSpellPowerBonus(definition.EffectAmount,
                        _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
                    ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
                    battleState.PersistentEffects.Add(new PersistentEffectState(
                        sourceCardId: cardId,
                        ownerId: casterId,
                        effectId: ManaPotionRules.EffectId,
                        appliedTurn: battleState.TurnNumber,
                        endConditionText: "턴 종료 시",
                        turnStartResourceGain: new ResourceSet(),
                        spellPowerBonus: manaPotionBonus));
                    return;

                case ManaShieldRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastManaShield(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case AcupointSealRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastAcupointSeal(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case CryoGrenadeRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastCryoGrenade(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case WhitePhosphorusGrenadeRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastWhitePhosphorusGrenade(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case KillingStarRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastKillingStar(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case PrimordialQiRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastPrimordialQi(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case StalactiteMilkRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastStalactiteMilk(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case BioEnhancerRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastBioEnhancer(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case LifeInjectorRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastLifeInjector(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case JetpackRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastJetpack(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case StarAbsorbingTomeRules.EffectId:
                {
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    ValidateSpellCastPhase(battleState, casterId);
                    if (!StarAbsorbingTomeRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                        throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    var tomeTarget = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
                    // Qi 4 on a Unit, Qi 8 on a Master: the target decides the paid cost.
                    ConsumeSpellCard(battleState.GetPlayer(casterId), cardId,
                        StarAbsorbingTomeRules.GetCost(tomeTarget), handCardRuntimeId);
                    tomeTarget.GrantLifeSteal();
                    return;
                }

                case FormlessPoisionRules.EffectId:
                {
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    ValidateSpellCastPhase(battleState, casterId);
                    if (!FormlessPoisionRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                        throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    var poisonTarget = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
                    ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
                    OccupantDestructionService.DestroyOccupant(battleState, targetOwnerId, poisonTarget);
                    return;
                }

                case DisarmRules.EffectId:
                {
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    ValidateSpellCastPhase(battleState, casterId);
                    if (!DisarmRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                        throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    var disarmTarget = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
                    ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
                    var brokenWeapon = disarmTarget.BreakEquippedWeapon();
                    if (brokenWeapon != null)
                    {
                        battleState.RecordWeaponEvent(new BattleWeaponEvent(
                            BattleWeaponEventKind.Broken,
                            targetOwnerId,
                            brokenWeapon.CardId,
                            disarmTarget.Position,
                            brokenWeapon.AttackBonus,
                            0,
                            brokenWeapon.MaxDurability,
                            brokenWeapon.AttackType,
                            brokenWeapon.DamageType,
                            wasReplaced: false));
                    }
                    return;
                }

                case HPPotionRules.EffectId:
                case FastingPillRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastHPPotion(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case NanoMachineRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastNanoMachine(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case FlashbangRules.EffectId:
                    if (hasTarget) throw new InvalidOperationException("Flashbang does not use a board target.");
                    CastFlashbang(battleState, casterId, cardId, definition, handCardRuntimeId);
                    return;

                case EmpRules.EffectId:
                    if (hasTarget) throw new InvalidOperationException("EMP does not use a board target.");
                    CastEmp(battleState, casterId, cardId, definition, handCardRuntimeId);
                    return;

                case PlasmaShieldRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastPlasmaShield(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case FireSpearRules.EffectId:
                    if (!hasTarget) throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                    CastFireSpear(battleState, casterId, cardId, definition, targetOwnerId, targetCoord, handCardRuntimeId);
                    return;

                case MeteorRules.EffectId:
                    if (hasTarget) throw new InvalidOperationException("Meteor does not use a board target.");
                    CastMeteor(battleState, casterId, cardId, definition, handCardRuntimeId);
                    return;

                case EarthquakeRules.EffectId:
                    if (hasTarget) throw new InvalidOperationException("Earthquake does not use a board target.");
                    CastEarthquake(battleState, casterId, cardId, definition, handCardRuntimeId);
                    return;

                case NuclearRules.EffectId:
                    if (hasTarget) throw new InvalidOperationException("Nuclear does not use a board target.");
                    CastNuclear(battleState, casterId, cardId, definition, handCardRuntimeId);
                    return;

                case MayhemRules.EffectId:
                    if (hasTarget) throw new InvalidOperationException("Mayhem does not use a board target.");
                    CastMayhem(battleState, casterId, cardId, definition, handCardRuntimeId);
                    return;

                case TimedBombRules.EffectId:
                    if (hasTarget)
                    {
                        throw new InvalidOperationException("Timed Bomb does not use a board target.");
                    }

                    CastTimedBomb(
                        battleState,
                        casterId,
                        cardId,
                        definition,
                        handCardRuntimeId);
                    return;

                case BiochemicalBombRules.EffectId:
                    if (!hasTarget)
                    {
                        throw new InvalidOperationException("Biochemical Bomb requires an enemy 4x2 area target.");
                    }

                    CastBiochemicalBomb(
                        battleState,
                        casterId,
                        cardId,
                        definition,
                        targetOwnerId,
                        targetCoord,
                        handCardRuntimeId);
                    return;

                case JarOfGreedRules.EffectId:
                    if (hasTarget)
                        throw new InvalidOperationException("Jar of Greed does not use a board target.");
                    var drawCaster = battleState.GetPlayer(casterId);
                    ConsumeSpellCard(drawCaster, cardId, definition.Cost, handCardRuntimeId);
                    BattleDrawService.DrawCards(drawCaster, battleState, JarOfGreedRules.DrawCount, cardId);
                    return;

                case FrostStormRules.EffectId:
                    if (hasTarget)
                        throw new InvalidOperationException("Frost Storm does not use a board target.");
                    CastFrontRowUnitSummonSpell(
                        battleState,
                        casterId,
                        cardId,
                        definition,
                        handCardRuntimeId,
                        FrostRules.CardId,
                        FrostStormRules.NoEmptyTileErrorMessage,
                        FrostStormRules.GetSummonedFrostLevel);
                    return;

                case SupereruptionRules.EffectId:
                    if (hasTarget)
                        throw new InvalidOperationException("Supereruption does not use a board target.");
                    CastFrontRowUnitSummonSpell(
                        battleState,
                        casterId,
                        cardId,
                        definition,
                        handCardRuntimeId,
                        SupereruptionRules.SummonedUnitCardId,
                        SupereruptionRules.NoEmptyTileErrorMessage,
                        SupereruptionRules.GetSummonedIgnisLevel);
                    return;

                case PowerBankRules.EffectId:
                    if (hasTarget)
                    {
                        throw new InvalidOperationException("Power Bank does not use a board target.");
                    }

                    CastImmediateResourceSpell(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        new ResourceSet(mana: 0, qi: 0, power: PowerBankRules.PowerGain, gold: 0),
                        handCardRuntimeId);
                    return;

                case ManaStoneRules.EffectId:
                    if (hasTarget)
                    {
                        throw new InvalidOperationException("Mana Stone does not use a board target.");
                    }

                    CastImmediateResourceSpell(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        new ResourceSet(mana: ManaStoneRules.ManaGain, qi: 0, power: 0, gold: 0),
                        handCardRuntimeId);
                    return;

                case ManaStoneBundleRules.EffectId:
                    if (hasTarget)
                    {
                        throw new InvalidOperationException("Mana Stone Bundle does not use a board target.");
                    }

                    CastImmediateResourceSpell(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        new ResourceSet(mana: ManaStoneBundleRules.ManaGain, qi: 0, power: 0, gold: 0),
                        handCardRuntimeId);
                    return;

                case RandomBoxRules.EffectId:
                    if (hasTarget)
                    {
                        throw new InvalidOperationException("Random Box does not use a board target.");
                    }

                    var randomBoxRoll = _randomRange(0, RandomBoxRules.TotalWeight);
                    var randomBoxOutcome = RandomBoxRules.ResolveOutcome(randomBoxRoll);
                    CastImmediateResourceSpell(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        RandomBoxRules.CreateResourceGain(randomBoxOutcome),
                        handCardRuntimeId);
                    return;

                case GuRules.EffectId:
                    if (!hasTarget)
                    {
                        throw new InvalidOperationException("대상이 적 유닛이 아닙니다.");
                    }

                    CastGu(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        targetOwnerId,
                        targetCoord,
                        handCardRuntimeId);
                    return;

                case HuanShuRules.EffectId:
                    if (!hasTarget)
                    {
                        throw new InvalidOperationException("대상이 적 유닛이 아닙니다.");
                    }

                    CastHuanShu(
                        battleState,
                        casterId,
                        cardId,
                        definition.Cost,
                        targetOwnerId,
                        targetCoord,
                        handCardRuntimeId);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unsupported scripted spell effect id '{definition.EffectId}'.");
            }
        }

        private void CastFrontRowUnitSummonSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId,
            string summonedUnitCardId,
            string noEmptyTileErrorMessage,
            Func<int, int, int> resolveSummonedUnitLevel)
        {
            var summonCoords = FrostStormRules.FindSummonCoords(battleState, casterId);
            if (summonCoords.Count == 0)
            {
                throw new InvalidOperationException(noEmptyTileErrorMessage);
            }

            var unitDefinition = GetRequiredDefinition<UnitCardDefinition>(summonedUnitCardId);
            var spellUpgradeLevel = _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId);
            var summonedLevel = resolveSummonedUnitLevel(definition.EffectAmount, spellUpgradeLevel);
            var unitAttack = CardLevelStatRules.ApplyAttackBonus(unitDefinition.CardId, unitDefinition.Attack, summonedLevel);
            var unitMaxHp = CardLevelStatRules.ApplyHpBonus(unitDefinition.CardId, unitDefinition.Health, summonedLevel);

            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, definition.Cost, handCardRuntimeId);

            // Summon up to 3 units front-row first; spell-summoned units do not trigger hand-play SummonTrap.
            for (var i = 0; i < summonCoords.Count; i++)
            {
                var coord = summonCoords[i];
                var summonedUnit = new UnitState(
                    runtimeId: $"{casterId}-{unitDefinition.CardId}-{Guid.NewGuid():N}",
                    cardId: unitDefinition.CardId,
                    ownerId: casterId,
                    position: coord,
                    attackType: unitDefinition.AttackType,
                    attack: unitAttack,
                    maxHp: unitMaxHp,
                    canMove: unitDefinition.CanMove,
                    isScience: unitDefinition.IsScience,
                    sciencePowerUpkeep: unitDefinition.SciencePowerUpkeep,
                    turnStartResourceGain: unitDefinition.TurnStartResourceGain.Clone(),
                    maxAttacksPerTurn: unitDefinition.MaxAttacksPerTurn,
                    hitsPerAttack: unitDefinition.HitsPerAttack,
                    hasBerserker: unitDefinition.HasBerserker,
                    hasEndure: unitDefinition.HasEndure,
                    hasShielder: unitDefinition.HasShielder,
                    hasLifeSteal: unitDefinition.HasLifeSteal,
                    damageType: unitDefinition.DamageType,
                    physicalDefense: unitDefinition.PhysicalDefense,
                    magicDefense: unitDefinition.MagicDefense,
                    races: unitDefinition.Races,
                    hasRush: unitDefinition.HasRush,
                    hasHiding: unitDefinition.HasHiding,
                    hasFlying: unitDefinition.HasFlying,
                    spellPower: unitDefinition.SpellPower,
                    hasPiercing: unitDefinition.HasPiercing,
                    hasPurify: unitDefinition.HasPurify);

                _summonService.Summon(battleState, casterId, summonedUnit, coord);
                if (unitDefinition.HasRush)
                {
                    summonedUnit.HasSummoningSickness = false;
                }
            }
        }

        private void CastFireSpear(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!FireSpearRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");

            var baseDamage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            // Both cells are one simultaneous area hit, including a friendly target column.
            var damage = SpellPowerRules.ApplyCurrent(battleState, casterId, baseDamage, DamageType.Magic);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var board = battleState.GetBoard(targetOwnerId);
            var affected = new HashSet<OccupantState>();
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                var target = board.GetOccupant(new TileCoord(targetCoord.Column, row));
                if (target == null || !affected.Add(target)) continue;
                var actualDamage = DamageResolutionRules.ApplyEffectDamage(target, damage, DamageType.Magic);
                BattleValuePopupRecorder.RecordDamage(battleState, target, actualDamage,
                    BattleValueChangeCause.Spell, DamageType.Magic, casterId, sourceCardId: cardId);
            }
            // Area damage bypasses Shielder/Hiding; ordinary recipient protections still apply.
            // Process every direct packet before destruction chains, revival and Master outcome.
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private void CastManaShield(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!ManaShieldRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            var bonus = ManaShieldRules.GetDefenseBonus(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            // A permanent attributed stat buff: no damage, Shielder redirection, turn timer or hit event.
            target.ApplyCombatStatBuff(ManaShieldRules.CardId, magicDefenseBonus: bonus);
        }

        private void CastAcupointSeal(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!AcupointSealRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            target.ApplyStun(AcupointSealRules.StunTurnEnds);
        }

        private void CastCryoGrenade(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if ((targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI) ||
                !CryoGrenadeRules.IsValidTargetStart(targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");

            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var board = battleState.GetBoard(targetOwnerId);
            foreach (var occupant in board.EnumerateOccupants())
            {
                if (occupant != null &&
                    occupant.IsAlive &&
                    !occupant.IsSealbound &&
                    CryoGrenadeRules.ContainsColumn(targetCoord.Column, occupant.Position.Column))
                {
                    occupant.ApplyFreeze(CryoGrenadeRules.FreezeTurnEnds);
                }
            }
        }

        private void CastWhitePhosphorusGrenade(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if ((targetOwnerId != PlayerId.Player && targetOwnerId != PlayerId.AI) ||
                !WhitePhosphorusGrenadeRules.IsValidTargetStart(targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");

            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var damage = CardLevelSpellRules.ApplyDamageBonus(
                definition.Damage,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            var whitePhosphorusTriggers = definition.TriggerCount > 0
                ? definition.TriggerCount
                : WhitePhosphorusGrenadeRules.TriggerCount;
            battleState.PersistentEffects.Add(new PersistentEffectState(
                sourceCardId: cardId,
                ownerId: casterId,
                effectId: WhitePhosphorusGrenadeRules.EffectId,
                appliedTurn: battleState.TurnNumber,
                endConditionText: "Triggers at the next ten global turn ends, then expires.",
                turnStartResourceGain: new ResourceSet(),
                remainingTriggers: whitePhosphorusTriggers,
                effectDamage: damage,
                effectDamageType: DamageType.Physical,
                targetsOwnerBoard: targetOwnerId == casterId,
                targetStartColumn: targetCoord.Column,
                totalTriggers: whitePhosphorusTriggers));
        }

        private void CastKillingStar(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!KillingStarRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            // Baseline is the Current HP right now, so the grant itself never changes ATK.
            target.GrantBerserker();
        }

        private void CastStalactiteMilk(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!StalactiteMilkRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);

            target.ClearStatusDebuffs();
            foreach (var effect in battleState.PersistentEffects)
            {
                if (effect != null && !effect.IsExpired &&
                    string.Equals(effect.EffectId, CheonraJimangEffectId, StringComparison.Ordinal) &&
                    string.Equals(effect.TargetRuntimeId, target.RuntimeId, StringComparison.Ordinal))
                {
                    effect.Expire();
                }
            }

            var missingHp = Math.Max(0, target.MaxHp - target.CurrentHp);
            if (missingHp > 0)
            {
                BattleValuePopupRecorder.HealAndRecord(
                    battleState,
                    target,
                    missingHp,
                    BattleValueChangeCause.Spell,
                    casterId,
                    null,
                    StalactiteMilkRules.CardId);
            }
        }

        private void CastBioEnhancer(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!BioEnhancerRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            var bonus = BioEnhancerRules.GetAttackBonus(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            target.ApplyCombatStatBuff(BioEnhancerRules.CardId, attackBonus: bonus);
        }

        private void CastPrimordialQi(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!PrimordialQiRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var hpBefore = target.CurrentHp;
            var hpReduced = target.ApplyPrimordialQi(PrimordialQiRules.CardId);
            if (hpReduced > 0)
            {
                battleState.ValuePopupEvents.Add(new BattleValuePopupEvent(
                    target.RuntimeId,
                    target.OwnerId,
                    target.Position,
                    isHealing: false,
                    amount: hpReduced,
                    sourceOwnerId: casterId,
                    sourceRuntimeId: string.Empty,
                    sourceCardId: cardId,
                    cause: BattleValueChangeCause.Spell,
                    damageType: DamageType.None,
                    hpBefore: hpBefore,
                    hpAfter: target.CurrentHp));
            }
        }

        private void CastLifeInjector(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!LifeInjectorRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            var bonus = LifeInjectorRules.GetHealthBonus(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            target.ApplyCombatStatBuff(LifeInjectorRules.CardId, maxHpBonus: bonus);
        }

        private void CastJetpack(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!JetpackRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            target.GrantFlying();
        }

        private void CastHPPotion(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!HPPotionRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            var healAmount = HPPotionRules.GetHealAmount(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            // Capped at Max HP; a full-HP target is still a legal (wasted) cast, like StalactiteMilk.
            BattleValuePopupRecorder.HealAndRecord(
                battleState,
                target,
                healAmount,
                BattleValueChangeCause.Spell,
                casterId,
                null,
                cardId);
        }

        private void CastNanoMachine(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!NanoMachineRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            var healAmount = NanoMachineRules.GetHealAmount(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            target.AddNanoMachineHeal(healAmount);
        }

        private void CastFlashbang(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var targets = new List<OccupantState>(battleState.GetOpponentBoard(casterId).EnumerateOccupants());
            var affected = new HashSet<OccupantState>();
            foreach (var target in targets)
            {
                if (target == null || !target.IsAlive || target.IsSealbound || !affected.Add(target)) continue;
                target.RevealHiding();
                target.ApplyStun(FlashbangRules.StunTurnEnds);
            }
        }

        private void CastEmp(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var targets = new List<OccupantState>(battleState.GetOpponentBoard(casterId).EnumerateOccupants());
            var affected = new HashSet<OccupantState>();
            foreach (var target in targets)
            {
                if (!EmpRules.IsAffectedTarget(target) || !affected.Add(target)) continue;
                target.IsDrained = true;
            }
        }

        private void CastPlasmaShield(BattleState battleState, PlayerId casterId, string cardId,
            ScriptedSpellCardDefinition definition, PlayerId targetOwnerId, TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!PlasmaShieldRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
                throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            var bonus = PlasmaShieldRules.GetDefenseBonus(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            // A permanent attributed stat buff: no damage, Shielder redirection, turn timer or hit event.
            target.ApplyCombatStatBuff(PlasmaShieldRules.CardId, physicalDefenseBonus: bonus);
        }

        private void CastMeteor(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            var baseDamage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            // A simultaneous area hit reads current allied SpellPower once, then
            // gives its full bonus to each target before normal Magic mitigation.
            var damage = SpellPowerRules.ApplyCurrent(battleState, casterId, baseDamage, DamageType.Magic);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var targets = new List<OccupantState>(battleState.GetOpponentBoard(casterId).EnumerateOccupants());
            var affected = new HashSet<OccupantState>();
            foreach (var target in targets)
            {
                if (!affected.Add(target)) continue;
                var actualDamage = DamageResolutionRules.ApplyEffectDamage(target, damage, DamageType.Magic);
                BattleValuePopupRecorder.RecordDamage(battleState, target, actualDamage,
                    BattleValueChangeCause.Spell, DamageType.Magic, casterId, sourceCardId: cardId);
            }
            // Resolve every area packet before revival, destruction chains and Master defeat.
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private void CastEarthquake(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            var damage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            // Resolve each current enemy once, multiplying building damage before ordinary
            // physical mitigation. All packets land before destruction chains and Master defeat.
            var targets = new List<OccupantState>(battleState.GetOpponentBoard(casterId).EnumerateOccupants());
            var affected = new HashSet<OccupantState>();
            foreach (var target in targets)
            {
                if (!affected.Add(target)) continue;
                var incoming = target.Kind == OccupantKind.Building
                    ? checked(damage * EarthquakeRules.BuildingDamageMultiplier) : damage;
                var actualDamage = DamageResolutionRules.ApplyEffectDamage(target, incoming, DamageType.Physical);
                BattleValuePopupRecorder.RecordDamage(battleState, target, actualDamage,
                    BattleValueChangeCause.Spell, DamageType.Physical, casterId, sourceCardId: cardId);
            }
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private void CastMayhem(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            ValidateSpellCastPhase(battleState, casterId);
            if (!MayhemRules.CanCast(battleState))
            {
                throw new InvalidOperationException("공격 가능한 대상이 없습니다.");
            }

            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);

            // Snapshot initial Units + Masters on both boards (newly created summons like Zombie infection do not join).
            var participants = new List<OccupantState>();
            foreach (var board in new[] { battleState.PlayerBoard, battleState.AIBoard })
            {
                if (board == null) continue;
                foreach (var occupant in board.EnumerateOccupants())
                {
                    if (occupant != null &&
                        occupant.IsAlive &&
                        (occupant.Kind == OccupantKind.Unit || occupant.Kind == OccupantKind.Master))
                    {
                        participants.Add(occupant);
                    }
                }
            }

            // Uniform Fisher-Yates shuffle of attack order.
            for (var i = participants.Count - 1; i > 0; i--)
            {
                var swapIndex = _randomRange(0, i + 1);
                if (swapIndex < 0 || swapIndex > i)
                {
                    throw new InvalidOperationException("Mayhem random order selector returned an invalid index.");
                }

                var tmp = participants[i];
                participants[i] = participants[swapIndex];
                participants[swapIndex] = tmp;
            }

            var candidates = new List<OccupantState>();
            for (var i = 0; i < participants.Count; i++)
            {
                if (battleState.IsEnded)
                {
                    break;
                }

                var attacker = participants[i];
                if (attacker == null || !attacker.IsAlive)
                {
                    continue;
                }

                var attackerBoard = battleState.GetBoard(attacker.OwnerId);
                if (attackerBoard == null || !ReferenceEquals(attackerBoard.GetOccupant(attacker.Position), attacker))
                {
                    continue;
                }

                if (!MayhemRules.CanParticipateAsAttacker(attacker))
                {
                    continue;
                }

                candidates.Clear();
                MayhemRules.CollectRandomTargets(battleState, attacker, candidates);
                if (candidates.Count == 0)
                {
                    continue;
                }

                var targetIndex = _randomRange(0, candidates.Count);
                if (targetIndex < 0 || targetIndex >= candidates.Count)
                {
                    throw new InvalidOperationException("Mayhem random target selector returned an invalid index.");
                }

                var target = candidates[targetIndex];
                var step = AttackService.ExecuteForcedAttack(
                    battleState,
                    MayhemRules.EffectId,
                    attacker,
                    target.OwnerId,
                    target.Position,
                    maxExclusive => _randomRange(0, maxExclusive));
                if (step != null)
                {
                    battleState.RecordForcedAttackStep(step);
                }
            }
        }

        private void CastNuclear(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            var upgradeLevel = _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId);
            var damage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage, upgradeLevel);
            ConsumeSpellCard(battleState.GetPlayer(casterId), cardId, definition.Cost, handCardRuntimeId);
            var targetBoard = battleState.GetOpponentBoard(casterId);
            targetBoard.AddFalloutStack();

            // One enemy-wide packet per occupant, including the Master. All damage lands
            // before destruction chains and Master defeat; Fixed never receives SpellPower.
            var targets = new List<OccupantState>(targetBoard.EnumerateOccupants());
            foreach (var target in targets)
            {
                var actualDamage = DamageResolutionRules.ApplyEffectDamage(target, damage, DamageType.Fixed);
                BattleValuePopupRecorder.RecordDamage(battleState, target, actualDamage,
                    BattleValueChangeCause.Spell, DamageType.Fixed, casterId, sourceCardId: cardId);
            }
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }


        private void CastDaehwandan(
            BattleState battleState,
            PlayerId casterId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            var caster = battleState.GetPlayer(casterId);
            var bonus = DaehwandanCardRules.GetAttackBonus(definition.EffectAmount,
                _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId));
            ConsumeSpellCard(caster, definition.CardId, definition.Cost, handCardRuntimeId);
            caster.Master.ApplyCombatStatBuff(definition.CardId, attackBonus: bonus);
        }

        private static void CastCheonraJimang(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ResourceSet cost,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            var targetBoard = battleState.GetBoard(targetOwnerId);
            var target = targetBoard.GetOccupant(targetCoord);
            if (target == null)
            {
                throw new InvalidOperationException("대상 타일이 비어있습니다.");
            }

            if (target.Kind != OccupantKind.Unit)
            {
                throw new InvalidOperationException("이 대상에게는 사용할 수 없습니다.");
            }

            EnsureSingleTargetSpellCanTarget(casterId, targetOwnerId, target);

            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, cost, handCardRuntimeId);

            battleState.PersistentEffects.Add(new PersistentEffectState(
                sourceCardId: cardId,
                ownerId: casterId,
                effectId: CheonraJimangEffectId,
                appliedTurn: battleState.TurnNumber,
                endConditionText: "Destroy the marked unit at the start of your next turn.",
                turnStartResourceGain: new ResourceSet(),
                ownerTurnStartsRemaining: 0,
                targetRuntimeId: target.RuntimeId));
        }

        private static void CastGu(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ResourceSet cost,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!GuRules.TryFindDestination(battleState, casterId, out var destination))
            {
                throw new InvalidOperationException("고독을 사용하려면 내 필드에 빈 타일이 필요합니다.");
            }

            if (!GuRules.IsLegalTarget(battleState, casterId, targetOwnerId, targetCoord))
            {
                throw new InvalidOperationException(
                    "유효한 대상이 아닙니다.");
            }

            var targetBoard = battleState.GetBoard(targetOwnerId);
            var target = targetBoard.GetOccupant(targetCoord);
            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, cost, handCardRuntimeId);

            // Keep source-bound bonuses until both boards are assembled. A controlled
            // chieftain retains its own aura without a transient -10/+10 HP exchange.
            targetBoard.Remove(targetCoord, synchronizeAuras: false);
            target.TransferOwnership(casterId);
            target.SetBattleTurnContext(battleState.ActivePlayerId, battleState.TurnNumber);

            var canAttackImmediately = target.HasRush && !target.EffectsSuppressed;
            target.HasSummoningSickness = !canAttackImmediately;
            target.RemainingAttacksThisTurn = canAttackImmediately
                ? target.EffectiveMaxAttacksPerTurn
                : 0;

            var casterBoard = battleState.GetBoard(casterId);
            casterBoard.Place(destination, target, synchronizeAuras: false);
            targetBoard.RefreshOrcChieftainAuras();
            casterBoard.RefreshOrcChieftainAuras();
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
        }

        private static void CastHuanShu(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ResourceSet cost,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (!HuanShuRules.IsLegalTarget(
                    battleState,
                    casterId,
                    targetOwnerId,
                    targetCoord))
            {
                throw new InvalidOperationException(
                    "유효한 대상이 아닙니다.");
            }

            var target = battleState.GetBoard(targetOwnerId).GetOccupant(targetCoord);
            ConsumeSpellCard(
                battleState.GetPlayer(casterId),
                cardId,
                cost,
                handCardRuntimeId);
            target.ApplyHuanShu();
        }

        private void CastFirewall(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            var opponentId = battleState.GetOpponent(casterId).Id;
            if (targetOwnerId != casterId && targetOwnerId != opponentId)
            {
                throw new InvalidOperationException("Firewall can only target a row on either player's board.");
            }

            var targetBoard = battleState.GetBoard(targetOwnerId);
            if (!targetBoard.IsInside(targetCoord))
            {
                throw new InvalidOperationException("Firewall target row is outside the opponent board.");
            }

            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, definition.Cost, handCardRuntimeId);

            var upgradeLevel = _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId);
            var effectDamage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage, upgradeLevel);
            var effect = new PersistentEffectState(
                sourceCardId: cardId,
                ownerId: casterId,
                effectId: FirewallEffectId,
                appliedTurn: battleState.TurnNumber,
                endConditionText: "Deals damage immediately and at the next two turn starts, then expires.",
                turnStartResourceGain: new ResourceSet(),
                targetRow: targetCoord.Row,
                remainingTriggers: definition.TriggerCount,
                effectDamage: effectDamage,
                effectDamageType: definition.DamageType,
                targetsOwnerBoard: targetOwnerId == casterId,
                capturedSpellPower: 0,
                // The immediate hit counts as one trigger on top of the turn-start triggers.
                totalTriggers: definition.TriggerCount + 1);
            battleState.PersistentEffects.Add(effect);
            FirewallEffectService.Apply(battleState, effect, isTurnStart: false);
        }

        private void CastTimedBomb(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            string handCardRuntimeId)
        {
            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, definition.Cost, handCardRuntimeId);

            var upgradeLevel = _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId);
            var effectDamage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage, upgradeLevel);
            battleState.PersistentEffects.Add(new PersistentEffectState(
                sourceCardId: cardId,
                ownerId: casterId,
                effectId: TimedBombRules.EffectId,
                appliedTurn: battleState.TurnNumber,
                endConditionText: "Detonates at the third turn start after it is cast.",
                turnStartResourceGain: new ResourceSet(),
                remainingTriggers: definition.TriggerCount,
                effectDamage: effectDamage,
                effectDamageType: definition.DamageType,
                totalTriggers: definition.TriggerCount));
        }

        private void CastBiochemicalBomb(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ScriptedSpellCardDefinition definition,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string handCardRuntimeId)
        {
            if (targetOwnerId != battleState.GetOpponent(casterId).Id)
            {
                throw new InvalidOperationException("Biochemical Bomb can only target the opponent board.");
            }

            if (!BiochemicalBombRules.IsValidTargetStart(targetCoord))
            {
                throw new InvalidOperationException("Biochemical Bomb target must be the left or right 4x2 area.");
            }

            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, definition.Cost, handCardRuntimeId);

            var upgradeLevel = _cardUpgradeLevelProvider.GetUpgradeLevel(casterId, definition.CardId);
            var effectDamage = CardLevelSpellRules.ApplyDamageBonus(definition.Damage, upgradeLevel);
            battleState.PersistentEffects.Add(new PersistentEffectState(
                sourceCardId: cardId,
                ownerId: casterId,
                effectId: BiochemicalBombRules.EffectId,
                appliedTurn: battleState.TurnNumber,
                endConditionText: "Triggers at the next four global turn starts, then expires.",
                turnStartResourceGain: new ResourceSet(),
                remainingTriggers: definition.TriggerCount,
                effectDamage: effectDamage,
                effectDamageType: definition.DamageType,
                targetStartColumn: targetCoord.Column,
                capturedSpellPower: 0,
                totalTriggers: definition.TriggerCount));
        }

        private static void CastImmediateResourceSpell(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            ResourceSet cost,
            ResourceSet resourceGain,
            string handCardRuntimeId)
        {
            var caster = battleState.GetPlayer(casterId);
            ConsumeSpellCard(caster, cardId, cost, handCardRuntimeId);
            caster.Resources.Add(resourceGain);
            battleState.RecordResourceChange(new BattleResourceChangeEvent(
                casterId,
                cardId,
                gained: resourceGain));
        }

        private static void EnsureSingleTargetSpellCanTarget(
            PlayerId casterId,
            PlayerId targetOwnerId,
            OccupantState target)
        {
            if (target.IsSealbound)
            {
                throw new InvalidOperationException("봉인된 유닛은 대상이 될 수 없습니다.");
            }

            if (targetOwnerId != casterId && target.IsHiding)
            {
                throw new InvalidOperationException("은신한 유닛은 대상이 될 수 없습니다.");
            }
        }

        private static void ApplyEffectDamageToDeclaredTarget(
            BattleState battleState,
            BoardState targetBoard,
            TileCoord targetCoord,
            int damage,
            DamageType damageType,
            PlayerId casterId,
            string sourceCardId,
            ISet<OccupantState> affectedTargets)
        {
            var shielderInfo = ShielderService.Resolve(targetBoard, targetCoord);
            if (shielderInfo.IsProtected)
            {
                affectedTargets.Add(shielderInfo.Shielder);
                var shielderHpBefore = Math.Max(0, shielderInfo.Shielder.CurrentHp);
                var resolvedShielderDamage = DamageResolutionRules.ResolveIncomingDamage(
                    shielderInfo.Shielder,
                    damage,
                    damageType);
                var absorbedDamage = DamageResolutionRules.ApplyEffectDamage(
                    shielderInfo.Shielder,
                    damage,
                    damageType);
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    shielderInfo.Shielder,
                    absorbedDamage,
                    BattleValueChangeCause.Spell,
                    damageType,
                    casterId,
                    sourceCardId: sourceCardId);
                var remainingDamage = Math.Max(0, resolvedShielderDamage - shielderHpBefore);
                if (remainingDamage > 0)
                {
                    affectedTargets.Add(shielderInfo.OriginalTarget);
                    var overflowDamage = DamageResolutionRules.ApplyEffectDamage(
                        shielderInfo.OriginalTarget,
                        remainingDamage,
                        damageType);
                    BattleValuePopupRecorder.RecordDamage(
                        battleState,
                        shielderInfo.OriginalTarget,
                        overflowDamage,
                        BattleValueChangeCause.Spell,
                        damageType,
                        casterId,
                        sourceCardId: sourceCardId);
                }

                return;
            }

            affectedTargets.Add(shielderInfo.OriginalTarget);
            var actualDamage = DamageResolutionRules.ApplyEffectDamage(
                shielderInfo.OriginalTarget,
                damage,
                damageType);
            BattleValuePopupRecorder.RecordDamage(
                battleState,
                shielderInfo.OriginalTarget,
                actualDamage,
                BattleValueChangeCause.Spell,
                damageType,
                casterId,
                sourceCardId: sourceCardId);
        }

        private static void ConsumeSpellCard(
            PlayerState caster,
            string cardId,
            ResourceSet cost,
            string handCardRuntimeId)
        {
            if (!caster.Hand.Contains(cardId, handCardRuntimeId))
            {
                throw new InvalidOperationException("해당 카드가 핸드에 없습니다.");
            }

            if (!caster.Resources.CanAfford(cost))
            {
                throw new InvalidOperationException("자원이 부족합니다.");
            }

            caster.Resources.Spend(cost);
            if (!caster.Hand.Remove(cardId, handCardRuntimeId))
            {
                throw new InvalidOperationException("The selected spell card could not be consumed.");
            }
            caster.Discard.Add(cardId);
        }

        private TDefinition GetRequiredDefinition<TDefinition>(string cardId)
            where TDefinition : CardDefinition
        {
            if (_cardDefinitionProvider == null)
            {
                throw new InvalidOperationException("A card definition provider is required for definition-based spell casting.");
            }

            return _cardDefinitionProvider.GetRequired(cardId) as TDefinition
                ?? throw new InvalidOperationException("The specified spell card does not match the expected definition type.");
        }

    }
}
