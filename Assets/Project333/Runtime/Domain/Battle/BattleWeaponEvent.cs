using System;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Domain.Battle
{
    public enum BattleWeaponEventKind
    {
        Equipped = 0,
        Broken = 1,
        Stolen = 2
    }

    public sealed class BattleWeaponEvent
    {
        public BattleWeaponEvent(
            BattleWeaponEventKind kind,
            PlayerId ownerId,
            string cardId,
            TileCoord masterCoord,
            int attackBonus,
            int durability,
            int maxDurability,
            AttackType attackType,
            DamageType damageType,
            bool wasReplaced = false)
        {
            if (!Enum.IsDefined(typeof(BattleWeaponEventKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Weapon card id is required.", nameof(cardId));
            }

            Kind = kind;
            OwnerId = ownerId;
            CardId = cardId;
            MasterCoord = masterCoord;
            AttackBonus = Math.Max(0, attackBonus);
            Durability = Math.Max(0, durability);
            MaxDurability = Math.Max(0, maxDurability);
            AttackType = attackType;
            DamageType = damageType;
            WasReplaced = wasReplaced;
        }

        public BattleWeaponEventKind Kind { get; }
        public PlayerId OwnerId { get; }
        public string CardId { get; }
        public TileCoord MasterCoord { get; }
        public int AttackBonus { get; }
        public int Durability { get; }
        public int MaxDurability { get; }
        public AttackType AttackType { get; }
        public DamageType DamageType { get; }
        public bool WasReplaced { get; }
    }
}
