using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
#if UNITY_5_3_OR_NEWER
using Newtonsoft.Json.Linq;
#else
using System.Text.Json;
#endif

namespace Project333.Runtime.Infrastructure.Data
{
    public static class CardDatabaseValidator
    {
        private const string RemovedAttributeFieldName = "attribute";

        private static readonly HashSet<string> SupportedScriptedEffectIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "cheonra_jimang",
            "daehwandan",
            "firewall",
            BiochemicalBombRules.EffectId,
            TimedBombRules.EffectId,
            NuclearRules.EffectId,
            EarthquakeRules.EffectId,
            MeteorRules.EffectId,
            FireSpearRules.EffectId,
            PlasmaShieldRules.EffectId,
            ManaShieldRules.EffectId,
            PowerBankRules.EffectId,
            JarOfGreedRules.EffectId,
            ManaStoneRules.EffectId,
            ManaStoneBundleRules.EffectId,
            GuRules.EffectId,
            HuanShuRules.EffectId,
            AcupointSealRules.EffectId,
            CryoGrenadeRules.EffectId,
            WhitePhosphorusGrenadeRules.EffectId,
            FlashbangRules.EffectId,
            KillingStarRules.EffectId,
            StalactiteMilkRules.EffectId,
            EmpRules.EffectId,
            BioEnhancerRules.EffectId,
            FormlessPoisionRules.EffectId,
            DisarmRules.EffectId,
            MayhemRules.EffectId,
            PrimordialQiRules.EffectId,
            LifeInjectorRules.EffectId,
            NanoMachineRules.EffectId,
            ManaPotionRules.EffectId,
            FrostStormRules.EffectId,
            SupereruptionRules.EffectId,
            ClosedDoorTrainingRules.EffectId,
            StarAbsorbingTomeRules.EffectId,
            HPPotionRules.EffectId,
            FastingPillRules.EffectId,
            JetpackRules.EffectId,
            RandomBoxRules.EffectId,
        };

        public static CardDatabaseValidationResult ValidateJson(string json)
        {
            var result = new CardDatabaseValidationResult();
            if (string.IsNullOrWhiteSpace(json))
            {
                result.AddError("Card database JSON is empty.");
                return result;
            }

            try
            {
                ValidateRawJson(json, result);
            }
            catch (Exception exception)
            {
                result.AddError($"Card database JSON could not be parsed: {exception.Message}");
                return result;
            }

            try
            {
                Merge(result, Validate(JsonCardDefinitionDatabase.FromJson(json)));
            }
            catch (Exception exception)
            {
                result.AddError($"Card database JSON could not be converted to card definitions: {exception.Message}");
            }

            return result;
        }

        public static CardDatabaseValidationResult Validate(JsonCardDefinitionDatabase database)
        {
            var result = new CardDatabaseValidationResult();
            if (database == null)
            {
                result.AddError("Card database is null.");
                return result;
            }

            if (database.SchemaVersion != 1)
            {
                result.AddError($"Unsupported schemaVersion '{database.SchemaVersion}'. Expected 1.");
            }

            if (database.Cards == null || database.Cards.Count == 0)
            {
                result.AddError("Card database must contain at least one card.");
                return result;
            }

            ValidateDuplicateIds(database.Cards, result);
            foreach (var card in database.Cards)
            {
                ValidateCard(card, result);
            }

            ValidateRobotFactoryPool(database.Cards, result);
            ValidateDraftPoolShape(database.Cards, result);
            return result;
        }

        private static void Merge(CardDatabaseValidationResult target, CardDatabaseValidationResult source)
        {
            foreach (var error in source.Errors)
            {
                target.AddError(error);
            }

            foreach (var warning in source.Warnings)
            {
                target.AddWarning(warning);
            }
        }

#if UNITY_5_3_OR_NEWER
        private static void ValidateRawJson(string json, CardDatabaseValidationResult result)
        {
            var root = JObject.Parse(json);
            if (root["cards"] is not JArray cards)
            {
                return;
            }

            for (var index = 0; index < cards.Count; index += 1)
            {
                if (cards[index] is not JObject card)
                {
                    continue;
                }

                var cardId = ResolveRawCardId(card["id"], index);
                foreach (var property in card.Properties())
                {
                    ValidateRawPropertyName(property.Name, cardId, result);
                }
            }
        }

        private static string ResolveRawCardId(JToken idToken, int index)
        {
            var id = idToken?.ToString();
            return string.IsNullOrWhiteSpace(id) ? $"#{index}" : id;
        }
#else
        private static void ValidateRawJson(string json, CardDatabaseValidationResult result)
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("cards", out var cards) ||
                cards.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            var index = 0;
            foreach (var card in cards.EnumerateArray())
            {
                if (card.ValueKind != JsonValueKind.Object)
                {
                    index += 1;
                    continue;
                }

                var id = card.TryGetProperty("id", out var idProperty) && idProperty.ValueKind == JsonValueKind.String
                    ? idProperty.GetString()
                    : null;
                var cardId = string.IsNullOrWhiteSpace(id) ? $"#{index}" : id;
                foreach (var property in card.EnumerateObject())
                {
                    ValidateRawPropertyName(property.Name, cardId, result);
                }

                index += 1;
            }
        }
#endif

        private static void ValidateRawPropertyName(string propertyName, string cardId, CardDatabaseValidationResult result)
        {
            if (string.Equals(propertyName, "hasRobot", StringComparison.OrdinalIgnoreCase))
                result.AddError($"Card '{cardId}' uses removed hasRobot field. Use unit races instead.");
            if (string.Equals(propertyName, RemovedAttributeFieldName, StringComparison.OrdinalIgnoreCase))
            {
                result.AddError($"Card '{cardId}' contains removed field '{RemovedAttributeFieldName}'. Remove it from cards.json.");
            }
        }

        private static void ValidateDuplicateIds(IReadOnlyList<JsonCardDefinitionRecord> cards, CardDatabaseValidationResult result)
        {
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var card in cards)
            {
                if (card == null || string.IsNullOrWhiteSpace(card.Id))
                {
                    continue;
                }

                if (!seenIds.Add(card.Id))
                {
                    result.AddError($"Duplicate card id '{card.Id}'.");
                }
            }
        }

        private static void ValidateCard(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card == null)
            {
                result.AddError("Card database contains a null card record.");
                return;
            }

            var id = string.IsNullOrWhiteSpace(card.Id) ? "<missing id>" : card.Id;
            if (string.IsNullOrWhiteSpace(card.Id))
            {
                result.AddError("Card record is missing id.");
            }

            if (string.IsNullOrWhiteSpace(card.DisplayName))
            {
                result.AddError($"Card '{id}' is missing displayName.");
            }

            if (card.DefinitionType != JsonCardDefinitionKind.Unit && card.Races != null)
                result.AddError($"Card '{id}' is not a Unit and must not define races.");
            if (card.Races != null)
            {
                var seenRaces = new HashSet<UnitRace>();
                foreach (var race in card.Races)
                {
                    if (!Enum.IsDefined(typeof(UnitRace), race))
                        result.AddError($"Card '{id}' has unknown race '{race}'.");
                    if (!seenRaces.Add(race))
                        result.AddError($"Card '{id}' repeats race '{race}'.");
                }
            }

            ValidateResourceSet(card.Cost, result, id, "cost", allowPositiveOnly: false);
            ValidateResourceSet(card.TurnStartResourceGain, result, id, "turnStartResourceGain", allowPositiveOnly: true);

            if (card.HasRush && card.DefinitionType != JsonCardDefinitionKind.Unit)
            {
                result.AddError($"Card '{id}' hasRush can only be used by Unit cards.");
            }

            if (card.HasHiding && card.DefinitionType != JsonCardDefinitionKind.Unit)
            {
                result.AddError($"Card '{id}' hasHiding can only be used by Unit cards.");
            }

            if (card.HasFlying &&
                card.DefinitionType != JsonCardDefinitionKind.Unit &&
                card.DefinitionType != JsonCardDefinitionKind.Building)
            {
                result.AddError($"Card '{id}' hasFlying can only be used by Unit or Building cards.");
            }

            if (card.HasPiercing &&
                card.DefinitionType != JsonCardDefinitionKind.Unit &&
                card.DefinitionType != JsonCardDefinitionKind.Building)
            {
                result.AddError($"Card '{id}' hasPiercing can only be used by Unit or Building cards.");
            }

            if (card.HasPiercing &&
                card.DefinitionType == JsonCardDefinitionKind.Building &&
                !card.CanAttack)
            {
                result.AddError($"Card '{id}' hasPiercing requires an attack-capable Building.");
            }

            if (card.SpellPower < 0)
            {
                result.AddError($"Card '{id}' cannot have negative spellPower.");
            }

            if (card.SpellPower > 0 &&
                card.DefinitionType != JsonCardDefinitionKind.Unit &&
                card.DefinitionType != JsonCardDefinitionKind.Building)
            {
                result.AddError($"Card '{id}' spellPower can only be used by Unit or Building cards.");
            }

            if (!Enum.IsDefined(typeof(InvincibleDurationType), card.InvincibleDuration))
            {
                result.AddError($"Card '{id}' has an invalid invincibleDuration.");
            }

            if (card.InvincibleDuration != InvincibleDurationType.None &&
                card.DefinitionType != JsonCardDefinitionKind.Unit &&
                card.DefinitionType != JsonCardDefinitionKind.Building)
            {
                result.AddError(
                    $"Card '{id}' invincibleDuration can only be used by Unit or Building cards.");
            }

            var countedInvincible =
                card.InvincibleDuration == InvincibleDurationType.OwnerTurns ||
                card.InvincibleDuration == InvincibleDurationType.GlobalTurnEnds;
            if (countedInvincible && card.InvincibleOwnerTurns <= 0)
            {
                result.AddError(
                    $"Card '{id}' {card.InvincibleDuration} Invincible requires positive invincibleOwnerTurns.");
            }

            if (!countedInvincible && card.InvincibleOwnerTurns != 0)
            {
                result.AddError(
                    $"Card '{id}' invincibleOwnerTurns must be 0 unless invincibleDuration uses a turn count.");
            }

            if (card.SealboundOwnerTurnStarts < 0)
            {
                result.AddError($"Card '{id}' cannot have negative sealboundOwnerTurnStarts.");
            }

            if (card.SealboundOwnerTurnStarts > 0 &&
                card.DefinitionType != JsonCardDefinitionKind.Unit &&
                card.DefinitionType != JsonCardDefinitionKind.Building)
            {
                result.AddError(
                    $"Card '{id}' sealboundOwnerTurnStarts can only be used by Unit or Building cards.");
            }

            switch (card.DefinitionType)
            {
                case JsonCardDefinitionKind.Unit:
                    ValidateUnit(card, result, id);
                    break;

                case JsonCardDefinitionKind.Building:
                    ValidateBuilding(card, result, id);
                    break;

                case JsonCardDefinitionKind.DamageSpell:
                    ValidateDamageSpell(card, result, id);
                    break;

                case JsonCardDefinitionKind.PersistentResourceSpell:
                    ValidatePersistentResourceSpell(card, result, id);
                    break;

                case JsonCardDefinitionKind.ScriptedSpell:
                    ValidateScriptedSpell(card, result, id);
                    break;

                case JsonCardDefinitionKind.TrapSpell:
                    ValidateTrapSpell(card, result, id);
                    break;

                case JsonCardDefinitionKind.WeaponSpell:
                    ValidateWeaponSpell(card, result, id);
                    break;

                default:
                    result.AddError($"Card '{id}' uses unsupported definitionType '{card.DefinitionType}'.");
                    break;
            }

            ValidateReplicateText(card, result, id);
            ValidateTrapText(card, result, id);
            ValidateWeaponText(card, result, id);

            if (string.Equals(card.Id, RobotFactoryService.CardId, StringComparison.Ordinal))
            {
                ValidateRobotFactory(card, result);
            }

            if (string.Equals(card.Id, GaebangBranchRules.CardId, StringComparison.Ordinal))
            {
                ValidateGaebangBranch(card, result);
            }

            if (string.Equals(card.Id, MerchantCaravanRules.CardId, StringComparison.Ordinal))
            {
                ValidateMerchantCaravan(card, result);
            }

            if (string.Equals(card.Id, InnRules.CardId, StringComparison.Ordinal))
            {
                ValidateInn(card, result);
            }

            if (string.Equals(card.Id, PowerPlantRules.CardId, StringComparison.Ordinal))
            {
                ValidatePowerPlant(card, result);
            }

            if (string.Equals(card.Id, RandomMachineRules.CardId, StringComparison.Ordinal))
            {
                ValidateRandomMachine(card, result);
            }

            if (string.Equals(card.Id, LightsaberRules.CardId, StringComparison.Ordinal))
            {
                ValidateLightsaber(card, result);
            }

            if (string.Equals(card.Id, DemonicSwordRules.CardId, StringComparison.Ordinal))
            {
                ValidateDemonicSword(card, result);
            }

            if (string.Equals(card.Id, HolySwordRules.CardId, StringComparison.Ordinal))
            {
                ValidateHolySword(card, result);
            }

            if (string.Equals(card.Id, NecronomiconRules.CardId, StringComparison.Ordinal))
            {
                ValidateNecronomicon(card, result);
            }

            var mentionsRevive = !string.IsNullOrEmpty(card.SpecialEffectText) && card.SpecialEffectText.Contains(ReviveRules.SpecialEffectText);
            if (ReviveRules.HasRevive(card.Id) &&
                (!mentionsRevive || (card.DefinitionType != JsonCardDefinitionKind.Unit && card.DefinitionType != JsonCardDefinitionKind.Building)))
                result.AddError(card.Id + " must be a Unit or Building whose specialEffectText lists its registered 소생.");
            if (!ReviveRules.HasRevive(card.Id) && mentionsRevive)
                result.AddError(card.Id + " specialEffectText contains 소생 but the card is not registered in ReviveRules.");

            if ((card.DefinitionType == JsonCardDefinitionKind.Unit || card.DefinitionType == JsonCardDefinitionKind.Building) &&
                card.TurnStartResourceGain != null)
            {
                var gainSet = new Project333.Runtime.Domain.Resources.ResourceSet(card.TurnStartResourceGain.Mana, card.TurnStartResourceGain.Qi,
                    card.TurnStartResourceGain.Power, card.TurnStartResourceGain.Gold);
                if (ProductionRules.HasProduction(gainSet) &&
                    (string.IsNullOrEmpty(card.EffectText) || !card.EffectText.StartsWith(ProductionRules.Describe(gainSet), StringComparison.Ordinal)))
                    result.AddError(card.Id + " effectText must start with its 생산 wording '" + ProductionRules.Describe(gainSet) + "'.");
            }

            if (LegacyRules.HasLegacy(card.Id))
            {
                var expected = LegacyRules.GetEffectKind(card.Id) == LegacyEffectKind.DrawCards
                    ? LegacyRules.DrawDescription : LegacyRules.ExplosionDescription;
                if (card.SpecialEffectText != expected || string.IsNullOrEmpty(card.EffectText) || !card.EffectText.Contains(expected))
                    result.AddError(card.Id + " must describe its registered Legacy effect.");
            }

            if (string.Equals(card.Id, NuclearPowerPlantRules.CardId, StringComparison.Ordinal))
            {
                ValidateNuclearPowerPlant(card, result);
            }

            if (string.Equals(card.Id, TimedBombRules.CardId, StringComparison.Ordinal))
            {
                ValidateTimedBomb(card, result);
            }

            if (string.Equals(card.Id, BiochemicalBombRules.CardId, StringComparison.Ordinal))
            {
                ValidateBiochemicalBomb(card, result);
            }

            if (string.Equals(card.Id, JarOfGreedRules.CardId, StringComparison.Ordinal) ||
                string.Equals(card.EffectId, JarOfGreedRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Id != JarOfGreedRules.CardId || card.DisplayName != JarOfGreedRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell || card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.Neutral || card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != JarOfGreedRules.EffectId || card.EffectText != JarOfGreedRules.EffectDescription ||
                    card.Cost == null || card.Cost.Gold != JarOfGreedRules.GoldCost ||
                    card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    card.EffectAmount != JarOfGreedRules.DrawCount || card.Damage != 0 ||
                    card.DamageType != DamageType.None || card.TriggerCount != 0 ||
                    card.HasReplicate || card.HasTrap || !card.IncludeInDraft || card.IncludeInRewards)
                    result.AddError("JarOfGreed must be a non-upgradeable draft-included/reward-excluded Rare Neutral spell costing 1 Gold and drawing 3 cards.");
            }

            if (string.Equals(card.Id, RandomBoxRules.CardId, StringComparison.Ordinal) ||
                string.Equals(card.EffectId, RandomBoxRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Id != RandomBoxRules.CardId || card.DisplayName != RandomBoxRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell || card.Rarity != CardRarity.Uncommon ||
                    card.Affiliation != CardAffiliation.Neutral || card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != RandomBoxRules.EffectId || card.EffectText != RandomBoxRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0 ||
                    card.EffectAmount != RandomBoxRules.ResourceGainAmount || card.Damage != 0 ||
                    card.DamageType != DamageType.None || card.TriggerCount != 0 ||
                    card.HasReplicate || card.HasTrap || !card.IncludeInDraft || card.IncludeInRewards)
                    result.AddError("RandomBox must be a non-upgradeable draft-included/reward-excluded Uncommon Neutral free spell granting 3 of Mana (33%), Qi (33%), or Power (34%).");
            }

            if (string.Equals(card.Id, PowerBankRules.CardId, StringComparison.Ordinal))
            {
                ValidatePowerBank(card, result);
            }

            if (string.Equals(card.Id, ManaStoneRules.CardId, StringComparison.Ordinal))
            {
                ValidateManaStone(card, result);
            }

            if (string.Equals(card.Id, ManaStoneBundleRules.CardId, StringComparison.Ordinal))
            {
                ValidateManaStoneBundle(card, result);
            }

            if (string.Equals(
                    card.Id,
                    TenThousandYearSnowGinsengRules.CardId,
                    StringComparison.Ordinal))
            {
                ValidateTenThousandYearSnowGinseng(card, result);
            }

            if (string.Equals(card.Id, GuRules.CardId, StringComparison.Ordinal))
            {
                ValidateGu(card, result);
            }

            if (string.Equals(card.Id, HuanShuRules.CardId, StringComparison.Ordinal))
            {
                ValidateHuanShu(card, result);
            }

            if (string.Equals(card.Id, WerewolfRules.CardId, StringComparison.Ordinal))
            {
                ValidateWerewolf(card, result);
            }

            if (string.Equals(card.Id, "OrcChieftain", StringComparison.Ordinal))
            {
                ValidateOrcChieftain(card, result);
            }

            if (string.Equals(card.Id, SangunRules.CardId, StringComparison.Ordinal))
            {
                ValidateSangun(card, result);
            }

            if (string.Equals(card.Id, "ShaolinAbbot", StringComparison.Ordinal))
            {
                ValidateShaolinAbbot(card, result);
            }

            if (string.Equals(card.Id, "EmeiAbbot", StringComparison.Ordinal))
            {
                ValidateEmeiAbbot(card, result);
            }

            if (string.Equals(card.Id, "Emei_1st_Disciple", StringComparison.Ordinal))
            {
                ValidateEmeiFirstDisciple(card, result);
            }

            if (string.Equals(card.Id, "Huashan_1st_Disciple", StringComparison.Ordinal))
            {
                ValidateHuashanFirstDisciple(card, result);
            }

            if (string.Equals(card.Id, "HuashanElder", StringComparison.Ordinal))
            {
                ValidateHuashanElder(card, result);
            }

            if (string.Equals(card.Id, AssassinRules.CardId, StringComparison.Ordinal))
            {
                ValidateAssassin(card, result);
            }

            if (string.Equals(card.Id, MasterAssassinRules.CardId, StringComparison.Ordinal))
            {
                ValidateMasterAssassin(card, result);
            }

            if (string.Equals(card.Id, AcidSlimeRules.CardId, StringComparison.Ordinal))
            {
                ValidateAcidSlime(card, result);
            }

            if (string.Equals(card.Id, RelicCollectorRules.CardId, StringComparison.Ordinal))
            {
                ValidateRelicCollector(card, result);
            }

            if (string.Equals(card.Id, PhoenixRules.CardId, StringComparison.Ordinal))
            {
                ValidatePhoenix(card, result);
            }

            if (string.Equals(card.Id, ManaCannonRules.CardId, StringComparison.Ordinal))
            {
                ValidateManaCannon(card, result);
            }

            if (string.Equals(card.Id, GaebangChiefRules.CardId, StringComparison.Ordinal))
            {
                ValidateGaebangChief(card, result);
            }

            if (string.Equals(card.Id, GaebangBeggarRules.CardId, StringComparison.Ordinal))
            {
                ValidateGaebangBeggar(card, result);
            }

            if (string.Equals(card.Id, MurimGrandStrategistRules.CardId, StringComparison.Ordinal))
            {
                ValidateMurimGrandStrategist(card, result);
            }

            if (string.Equals(card.Id, "ElfElder", StringComparison.Ordinal) ||
                string.Equals(card.DisplayName, "엘프 장로", StringComparison.Ordinal))
            {
                ValidateElfElder(card, result);
            }
            if (string.Equals(card.Id, "SkeletonArcher", StringComparison.Ordinal))
            {
                ValidateSkeletonArcher(card, result);
            }

            if (string.Equals(card.Id, OrcBerserkerRules.CardId, StringComparison.Ordinal))
            {
                ValidateOrcBerserker(card, result);
            }

            if (string.Equals(card.Id, OrcWarchiefRules.CardId, StringComparison.Ordinal))
            {
                ValidateOrcWarchief(card, result);
            }

            if (string.Equals(card.Id, OrcShamanRules.CardId, StringComparison.Ordinal))
            {
                ValidateOrcShaman(card, result);
            }

            if (string.Equals(card.Id, MimicRules.CardId, StringComparison.Ordinal))
            {
                ValidateMimic(card, result);
            }

            if (string.Equals(card.Id, "Orge", StringComparison.Ordinal))
            {
                ValidateOrge(card, result);
            }

            if (string.Equals(card.Id, "Troll", StringComparison.Ordinal))
            {
                ValidateTroll(card, result);
            }

            if (string.Equals(card.Id, "Salamander", StringComparison.Ordinal))
            {
                ValidateSalamander(card, result);
            }

            if (string.Equals(card.Id, FrostRules.CardId, StringComparison.Ordinal))
            {
                ValidateFrost(card, result);
            }

            if (string.Equals(card.Id, "Ignis", StringComparison.Ordinal))
            {
                ValidateIgnis(card, result);
            }

            if (string.Equals(card.Id, "Kraken", StringComparison.Ordinal))
            {
                ValidateKraken(card, result);
            }

            if (string.Equals(card.Id, DemonKingRules.CardId, StringComparison.Ordinal))
            {
                ValidateDemonKing(card, result);
            }

            if (string.Equals(card.Id, "GreenDragon", StringComparison.Ordinal))
            {
                ValidateGreenDragon(card, result);
            }

            if (string.Equals(card.Id, "SkyBattleship", StringComparison.Ordinal))
            {
                ValidateSkyBattleship(card, result);
            }

            if (string.Equals(card.Id, StealthBomberRules.CardId, StringComparison.Ordinal))
            {
                ValidateStealthBomber(card, result);
            }

            if (string.Equals(card.Id, A413Rules.CardId, StringComparison.Ordinal))
            {
                ValidateA413(card, result);
            }

            if (string.Equals(card.Id, TankRules.CardId, StringComparison.Ordinal))
            {
                ValidateTank(card, result);
            }

            if (string.Equals(card.Id, ArmoredVehicleRules.CardId, StringComparison.Ordinal))
            {
                ValidateArmoredVehicle(card, result);
            }

            if (string.Equals(card.Id, AntiAircraftGunRules.CardId, StringComparison.Ordinal))
            {
                ValidateAntiAircraftGun(card, result);
            }

            if (string.Equals(card.Id, "A-112", StringComparison.Ordinal))
            {
                ValidateA112(card, result);
            }

            if (string.Equals(card.Id, "A-113", StringComparison.Ordinal))
            {
                ValidateA113(card, result);
            }

            if (string.Equals(card.Id, R320Rules.CardId, StringComparison.Ordinal))
            {
                ValidateR320(card, result);
            }

            if (string.Equals(card.Id, GigaFactoryRules.CardId, StringComparison.Ordinal))
            {
                ValidateGigaFactory(card, result);
            }

            if (string.Equals(card.Id, PowerSatelliteRules.CardId, StringComparison.Ordinal))
            {
                ValidatePowerSatellite(card, result);
            }

            if (string.Equals(card.Id, ScoutDroneRules.CardId, StringComparison.Ordinal))
            {
                ValidateScoutDrone(card, result);
            }

            if (string.Equals(card.Id, FlyingEyeRules.CardId, StringComparison.Ordinal))
            {
                ValidateFlyingEye(card, result);
            }

            if (string.Equals(card.Id, FlyingEyesRules.CardId, StringComparison.Ordinal))
            {
                ValidateFlyingEyes(card, result);
            }

            if (string.Equals(card.Id, "RPG", StringComparison.Ordinal))
            {
                ValidateRpg(card, result);
            }

            if (string.Equals(card.Id, CryoGrenadeRules.CardId, StringComparison.Ordinal))
            {
                ValidateCryoGrenade(card, result);
            }

            if (string.Equals(card.Id, WhitePhosphorusGrenadeRules.CardId, StringComparison.Ordinal))
            {
                ValidateWhitePhosphorusGrenade(card, result);
            }

            if (string.Equals(card.Id, MagicAmplificationCircleRules.CardId, StringComparison.Ordinal))
            {
                var gain = card.TurnStartResourceGain;
                if (card.DisplayName != MagicAmplificationCircleRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.Building || card.Rarity != CardRarity.Common ||
                    card.Affiliation != CardAffiliation.Fantasy || card.ChargeTileFootprint != ChargeTileFootprint.OneByOne ||
                    card.Cost == null || card.Cost.Mana != MagicAmplificationCircleRules.ManaCost ||
                    card.Cost.Power != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0 ||
                    card.CanAttack || card.Attack != 0 || card.Health != MagicAmplificationCircleRules.BaseHealth ||
                    card.PhysicalDefense != 0 || card.MagicDefense != 0 ||
                    card.SpellPower != MagicAmplificationCircleRules.BuildingSpellPower ||
                    card.SpecialEffectText != MagicAmplificationCircleRules.SpecialEffectText ||
                    !string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                    card.HasFlying || card.HasPiercing || card.SciencePowerUpkeep != 0 || card.HasReplicate ||
                    gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards)
                    result.AddError("MagicAmplificationCircle must be the released Common 1x1 Fantasy Building 마법 증폭진: 2 mana, HP 10, DEF 0/0, cannot attack, SpellPower +10, no other effect, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, ManaShieldRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != "마나쉴드" || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != ManaShieldRules.EffectId || card.EffectText != ManaShieldRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != ManaShieldRules.BaseDefenseBonus || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Mana != ManaShieldRules.ManaCost ||
                    card.Cost.Gold != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("ManaShield must be a released Fantasy Common spell costing 1 mana, with a stackable permanent magic-defense bonus of 10 to one Unit or Building, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, AcupointSealRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != "점혈" || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != AcupointSealRules.EffectId || card.EffectText != AcupointSealRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != AcupointSealRules.QiCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("AcupointSeal must be a released Murim Common spell costing 1 qi, stunning one Unit or Master for 2 turn ends, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, KillingStarRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != KillingStarRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != KillingStarRules.EffectId || card.EffectText != KillingStarRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != KillingStarRules.QiCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("KillingStar must be a released Murim Uncommon spell costing 4 qi, granting cast-time-HP Berserker to one Unit or Master without Berserker, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, PrimordialQiRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != PrimordialQiRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != PrimordialQiRules.EffectId || card.EffectText != PrimordialQiRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != PrimordialQiRules.QiCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("PrimordialQi must be a released Murim Uncommon spell costing 4 qi, reducing a friendly Human unit's HP/MaxHP to 1 and adding the lost HP to ATK, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, StalactiteMilkRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != StalactiteMilkRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != StalactiteMilkRules.EffectId || card.EffectText != StalactiteMilkRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != StalactiteMilkRules.QiCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("StalactiteMilk must be a released Murim Rare spell costing 5 qi, fully healing one Unit (excluding Master) and clearing all status debuffs, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, EmpRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != EmpRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != EmpRules.EffectId || card.EffectText != EmpRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != EmpRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("EMP must be a released ScienceCivilization Common spell costing 1 power, draining all opponent power-upkeep summons, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, BioEnhancerRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != BioEnhancerRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != BioEnhancerRules.EffectId || card.EffectText != BioEnhancerRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != BioEnhancerRules.BaseEffectAmount || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != BioEnhancerRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards || card.HasReplicate)
                    result.AddError("BioEnhancer must be a released ScienceCivilization Common spell costing 3 power, granting stackable ATK +10 (+1 per level) to one Unit (excluding Master), no damage, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, FormlessPoisionRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != FormlessPoisionRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Unique || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != FormlessPoisionRules.EffectId || card.EffectText != FormlessPoisionRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != FormlessPoisionRules.QiCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("FormlessPoision must be a released Murim Unique spell costing 7 qi, destroying one Unit (excluding Master), no damage, draft enabled and rewards disabled.");
            }

            if (string.Equals(card.Id, DisarmRules.CardId, StringComparison.Ordinal) ||
                string.Equals(card.EffectId, DisarmRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Id != DisarmRules.CardId ||
                    card.DisplayName != DisarmRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common ||
                    card.Affiliation != CardAffiliation.Neutral ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != DisarmRules.EffectId ||
                    card.EffectText != DisarmRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.TriggerCount != 0 ||
                    card.EffectAmount != 0 ||
                    card.Damage != 0 ||
                    card.DamageType != DamageType.None ||
                    card.Cost == null ||
                    card.Cost.Gold != DisarmRules.GoldCost ||
                    card.Cost.Mana != 0 ||
                    card.Cost.Qi != 0 ||
                    card.Cost.Power != 0 ||
                    !card.IncludeInDraft ||
                    card.IncludeInRewards ||
                    card.HasReplicate)
                {
                    result.AddError("Disarm must be a released Neutral Common spell costing 2 gold, destroying the opponent Master's equipped weapon, no damage, draft enabled and rewards disabled.");
                }
            }

            if (string.Equals(card.Id, MayhemRules.CardId, StringComparison.Ordinal) ||
                string.Equals(card.EffectId, MayhemRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Id != MayhemRules.CardId ||
                    card.DisplayName != MayhemRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.Neutral ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != MayhemRules.EffectId ||
                    card.EffectText != MayhemRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.TriggerCount != 0 ||
                    card.EffectAmount != 0 ||
                    card.Damage != 0 ||
                    card.DamageType != DamageType.None ||
                    card.Cost == null ||
                    card.Cost.Gold != MayhemRules.GoldCost ||
                    card.Cost.Mana != 0 ||
                    card.Cost.Qi != 0 ||
                    card.Cost.Power != 0 ||
                    !card.IncludeInDraft ||
                    card.IncludeInRewards ||
                    card.HasReplicate)
                {
                    result.AddError("Mayhem must be a released Neutral Rare spell costing 4 gold, forcing every unit and Master on the battlefield to attack a random summon, no damage, draft enabled and rewards disabled.");
                }
            }

            if (string.Equals(card.Id, LifeInjectorRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != LifeInjectorRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != LifeInjectorRules.EffectId || card.EffectText != LifeInjectorRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != LifeInjectorRules.BaseEffectAmount || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != LifeInjectorRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards || card.HasReplicate)
                    result.AddError("LifeInjector must be a released ScienceCivilization Common spell costing 3 power, granting stackable Max/Current HP +10 (+1 per level) to one Unit or Master, no damage, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, JetpackRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != JetpackRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != JetpackRules.EffectId || card.EffectText != JetpackRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != JetpackRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("Jetpack must be a released ScienceCivilization Common spell costing 5 power, granting non-stacking Flying to one Unit (excluding Master), no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, FastingPillRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != FastingPillRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != FastingPillRules.EffectId || card.EffectText != FastingPillRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != FastingPillRules.BaseEffectAmount || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != FastingPillRules.QiCost ||
                    card.Cost.Mana != 0 || card.Cost.Gold != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards || card.HasReplicate)
                    result.AddError("FastingPill must be a released Murim Common spell costing 1 qi, immediately healing one own or enemy Unit or Master by 10 (+1 per level), no damage, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, HPPotionRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != HPPotionRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != HPPotionRules.EffectId || card.EffectText != HPPotionRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != HPPotionRules.BaseEffectAmount || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Mana != HPPotionRules.ManaCost ||
                    card.Cost.Gold != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards || card.HasReplicate)
                    result.AddError("HPPotion must be a released Fantasy Common spell costing 3 mana, immediately healing one own or enemy Unit or Master by 20 (+1 per level), no damage, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, StarAbsorbingTomeRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != StarAbsorbingTomeRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != StarAbsorbingTomeRules.EffectId || card.EffectText != StarAbsorbingTomeRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != StarAbsorbingTomeRules.UnitQiCost ||
                    card.Cost.Mana != 0 || card.Cost.Gold != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("StarAbsorbingTome must be a Murim Rare spell costing Qi 4 (Qi 8 on a Master) that grants Life Steal to one own or enemy Unit or Master without it, no upgrade, draft enabled and rewards disabled.");
            }

            if (string.Equals(card.Id, ClosedDoorTrainingRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != ClosedDoorTrainingRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != ClosedDoorTrainingRules.EffectId || card.EffectText != ClosedDoorTrainingRules.EffectText ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Qi != ClosedDoorTrainingRules.QiCost ||
                    card.Cost.Mana != 0 || card.Cost.Gold != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("ClosedDoorTraining must be a Murim Common spell costing Qi 3 that locks the caster's Master (attack, counterattack, move) for 7 turn ends with Qi +2 at each own turn start, no target, no upgrade, draft enabled and rewards disabled.");
            }

            if (string.Equals(card.Id, ManaPotionRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != ManaPotionRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != ManaPotionRules.EffectId || card.EffectText != ManaPotionRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != ManaPotionRules.BaseEffectAmount || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Mana != ManaPotionRules.ManaCost ||
                    card.Cost.Gold != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards || card.HasReplicate)
                    result.AddError("ManaPotion must be a released Fantasy Common spell costing 1 mana, granting stackable SpellPower +10 (+1 per level) until the turn ends, no target or damage, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, FrostStormRules.CardId, StringComparison.Ordinal) ||
                string.Equals(card.EffectId, FrostStormRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Id != FrostStormRules.CardId ||
                    card.DisplayName != FrostStormRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != FrostStormRules.EffectId ||
                    card.EffectText != FrostStormRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.TriggerCount != 0 ||
                    card.EffectAmount != FrostStormRules.BaseEffectAmount ||
                    card.Damage != 0 ||
                    card.DamageType != DamageType.None ||
                    card.Cost == null ||
                    card.Cost.Mana != FrostStormRules.ManaCost ||
                    card.Cost.Gold != 0 ||
                    card.Cost.Qi != 0 ||
                    card.Cost.Power != 0 ||
                    !card.IncludeInDraft ||
                    !card.IncludeInRewards ||
                    card.HasReplicate)
                {
                    result.AddError("FrostStorm must be a released Fantasy Rare spell costing 8 mana, summoning up to 3 Frost units (front-row first, effectAmount 0 +1 per level matching summoned Frost level), no target or damage, draft and rewards enabled.");
                }
            }

            if (string.Equals(card.Id, SupereruptionRules.CardId, StringComparison.Ordinal) ||
                string.Equals(card.EffectId, SupereruptionRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Id != SupereruptionRules.CardId ||
                    card.DisplayName != SupereruptionRules.DisplayName ||
                    card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != SupereruptionRules.EffectId ||
                    card.EffectText != SupereruptionRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.TriggerCount != 0 ||
                    card.EffectAmount != SupereruptionRules.BaseEffectAmount ||
                    card.Damage != 0 ||
                    card.DamageType != DamageType.None ||
                    card.Cost == null ||
                    card.Cost.Mana != SupereruptionRules.ManaCost ||
                    card.Cost.Gold != 0 ||
                    card.Cost.Qi != 0 ||
                    card.Cost.Power != 0 ||
                    !card.IncludeInDraft ||
                    !card.IncludeInRewards ||
                    card.HasReplicate)
                {
                    result.AddError("Supereruption must be a released Fantasy Rare spell costing 8 mana, summoning up to 3 Ignis units (front-row first, effectAmount 0 +1 per level matching summoned Ignis level), no target or damage, draft and rewards enabled.");
                }
            }

            if (string.Equals(card.Id, NanoMachineRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != NanoMachineRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != NanoMachineRules.EffectId || card.EffectText != NanoMachineRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != NanoMachineRules.BaseEffectAmount || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != NanoMachineRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards || card.HasReplicate)
                    result.AddError("NanoMachine must be a released ScienceCivilization Uncommon spell costing 3 power, granting stackable end-turn HP heal +10 (+1 per level) to one Unit (excluding Master), no damage, draft and rewards enabled.");
            }

            if (string.Equals(card.Id, FlashbangRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != FlashbangRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != FlashbangRules.EffectId || card.EffectText != FlashbangRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != 0 || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != FlashbangRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("Flashbang must be a released ScienceCivilization Common spell costing 1 power, revealing Hiding and stunning all enemy occupants until turn end, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, PlasmaShieldRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != "플라즈마 쉴드" || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != PlasmaShieldRules.EffectId || card.EffectText != PlasmaShieldRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.EffectAmount != PlasmaShieldRules.BaseDefenseBonus || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.Cost == null || card.Cost.Power != PlasmaShieldRules.PowerCost ||
                    card.Cost.Gold != 0 || card.Cost.Qi != 0 || card.Cost.Mana != 0 ||
                    !card.IncludeInDraft || card.IncludeInRewards || card.HasReplicate)
                    result.AddError("PlasmaShield must be a released Science Common spell costing 1 power, with a stackable permanent physical-defense bonus of 10 to one Unit or Building, no damage, draft enabled, rewards disabled, and no upgrades.");
            }

            if (string.Equals(card.Id, FireSpearRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != "파이어스피어" || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != FireSpearRules.EffectId || card.EffectText != FireSpearRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.TriggerCount != 0 ||
                    card.Damage != FireSpearRules.BaseDamage || card.DamageType != DamageType.Magic ||
                    card.Cost == null || card.Cost.Mana != FireSpearRules.ManaCost ||
                    card.Cost.Gold != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards)
                    result.AddError("FireSpear must be a released Fantasy Common spell costing 3 mana with Magic damage 30 to the selected column, enabled in draft and rewards.");
            }

            if (string.Equals(card.Id, MeteorRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != "메테오" || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Unique || card.Affiliation != CardAffiliation.Fantasy ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != MeteorRules.EffectId || card.EffectText != MeteorRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.Damage != MeteorRules.BaseDamage || card.DamageType != DamageType.Magic ||
                    card.Cost == null || card.Cost.Mana != MeteorRules.ManaCost ||
                    card.Cost.Gold != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards)
                    result.AddError("Meteor must be a released Fantasy Unique spell costing 7 mana with Magic damage 40 to the whole enemy board, enabled in draft and rewards.");
            }

            if (string.Equals(card.Id, EarthquakeRules.CardId, StringComparison.Ordinal))
            {
                if (card.DisplayName != "지진" || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                    card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Neutral ||
                    card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != EarthquakeRules.EffectId || card.EffectText != EarthquakeRules.EffectDescription ||
                    !string.IsNullOrWhiteSpace(card.SpecialEffectText) ||
                    card.Damage != EarthquakeRules.BaseDamage || card.DamageType != DamageType.Physical ||
                    card.Cost == null || card.Cost.Gold != EarthquakeRules.GoldCost ||
                    card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards)
                    result.AddError("Earthquake must be a released Neutral Uncommon spell costing 3 gold with Physical damage 10 and triple building damage, enabled in draft and rewards.");
            }

            if (string.Equals(card.Id, NuclearRules.CardId, StringComparison.Ordinal))
            {
                if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell || card.Rarity != CardRarity.Legendary ||
                    card.Affiliation != CardAffiliation.ScienceCivilization || card.ChargeTileFootprint != ChargeTileFootprint.None ||
                    card.EffectId != NuclearRules.EffectId || card.EffectText != NuclearRules.EffectDescription ||
                    card.Damage != 100 || card.DamageType != DamageType.Fixed ||
                    card.Cost == null || card.Cost.Power != NuclearRules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0 ||
                    !card.IncludeInDraft || !card.IncludeInRewards)
                    result.AddError($"Nuclear must be a released Legendary Science spell costing {NuclearRules.PowerCost} power with Fixed damage 100 and its confirmed effect, enabled in draft and rewards.");
            }

            if (string.Equals(card.Id, HeroRules.CardId, StringComparison.Ordinal))
            {
                ValidateHero(card, result);
            }
        }

        private static void ValidateHero(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Legendary ||
                card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("Hero must be a Legendary 1x1 Neutral Unit.");
            }

            if (card.Cost == null ||
                card.Cost.Mana != 0 ||
                card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != HeroRules.GoldCost)
            {
                result.AddError("Hero must cost exactly 3 gold.");
            }

            if (card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Fixed ||
                card.Attack != HeroRules.BaseAttack ||
                card.Health != HeroRules.BaseHealth ||
                card.PhysicalDefense != HeroRules.PhysicalDefense ||
                card.MagicDefense != HeroRules.MagicDefense ||
                !card.CanMove)
            {
                result.AddError("Hero must use melee Fixed ATK 33, HP 33, DEF 0/0, and be movable.");
            }

            if (!card.HasRush || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0)
            {
                result.AddError("Hero must have Rush and no innate Invincible.");
            }

            if (!card.IncludeInDraft || !card.IncludeInRewards)
            {
                result.AddError("Hero must be enabled in draft and rewards.");
            }

            if (card.EffectText != HeroRules.EffectDescription || card.SpecialEffectText != "속공")
            {
                result.AddError("Hero must describe its normal-attack kill bonus and only list Rush as its special effect.");
            }
        }

        private static void ValidateDemonKing(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Legendary ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("DemonKing must be a Legendary 1x1 Fantasy Unit.");
            }

            if (card.Cost == null ||
                card.Cost.Mana != DemonKingRules.ManaCost ||
                card.Cost.Gold != DemonKingRules.GoldCost ||
                card.Cost.Qi != 0 || card.Cost.Power != 0)
            {
                result.AddError("DemonKing must cost exactly 3 mana and 3 gold.");
            }

            if (card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Magic ||
                card.Attack != DemonKingRules.BaseAttack ||
                card.Health != DemonKingRules.BaseHealth ||
                card.PhysicalDefense != DemonKingRules.PhysicalDefense ||
                card.MagicDefense != DemonKingRules.MagicDefense ||
                !card.CanMove)
            {
                result.AddError("DemonKing must use melee Magic ATK 33, HP 33, DEF 3/3, and be movable.");
            }

            if (card.IncludeInDraft || card.IncludeInRewards)
            {
                result.AddError("DemonKing must stay disabled in draft and rewards until its art is ready.");
            }

            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("사망") ||
                !card.EffectText.Contains("봉인") ||
                !card.EffectText.Contains(DemonKingRules.RevivalTurnStarts.ToString()) ||
                !card.EffectText.Contains(DemonKingRules.RevivalStatGain.ToString()))
            {
                result.AddError("DemonKing effectText must describe its repeating three-turn sealed revival and +33/+33 growth.");
            }
        }

        private static void ValidateManaCannon(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "마나 대포" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("ManaCannon must be the released Uncommon 1x1 Fantasy Unit 마나 대포, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != ManaCannonRules.ManaCost || card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("ManaCannon must cost exactly 2 mana.");
            if (card.Attack != ManaCannonRules.BaseAttack || card.Health != ManaCannonRules.BaseHealth ||
                card.AttackType != AttackType.Ranged || card.DamageType != DamageType.Magic ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("ManaCannon must use ranged Magic ATK 40, HP 10, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 0)
                result.AddError("ManaCannon must explicitly have no unit races.");
            var gain = card.TurnStartResourceGain;
            if (card.EffectText != ManaCannonRules.EffectDescription || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.HasBerserker || card.HasEndure || card.HasShielder ||
                card.HasLifeSteal || card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasHiding ||
                card.HasFlying || card.HasPiercing || card.IsScience || card.SciencePowerUpkeep != 0 ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 ||
                card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("ManaCannon must have only its one-mana attack cost, one ordinary attack, no innate traits, resource production or upkeep.");
        }

        private static void ValidateGaebangChief(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "개방 방주" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Unique || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("GaebangChief must be the released Unique 1x1 Murim Unit 개방 방주, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Qi != GaebangChiefRules.QiCost || card.Cost.Mana != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("GaebangChief must cost exactly 7 qi.");
            if (card.Attack != GaebangChiefRules.BaseAttack || card.Health != GaebangChiefRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("GaebangChief must use melee Physical ATK 10, HP 60, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("GaebangChief must have exactly the Human race.");
            var gain = card.TurnStartResourceGain;
            if (card.EffectText != GaebangChiefRules.EffectDescription || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.HasBerserker || card.HasEndure || card.HasShielder ||
                card.HasLifeSteal || card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasHiding ||
                card.HasFlying || card.HasPiercing || card.IsScience || card.SciencePowerUpkeep != 0 ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 ||
                card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("GaebangChief must have only its current-gold attack effect, one ordinary attack, no innate traits, resource production or upkeep.");
        }

        private static void ValidateElfElder(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.Id != "ElfElder" || card.DisplayName != "엘프 장로" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("ElfElder must use its canonical ID and be the released Rare 1x1 Fantasy Unit 엘프 장로, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 5 || card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("ElfElder must cost exactly 5 mana.");
            if (card.Attack != 30 || card.Health != 25 || card.AttackType != AttackType.Ranged ||
                card.DamageType != DamageType.Physical || card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("ElfElder must use ranged Physical ATK 30, HP 25, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Elf)
                result.AddError("ElfElder must have exactly the Elf race.");
            var gain = card.TurnStartResourceGain;
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "관통\n속공" || !card.HasRush || !card.HasPiercing || card.HasBerserker || card.HasEndure ||
                card.HasShielder || card.HasLifeSteal || card.CanAttackOnSummon || card.HasReplicate ||
                card.HasHiding || card.HasFlying || card.IsScience || card.SciencePowerUpkeep != 0 ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("ElfElder must have only Piercing and Rush, one ordinary attack, no card effect, resource production or upkeep.");
        }

        private static void ValidateGreenDragon(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "청룡" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Legendary || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("GreenDragon must be a released Legendary 1x1 Murim Unit 청룡, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Qi != 9 || card.Cost.Mana != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("GreenDragon must cost exactly 9 qi.");
            if (card.Attack != 33 || card.Health != 55 || card.AttackType != AttackType.Ranged ||
                card.DamageType != DamageType.Physical || card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("GreenDragon must use ranged Physical ATK 33, HP 55, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Dragon)
                result.AddError("GreenDragon must have exactly the Dragon race.");
            var gain = card.TurnStartResourceGain;
            if (card.EffectText != "내 턴 종료 시 내 타일들 위의 유닛들의 체력 +33 회복" || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "비행" || !card.HasFlying || card.HasBerserker || card.HasEndure ||
                card.HasShielder || card.HasLifeSteal || card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.HasHiding || card.HasPiercing || card.IsScience || card.SciencePowerUpkeep != 0 ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("GreenDragon must have only its end-turn healing effect and Flying, one ordinary attack, no resource production or upkeep.");
        }

        private static void ValidateSkyBattleship(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "공중전함" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Unique || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("SkyBattleship must be a released Unique 1x1 ScienceCivilization Unit 공중전함, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != 10 || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("SkyBattleship must cost exactly 10 power.");
            if (card.Attack != 100 || card.Health != 90 || card.AttackType != AttackType.Ranged ||
                card.DamageType != DamageType.Physical || card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("SkyBattleship must use ranged Physical ATK 100, HP 90, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("SkyBattleship must have exactly the Robot (기계) race.");
            var gain = card.TurnStartResourceGain;
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !card.HasFlying || !card.IsScience || card.SciencePowerUpkeep != 3 ||
                card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("SkyBattleship must have only Flying and sciencePowerUpkeep 3, one ordinary attack, no card effect or resource production.");
        }
        private static void ValidateAntiAircraftGun(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != AntiAircraftGunRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("AntiAircraftGun must be a released Common 1x1 ScienceCivilization Unit 대공포, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != AntiAircraftGunRules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("AntiAircraftGun must cost exactly 3 power.");
            if (card.Attack != AntiAircraftGunRules.BaseAttack || card.Health != AntiAircraftGunRules.BaseHealth ||
                card.AttackType != AttackType.Ranged || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != AntiAircraftGunRules.PhysicalDefense || card.MagicDefense != AntiAircraftGunRules.MagicDefense || card.CanMove)
                result.AddError("AntiAircraftGun must use ranged Physical ATK 20, HP 30, DEF 0/0 and be immovable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("AntiAircraftGun must have exactly the Robot (기계) race.");
            if (card.EffectText != AntiAircraftGunRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != AntiAircraftGunRules.SpecialEffectText)
                result.AddError("AntiAircraftGun must have its flying x3 effect text and the 이동 불가 special effect.");
            var gain = card.TurnStartResourceGain;
            if (card.IsScience || card.SciencePowerUpkeep != 0 || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("AntiAircraftGun must have no power upkeep, one ordinary single-hit attack and no other special effects.");
        }

        private static void ValidateWhitePhosphorusGrenade(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != WhitePhosphorusGrenadeRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("WhitePhosphorusGrenade must be a released Common ScienceCivilization ScriptedSpell 백린 수류탄, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != WhitePhosphorusGrenadeRules.PowerCost || card.Cost.Gold != 0)
                result.AddError("WhitePhosphorusGrenade must cost exactly 3 power.");
            if (card.EffectId != WhitePhosphorusGrenadeRules.EffectId || card.EffectText != WhitePhosphorusGrenadeRules.EffectDescription ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.Damage != WhitePhosphorusGrenadeRules.BaseDamage ||
                card.DamageType != DamageType.Physical || card.TriggerCount != WhitePhosphorusGrenadeRules.TriggerCount ||
                card.EffectAmount != 0 || card.HasReplicate)
                result.AddError("WhitePhosphorusGrenade must use effectId white_phosphorus_grenade with 20 Physical damage, 10 triggers, and no replicate.");
        }

        private static void ValidateCryoGrenade(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != CryoGrenadeRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None || !card.IncludeInDraft || card.IncludeInRewards)
                result.AddError("CryoGrenade must be a released Common ScienceCivilization ScriptedSpell 빙결 수류탄, enabled in draft and excluded from rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != CryoGrenadeRules.PowerCost || card.Cost.Gold != 0)
                result.AddError("CryoGrenade must cost exactly 1 power.");
            if (card.EffectId != CryoGrenadeRules.EffectId || card.EffectText != CryoGrenadeRules.EffectDescription ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText) || card.Damage != 0 || card.DamageType != DamageType.None ||
                card.TriggerCount != 0 || card.EffectAmount != 0 || card.HasReplicate)
                result.AddError("CryoGrenade must use effectId cryo_grenade with 2x2 freeze effectText and no direct damage or replicate.");
        }

        private static void ValidateRpg(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "알라의 요술봉" || card.DefinitionType != JsonCardDefinitionKind.DamageSpell ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("RPG must be a released Common ScienceCivilization DamageSpell 알라의 요술봉, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 4 || card.Cost.Gold != 0)
                result.AddError("RPG must cost exactly 4 power.");
            if (card.DamageType != DamageType.Physical || card.Damage != 40)
                result.AddError("RPG must deal exactly 40 Physical damage.");
            if (card.EffectText != "선택한 소환물에게 물리 데미지를 입힌다." || !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("RPG effectText must be '선택한 소환물에게 물리 데미지를 입힌다.' with no specialEffectText.");
            if (card.HasReplicate)
                result.AddError("RPG must not have Replicate.");
        }

        private static void ValidateA112(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "A-112" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("A-112 must be a released Common 1x1 ScienceCivilization Unit A-112, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != 4 || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("A-112 must cost exactly 4 power.");
            if (card.Attack != 60 || card.Health != 30 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("A-112 must use melee Physical ATK 60, HP 30, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("A-112 must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "전력 소모:1")
                result.AddError("A-112 must have no effectText/effectId and specialEffectText '전력 소모:1'.");
            var gain = card.TurnStartResourceGain;
            if (!card.IsScience || card.SciencePowerUpkeep != 1 || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("A-112 must have power upkeep 1, one ordinary single-hit attack and no other special effects.");
        }

        private static void ValidateA113(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "A-113" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("A-113 must be a released Common 1x1 ScienceCivilization Unit A-113, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != 5 || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("A-113 must cost exactly 5 power.");
            if (card.Attack != 40 || card.Health != 30 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("A-113 must use melee Physical ATK 40, HP 30, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("A-113 must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "관통, 전력소모:1")
                result.AddError("A-113 must have no effectText/effectId and specialEffectText '관통, 전력소모:1'.");
            var gain = card.TurnStartResourceGain;
            if (!card.IsScience || card.SciencePowerUpkeep != 1 || !card.HasPiercing || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("A-113 must have Piercing, power upkeep 1, one ordinary single-hit attack and no other special effects.");
        }

        private static void ValidateR320(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != R320Rules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("R-320 must be a released Common 1x1 ScienceCivilization Unit R-320, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != R320Rules.PlayPowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError($"R-320 must cost exactly {R320Rules.PlayPowerCost} power.");
            if (card.Attack != R320Rules.BaseAttack || card.Health != R320Rules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("R-320 must use melee Physical ATK 3, HP 10, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("R-320 must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != R320Rules.SpecialEffectText)
                result.AddError("R-320 must have no effectText/effectId and exact active repair specialEffectText.");
            var gain = card.TurnStartResourceGain;
            if (card.IsScience || card.SciencePowerUpkeep != 0 || card.HasPiercing || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                (gain != null && (gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)))
                result.AddError("R-320 must have no power upkeep and no unrelated special effects.");
        }

        private static void ValidateGigaFactory(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != GigaFactoryRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("GigaFactory must be a released Rare 1x1 ScienceCivilization Building 기가 팩토리, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != GigaFactoryRules.PlayPowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("GigaFactory must cost exactly 3 power.");
            if (card.Attack != 0 || card.Health != GigaFactoryRules.BaseHealth || card.CanAttack ||
                card.DamageType != DamageType.None || card.PhysicalDefense != 0 || card.MagicDefense != 0)
                result.AddError("GigaFactory must use ATK 0, HP 20, DEF 0/0, no attack, and DamageType None.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != GigaFactoryRules.SpecialEffectText)
                result.AddError("GigaFactory must have no effectText/effectId and exact active copy specialEffectText.");
            var gain = card.TurnStartResourceGain;
            if (card.SciencePowerUpkeep != 0 || card.HasPiercing || card.HasFlying || card.CanAttackOnSummon ||
                card.HasReplicate || card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 ||
                card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                (gain != null && (gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)))
                result.AddError("GigaFactory must have no power upkeep and no unrelated special effects.");
        }

        private static void ValidatePowerSatellite(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != PowerSatelliteRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Unique || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("PowerSatellite must be a released Unique 1x1 ScienceCivilization Building 발전 위성, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != PowerSatelliteRules.PlayPowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError($"PowerSatellite must cost exactly {PowerSatelliteRules.PlayPowerCost} power.");
            if (card.Attack != 0 || card.Health != PowerSatelliteRules.BaseHealth || card.CanAttack ||
                card.DamageType != DamageType.None || card.PhysicalDefense != 0 || card.MagicDefense != 0)
                result.AddError("PowerSatellite must use ATK 0, HP 20, DEF 0/0, no attack, and DamageType None.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != PowerSatelliteRules.SpecialEffectText || !card.HasFlying)
                result.AddError("PowerSatellite must have no effectText/effectId, exact upkeep exemption + 비행 specialEffectText, and Flying.");
            var gain = card.TurnStartResourceGain;
            if (card.SciencePowerUpkeep != 0 || card.HasPiercing || card.CanAttackOnSummon ||
                card.HasReplicate || card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 ||
                card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                (gain != null && (gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)))
                result.AddError("PowerSatellite must have no power upkeep and no unrelated special effects.");
        }

        private static void ValidateScoutDrone(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != ScoutDroneRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("ScoutDrone must be a released Common 1x1 ScienceCivilization Unit 정찰 드론, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != ScoutDroneRules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("ScoutDrone must cost exactly 2 power.");
            if (card.Attack != ScoutDroneRules.BaseAttack || card.Health != ScoutDroneRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("ScoutDrone must use melee Physical ATK 10, HP 10, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("ScoutDrone must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != ScoutDroneRules.SpecialEffectText || !card.HasFlying)
                result.AddError("ScoutDrone must have no effectText/effectId, exact turn-start draw + 비행 specialEffectText, and Flying.");
            var gain = card.TurnStartResourceGain;
            if (card.IsScience || card.SciencePowerUpkeep != 0 || card.HasPiercing || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                (gain != null && (gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)))
                result.AddError("ScoutDrone must have no power upkeep and no unrelated special effects.");
        }

        // 플라잉 아이 (user-confirmed 2026-12-02).
        private static void ValidateFlyingEye(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != FlyingEyeRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("FlyingEye must be a released Common 1x1 Neutral Unit 플라잉 아이, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Gold != FlyingEyeRules.GoldCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0)
                result.AddError($"FlyingEye must cost exactly {FlyingEyeRules.GoldCost} gold.");
            if (card.Attack != FlyingEyeRules.BaseAttack || card.Health != FlyingEyeRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError($"FlyingEye must use melee Physical ATK {FlyingEyeRules.BaseAttack}, HP {FlyingEyeRules.BaseHealth}, DEF 0/0 and be movable.");
            if (card.Races != null && card.Races.Length != 0)
                result.AddError("FlyingEye must have no race.");
            if (card.EffectText != FlyingEyeRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != FlyingEyeRules.SpecialEffectText || !card.HasFlying)
                result.AddError("FlyingEye must have the exact turn-start draw effectText, no effectId, and only Flying (비행).");
            var gain = card.TurnStartResourceGain;
            if (card.IsScience || card.SciencePowerUpkeep != 0 || card.HasPiercing || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                (gain != null && (gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)))
                result.AddError("FlyingEye must have no upkeep and no special effects other than Flying.");
        }

        // 플라잉 아이즈 (user-confirmed 2026-12-02).
        private static void ValidateFlyingEyes(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != FlyingEyesRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("FlyingEyes must be a released Common 1x1 Neutral Unit 플라잉 아이즈, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Gold != FlyingEyesRules.GoldCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0)
                result.AddError($"FlyingEyes must cost exactly {FlyingEyesRules.GoldCost} gold.");
            if (card.Attack != FlyingEyesRules.BaseAttack || card.Health != FlyingEyesRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError($"FlyingEyes must use melee Physical ATK {FlyingEyesRules.BaseAttack}, HP {FlyingEyesRules.BaseHealth}, DEF 0/0 and be movable.");
            if (card.Races != null && card.Races.Length != 0)
                result.AddError("FlyingEyes must have no race.");
            if (card.EffectText != FlyingEyesRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != FlyingEyesRules.SpecialEffectText || !card.HasFlying)
                result.AddError("FlyingEyes must have the exact turn-start draw effectText, no effectId, and only Flying (비행).");
            var gain = card.TurnStartResourceGain;
            if (card.IsScience || card.SciencePowerUpkeep != 0 || card.HasPiercing || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                (gain != null && (gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)))
                result.AddError("FlyingEyes must have no upkeep and no special effects other than Flying.");
        }

        private static void ValidateArmoredVehicle(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != ArmoredVehicleRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("ArmoredVehicle must be a released Common 1x1 ScienceCivilization Unit 장갑차, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != ArmoredVehicleRules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("ArmoredVehicle must cost exactly 3 power.");
            if (card.Attack != ArmoredVehicleRules.BaseAttack || card.Health != ArmoredVehicleRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != ArmoredVehicleRules.PhysicalDefense || card.MagicDefense != ArmoredVehicleRules.MagicDefense || !card.CanMove)
                result.AddError("ArmoredVehicle must use melee Physical ATK 15, HP 25, DEF 20/0 and be able to move.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("ArmoredVehicle must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != ArmoredVehicleRules.SpecialEffectText)
                result.AddError("ArmoredVehicle must have no card effect and only the 전력 소모:1 special effect.");
            var gain = card.TurnStartResourceGain;
            if (!card.IsScience || card.SciencePowerUpkeep != ArmoredVehicleRules.PowerUpkeep || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("ArmoredVehicle must have only sciencePowerUpkeep 1, one ordinary single-hit attack, no resource production.");
        }

        private static void ValidateTank(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != TankRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Tank must be a released Uncommon 1x1 ScienceCivilization Unit 탱크, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != TankRules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("Tank must cost exactly 8 power.");
            if (card.Attack != TankRules.BaseAttack || card.Health != TankRules.BaseHealth ||
                card.AttackType != AttackType.Ranged || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != TankRules.PhysicalDefense || card.MagicDefense != TankRules.MagicDefense || !card.CanMove)
                result.AddError("Tank must use ranged Physical ATK 60, HP 60, DEF 10/0 and be able to move.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("Tank must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != TankRules.SpecialEffectText)
                result.AddError("Tank must have no card effect and only the 전력 소모:2 special effect.");
            var gain = card.TurnStartResourceGain;
            if (!card.IsScience || card.SciencePowerUpkeep != TankRules.PowerUpkeep || card.HitsPerAttack != 1 ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Tank must have only sciencePowerUpkeep 2, one ordinary single-hit attack, no resource production.");
        }

        private static void ValidateA413(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != A413Rules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("A-413 must be a released Common 1x1 ScienceCivilization Unit A-413, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != A413Rules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError($"A-413 must cost exactly {A413Rules.PowerCost} power.");
            if (card.Attack != A413Rules.BaseAttack || card.Health != A413Rules.BaseHealth ||
                card.AttackType != AttackType.Ranged || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != A413Rules.PhysicalDefense || card.MagicDefense != A413Rules.MagicDefense || !card.CanMove)
                result.AddError("A-413 must use ranged Physical ATK 10, HP 10, DEF 0/0 and be able to move.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("A-413 must have exactly the Robot (기계) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != A413Rules.SpecialEffectText)
                result.AddError("A-413 must have no card effect and the 3연타/전력 소모:1 special effects.");
            var gain = card.TurnStartResourceGain;
            if (card.HitsPerAttack != A413Rules.HitsPerAttack || !card.IsScience || card.SciencePowerUpkeep != A413Rules.PowerUpkeep ||
                card.HasHiding || card.HasFlying || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("A-413 must have only Triple Attack (hitsPerAttack 3) and sciencePowerUpkeep 1, one attack per turn, no resource production.");
        }

        private static void ValidateStealthBomber(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != StealthBomberRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("StealthBomber must be a released Uncommon 1x1 ScienceCivilization Unit 스텔스 폭격기, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Power != StealthBomberRules.PowerCost || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
                result.AddError("StealthBomber must cost exactly 4 power.");
            if (card.Attack != StealthBomberRules.BaseAttack || card.Health != StealthBomberRules.BaseHealth ||
                card.AttackType != AttackType.Ranged || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != StealthBomberRules.PhysicalDefense || card.MagicDefense != StealthBomberRules.MagicDefense || !card.CanMove)
                result.AddError("StealthBomber must use ranged Physical ATK 40, HP 4, DEF 0/0 and be able to move.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Robot)
                result.AddError("StealthBomber must have exactly the Robot (기계) race.");
            if (card.EffectText != StealthBomberRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != StealthBomberRules.SpecialEffectText)
                result.AddError("StealthBomber must have its building-attack rehide text and 은신/비행/전력 소모:2 special effects.");
            var gain = card.TurnStartResourceGain;
            if (!card.HasHiding || !card.HasFlying || !card.IsScience || card.SciencePowerUpkeep != StealthBomberRules.PowerUpkeep ||
                card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasRush || card.CanAttackOnSummon || card.HasReplicate || card.HasPiercing ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("StealthBomber must have only Hiding, Flying and sciencePowerUpkeep 2, one ordinary attack, no resource production.");
        }

        private static void ValidateSkeletonArcher(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "스켈레톤아처" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("SkeletonArcher must be the released Common 1x1 Fantasy Unit 스켈레톤아처, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 1 || card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("SkeletonArcher must cost exactly 1 mana.");
            if (card.Attack != 10 || card.Health != 3 || card.AttackType != AttackType.Ranged ||
                card.DamageType != DamageType.Physical || card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("SkeletonArcher must use ranged Physical ATK 10, HP 3, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Undead)
                result.AddError("SkeletonArcher must have exactly the Undead race.");
            var gain = card.TurnStartResourceGain;
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != ReviveRules.SpecialEffectText || card.HasBerserker || card.HasEndure ||
                card.HasShielder || card.HasLifeSteal || card.HasRush || card.CanAttackOnSummon || card.HasReplicate ||
                card.HasHiding || card.HasFlying || card.HasPiercing || card.IsScience || card.SciencePowerUpkeep != 0 ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.SealboundOwnerTurnStarts != 0 ||
                card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None || card.InvincibleOwnerTurns != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("SkeletonArcher must have only 소생, one ordinary attack, no card effect or other innate traits, and no resource production or upkeep.");
        }

        private static void ValidateOrcChieftain(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "오크 족장" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("OrcChieftain must be the released Rare 1x1 Fantasy Unit 오크 족장.");
            if (card.Cost == null || card.Cost.Mana != 7 || card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("OrcChieftain must cost exactly 7 mana.");
            if (card.Attack != 50 || card.Health != 70 || card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Physical || card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("OrcChieftain must use melee Physical ATK 50, HP 70, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Orc)
                result.AddError("OrcChieftain must have exactly the Orc race.");
            if (card.EffectText != "내 전장의 현재·이후 오크 유닛(자신 포함)에게 공격력 +10, 최대·현재 체력 +10. 이 오크 족장이 전장을 떠나면 해당 버프가 사라집니다. 중첩 가능." || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("OrcChieftain must describe its confirmed stackable source-bound Orc aura as a card effect and have no innate traits.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("OrcChieftain must have one ordinary attack, no innate traits and no resource production or upkeep.");
        }

        private static void ValidateSangun(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != SangunRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Sangun must be the released Uncommon 1x1 Murim Unit 영물:산군.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != SangunRules.QiCost ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Sangun must cost exactly 4 qi.");
            if (card.Attack != SangunRules.BaseAttack || card.Health != SangunRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Sangun must use melee Physical ATK 30, HP 30, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Beast)
                result.AddError("Sangun must have exactly the Beast race.");
            if (card.EffectText != "내 야수들의 공격력+10" || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Sangun must describe its Beast ATK +10 aura as a card effect and have no innate traits.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Sangun must have one ordinary attack, no innate traits and no resource production or upkeep.");
        }

        private static void ValidateShaolinAbbot(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "소림 방장" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("ShaolinAbbot must be the released Uncommon 1x1 Murim Unit 소림 방장 (renamed from ShaolinElder 2026-11-22).");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 6 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("ShaolinAbbot must cost exactly 6 qi.");
            if (card.Attack != 20 || card.Health != 50 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 20 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("ShaolinAbbot must use melee Physical ATK 20, HP 50, DEF 20/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("ShaolinAbbot must have exactly the Human race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "불굴" || !card.HasEndure)
                result.AddError("ShaolinAbbot must have Endure (불굴) and no card effect.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("ShaolinAbbot must have one ordinary attack, only Endure, and no resource production or upkeep.");
        }

        private static void ValidateEmeiAbbot(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "아미 방장" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("EmeiAbbot must be the released Uncommon 1x1 Murim Unit 아미 방장, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 5 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("EmeiAbbot must cost exactly 5 qi.");
            if (card.Attack != 20 || card.Health != 50 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Magic ||
                card.PhysicalDefense != 0 || card.MagicDefense != 20 || !card.CanMove)
                result.AddError("EmeiAbbot must use melee Magic ATK 20, HP 50, DEF 0/20 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("EmeiAbbot must have exactly the Human race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "불굴" || !card.HasEndure)
                result.AddError("EmeiAbbot must have Endure (불굴) and no card effect.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("EmeiAbbot must have one ordinary attack, only Endure, and no resource production or upkeep.");
        }

        private static void ValidateEmeiFirstDisciple(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "아미 1대 제자" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Emei_1st_Disciple must be the released Common 1x1 Murim Unit 아미 1대 제자, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 1 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Emei_1st_Disciple must cost exactly 1 qi.");
            if (card.Attack != 10 || card.Health != 10 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Magic ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Emei_1st_Disciple must use melee Magic ATK 10, HP 10, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("Emei_1st_Disciple must have exactly the Human race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "불굴" || !card.HasEndure)
                result.AddError("Emei_1st_Disciple must have Endure (불굴) and no card effect.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Emei_1st_Disciple must have one ordinary attack, only Endure, and no resource production or upkeep.");
        }

        private static void ValidateHuashanFirstDisciple(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "화산파1대제자" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Huashan_1st_Disciple must be the released Common 1x1 Murim Unit 화산파1대제자, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 3 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Huashan_1st_Disciple must cost exactly 3 qi.");
            if (card.Attack != 15 || card.Health != 20 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Huashan_1st_Disciple must use melee Physical ATK 15, HP 20, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("Huashan_1st_Disciple must have exactly the Human race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "관통" || !card.HasPiercing)
                result.AddError("Huashan_1st_Disciple must have Piercing (관통) and no card effect.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Huashan_1st_Disciple must have one ordinary attack, only Piercing, and no resource production or upkeep.");
        }

        private static void ValidateHuashanElder(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "화산파 장로" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("HuashanElder must be the released Uncommon 1x1 Murim Unit 화산파 장로, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 6 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("HuashanElder must cost exactly 6 qi.");
            if (card.Attack != 30 || card.Health != 30 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("HuashanElder must use melee Physical ATK 30, HP 30, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("HuashanElder must have exactly the Human race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != "관통\n속공" || !card.HasPiercing || !card.HasRush)
                result.AddError("HuashanElder must have Piercing and Rush (관통/속공) and no card effect.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasReplicate || card.HasHiding || card.HasFlying ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("HuashanElder must have one ordinary attack, only Piercing and Rush, and no resource production or upkeep.");
        }

        private static void ValidateAssassin(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != AssassinRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Assassin must be the released Common 1x1 Murim Unit 살수, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != AssassinRules.QiCost ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Assassin must cost exactly 4 qi.");
            if (card.Attack != AssassinRules.BaseAttack || card.Health != AssassinRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != AssassinRules.PhysicalDefense || card.MagicDefense != AssassinRules.MagicDefense || !card.CanMove)
                result.AddError("Assassin must use melee Physical ATK 25, HP 10, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("Assassin must have exactly the Human race.");
            if (card.EffectText != AssassinRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != AssassinRules.SpecialEffectText || card.HasHiding)
                result.AddError("Assassin must have its Deploy-damage and kill-rehide effect text, Deploy (출정), and no innate Hiding.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Assassin must have one ordinary attack, Deploy only, and no resource production or upkeep.");
        }

        private static void ValidateMasterAssassin(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != MasterAssassinRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("MasterAssassin must be the released Common 1x1 Murim Unit 살문주, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != MasterAssassinRules.QiCost ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("MasterAssassin must cost exactly 7 qi.");
            if (card.Attack != MasterAssassinRules.BaseAttack || card.Health != MasterAssassinRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != MasterAssassinRules.PhysicalDefense || card.MagicDefense != MasterAssassinRules.MagicDefense || !card.CanMove)
                result.AddError("MasterAssassin must use melee Physical ATK 35, HP 20, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("MasterAssassin must have exactly the Human race.");
            if (card.EffectText != MasterAssassinRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != MasterAssassinRules.SpecialEffectText || card.HasHiding)
                result.AddError("MasterAssassin must have its Deploy-damage and kill-gold-and-rehide effect text, Deploy (출정), and no innate Hiding.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("MasterAssassin must have one ordinary attack, Deploy only, and no resource production or upkeep.");
        }

        private static void ValidateAcidSlime(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != AcidSlimeRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("AcidSlime must be the released Common 1x1 Fantasy Unit 산성 슬라임, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != AcidSlimeRules.ManaCost || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("AcidSlime must cost exactly 3 mana.");
            if (card.Attack != AcidSlimeRules.BaseAttack || card.Health != AcidSlimeRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != AcidSlimeRules.PhysicalDefense || card.MagicDefense != AcidSlimeRules.MagicDefense || !card.CanMove)
                result.AddError("AcidSlime must use melee Physical ATK 10, HP 10, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 0)
                result.AddError("AcidSlime must have no unit race.");
            if (card.EffectText != AcidSlimeRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != AcidSlimeRules.SpecialEffectText)
                result.AddError("AcidSlime must have its Deploy weapon-destruction effect text and Deploy (출정) special effect.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("AcidSlime must have one ordinary attack, Deploy only, and no resource production or upkeep.");
        }

        private static void ValidateRelicCollector(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != RelicCollectorRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("RelicCollector must be the released Rare 1x1 Neutral Unit 유물 수집가, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != RelicCollectorRules.GoldCost)
                result.AddError("RelicCollector must cost exactly 6 gold.");
            if (card.Attack != RelicCollectorRules.BaseAttack || card.Health != RelicCollectorRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != RelicCollectorRules.PhysicalDefense || card.MagicDefense != RelicCollectorRules.MagicDefense || !card.CanMove)
                result.AddError("RelicCollector must use melee Physical ATK 25, HP 40, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("RelicCollector must have exactly the Human race.");
            if (card.EffectText != RelicCollectorRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != RelicCollectorRules.SpecialEffectText)
                result.AddError("RelicCollector must have its Deploy weapon-steal effect text and Rush/Deploy (속공\\n출정) special effects.");
            var gain = card.TurnStartResourceGain;
            if (!card.HasRush || card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal ||
                card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("RelicCollector must have Rush, Deploy only, one ordinary attack, and no resource production or upkeep.");
        }

        private static void ValidateGaebangBeggar(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != GaebangBeggarRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("GaebangBeggar must be the released Common 1x1 Murim Unit 개방 거지, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != GaebangBeggarRules.QiCost ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("GaebangBeggar must cost exactly 2 qi.");
            if (card.Attack != GaebangBeggarRules.BaseAttack || card.Health != GaebangBeggarRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != GaebangBeggarRules.PhysicalDefense || card.MagicDefense != GaebangBeggarRules.MagicDefense || !card.CanMove)
                result.AddError("GaebangBeggar must use melee Physical ATK 10, HP 5, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("GaebangBeggar must have exactly the Human race.");
            if (card.EffectText != GaebangBeggarRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("GaebangBeggar must have its enemy-master-damage gold gain effect text and no special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("GaebangBeggar must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateMurimGrandStrategist(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != MurimGrandStrategistRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("MurimGrandStrategist must be the released Rare 1x1 Murim Unit 무림맹 총군사, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != MurimGrandStrategistRules.QiCost ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("MurimGrandStrategist must cost exactly 7 qi.");
            if (card.Attack != MurimGrandStrategistRules.BaseAttack || card.Health != MurimGrandStrategistRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != MurimGrandStrategistRules.PhysicalDefense || card.MagicDefense != MurimGrandStrategistRules.MagicDefense || !card.CanMove)
                result.AddError("MurimGrandStrategist must use melee Physical ATK 3, HP 20, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Human)
                result.AddError("MurimGrandStrategist must have exactly the Human race.");
            if (card.EffectText != MurimGrandStrategistRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("MurimGrandStrategist must have its friendly unit attack +20 aura effect text and no special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("MurimGrandStrategist must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateOrcWarchief(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != OrcWarchiefRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Unique || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("OrcWarchief must be the released Unique 1x1 Fantasy Unit 오크 대족장, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != OrcWarchiefRules.ManaCost || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("OrcWarchief must cost exactly 8 mana.");
            if (card.Attack != OrcWarchiefRules.BaseAttack || card.Health != OrcWarchiefRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != OrcWarchiefRules.PhysicalDefense || card.MagicDefense != OrcWarchiefRules.MagicDefense || !card.CanMove)
                result.AddError("OrcWarchief must use melee Physical ATK 60, HP 70, DEF 10/10 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Orc)
                result.AddError("OrcWarchief must have exactly the Orc race.");
            if (card.EffectText != OrcWarchiefRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != OrcWarchiefRules.SpecialEffectText || !card.HasEndure)
                result.AddError("OrcWarchief must have its Orc ATK +30 aura effect text and Endure (불굴).");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("OrcWarchief must have one ordinary attack, only Endure, and no resource production or upkeep.");
        }

        private static void ValidateOrcShaman(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != OrcShamanRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("OrcShaman must be the released Uncommon 1x1 Fantasy Unit 오크 주술사, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != OrcShamanRules.ManaCost || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("OrcShaman must cost exactly 4 mana.");
            if (card.Attack != OrcShamanRules.BaseAttack || card.Health != OrcShamanRules.BaseHealth ||
                card.AttackType != AttackType.Ranged || card.DamageType != DamageType.Magic ||
                card.PhysicalDefense != OrcShamanRules.PhysicalDefense || card.MagicDefense != OrcShamanRules.MagicDefense || !card.CanMove)
                result.AddError("OrcShaman must use ranged Magic ATK 20, HP 20, DEF 0/10 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Orc)
                result.AddError("OrcShaman must have exactly the Orc race.");
            if (card.EffectText != OrcShamanRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("OrcShaman must have its Orc HP +10 aura effect text and no special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("OrcShaman must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateMimic(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != MimicRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Mimic must be the released Common 1x1 Fantasy Unit 미믹, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != MimicRules.ManaCost || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Mimic must cost exactly 1 mana.");
            if (card.Attack != MimicRules.BaseAttack || card.Health != MimicRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != MimicRules.PhysicalDefense || card.MagicDefense != MimicRules.MagicDefense || !card.CanMove)
                result.AddError("Mimic must use melee Physical ATK 30, HP 30, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 0)
                result.AddError("Mimic must have no unit race.");
            if (card.EffectText != MimicRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Mimic must have its on-death opponent gold +1 effect text and no special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Mimic must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateOrge(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "오우거" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Orge must be the released Common 1x1 Fantasy Unit 오우거, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 4 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Orge must cost exactly 4 mana.");
            if (card.Attack != 30 || card.Health != 50 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Orge must use melee Physical ATK 30, HP 50, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 0)
                result.AddError("Orge must have no unit race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Orge must have no card effect or special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Orge must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateTroll(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "트롤" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Troll must be the released Common 1x1 Fantasy Unit 트롤, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 6 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Troll must cost exactly 6 mana.");
            if (card.Attack != 40 || card.Health != 60 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 10 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Troll must use melee Physical ATK 40, HP 60, DEF 10/0 and be movable.");
            if (card.Races == null || card.Races.Length != 0)
                result.AddError("Troll must have no unit race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Troll must have no card effect or special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Troll must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        // 이그니스 (user-confirmed 2026-11-30): Fantasy Uncommon Elemental unit, mana 3, melee Magic 45/20, no effect.
        private static void ValidateIgnis(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "이그니스" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Ignis must be the released Uncommon 1x1 Fantasy Unit 이그니스, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 3 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Ignis must cost exactly 3 mana.");
            if (card.Attack != 45 || card.Health != 20 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Magic ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Ignis must use melee Magic ATK 45, HP 20, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Elemental)
                result.AddError("Ignis must have exactly the Elemental (정령) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Ignis must have no card effect or special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Ignis must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        // 크라켄 (user-confirmed 2026-12-01): Neutral Uncommon Beast unit, gold 4, melee Physical 40/50, no effect.
        private static void ValidateKraken(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "크라켄" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Kraken must be the released Uncommon 1x1 Neutral Unit 크라켄, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 4)
                result.AddError("Kraken must cost exactly 4 gold.");
            if (card.Attack != 40 || card.Health != 50 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Kraken must use melee Physical ATK 40, HP 50, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Beast)
                result.AddError("Kraken must have exactly the Beast (야수) race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Kraken must have no card effect or special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Kraken must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateFrost(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != FrostRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Frost must be the released Uncommon 1x1 Fantasy Unit 프로스트, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != FrostRules.ManaCost || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Frost must cost exactly 3 mana.");
            if (card.Attack != FrostRules.BaseAttack || card.Health != FrostRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Frost must use melee Physical ATK 10, HP 40, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Elemental)
                result.AddError("Frost must have exactly the Elemental (정령) race.");
            if (card.EffectText != FrostRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Frost must use its confirmed freeze effect text and no special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Frost must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidateSalamander(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != "샐러맨더" || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Common || card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Salamander must be the released Common 1x1 Fantasy Unit 샐러맨더, enabled in draft and rewards.");
            if (card.Cost == null || card.Cost.Mana != 3 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("Salamander must cost exactly 3 mana.");
            if (card.Attack != 30 || card.Health != 30 ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("Salamander must use melee Physical ATK 30, HP 30, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Beast)
                result.AddError("Salamander must have exactly the Beast race.");
            if (!string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                !string.IsNullOrWhiteSpace(card.SpecialEffectText))
                result.AddError("Salamander must have no card effect or special effect text.");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasFlying || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Salamander must have one ordinary attack, no special flags, and no resource production or upkeep.");
        }

        private static void ValidatePhoenix(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != PhoenixRules.DisplayName || card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Rare || card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne || !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("Phoenix must be the released Rare 1x1 Neutral Unit 불사조.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 ||
                card.Cost.Power != 0 || card.Cost.Gold != PhoenixRules.GoldCost)
                result.AddError("Phoenix must cost exactly 6 gold.");
            if (card.Attack != PhoenixRules.BaseAttack || card.Health != PhoenixRules.BaseHealth ||
                card.AttackType != AttackType.Melee || card.DamageType != DamageType.Magic ||
                card.PhysicalDefense != PhoenixRules.PhysicalDefense || card.MagicDefense != PhoenixRules.MagicDefense || !card.CanMove)
                result.AddError("Phoenix must use melee Magic ATK 30, HP 20, DEF 0/0 and be movable.");
            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Beast)
                result.AddError("Phoenix must have exactly the Beast race.");
            if (card.EffectText != PhoenixRules.EffectText || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.SpecialEffectText != PhoenixRules.SpecialEffectText || !card.HasFlying)
                result.AddError("Phoenix must have its once-per-turn revival effect text and Flying (비행).");
            var gain = card.TurnStartResourceGain;
            if (card.HasBerserker || card.HasEndure || card.HasShielder || card.HasLifeSteal || card.HasRush ||
                card.CanAttackOnSummon || card.HasReplicate || card.HasHiding || card.HasPiercing ||
                card.IsScience || card.SciencePowerUpkeep != 0 || card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 ||
                card.SealboundOwnerTurnStarts != 0 || card.SpellPower != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("Phoenix must have one ordinary attack, only Flying, and no resource production or upkeep.");
        }

        private static void ValidateOrcBerserker(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != OrcBerserkerRules.DisplayName ||
                card.DefinitionType != JsonCardDefinitionKind.Unit || card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.Fantasy || card.ChargeTileFootprint != ChargeTileFootprint.OneByOne ||
                !card.IncludeInDraft || !card.IncludeInRewards)
                result.AddError("OrcBerserker must be the released Uncommon 1x1 Fantasy Unit 오크 광전사, enabled in draft and rewards.");

            if (card.Cost == null || card.Cost.Mana != OrcBerserkerRules.ManaCost ||
                card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError("OrcBerserker must cost exactly 5 mana.");

            if (card.AttackType != AttackType.Melee || card.DamageType != DamageType.Physical ||
                card.Attack != OrcBerserkerRules.BaseAttack || card.Health != OrcBerserkerRules.BaseHealth ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 || !card.CanMove)
                result.AddError("OrcBerserker must use melee Physical ATK 30, HP 50, DEF 0/0, and be movable.");

            if (card.Races == null || card.Races.Length != 1 || card.Races[0] != UnitRace.Orc)
                result.AddError("OrcBerserker must have exactly the Orc race.");

            var gain = card.TurnStartResourceGain;
            if (!card.HasBerserker || card.SpecialEffectText != OrcBerserkerRules.SpecialEffectText ||
                !string.IsNullOrWhiteSpace(card.EffectText) || !string.IsNullOrWhiteSpace(card.EffectId) ||
                card.MaxAttacksPerTurn != 1 || card.HitsPerAttack != 1 || card.HasEndure || card.HasShielder ||
                card.HasLifeSteal || card.CanAttackOnSummon || card.HasRush || card.HasReplicate ||
                card.HasHiding || card.HasFlying || card.HasPiercing || card.SpellPower != 0 ||
                card.SealboundOwnerTurnStarts != 0 || card.InvincibleDuration != InvincibleDurationType.None ||
                card.InvincibleOwnerTurns != 0 || card.IsScience || card.SciencePowerUpkeep != 0 ||
                gain == null || gain.Mana != 0 || gain.Qi != 0 || gain.Power != 0 || gain.Gold != 0)
                result.AddError("OrcBerserker must have only Berserker, one ordinary attack, and no additional effects or upkeep.");
        }

        private static void ValidateWerewolf(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Unit ||
                card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("Werewolf must be an Uncommon 1x1 Fantasy Unit.");
            }

            if (card.Cost == null ||
                card.Cost.Mana != WerewolfRules.ManaCost ||
                card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
            {
                result.AddError("Werewolf must cost exactly 3 mana.");
            }

            if (card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Physical ||
                card.Attack != WerewolfRules.BaseAttack ||
                card.Health != WerewolfRules.BaseHealth ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0 ||
                !card.CanMove)
            {
                result.AddError("Werewolf must use melee Physical ATK 10, HP 30, DEF 0/0, and be movable.");
            }

            if (!card.HasReplicate)
            {
                result.AddError("Werewolf must have Replicate.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("웨어울프") ||
                !card.EffectText.Contains(WerewolfRules.AttackPerOtherWerewolf.ToString()))
            {
                result.AddError("Werewolf effectText must describe ATK +10 for each other allied Werewolf.");
            }
        }

        private static void ValidateHuanShu(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("HuanShu must be an Uncommon Murim ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Qi != HuanShuRules.QiCost ||
                card.Cost.Mana != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
            {
                result.AddError("HuanShu must cost exactly 3 qi.");
            }

            if (!string.Equals(card.EffectId, HuanShuRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != 0 || card.DamageType != DamageType.None)
            {
                result.AddError("HuanShu must use the huan_shu non-damage scripted effect.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("환술") ||
                !card.EffectText.Contains("영구") ||
                !card.EffectText.Contains("무작위"))
            {
                result.AddError("HuanShu effectText must describe its permanent random attack targeting effect.");
            }
        }

        private static void ValidateTenThousandYearSnowGinseng(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.PersistentResourceSpell ||
                card.Rarity != CardRarity.Unique ||
                card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError(
                    "TenThousandYearSnowGinseng must be a Unique Murim PersistentResourceSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != TenThousandYearSnowGinsengRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != TenThousandYearSnowGinsengRules.QiCost || card.Cost.Power != 0)
            {
                result.AddError("TenThousandYearSnowGinseng must cost exactly 3 qi and 1 gold.");
            }

            if (!string.Equals(
                    card.EffectId,
                    TenThousandYearSnowGinsengRules.EffectId,
                    StringComparison.Ordinal) ||
                card.Damage != 0 ||
                card.DamageType != DamageType.None)
            {
                result.AddError(
                    "TenThousandYearSnowGinseng must use its non-damage persistent resource effect.");
            }

            if (card.TurnStartResourceGain == null ||
                card.TurnStartResourceGain.Qi != TenThousandYearSnowGinsengRules.TurnStartQiGain ||
                card.TurnStartResourceGain.Mana != 0 ||
                card.TurnStartResourceGain.Power != 0 ||
                card.TurnStartResourceGain.Gold != 0 ||
                card.OwnerTurnStartsRemaining != TenThousandYearSnowGinsengRules.OwnerTurnStarts)
            {
                result.AddError(
                    "TenThousandYearSnowGinseng must grant exactly 3 qi at the next 3 owner turn starts.");
            }


            if (card.IncludeInRewards)
            {
                result.AddError(
                    "TenThousandYearSnowGinseng is non-upgradeable and must not appear in random rewards.");
            }

            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("기") ||
                !card.EffectText.Contains(TenThousandYearSnowGinsengRules.TurnStartQiGain.ToString()) ||
                !card.EffectText.Contains(TenThousandYearSnowGinsengRules.OwnerTurnStarts.ToString()))
            {
                result.AddError(
                    "TenThousandYearSnowGinseng effectText must describe qi +3 for the next 3 owner turn starts.");
            }
        }

        private static void ValidateGu(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Unique ||
                card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("Gu must be a Unique Murim ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Qi != GuRules.QiCost ||
                card.Cost.Mana != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
            {
                result.AddError("Gu must cost exactly 10 qi.");
            }

            if (!string.Equals(card.EffectId, GuRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != 0 || card.DamageType != DamageType.None)
            {
                result.AddError("Gu must use the gu non-damage scripted effect.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("상대방") ||
                !card.EffectText.Contains("유닛") ||
                !card.EffectText.Contains("복종"))
            {
                result.AddError("Gu effectText must describe controlling one enemy Unit.");
            }
        }

        private static void ValidateManaStoneBundle(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("ManaStoneBundle must be an Uncommon Fantasy ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != ManaStoneBundleRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0)
            {
                result.AddError("ManaStoneBundle must cost exactly 6 gold.");
            }

            if (!string.Equals(card.EffectId, ManaStoneBundleRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != 0 || card.DamageType != DamageType.None)
            {
                result.AddError("ManaStoneBundle must use the mana_stone_bundle non-damage scripted effect.");
            }

            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("마나") ||
                !card.EffectText.Contains(ManaStoneBundleRules.ManaGain.ToString()))
            {
                result.AddError("ManaStoneBundle effectText must describe its immediate mana +9 effect.");
            }
        }

        private static void ValidateManaStone(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("ManaStone must be a Common Fantasy ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != ManaStoneRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0)
            {
                result.AddError("ManaStone must cost exactly 2 gold.");
            }

            if (!string.Equals(card.EffectId, ManaStoneRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != 0 || card.DamageType != DamageType.None)
            {
                result.AddError("ManaStone must use the mana_stone non-damage scripted effect.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("마나") ||
                !card.EffectText.Contains(ManaStoneRules.ManaGain.ToString()))
            {
                result.AddError("ManaStone effectText must describe its immediate mana +3 effect.");
            }
        }

        private static void ValidatePowerBank(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("PowerBank must be a Common Science Civilization ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != PowerBankRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0)
            {
                result.AddError("PowerBank must cost exactly 3 gold.");
            }

            if (!string.Equals(card.EffectId, PowerBankRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != 0 || card.DamageType != DamageType.None)
            {
                result.AddError("PowerBank must use the power_bank non-damage scripted effect.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("전력") ||
                !card.EffectText.Contains(PowerBankRules.PowerGain.ToString()))
            {
                result.AddError("PowerBank effectText must describe its immediate power +6 effect.");
            }
        }

        private static void ValidateTimedBomb(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("TimedBomb must be a Common Science Civilization ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != TimedBombRules.GoldCost ||
                card.Cost.Power != TimedBombRules.PowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0)
            {
                result.AddError("TimedBomb must cost exactly 3 power with no additional gold cost.");
            }

            if (!string.Equals(card.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != TimedBombRules.BaseDamage ||
                card.DamageType != DamageType.Physical ||
                card.TriggerCount != TimedBombRules.TurnStartsUntilDetonation)
            {
                result.AddError("TimedBomb must detonate after 3 turn starts for 33 physical damage.");
            }

        }

        private static void ValidateBiochemicalBomb(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.ScriptedSpell ||
                card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError("BiochemicalBomb must be an Uncommon Science Civilization ScriptedSpell with no footprint.");
            }

            if (card.Cost == null ||
                card.Cost.Power != BiochemicalBombRules.PowerCost ||
                card.Cost.Gold != BiochemicalBombRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0)
            {
                result.AddError("BiochemicalBomb must cost exactly 4 power and 1 gold.");
            }

            if (!string.Equals(card.EffectId, BiochemicalBombRules.EffectId, StringComparison.Ordinal) ||
                card.Damage != BiochemicalBombRules.BaseDamage ||
                card.DamageType != DamageType.Fixed ||
                card.TriggerCount != BiochemicalBombRules.TriggerCount)
            {
                result.AddError($"BiochemicalBomb must deal {BiochemicalBombRules.BaseDamage} fixed damage for {BiochemicalBombRules.TriggerCount} global turn starts.");
            }

        }

        private static void ValidateGaebangBranch(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("GaebangBranch must be a Common 1x1 Murim Building.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != GaebangBranchRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != GaebangBranchRules.QiCost || card.Cost.Power != 0)
            {
                result.AddError("GaebangBranch must cost exactly 2 qi.");
            }

            if (card.Attack != 0 ||
                card.Health != GaebangBranchRules.BaseHealth ||
                card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0)
            {
                result.AddError("GaebangBranch must use ATK 0, HP 20, DEF 0/0, no attack, and DamageType None.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.Contains("골드") ||
                !card.EffectText.Contains("2"))
            {
                result.AddError("GaebangBranch effectText must describe its zero-gold two-card draw effect.");
            }
        }

        private static void ValidateMerchantCaravan(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("MerchantCaravan must be an Uncommon 1x1 Murim Building.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != MerchantCaravanRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != MerchantCaravanRules.QiCost || card.Cost.Power != 0)
            {
                result.AddError("MerchantCaravan must cost exactly 5 qi.");
            }

            if (card.Attack != 0 ||
                card.Health != MerchantCaravanRules.BaseHealth ||
                card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0)
            {
                result.AddError($"MerchantCaravan must use ATK 0, HP {MerchantCaravanRules.BaseHealth}, DEF 0/0, no attack, and DamageType None.");
            }

            if (card.IsScience || card.SciencePowerUpkeep != 0)
            {
                result.AddError("MerchantCaravan must not use science power upkeep.");
            }

            if (card.TurnStartResourceGain == null ||
                card.TurnStartResourceGain.Gold != MerchantCaravanRules.TurnStartGoldGain ||
                card.TurnStartResourceGain.Mana != 0 ||
                card.TurnStartResourceGain.Qi != 0 ||
                card.TurnStartResourceGain.Power != 0)
            {
                result.AddError("MerchantCaravan must grant exactly 3 gold at its owner's turn start.");
            }


            if (card.EffectText != "생산:골드+" + MerchantCaravanRules.TurnStartGoldGain)
            {
                result.AddError("MerchantCaravan effectText must describe its turn-start gold +3 effect.");
            }
        }

        private static void ValidateInn(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.Murim ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("Inn must be a Common 1x1 Murim Building.");
            }

            if (card.Cost == null ||
                card.Cost.Qi != InnRules.QiCost ||
                card.Cost.Mana != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
            {
                result.AddError("Inn must cost exactly 2 qi.");
            }

            if (card.Attack != 0 ||
                card.Health != InnRules.BaseHealth ||
                card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0)
            {
                result.AddError("Inn must use ATK 0, HP 20, DEF 0/0, no attack, and DamageType None.");
            }

            if (card.IsScience || card.SciencePowerUpkeep != 0)
            {
                result.AddError("Inn must not use science power upkeep.");
            }

            if (card.TurnStartResourceGain == null ||
                card.TurnStartResourceGain.Qi != InnRules.TurnStartQiGain ||
                card.TurnStartResourceGain.Mana != 0 ||
                card.TurnStartResourceGain.Gold != 0 ||
                card.TurnStartResourceGain.Power != 0)
            {
                result.AddError("Inn must grant exactly 1 qi at its owner's turn start.");
            }

            if (!card.IncludeInDraft || !card.IncludeInRewards)
            {
                result.AddError("Inn must be enabled in draft and rewards.");
            }

            if (card.EffectText != "생산:기+" + InnRules.TurnStartQiGain)
            {
                result.AddError("Inn effectText must describe its turn-start qi +1 effect.");
            }
        }

        private static void ValidateRandomMachine(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DisplayName != RandomMachineRules.DisplayName ||
                card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Uncommon ||
                card.Affiliation != CardAffiliation.Neutral ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("RandomMachine must be an Uncommon 1x1 Neutral Building named 랜덤 머신.");
            }

            if (card.Cost == null ||
                card.Cost.Gold != RandomMachineRules.GoldCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0)
            {
                result.AddError("RandomMachine must cost exactly 3 gold.");
            }

            if (card.Attack != 0 ||
                card.Health != RandomMachineRules.BaseHealth ||
                card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != RandomMachineRules.PhysicalDefense ||
                card.MagicDefense != RandomMachineRules.MagicDefense)
            {
                result.AddError("RandomMachine must use ATK 0, HP 20, DEF 0/0, no attack, and DamageType None.");
            }

            if (card.IsScience || card.SciencePowerUpkeep != 0)
            {
                result.AddError("RandomMachine must not use science power upkeep.");
            }

            if (card.TurnStartResourceGain != null &&
                (card.TurnStartResourceGain.Mana != 0 ||
                 card.TurnStartResourceGain.Qi != 0 ||
                 card.TurnStartResourceGain.Power != 0 ||
                 card.TurnStartResourceGain.Gold != 0))
            {
                result.AddError("RandomMachine uses randomized turn-start production and must not declare fixed turnStartResourceGain.");
            }

            if (!card.IncludeInDraft || !card.IncludeInRewards)
            {
                result.AddError("RandomMachine must be enabled in draft and rewards.");
            }

            if (card.EffectText != RandomMachineRules.EffectDescription)
            {
                result.AddError("RandomMachine effectText must describe its randomized turn-start production.");
            }
        }

        private static void ValidatePowerPlant(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("PowerPlant must be a Common 1x1 Science Civilization building.");
            }

            if (card.Cost == null ||
                card.Cost.Power != PowerPlantRules.PlayPowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
            {
                result.AddError("PowerPlant must cost exactly 1 power.");
            }

            if (card.Attack != 0 ||
                card.Health != PowerPlantRules.BaseHealth ||
                card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0)
            {
                result.AddError("PowerPlant must use ATK 0, HP 30, DEF 0/0, no attack, and DamageType None.");
            }

            if (card.SciencePowerUpkeep != 0)
            {
                result.AddError("PowerPlant must not have science power upkeep.");
            }

            if (card.TurnStartResourceGain != null &&
                (card.TurnStartResourceGain.Mana != 0 ||
                 card.TurnStartResourceGain.Qi != 0 ||
                 card.TurnStartResourceGain.Power != 0 ||
                 card.TurnStartResourceGain.Gold != 0))
            {
                result.AddError("PowerPlant must use its conditional gold-to-power effect instead of turnStartResourceGain.");
            }


            if (!string.Equals(card.SpecialEffectText, "액티브: " + ActiveEffectService.PowerPlantDescription, StringComparison.Ordinal))
                result.AddError("PowerPlant specialEffectText must describe its once-per-turn active gold-to-power effect.");

        }

        private static void ValidateNuclearPowerPlant(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Rare ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("NuclearPowerPlant must be a Rare 1x1 Science Civilization building.");
            }

            if (card.Cost == null ||
                card.Cost.Power != NuclearPowerPlantRules.PowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
            {
                result.AddError("NuclearPowerPlant must cost exactly 5 power.");
            }

            if (card.Attack != 0 ||
                card.Health != NuclearPowerPlantRules.BaseHealth ||
                card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0)
            {
                result.AddError("NuclearPowerPlant must use ATK 0, HP 30, DEF 0/0, no attack, and DamageType None.");
            }

            if (!card.IsScience || card.SciencePowerUpkeep != 0)
            {
                result.AddError("NuclearPowerPlant must be a science building without power upkeep.");
            }

            if (card.TurnStartResourceGain == null ||
                card.TurnStartResourceGain.Power != NuclearPowerPlantRules.TurnStartPowerGain ||
                card.TurnStartResourceGain.Mana != 0 ||
                card.TurnStartResourceGain.Qi != 0 ||
                card.TurnStartResourceGain.Gold != 0)
            {
                result.AddError("NuclearPowerPlant must grant exactly 3 power at its owner's turn start.");
            }


            if (string.IsNullOrWhiteSpace(card.EffectText) ||
                !card.EffectText.StartsWith("생산:전력+" + NuclearPowerPlantRules.TurnStartPowerGain, StringComparison.Ordinal) ||
                !card.EffectText.Contains("유산") ||
                !card.EffectText.Contains(NuclearPowerPlantRules.DestructionDamage.ToString()) ||
                !card.EffectText.Contains("물리"))
            {
                result.AddError("NuclearPowerPlant effectText must describe power +3 and its 30 physical destruction damage.");
            }
        }

        private static void ValidateRobotFactory(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result)
        {
            if (card.DefinitionType != JsonCardDefinitionKind.Building ||
                card.Rarity != CardRarity.Rare ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError("RobotFactory must be a Rare 1x1 Science Civilization building.");
            }

            if (card.Cost == null || card.Cost.Power != 1 ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0)
            {
                result.AddError("RobotFactory must cost exactly 1 power.");
            }

            if (card.Attack != 0 || card.Health != 50 || card.CanAttack ||
                card.DamageType != DamageType.None ||
                card.PhysicalDefense != 0 || card.MagicDefense != 0)
            {
                result.AddError("RobotFactory must use ATK 0, HP 50, DEF 0/0, no attack, and DamageType None.");
            }

            if (card.SciencePowerUpkeep != 1)
            {
                result.AddError("RobotFactory must use sciencePowerUpkeep 1.");
            }

            if (card.IncludeInDraft || card.IncludeInRewards)
            {
                result.AddError("RobotFactory must stay disabled in draft and rewards until its art is ready.");
            }
        }

        private static void ValidateRobotFactoryPool(
            IReadOnlyList<JsonCardDefinitionRecord> cards,
            CardDatabaseValidationResult result)
        {
            var hasRobotFactory = false;
            var eligibleRobotCount = 0;
            foreach (var card in cards)
            {
                if (card == null)
                {
                    continue;
                }

                if (string.Equals(card.Id, RobotFactoryService.CardId, StringComparison.Ordinal))
                {
                    hasRobotFactory = true;
                }

                if (card.DefinitionType == JsonCardDefinitionKind.Unit &&
                    UnitRaceCollection.Contains(card.Races, UnitRace.Robot) &&
                    card.IncludeInDraft)
                {
                    eligibleRobotCount += 1;
                }
            }

            if (hasRobotFactory && eligibleRobotCount == 0)
            {
                result.AddError("RobotFactory requires at least one draft-enabled Robot unit candidate.");
            }
        }

        private static void ValidateUnit(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError($"Unit card '{id}' must use OneByOne footprint until multi-tile rules are implemented.");
            }

            if (card.Health <= 0)
            {
                result.AddError($"Unit card '{id}' must have health greater than 0.");
            }

            if (card.Attack < 0)
            {
                result.AddError($"Unit card '{id}' cannot have negative attack.");
            }

            if (card.Attack > 0 && card.DamageType == DamageType.None)
            {
                result.AddError($"Unit card '{id}' with attack greater than 0 must define a damageType.");
            }

            if (card.MaxAttacksPerTurn < 1)
            {
                result.AddError($"Unit card '{id}' must have maxAttacksPerTurn >= 1.");
            }

            if (card.HitsPerAttack < 1)
            {
                result.AddError($"Unit card '{id}' must have hitsPerAttack >= 1.");
            }

            if (card.SciencePowerUpkeep < 0)
            {
                result.AddError($"Unit card '{id}' cannot have negative sciencePowerUpkeep.");
            }

            ValidateDefenses(card, result, id);
            ValidateSpecialEffectText(card, result, id);
        }

        private static void ValidateBuilding(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.OneByOne)
            {
                result.AddError($"Building card '{id}' must use OneByOne footprint until multi-tile rules are implemented.");
            }

            if (card.Health <= 0)
            {
                result.AddError($"Building card '{id}' must have health greater than 0.");
            }

            if (card.Attack < 0)
            {
                result.AddError($"Building card '{id}' cannot have negative attack.");
            }

            if (card.CanAttack && card.Attack <= 0)
            {
                result.AddError($"Attack-capable building card '{id}' must have attack greater than 0.");
            }

            if (card.CanAttack && card.DamageType == DamageType.None)
            {
                result.AddError($"Attack-capable building card '{id}' must define a damageType.");
            }

            if (card.SciencePowerUpkeep < 0)
            {
                result.AddError($"Building card '{id}' cannot have negative sciencePowerUpkeep.");
            }

            if (card.SciencePowerUpkeep > 0 &&
                !string.Equals(card.Id, RobotFactoryService.CardId, StringComparison.Ordinal))
            {
                result.AddError(
                    $"Building card '{id}' uses power upkeep without an explicitly implemented building-upkeep rule.");
            }

            ValidateDefenses(card, result, id);
            ValidateSpecialEffectText(card, result, id);
        }

        private static void ValidateDamageSpell(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError($"Damage spell card '{id}' must use None footprint.");
            }

            if (card.Damage <= 0)
            {
                result.AddError($"Damage spell card '{id}' must have damage greater than 0.");
            }

            if (card.DamageType == DamageType.None)
            {
                result.AddError($"Damage spell card '{id}' must define a damageType.");
            }
        }

        private static void ValidateDefenses(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result,
            string id)
        {
            if (card.PhysicalDefense < 0)
            {
                result.AddError($"Card '{id}' cannot have negative physicalDefense.");
            }

            if (card.MagicDefense < 0)
            {
                result.AddError($"Card '{id}' cannot have negative magicDefense.");
            }
        }

        private static void ValidatePersistentResourceSpell(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError($"Persistent resource spell card '{id}' must use None footprint.");
            }

            if (string.IsNullOrWhiteSpace(card.EffectId))
            {
                result.AddError($"Persistent resource spell card '{id}' must define effectId.");
            }

            if (string.IsNullOrWhiteSpace(card.EndConditionText))
            {
                result.AddError($"Persistent resource spell card '{id}' must define endConditionText.");
            }

            if (card.OwnerTurnStartsRemaining <= 0)
            {
                result.AddError($"Persistent resource spell card '{id}' must have ownerTurnStartsRemaining > 0.");
            }

            if (!HasAnyPositiveResource(card.TurnStartResourceGain))
            {
                result.AddError($"Persistent resource spell card '{id}' must grant at least one turn-start resource.");
            }
        }

        private static void ValidateScriptedSpell(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.None)
            {
                result.AddError($"Scripted spell card '{id}' must use None footprint.");
            }

            if (card.EffectAmount < 0)
                result.AddError($"Scripted spell card '{id}' cannot have a negative effectAmount.");

            if (string.IsNullOrWhiteSpace(card.EffectId))
            {
                result.AddError($"Scripted spell card '{id}' must define effectId.");
                return;
            }

            if (!SupportedScriptedEffectIds.Contains(card.EffectId))
            {
                result.AddError($"Scripted spell card '{id}' uses unsupported effectId '{card.EffectId}'.");
            }

            if (string.Equals(card.EffectId, "firewall", StringComparison.Ordinal))
            {
                if (card.Id == FirewallRules.CardId && (card.Cost == null || card.Cost.Mana != FirewallRules.ManaCost ||
                    card.Cost.Gold != 0 || card.Cost.Power != 0 || card.Cost.Qi != 0 ||
                    card.TriggerCount != 2 || card.DamageType != DamageType.Magic ||
                    card.EffectText != FirewallRules.EffectDescription))
                    result.AddError("Firewall must cost 4 mana, deal immediate Magic damage plus two turn-start hits, and use the current description.");
                if (card.Damage <= 0)
                {
                    result.AddError($"Firewall card '{id}' must have damage greater than 0.");
                }

                if (card.DamageType == DamageType.None)
                {
                    result.AddError($"Firewall card '{id}' must define a damageType.");
                }

                if (card.TriggerCount <= 0)
                {
                    result.AddError($"Firewall card '{id}' must have triggerCount greater than 0.");
                }
            }

            if (string.Equals(card.EffectId, TimedBombRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Damage <= 0)
                {
                    result.AddError($"Timed Bomb card '{id}' must have damage greater than 0.");
                }

                if (card.DamageType != DamageType.Physical)
                {
                    result.AddError($"Timed Bomb card '{id}' must use Physical damageType.");
                }

                if (card.TriggerCount != TimedBombRules.TurnStartsUntilDetonation)
                {
                    result.AddError($"Timed Bomb card '{id}' must use triggerCount {TimedBombRules.TurnStartsUntilDetonation}.");
                }
            }

            if (string.Equals(card.EffectId, BiochemicalBombRules.EffectId, StringComparison.Ordinal))
            {
                if (card.Damage <= 0)
                {
                    result.AddError($"Biochemical Bomb card '{id}' must have damage greater than 0.");
                }

                if (card.DamageType != DamageType.Fixed)
                {
                    result.AddError($"Biochemical Bomb card '{id}' must use Fixed damageType.");
                }

                if (card.TriggerCount != BiochemicalBombRules.TriggerCount)
                {
                    result.AddError($"Biochemical Bomb card '{id}' must use triggerCount {BiochemicalBombRules.TriggerCount}.");
                }
            }

            if (string.Equals(card.EffectId, GuRules.EffectId, StringComparison.Ordinal) &&
                !string.Equals(card.Id, GuRules.CardId, StringComparison.Ordinal))
            {
                result.AddError($"Gu effect must use card id '{GuRules.CardId}'.");
            }

            if (string.Equals(card.EffectId, HuanShuRules.EffectId, StringComparison.Ordinal) &&
                !string.Equals(card.Id, HuanShuRules.CardId, StringComparison.Ordinal))
            {
                result.AddError($"HuanShu effect must use card id '{HuanShuRules.CardId}'.");
            }
        }

        private static void ValidateSpecialEffectText(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            var text = card.SpecialEffectText ?? string.Empty;
            var hasRush = card.DefinitionType == JsonCardDefinitionKind.Unit &&
                          (card.HasRush || card.CanAttackOnSummon);
            var containsShielder = ContainsToken(text, "Shielder") || text.Contains("쉴더");
            var containsLegacyGuard = ContainsToken(text, "Guard") || text.Contains("가드");
            // Display text is Korean since 2026-12-02 (버서커/불굴); the English names stay accepted.
            if (card.HasBerserker) RequireAnyTextContains(text, "Berserker", "버서커", result, id, "hasBerserker");
            if (card.HasEndure) RequireAnyTextContains(text, "Endure", "불굴", result, id, "hasEndure");
            if (containsLegacyGuard)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText uses the legacy name Guard/가드. Use Shielder/쉴더 instead.");
            }

            if (card.HasShielder && !containsShielder && !containsLegacyGuard)
            {
                result.AddError(
                    $"Card '{id}' has Shielder but specialEffectText does not contain 'Shielder' or '쉴더'.");
            }

            if (card.HasLifeSteal &&
                !ContainsToken(text, "LifeSteal") &&
                !text.Contains("흡혈"))
            {
                result.AddError($"Card '{id}' has LifeSteal but specialEffectText does not contain 'LifeSteal' or '흡혈'.");
            }

            if (hasRush &&
                !ContainsToken(text, "Rush") &&
                !text.Contains("속공"))
            {
                result.AddError($"Card '{id}' has Rush but specialEffectText does not contain 'Rush' or '속공'.");
            }

            if (card.HitsPerAttack == 2)
            {
                RequireAnyTextContains(text, "Double Attack", "2연타", result, id, "hitsPerAttack 2");
            }
            else if (card.HitsPerAttack == 3)
            {
                RequireAnyTextContains(text, "Triple Attack", "3연타", result, id, "hitsPerAttack 3");
            }
            else if (card.HitsPerAttack > 3)
            {
                RequireTextContains(text, $"{card.HitsPerAttack}연타", result, id, $"hitsPerAttack {card.HitsPerAttack}");
            }

            var hasPowerConsumptionText = false;
            foreach (var segment in text.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var label = segment.Trim();
                if (!Regex.IsMatch(label, @"^전력\s*소모\s*:"))
                {
                    continue;
                }

                var match = Regex.Match(label, @"^전력\s*소모\s*:\s*([0-9]+)\s*$");
                if (!match.Success || !int.TryParse(match.Groups[1].Value, out var amount) ||
                    amount <= 0 || amount != card.SciencePowerUpkeep)
                {
                    result.AddError(
                        $"Card '{id}' specialEffectText must use '전력 소모:{card.SciencePowerUpkeep}' matching positive sciencePowerUpkeep.");
                    continue;
                }

                hasPowerConsumptionText = true;
            }

            if (card.SciencePowerUpkeep > 0 && !hasPowerConsumptionText)
            {
                result.AddError(
                    $"Card '{id}' has sciencePowerUpkeep but specialEffectText does not contain '전력 소모:{card.SciencePowerUpkeep}'.");
            }

            if ((ContainsToken(text, "Berserker") || text.Contains("버서커")) && !card.HasBerserker)
            {
                result.AddError($"Card '{id}' specialEffectText contains Berserker but hasBerserker is false.");
            }

            if ((ContainsToken(text, "Endure") || text.Contains("불굴")) && !card.HasEndure)
            {
                result.AddError($"Card '{id}' specialEffectText contains Endure but hasEndure is false.");
            }

            if (containsShielder && !card.HasShielder)
            {
                result.AddError($"Card '{id}' specialEffectText contains Shielder/쉴더 but hasShielder is false.");
            }

            if ((ContainsToken(text, "LifeSteal") || text.Contains("흡혈")) && !card.HasLifeSteal)
            {
                result.AddError($"Card '{id}' specialEffectText contains LifeSteal/흡혈 but hasLifeSteal is false.");
            }

            var containsPurify = ContainsToken(text, PurifyRules.KeywordEn) || text.Contains(PurifyRules.KeywordKo);
            if (card.HasPurify && !containsPurify)
            {
                result.AddError($"Card '{id}' has Purify but specialEffectText does not contain 'Purify' or '정화'.");
            }
            if (containsPurify && !card.HasPurify)
            {
                result.AddError($"Card '{id}' specialEffectText contains Purify/정화 but hasPurify is false.");
            }


            if (ContainsToken(text, "Robot") || text.Contains("로봇"))
            {
                result.AddError($"Card '{id}' specialEffectText contains removed Robot/로봇 effect. Configure unit races instead.");
            }


            if ((ContainsToken(text, "Rush") || text.Contains("속공")) && !hasRush)
            {
                result.AddError($"Card '{id}' specialEffectText contains Rush/속공 but hasRush is false.");
            }

            var containsHiding = ContainsToken(text, "Hiding") || text.Contains("은신");
            if (card.HasHiding && !containsHiding)
            {
                result.AddError(
                    $"Card '{id}' has Hiding but specialEffectText does not contain 'Hiding' or '은신'.");
            }

            if (containsHiding && !card.HasHiding)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText contains Hiding/은신 but hasHiding is false.");
            }

            var containsFlying = ContainsToken(text, "Flying") || text.Contains("비행");
            if (card.HasFlying && !containsFlying)
            {
                result.AddError(
                    $"Card '{id}' has Flying but specialEffectText does not contain 'Flying' or '비행'.");
            }

            if (containsFlying && !card.HasFlying)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText contains Flying/비행 but hasFlying is false.");
            }

            var containsPiercing = ContainsToken(text, "Piercing") || text.Contains("관통");
            if (card.HasPiercing && !containsPiercing)
            {
                result.AddError(
                    $"Card '{id}' has Piercing but specialEffectText does not contain 'Piercing' or '관통'.");
            }

            if (containsPiercing && !card.HasPiercing)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText contains Piercing/관통 but hasPiercing is false.");
            }

            var containsSpellPower = ContainsToken(text, "SpellPower") ||
                                     text.IndexOf("Spell Power", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     text.Contains("주문력");
            if (card.SpellPower > 0 && !containsSpellPower)
            {
                result.AddError(
                    $"Card '{id}' has SpellPower but specialEffectText does not contain 'SpellPower' or '주문력'.");
            }

            if (containsSpellPower && card.SpellPower <= 0)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText contains SpellPower/주문력 but spellPower is 0.");
            }

            var containsInvincible = ContainsToken(text, "Invincible") || text.Contains("무적");
            if (card.InvincibleDuration != InvincibleDurationType.None && !containsInvincible)
            {
                result.AddError(
                    $"Card '{id}' has Invincible but specialEffectText does not contain 'Invincible' or '무적'.");
            }

            if (containsInvincible && card.InvincibleDuration == InvincibleDurationType.None)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText contains Invincible/무적 but invincibleDuration is None.");
            }

            var containsSealbound = ContainsToken(text, "Sealbound") || text.Contains("봉인");
            if (card.SealboundOwnerTurnStarts > 0 && !containsSealbound)
            {
                result.AddError(
                    $"Card '{id}' has Sealbound but specialEffectText does not contain 'Sealbound' or '봉인'.");
            }

            if (containsSealbound && card.SealboundOwnerTurnStarts <= 0)
            {
                result.AddError(
                    $"Card '{id}' specialEffectText contains Sealbound/봉인 but sealboundOwnerTurnStarts is 0.");
            }
        }

        private static void ValidateTrapText(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            var containsTrap = (card.SpecialEffectText ?? string.Empty).Contains("트랩") ||
                ContainsToken(card.SpecialEffectText ?? string.Empty, "Trap");
            if (card.HasTrap != (card.DefinitionType == JsonCardDefinitionKind.TrapSpell))
                result.AddError($"Card '{id}' Trap flag and definition kind must match.");
            if (card.HasTrap != containsTrap)
                result.AddError($"Card '{id}' Trap flag and special-effect text must match.");
            if (!card.HasTrap && (card.TrapTrigger != TrapTriggerType.None || card.TrapEffect != TrapEffectType.None ||
                (card.TrapActivationCost != null && (card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Qi != 0 || card.TrapActivationCost.Power != 0 || card.TrapActivationCost.Gold != 0))))
                result.AddError($"Card '{id}' must not carry trap activation metadata without Trap.");
        }

        private static void ValidateWeaponText(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            var containsWeapon = (card.SpecialEffectText ?? string.Empty).Contains(WeaponRules.KeywordKo) ||
                ContainsToken(card.SpecialEffectText ?? string.Empty, WeaponRules.KeywordEn);
            if (card.HasWeapon != (card.DefinitionType == JsonCardDefinitionKind.WeaponSpell))
                result.AddError($"Card '{id}' Weapon flag and definition kind must match.");
            if (card.HasWeapon != containsWeapon)
                result.AddError($"Card '{id}' Weapon flag and special-effect text must match.");
            if (!card.HasWeapon && (card.Durability != 0 || !string.IsNullOrWhiteSpace(card.MasterWeaponVisualId)))
                result.AddError($"Card '{id}' must not carry weapon metadata without Weapon.");
        }

        private static void ValidateWeaponSpell(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.None)
                result.AddError($"Weapon spell '{id}' must use None footprint.");
            if (!WeaponRules.IsSupportedAttackType(card.AttackType))
                result.AddError($"Weapon spell '{id}' requires Melee or Ranged attackType.");
            if (!WeaponRules.IsSupportedDamageType(card.DamageType))
                result.AddError($"Weapon spell '{id}' requires Physical, Magic, or Fixed damageType.");
            if (card.Attack < 0)
                result.AddError($"Weapon spell '{id}' cannot have negative attack.");
            if (card.Durability <= 0)
                result.AddError($"Weapon spell '{id}' requires positive durability.");
            if (card.SciencePowerUpkeep < 0)
                result.AddError($"Weapon spell '{id}' cannot have negative sciencePowerUpkeep.");

            var text = card.SpecialEffectText ?? string.Empty;
            var hasPowerConsumptionText = false;
            foreach (var segment in text.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var label = segment.Trim();
                if (!Regex.IsMatch(label, @"^전력\s*소모\s*:"))
                {
                    continue;
                }

                var match = Regex.Match(label, @"^전력\s*소모\s*:\s*([0-9]+)\s*$");
                if (!match.Success || !int.TryParse(match.Groups[1].Value, out var amount) ||
                    amount <= 0 || amount != card.SciencePowerUpkeep)
                {
                    result.AddError(
                        $"Weapon spell '{id}' specialEffectText must use '전력 소모:{card.SciencePowerUpkeep}' matching positive sciencePowerUpkeep.");
                    continue;
                }

                hasPowerConsumptionText = true;
            }

            if (card.SciencePowerUpkeep > 0 && !hasPowerConsumptionText)
            {
                result.AddError(
                    $"Weapon spell '{id}' has sciencePowerUpkeep but specialEffectText does not contain '전력 소모:{card.SciencePowerUpkeep}'.");
            }

            var containsLifeSteal = ContainsToken(text, "LifeSteal") || text.Contains("흡혈");
            if (card.HasLifeSteal != containsLifeSteal)
            {
                result.AddError($"Weapon spell '{id}' hasLifeSteal flag and specialEffectText (흡혈/LifeSteal) must match.");
            }

            var containsPurify = ContainsToken(text, PurifyRules.KeywordEn) || text.Contains(PurifyRules.KeywordKo);
            if (card.HasPurify != containsPurify)
            {
                result.AddError($"Weapon spell '{id}' hasPurify flag and specialEffectText (정화/Purify) must match.");
            }
        }

        private static void ValidateDemonicSword(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != DemonicSwordRules.DisplayName ||
                card.DefinitionType != JsonCardDefinitionKind.WeaponSpell ||
                !card.HasWeapon ||
                !card.HasLifeSteal ||
                card.HasPurify ||
                card.Rarity != CardRarity.Rare ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.None ||
                card.Cost == null || card.Cost.Mana != DemonicSwordRules.ManaCost ||
                card.Cost.Power != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0 ||
                card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Physical ||
                card.Attack != DemonicSwordRules.BaseAttack ||
                card.Durability != DemonicSwordRules.BaseDurability ||
                card.SciencePowerUpkeep != 0 ||
                card.SpecialEffectText != DemonicSwordRules.SpecialEffectText ||
                !string.IsNullOrWhiteSpace(card.EffectText) ||
                card.HasReplicate ||
                !card.IncludeInDraft ||
                !card.IncludeInRewards)
            {
                result.AddError(
                    "DemonicSword must be the released Fantasy Rare WeaponSpell 마검: Mana 4, Melee Physical, ATK 44, Durability 1, hasLifeSteal true, specialEffectText '무기, 흡혈', draft and rewards enabled.");
            }
        }

        private static void ValidateHolySword(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != HolySwordRules.DisplayName ||
                card.DefinitionType != JsonCardDefinitionKind.WeaponSpell ||
                !card.HasWeapon ||
                card.HasLifeSteal ||
                !card.HasPurify ||
                card.Rarity != CardRarity.Unique ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.None ||
                card.Cost == null || card.Cost.Mana != HolySwordRules.ManaCost ||
                card.Cost.Power != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0 ||
                card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Fixed ||
                card.Attack != HolySwordRules.BaseAttack ||
                card.Durability != HolySwordRules.BaseDurability ||
                card.SciencePowerUpkeep != 0 ||
                card.SpecialEffectText != HolySwordRules.SpecialEffectText ||
                !string.IsNullOrWhiteSpace(card.EffectText) ||
                card.HasReplicate ||
                !card.IncludeInDraft ||
                !card.IncludeInRewards)
            {
                result.AddError(
                    "HolySword must be the released Fantasy Unique WeaponSpell 성검: Mana 3, Melee Fixed, ATK 33, Durability 3, hasPurify true, specialEffectText '무기, 정화', draft and rewards enabled.");
            }
        }

        private static void ValidateNecronomicon(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != NecronomiconRules.DisplayName ||
                card.DefinitionType != JsonCardDefinitionKind.WeaponSpell ||
                !card.HasWeapon ||
                card.HasLifeSteal ||
                card.HasPurify ||
                card.Rarity != CardRarity.Rare ||
                card.Affiliation != CardAffiliation.Fantasy ||
                card.ChargeTileFootprint != ChargeTileFootprint.None ||
                card.Cost == null || card.Cost.Mana != NecronomiconRules.ManaCost ||
                card.Cost.Power != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0 ||
                card.AttackType != AttackType.Ranged ||
                card.DamageType != DamageType.Magic ||
                card.Attack != NecronomiconRules.BaseAttack ||
                card.Durability != NecronomiconRules.BaseDurability ||
                card.SciencePowerUpkeep != 0 ||
                card.SpecialEffectText != NecronomiconRules.SpecialEffectText ||
                card.EffectText != NecronomiconRules.EffectText ||
                card.HasReplicate ||
                !card.IncludeInDraft ||
                !card.IncludeInRewards)
            {
                result.AddError(
                    "Necronomicon must be the released Fantasy Rare WeaponSpell 네크로노미콘: Mana 4, Ranged Magic, ATK 24, Durability 2, Deploy grant Revive, draft and rewards enabled.");
            }
        }

        private static void ValidateLightsaber(JsonCardDefinitionRecord card, CardDatabaseValidationResult result)
        {
            if (card.DisplayName != LightsaberRules.DisplayName ||
                card.DefinitionType != JsonCardDefinitionKind.WeaponSpell ||
                !card.HasWeapon ||
                card.Rarity != CardRarity.Common ||
                card.Affiliation != CardAffiliation.ScienceCivilization ||
                card.ChargeTileFootprint != ChargeTileFootprint.None ||
                card.Cost == null || card.Cost.Power != LightsaberRules.PowerCost ||
                card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Gold != 0 ||
                card.AttackType != AttackType.Melee ||
                card.DamageType != DamageType.Physical ||
                card.Attack != LightsaberRules.BaseAttack ||
                card.Durability != LightsaberRules.BaseDurability ||
                card.SciencePowerUpkeep != LightsaberRules.PowerUpkeep ||
                card.SpecialEffectText != LightsaberRules.SpecialEffectText ||
                !string.IsNullOrWhiteSpace(card.EffectText) ||
                card.HasReplicate ||
                !card.IncludeInDraft ||
                !card.IncludeInRewards)
            {
                result.AddError(
                    "Lightsaber must be the released Science Common WeaponSpell 광선검: Power 2, Melee Physical, ATK 25, Durability 2, sciencePowerUpkeep 1, specialEffectText '무기, 전력 소모:1', draft and rewards enabled.");
            }
        }

        private static void ValidateTrapSpell(JsonCardDefinitionRecord card, CardDatabaseValidationResult result, string id)
        {
            if (card.ChargeTileFootprint != ChargeTileFootprint.None)
                result.AddError($"Trap spell '{id}' must use None footprint.");
            if (card.Cost == null || card.Cost.Mana != 0 || card.Cost.Qi != 0 || card.Cost.Power != 0 || card.Cost.Gold != 0)
                result.AddError($"Trap spell '{id}' installation must be free.");
            if (card.TrapActivationCost == null || card.TrapActivationCost.Mana < 0 || card.TrapActivationCost.Qi < 0 ||
                card.TrapActivationCost.Power < 0 || card.TrapActivationCost.Gold < 0)
                result.AddError($"Trap spell '{id}' requires a nonnegative activation cost.");
            if (!Enum.IsDefined(typeof(TrapTriggerType), card.TrapTrigger) || card.TrapTrigger == TrapTriggerType.None ||
                !Enum.IsDefined(typeof(TrapEffectType), card.TrapEffect) || card.TrapEffect == TrapEffectType.None)
                result.AddError($"Trap spell '{id}' requires a supported trigger and effect.");
            if (card.Id == SummonTrapCardRules.CardId)
            {
                if (card.DisplayName != SummonTrapCardRules.DisplayName || card.Rarity != CardRarity.Common ||
                    card.Affiliation != CardAffiliation.Neutral || !card.IncludeInDraft || !card.IncludeInRewards ||
                    card.HasReplicate || card.SpecialEffectText != SummonTrapCardRules.SpecialEffectText ||
                    !string.IsNullOrEmpty(card.EffectText) || card.Damage != SummonTrapCardRules.BaseDamage ||
                    card.DamageType != DamageType.Physical || card.EffectAmount != 0 || card.TriggerCount != 0 ||
                    card.TrapTrigger != TrapTriggerType.EnemyUnitSummoned ||
                    card.TrapEffect != TrapEffectType.DamageSummonedUnitPhysical || card.TrapActivationCost == null ||
                    card.TrapActivationCost.Gold != SummonTrapCardRules.ActivationGoldCost ||
                    card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Qi != 0 || card.TrapActivationCost.Power != 0)
                    result.AddError("SummonTrap must be the Neutral Common free summon trap with Gold1 activation, Physical20 damage, +1 damage per upgrade level, draft and rewards enabled.");
                return;
            }
            if (card.Id == IronDomeCardRules.CardId)
            {
                if (card.DisplayName != IronDomeCardRules.DisplayName || card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.ScienceCivilization || !card.IncludeInDraft || card.IncludeInRewards ||
                    card.HasReplicate || card.SpecialEffectText != IronDomeCardRules.SpecialEffectText ||
                    !string.IsNullOrEmpty(card.EffectText) || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.EffectAmount != 0 || card.TriggerCount != 0 || card.TrapTrigger != TrapTriggerType.EnemyRangedUnitAttacksMaster ||
                    card.TrapEffect != TrapEffectType.DestroyAttacker || card.TrapActivationCost == null ||
                    card.TrapActivationCost.Power != IronDomeCardRules.ActivationPowerCost ||
                    card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Qi != 0 || card.TrapActivationCost.Gold != 0)
                    result.AddError("IronDome must be the Science Rare free ranged-at-Master trap with Power4 direct destruction, no damage or upgrades, draft enabled and rewards disabled.");
                return;
            }
            if (card.Id == ExplosiveReactiveArmourCardRules.CardId)
            {
                if (card.DisplayName != ExplosiveReactiveArmourCardRules.DisplayName || card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.ScienceCivilization || !card.IncludeInDraft || card.IncludeInRewards ||
                    card.HasReplicate || card.SpecialEffectText != ExplosiveReactiveArmourCardRules.SpecialEffectText ||
                    !string.IsNullOrEmpty(card.EffectText) || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.EffectAmount != 0 || card.TriggerCount != 0 || card.TrapTrigger != TrapTriggerType.EnemyMeleeUnitAttacksMaster ||
                    card.TrapEffect != TrapEffectType.DestroyAttacker || card.TrapActivationCost == null ||
                    card.TrapActivationCost.Power != ExplosiveReactiveArmourCardRules.ActivationPowerCost ||
                    card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Qi != 0 || card.TrapActivationCost.Gold != 0)
                    result.AddError("ExplosiveReactiveArmour must be the Science Rare free melee-at-Master trap with Power4 direct destruction, no damage or upgrades, draft enabled and rewards disabled.");
                return;
            }
            if (card.Id == ReboundingQiCardRules.CardId)
            {
                if (card.DisplayName != ReboundingQiCardRules.DisplayName || card.Rarity != CardRarity.Uncommon ||
                    card.Affiliation != CardAffiliation.Murim || !card.IncludeInDraft || !card.IncludeInRewards ||
                    card.HasReplicate || card.SpecialEffectText != ReboundingQiCardRules.SpecialEffectText ||
                    !string.IsNullOrEmpty(card.EffectText) || card.Damage != ReboundingQiCardRules.BaseDamage ||
                    card.DamageType != DamageType.Physical || card.EffectAmount != 0 || card.TriggerCount != 0 ||
                    card.TrapTrigger != TrapTriggerType.EnemyUnitAttacksUnit ||
                    card.TrapEffect != TrapEffectType.CancelAttackAndDamageAttackerPhysical || card.TrapActivationCost == null ||
                    card.TrapActivationCost.Qi != ReboundingQiCardRules.ActivationQiCost ||
                    card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Power != 0 || card.TrapActivationCost.Gold != 0)
                    result.AddError("ReboundingQi must be the Murim Uncommon free trap with Qi2 activation, attack cancel and Physical30 damage to the attacker, +1 damage per upgrade level, draft and rewards enabled.");
                return;
            }
            if (card.Id == IllusionArrayCardRules.CardId)
            {
                if (card.DisplayName != IllusionArrayCardRules.DisplayName || card.Rarity != CardRarity.Uncommon ||
                    card.Affiliation != CardAffiliation.Murim || !card.IncludeInDraft || card.IncludeInRewards ||
                    card.HasReplicate || card.SpecialEffectText != IllusionArrayCardRules.SpecialEffectText ||
                    !string.IsNullOrEmpty(card.EffectText) || card.Damage != 0 || card.DamageType != DamageType.None ||
                    card.EffectAmount != 0 || card.TriggerCount != 0 ||
                    card.TrapTrigger != TrapTriggerType.EnemyUnitAttacksOccupant ||
                    card.TrapEffect != TrapEffectType.RedirectAttackToRandomEnemyOccupant || card.TrapActivationCost == null ||
                    card.TrapActivationCost.Qi != IllusionArrayCardRules.ActivationQiCost ||
                    card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Power != 0 || card.TrapActivationCost.Gold != 0)
                    result.AddError("IllusionArray must be the Murim Uncommon free trap with Qi4 activation, attack cancel and random enemy-occupant redirect, no damage or upgrades, draft enabled and rewards disabled.");
                return;
            }
            if (card.Id == TrapMirrorFieldCardRules.CardId)
            {
                if (card.DisplayName != TrapMirrorFieldCardRules.DisplayName || card.Rarity != CardRarity.Rare ||
                    card.Affiliation != CardAffiliation.Fantasy || !card.IncludeInDraft || card.IncludeInRewards ||
                    card.HasReplicate || card.SpecialEffectText != TrapMirrorFieldCardRules.SpecialEffectText ||
                    !string.IsNullOrEmpty(card.EffectText) || card.Damage != 0 || card.DamageType != DamageType.Magic ||
                    card.EffectAmount != 0 || card.TriggerCount != 0 || card.TrapTrigger != TrapTriggerType.EnemyUnitAttacksUnit ||
                    card.TrapEffect != TrapEffectType.ReflectAttackerAttackAsMagic || card.TrapActivationCost == null ||
                    card.TrapActivationCost.Mana != TrapMirrorFieldCardRules.ActivationManaCost ||
                    card.TrapActivationCost.Qi != 0 || card.TrapActivationCost.Power != 0 || card.TrapActivationCost.Gold != 0)
                    result.AddError("TrapMirrorField must be the Fantasy Rare free trap with Mana2 reflection, no upgrades, draft enabled and rewards disabled.");
                return;
            }
            if (card.Id != TrapReturnCardRules.CardId) return;
            if (card.DisplayName != TrapReturnCardRules.DisplayName || card.Rarity != CardRarity.Rare ||
                card.Affiliation != CardAffiliation.Neutral || !card.IncludeInDraft || card.IncludeInRewards ||
                card.HasReplicate || card.SpecialEffectText != TrapReturnCardRules.SpecialEffectText ||
                !string.IsNullOrEmpty(card.EffectText) || card.Damage != 0 || card.DamageType != DamageType.Magic ||
                card.EffectAmount != 0 || card.TriggerCount != 0 || card.TrapTrigger != TrapTriggerType.EnemyUnitAttacksMaster ||
                card.TrapEffect != TrapEffectType.ReturnAttackerToHand || card.TrapActivationCost == null ||
                card.TrapActivationCost.Mana != 0 || card.TrapActivationCost.Qi != 0 || card.TrapActivationCost.Power != 0 ||
                card.TrapActivationCost.Gold != TrapReturnCardRules.ActivationGoldCost)
                result.AddError("TrapReturn must be the released Neutral Rare free spell with Gold3 activation, return-before-damage, draft enabled, rewards disabled, and no damage or upgrades.");
        }

        private static void ValidateReplicateText(
            JsonCardDefinitionRecord card,
            CardDatabaseValidationResult result,
            string id)
        {
            var text = card.SpecialEffectText ?? string.Empty;
            var containsReplicate = ContainsToken(text, "Replicate") || text.Contains("복제");
            if (card.HasReplicate && !containsReplicate)
            {
                result.AddError($"Card '{id}' has Replicate but specialEffectText does not contain 'Replicate' or '복제'.");
            }

            if (containsReplicate && !card.HasReplicate)
            {
                result.AddError($"Card '{id}' specialEffectText contains Replicate/복제 but hasReplicate is false.");
            }
        }

        private static void RequireTextWhenFlagged(
            bool isFlagged,
            string text,
            string token,
            CardDatabaseValidationResult result,
            string id)
        {
            if (isFlagged)
            {
                RequireTextContains(text, token, result, id, token);
            }
        }

        private static void RequireTextContains(
            string text,
            string token,
            CardDatabaseValidationResult result,
            string id,
            string source)
        {
            if (!ContainsToken(text, token))
            {
                result.AddError($"Card '{id}' has {source} but specialEffectText does not contain '{token}'.");
            }
        }

        private static void RequireAnyTextContains(
            string text,
            string token,
            string koreanToken,
            CardDatabaseValidationResult result,
            string id,
            string source)
        {
            if (!ContainsToken(text, token) && !ContainsToken(text, koreanToken))
            {
                result.AddError($"Card '{id}' has {source} but specialEffectText does not contain '{token}' or '{koreanToken}'.");
            }
        }

        private static bool ContainsToken(string text, string token)
        {
            return !string.IsNullOrWhiteSpace(text) &&
                   text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ValidateResourceSet(
            JsonResourceSet resourceSet,
            CardDatabaseValidationResult result,
            string id,
            string fieldName,
            bool allowPositiveOnly)
        {
            var resources = resourceSet ?? new JsonResourceSet();
            if (resources.Mana < 0 || resources.Qi < 0 || resources.Power < 0 || resources.Gold < 0)
            {
                result.AddError($"Card '{id}' has negative values in {fieldName}.");
            }

            if (allowPositiveOnly &&
                resources.Mana == 0 &&
                resources.Qi == 0 &&
                resources.Power == 0 &&
                resources.Gold == 0)
            {
                return;
            }
        }

        private static bool HasAnyPositiveResource(JsonResourceSet resourceSet)
        {
            var resources = resourceSet ?? new JsonResourceSet();
            return resources.Mana > 0 || resources.Qi > 0 || resources.Power > 0 || resources.Gold > 0;
        }

        private static void ValidateDraftPoolShape(IReadOnlyList<JsonCardDefinitionRecord> cards, CardDatabaseValidationResult result)
        {
            var legendaryCount = 0;
            var nonLegendaryCount = 0;
            foreach (var card in cards)
            {
                if (card == null ||
                    string.IsNullOrWhiteSpace(card.Id) ||
                    !card.IncludeInDraft)
                {
                    continue;
                }

                if (card.Rarity == CardRarity.Legendary)
                {
                    legendaryCount += 1;
                }
                else
                {
                    nonLegendaryCount += 1;
                }
            }

            if (legendaryCount < 3)
            {
                result.AddError($"Draft pool requires at least 3 legendary cards, but found {legendaryCount}.");
            }

            if (nonLegendaryCount < 13)
            {
                result.AddError($"Draft pool requires at least 13 non-legendary cards, but found {nonLegendaryCount}.");
            }
        }
    }
}
