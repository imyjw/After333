using System;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
#else
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Domain.Effects;

namespace Project333.Runtime.Infrastructure.Data
{
    public sealed class JsonCardDefinitionDatabase
    {
#if UNITY_5_3_OR_NEWER
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            Converters = { new StringEnumConverter() }
        };
#else
        private static readonly JsonSerializerOptions Settings = new JsonSerializerOptions
        {
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            Converters = { new JsonStringEnumConverter() }
        };
#endif

        public int SchemaVersion { get; set; } = 1;

        public List<JsonCardDefinitionRecord> Cards { get; set; } = new List<JsonCardDefinitionRecord>();

        public static JsonCardDefinitionDatabase FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Card definition JSON must not be empty.", nameof(json));
            }

#if UNITY_5_3_OR_NEWER
            var database = JsonConvert.DeserializeObject<JsonCardDefinitionDatabase>(json, Settings);
#else
            var database = JsonSerializer.Deserialize<JsonCardDefinitionDatabase>(json, Settings);
#endif
            if (database == null)
            {
                throw new InvalidOperationException("Card definition JSON could not be parsed.");
            }

            database.Cards ??= new List<JsonCardDefinitionRecord>();
            return database;
        }

        public IReadOnlyList<CardDefinition> ToDefinitions()
        {
            var definitions = new List<CardDefinition>(Cards.Count);

            foreach (var card in Cards)
            {
                if (card == null)
                {
                    continue;
                }

                definitions.Add(card.ToDefinition());
            }

            return definitions;
        }

        public ICardDefinitionProvider CreateProvider()
        {
            return new InMemoryCardDefinitionProvider(ToDefinitions());
        }
    }

    public enum JsonCardDefinitionKind
    {
        Unit = 0,
        Building = 1,
        DamageSpell = 2,
        PersistentResourceSpell = 3,
        ScriptedSpell = 4,
        TrapSpell = 5,
        WeaponSpell = 6,
    }

    public sealed class JsonCardDefinitionRecord
    {
        private bool _hasShielder;
        private bool _legacyHasGuard;

        public string Id { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public JsonCardDefinitionKind DefinitionType { get; set; }

        public CardRarity Rarity { get; set; } = CardRarity.Common;

        public bool IncludeInDraft { get; set; } = true;

        public bool IncludeInRewards { get; set; } = true;

        public CardAffiliation Affiliation { get; set; } = CardAffiliation.Neutral;

        public ChargeTileFootprint ChargeTileFootprint { get; set; } = ChargeTileFootprint.OneByOne;

        public string EffectText { get; set; } = string.Empty;

        public string SpecialEffectText { get; set; } = string.Empty;

        public JsonResourceSet Cost { get; set; } = new JsonResourceSet();

        public AttackType AttackType { get; set; } = AttackType.Melee;

        public DamageType DamageType { get; set; } = DamageType.Physical;

        public int Attack { get; set; }

        public int Health { get; set; } = 1;

        public int PhysicalDefense { get; set; }

        public int MagicDefense { get; set; }

        public bool CanMove { get; set; } = true;

        public bool IsScience { get; set; }

        public int SciencePowerUpkeep { get; set; }

        public JsonResourceSet TurnStartResourceGain { get; set; } = new JsonResourceSet();

        public int MaxAttacksPerTurn { get; set; } = 1;

        public bool CanAttackOnSummon { get; set; }

        public bool HasRush { get; set; }

        public bool HasReplicate { get; set; }

        public int HitsPerAttack { get; set; } = 1;

        public bool HasBerserker { get; set; }

        public bool HasEndure { get; set; }

        public bool HasShielder
        {
            get => _hasShielder;
            set => _hasShielder = value || _legacyHasGuard;
        }

#if UNITY_5_3_OR_NEWER
        [JsonProperty("hasGuard")]
#else
        [JsonPropertyName("hasGuard")]
#endif
        public bool LegacyHasGuard
        {
            set
            {
                _legacyHasGuard = value;
                if (value)
                {
                    _hasShielder = true;
                }
            }
        }

        public bool HasLifeSteal { get; set; }

        public UnitRace[] Races { get; set; }

        public int SealboundOwnerTurnStarts { get; set; }

        public bool HasHiding { get; set; }

        public bool HasFlying { get; set; }

        public int SpellPower { get; set; }

        public bool HasPiercing { get; set; }

        public bool HasPurify { get; set; }

        public InvincibleDurationType InvincibleDuration { get; set; } = InvincibleDurationType.None;

        public int InvincibleOwnerTurns { get; set; }

        public bool CanAttack { get; set; }

        public int Damage { get; set; } = 1;

        public string EffectId { get; set; } = string.Empty;

        public string EndConditionText { get; set; } = string.Empty;

        public int OwnerTurnStartsRemaining { get; set; }

        public int TriggerCount { get; set; }

        public int EffectAmount { get; set; }

        public bool HasTrap { get; set; }
        public TrapTriggerType TrapTrigger { get; set; }
        public TrapEffectType TrapEffect { get; set; }
        public JsonResourceSet TrapActivationCost { get; set; } = new JsonResourceSet();

        public bool HasWeapon { get; set; }
        public int Durability { get; set; }
        public string MasterWeaponVisualId { get; set; } = string.Empty;

        public CardDefinition ToDefinition()
        {
            ValidateCoreFields();
            if (HasTrap != (DefinitionType == JsonCardDefinitionKind.TrapSpell))
                throw new InvalidOperationException($"Trap flag and definition kind must match: '{Id}'.");
            if (HasWeapon != (DefinitionType == JsonCardDefinitionKind.WeaponSpell))
                throw new InvalidOperationException($"Weapon flag and definition kind must match: '{Id}'.");
            if (DefinitionType != JsonCardDefinitionKind.Unit && Races != null)
                throw new InvalidOperationException($"Only Unit cards may define races: '{Id}'.");

            switch (DefinitionType)
            {
                case JsonCardDefinitionKind.Unit:
                    return new UnitCardDefinition(
                        Id,
                        DisplayName,
                        ToCost(),
                        AttackType,
                        Attack,
                        Health,
                        CanMove,
                        IsScience,
                        SciencePowerUpkeep,
                        ToTurnStartResourceGain(),
                        MaxAttacksPerTurn,
                        CanAttackOnSummon,
                        HitsPerAttack,
                        HasBerserker,
                        HasEndure,
                        HasShielder,
                        HasLifeSteal,
                        DamageType,
                        PhysicalDefense,
                        MagicDefense,
                        Races,
                        IncludeInDraft,
                        HasRush || CanAttackOnSummon,
                        HasReplicate,
                        SealboundOwnerTurnStarts,
                        HasHiding,
                        HasFlying,
                        SpellPower,
                        InvincibleDuration,
                        InvincibleOwnerTurns,
                        HasPiercing,
                        HasPurify);

                case JsonCardDefinitionKind.Building:
                    return new BuildingCardDefinition(
                        Id,
                        DisplayName,
                        ToCost(),
                        CanAttack,
                        Attack,
                        Health,
                        ToTurnStartResourceGain(),
                        CanAttackOnSummon,
                        DamageType,
                        PhysicalDefense,
                        MagicDefense,
                        SciencePowerUpkeep,
                        IncludeInDraft,
                        HasReplicate,
                        SealboundOwnerTurnStarts,
                        HasFlying,
                        SpellPower,
                        InvincibleDuration,
                        InvincibleOwnerTurns,
                        HasPiercing);

                case JsonCardDefinitionKind.DamageSpell:
                    return new DamageSpellCardDefinition(
                        Id,
                        DisplayName,
                        ToCost(),
                        Damage,
                        DamageType,
                        HasReplicate);

                case JsonCardDefinitionKind.PersistentResourceSpell:
                    return new PersistentResourceSpellCardDefinition(
                        Id,
                        DisplayName,
                        ToCost(),
                        RequireEffectId(),
                        ToTurnStartResourceGain(),
                        EndConditionText,
                        OwnerTurnStartsRemaining,
                        HasReplicate);

                case JsonCardDefinitionKind.ScriptedSpell:
                    return new ScriptedSpellCardDefinition(
                        Id,
                        DisplayName,
                        ToCost(),
                        RequireEffectId(),
                        Damage,
                        DamageType,
                        TriggerCount,
                        HasReplicate,
                        EffectAmount);

                case JsonCardDefinitionKind.TrapSpell:
                    if (Cost != null && (Cost.Mana != 0 || Cost.Qi != 0 || Cost.Power != 0 || Cost.Gold != 0))
                        throw new InvalidOperationException($"Trap installation cost must be zero: '{Id}'.");
                    return new TrapSpellCardDefinition(Id, DisplayName, (TrapActivationCost ?? new JsonResourceSet()).ToRuntime(),
                        TrapTrigger, TrapEffect, HasReplicate, Damage);

                case JsonCardDefinitionKind.WeaponSpell:
                    return new WeaponSpellCardDefinition(
                        Id,
                        DisplayName,
                        ToCost(),
                        AttackType,
                        DamageType,
                        Attack,
                        Durability,
                        HasReplicate,
                        MasterWeaponVisualId,
                        SciencePowerUpkeep,
                        HasLifeSteal,
                        HasPurify);

                default:
                    throw new InvalidOperationException($"Unsupported JSON card definition type '{DefinitionType}'.");
            }
        }

        private void ValidateCoreFields()
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new InvalidOperationException("JSON card definition is missing an id.");
            }

            if (string.IsNullOrWhiteSpace(DisplayName))
            {
                throw new InvalidOperationException($"JSON card definition '{Id}' is missing a display name.");
            }
        }

        private string RequireEffectId()
        {
            if (string.IsNullOrWhiteSpace(EffectId))
            {
                throw new InvalidOperationException($"JSON card definition '{Id}' is missing an effect id.");
            }

            return EffectId;
        }

        private ResourceSet ToCost()
        {
            return (Cost ?? new JsonResourceSet()).ToRuntime();
        }

        private ResourceSet ToTurnStartResourceGain()
        {
            return (TurnStartResourceGain ?? new JsonResourceSet()).ToRuntime();
        }
    }

    public sealed class JsonResourceSet
    {
        public int Mana { get; set; }

        public int Qi { get; set; }

        public int Power { get; set; }

        public int Gold { get; set; }

        public ResourceSet ToRuntime()
        {
            return new ResourceSet(Mana, Qi, Power, Gold);
        }
    }
}
