using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;

namespace Project333.Runtime.Application.Online
{
    public sealed class BattleStateViewDto
    {
        public string MatchId { get; set; } = string.Empty;

        public PlayerId ViewerId { get; set; }

        public OnlineBattleSeatId ViewerOnlineSeatId { get; set; }

        public int TurnNumber { get; set; }

        public PlayerId ActivePlayerId { get; set; }

        public OnlineBattleSeatId ActiveOnlineSeatId { get; set; }

        public PhaseType Phase { get; set; }

        public int TurnTimerDurationSeconds { get; set; }

        public long TurnTimerVersion { get; set; }

        public long ServerUnixTimeMilliseconds { get; set; }

        public long TurnTimerDeadlineUnixTimeMilliseconds { get; set; }

        public bool IsEnded { get; set; }

        public bool HasWinner { get; set; }

        public bool IsDraw { get; set; }

        public PlayerId WinnerId { get; set; }

        public OnlineBattleSeatId WinnerOnlineSeatId { get; set; }

        public int PlayerFalloutStacks { get; set; }
        public int OpponentFalloutStacks { get; set; }

        public BattlePlayerViewDto Player { get; set; }

        public BattlePlayerViewDto Opponent { get; set; }

        public List<BoardOccupantViewDto> Occupants { get; set; } = new List<BoardOccupantViewDto>();

        public List<PersistentEffectViewDto> PersistentEffects { get; set; } = new List<PersistentEffectViewDto>();

        public long CombatLogLatestSequence { get; set; }

        public bool ReplaceCombatLogEntries { get; set; }

        public List<BattleCombatLogEntryDto> CombatLogEntries { get; set; } =
            new List<BattleCombatLogEntryDto>();
    }

    public sealed class BattlePlayerViewDto
    {
        public PlayerId PlayerId { get; set; }

        public OnlineBattleSeatId OnlineSeatId { get; set; }

        public ResourceSetDto Resources { get; set; } = new ResourceSetDto();

        public int DeckCount { get; set; }

        public int HandCount { get; set; }

        public int DiscardCount { get; set; }

        public int MaxHandSize { get; set; }

        public bool HasUsedMulligan { get; set; }

        public int TrapCount { get; set; }

        // Only the viewer's own player record contains private armed-card details.
        public List<ArmedTrapViewDto> VisibleArmedTraps { get; set; } = new List<ArmedTrapViewDto>();

        public List<string> VisibleHandCardIds { get; set; } = new List<string>();

        public List<HandCardViewDto> VisibleHandCards { get; set; } = new List<HandCardViewDto>();
    }

    public sealed class ArmedTrapViewDto
    {
        public string RuntimeId { get; set; } = string.Empty;
        public PlayerId OwnerId { get; set; }
        public string CardId { get; set; } = string.Empty;
        public TrapTriggerType TriggerType { get; set; }
        public TrapEffectType EffectType { get; set; }
        public ResourceSetDto ActivationCost { get; set; } = new ResourceSetDto();
        public int EffectAmount { get; set; }
        public int InstalledTurn { get; set; }
        public int UpgradeLevel { get; set; }
        public bool IsTemporaryReplicate { get; set; }
    }

    public sealed class HandCardViewDto
    {
        public string RuntimeId { get; set; } = string.Empty;

        public string CardId { get; set; } = string.Empty;

        public bool IsTemporaryReplicate { get; set; }
    }

    public sealed class BoardOccupantViewDto
    {
        private bool _hasShielder;
        private bool _legacyHasGuard;

        public PlayerId OwnerId { get; set; }

        public OnlineBattleSeatId OwnerOnlineSeatId { get; set; }

        public TileCoordDto Coord { get; set; }

        public string RuntimeId { get; set; } = string.Empty;

        public string CardId { get; set; } = string.Empty;

        public OccupantKind Kind { get; set; }

        public AttackType AttackType { get; set; }

        public DamageType DamageType { get; set; }

        public int Attack { get; set; }

        public int BaseAttack { get; set; }

        public bool HasBaseAttack { get; set; }

        public int OriginalAttack { get; set; }

        public int MaxAttacksPerTurn { get; set; }

        public int HitsPerAttack { get; set; }

        // Effective trait (innate or granted). A positive baseline means it was granted by KillingStar.
        public bool HasBerserker { get; set; }

        public int GrantedBerserkerBaselineHp { get; set; }

        // HasFlying is effective; this marks Flying granted by Jetpack (removed by Erasure/revival).
        public bool HasGrantedFlying { get; set; }

        // 비급:흡성대법 grant; missing in older payloads means none.
        public bool HasGrantedLifeSteal { get; set; }

        public int NanoMachineHealAmount { get; set; }

        public int SciencePowerUpkeep { get; set; }

        public int PhysicalDefense { get; set; }

        public int MagicDefense { get; set; }

        public int OriginalPhysicalDefense { get; set; }

        public int OriginalMagicDefense { get; set; }

        public int CurrentHp { get; set; }

        public int MaxHp { get; set; }

        public int OriginalMaxHp { get; set; }

        public bool HasOriginalCombatStats { get; set; }

        public bool CanMove { get; set; }

        public bool IsDrained { get; set; }

        public bool IsErasure { get; set; }

        public bool IsSealbound { get; set; }

        public int SealboundOwnerTurnStartsRemaining { get; set; }

        public bool IsDemonKingRevivalPending { get; set; }

        public int DemonKingRevivalTurnStartsRemaining { get; set; }

        public PlayerId DemonKingRevivalCountdownPlayerId { get; set; }

        public int DemonKingRevivalEligibleAfterTurnNumber { get; set; }

        public int DemonKingRevivalCount { get; set; }

        public int HuanShuOwnerTurnsRemaining { get; set; }

        public int HuanShuEligibleAfterTurnNumber { get; set; }

        public bool HasRush { get; set; }

        public bool HasHiding { get; set; }

        public bool HidingRevealed { get; set; }

        public bool HasFlying { get; set; }

        public bool HasPiercing { get; set; }

        public bool HasPurify { get; set; }

        public int SpellPower { get; set; }

        public List<InvincibleEffectViewDto> InvincibleEffects { get; set; } =
            new List<InvincibleEffectViewDto>();

        public List<string> ErasedOrcChieftainSourceRuntimeIds { get; set; } = new List<string>();

        public List<CombatStatBuffViewDto> CombatStatBuffs { get; set; } =
            new List<CombatStatBuffViewDto>();

        public bool HasShielder
        {
            get => _hasShielder;
            set => _hasShielder = value || _legacyHasGuard;
        }

        // Write-only compatibility bridge for StateView messages created before the Shielder rename.
        public bool HasGuard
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

        public bool HasEndure { get; set; }

        public bool HasLifeSteal { get; set; }

#if UNITY_5_3_OR_NEWER
        [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
#else
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Project333.Runtime.Domain.Cards.UnitRace[] Races { get; set; }
#if UNITY_5_3_OR_NEWER
        [Newtonsoft.Json.JsonProperty("HasRobot", DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)]
#else
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
#endif
        // Read-only compatibility with older views; new writers send Races.
        public bool HasRobot { get; set; }

        public int FalloutPlayerStacks { get; set; }
        public int FalloutAiStacks { get; set; }

        public int LastActiveEffectTurnNumber { get; set; } = -1;

        public int LastPhoenixRevivalTurnNumber { get; set; } = -1;

        public bool ReviveUsed { get; set; }

        public bool HasGrantedRevive { get; set; }

        public bool EndureUsed { get; set; }

        public bool WasSummonedThisTurn { get; set; }

        public bool HasSummoningSickness { get; set; }

        public int RemainingAttacksThisTurn { get; set; }

        // Missing fields in older StateView payloads mean that no action debuff is active.
        public int StunTurnEndsRemaining { get; set; }

        public int FreezeTurnEndsRemaining { get; set; }

        // 폐관수련 (Master only); missing in older payloads means inactive.
        public int ClosedDoorTurnEndsRemaining { get; set; }

        // Master equipped weapon (user decision 2026-12-21); empty/0 in older payloads means no weapon.
        public string EquippedWeaponCardId { get; set; } = string.Empty;
        public int EquippedWeaponAttackBonus { get; set; }
        public int EquippedWeaponDurability { get; set; }
        public int EquippedWeaponMaxDurability { get; set; }
        public AttackType EquippedWeaponAttackType { get; set; }
        public DamageType EquippedWeaponDamageType { get; set; }
        public int EquippedWeaponSciencePowerUpkeep { get; set; }
        public bool EquippedWeaponGrantsLifeSteal { get; set; }
        public bool EquippedWeaponGrantsPurify { get; set; }
    }

    public sealed class CombatStatBuffViewDto
    {
        public string SourceCardId { get; set; } = string.Empty;
        public string SourceRuntimeId { get; set; } = string.Empty;
        public int AttackBonus { get; set; }
        public int MaxHpBonus { get; set; }
        public int PhysicalDefenseBonus { get; set; }
        public int MagicDefenseBonus { get; set; }
    }

    public sealed class InvincibleEffectViewDto
    {
        public InvincibleDurationType Duration { get; set; }

        public int OwnerTurnsRemaining { get; set; }

        public int AppliedTurnNumber { get; set; }

        public PlayerId AppliedActivePlayerId { get; set; }
    }

    public sealed class PersistentEffectViewDto
    {
        public string SourceCardId { get; set; } = string.Empty;

        public PlayerId OwnerId { get; set; }

        public OnlineBattleSeatId OwnerOnlineSeatId { get; set; }

        public string EffectId { get; set; } = string.Empty;

        public int AppliedTurn { get; set; }

        public string EndConditionText { get; set; } = string.Empty;

        public ResourceSetDto TurnStartResourceGain { get; set; } = new ResourceSetDto();

        public int OwnerTurnStartsRemaining { get; set; }

        public string TargetRuntimeId { get; set; } = string.Empty;

        public int TargetRow { get; set; } = -1;

        public int RemainingTriggers { get; set; }

        public int EffectDamage { get; set; }

        public DamageType EffectDamageType { get; set; } = DamageType.None;

        public bool TargetsOwnerBoard { get; set; }

        public int CapturedSpellPower { get; set; }

        public int TargetStartColumn { get; set; } = -1;

        public int SpellPowerBonus { get; set; }

        public bool IsExpired { get; set; }
    }
}
