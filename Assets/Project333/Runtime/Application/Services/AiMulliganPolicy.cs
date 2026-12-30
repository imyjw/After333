#nullable enable
using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    public sealed class AiMulliganPolicy
    {
        public const int MulliganFeatureCount = 48;
        private const float HeuristicAlignmentPriorWeight = 0.12f;

        private static readonly HashSet<string> ReactiveTurnOneEffects = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            HPPotionRules.EffectId,
            FastingPillRules.EffectId,
            StalactiteMilkRules.EffectId,
            NanoMachineRules.EffectId,
            KillingStarRules.EffectId,
            PrimordialQiRules.EffectId,
            DaehwandanCardRules.EffectId,
            StarAbsorbingTomeRules.EffectId,
            ManaShieldRules.EffectId,
            PlasmaShieldRules.EffectId,
            JetpackRules.EffectId,
            ClosedDoorTrainingRules.EffectId,
            EmpRules.EffectId,
            ManaPotionRules.EffectId,
            AcupointSealRules.EffectId,
            CryoGrenadeRules.EffectId,
            FlashbangRules.EffectId,
            BiochemicalBombRules.EffectId,
            FormlessPoisionRules.EffectId,
            DisarmRules.EffectId,
            MayhemRules.EffectId,
            MeteorRules.EffectId,
            FrostStormRules.EffectId,
            SupereruptionRules.EffectId,
            NuclearRules.EffectId,
            WhitePhosphorusGrenadeRules.EffectId,
            "cheonra_jimang",
            "gu"
        };

        /// <summary>
        /// Chooses which cards from the 5-card opening hand the AI should mulligan.
        /// Keeps early economy producers and turn 1-2 tempo plays; replaces unplayable heavy cards and dead turn-1 spells.
        /// </summary>
        public IReadOnlyList<string> SelectCardsToReplace(
            IReadOnlyList<string> openingHandCardIds,
            bool isFirstPlayer,
            ICardDefinitionProvider provider)
        {
            if (openingHandCardIds == null || openingHandCardIds.Count == 0 || provider == null)
            {
                return Array.Empty<string>();
            }

            var startingGold = isFirstPlayer ? 3 : 4;
            var turnTwoBudget = startingGold + 3;
            var definitions = new CardDefinition?[openingHandCardIds.Count];
            var hasEarlyUnitOrBuilding = false;
            var hasEarlyCombatUnit = false;
            var hasEconomyCard = false;
            var hasPowerGenerator = false;
            var hasCheapMagicSpell = false;

            for (var i = 0; i < openingHandCardIds.Count; i++)
            {
                var cardId = openingHandCardIds[i];
                if (string.IsNullOrWhiteSpace(cardId)) continue;
                try
                {
                    var def = provider.GetRequired(cardId);
                    definitions[i] = def;
                    var totalCost = TotalCost(def.Cost);
                    if ((def is UnitCardDefinition || def is BuildingCardDefinition) && totalCost <= startingGold)
                    {
                        hasEarlyUnitOrBuilding = true;
                        if (def is UnitCardDefinition earlyU && earlyU.Attack > 0 && !IsEconomyEngine(def))
                            hasEarlyCombatUnit = true;
                    }
                    if (IsEconomyEngine(def) && totalCost <= turnTwoBudget - 1)
                    {
                        hasEconomyCard = true;
                    }
                    if (IsPowerGenerator(def))
                    {
                        hasPowerGenerator = true;
                    }
                    if (def is DamageSpellCardDefinition dmgDef && dmgDef.DamageType == DamageType.Magic && totalCost <= startingGold + 1)
                    {
                        hasCheapMagicSpell = true;
                    }
                }
                catch
                {
                    definitions[i] = null;
                }
            }

            var replace = new List<string>();
            var keptTraps = 0;
            var keptTurnTwoCards = 0;
            var keptCheapFillerUnits = 0;
            var keptEconomyCards = 0;
            var seenCards = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < openingHandCardIds.Count; i++)
            {
                var cardId = openingHandCardIds[i];
                var def = definitions[i];
                if (def == null) continue;

                var totalCost = TotalCost(def.Cost);
                var duplicate = !seenCards.Add(cardId);

                if (IsEconomyEngine(def))
                {
                    // Always keep affordable resource/draw engines; avoid bricking with 3+ pure producers and 0 blockers.
                    if (totalCost > turnTwoBudget ||
                        (duplicate && totalCost > startingGold + 1) ||
                        (!hasEarlyCombatUnit && keptEconomyCards >= 2 && totalCost >= startingGold))
                    {
                        replace.Add(cardId);
                    }
                    else
                    {
                        keptEconomyCards++;
                    }
                    continue;
                }

                if (def is PersistentResourceSpellCardDefinition)
                {
                    if (totalCost > startingGold + 1)
                    {
                        replace.Add(cardId);
                    }
                    continue;
                }

                if (def is TrapSpellCardDefinition trapDef)
                {
                    // Trap install cost is 0, so evaluate activation cost & trigger type:
                    // keep at most 1 cheap proactive SummonTrap in the opening hand, and mulligan
                    // reactive mid/late-game traps (IllusionArray, MirrorField, IronDome, Return, etc.).
                    var proactiveCheapTrap = trapDef.TriggerType == TrapTriggerType.EnemyUnitSummoned &&
                        TotalCost(trapDef.ActivationCost) <= 2;
                    if (!proactiveCheapTrap || keptTraps >= 1 || duplicate)
                    {
                        replace.Add(cardId);
                    }
                    else
                    {
                        keptTraps++;
                    }
                    continue;
                }

                if (def is ScriptedSpellCardDefinition scripted)
                {
                    if (string.Equals(scripted.EffectId, ManaStoneRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(scripted.EffectId, ManaStoneBundleRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(scripted.EffectId, PowerBankRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(scripted.EffectId, RandomBoxRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(scripted.EffectId, JarOfGreedRules.EffectId, StringComparison.OrdinalIgnoreCase))
                    {
                        if (totalCost > startingGold) replace.Add(cardId);
                        continue;
                    }

                    if (ReactiveTurnOneEffects.Contains(scripted.EffectId))
                    {
                        replace.Add(cardId);
                        continue;
                    }

                    if ((string.Equals(scripted.EffectId, BioEnhancerRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(scripted.EffectId, LifeInjectorRules.EffectId, StringComparison.OrdinalIgnoreCase)) &&
                        !hasEarlyUnitOrBuilding)
                    {
                        replace.Add(cardId);
                        continue;
                    }

                    if (totalCost > startingGold + 1 || duplicate)
                    {
                        replace.Add(cardId);
                    }
                    continue;
                }

                if (def is DamageSpellCardDefinition)
                {
                    // Keep 1 cheap early removal (cost <= startingGold); mulligan expensive/duplicate removal.
                    if (totalCost > startingGold || duplicate)
                    {
                        replace.Add(cardId);
                    }
                    continue;
                }

                // Keep at most 1 PowerSatellite in opening hand; duplicates clog early turns without generating power.
                if (def.CardId == PowerSatelliteRules.CardId)
                {
                    if (duplicate) replace.Add(cardId);
                    continue;
                }

                // Keep MagicAmplificationCircle in opening hand if paired with an affordable magic damage spell.
                if (def.CardId == MagicAmplificationCircleRules.CardId)
                {
                    if (!hasCheapMagicSpell || duplicate) replace.Add(cardId);
                    continue;
                }

                // Heavy Science upkeep units (upkeep >= 2, e.g. A-212, StealthBomber, Tank, SkyBattleship)
                // drain quickly without a power generator; mulligan them to dig for power ramp first.
                if (def is UnitCardDefinition sciUnit && sciUnit.SciencePowerUpkeep >= 2 && !hasPowerGenerator)
                {
                    replace.Add(cardId);
                    continue;
                }

                // Units and non-economy buildings
                if (totalCost <= startingGold)
                {
                    if (totalCost <= 2 && def is UnitCardDefinition && keptCheapFillerUnits >= 2)
                    {
                        replace.Add(cardId);
                        continue;
                    }
                    if (totalCost <= 2 && def is UnitCardDefinition) keptCheapFillerUnits++;
                    continue;
                }

                // Keep up to two solid Turn-2 curve units (cost <= 4 for 1st, <= 5 for 2nd, or +1 with economy)
                // so mid-cost decks do not over-mulligan into late-game bricks.
                var maxCurveCost = hasEconomyCard ? Math.Min(turnTwoBudget, startingGold + 2) : startingGold + 1;
                if (totalCost <= maxCurveCost && keptTurnTwoCards < 2 && !duplicate)
                {
                    keptTurnTwoCards++;
                    continue;
                }

                replace.Add(cardId);
            }

            return replace;
        }

        /// <summary>
        /// Learned-mulligan overload: evaluates all 2^N keep/replace subsets using the trained
        /// Mulligan MLP head (strictly using only AI's own opening hand, turn order, and own remaining deck)
        /// gently anchored by heuristic agreement. Falls back transparently to the heuristic when no
        /// trained mulligan head is loaded.
        /// </summary>
        public IReadOnlyList<string> SelectCardsToReplace(
            IReadOnlyList<string> openingHandCardIds,
            bool isFirstPlayer,
            ICardDefinitionProvider provider,
            IReadOnlyList<string>? ownRemainingDeckCardIds,
            AiNeuralValueModel? neuralModel,
            float heuristicPriorWeight = HeuristicAlignmentPriorWeight)
        {
            if (openingHandCardIds == null || openingHandCardIds.Count == 0 || provider == null)
            {
                return Array.Empty<string>();
            }

            if (neuralModel == null || !neuralModel.HasMulliganHead ||
                neuralModel.MulliganInputSize != MulliganFeatureCount ||
                openingHandCardIds.Count > 10)
            {
                return SelectCardsToReplace(openingHandCardIds, isFirstPlayer, provider);
            }

            var bestMask = SelectBestKeepMask(
                openingHandCardIds, isFirstPlayer, provider, ownRemainingDeckCardIds, neuralModel, heuristicPriorWeight);
            return MaskToReplaceList(openingHandCardIds, bestMask);
        }

        /// <summary>
        /// Selects a keep bitmask (bit i = 1 means keep card i) using the neural mulligan head
        /// (or heuristic if unavailable). Optional exploration flips 1-2 bits during offline self-play
        /// so the trainer discovers superior keep/replace lines.
        /// </summary>
        public int SelectKeepMaskForTraining(
            IReadOnlyList<string> openingHandCardIds,
            bool isFirstPlayer,
            ICardDefinitionProvider provider,
            IReadOnlyList<string>? ownRemainingDeckCardIds,
            AiNeuralValueModel? neuralModel,
            Random? explorationRng,
            double explorationProbability = 0.30)
        {
            if (openingHandCardIds == null || openingHandCardIds.Count == 0 || provider == null)
                return 0;

            var n = Math.Min(openingHandCardIds.Count, 10);
            int mask;
            if (neuralModel != null && neuralModel.HasMulliganHead && neuralModel.MulliganInputSize == MulliganFeatureCount)
            {
                mask = SelectBestKeepMask(
                    openingHandCardIds, isFirstPlayer, provider, ownRemainingDeckCardIds, neuralModel, HeuristicAlignmentPriorWeight);
            }
            else
            {
                mask = ComputeHeuristicKeepMask(openingHandCardIds, isFirstPlayer, provider);
            }

            if (explorationRng != null && explorationProbability > 0.0 && explorationRng.NextDouble() < explorationProbability)
            {
                var flips = explorationRng.NextDouble() < 0.70 ? 1 : 2;
                for (var f = 0; f < flips; f++)
                {
                    mask ^= 1 << explorationRng.Next(n);
                }
            }

            return mask;
        }

        public static IReadOnlyList<string> MaskToReplaceList(IReadOnlyList<string> openingHandCardIds, int keepMask)
        {
            if (openingHandCardIds == null || openingHandCardIds.Count == 0)
                return Array.Empty<string>();
            var replace = new List<string>(openingHandCardIds.Count);
            for (var i = 0; i < openingHandCardIds.Count; i++)
            {
                if ((keepMask & (1 << i)) == 0)
                {
                    replace.Add(openingHandCardIds[i]);
                }
            }
            return replace;
        }

        /// <summary>
        /// Zero-allocation 48-dimensional opening-hand mulligan subset feature extractor.
        /// Encodes ONLY the kept subset, replaced count, turn order, and AI's own remaining deck distribution
        /// (strictly zero opponent hidden-information access).
        /// </summary>
        public static void ExtractOpeningSubsetFeatures(
            IReadOnlyList<string> openingHandCardIds,
            int keepMask,
            bool isFirstPlayer,
            ICardDefinitionProvider provider,
            IReadOnlyList<string>? ownRemainingDeckCardIds,
            float[] output)
        {
            Array.Clear(output, 0, MulliganFeatureCount);
            if (openingHandCardIds == null || openingHandCardIds.Count == 0 || provider == null)
                return;

            var startingGold = isFirstPlayer ? 3 : 4;
            var turnTwoBudget = startingGold + 3;
            var handCount = Math.Min(openingHandCardIds.Count, 10);

            var keptCount = 0;
            var keptTotalCost = 0;
            var keptMinCost = 99;
            var keptPlayableT1 = 0;
            var keptPlayableT2 = 0;
            var keptEconomyProducers = 0;
            var keptDrawEngines = 0;
            var keptEarlyCombatUnits = 0;
            var keptCheapRemoval = 0;
            var keptPowerGen = 0;
            var keptManaGen = 0;
            var keptQiGen = 0;
            var keptHeavyUpkeepUnits = 0;
            var keptUnplayableHeavy = 0;
            var keptReactiveDead = 0;
            var keptTraps = 0;
            var keptDuplicates = 0;

            var keptFantasy = 0;
            var keptMurim = 0;
            var keptScience = 0;
            var keptNeutral = 0;
            var keptEarlyAtk = 0;
            var keptEarlyHp = 0;
            var keptEarlyKeywordUnits = 0;
            var keptBuildings = 0;
            var keptHasCheapBuff = false;
            var keptHasEarlyUnitOrBldg = false;
            var keptHasMagicAmp = false;
            var keptHasCheapMagicSpell = false;
            var keptHasPowerSatellite = false;
            var keptHasTribalSynergy = 0;

            var seenKept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < handCount; i++)
            {
                if ((keepMask & (1 << i)) == 0) continue;
                var cardId = openingHandCardIds[i];
                if (string.IsNullOrWhiteSpace(cardId)) continue;
                if (!TryGetDef(provider, cardId, out var def) || def == null) continue;

                keptCount++;
                if (!seenKept.Add(cardId)) keptDuplicates++;

                var cost = TotalCost(def.Cost);
                keptTotalCost += cost;
                if (cost < keptMinCost) keptMinCost = cost;
                if (cost <= startingGold) keptPlayableT1++;
                if (cost <= turnTwoBudget) keptPlayableT2++;
                if (cost > turnTwoBudget) keptUnplayableHeavy++;

                if (IsDrawEngine(def)) keptDrawEngines++;
                if (IsEconomyEngine(def) || def is PersistentResourceSpellCardDefinition) keptEconomyProducers++;
                if (IsPowerGenerator(def)) keptPowerGen++;
                if (IsManaGenerator(def)) keptManaGen++;
                if (IsQiGenerator(def)) keptQiGen++;

                var isScienceCard = def.Cost.Power > 0 || (def is UnitCardDefinition su && (su.IsScience || su.SciencePowerUpkeep > 0)) ||
                                    (def is BuildingCardDefinition sb && sb.SciencePowerUpkeep > 0) || IsPowerGenerator(def);
                var isFantasyCard = def.Cost.Mana > 0 || IsManaGenerator(def) ||
                                    def.CardId == MagicAmplificationCircleRules.CardId ||
                                    def.CardId == "RedDragon" || def.CardId == "BlueDragon" || def.CardId == "GreenDragon";
                var isMurimCard = def.Cost.Qi > 0 || IsQiGenerator(def) || def.CardId == InnRules.CardId ||
                                  def.CardId == GaebangBranchRules.CardId;
                if (isScienceCard) keptScience++;
                else if (isFantasyCard) keptFantasy++;
                else if (isMurimCard) keptMurim++;
                else keptNeutral++;

                if (def is UnitCardDefinition u)
                {
                    if (cost <= startingGold) keptHasEarlyUnitOrBldg = true;
                    if (u.SciencePowerUpkeep >= 2) keptHeavyUpkeepUnits++;
                    if (cost <= startingGold + 1 && u.Attack > 0 && !IsEconomyEngine(def))
                    {
                        keptEarlyCombatUnits++;
                    }
                    if (cost <= 4)
                    {
                        keptEarlyAtk += u.Attack * Math.Max(1, u.HitsPerAttack);
                        keptEarlyHp += u.Health;
                        if (u.AttackType == AttackType.Ranged || u.HasFlying || u.HasRush || u.HasPiercing || u.HasHiding)
                            keptEarlyKeywordUnits++;
                    }
                    if (u.Races != null)
                    {
                        for (var r = 0; r < u.Races.Count; r++)
                        {
                            if (u.Races[r] == UnitRace.Orc || u.Races[r] == UnitRace.Beast)
                            {
                                keptHasTribalSynergy++;
                                break;
                            }
                        }
                    }
                }
                else if (def is BuildingCardDefinition)
                {
                    keptBuildings++;
                    if (cost <= startingGold) keptHasEarlyUnitOrBldg = true;
                }
                else if (def is TrapSpellCardDefinition)
                {
                    keptTraps++;
                }
                else if (def is DamageSpellCardDefinition dmg)
                {
                    if (cost <= startingGold + 1) keptCheapRemoval++;
                    if (dmg.DamageType == DamageType.Magic && cost <= startingGold + 1) keptHasCheapMagicSpell = true;
                }
                else if (def is ScriptedSpellCardDefinition sc)
                {
                    if (ReactiveTurnOneEffects.Contains(sc.EffectId)) keptReactiveDead++;
                    if (string.Equals(sc.EffectId, BioEnhancerRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(sc.EffectId, LifeInjectorRules.EffectId, StringComparison.OrdinalIgnoreCase))
                    {
                        keptHasCheapBuff = true;
                    }
                }

                if (def.CardId == PowerSatelliteRules.CardId) keptHasPowerSatellite = true;
                if (def.CardId == MagicAmplificationCircleRules.CardId) keptHasMagicAmp = true;

                // [40..47] Key high-impact opening card archetypes
                if (def.CardId == FlyingEyeRules.CardId || def.CardId == FlyingEyesRules.CardId ||
                    def.CardId == ScoutDroneRules.CardId || def.CardId == InnRules.CardId)
                    output[40] = Math.Min(1f, output[40] + 0.5f);
                if (def.CardId == JarOfGreedRules.CardId || def.CardId == RandomBoxRules.CardId)
                    output[41] = Math.Min(1f, output[41] + 0.5f);
                if (def.CardId == "ManaPond" || def.CardId == NuclearPowerPlantRules.CardId || def.CardId == PowerPlantRules.CardId)
                    output[42] = Math.Min(1f, output[42] + 0.5f);
                if (def.CardId == "Microreactor" || def.CardId == "ManaWeaver" || def.CardId == "GoldMiner" ||
                    def.CardId == "GaebangBeggar" || def.CardId == GaebangBranchRules.CardId)
                    output[43] = Math.Min(1f, output[43] + 0.5f);
                if (def.CardId == PowerSatelliteRules.CardId)
                    output[44] = 1f;
                if (def.CardId == HeroRules.CardId || def.CardId == "RedDragon" || def.CardId == "BlueDragon" ||
                    def.CardId == "GreenDragon" || def.CardId == "Daehwandan" || def.CardId == "Nuclear")
                    output[45] = 1f;
                if (def.CardId == "SummonTrap")
                    output[46] = 1f;
                if (def.CardId == "ManaStone" || def.CardId == "ManaStoneBundle" || def.CardId == "PowerBank")
                    output[47] = Math.Min(1f, output[47] + 0.5f);
            }

            // [0..1] Turn order & keep ratio
            output[0] = isFirstPlayer ? 1f : 0f;
            output[1] = keptCount / 5f;

            // [2..17] Kept hand curve & role profile (16 dims)
            var denom = Math.Max(1, keptCount);
            output[2] = keptCount > 0 ? Math.Min(1.5f, keptTotalCost / (float)(keptCount * 6)) : 0f;
            output[3] = keptCount > 0 ? Math.Min(1.5f, keptMinCost / 6f) : 1.0f;
            output[4] = Math.Min(1f, keptPlayableT1 / 4f);
            output[5] = Math.Min(1f, keptPlayableT2 / 4f);
            output[6] = Math.Min(1f, keptEconomyProducers / 3f);
            output[7] = Math.Min(1f, keptDrawEngines / 3f);
            output[8] = Math.Min(1f, keptEarlyCombatUnits / 4f);
            output[9] = Math.Min(1f, keptCheapRemoval / 2f);
            output[10] = Math.Min(1f, keptPowerGen / 3f);
            output[11] = Math.Min(1f, keptManaGen / 3f);
            output[12] = Math.Min(1f, keptQiGen / 3f);
            output[13] = (keptHeavyUpkeepUnits > 0 && keptPowerGen == 0) ? Math.Min(1f, keptHeavyUpkeepUnits / 2f) : 0f;
            output[14] = Math.Min(1f, keptUnplayableHeavy / 4f);
            output[15] = Math.Min(1f, keptReactiveDead / 4f);
            output[16] = Math.Min(1f, keptTraps / 2f);
            output[17] = Math.Min(1f, keptDuplicates / 3f);

            // [18..29] Kept hand civilization, early stats & synergy (12 dims)
            output[18] = keptFantasy / (float)denom;
            output[19] = keptMurim / (float)denom;
            output[20] = keptScience / (float)denom;
            output[21] = keptNeutral / (float)denom;
            output[22] = Math.Min(1.5f, keptEarlyAtk / 80f);
            output[23] = Math.Min(1.5f, keptEarlyHp / 120f);
            output[24] = Math.Min(1f, keptEarlyKeywordUnits / 3f);
            output[25] = Math.Min(1f, keptBuildings / 3f);
            output[26] = (keptHasCheapBuff && keptHasEarlyUnitOrBldg) ? 1f : (keptHasCheapBuff ? -0.5f : 0f);
            output[27] = (keptHasMagicAmp && keptHasCheapMagicSpell) ? 1f : (keptHasMagicAmp ? -0.5f : 0f);
            output[28] = (keptHasPowerSatellite && keptHeavyUpkeepUnits > 0) ? 1f : 0f;
            output[29] = keptHasTribalSynergy >= 2 ? 1f : 0f;

            // [30..39] Expected value of replaced draws from AI's own remaining 28-card deck (10 dims)
            var replaceRatio = Math.Max(0, handCount - keptCount) / 5f;
            if (ownRemainingDeckCardIds != null && ownRemainingDeckCardIds.Count > 0)
            {
                var dkTotal = 0;
                var dkPlayT1 = 0;
                var dkPlayT2 = 0;
                var dkEconOrDraw = 0;
                var dkEarlyCombat = 0;
                var dkPowerGen = 0;
                var dkManaGen = 0;
                var dkQiGen = 0;
                var dkReactiveDead = 0;
                var dkHeavy = 0;
                var dkTraps = 0;

                for (var i = 0; i < ownRemainingDeckCardIds.Count; i++)
                {
                    if (!TryGetDef(provider, ownRemainingDeckCardIds[i], out var d) || d == null) continue;
                    dkTotal++;
                    var c = TotalCost(d.Cost);
                    if (c <= startingGold) dkPlayT1++;
                    if (c <= turnTwoBudget) dkPlayT2++;
                    if (c > turnTwoBudget) dkHeavy++;
                    if (IsEconomyEngine(d) || IsDrawEngine(d) || d is PersistentResourceSpellCardDefinition) dkEconOrDraw++;
                    if (d is UnitCardDefinition du && c <= startingGold + 1 && du.Attack > 0 && !IsEconomyEngine(d)) dkEarlyCombat++;
                    if (IsPowerGenerator(d)) dkPowerGen++;
                    if (IsManaGenerator(d)) dkManaGen++;
                    if (IsQiGenerator(d)) dkQiGen++;
                    if (d is ScriptedSpellCardDefinition ds && ReactiveTurnOneEffects.Contains(ds.EffectId)) dkReactiveDead++;
                    if (d is TrapSpellCardDefinition) dkTraps++;
                }

                if (dkTotal > 0)
                {
                    var inv = 1f / dkTotal;
                    // Scale by replaceRatio so features represent expected contribution of newly drawn cards
                    var weight = 0.25f + 0.75f * replaceRatio;
                    output[30] = dkPlayT1 * inv * weight;
                    output[31] = dkPlayT2 * inv * weight;
                    output[32] = dkEconOrDraw * inv * weight;
                    output[33] = dkEarlyCombat * inv * weight;
                    output[34] = dkPowerGen * inv * weight;
                    output[35] = dkManaGen * inv * weight;
                    output[36] = dkQiGen * inv * weight;
                    output[37] = dkReactiveDead * inv * weight;
                    output[38] = dkHeavy * inv * weight;
                    output[39] = dkTraps * inv * weight;
                }
            }
            else
            {
                // Sensible neutral average deck prior when remaining deck list is unavailable
                var weight = 0.25f + 0.75f * replaceRatio;
                output[30] = 0.35f * weight;
                output[31] = 0.72f * weight;
                output[32] = 0.22f * weight;
                output[33] = 0.25f * weight;
                output[34] = 0.08f * weight;
                output[35] = 0.08f * weight;
                output[36] = 0.08f * weight;
                output[37] = 0.14f * weight;
                output[38] = 0.25f * weight;
                output[39] = 0.06f * weight;
            }
        }

        private int SelectBestKeepMask(
            IReadOnlyList<string> openingHandCardIds,
            bool isFirstPlayer,
            ICardDefinitionProvider provider,
            IReadOnlyList<string>? ownRemainingDeckCardIds,
            AiNeuralValueModel neuralModel,
            float heuristicPriorWeight)
        {
            var n = Math.Min(openingHandCardIds.Count, 10);
            var heuristicMask = ComputeHeuristicKeepMask(openingHandCardIds, isFirstPlayer, provider);
            var totalMasks = 1 << n;
            var features = new float[MulliganFeatureCount];
            var mScratch = new float[neuralModel.MulliganHiddenSize];

            var bestMask = heuristicMask;
            var bestScore = float.NegativeInfinity;

            for (var mask = 0; mask < totalMasks; mask++)
            {
                ExtractOpeningSubsetFeatures(openingHandCardIds, mask, isFirstPlayer, provider, ownRemainingDeckCardIds, features);
                var neuralScore = neuralModel.EvaluateMulliganSubset(features, mScratch);

                var agree = 0;
                for (var i = 0; i < n; i++)
                {
                    if (((mask >> i) & 1) == ((heuristicMask >> i) & 1)) agree++;
                }
                var heuristicAgreement = (2f * agree / Math.Max(1, n)) - 1f;
                var combined = neuralScore + heuristicPriorWeight * heuristicAgreement;
                if (combined > bestScore)
                {
                    bestScore = combined;
                    bestMask = mask;
                }
            }

            return bestMask;
        }

        private int ComputeHeuristicKeepMask(
            IReadOnlyList<string> openingHandCardIds,
            bool isFirstPlayer,
            ICardDefinitionProvider provider)
        {
            var replace = SelectCardsToReplace(openingHandCardIds, isFirstPlayer, provider);
            var replaceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < replace.Count; i++)
            {
                var id = replace[i];
                replaceCounts.TryGetValue(id, out var c);
                replaceCounts[id] = c + 1;
            }

            // Match heuristic replace list back to exact card indices (keeping first copy if 1 of 2 is replaced).
            var n = Math.Min(openingHandCardIds.Count, 10);
            var mask = 0;
            for (var i = n - 1; i >= 0; i--)
            {
                var id = openingHandCardIds[i];
                if (replaceCounts.TryGetValue(id, out var rem) && rem > 0)
                {
                    replaceCounts[id] = rem - 1;
                }
                else
                {
                    mask |= 1 << i;
                }
            }
            return mask;
        }

        private static bool TryGetDef(ICardDefinitionProvider provider, string cardId, out CardDefinition? def)
        {
            def = null;
            if (string.IsNullOrWhiteSpace(cardId) || cardId == AiBattleStateCopy.UnknownCardId) return false;
            try
            {
                def = provider.GetRequired(cardId);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsDrawEngine(CardDefinition def)
        {
            return def.CardId == ScoutDroneRules.CardId ||
                   def.CardId == FlyingEyeRules.CardId ||
                   def.CardId == FlyingEyesRules.CardId ||
                   def.CardId == InnRules.CardId ||
                   def.CardId == JarOfGreedRules.CardId;
        }

        private static bool IsManaGenerator(CardDefinition def)
        {
            if (def is UnitCardDefinition u) return u.TurnStartResourceGain != null && u.TurnStartResourceGain.Mana > 0;
            if (def is BuildingCardDefinition b) return b.TurnStartResourceGain != null && b.TurnStartResourceGain.Mana > 0;
            if (def is PersistentResourceSpellCardDefinition p) return p.TurnStartResourceGain != null && p.TurnStartResourceGain.Mana > 0;
            if (def is ScriptedSpellCardDefinition s)
                return string.Equals(s.EffectId, ManaStoneRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(s.EffectId, ManaStoneBundleRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(s.EffectId, ManaPotionRules.EffectId, StringComparison.OrdinalIgnoreCase);
            return false;
        }

        private static bool IsQiGenerator(CardDefinition def)
        {
            if (def is UnitCardDefinition u) return u.TurnStartResourceGain != null && u.TurnStartResourceGain.Qi > 0;
            if (def is BuildingCardDefinition b) return b.TurnStartResourceGain != null && b.TurnStartResourceGain.Qi > 0;
            if (def is PersistentResourceSpellCardDefinition p) return p.TurnStartResourceGain != null && p.TurnStartResourceGain.Qi > 0;
            if (def is ScriptedSpellCardDefinition s)
                return string.Equals(s.EffectId, ClosedDoorTrainingRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(s.EffectId, StalactiteMilkRules.EffectId, StringComparison.OrdinalIgnoreCase);
            return false;
        }

        private static bool IsEconomyEngine(CardDefinition def)
        {
            if (def is UnitCardDefinition u)
            {
                if (TotalCost(u.TurnStartResourceGain) > 0) return true;
                return u.CardId == ScoutDroneRules.CardId ||
                       u.CardId == FlyingEyeRules.CardId ||
                       u.CardId == FlyingEyesRules.CardId;
            }

            if (def is BuildingCardDefinition b)
            {
                if (TotalCost(b.TurnStartResourceGain) > 0) return true;
                return b.CardId == PowerPlantRules.CardId ||
                       b.CardId == RandomMachineRules.CardId ||
                       b.CardId == GaebangBranchRules.CardId ||
                       b.CardId == "RobotFactory" ||
                       b.CardId == GigaFactoryRules.CardId;
            }

            return false;
        }

        private static bool IsPowerGenerator(CardDefinition def)
        {
            if (def is UnitCardDefinition u) return u.TurnStartResourceGain != null && u.TurnStartResourceGain.Power > 0;
            if (def is BuildingCardDefinition b)
            {
                return (b.TurnStartResourceGain != null && b.TurnStartResourceGain.Power > 0) ||
                       b.CardId == PowerPlantRules.CardId ||
                       b.CardId == PowerSatelliteRules.CardId ||
                       b.CardId == RandomMachineRules.CardId;
            }
            if (def is PersistentResourceSpellCardDefinition p)
                return p.TurnStartResourceGain != null && p.TurnStartResourceGain.Power > 0;
            if (def is ScriptedSpellCardDefinition s)
                return string.Equals(s.EffectId, PowerBankRules.EffectId, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(s.EffectId, RandomBoxRules.EffectId, StringComparison.OrdinalIgnoreCase);
            return false;
        }

        private static int TotalCost(ResourceSet? r)
        {
            return r == null ? 0 : Math.Max(0, r.Mana) + Math.Max(0, r.Qi) + Math.Max(0, r.Power) + Math.Max(0, r.Gold);
        }
    }
}
