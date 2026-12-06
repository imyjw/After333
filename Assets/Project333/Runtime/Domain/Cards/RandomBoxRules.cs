using System;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    public enum RandomBoxOutcome
    {
        None = 0,
        Mana = 1,
        Qi = 2,
        Power = 3
    }

    public static class RandomBoxRules
    {
        public const string CardId = "RandomBox";
        public const string DisplayName = "랜덤 박스";
        public const string EffectId = "random_box";
        public const string EffectDescription = "마나,기,전력 중 하나를 3 얻는다.";
        public const int ResourceGainAmount = 3;
        public const int ManaWeight = 33;
        public const int QiWeight = 33;
        public const int PowerWeight = 34;
        public const int TotalWeight = ManaWeight + QiWeight + PowerWeight;

        public const string OutcomeTokenMana = "random_box:mana";
        public const string OutcomeTokenQi = "random_box:qi";
        public const string OutcomeTokenPower = "random_box:power";

        public static RandomBoxOutcome ResolveOutcome(int rollZeroToNinetyNine)
        {
            if (rollZeroToNinetyNine < 0 || rollZeroToNinetyNine >= TotalWeight)
            {
                throw new ArgumentOutOfRangeException(nameof(rollZeroToNinetyNine));
            }

            if (rollZeroToNinetyNine < ManaWeight)
            {
                return RandomBoxOutcome.Mana;
            }

            if (rollZeroToNinetyNine < ManaWeight + QiWeight)
            {
                return RandomBoxOutcome.Qi;
            }

            return RandomBoxOutcome.Power;
        }

        public static ResourceSet CreateResourceGain(RandomBoxOutcome outcome)
        {
            return outcome switch
            {
                RandomBoxOutcome.Mana => new ResourceSet(mana: ResourceGainAmount, qi: 0, power: 0, gold: 0),
                RandomBoxOutcome.Qi => new ResourceSet(mana: 0, qi: ResourceGainAmount, power: 0, gold: 0),
                RandomBoxOutcome.Power => new ResourceSet(mana: 0, qi: 0, power: ResourceGainAmount, gold: 0),
                _ => throw new ArgumentOutOfRangeException(nameof(outcome))
            };
        }

        public static RandomBoxOutcome ResolveOutcomeFromResourceGain(ResourceSet gained)
        {
            if (gained == null)
            {
                return RandomBoxOutcome.None;
            }

            if (gained.Mana > 0) return RandomBoxOutcome.Mana;
            if (gained.Qi > 0) return RandomBoxOutcome.Qi;
            if (gained.Power > 0) return RandomBoxOutcome.Power;
            return RandomBoxOutcome.None;
        }

        public static string ToOutcomeToken(RandomBoxOutcome outcome)
        {
            return outcome switch
            {
                RandomBoxOutcome.Mana => OutcomeTokenMana,
                RandomBoxOutcome.Qi => OutcomeTokenQi,
                RandomBoxOutcome.Power => OutcomeTokenPower,
                _ => string.Empty
            };
        }

        public static RandomBoxOutcome ParseOutcomeToken(string token)
        {
            if (string.Equals(token, OutcomeTokenMana, StringComparison.OrdinalIgnoreCase))
            {
                return RandomBoxOutcome.Mana;
            }

            if (string.Equals(token, OutcomeTokenQi, StringComparison.OrdinalIgnoreCase))
            {
                return RandomBoxOutcome.Qi;
            }

            if (string.Equals(token, OutcomeTokenPower, StringComparison.OrdinalIgnoreCase))
            {
                return RandomBoxOutcome.Power;
            }

            return RandomBoxOutcome.None;
        }
    }
}
