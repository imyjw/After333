using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    public abstract class OccupantState
    {
        private const int ActiveHuanShuStateMarker = 1;
        private readonly bool _originalHasHiding;
        private readonly AttackType _originalAttackType;
        private readonly DamageType _originalDamageType;
        private EquippedWeaponState _equippedWeapon;
        private bool _isDrained;
        private List<InvincibleEffectState> _invincibleEffects = new List<InvincibleEffectState>();
        private List<CombatStatBuffState> _combatStatBuffs = new List<CombatStatBuffState>();
        private List<string> _erasedOrcChieftainSourceRuntimeIds = new List<string>();
        private BoardState _currentBoard;
        private PlayerId _currentActivePlayerId;
        private int _currentBattleTurnNumber;
        private int _huanShuEligibleAfterTurnNumber;

        protected OccupantState(
            string runtimeId,
            string cardId,
            PlayerId ownerId,
            OccupantKind kind,
            TileCoord position,
            AttackType attackType,
            int attack,
            int maxHp,
            bool canMove,
            ResourceSet turnStartResourceGain,
            int maxAttacksPerTurn,
            int hitsPerAttack,
            bool hasBerserker = false,
            bool hasEndure = false,
            bool hasShielder = false,
            bool hasLifeSteal = false,
            DamageType damageType = DamageType.Physical,
            int physicalDefense = 0,
            int magicDefense = 0,
            bool hasRush = false,
            bool hasHiding = false,
            bool hasFlying = false,
            int spellPower = 0,
            bool hasPiercing = false,
            bool hasPurify = false)
        {
            if (physicalDefense < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(physicalDefense));
            }

            if (magicDefense < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(magicDefense));
            }

            if (spellPower < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spellPower));
            }

            if (hasHiding && kind != OccupantKind.Unit)
            {
                throw new ArgumentException("Only Units can have Hiding.", nameof(hasHiding));
            }

            RuntimeId = runtimeId;
            CardId = cardId;
            OwnerId = ownerId;
            _currentActivePlayerId = ownerId;
            Kind = kind;
            Position = position;
            _originalAttackType = attackType;
            AttackType = attackType;
            OriginalAttack = attack;
            BaseAttack = attack;
            OriginalMaxHp = maxHp;
            MaxHp = maxHp;
            CurrentHp = maxHp;
            CanMove = canMove;
            TurnStartResourceGain = turnStartResourceGain ?? new ResourceSet();
            MaxAttacksPerTurn = maxAttacksPerTurn;
            HitsPerAttack = hitsPerAttack < 1 ? 1 : hitsPerAttack;
            HasInnateBerserker = hasBerserker;
            HasEndure = hasEndure;
            HasShielder = hasShielder;
            HasLifeSteal = hasLifeSteal;
            _originalDamageType = damageType;
            DamageType = damageType;
            OriginalPhysicalDefense = physicalDefense;
            OriginalMagicDefense = magicDefense;
            PhysicalDefense = physicalDefense;
            MagicDefense = magicDefense;
            HasRush = hasRush;
            _originalHasHiding = hasHiding;
            HasHiding = hasHiding;
            HasFlying = hasFlying;
            SpellPower = spellPower;
            HasPiercing = hasPiercing;
            HasPurify = hasPurify;
            HasSummoningSickness = true;
            RemainingAttacksThisTurn = maxAttacksPerTurn;
        }

        // Acquired stacks are stored on this occupant; movement/ownership transfer cannot add stacks.
        public bool IsFalloutTarget => Kind == OccupantKind.Unit || Kind == OccupantKind.Master;
        public int FalloutPlayerStacks { get; private set; }
        public int FalloutAiStacks { get; private set; }
        public int FalloutStacks => IsFalloutTarget ? FalloutPlayerStacks + FalloutAiStacks : 0;
        public void RestoreFallout(int playerStacks, int aiStacks)
        {
            // Legacy building exposure is discarded; unit and Master history survives reconnect.
            FalloutPlayerStacks = IsFalloutTarget ? Math.Max(0, playerStacks) : 0;
            FalloutAiStacks = IsFalloutTarget ? Math.Max(0, aiStacks) : 0;
        }
        internal void AddFalloutStack()
        {
            if (!IsFalloutTarget || !IsAlive || IsSealbound) return;
            if (OwnerId == PlayerId.Player) FalloutPlayerStacks++;
            else FalloutAiStacks++;
        }

        // Global turn number: reconnect and movement must not reset per-turn active use.
        public int LastActiveEffectTurnNumber { get; private set; } = -1;
        public void RestoreActiveEffectUsage(int turnNumber) => LastActiveEffectTurnNumber = turnNumber;

        // Global turn number: Phoenix can revive at most once per turn.
        public int LastPhoenixRevivalTurnNumber { get; private set; } = -1;
        public void RestorePhoenixRevivalUsage(int turnNumber) => LastPhoenixRevivalTurnNumber = turnNumber;

        // 소생: innate by CardId or granted via Necronomicon Deploy; once-per-battle use survives movement, transfer and reconnect.
        public bool HasGrantedRevive { get; private set; }
        public bool HasRevive => Kind != OccupantKind.Master && !IsErasure && (ReviveRules.HasRevive(CardId) || HasGrantedRevive);
        public bool ReviveUsed { get; private set; }
        public void RestoreReviveUsage(bool used) => ReviveUsed = used;
        public void RestoreGrantedRevive(bool granted) => HasGrantedRevive = Kind == OccupantKind.Unit && granted;

        public void GrantRevive()
        {
            if (Kind != OccupantKind.Unit)
            {
                throw new InvalidOperationException("Only non-Master Units can receive Revive.");
            }

            if (!IsAlive || IsSealbound)
            {
                return;
            }

            HasGrantedRevive = true;
            ReviveUsed = false;
        }

        private void ClearGrantedRevive()
        {
            HasGrantedRevive = false;
        }

        public bool TryTriggerRevive()
        {
            if (Kind == OccupantKind.Master || !(ReviveRules.HasRevive(CardId) || HasGrantedRevive) || ReviveUsed || EffectsSuppressed)
            {
                return false;
            }

            ReviveUsed = true;
            ResetForRevival(ReviveRules.RevivedHp);
            return true;
        }

        /// <summary>Grants Berserker measured from the current HP at this moment (KillingStar).</summary>
        public void GrantBerserker()
        {
            if (HasBerserker)
                throw new InvalidOperationException("Berserker cannot be granted to an occupant that already has it.");
            if (IsSealbound || !IsAlive) return;
            GrantedBerserkerBaselineHp = CurrentHp;
        }

        public void RestoreGrantedBerserker(int baselineHp) =>
            GrantedBerserkerBaselineHp = HasInnateBerserker ? 0 : Math.Max(0, baselineHp);

        /// <summary>True when the current Flying came from Jetpack rather than the card itself.</summary>
        public bool HasGrantedFlying { get; private set; }

        public void GrantFlying()
        {
            if (Kind != OccupantKind.Unit)
                throw new InvalidOperationException("Only Units can receive Flying.");
            if (HasFlying)
                throw new InvalidOperationException("Flying cannot be granted to an occupant that already flies.");
            if (IsSealbound || !IsAlive) return;
            HasFlying = true;
            HasGrantedFlying = true;
        }

        // Serialized HasFlying is already effective; this only restores which part was granted.
        public void RestoreGrantedFlying(bool granted) => HasGrantedFlying = granted && HasFlying;

        private void ClearGrantedFlying()
        {
            if (!HasGrantedFlying) return;
            HasFlying = false;
            HasGrantedFlying = false;
        }

        /// <summary>True when the current Life Steal came from 비급:흡성대법 rather than the card itself.</summary>
        public bool HasGrantedLifeSteal { get; private set; }

        public void GrantLifeSteal()
        {
            if (Kind != OccupantKind.Unit && Kind != OccupantKind.Master)
                throw new InvalidOperationException("Only Units and Masters can receive Life Steal.");
            if (HasLifeSteal)
                throw new InvalidOperationException("Life Steal cannot be granted to an occupant that already has it.");
            if (IsSealbound || !IsAlive) return;
            HasLifeSteal = true;
            HasGrantedLifeSteal = true;
        }

        // Masters are rebuilt without innate traits, so a restored grant also restores the effective flag.
        public void RestoreGrantedLifeSteal(bool granted)
        {
            if (!granted) { HasGrantedLifeSteal = false; return; }
            HasLifeSteal = true;
            HasGrantedLifeSteal = true;
        }

        private void ClearGrantedLifeSteal()
        {
            if (!HasGrantedLifeSteal) return;
            HasLifeSteal = false;
            HasGrantedLifeSteal = false;
        }

        // Set when the most recent damage application triggered 불굴; read once by the popup recorder.
        public bool EndureTriggeredByLastDamage { get; private set; }
        public void MarkEndureTriggeredByLastDamage(bool triggered) => EndureTriggeredByLastDamage = triggered;
        public bool ConsumeEndureTriggeredByLastDamage()
        {
            var triggered = EndureTriggeredByLastDamage;
            EndureTriggeredByLastDamage = false;
            return triggered;
        }

        public int NanoMachineHealAmount { get; private set; }

        public void AddNanoMachineHeal(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount == 0 || IsSealbound || !IsAlive)
            {
                return;
            }

            NanoMachineHealAmount += amount;
        }

        public void RestoreNanoMachineHeal(int amount) =>
            NanoMachineHealAmount = Math.Max(0, amount);

        public string RuntimeId { get; }
        public string CardId { get; }
        public PlayerId OwnerId { get; private set; }
        public OccupantKind Kind { get; }
        public TileCoord Position { get; set; }
        public AttackType AttackType { get; protected set; }
        public int OriginalAttack { get; private set; }
        public int BaseAttack { get; protected set; }
        public IReadOnlyList<CombatStatBuffState> CombatStatBuffs => _combatStatBuffs;
        // Erasure removes the old contribution without repeatedly receiving that same live aura.
        public IReadOnlyList<string> ErasedOrcChieftainSourceRuntimeIds => _erasedOrcChieftainSourceRuntimeIds;
        public int Attack => GetAttackForCurrentState() +
                             EquippedWeaponAttackBonus +
                             WerewolfRules.CalculatePackAttackBonus(this, _currentBoard) +
                             GaebangChiefRules.CalculateGoldAttackBonus(this, _currentBoard);
        public EquippedWeaponState EquippedWeapon => _equippedWeapon;
        public bool HasEquippedWeapon => _equippedWeapon != null && _equippedWeapon.Durability > 0;
        public string EquippedWeaponCardId => HasEquippedWeapon ? _equippedWeapon.CardId : string.Empty;
        public int EquippedWeaponAttackBonus => HasEquippedWeapon ? _equippedWeapon.AttackBonus : 0;
        public int EquippedWeaponDurability => HasEquippedWeapon ? _equippedWeapon.Durability : 0;
        public int EquippedWeaponMaxDurability => HasEquippedWeapon ? _equippedWeapon.MaxDurability : 0;
        public int EquippedWeaponSciencePowerUpkeep => HasEquippedWeapon ? _equippedWeapon.SciencePowerUpkeep : 0;
        public bool HasWeaponLifeSteal => HasEquippedWeapon && _equippedWeapon.GrantsLifeSteal;
        public bool HasWeaponPurify => HasEquippedWeapon && _equippedWeapon.GrantsPurify;
        public bool HasActiveLifeSteal => IsAlive && !IsSealbound && !IsDrained && ((HasLifeSteal && !IsErasure) || HasWeaponLifeSteal);
        public bool HasActivePurify => IsAlive && !IsSealbound && !IsDrained && ((HasPurify && !IsErasure) || HasWeaponPurify);

        /// <summary>Equips a weapon to a Master occupant, replacing any existing weapon (returns the replaced weapon, if any).</summary>
        public EquippedWeaponState EquipWeapon(
            string cardId,
            int attackBonus,
            int durability,
            AttackType attackType,
            DamageType damageType,
            int sciencePowerUpkeep = 0,
            bool grantsLifeSteal = false,
            bool grantsPurify = false)
        {
            if (Kind != OccupantKind.Master)
            {
                throw new InvalidOperationException("무기는 마스터에게만 장착할 수 있습니다.");
            }

            if (!IsAlive || IsSealbound)
            {
                throw new InvalidOperationException("현재 상태에서는 무기를 장착할 수 없습니다.");
            }

            var replaced = _equippedWeapon;
            _equippedWeapon = new EquippedWeaponState(
                cardId,
                attackBonus,
                durability,
                durability,
                attackType,
                damageType,
                sciencePowerUpkeep,
                grantsLifeSteal,
                grantsPurify);
            AttackType = attackType;
            DamageType = damageType;
            return replaced;
        }

        /// <summary>Consumes 1 durability after an executed attack or counterattack. Clears weapon and restores original attack/damage type at 0.</summary>
        public bool TryConsumeWeaponDurability(out EquippedWeaponState brokenWeapon)
        {
            brokenWeapon = null;
            if (!HasEquippedWeapon)
            {
                return false;
            }

            var remaining = _equippedWeapon.ConsumeOneDurability();
            if (remaining <= 0)
            {
                brokenWeapon = _equippedWeapon;
                _equippedWeapon = null;
                AttackType = _originalAttackType;
                DamageType = _originalDamageType;
            }

            return true;
        }

        /// <summary>Equips an existing weapon instance (preserving its current durability and max durability) on a Master, returning any replaced weapon.</summary>
        public EquippedWeaponState EquipWeapon(EquippedWeaponState weapon)
        {
            if (weapon == null)
            {
                throw new ArgumentNullException(nameof(weapon));
            }

            if (Kind != OccupantKind.Master)
            {
                throw new InvalidOperationException("무기는 마스터에게만 장착할 수 있습니다.");
            }

            if (!IsAlive || IsSealbound)
            {
                throw new InvalidOperationException("현재 상태에서는 무기를 장착할 수 없습니다.");
            }

            var replaced = _equippedWeapon;
            _equippedWeapon = weapon.Clone();
            AttackType = _equippedWeapon.AttackType;
            DamageType = _equippedWeapon.DamageType;
            return replaced;
        }

        /// <summary>Immediately destroys and unequips the current weapon (e.g. unpaid Power Upkeep), restoring Master attack/damage type.</summary>
        public EquippedWeaponState BreakEquippedWeapon()
        {
            if (!HasEquippedWeapon)
            {
                return null;
            }

            var broken = _equippedWeapon;
            _equippedWeapon = null;
            AttackType = _originalAttackType;
            DamageType = _originalDamageType;
            return broken;
        }

        public void RestoreEquippedWeapon(
            string cardId,
            int attackBonus,
            int durability,
            int maxDurability,
            AttackType attackType,
            DamageType damageType,
            int sciencePowerUpkeep = 0,
            bool grantsLifeSteal = false,
            bool grantsPurify = false)
        {
            if (Kind != OccupantKind.Master ||
                string.IsNullOrWhiteSpace(cardId) ||
                durability <= 0 ||
                !WeaponRules.IsSupportedAttackType(attackType) ||
                !WeaponRules.IsSupportedDamageType(damageType))
            {
                _equippedWeapon = null;
                AttackType = _originalAttackType;
                DamageType = _originalDamageType;
                return;
            }

            var resolvedMax = Math.Max(durability, maxDurability);
            _equippedWeapon = new EquippedWeaponState(
                cardId,
                Math.Max(0, attackBonus),
                durability,
                resolvedMax,
                attackType,
                damageType,
                Math.Max(0, sciencePowerUpkeep),
                grantsLifeSteal,
                grantsPurify);
            AttackType = attackType;
            DamageType = damageType;
        }
        public int OriginalMaxHp { get; private set; }
        public int MaxHp { get; protected set; }
        public int CurrentHp { get; set; }
        public bool CanMove { get; protected set; }
        public ResourceSet TurnStartResourceGain { get; private set; }
        public int MaxAttacksPerTurn { get; protected set; }
        public int HitsPerAttack { get; protected set; }
        // Innate card trait. Granted Berserker (KillingStar) is tracked separately by its baseline HP.
        public bool HasInnateBerserker { get; protected set; }
        // 0 = not granted. Otherwise ATK grows by HP lost below this cast-time Current HP.
        public int GrantedBerserkerBaselineHp { get; private set; }
        public bool HasGrantedBerserker => GrantedBerserkerBaselineHp > 0;
        public bool HasBerserker => HasInnateBerserker || HasGrantedBerserker;
        public int BerserkerAttackBonus
        {
            get
            {
                if (!HasBerserker || EffectsSuppressed) return 0;
                var baselineHp = HasInnateBerserker ? MaxHp : GrantedBerserkerBaselineHp;
                return Math.Max(0, baselineHp - CurrentHp);
            }
        }
        public bool HasEndure { get; protected set; }
        public bool HasShielder { get; protected set; }
        public bool HasLifeSteal { get; protected set; }

        public bool HasLegacy => !IsErasure && LegacyRules.HasLegacy(CardId);
        public bool HasDeploy => DeployRules.HasDeploy(CardId);
        public DamageType DamageType { get; protected set; }
        public int OriginalPhysicalDefense { get; private set; }
        public int OriginalMagicDefense { get; private set; }
        public int PhysicalDefense { get; protected set; }
        public int MagicDefense { get; protected set; }
        public bool HasRush { get; protected set; }
        public bool HasHiding { get; protected set; }
        public bool HidingRevealed { get; private set; }
        public bool IsHiding => HasHiding && !HidingRevealed && !IsSealbound;
        public bool HasFlying { get; protected set; }
        public bool HasActiveFlying => HasFlying && !EffectsSuppressed;
        public int SpellPower { get; protected set; }
        public int EffectiveSpellPower => IsAlive && !EffectsSuppressed ? SpellPower : 0;
        public bool HasPiercing { get; protected set; }
        public bool HasPurify { get; protected set; }
        public bool HasActivePiercing => HasPiercing && IsAlive && !EffectsSuppressed;
        public IReadOnlyList<InvincibleEffectState> InvincibleEffects => _invincibleEffects;
        public bool IsInvincible
        {
            get
            {
                if (!IsAlive || EffectsSuppressed)
                {
                    return false;
                }

                foreach (var effect in _invincibleEffects)
                {
                    if (effect.IsActive(OwnerId, _currentActivePlayerId))
                    {
                        return true;
                    }
                }

                return false;
            }
        }
        public int EffectivePhysicalDefense => IsDrained ? 0 : PhysicalDefense;
        public int EffectiveMagicDefense => IsDrained ? 0 : MagicDefense;
        public bool HasActiveShielder => HasShielder && !EffectsSuppressed && !IsHiding && CurrentHp > 0;
        public int EffectiveMaxAttacksPerTurn => IsSealbound
            ? 0
            : EffectsSuppressed
            ? Math.Min(MaxAttacksPerTurn, 1)
            : MaxAttacksPerTurn;
        public int EffectiveHitsPerAttack => EffectsSuppressed ? 1 : HitsPerAttack;
        public bool EndureUsed { get; set; }
        public bool IsDrained
        {
            get => _isDrained;
            set
            {
                if (!IsErasure && !IsSealbound)
                {
                    _isDrained = value;
                    if (value)
                    {
                        RevealHiding();
                    }
                    _currentBoard?.RefreshOrcChieftainAuras();
                }
            }
        }
        public bool IsStunned => StunTurnEndsRemaining > 0;
        public int StunTurnEndsRemaining { get; private set; }
        public bool IsFrozen => FreezeTurnEndsRemaining > 0;
        public int FreezeTurnEndsRemaining { get; private set; }
        public bool IsErasure { get; private set; }
        public bool IsSealbound { get; private set; }
        public int SealboundOwnerTurnStartsRemaining { get; private set; }
        public bool IsDemonKingRevivalPending { get; private set; }
        public int DemonKingRevivalTurnStartsRemaining { get; private set; }
        public PlayerId DemonKingRevivalCountdownPlayerId { get; private set; }
        public int DemonKingRevivalEligibleAfterTurnNumber { get; private set; }
        public int DemonKingRevivalCount { get; private set; }
        public int HuanShuOwnerTurnsRemaining { get; private set; }
        public int HuanShuEligibleAfterTurnNumber => _huanShuEligibleAfterTurnNumber;
        public bool IsUnderHuanShu => HuanShuOwnerTurnsRemaining > 0;
        public bool WasSummonedThisTurn { get; set; }
        public bool HasSummoningSickness { get; set; }
        public int RemainingAttacksThisTurn { get; set; }
        public bool IsAlive => CurrentHp > 0;

        public bool CannotAttack => IsDrained || IsSealbound || IsStunned || IsFrozen || IsInClosedDoorTraining;
        public bool CannotCounterattack => IsDrained || IsSealbound || IsStunned || IsFrozen || IsInClosedDoorTraining;
        public bool CannotMoveDueToState => IsDrained || IsSealbound || IsStunned || IsFrozen || IsInClosedDoorTraining;

        // 폐관수련 (Master only): counts every turn end of either player, like Stun.
        public int ClosedDoorTurnEndsRemaining { get; private set; }
        public bool IsInClosedDoorTraining => ClosedDoorTurnEndsRemaining > 0;
        public void StartClosedDoorTraining(int turnEnds)
        {
            if (turnEnds < 0) throw new ArgumentOutOfRangeException(nameof(turnEnds));
            if (Kind != OccupantKind.Master) throw new InvalidOperationException("폐관수련은 마스터에게만 적용됩니다.");
            ClosedDoorTurnEndsRemaining = turnEnds;
        }
        public void RestoreClosedDoorTraining(int turnEndsRemaining) =>
            ClosedDoorTurnEndsRemaining = Kind == OccupantKind.Master ? Math.Max(0, turnEndsRemaining) : 0;
        public bool EffectsSuppressed => IsDrained || IsErasure || IsSealbound;
        public bool CannotActivate => EffectsSuppressed || IsStunned || IsFrozen;
        public bool BuffsAndDebuffsSuppressed => IsDrained || IsSealbound;
        public bool TakesDrainedDamage => IsDrained;
        public bool DoesNotBlockFrontRow => IsDrained || IsSealbound || IsFrozen || IsHiding || HasActiveFlying;
        public bool CanBeAffected => !IsSealbound;

        public bool CanTriggerEndure => HasEndure && !EndureUsed && !EffectsSuppressed;

        internal void AttachToBoard(BoardState board)
        {
            _currentBoard = board;
        }

        // Preserve all scalar status/baseline fields, but never share mutable simulation state.
        public OccupantState CloneDetached()
        {
            var copy = (OccupantState)MemberwiseClone();
            copy.RestoreFallout(FalloutPlayerStacks, FalloutAiStacks);
            copy._currentBoard = null!;
            copy._equippedWeapon = _equippedWeapon?.Clone();
            copy.TurnStartResourceGain = TurnStartResourceGain.Clone();
            copy._invincibleEffects = new List<InvincibleEffectState>();
            foreach (var effect in _invincibleEffects) copy._invincibleEffects.Add(effect.Clone());
            copy._combatStatBuffs = new List<CombatStatBuffState>();
            foreach (var buff in _combatStatBuffs) copy._combatStatBuffs.Add(buff.Clone());
            copy._erasedOrcChieftainSourceRuntimeIds = new List<string>(_erasedOrcChieftainSourceRuntimeIds);
            return copy;
        }

        internal void DetachFromBoard(BoardState board)
        {
            if (ReferenceEquals(_currentBoard, board))
            {
                _currentBoard = null;
            }
        }

        public void SetBattleTurnContext(PlayerId activePlayerId, int turnNumber)
        {
            _currentActivePlayerId = activePlayerId;
            _currentBattleTurnNumber = Math.Max(0, turnNumber);
        }

        public void TransferOwnership(PlayerId newOwnerId)
        {
            if (Kind == OccupantKind.Master)
            {
                throw new InvalidOperationException("Master Units cannot change ownership.");
            }

            OwnerId = newOwnerId;
            _currentBoard?.RefreshOrcChieftainAuras();
        }

        public InvincibleEffectState AddInvincibleEffect(
            InvincibleDurationType duration,
            int ownerTurns = 0,
            int appliedTurnNumber = -1,
            PlayerId? appliedActivePlayerId = null)
        {
            if (duration == InvincibleDurationType.None)
            {
                return null;
            }

            var resolvedTurnNumber = appliedTurnNumber < 0
                ? _currentBattleTurnNumber
                : appliedTurnNumber;
            var resolvedActivePlayerId = appliedActivePlayerId ?? _currentActivePlayerId;
            _currentBattleTurnNumber = Math.Max(0, resolvedTurnNumber);
            _currentActivePlayerId = resolvedActivePlayerId;
            var effect = new InvincibleEffectState(
                duration,
                duration == InvincibleDurationType.OwnerTurns ||
                duration == InvincibleDurationType.GlobalTurnEnds
                    ? ownerTurns
                    : 0,
                resolvedTurnNumber,
                resolvedActivePlayerId);
            _invincibleEffects.Add(effect);
            return effect;
        }

        public void RestoreInvincibleEffects(IEnumerable<InvincibleEffectState> effects)
        {
            _invincibleEffects.Clear();
            if (effects == null)
            {
                return;
            }

            foreach (var effect in effects)
            {
                if (effect != null)
                {
                    _invincibleEffects.Add(effect.Clone());
                }
            }
        }

        public void ResolveInvincibleTurnEnd(PlayerId endingPlayerId)
        {
            for (var index = _invincibleEffects.Count - 1; index >= 0; index--)
            {
                if (_invincibleEffects[index].ResolveTurnEnd(OwnerId, endingPlayerId))
                {
                    _invincibleEffects.RemoveAt(index);
                }
            }
        }

        // Action debuffs leave card effects, traits, defenses and damage rules intact.
        // Every accepted global turn end consumes one duration, including the application turn.
        public void ApplyStun(int turnEnds)
        {
            if (turnEnds < 0) throw new ArgumentOutOfRangeException(nameof(turnEnds));
            if (turnEnds == 0 || IsSealbound) return;
            StunTurnEndsRemaining = Math.Max(StunTurnEndsRemaining, turnEnds);
        }

        public void ApplyFreeze(int turnEnds)
        {
            if (turnEnds < 0) throw new ArgumentOutOfRangeException(nameof(turnEnds));
            if (turnEnds == 0 || IsSealbound) return;
            FreezeTurnEndsRemaining = Math.Max(FreezeTurnEndsRemaining, turnEnds);
        }

        public void RestoreActionDebuffs(int stunTurnEndsRemaining, int freezeTurnEndsRemaining)
        {
            // Ordinary Sealbound can retain earlier debuffs; their global clocks keep advancing.
            // A pending Demon King has already died and discarded its action debuffs.
            StunTurnEndsRemaining = IsDemonKingRevivalPending ? 0 : Math.Max(0, stunTurnEndsRemaining);
            FreezeTurnEndsRemaining = IsDemonKingRevivalPending ? 0 : Math.Max(0, freezeTurnEndsRemaining);
        }

        public void ClearActionDebuffs()
        {
            StunTurnEndsRemaining = 0;
            FreezeTurnEndsRemaining = 0;
        }

        public void ResolveActionDebuffsTurnEnd()
        {
            StunTurnEndsRemaining = Math.Max(0, StunTurnEndsRemaining - 1);
            FreezeTurnEndsRemaining = Math.Max(0, FreezeTurnEndsRemaining - 1);
            ClosedDoorTurnEndsRemaining = Math.Max(0, ClosedDoorTurnEndsRemaining - 1);
        }

        /// <summary>
        /// Applies Erasure and removes combat-time modifiers that existed before it was applied.
        /// Account upgrade stats are part of the original summon stats and remain intact.
        /// </summary>
        public void ApplyErasure()
        {
            if (IsSealbound)
            {
                return;
            }

            var attacksSpent = Math.Max(0, MaxAttacksPerTurn - RemainingAttacksThisTurn);

            RevealHiding();
            ClearHuanShu();
            ClearActionDebuffs();
            IsErasure = true;
            _isDrained = false;
            GrantedBerserkerBaselineHp = 0;
            ClearGrantedFlying();
            ClearGrantedLifeSteal();
            ClearGrantedRevive();
            NanoMachineHealAmount = 0;
            BaseAttack = OriginalAttack;
            MaxHp = OriginalMaxHp;
            foreach (var buff in _combatStatBuffs)
                if ((OrcChieftainRules.IsAura(buff) || OrcWarchiefRules.IsAura(buff) || OrcShamanRules.IsAura(buff) || SangunRules.IsAura(buff) || MurimGrandStrategistRules.IsAura(buff)) &&
                    !_erasedOrcChieftainSourceRuntimeIds.Contains(buff.SourceRuntimeId))
                    _erasedOrcChieftainSourceRuntimeIds.Add(buff.SourceRuntimeId);
            _combatStatBuffs.Clear();
            CurrentHp = Math.Min(CurrentHp, MaxHp);
            PhysicalDefense = OriginalPhysicalDefense;
            MagicDefense = OriginalMagicDefense;
            if (WasSummonedThisTurn)
            {
                HasSummoningSickness = true;
            }

            RemainingAttacksThisTurn = Math.Max(0, EffectiveMaxAttacksPerTurn - attacksSpent);
            _currentBoard?.RefreshOrcChieftainAuras();
        }

        /// <summary>
        /// Restores serialized status flags without reapplying Erasure side effects.
        /// </summary>
        public void RestoreSuppressionStates(
            bool isDrained,
            bool isErasure,
            bool isSealbound = false,
            int sealboundOwnerTurnStartsRemaining = 0,
            bool hidingRevealed = false)
        {
            IsSealbound = Kind != OccupantKind.Master && isSealbound;
            SealboundOwnerTurnStartsRemaining = IsSealbound
                ? Math.Max(1, sealboundOwnerTurnStartsRemaining)
                : 0;
            IsErasure = !IsSealbound && isErasure;
            _isDrained = !IsErasure && isDrained;
            HidingRevealed = HasHiding &&
                             (hidingRevealed || IsErasure || (!IsSealbound && _isDrained));
            _currentBoard?.RefreshOrcChieftainAuras();
        }

        public bool RevealHiding()
        {
            if (!HasHiding || HidingRevealed || IsSealbound)
            {
                return false;
            }

            HidingRevealed = true;
            return true;
        }

        public bool ReenterHiding()
        {
            if (Kind != OccupantKind.Unit || !IsAlive || EffectsSuppressed || IsHiding)
            {
                return false;
            }

            HasHiding = true;
            HidingRevealed = false;
            return true;
        }

        public void ClearStatusDebuffs()
        {
            ClearActionDebuffs();
            ClearHuanShu();
            RestoreFallout(0, 0);
            _isDrained = false;
            IsErasure = false;
            _erasedOrcChieftainSourceRuntimeIds.Clear();
            _currentBoard?.RefreshOrcChieftainAuras();
        }

        public void ApplyHuanShu()
        {
            if (IsSealbound)
            {
                throw new InvalidOperationException("Sealbound occupants cannot receive HuanShu.");
            }

            // The legacy integer fields remain as a serialized active marker so old snapshots
            // with a positive remaining-turn value restore as permanent HuanShu.
            HuanShuOwnerTurnsRemaining = ActiveHuanShuStateMarker;
            _huanShuEligibleAfterTurnNumber = 0;
        }

        /// <summary>
        /// Retained for compatibility with older callers. HuanShu is permanent and no longer
        /// consumes owner turns.
        /// </summary>
        public bool ResolveHuanShuOwnerTurnEnd(PlayerId endingPlayerId, int endingTurnNumber)
        {
            return false;
        }

        public void ClearHuanShu()
        {
            HuanShuOwnerTurnsRemaining = 0;
            _huanShuEligibleAfterTurnNumber = 0;
        }

        public void RestoreHuanShuState(int ownerTurnsRemaining, int eligibleAfterTurnNumber)
        {
            HuanShuOwnerTurnsRemaining = ownerTurnsRemaining > 0
                ? ActiveHuanShuStateMarker
                : 0;
            _huanShuEligibleAfterTurnNumber = 0;
        }

        public void EnterSealbound(int ownerTurnStarts)
        {
            if (ownerTurnStarts < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ownerTurnStarts));
            }

            if (ownerTurnStarts == 0)
            {
                return;
            }

            if (Kind == OccupantKind.Master)
            {
                throw new InvalidOperationException("Master Units cannot enter Sealbound.");
            }

            IsSealbound = true;
            SealboundOwnerTurnStartsRemaining = ownerTurnStarts;
            HasSummoningSickness = true;
            RemainingAttacksThisTurn = 0;
            _currentBoard?.RefreshOrcChieftainAuras();
        }

        public bool ResolveSealboundOwnerTurnStart()
        {
            if (!IsSealbound || IsDemonKingRevivalPending)
            {
                return false;
            }

            SealboundOwnerTurnStartsRemaining = Math.Max(0, SealboundOwnerTurnStartsRemaining - 1);
            if (SealboundOwnerTurnStartsRemaining > 0)
            {
                return false;
            }

            IsSealbound = false;
            var canAttackOnReleaseTurn = HasRush && !EffectsSuppressed;
            HasSummoningSickness = !canAttackOnReleaseTurn;
            RemainingAttacksThisTurn = canAttackOnReleaseTurn ? EffectiveMaxAttacksPerTurn : 0;
            _currentBoard?.RefreshOrcChieftainAuras();
            return true;
        }

        public bool TryEnterDemonKingRevivalSeal(
            PlayerId countdownPlayerId,
            int deathTurnNumber)
        {
            if (!DemonKingRules.IsDemonKing(this) ||
                IsDemonKingRevivalPending ||
                EffectsSuppressed)
            {
                return false;
            }

            CurrentHp = 0;
            ClearActionDebuffs();
            IsSealbound = true;
            SealboundOwnerTurnStartsRemaining = DemonKingRules.RevivalTurnStarts;
            IsDemonKingRevivalPending = true;
            DemonKingRevivalTurnStartsRemaining = DemonKingRules.RevivalTurnStarts;
            DemonKingRevivalCountdownPlayerId = countdownPlayerId;
            DemonKingRevivalEligibleAfterTurnNumber = Math.Max(0, deathTurnNumber);
            HasSummoningSickness = true;
            RemainingAttacksThisTurn = 0;
            return true;
        }

        public bool ResolveDemonKingRevivalTurnStart(
            PlayerId activePlayerId,
            int turnNumber)
        {
            if (!IsDemonKingRevivalPending ||
                activePlayerId != DemonKingRevivalCountdownPlayerId ||
                turnNumber <= DemonKingRevivalEligibleAfterTurnNumber)
            {
                return false;
            }

            DemonKingRevivalTurnStartsRemaining = Math.Max(
                0,
                DemonKingRevivalTurnStartsRemaining - 1);
            SealboundOwnerTurnStartsRemaining = DemonKingRevivalTurnStartsRemaining;
            if (DemonKingRevivalTurnStartsRemaining > 0)
            {
                return false;
            }

            DemonKingRevivalCount = DemonKingRevivalCount == int.MaxValue
                ? int.MaxValue
                : DemonKingRevivalCount + 1;
            IsDemonKingRevivalPending = false;
            DemonKingRevivalEligibleAfterTurnNumber = 0;
            IsSealbound = false;
            SealboundOwnerTurnStartsRemaining = 0;

            RevealHiding();
            ClearHuanShu();
            ClearActionDebuffs();
            _invincibleEffects.Clear();
            IsErasure = false;
            _isDrained = false;
            HasHiding = _originalHasHiding;
            HidingRevealed = false;
            EndureUsed = false;
            GrantedBerserkerBaselineHp = 0;
            ClearGrantedFlying();
            ClearGrantedLifeSteal();
            ClearGrantedRevive();
            NanoMachineHealAmount = 0;

            BaseAttack = DemonKingRules.CalculateRevivedStat(
                OriginalAttack,
                DemonKingRevivalCount);
            MaxHp = DemonKingRules.CalculateRevivedStat(
                OriginalMaxHp,
                DemonKingRevivalCount);
            CurrentHp = MaxHp;
            _combatStatBuffs.Clear();
            _erasedOrcChieftainSourceRuntimeIds.Clear();
            RecordCombatStatBuff(new CombatStatBuffState(
                DemonKingRules.CardId, BaseAttack - OriginalAttack, MaxHp - OriginalMaxHp));
            PhysicalDefense = OriginalPhysicalDefense;
            MagicDefense = OriginalMagicDefense;
            WasSummonedThisTurn = true;
            HasSummoningSickness = true;
            RemainingAttacksThisTurn = 0;
            _currentBoard?.RefreshOrcChieftainAuras();
            return true;
        }

        public void RestoreDemonKingRevivalState(
            bool isPending,
            int turnStartsRemaining,
            PlayerId countdownPlayerId,
            int eligibleAfterTurnNumber,
            int revivalCount)
        {
            DemonKingRevivalCount = Math.Max(0, revivalCount);
            IsDemonKingRevivalPending = DemonKingRules.IsDemonKing(this) && isPending;
            DemonKingRevivalTurnStartsRemaining = IsDemonKingRevivalPending
                ? Math.Max(1, turnStartsRemaining)
                : 0;
            DemonKingRevivalCountdownPlayerId = countdownPlayerId;
            DemonKingRevivalEligibleAfterTurnNumber = IsDemonKingRevivalPending
                ? Math.Max(0, eligibleAfterTurnNumber)
                : 0;

            if (!IsDemonKingRevivalPending)
            {
                return;
            }

            CurrentHp = 0;
            ClearActionDebuffs();
            IsSealbound = true;
            SealboundOwnerTurnStartsRemaining = DemonKingRevivalTurnStartsRemaining;
            IsErasure = false;
            _isDrained = false;
            HasSummoningSickness = true;
            RemainingAttacksThisTurn = 0;
        }

        public bool TryTriggerPhoenixRevival(int turnNumber)
        {
            if (!PhoenixRules.IsPhoenix(this) ||
                EffectsSuppressed ||
                LastPhoenixRevivalTurnNumber == turnNumber)
            {
                return false;
            }

            LastPhoenixRevivalTurnNumber = turnNumber;
            ResetForRevival(-1);
            return true;
        }

        // Shared Phoenix/소생 reset: original stats, no temporary buffs or debuffs, summoning sickness.
        // A non-positive hp revives at full Max HP.
        private void ResetForRevival(int hp)
        {
            RevealHiding();
            ClearHuanShu();
            ClearActionDebuffs();
            _invincibleEffects.Clear();
            RestoreFallout(0, 0);
            IsErasure = false;
            _isDrained = false;
            HasHiding = _originalHasHiding;
            HidingRevealed = false;
            EndureUsed = false;
            GrantedBerserkerBaselineHp = 0;
            ClearGrantedFlying();
            ClearGrantedLifeSteal();
            ClearGrantedRevive();
            NanoMachineHealAmount = 0;

            BaseAttack = OriginalAttack;
            MaxHp = OriginalMaxHp;
            CurrentHp = hp > 0 ? Math.Min(hp, MaxHp) : MaxHp;
            PhysicalDefense = OriginalPhysicalDefense;
            MagicDefense = OriginalMagicDefense;
            _combatStatBuffs.Clear();
            _erasedOrcChieftainSourceRuntimeIds.Clear();
            WasSummonedThisTurn = true;
            HasSummoningSickness = true;
            RemainingAttacksThisTurn = 0;
            _currentBoard?.RefreshOrcChieftainAuras();
        }

        /// <summary>
        /// Restores the account-upgraded summon baseline used when future Erasure is applied.
        /// </summary>
        public void RestoreOriginalCombatStats(
            int originalAttack,
            int originalMaxHp,
            int originalPhysicalDefense,
            int originalMagicDefense)
        {
            if (originalPhysicalDefense < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(originalPhysicalDefense));
            }

            if (originalMagicDefense < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(originalMagicDefense));
            }

            OriginalAttack = originalAttack;
            OriginalMaxHp = originalMaxHp;
            OriginalPhysicalDefense = originalPhysicalDefense;
            OriginalMagicDefense = originalMagicDefense;
        }

        /// <summary>Applies a stat bonus and keeps its source for inspection and reconnect.</summary>
        public void ApplyCombatStatBuff(
            string sourceCardId,
            int attackBonus = 0,
            int maxHpBonus = 0,
            int physicalDefenseBonus = 0,
            int magicDefenseBonus = 0,
            string sourceRuntimeId = "")
        {
            var buff = new CombatStatBuffState(
                sourceCardId, attackBonus, maxHpBonus, physicalDefenseBonus, magicDefenseBonus, sourceRuntimeId);
            if (IsSealbound) return;

            IncreaseBaseAttack(attackBonus);
            IncreaseMaxHpAndCurrentHp(maxHpBonus);
            IncreasePhysicalDefense(physicalDefenseBonus);
            IncreaseMagicDefense(magicDefenseBonus);
            RecordCombatStatBuff(buff);
        }

        /// <summary>
        /// Directly reduces both MaxHp and CurrentHp to 1 (bypassing damage, defense, and Invincible)
        /// and permanently increases BaseAttack by the HP lost.
        /// </summary>
        public int ApplyPrimordialQi(string sourceCardId)
        {
            if (IsSealbound || !IsAlive || CurrentHp <= 1)
            {
                return 0;
            }

            var hpReduced = CurrentHp - 1;
            MaxHp = 1;
            CurrentHp = 1;
            ApplyCombatStatBuff(sourceCardId, attackBonus: hpReduced);
            return hpReduced;
        }

        /// <summary>
        /// Restores attribution only; serialized combat stats have already been restored.
        /// Old snapshots without records retain an unattributed stat difference for the UI.
        /// </summary>
        public void RestoreCombatStatBuffs(IEnumerable<CombatStatBuffState> buffs)
        {
            var restored = new List<CombatStatBuffState>();
            if (buffs != null)
                foreach (var buff in buffs)
                    if (buff != null) restored.Add(buff.Clone());
            _combatStatBuffs.Clear();
            foreach (var buff in restored) RecordCombatStatBuff(buff);
        }

        public void RestoreErasedOrcChieftainSources(IEnumerable<string> sourceRuntimeIds)
        {
            var restored = new List<string>();
            if (sourceRuntimeIds != null)
                foreach (var runtimeId in sourceRuntimeIds)
                    if (!string.IsNullOrWhiteSpace(runtimeId) && !restored.Contains(runtimeId)) restored.Add(runtimeId);
            _erasedOrcChieftainSourceRuntimeIds = restored;
        }

        internal bool ReconcileOrcChieftainAuras(IReadOnlyList<OccupantState> sources) =>
            ReconcileTribeAura(
                sources,
                OrcChieftainRules.IsRecipient(this),
                OrcChieftainRules.IsAura,
                OrcChieftainRules.CardId,
                OrcChieftainRules.AuraAttackBonus,
                OrcChieftainRules.AuraHealthBonus);

        internal bool ReconcileOrcWarchiefAuras(IReadOnlyList<OccupantState> sources) =>
            ReconcileTribeAura(
                sources,
                OrcWarchiefRules.IsRecipient(this),
                OrcWarchiefRules.IsAura,
                OrcWarchiefRules.CardId,
                OrcWarchiefRules.AuraAttackBonus,
                0);

        internal bool ReconcileOrcShamanAuras(IReadOnlyList<OccupantState> sources) =>
            ReconcileTribeAura(
                sources,
                OrcShamanRules.IsRecipient(this),
                OrcShamanRules.IsAura,
                OrcShamanRules.CardId,
                0,
                OrcShamanRules.AuraHealthBonus);

        internal bool ReconcileSangunAuras(IReadOnlyList<OccupantState> sources) =>
            ReconcileTribeAura(
                sources,
                SangunRules.IsRecipient(this),
                SangunRules.IsAura,
                SangunRules.CardId,
                SangunRules.AuraAttackBonus,
                0);

        internal bool ReconcileMurimGrandStrategistAuras(IReadOnlyList<OccupantState> sources) =>
            ReconcileTribeAura(
                sources,
                MurimGrandStrategistRules.IsRecipient(this),
                MurimGrandStrategistRules.IsAura,
                MurimGrandStrategistRules.CardId,
                MurimGrandStrategistRules.AuraAttackBonus,
                0);

        // Decide the complete new source set before touching HP. Ownership transfer can replace
        // an old source with a new one without transient death or an extra heal between updates.
        private bool ReconcileTribeAura(
            IReadOnlyList<OccupantState> sources,
            bool isRecipient,
            Func<CombatStatBuffState, bool> isAura,
            string sourceCardId,
            int auraAttackBonus,
            int auraHealthBonus)
        {
            var canReceiveNew = isRecipient && IsAlive && !IsSealbound;
            var activeSourceIds = new HashSet<string>(StringComparer.Ordinal);
            if (isRecipient)
                foreach (var source in sources)
                    if (source.OwnerId == OwnerId) activeSourceIds.Add(source.RuntimeId);

            var attackDelta = 0;
            var hpDelta = 0;
            var changed = false;
            var retainedIds = new HashSet<string>(StringComparer.Ordinal);
            for (var index = _combatStatBuffs.Count - 1; index >= 0; index--)
            {
                var buff = _combatStatBuffs[index];
                if (!isAura(buff)) continue;
                if (activeSourceIds.Contains(buff.SourceRuntimeId))
                {
                    retainedIds.Add(buff.SourceRuntimeId);
                    continue;
                }
                _combatStatBuffs.RemoveAt(index);
                attackDelta -= buff.AttackBonus;
                hpDelta -= buff.MaxHpBonus;
                changed = true;
            }
            if (canReceiveNew)
                foreach (var source in sources)
                {
                    if (source.OwnerId != OwnerId || retainedIds.Contains(source.RuntimeId) ||
                        _erasedOrcChieftainSourceRuntimeIds.Contains(source.RuntimeId)) continue;
                    RecordCombatStatBuff(new CombatStatBuffState(sourceCardId,
                        auraAttackBonus, auraHealthBonus,
                        sourceRuntimeId: source.RuntimeId));
                    retainedIds.Add(source.RuntimeId);
                    attackDelta += auraAttackBonus;
                    hpDelta += auraHealthBonus;
                    changed = true;
                }
            BaseAttack += attackDelta;
            MaxHp += hpDelta;
            CurrentHp += hpDelta;
            return changed;
        }

        private void RecordCombatStatBuff(CombatStatBuffState buff)
        {
            if (buff.AttackBonus == 0 && buff.MaxHpBonus == 0 &&
                buff.PhysicalDefenseBonus == 0 && buff.MagicDefenseBonus == 0) return;
            for (var index = 0; index < _combatStatBuffs.Count; index++)
            {
                var existing = _combatStatBuffs[index];
                if (!string.Equals(existing.SourceCardId, buff.SourceCardId, StringComparison.Ordinal) ||
                    !string.Equals(existing.SourceRuntimeId, buff.SourceRuntimeId, StringComparison.Ordinal)) continue;
                _combatStatBuffs[index] = new CombatStatBuffState(
                    buff.SourceCardId,
                    existing.AttackBonus + buff.AttackBonus,
                    existing.MaxHpBonus + buff.MaxHpBonus,
                    existing.PhysicalDefenseBonus + buff.PhysicalDefenseBonus,
                    existing.MagicDefenseBonus + buff.MagicDefenseBonus,
                    buff.SourceRuntimeId);
                return;
            }
            _combatStatBuffs.Add(buff);
        }

        public void IncreaseBaseAttack(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!IsSealbound)
            {
                BaseAttack += amount;
            }
        }

        public void IncreaseMaxHpAndCurrentHp(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!IsSealbound)
            {
                MaxHp += amount;
                CurrentHp += amount;
            }
        }

        public void IncreasePhysicalDefense(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!IsSealbound)
            {
                PhysicalDefense += amount;
            }
        }

        public void IncreaseMagicDefense(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!IsSealbound)
            {
                MagicDefense += amount;
            }
        }

        public void Heal(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount == 0 || IsSealbound)
            {
                return;
            }

            CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
        }

        private int GetAttackForCurrentState()
        {
            if (!HasBerserker || EffectsSuppressed)
            {
                return BaseAttack;
            }

            return BaseAttack + BerserkerAttackBonus;
        }
    }
}
