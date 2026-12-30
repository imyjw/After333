using System;
using System.Collections.Generic;

namespace Project333.Runtime.Application.Tutorial
{
    // Only the two choices are variable. Keep the lobby order distinct from draw order.
    public static class IntroTutorialDeck
    {
        public static readonly IReadOnlyList<string> LegendaryOffer =
            Array.AsReadOnly(new[] { "BlueDragon", "RedDragon", "Nuclear" });
        public static readonly IReadOnlyList<string> SecondOffer =
            Array.AsReadOnly(new[] { "Goblin", "ManaWeaver", "SkeletonArcher" });

        // The first five are the opening hand, followed by the mulligan and three normal draws.
        private static readonly string[] Opening =
        {
            "ManaWeaver", "Goblin", "ManaPond", "SkyBattleship", "GaebangChief",
            "SkeletonArcher", "ManaShield", "PlasmaShield", "firebolt"
        };

        // Each filler appears twice. Even with a matching opening card this stays within three copies.
        private static readonly string[] Fillers =
        {
            "PowerPlant", "Golem", "RPG", "ManaCannon", "ElfLongbowScout", "GaebangBranch",
            "A-301", "OrcBerserker", "ManaShield", "PlasmaShield", "ManaPond"
        };

        internal static IReadOnlyList<string> Complete(string legendary, string second)
        {
            var deck = new List<string>(33) { legendary, second };
            deck.AddRange(Opening);
            deck.AddRange(Fillers);
            deck.AddRange(Fillers);
            return deck.AsReadOnly();
        }

        internal static IReadOnlyList<string> InDrawOrder(IReadOnlyList<string> deck, bool opponent)
        {
            var cards = new List<string>(deck);
            // Leave the chosen cards in the deck without disturbing the guaranteed lesson draws.
            cards.RemoveRange(0, 2);
            cards.Add(deck[0]);
            cards.Add(deck[1]);
            if (opponent)
            {
                // Goblin already occupies slot 2. Put RPG in slot 1 without changing the deck.
                var index = cards.IndexOf("RPG");
                cards[index] = cards[0];
                cards[0] = "RPG";
            }
            cards.Reverse(); // DeckState draws from the end.
            return cards;
        }
    }
}
