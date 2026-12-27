using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Application.Services
{
    public static class SpellPowerRules
    {
        public static int GetTotal(BattleState battleState, PlayerId ownerId)
        {
            if (battleState == null)
            {
                throw new ArgumentNullException(nameof(battleState));
            }

            var total = 0;
            var board = battleState.GetBoard(ownerId);
            for (var column = 0; column < BoardState.ColumnCount; column++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var occupant = board.GetOccupant(new TileCoord(column, row));
                    if (occupant != null)
                    {
                        total = checked(total + occupant.EffectiveSpellPower);
                    }
                }
            }

            // Player-owned turn buffs are independent of occupant suppression and survival.
            var persistentEffects = battleState.PersistentEffects;
            for (var i = 0; i < persistentEffects.Count; i++)
            {
                var effect = persistentEffects[i];
                if (!effect.IsExpired && effect.OwnerId == ownerId &&
                    string.Equals(effect.EffectId, MagicAmplificationCircleRules.EffectId, StringComparison.Ordinal))
                    total = checked(total + MagicAmplificationCircleRules.SpellPowerBonus);
                else if (!effect.IsExpired && effect.OwnerId == ownerId &&
                    string.Equals(effect.EffectId, ManaPotionRules.EffectId, StringComparison.Ordinal))
                    total = checked(total + effect.SpellPowerBonus);
            }

            return total;
        }

        public static int GetCurrentBonus(BattleState battleState, PlayerId ownerId, DamageType damageType)
        {
            return damageType == DamageType.Magic ? GetTotal(battleState, ownerId) : 0;
        }

        public static int ApplyCurrent(
            BattleState battleState,
            PlayerId ownerId,
            int baseDamage,
            DamageType damageType)
        {
            return AddBonus(baseDamage, damageType, GetCurrentBonus(battleState, ownerId, damageType));
        }

        public static int AddBonus(int baseDamage, DamageType damageType, int spellPower)
        {
            if (baseDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseDamage));
            }

            if (spellPower < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spellPower));
            }

            return damageType == DamageType.Magic
                ? checked(baseDamage + spellPower)
                : baseDamage;
        }
    }
}
