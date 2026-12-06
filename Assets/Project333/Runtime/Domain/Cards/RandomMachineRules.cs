using System;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Domain.Cards
{
    public enum RandomMachineOutcome
    {
        None = 0,
        Mana = 1,
        Qi = 2,
        Power = 3,
    }

    public static class RandomMachineRules
    {
        public const string CardId = "RandomMachine";
        public const string DisplayName = "랜덤 머신";
        public const string EffectId = "random_machine";
        public const string EffectDescription = "생산:마나3 또는 기3 또는 전력3";
        public const int GoldCost = 3;
        public const int BaseHealth = 20;
        public const int PhysicalDefense = 0;
        public const int MagicDefense = 0;
        public const int ResourceGainAmount = 3;
        public const int ManaWeight = 33;
        public const int QiWeight = 33;
        public const int PowerWeight = 34;
        public const int TotalWeight = ManaWeight + QiWeight + PowerWeight;

        public const string ManaOutcomeToken = "random_machine:mana";
        public const string QiOutcomeToken = "random_machine:qi";
        public const string PowerOutcomeToken = "random_machine:power";

        public const string WinManaStateName = "Win_Mana";
        public const string WinQiStateName = "Win_Qi";
        public const string WinPowerStateName = "Win_Power";
        public const float WinAnimationDurationSeconds = 1.0f;

        public static RandomMachineOutcome ResolveOutcome(int roll)
        {
            if (roll < 0 || roll >= TotalWeight)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(roll),
                    roll,
                    $"RandomMachine roll must be in [0, {TotalWeight - 1}].");
            }

            if (roll < ManaWeight)
            {
                return RandomMachineOutcome.Mana;
            }

            if (roll < ManaWeight + QiWeight)
            {
                return RandomMachineOutcome.Qi;
            }

            return RandomMachineOutcome.Power;
        }

        public static ResourceSet CreateResourceGain(RandomMachineOutcome outcome)
        {
            switch (outcome)
            {
                case RandomMachineOutcome.Mana:
                    return new ResourceSet(mana: ResourceGainAmount, qi: 0, power: 0, gold: 0);
                case RandomMachineOutcome.Qi:
                    return new ResourceSet(mana: 0, qi: ResourceGainAmount, power: 0, gold: 0);
                case RandomMachineOutcome.Power:
                    return new ResourceSet(mana: 0, qi: 0, power: ResourceGainAmount, gold: 0);
                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unsupported RandomMachine outcome.");
            }
        }

        public static RandomMachineOutcome ResolveOutcomeFromResourceGain(ResourceSet gained)
        {
            if (gained == null)
            {
                return RandomMachineOutcome.None;
            }

            if (gained.Mana > 0 && gained.Qi == 0 && gained.Power == 0 && gained.Gold == 0)
            {
                return RandomMachineOutcome.Mana;
            }

            if (gained.Qi > 0 && gained.Mana == 0 && gained.Power == 0 && gained.Gold == 0)
            {
                return RandomMachineOutcome.Qi;
            }

            if (gained.Power > 0 && gained.Mana == 0 && gained.Qi == 0 && gained.Gold == 0)
            {
                return RandomMachineOutcome.Power;
            }

            return RandomMachineOutcome.None;
        }

        public static string ToOutcomeToken(RandomMachineOutcome outcome)
        {
            switch (outcome)
            {
                case RandomMachineOutcome.Mana:
                    return ManaOutcomeToken;
                case RandomMachineOutcome.Qi:
                    return QiOutcomeToken;
                case RandomMachineOutcome.Power:
                    return PowerOutcomeToken;
                default:
                    return string.Empty;
            }
        }

        public static bool TryParseOutcomeToken(string token, out RandomMachineOutcome outcome)
        {
            if (string.Equals(token, ManaOutcomeToken, StringComparison.OrdinalIgnoreCase))
            {
                outcome = RandomMachineOutcome.Mana;
                return true;
            }

            if (string.Equals(token, QiOutcomeToken, StringComparison.OrdinalIgnoreCase))
            {
                outcome = RandomMachineOutcome.Qi;
                return true;
            }

            if (string.Equals(token, PowerOutcomeToken, StringComparison.OrdinalIgnoreCase))
            {
                outcome = RandomMachineOutcome.Power;
                return true;
            }

            outcome = RandomMachineOutcome.None;
            return false;
        }

        public static bool IsOutcomeToken(string token)
        {
            return TryParseOutcomeToken(token, out _);
        }

        public static string GetWinAnimationStateName(RandomMachineOutcome outcome)
        {
            switch (outcome)
            {
                case RandomMachineOutcome.Mana:
                    return WinManaStateName;
                case RandomMachineOutcome.Qi:
                    return WinQiStateName;
                case RandomMachineOutcome.Power:
                    return WinPowerStateName;
                default:
                    return string.Empty;
            }
        }
    }
}
