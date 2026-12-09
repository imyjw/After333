#nullable enable
using System;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// Zero-allocation, hidden-information-safe state and action feature extractor shared between
    /// Unity runtime, .NET 8 PvpServer, and offline Self-Play trainer (Project333.AiTrainer).
    /// Strictly NEVER inspects opponent hidden hand card identities, deck order, or opponent traps.
    /// </summary>
    public static class AiStateFeatureExtractor
    {
        public const int LegacyFeatureCount = 88;
        public const int LegacyFeatureCount112 = 112;
        public const int LegacyFeatureCount136 = 136;
        public const int LegacyFeatureCount176 = 176;
        public const int FeatureCount = 184;
        public const int LegacyActionFeatureCount = 16;
        public const int LegacyActionFeatureCount28 = 28;
        public const int ActionFeatureCount = 44;

        private struct SideSummary
        {
            public float EffAtk;
            public float EffHp;
            public float ReadyAtk;
            public float GainWeighted;
            public float PowerGain;
            public int SciencePowerUpkeep;
            public int ExemptedUpkeep;
            public float TrappedHazardDamage;
            public float MasterBlockerHp;
            public float DebuffedCount;
            public int TrapCount;
            public int FalloutStacks;
            public int HandCount;
            public int DeckCount;
        }

        public static void Extract(
            BattleState state,
            ICardDefinitionProvider? provider,
            TargetingService targeting,
            float[] dst)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (dst == null || dst.Length < FeatureCount) throw new ArgumentException("Feature buffer too small.", nameof(dst));

            Array.Clear(dst, 0, FeatureCount);

            var aiMaster = state.AI.Master;
            var enemyMaster = state.Player.Master;
            var aiHp = Math.Max(0, aiMaster.CurrentHp);
            var enemyHp = Math.Max(0, enemyMaster.CurrentHp);

            // Global & Tempo features [0..7] (preserved bit-for-bit for 88-dim compatibility)
            var turn = Math.Max(1, state.TurnNumber);
            dst[0] = Clamp01(turn / 30f);
            dst[1] = turn <= 6 ? 1f : 0f;
            dst[2] = (turn > 6 && turn <= 15) ? 1f : 0f;
            dst[3] = turn > 15 ? 1f : 0f;
            dst[4] = ClampSigned((aiHp - enemyHp) / 333f);
            dst[5] = Clamp01(aiHp / 333f);
            dst[6] = Clamp01((100f - aiHp) / 100f);
            dst[7] = Clamp01((120f - enemyHp) / 120f);

            // Symmetric per-side board & economy features (preserved bit-for-bit):
            // AI side [8..43] (36 features), Player side [44..79] (36 features)
            var aiSide = ExtractSide(state, PlayerId.AI, targeting, dst, 8);
            var oppSide = ExtractSide(state, PlayerId.Player, targeting, dst, 44);

            // AI own-hand actionability & synergy features [80..87] (preserved bit-for-bit)
            ExtractOwnHandFeatures(state, provider, dst, 80, out var handRemoval, out var handDraw, out var handRamp);

            // Extended high-signal strategic features [88..111] (24 appended features; strictly hidden-info safe)
            // AI side [88..99]
            var aiRes = state.AI.Resources;
            var aiUpkeepDeficit = Math.Max(0f, aiSide.SciencePowerUpkeep - (aiRes.Power + aiSide.PowerGain + aiRes.Gold * 0.5f));
            dst[88] = Clamp01(aiSide.SciencePowerUpkeep / 10f);
            dst[89] = Clamp01(aiUpkeepDeficit / 6f);
            dst[90] = Clamp01(aiSide.HandCount / 10f);
            dst[91] = Clamp01(aiSide.DeckCount / 33f);
            dst[92] = Clamp01(aiSide.TrapCount / 4f);
            dst[93] = Clamp01(aiSide.FalloutStacks / 4f);
            dst[94] = Clamp01((aiSide.DebuffedCount + aiSide.TrappedHazardDamage / 40f) / 5f);
            dst[95] = Clamp01(aiSide.MasterBlockerHp / 100f);
            dst[96] = Clamp01(aiSide.ReadyAtk / Math.Max(1f, enemyHp));
            dst[97] = Clamp01(handRemoval / 4f);
            dst[98] = Clamp01(handDraw / 3f);
            dst[99] = Clamp01(handRamp / 4f);

            // Opponent public side [100..107] (strictly public counts & board only)
            var oppRes = state.Player.Resources;
            var oppUpkeepDeficit = Math.Max(0f, oppSide.SciencePowerUpkeep - (oppRes.Power + oppSide.PowerGain + oppRes.Gold * 0.5f));
            dst[100] = Clamp01(oppSide.SciencePowerUpkeep / 10f);
            dst[101] = Clamp01(oppUpkeepDeficit / 6f);
            dst[102] = Clamp01(oppSide.HandCount / 10f);
            dst[103] = Clamp01(oppSide.DeckCount / 33f);
            dst[104] = Clamp01(oppSide.TrapCount / 4f);
            dst[105] = Clamp01(oppSide.FalloutStacks / 4f);
            dst[106] = Clamp01((oppSide.DebuffedCount + oppSide.TrappedHazardDamage / 40f) / 5f);
            dst[107] = Clamp01(oppSide.MasterBlockerHp / 100f);

            // Explicit threat clock & board/economy differentials [108..111]
            dst[108] = Clamp01(oppSide.ReadyAtk / Math.Max(1f, aiHp));
            dst[109] = ClampSigned((aiSide.EffAtk - oppSide.EffAtk) / 180f);
            dst[110] = ClampSigned(((aiSide.EffHp - aiSide.TrappedHazardDamage) - (oppSide.EffHp - oppSide.TrappedHazardDamage)) / 300f);
            dst[111] = ClampSigned(((aiSide.GainWeighted + aiSide.ExemptedUpkeep * 0.9f) - (oppSide.GainWeighted + oppSide.ExemptedUpkeep * 0.9f)) / 8f);

            // Key card-identity & archetype board presence [112..135] (12 AI + 12 Opponent; public board & active effects only)
            ExtractArchetypePresence(state, PlayerId.AI, dst, 112);
            ExtractArchetypePresence(state, PlayerId.Player, dst, 124);

            // Phase-3 Spatial 5-column confrontation features [136..165] (6 per column, AI col c facing Opp col 4-c)
            // + Macro trap/PowerPlant/AoE/durability features [166..175] (strictly hidden-info safe).
            ExtractSpatialAndMacroFeatures(state, provider, aiSide, oppSide, dst, 136);

            // Package-E Public Threat, TimedBomb Chain, Liquid Budget, Trap Readiness & Phase features [176..183]
            // (strictly hidden-information safe; never inspects opponent hand IDs, deck, or enemy traps).
            ExtractPackageEThreatFeatures(state, provider, targeting, dst, 176);
        }

        internal static void DetectPublicOpponentCivilizationSignals(
            BattleState state,
            ICardDefinitionProvider? provider,
            out float murimSignal,
            out float scienceSignal,
            out float fantasySignal)
        {
            var opp = state.Player;
            var res = opp.Resources;
            murimSignal = res.Qi >= 2 ? 1.0f : res.Qi >= 1 ? 0.7f : 0f;
            scienceSignal = res.Power >= 2 ? 1.0f : res.Power >= 1 ? 0.7f : 0f;
            fantasySignal = res.Mana >= 2 ? 1.0f : res.Mana >= 1 ? 0.7f : 0f;

            foreach (var occ in state.PlayerBoard.EnumerateOccupants())
            {
                if (occ == null || (!occ.IsAlive && !occ.IsDemonKingRevivalPending) || occ is MasterState) continue;
                var gain = occ.TurnStartResourceGain;
                if (gain.Qi > 0) murimSignal = Math.Max(murimSignal, 1.0f);
                if (gain.Power > 0) scienceSignal = Math.Max(scienceSignal, 1.0f);
                if (gain.Mana > 0) fantasySignal = Math.Max(fantasySignal, 1.0f);

                if (occ is UnitState u && (u.IsScience || u.SciencePowerUpkeep > 0 || u.HasRace(UnitRace.Robot)))
                    scienceSignal = Math.Max(scienceSignal, 1.0f);
                else if (occ is BuildingState b && b.SciencePowerUpkeep > 0)
                    scienceSignal = Math.Max(scienceSignal, 1.0f);

                if (occ.EffectiveSpellPower > 0 ||
                    occ.CardId == "RedDragon" || occ.CardId == "BlueDragon" || occ.CardId == "GreenDragon" ||
                    occ.CardId == "ManaPond" || occ.CardId == MagicAmplificationCircleRules.CardId || occ.CardId == "ManaCannon")
                    fantasySignal = Math.Max(fantasySignal, 1.0f);
                else if (occ.CardId == PowerPlantRules.CardId || occ.CardId == PowerSatelliteRules.CardId ||
                         occ.CardId == GigaFactoryRules.CardId || occ.CardId == NuclearPowerPlantRules.CardId ||
                         occ.CardId == "RobotFactory")
                    scienceSignal = Math.Max(scienceSignal, 1.0f);
                else if (occ.CardId == MurimGrandStrategistRules.CardId || occ.CardId == GaebangChiefRules.CardId ||
                         occ.CardId == GaebangBranchRules.CardId || occ.CardId == InnRules.CardId ||
                         occ.CardId == MasterAssassinRules.CardId || occ.CardId == "Sangun" || occ.CardId == "Gwangma" ||
                         occ.CardId.StartsWith("Shaolin", StringComparison.Ordinal) ||
                         occ.CardId.StartsWith("Emei", StringComparison.Ordinal) ||
                         occ.CardId.StartsWith("Huashan", StringComparison.Ordinal))
                    murimSignal = Math.Max(murimSignal, 1.0f);

                if (provider != null && !string.IsNullOrEmpty(occ.CardId) &&
                    (murimSignal < 1.0f || scienceSignal < 1.0f || fantasySignal < 1.0f))
                {
                    AccumulatePublicCardCivSignal(provider, occ.CardId, ref murimSignal, ref scienceSignal, ref fantasySignal, 1.0f);
                }
            }

            // Publicly visible persistent effects cast by the opponent
            foreach (var eff in state.PersistentEffects)
            {
                if (eff == null || eff.IsExpired || eff.OwnerId != PlayerId.Player) continue;
                if (eff.TurnStartResourceGain.Qi > 0) murimSignal = Math.Max(murimSignal, 1.0f);
                if (eff.TurnStartResourceGain.Power > 0) scienceSignal = Math.Max(scienceSignal, 1.0f);
                if (eff.TurnStartResourceGain.Mana > 0) fantasySignal = Math.Max(fantasySignal, 1.0f);
                if (provider != null && !string.IsNullOrEmpty(eff.SourceCardId))
                    AccumulatePublicCardCivSignal(provider, eff.SourceCardId, ref murimSignal, ref scienceSignal, ref fantasySignal, 1.0f);
            }

            // Public discard pile (preserved in AiBattleStateCopy; strictly never inspects hidden Hand or Deck)
            if (provider != null && (murimSignal < 1.0f || scienceSignal < 1.0f || fantasySignal < 1.0f))
            {
                var discardIds = opp.Discard.CardIds;
                for (var i = 0; i < discardIds.Count; i++)
                {
                    AccumulatePublicCardCivSignal(provider, discardIds[i], ref murimSignal, ref scienceSignal, ref fantasySignal, 0.9f);
                    if (murimSignal >= 0.9f && scienceSignal >= 0.9f && fantasySignal >= 0.9f) break;
                }
            }
        }

        private static void AccumulatePublicCardCivSignal(
            ICardDefinitionProvider provider,
            string cardId,
            ref float murimSignal,
            ref float scienceSignal,
            ref float fantasySignal,
            float strength)
        {
            if (string.IsNullOrEmpty(cardId) || cardId == AiBattleStateCopy.UnknownCardId) return;
            try
            {
                var def = provider.GetRequired(cardId);
                if (def.Cost.Qi > 0) murimSignal = Math.Max(murimSignal, strength);
                if (def.Cost.Power > 0) scienceSignal = Math.Max(scienceSignal, strength);
                if (def.Cost.Mana > 0) fantasySignal = Math.Max(fantasySignal, strength);
                if (def is UnitCardDefinition u)
                {
                    if (u.IsScience || u.SciencePowerUpkeep > 0) scienceSignal = Math.Max(scienceSignal, strength);
                    if (u.TurnStartResourceGain != null)
                    {
                        if (u.TurnStartResourceGain.Qi > 0) murimSignal = Math.Max(murimSignal, strength);
                        if (u.TurnStartResourceGain.Power > 0) scienceSignal = Math.Max(scienceSignal, strength);
                        if (u.TurnStartResourceGain.Mana > 0) fantasySignal = Math.Max(fantasySignal, strength);
                    }
                }
                else if (def is BuildingCardDefinition b)
                {
                    if (b.SciencePowerUpkeep > 0) scienceSignal = Math.Max(scienceSignal, strength);
                    if (b.TurnStartResourceGain != null)
                    {
                        if (b.TurnStartResourceGain.Qi > 0) murimSignal = Math.Max(murimSignal, strength);
                        if (b.TurnStartResourceGain.Power > 0) scienceSignal = Math.Max(scienceSignal, strength);
                        if (b.TurnStartResourceGain.Mana > 0) fantasySignal = Math.Max(fantasySignal, strength);
                    }
                }
            }
            catch { }
        }

        private static void ExtractPackageEThreatFeatures(
            BattleState state,
            ICardDefinitionProvider? provider,
            TargetingService targeting,
            float[] dst,
            int offset)
        {
            // [176..177]: Imminent TimedBomb + deterministic NuclearPowerPlant chain damage threatening each side.
            var enemyBombDmgOnAi = AiPositionEvaluator.ComputeImminentTimedBombDamageOnVictim(state, PlayerId.Player);
            var aiBombDmgOnEnemy = AiPositionEvaluator.ComputeImminentTimedBombDamageOnVictim(state, PlayerId.AI);

            // [178..180]: Public opponent civilization finisher threat readiness (Gu / Nuclear / Meteor-RedDragon).
            DetectPublicOpponentCivilizationSignals(state, provider, out var murimSig, out var sciSig, out var fantSig);
            var opp = state.Player;
            var oppRes = opp.Resources;
            var oppHandFactor = opp.Hand.Count >= 1 ? Math.Min(1f, opp.Hand.Count / 3f) : 0f;

            var oppBoardCount = 0;
            foreach (var occ in state.PlayerBoard.EnumerateOccupants())
                if (occ != null && occ.IsAlive) oppBoardCount++;

            float aiTopUnitPower = 0f;
            foreach (var occ in state.AIBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ.Kind != OccupantKind.Unit || occ.IsInvincible || occ.IsSealbound) continue;
                var p = Math.Max(0, occ.Attack) * Math.Max(1, occ.EffectiveHitsPerAttack) + Math.Max(0, occ.CurrentHp) * 0.5f;
                if (p > aiTopUnitPower) aiTopUnitPower = p;
            }
            var guPayReady = Clamp01((oppRes.Qi + oppRes.Gold - 6f) / 4f);
            var guBoardSpace = oppBoardCount < BoardState.ColumnCount * BoardState.RowCount ? 1f : 0.2f;
            var guThreat = oppHandFactor * guPayReady * (0.35f + 0.65f * murimSig) * Clamp01(aiTopUnitPower / 110f) * guBoardSpace;

            var nucPayReady = Clamp01((oppRes.Power + oppRes.Gold - 10f) / 5f);
            var nucThreat = oppHandFactor * nucPayReady * (0.35f + 0.65f * sciSig);

            var meteorPayReady = Clamp01((oppRes.Mana + oppRes.Gold - 6f) / 6f);
            var meteorThreat = oppHandFactor * meteorPayReady * (0.35f + 0.65f * fantSig);

            // [181]: Public spendable liquid-resource advantage (Gold + Max civ currency determines high-cost finisher reach).
            var aiRes = state.AI.Resources;
            var aiLiquid = aiRes.Gold + Math.Max(aiRes.Mana, Math.Max(aiRes.Qi, aiRes.Power));
            var oppLiquid = oppRes.Gold + Math.Max(oppRes.Mana, Math.Max(oppRes.Qi, oppRes.Power));

            // [182]: AI armed-trap immediate defense coverage vs live visible enemy threats (positive=covered, negative=unaffordable under attack).
            float maxEnemyAttackThreat = 0f;
            float maxEnemyMasterThreat = 0f;
            var aiMaster = state.AI.Master;
            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
            {
                if (enemy == null || !enemy.IsAlive || enemy.Kind == OccupantKind.Building || enemy.CannotAttack || enemy.Attack <= 0) continue;
                var atk = enemy.Attack * Math.Max(1, enemy.EffectiveHitsPerAttack);
                if (atk > maxEnemyAttackThreat) maxEnemyAttackThreat = atk;
                if (targeting.CanTarget(state, enemy.OwnerId, enemy.Position, aiMaster.Position) && atk > maxEnemyMasterThreat)
                    maxEnemyMasterThreat = atk;
            }
            float trapDefenseScore = 0f;
            foreach (var trap in state.ArmedTraps)
            {
                if (trap == null || trap.OwnerId != PlayerId.AI) continue;
                var affordable = aiRes.CanAfford(trap.ActivationCost);
                float liveThreat = trap.TriggerType == TrapTriggerType.EnemyUnitSummoned
                    ? (opp.Hand.Count >= 1 ? 30f : 0f)
                    : (trap.TriggerType == TrapTriggerType.EnemyUnitAttacksOccupant || trap.TriggerType == TrapTriggerType.EnemyUnitAttacksUnit)
                        ? maxEnemyAttackThreat
                        : maxEnemyMasterThreat;
                if (affordable)
                    trapDefenseScore += Math.Min(60f, liveThreat);
                else if (liveThreat >= 20f)
                    trapDefenseScore -= Math.Min(45f, liveThreat * 0.75f);
            }

            // [183]: Combined game-phase urgency clock (turn progression + lowest master HP crisis intensity).
            var turn = Math.Max(1, state.TurnNumber);
            var minMasterHp = Math.Min(Math.Max(0, state.AI.Master.CurrentHp), Math.Max(0, state.Player.Master.CurrentHp));
            var phaseUrgency = Math.Max(turn / 30f, 1f - minMasterHp / 333f);

            dst[offset + 0] = Clamp01(enemyBombDmgOnAi / 120f);
            dst[offset + 1] = Clamp01(aiBombDmgOnEnemy / 120f);
            dst[offset + 2] = Clamp01(guThreat);
            dst[offset + 3] = Clamp01(nucThreat);
            dst[offset + 4] = Clamp01(meteorThreat);
            dst[offset + 5] = ClampSigned((aiLiquid - oppLiquid) / 14f);
            dst[offset + 6] = ClampSigned(trapDefenseScore / 80f);
            dst[offset + 7] = Clamp01(phaseUrgency);
        }

        private static void ExtractSpatialAndMacroFeatures(
            BattleState state,
            ICardDefinitionProvider? provider,
            SideSummary aiSide,
            SideSummary oppSide,
            float[] dst,
            int offset)
        {
            var aiBoard = state.AIBoard;
            var oppBoard = state.PlayerBoard;
            var aiColCounts = new int[BoardState.ColumnCount];
            var oppColCounts = new int[BoardState.ColumnCount];

            for (var c = 0; c < BoardState.ColumnCount; c++)
            {
                var oppCol = BoardState.ColumnCount - 1 - c;
                var aiFront = aiBoard.GetOccupant(new TileCoord(c, 0));
                var aiRear = aiBoard.GetOccupant(new TileCoord(c, 1));
                var oppFront = oppBoard.GetOccupant(new TileCoord(oppCol, 0));
                var oppRear = oppBoard.GetOccupant(new TileCoord(oppCol, 1));

                var aiFrontScore = 0f;
                if (aiFront != null && aiFront.IsAlive)
                {
                    if (!(aiFront is MasterState)) aiColCounts[c]++;
                    aiFrontScore = aiFront.CurrentHp / 90f + (!aiFront.DoesNotBlockFrontRow ? 0.15f : 0f);
                }

                var aiRearScore = 0f;
                if (aiRear != null && aiRear.IsAlive)
                {
                    if (!(aiRear is MasterState)) aiColCounts[c]++;
                    var role = (AiPositionEvaluator.IsResourceProducer(aiRear) || PowerSatelliteRules.IsActiveSource(aiRear)) ? 30f
                        : (aiRear is MasterState ? 25f : 0f);
                    aiRearScore = (Math.Max(0, aiRear.Attack) * Math.Max(1, aiRear.EffectiveHitsPerAttack) + role) / 90f;
                }

                var oppFrontScore = 0f;
                if (oppFront != null && oppFront.IsAlive)
                {
                    if (!(oppFront is MasterState)) oppColCounts[oppCol]++;
                    oppFrontScore = oppFront.CurrentHp / 90f + (!oppFront.DoesNotBlockFrontRow ? 0.15f : 0f);
                }

                var oppRearScore = 0f;
                if (oppRear != null && oppRear.IsAlive)
                {
                    if (!(oppRear is MasterState)) oppColCounts[oppCol]++;
                    var role = (AiPositionEvaluator.IsResourceProducer(oppRear) || PowerSatelliteRules.IsActiveSource(oppRear)) ? 30f
                        : (oppRear is MasterState ? 25f : 0f);
                    oppRearScore = (Math.Max(0, oppRear.Attack) * Math.Max(1, oppRear.EffectiveHitsPerAttack) + role) / 90f;
                }

                var aiColHaz = CountColumnHazardTicks(state, PlayerId.AI, c);
                var oppColHaz = CountColumnHazardTicks(state, PlayerId.Player, oppCol);

                var aiColPow = ColumnCombatPower(aiFront) + ColumnCombatPower(aiRear);
                var oppColPow = ColumnCombatPower(oppFront) + ColumnCombatPower(oppRear);
                var aiSpec = ((aiFront != null && (PowerSatelliteRules.IsActiveSource(aiFront) || R320Rules.IsR320(aiFront))) ||
                              (aiRear != null && (PowerSatelliteRules.IsActiveSource(aiRear) || R320Rules.IsR320(aiRear)))) ? 0.25f : 0f;
                var oppSpec = ((oppFront != null && (PowerSatelliteRules.IsActiveSource(oppFront) || R320Rules.IsR320(oppFront))) ||
                               (oppRear != null && (PowerSatelliteRules.IsActiveSource(oppRear) || R320Rules.IsR320(oppRear)))) ? 0.25f : 0f;

                var b = offset + c * 6;
                dst[b + 0] = Clamp01(aiFrontScore);
                dst[b + 1] = Clamp01(aiRearScore);
                dst[b + 2] = Clamp01(oppFrontScore);
                dst[b + 3] = Clamp01(oppRearScore);
                dst[b + 4] = ClampSigned((oppColHaz - aiColHaz) / 3f);
                dst[b + 5] = ClampSigned(((aiColPow - oppColPow) / 100f) + aiSpec - oppSpec);
            }

            // Macro features [166..175]
            var aiAffTraps = 0;
            var aiUnaffTraps = 0;
            foreach (var trap in state.ArmedTraps)
            {
                if (trap == null || trap.OwnerId != PlayerId.AI) continue;
                if (state.AI.Resources.CanAfford(trap.ActivationCost)) aiAffTraps++;
                else aiUnaffTraps++;
            }

            var powerPlantReady = 0f;
            var satOpenNeighbors = 0;
            float aiDurability = 0f;
            foreach (var occ in aiBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                if (occ.CardId == PowerPlantRules.CardId && !occ.EffectsSuppressed && !occ.IsSealbound &&
                    occ.LastActiveEffectTurnNumber != state.TurnNumber && state.AI.Resources.Gold >= 1)
                    powerPlantReady = 0.5f;
                if (PowerSatelliteRules.IsActiveSource(occ))
                {
                    var p = occ.Position;
                    if (p.Column > 0 && aiBoard.GetOccupant(new TileCoord(p.Column - 1, p.Row)) == null) satOpenNeighbors++;
                    if (p.Column + 1 < BoardState.ColumnCount && aiBoard.GetOccupant(new TileCoord(p.Column + 1, p.Row)) == null) satOpenNeighbors++;
                    if (p.Row > 0 && aiBoard.GetOccupant(new TileCoord(p.Column, p.Row - 1)) == null) satOpenNeighbors++;
                    if (p.Row + 1 < BoardState.RowCount && aiBoard.GetOccupant(new TileCoord(p.Column, p.Row + 1)) == null) satOpenNeighbors++;
                }
                if (!occ.IsDrained) aiDurability += Math.Max(0, occ.PhysicalDefense) + Math.Max(0, occ.MagicDefense);
                if (!occ.EffectsSuppressed)
                {
                    if (occ.HasLifeSteal) aiDurability += 20f;
                    if (occ.CanTriggerEndure || (occ.CardId == PhoenixRules.CardId && !occ.ReviveUsed)) aiDurability += 25f;
                }
            }

            float oppDurability = 0f;
            foreach (var occ in oppBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ is MasterState) continue;
                if (!occ.IsDrained) oppDurability += Math.Max(0, occ.PhysicalDefense) + Math.Max(0, occ.MagicDefense);
                if (!occ.EffectsSuppressed)
                {
                    if (occ.HasLifeSteal) oppDurability += 20f;
                    if (occ.CanTriggerEndure || (occ.CardId == PhoenixRules.CardId && !occ.ReviveUsed)) oppDurability += 25f;
                }
            }

            var maxAi2x2 = 0;
            var maxOpp2x2 = 0;
            for (var c = 0; c < BoardState.ColumnCount - 1; c++)
            {
                var aw = aiColCounts[c] + aiColCounts[c + 1];
                if (aw > maxAi2x2) maxAi2x2 = aw;
                var ow = oppColCounts[c] + oppColCounts[c + 1];
                if (ow > maxOpp2x2) maxOpp2x2 = ow;
            }
            var oppAoERisk = state.Player.Hand.Count >= 2 &&
                (state.Player.Resources.Power + state.Player.Resources.Gold >= 3 ||
                 state.Player.Resources.Mana + state.Player.Resources.Gold >= 4);

            var tempReplicates = 0;
            var finisherReadiness = 0f;
            var aiRes = state.AI.Resources;
            var aiTotalBudget = aiRes.Gold + Math.Max(aiRes.Power, Math.Max(aiRes.Mana, aiRes.Qi));
            for (var i = 0; i < state.AI.Hand.Count; i++)
            {
                var hc = state.AI.Hand.Cards[i];
                if (hc.IsTemporaryReplicate) tempReplicates++;
                if (provider != null && !string.IsNullOrEmpty(hc.CardId) && hc.CardId != AiBattleStateCopy.UnknownCardId)
                {
                    try
                    {
                        var def = provider.GetRequired(hc.CardId);
                        var cost = def.Cost.Mana + def.Cost.Qi + def.Cost.Power + def.Cost.Gold;
                        if (cost >= 8)
                        {
                            if (aiRes.CanAfford(def.Cost)) finisherReadiness = 1f;
                            else if (aiTotalBudget + 4 >= cost && finisherReadiness < 0.5f) finisherReadiness = 0.5f;
                        }
                    }
                    catch { }
                }
            }

            dst[offset + 30] = Clamp01(aiAffTraps / 3f);
            dst[offset + 31] = Clamp01(aiUnaffTraps / 3f);
            dst[offset + 32] = Clamp01(powerPlantReady + Clamp01(satOpenNeighbors / 4f) * 0.5f);
            dst[offset + 33] = oppAoERisk ? Clamp01(maxAi2x2 / 4f) : 0f;
            dst[offset + 34] = Clamp01(maxOpp2x2 / 4f);
            dst[offset + 35] = Clamp01(tempReplicates / 3f);
            dst[offset + 36] = finisherReadiness;
            dst[offset + 37] = ClampSigned((aiSide.ReadyAtk - oppSide.ReadyAtk) / 140f);
            dst[offset + 38] = Clamp01(aiDurability / 120f);
            dst[offset + 39] = Clamp01(oppDurability / 120f);
        }

        private static float ColumnCombatPower(OccupantState? occ)
        {
            if (occ == null || !occ.IsAlive || occ is MasterState || occ.IsSealbound || occ.IsDrained) return 0f;
            return Math.Max(0, occ.Attack) * Math.Max(1, occ.EffectiveHitsPerAttack) + Math.Max(0, occ.CurrentHp) * 0.4f;
        }

        private static float CountColumnHazardTicks(BattleState state, PlayerId victimOwner, int col)
        {
            float ticks = 0f;
            foreach (var eff in state.PersistentEffects)
            {
                if (eff == null || eff.IsExpired || eff.RemainingTriggers <= 0 || !AiPositionEvaluator.IsPositionalTileHazard(eff)) continue;
                var affectedOwner = eff.TargetsOwnerBoard ? eff.OwnerId : state.GetOpponent(eff.OwnerId).Id;
                if (affectedOwner != victimOwner) continue;
                if (AiPositionEvaluator.EffectHitsCoord(eff, new TileCoord(col, 0)) ||
                    AiPositionEvaluator.EffectHitsCoord(eff, new TileCoord(col, 1)))
                {
                    ticks += Math.Min(3, eff.RemainingTriggers);
                }
            }
            return ticks;
        }

        private static void ExtractArchetypePresence(BattleState state, PlayerId owner, float[] dst, int offset)
        {
            var board = state.GetBoard(owner);
            int redDragon = 0, blueDragon = 0, greenDragon = 0, boss = 0;
            int heavyArtillery = 0, powerSatellite = 0, sciCore = 0, manaEngine = 0;
            int orcLord = 0, scaleRevive = 0, hazardCount = 0, carryThreat = 0;

            foreach (var occ in board.EnumerateOccupants())
            {
                if (occ == null || (!occ.IsAlive && !occ.IsDemonKingRevivalPending) || occ is MasterState) continue;
                var active = !occ.EffectsSuppressed && !occ.IsSealbound;
                var cardId = occ.CardId;
                if (active)
                {
                    if (cardId == "RedDragon") redDragon++;
                    else if (cardId == "BlueDragon") blueDragon++;
                    else if (cardId == "GreenDragon") greenDragon++;
                    else if (cardId == "Hero" || cardId == "DemonKing") boss++;
                    else if (cardId == PowerSatelliteRules.CardId) powerSatellite++;
                    else if (cardId == "NuclearPowerPlant" || cardId == PowerPlantRules.CardId || cardId == GigaFactoryRules.CardId) sciCore++;
                    else if (cardId == "ManaPond" || cardId == MagicAmplificationCircleRules.CardId) manaEngine++;
                    else if (cardId == OrcWarchiefRules.CardId || cardId == OrcChieftainRules.CardId) orcLord++;
                    else if ((cardId == PhoenixRules.CardId && !occ.ReviveUsed) ||
                             cardId == MurimGrandStrategistRules.CardId ||
                             cardId == GaebangChiefRules.CardId) scaleRevive++;
                }
                else if (occ.IsDemonKingRevivalPending)
                {
                    boss++;
                }

                if (occ.IsAlive && !occ.IsDrained && (cardId == "SkyBattleship" || cardId == "Tank"))
                    heavyArtillery++;

                if (occ.IsAlive && !occ.IsDrained && !occ.IsSealbound &&
                    (cardId == "Cerberus" || cardId == "A-212" || cardId == "A-413" || cardId == "Werewolf" ||
                     cardId == StealthBomberRules.CardId || cardId == MasterAssassinRules.CardId ||
                     (occ.HasBerserker && occ.Attack >= 30)))
                    carryThreat++;
            }

            foreach (var eff in state.PersistentEffects)
            {
                if (eff == null || eff.IsExpired || eff.OwnerId != owner || eff.TargetsOwnerBoard || eff.RemainingTriggers <= 0) continue;
                if (AiPositionEvaluator.IsPositionalTileHazard(eff)) hazardCount++;
            }

            dst[offset + 0] = Clamp01(redDragon / 2f);
            dst[offset + 1] = Clamp01(blueDragon / 2f);
            dst[offset + 2] = Clamp01(greenDragon / 2f);
            dst[offset + 3] = Clamp01(boss / 2f);
            dst[offset + 4] = Clamp01(heavyArtillery / 2f);
            dst[offset + 5] = Clamp01(powerSatellite / 2f);
            dst[offset + 6] = Clamp01(sciCore / 2f);
            dst[offset + 7] = Clamp01(manaEngine / 3f);
            dst[offset + 8] = Clamp01(orcLord / 2f);
            dst[offset + 9] = Clamp01(scaleRevive / 2f);
            dst[offset + 10] = Clamp01(hazardCount / 3f);
            dst[offset + 11] = Clamp01(carryThreat / 3f);
        }

        private static SideSummary ExtractSide(
            BattleState state,
            PlayerId owner,
            TargetingService targeting,
            float[] dst,
            int offset)
        {
            var player = state.GetPlayer(owner);
            var board = state.GetBoard(owner);
            var oppId = state.GetOpponent(owner).Id;
            var oppBoard = state.GetOpponentBoard(owner);
            var master = player.Master;
            var masterHp = Math.Max(1, master.CurrentHp);

            var frontOfMaster = board.GetOccupant(new TileCoord(master.Position.Column, 0));
            var masterBlocked = frontOfMaster != null && frontOfMaster.IsAlive && !frontOfMaster.DoesNotBlockFrontRow;

            // Incoming reachable enemy attack damage on this side's master (public board only)
            float incomingMasterDmg = 0f;
            foreach (var enemy in oppBoard.EnumerateOccupants())
            {
                if (enemy == null || !enemy.IsAlive || enemy.CannotAttack || enemy.Attack <= 0) continue;
                if (targeting.CanTarget(state, oppId, enemy.Position, master.Position) &&
                    !ShielderService.ResolveForNormalAttack(board, master.Position, enemy).IsProtected)
                {
                    incomingMasterDmg += enemy.Attack * Math.Max(1, enemy.EffectiveHitsPerAttack) *
                        Math.Min(2, Math.Max(1, enemy.EffectiveMaxAttacksPerTurn));
                }
            }

            int totalUnits = 0, frontCount = 0, rearCount = 0, readyCount = 0;
            float totalEffAtk = 0f, totalEffHp = 0f, maxAtk = 0f, maxHp = 0f, readyAtk = 0f;
            float meleeAtk = 0f, rangedAtk = 0f, magicAtk = 0f;
            float totalPhysDef = 0f, totalMagDef = 0f;
            int endureCount = 0, shielderCount = 0, invincibleCount = 0;
            float lifeStealAtk = 0f, berserkerVal = 0f;
            float flyingAtk = 0f, hidingAtk = 0f, piercingAtk = 0f;
            int rushOrActiveCount = 0;
            float gainWeighted = 0f, powerGain = 0f;
            int producerCount = 0, protectedProducerCount = 0;
            float engineScore = 0f;
            float totalSpellPower = SpellPowerRules.GetTotal(state, owner);
            int orcCount = 0, robotCount = 0, sciencePowerUpkeep = 0, exemptedUpkeep = 0;
            float specialThreatScore = 0f;
            float debuffedCount = 0f;
            float trappedHazardDamage = 0f;
            float masterBlockerHp = masterBlocked && frontOfMaster != null ? Math.Max(0, frontOfMaster.CurrentHp) : 0f;
            if (!master.CannotAttack && master.RemainingAttacksThisTurn > 0 && master.Attack > 0)
                readyAtk += master.Attack * Math.Max(1, master.EffectiveHitsPerAttack);

            foreach (var occ in board.EnumerateOccupants())
            {
                if (occ == null || (!occ.IsAlive && !occ.IsDemonKingRevivalPending)) continue;
                if (occ is MasterState) continue;

                totalUnits++;
                if (occ.Position.Row == 0) frontCount++;
                else rearCount++;

                var impaired = occ.IsSealbound || occ.IsDrained || occ.IsFrozen || occ.IsStunned;
                var atkMult = occ.IsSealbound ? 0.2f : occ.IsDrained ? 0.15f : occ.IsFrozen ? 0.35f : occ.IsStunned ? 0.45f : 1f;
                if (occ.IsUnderHuanShu) { atkMult *= 0.4f; debuffedCount += 0.8f; }
                if (impaired) debuffedCount += 1f;

                var effAtk = Math.Max(0, occ.Attack) * Math.Max(1, occ.EffectiveHitsPerAttack) *
                    Math.Min(2, Math.Max(1, occ.EffectiveMaxAttacksPerTurn)) * atkMult;
                var effHp = Math.Max(0, occ.CurrentHp) * (occ.IsDrained ? 0.5f : 1f);

                totalEffAtk += effAtk;
                totalEffHp += effHp;
                if (effAtk > maxAtk) maxAtk = effAtk;
                if (effHp > maxHp) maxHp = effHp;

                if (occ.AttackType == AttackType.Ranged) rangedAtk += effAtk;
                else meleeAtk += effAtk;
                if (occ.DamageType == DamageType.Magic) magicAtk += effAtk;

                if (!occ.HasSummoningSickness && !occ.CannotAttack && occ.RemainingAttacksThisTurn > 0 && occ.Attack > 0)
                {
                    readyCount++;
                    readyAtk += effAtk;
                }

                if (!occ.IsDrained)
                {
                    totalPhysDef += Math.Max(0, occ.PhysicalDefense);
                    totalMagDef += Math.Max(0, occ.MagicDefense);
                }

                if (!occ.EffectsSuppressed)
                {
                    if (occ.CanTriggerEndure) endureCount++;
                    if (occ.HasActiveShielder)
                    {
                        shielderCount++;
                        if (frontOfMaster == null || occ.RuntimeId != frontOfMaster.RuntimeId)
                            masterBlockerHp += Math.Max(0, occ.CurrentHp);
                    }
                    if (occ.IsInvincible) invincibleCount++;
                    if (occ.HasLifeSteal) lifeStealAtk += effAtk;
                    if (occ.HasBerserker) berserkerVal += effAtk + Math.Max(0, occ.MaxHp - occ.CurrentHp);
                    if (occ.HasActiveFlying) flyingAtk += effAtk;
                    if (occ.IsHiding) hidingAtk += effAtk;
                    if (occ.HasActivePiercing) piercingAtk += effAtk;
                    if (occ.HasRush || occ.CardId == R320Rules.CardId || occ.CardId == GigaFactoryRules.CardId ||
                        occ.CardId == PowerPlantRules.CardId) rushOrActiveCount++;

                    var g = occ.TurnStartResourceGain;
                    var gw = g.Mana * 1.0f + g.Qi * 1.0f + g.Power * 0.9f + g.Gold * 1.25f;
                    gainWeighted += gw;
                    powerGain += g.Power;
                    if (occ.CardId == PowerPlantRules.CardId || occ.CardId == PowerSatelliteRules.CardId) powerGain += 1.5f;
                    else if (occ.CardId == RandomMachineRules.CardId) powerGain += 1.0f;

                    if (AiPositionEvaluator.IsResourceProducer(occ))
                    {
                        producerCount++;
                        if (occ.Position.Row == 1)
                        {
                            var cover = board.GetOccupant(new TileCoord(occ.Position.Column, 0));
                            if (cover != null && cover.IsAlive && !cover.DoesNotBlockFrontRow)
                                protectedProducerCount++;
                        }
                    }

                    if (occ.CardId == ScoutDroneRules.CardId || occ.CardId == FlyingEyeRules.CardId) engineScore += 1.0f;
                    else if (occ.CardId == FlyingEyesRules.CardId) engineScore += 1.6f;
                    else if (occ.CardId == GigaFactoryRules.CardId || occ.CardId == "RobotFactory" || occ.CardId == GaebangBranchRules.CardId) engineScore += 1.4f;
                    else if (occ.CardId == PowerPlantRules.CardId || occ.CardId == PowerSatelliteRules.CardId || occ.CardId == RandomMachineRules.CardId || occ.CardId == InnRules.CardId) engineScore += 0.9f;

                    if (occ.CardId == "RedDragon" || occ.CardId == "BlueDragon" || occ.CardId == "GreenDragon") specialThreatScore += 1.5f;
                    else if (occ.CardId == PhoenixRules.CardId && !occ.ReviveUsed) specialThreatScore += 1.1f;
                    else if (occ.CardId == OrcWarchiefRules.CardId || occ.CardId == OrcChieftainRules.CardId || occ.CardId == OrcShamanRules.CardId) specialThreatScore += 1.0f;
                    else if (occ.CardId == "Hero" || occ.CardId == "DemonKing" || occ.CardId == GaebangChiefRules.CardId || occ.CardId == MurimGrandStrategistRules.CardId) specialThreatScore += 1.2f;
                    else if (OccupantDestructionService.HasActiveDestructionEffect(occ)) specialThreatScore += 0.9f;
                }

                if (occ is UnitState u)
                {
                    if (u.HasRace(UnitRace.Orc)) orcCount++;
                    if (u.HasRace(UnitRace.Robot)) robotCount++;
                    if (u.IsAlive && !u.IsSealbound && u.SciencePowerUpkeep > 0)
                    {
                        if (PowerSatelliteRules.IsUpkeepExempt(board, u)) exemptedUpkeep += u.SciencePowerUpkeep;
                        else sciencePowerUpkeep += u.SciencePowerUpkeep;
                    }
                }
                else if (occ is BuildingState b)
                {
                    if (b.IsAlive && !b.IsSealbound && b.SciencePowerUpkeep > 0)
                    {
                        if (PowerSatelliteRules.IsUpkeepExempt(board, b)) exemptedUpkeep += b.SciencePowerUpkeep;
                        else sciencePowerUpkeep += b.SciencePowerUpkeep;
                    }
                }
            }

            // Active persistent area/burn damage pressure inflicted on opponent by this side,
            // plus locked-in tile-hazard damage against immobilized occupants on this side's board.
            float areaPressure = 0f;
            foreach (var eff in state.PersistentEffects)
            {
                if (eff == null || eff.IsExpired) continue;
                if (eff.OwnerId == owner)
                {
                    gainWeighted += (eff.TurnStartResourceGain.Mana + eff.TurnStartResourceGain.Qi +
                                     eff.TurnStartResourceGain.Power + eff.TurnStartResourceGain.Gold) * 0.7f;
                    powerGain += eff.TurnStartResourceGain.Power;
                    if (eff.EffectDamage > 0 && !eff.TargetsOwnerBoard && eff.RemainingTriggers > 0)
                    {
                        areaPressure += eff.EffectDamage * Math.Min(3, eff.RemainingTriggers) * 0.5f;
                    }
                }
                if (AiPositionEvaluator.IsPositionalTileHazard(eff))
                {
                    var affectedOwner = eff.TargetsOwnerBoard ? eff.OwnerId : state.GetOpponent(eff.OwnerId).Id;
                    if (affectedOwner == owner)
                    {
                        foreach (var occ in board.EnumerateOccupants())
                        {
                            if (occ == null || !occ.IsAlive || !occ.CanBeAffected || occ.IsInvincible || occ.IsDemonKingRevivalPending) continue;
                            if (!AiPositionEvaluator.EffectHitsCoord(eff, occ.Position)) continue;
                            if (!occ.CanMove || occ.CannotMoveDueToState)
                            {
                                var ticks = !occ.CanMove
                                    ? Math.Min(3, eff.RemainingTriggers)
                                    : occ.IsFrozen
                                        ? Math.Min(3, Math.Max(1, Math.Min(eff.RemainingTriggers, Math.Max(1, occ.FreezeTurnEndsRemaining))))
                                        : Math.Min(2, eff.RemainingTriggers);
                                trappedHazardDamage += Math.Min(occ.CurrentHp, eff.EffectDamage * ticks);
                            }
                        }
                    }
                }
            }

            var res = player.Resources;
            var civRes = res.Mana + res.Qi + res.Power;
            var trapCount = owner == PlayerId.AI
                ? state.GetArmedTrapCount(PlayerId.AI)
                : Math.Max(state.GetArmedTrapCount(PlayerId.Player), player.HiddenTrapCount);

            dst[offset + 0] = Clamp01((master.Attack - 3f) / 30f);
            dst[offset + 1] = masterBlocked ? 1f : 0f;
            dst[offset + 2] = Clamp01(incomingMasterDmg / (masterHp * 1.5f));
            dst[offset + 3] = (master.ClosedDoorTurnEndsRemaining > 0 ? 0.5f : 0f) + (master.IsInvincible ? 0.5f : 0f);
            dst[offset + 4] = Clamp01(totalUnits / 9f);
            dst[offset + 5] = Clamp01(frontCount / 5f);
            dst[offset + 6] = Clamp01(rearCount / 5f);
            dst[offset + 7] = Clamp01(readyCount / 8f);
            dst[offset + 8] = Clamp01(totalEffAtk / 220f);
            dst[offset + 9] = Clamp01(totalEffHp / 420f);
            dst[offset + 10] = Clamp01(maxAtk / 100f);
            dst[offset + 11] = Clamp01(maxHp / 120f);
            dst[offset + 12] = Clamp01(meleeAtk / 160f);
            dst[offset + 13] = Clamp01(rangedAtk / 160f);
            dst[offset + 14] = Clamp01(magicAtk / 160f);
            dst[offset + 15] = Clamp01(totalPhysDef / 60f);
            dst[offset + 16] = Clamp01(totalMagDef / 60f);
            dst[offset + 17] = Clamp01(endureCount / 4f);
            dst[offset + 18] = Clamp01(shielderCount / 3f);
            dst[offset + 19] = Clamp01(invincibleCount / 3f);
            dst[offset + 20] = Clamp01(lifeStealAtk / 100f);
            dst[offset + 21] = Clamp01(berserkerVal / 120f);
            dst[offset + 22] = Clamp01(flyingAtk / 100f);
            dst[offset + 23] = Clamp01(hidingAtk / 100f);
            dst[offset + 24] = Clamp01(piercingAtk / 100f);
            dst[offset + 25] = Clamp01(rushOrActiveCount / 4f);
            dst[offset + 26] = Clamp01(gainWeighted / 12f);
            dst[offset + 27] = Clamp01(producerCount / 5f);
            dst[offset + 28] = Clamp01(protectedProducerCount / 4f);
            dst[offset + 29] = Clamp01(engineScore / 5f);
            dst[offset + 30] = Clamp01(totalSpellPower / 40f);
            dst[offset + 31] = Clamp01((orcCount * 0.6f + robotCount * 0.4f) / 5f);
            dst[offset + 32] = Clamp01((specialThreatScore + areaPressure / 80f) / 6f);
            dst[offset + 33] = Clamp01(res.Gold / 15f);
            dst[offset + 34] = Clamp01(civRes / 18f);
            dst[offset + 35] = ClampSigned((player.Hand.Count / 10f) - (player.FailedDrawCount * 0.25f) -
                (board.FalloutStacks * 0.25f) + (trapCount * 0.12f) - (debuffedCount * 0.12f) +
                (player.Deck.Count / 66f));

            return new SideSummary
            {
                EffAtk = totalEffAtk,
                EffHp = totalEffHp,
                ReadyAtk = readyAtk,
                GainWeighted = gainWeighted,
                PowerGain = powerGain,
                SciencePowerUpkeep = sciencePowerUpkeep,
                ExemptedUpkeep = exemptedUpkeep,
                TrappedHazardDamage = trappedHazardDamage,
                MasterBlockerHp = masterBlockerHp,
                DebuffedCount = debuffedCount,
                TrapCount = trapCount,
                FalloutStacks = board.FalloutStacks,
                HandCount = player.Hand.Count,
                DeckCount = player.Deck.Count
            };
        }

        private static void ExtractOwnHandFeatures(
            BattleState state,
            ICardDefinitionProvider? provider,
            float[] dst,
            int offset,
            out int removalInHand,
            out int drawInHand,
            out int rampInHand)
        {
            removalInHand = 0;
            drawInHand = 0;
            rampInHand = 0;
            var hand = state.AI.Hand;
            var res = state.AI.Resources;
            var aiSpellPower = SpellPowerRules.GetTotal(state, PlayerId.AI);

            int affordable = 0, affordableBody = 0, affordableSpell = 0, producersInHand = 0, synergyInHand = 0;
            float spellDmgPotential = 0f, costSum = 0f;
            int knownCount = 0;

            var hasOrcOnBoard = false;
            var hasRobotOnBoard = false;
            foreach (var occ in state.AIBoard.EnumerateOccupants())
            {
                if (occ is UnitState u && u.IsAlive)
                {
                    if (u.HasRace(UnitRace.Orc)) hasOrcOnBoard = true;
                    if (u.HasRace(UnitRace.Robot)) hasRobotOnBoard = true;
                }
            }

            if (provider != null)
            {
                for (var i = 0; i < hand.Count; i++)
                {
                    var cardId = hand.Cards[i].CardId;
                    if (string.IsNullOrEmpty(cardId) || cardId == AiBattleStateCopy.UnknownCardId) continue;
                    CardDefinition? def;
                    try { def = provider.GetRequired(cardId); }
                    catch { continue; }

                    knownCount++;
                    var cost = def.Cost.Mana + def.Cost.Qi + def.Cost.Power + def.Cost.Gold;
                    costSum += cost;
                    var canPay = res.CanAfford(def.Cost);
                    if (canPay) affordable++;

                    if (def is UnitCardDefinition uDef)
                    {
                        if (canPay) affordableBody++;
                        if (uDef.TurnStartResourceGain != null &&
                            (uDef.TurnStartResourceGain.Mana + uDef.TurnStartResourceGain.Qi +
                             uDef.TurnStartResourceGain.Power + uDef.TurnStartResourceGain.Gold) > 0)
                        {
                            producersInHand++;
                            rampInHand++;
                        }
                        if (uDef.CardId == ScoutDroneRules.CardId || uDef.CardId == FlyingEyeRules.CardId ||
                            uDef.CardId == FlyingEyesRules.CardId)
                            drawInHand++;
                        if ((hasOrcOnBoard && uDef.HasRace(UnitRace.Orc)) ||
                            (hasRobotOnBoard && uDef.HasRace(UnitRace.Robot)))
                            synergyInHand++;
                    }
                    else if (def is BuildingCardDefinition bDef)
                    {
                        if (canPay) affordableBody++;
                        if ((bDef.TurnStartResourceGain != null &&
                             (bDef.TurnStartResourceGain.Mana + bDef.TurnStartResourceGain.Qi +
                              bDef.TurnStartResourceGain.Power + bDef.TurnStartResourceGain.Gold) > 0) ||
                            bDef.CardId == PowerPlantRules.CardId || bDef.CardId == PowerSatelliteRules.CardId ||
                            bDef.CardId == GigaFactoryRules.CardId || bDef.CardId == RandomMachineRules.CardId)
                        {
                            producersInHand++;
                            rampInHand++;
                        }
                    }
                    else if (def is DamageSpellCardDefinition dDef)
                    {
                        if (canPay) affordableSpell++;
                        spellDmgPotential += dDef.Damage + (dDef.DamageType == DamageType.Magic ? aiSpellPower : 0);
                        removalInHand++;
                    }
                    else if (def is ScriptedSpellCardDefinition sDef)
                    {
                        if (canPay) affordableSpell++;
                        if (sDef.Damage > 0)
                            spellDmgPotential += sDef.Damage + (sDef.DamageType == DamageType.Magic ? aiSpellPower : 0);
                        if (sDef.EffectId == JarOfGreedRules.EffectId)
                            drawInHand++;
                        else if (sDef.EffectId == ManaStoneRules.EffectId || sDef.EffectId == ManaStoneBundleRules.EffectId ||
                                 sDef.EffectId == PowerBankRules.EffectId || sDef.EffectId == RandomBoxRules.EffectId)
                            rampInHand++;
                        else if (sDef.Damage > 0 ||
                                 sDef.EffectId == FormlessPoisionRules.EffectId || sDef.EffectId == GuRules.EffectId ||
                                 sDef.EffectId == CryoGrenadeRules.EffectId || sDef.EffectId == AcupointSealRules.EffectId ||
                                 sDef.EffectId == "cheonra_jimang")
                            removalInHand++;
                    }
                    else if (def is PersistentResourceSpellCardDefinition)
                    {
                        producersInHand++;
                        rampInHand++;
                    }
                }
            }

            var readyAiAttackers = 0;
            foreach (var occ in state.AIBoard.EnumerateOccupants())
            {
                if (occ != null && occ.IsAlive && !occ.CannotAttack && !occ.HasSummoningSickness &&
                    occ.RemainingAttacksThisTurn > 0 && occ.Attack > 0)
                    readyAiAttackers++;
            }

            dst[offset + 0] = Clamp01(affordable / 5f);
            dst[offset + 1] = Clamp01(affordableBody / 5f);
            dst[offset + 2] = Clamp01(affordableSpell / 4f);
            dst[offset + 3] = Clamp01(spellDmgPotential / 150f);
            dst[offset + 4] = Clamp01(producersInHand / 3f);
            dst[offset + 5] = knownCount > 0 ? Clamp01((costSum / knownCount) / 10f) : 0f;
            dst[offset + 6] = Clamp01(synergyInHand / 4f);
            dst[offset + 7] = Clamp01(readyAiAttackers / 6f);
        }

        public static void ExtractActionFeatures(
            BattleState state,
            IBattleCommand command,
            ICardDefinitionProvider? provider,
            float[] dst)
        {
            if (dst == null || dst.Length < ActionFeatureCount) throw new ArgumentException("Action buffer too small.", nameof(dst));
            Array.Clear(dst, 0, ActionFeatureCount);

            var turnNorm = Clamp01(Math.Max(1, state.TurnNumber) / 25f);
            var enemyMasterRatio = Clamp01(Math.Max(0, state.Player.Master.CurrentHp) / 333f);
            var ownMasterRatio = Clamp01(Math.Max(0, state.AI.Master.CurrentHp) / 333f);
            dst[13] = turnNorm;
            dst[14] = enemyMasterRatio;
            dst[15] = ownMasterRatio;

            // Public context features [24], [27] + Phase-3 state-conditioned policy context [28..43]
            // (strictly hidden-info safe: public boards, AI own resources/traps, and public opponent counts only).
            var oppTrapCount = Math.Max(state.GetArmedTrapCount(PlayerId.Player), state.Player.HiddenTrapCount);
            dst[24] = Clamp01(oppTrapCount / 3f);

            var aiUnitCount = 0;
            float aiBoardAtk = 0f, aiBoardHp = 0f, aiReadyAtk = 0f;
            int aiPowerUpkeep = 0, aiPowerGain = 0;
            foreach (var occ in state.AIBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive) continue;
                if (!occ.CannotAttack && !occ.HasSummoningSickness && occ.RemainingAttacksThisTurn > 0 && occ.Attack > 0)
                    aiReadyAtk += occ.Attack * Math.Max(1, occ.EffectiveHitsPerAttack);
                if (occ is MasterState) continue;
                aiUnitCount++;
                var effAtk = occ.IsSealbound || occ.IsDrained ? 0f : occ.Attack * Math.Max(1, occ.EffectiveHitsPerAttack);
                aiBoardAtk += effAtk;
                aiBoardHp += Math.Max(0, occ.CurrentHp);
                if (!occ.EffectsSuppressed && !occ.IsSealbound)
                    aiPowerGain += occ.TurnStartResourceGain.Power;
                var up = occ is UnitState u ? u.SciencePowerUpkeep : occ is BuildingState b ? b.SciencePowerUpkeep : 0;
                if (up > 0 && !occ.IsSealbound && !PowerSatelliteRules.IsUpkeepExempt(state.AIBoard, occ))
                    aiPowerUpkeep += up;
            }
            dst[27] = Clamp01(aiUnitCount / 9f);

            var oppUnitCount = 0;
            float oppBoardAtk = 0f, oppBoardHp = 0f, oppReadyAtk = 0f;
            foreach (var occ in state.PlayerBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive) continue;
                if (!occ.CannotAttack && occ.Attack > 0)
                    oppReadyAtk += occ.Attack * Math.Max(1, occ.EffectiveHitsPerAttack);
                if (occ is MasterState) continue;
                oppUnitCount++;
                var effAtk = occ.IsSealbound || occ.IsDrained ? 0f : occ.Attack * Math.Max(1, occ.EffectiveHitsPerAttack);
                oppBoardAtk += effAtk;
                oppBoardHp += Math.Max(0, occ.CurrentHp);
            }

            var aiMasterHp = Math.Max(0, state.AI.Master.CurrentHp);
            var oppMasterHp = Math.Max(0, state.Player.Master.CurrentHp);
            var aiRes = state.AI.Resources;
            var oppRes = state.Player.Resources;
            var aiAffTraps = 0;
            foreach (var trap in state.ArmedTraps)
                if (trap != null && trap.OwnerId == PlayerId.AI && aiRes.CanAfford(trap.ActivationCost)) aiAffTraps++;
            var aiUpkeepDeficit = Math.Max(0f, aiPowerUpkeep - (aiRes.Power + aiPowerGain + aiRes.Gold * 0.5f));

            dst[28] = ClampSigned((aiMasterHp - oppMasterHp) / 333f);
            dst[29] = ClampSigned((aiBoardAtk - oppBoardAtk) / 180f);
            dst[30] = ClampSigned((aiBoardHp - oppBoardHp) / 300f);
            dst[31] = Clamp01((aiRes.Gold + aiRes.Mana + aiRes.Qi + aiRes.Power) / 18f);
            dst[32] = Clamp01(aiRes.Gold / 12f);
            dst[33] = Clamp01(aiRes.Power / 12f);
            dst[34] = Clamp01((aiRes.Mana + aiRes.Qi) / 14f);
            dst[35] = Clamp01(state.AI.Hand.Count / 10f);
            dst[36] = Clamp01(state.Player.Hand.Count / 10f);
            dst[37] = Clamp01(oppUnitCount / 9f);
            dst[38] = Clamp01(aiReadyAtk / Math.Max(1f, oppMasterHp));
            dst[39] = Clamp01(oppReadyAtk / Math.Max(1f, aiMasterHp));
            dst[40] = Clamp01(SpellPowerRules.GetTotal(state, PlayerId.AI) / 30f);
            dst[41] = Clamp01(aiUpkeepDeficit / 5f);
            dst[42] = Clamp01(aiAffTraps / 3f);
            dst[43] = Clamp01((oppRes.Gold + Math.Max(oppRes.Power, oppRes.Mana)) / 15f);

            if (command is AttackCommand atk)
            {
                dst[0] = 1f;
                var attacker = state.AIBoard.GetOccupant(atk.AttackerCoord);
                var defender = state.PlayerBoard.GetOccupant(atk.TargetCoord);
                if (attacker != null && defender != null)
                {
                    var estDmg = attacker.Attack * Math.Max(1, attacker.EffectiveHitsPerAttack);
                    dst[7] = defender is MasterState ? 1f : 0f;
                    dst[8] = (!defender.IsInvincible && !defender.CanTriggerEndure && estDmg >= defender.CurrentHp) ? 1f : 0f;
                    var takesCounter = defender.Attack > 0 && defender.AttackType == attacker.AttackType;
                    dst[9] = (!takesCounter || defender.Attack < attacker.CurrentHp || attacker.CanTriggerEndure) ? 1f : 0f;
                    dst[10] = (AiPositionEvaluator.IsResourceProducer(defender) || AiPositionEvaluator.IsRangedThreat(defender) || defender.Attack >= 20) ? 1f : 0f;
                    dst[11] = Clamp01(estDmg / 80f);

                    // Extended tactical attack features [16..26]
                    var shieldProtected = false;
                    var actualTarget = defender;
                    if (!defender.IsSealbound)
                    {
                        var shieldRes = ShielderService.ResolveForNormalAttack(state.PlayerBoard, atk.TargetCoord, attacker);
                        if (shieldRes.IsProtected && shieldRes.Shielder != null)
                        {
                            shieldProtected = true;
                            actualTarget = shieldRes.Shielder;
                        }
                    }
                    var rawBase = SpellPowerRules.ApplyCurrent(state, PlayerId.AI, attacker.Attack, attacker.DamageType);
                    if (attacker.CardId == "AntiAircraftGun" && !attacker.EffectsSuppressed && actualTarget.HasActiveFlying)
                        rawBase *= 3;
                    var perHit = DamageResolutionRules.ResolveIncomingDamage(
                        actualTarget, rawBase, attacker.DamageType,
                        DamageResolutionRules.ShouldHalveForFlying(attacker, actualTarget), attacker.IsHiding);
                    var exactDmg = actualTarget.IsInvincible ? 0 : perHit * Math.Max(1, attacker.EffectiveHitsPerAttack);
                    dst[16] = Clamp01(exactDmg / 80f);

                    var hasSecondLife = !actualTarget.EffectsSuppressed &&
                        (actualTarget.CanTriggerEndure || (actualTarget.CardId == PhoenixRules.CardId && !actualTarget.ReviveUsed));
                    if (hasSecondLife && exactDmg >= actualTarget.CurrentHp)
                        dst[17] = attacker.Attack <= 20 ? 1f : 0.35f;

                    dst[18] = IsHighThreatCarry(state.PlayerBoard, actualTarget) ? 1f : 0f;
                    dst[19] = (actualTarget.CannotMoveDueToState || IsInActiveTileHazard(state, actualTarget)) ? 1f : 0f;

                    var specialBonus = (!attacker.EffectsSuppressed &&
                        ((attacker.CardId == "Hero" || attacker.CardId == MasterAssassinRules.CardId || attacker.CardId == "Assassin") && exactDmg >= actualTarget.CurrentHp) ||
                        (attacker.CardId == StealthBomberRules.CardId && actualTarget.Kind == OccupantKind.Building) ||
                        (attacker.CardId == "AntiAircraftGun" && actualTarget.HasActiveFlying) ||
                        attacker.IsHiding);
                    dst[22] = specialBonus ? 1f : 0f;
                    dst[25] = exactDmg > 0 ? Clamp01(actualTarget.CurrentHp / Math.Max(1f, exactDmg * 2f)) : 0f;
                    dst[26] = (exactDmg <= 0 || shieldProtected) ? 1f : 0f;
                }
            }
            else if (command is PlayUnitCardCommand playU)
            {
                dst[1] = 1f;
                dst[12] = playU.TargetCoord.Equals(new TileCoord(state.AI.Master.Position.Column, 0)) ? 1f : 0f;
                FillCardActionFeatures(state, playU.CardId, playU.TargetCoord, provider, dst);
            }
            else if (command is PlayBuildingCardCommand playB)
            {
                dst[2] = 1f;
                dst[12] = playB.TargetCoord.Equals(new TileCoord(state.AI.Master.Position.Column, 0)) ? 1f : 0f;
                FillCardActionFeatures(state, playB.CardId, playB.TargetCoord, provider, dst);
            }
            else if (command is CastDamageSpellCommand || command is CastScriptedSpellCommand || command is CastPersistentResourceSpellCommand)
            {
                dst[3] = 1f;
                if (command is IHandCardCommand hc)
                    FillCardActionFeatures(state, hc.CardId, new TileCoord(0, 0), provider, dst);

                OccupantState? spellTarget = null;
                if (command is CastDamageSpellCommand dmgCmd && dmgCmd.TargetOwnerId == PlayerId.Player)
                    spellTarget = state.PlayerBoard.GetOccupant(dmgCmd.TargetCoord);
                else if (command is CastScriptedSpellCommand scrCmd && scrCmd.HasTarget && scrCmd.TargetOwnerId == PlayerId.Player)
                    spellTarget = state.PlayerBoard.GetOccupant(scrCmd.TargetCoord);

                if (spellTarget != null)
                {
                    if (IsHighThreatCarry(state.PlayerBoard, spellTarget)) dst[18] = 1f;
                    if (spellTarget.CannotMoveDueToState || IsInActiveTileHazard(state, spellTarget)) dst[19] = 1f;
                }
            }
            else if (command is InstallTrapCommand)
            {
                dst[4] = 1f;
                dst[20] = 0.5f;
            }
            else if (command is ActivateEffectCommand actCmd)
            {
                dst[5] = 1f;
                var src = state.AIBoard.GetOccupant(actCmd.SourceCoord);
                if (src != null)
                {
                    if (src.CardId == PowerPlantRules.CardId) dst[20] = 1f;
                    if (src.CardId == GigaFactoryRules.CardId || src.CardId == R320Rules.CardId) dst[22] = 1f;
                }
            }
            else if (command is MoveOccupantCommand moveCmd)
            {
                dst[6] = 1f;
                if (AiMovementPolicy.IsHazardEscapeCandidate(state, moveCmd)) dst[23] = 1f;
                else if (AiMovementPolicy.GainsPowerSatelliteExemption(state, moveCmd)) dst[23] = 0.85f;
                else if (AiMovementPolicy.GainsTacticalPositioning(state, moveCmd)) dst[23] = 0.65f;
            }
        }

        private static bool IsHighThreatCarry(BoardState board, OccupantState target)
        {
            if (target == null || !target.IsAlive) return false;
            var id = target.CardId;
            if (id == "RedDragon" || id == "BlueDragon" || id == "GreenDragon" ||
                id == "Hero" || id == "DemonKing" || id == "SkyBattleship" || id == "Tank" ||
                id == OrcWarchiefRules.CardId || id == OrcChieftainRules.CardId || id == PhoenixRules.CardId)
                return true;
            return AiPositionEvaluator.IsActivePowerSatelliteWithUpkeepAlly(board, target);
        }

        private static bool IsInActiveTileHazard(BattleState state, OccupantState target)
        {
            foreach (var eff in state.PersistentEffects)
            {
                if (eff == null || eff.IsExpired || eff.RemainingTriggers <= 0) continue;
                if (!AiPositionEvaluator.IsPositionalTileHazard(eff)) continue;
                var affectedOwner = eff.TargetsOwnerBoard ? eff.OwnerId : state.GetOpponent(eff.OwnerId).Id;
                if (affectedOwner == target.OwnerId && AiPositionEvaluator.EffectHitsCoord(eff, target.Position))
                    return true;
            }
            return false;
        }

        private static void FillCardActionFeatures(BattleState state, string cardId, TileCoord coord, ICardDefinitionProvider? provider, float[] dst)
        {
            if (provider == null || string.IsNullOrEmpty(cardId)) return;
            try
            {
                var def = provider.GetRequired(cardId);
                var cost = def.Cost.Mana + def.Cost.Qi + def.Cost.Power + def.Cost.Gold;
                dst[11] = Clamp01(cost / 10f);
                if (cost >= 8) dst[21] = 1f;

                var aiRes = state.AI.Resources;
                var totalRes = aiRes.Mana + aiRes.Qi + aiRes.Power + aiRes.Gold;
                dst[25] = Clamp01(Math.Max(0, totalRes - cost) / 12f);

                if (def is UnitCardDefinition u)
                {
                    if (u.TurnStartResourceGain != null &&
                        (u.TurnStartResourceGain.Mana + u.TurnStartResourceGain.Qi +
                         u.TurnStartResourceGain.Power + u.TurnStartResourceGain.Gold) > 0)
                        dst[10] = 1f;
                    if (u.HasRush || u.CanAttackOnSummon) dst[8] = 1f;
                    if (coord.Row == 1) dst[9] = 1f;
                    if (u.CardId == R320Rules.CardId) dst[22] = 1f;
                    else if (u.SciencePowerUpkeep > 0)
                    {
                        foreach (var occ in state.AIBoard.EnumerateOccupants())
                        {
                            if (PowerSatelliteRules.IsActiveSource(occ) && PowerSatelliteRules.AreAdjacent(occ.Position, coord))
                            {
                                dst[22] = 1f;
                                break;
                            }
                        }
                    }
                }
                else if (def is BuildingCardDefinition b)
                {
                    if ((b.TurnStartResourceGain != null &&
                         (b.TurnStartResourceGain.Mana + b.TurnStartResourceGain.Qi +
                          b.TurnStartResourceGain.Power + b.TurnStartResourceGain.Gold) > 0) ||
                        b.CardId == PowerPlantRules.CardId || b.CardId == PowerSatelliteRules.CardId ||
                        b.CardId == GigaFactoryRules.CardId)
                        dst[10] = 1f;
                    if (coord.Row == 1) dst[9] = 1f;
                    if (b.CardId == MagicAmplificationCircleRules.CardId) dst[20] = 1f;
                    if (b.CardId == PowerSatelliteRules.CardId || b.CardId == GigaFactoryRules.CardId) dst[22] = 1f;
                }
                else if (def is DamageSpellCardDefinition d)
                {
                    var dmg = d.Damage + (d.DamageType == DamageType.Magic ? SpellPowerRules.GetTotal(state, PlayerId.AI) : 0);
                    dst[16] = Clamp01(dmg / 80f);
                }
                else if (def is ScriptedSpellCardDefinition s)
                {
                    if (s.Damage > 0)
                    {
                        var dmg = s.Damage + (s.DamageType == DamageType.Magic ? SpellPowerRules.GetTotal(state, PlayerId.AI) : 0);
                        dst[16] = Clamp01(dmg / 80f);
                    }
                    if (s.EffectId == CryoGrenadeRules.EffectId || s.EffectId == AcupointSealRules.EffectId ||
                        s.EffectId == WhitePhosphorusGrenadeRules.EffectId || s.EffectId == BiochemicalBombRules.EffectId ||
                        s.EffectId == "firewall" || s.EffectId == EmpRules.EffectId)
                        dst[19] = 1f;
                    if (s.EffectId == ManaPotionRules.EffectId || s.EffectId == FlashbangRules.EffectId ||
                        s.EffectId == PowerBankRules.EffectId || s.EffectId == ManaStoneRules.EffectId ||
                        s.EffectId == ManaStoneBundleRules.EffectId || s.EffectId == JarOfGreedRules.EffectId ||
                        s.EffectId == RandomBoxRules.EffectId)
                        dst[20] = 1f;
                }
                else if (def is PersistentResourceSpellCardDefinition)
                {
                    dst[10] = 1f;
                }
            }
            catch { }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float ClampSigned(float v) => v < -1f ? -1f : v > 1f ? 1f : v;
    }
}
