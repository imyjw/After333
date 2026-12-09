using System.Text;
using System.Text.Json;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.AiTrainer;

internal sealed record PlayerDraftDeck(int Wins, double Weight, IReadOnlyList<string> CardIds);

/// <summary>
/// Provides real-probability 3-choice simulated After333 draft decks (exact DraftRarityWeights 66/20/10/4%)
/// and validated, deduplicated, win-weighted anonymized real player completed 33-card draft decks.
/// Strictly rejects non-draft or deleted cards (e.g. RobotFusion) against live cards.json.
/// </summary>
internal sealed class DraftDeckPool
{
    private static readonly (CardRarity Rarity, int Weight)[] NonLegendaryWeights =
    {
        (CardRarity.Common, DraftRarityWeights.Common),
        (CardRarity.Uncommon, DraftRarityWeights.Uncommon),
        (CardRarity.Rare, DraftRarityWeights.Rare),
        (CardRarity.Unique, DraftRarityWeights.Unique)
    };

    private static readonly HashSet<string> HighValueCrossCivSpells = new(StringComparer.Ordinal)
    {
        "TimedBomb", "WhitePhosphorusGrenade", "BiochemicalBomb", "FireSpear", "Firewall",
        "RPG", "CryoGrenade", "Gu", "HuanShu", "AcupointSeal", "Earthquake", "Meteor",
        "firebolt", "FormlessPoision", "EMP", "SummonTrap", "ReboundingQi"
    };

    private static readonly HashSet<string> HighValueDrawOrEconomy = new(StringComparer.Ordinal)
    {
        "FlyingEye", "FlyingEyes", "ScoutDrone", "GoldMiner", "MerchantCaravan",
        "ManaStone", "ManaStoneBundle", "RandomMachine", "RandomBox", "ManaPond", "PowerPlant",
        "JarOfGreed", "MurimGrandStrategist", "Inn"
    };

    private readonly List<JsonCardDefinitionRecord> _legendaries;
    private readonly List<JsonCardDefinitionRecord> _nonLegendaries;
    private readonly Dictionary<CardRarity, List<JsonCardDefinitionRecord>> _nonLegendariesByRarity;
    private readonly List<PlayerDraftDeck> _playerDecks;
    private readonly double[] _cumulativePlayerWeights;
    private readonly double _totalPlayerWeight;

    public int ValidatedPlayerDeckCount => _playerDecks.Count;
    public int SkippedPlayerDeckCount { get; }
    public bool HasPlayerDecks => _playerDecks.Count > 0;
    public IReadOnlyList<PlayerDraftDeck> PlayerDecks => _playerDecks;

    public DraftDeckPool(JsonCardDefinitionDatabase database, string? playerDecksJsonPath)
    {
        var cardsById = new Dictionary<string, JsonCardDefinitionRecord>(StringComparer.OrdinalIgnoreCase);
        _legendaries = new List<JsonCardDefinitionRecord>();
        _nonLegendaries = new List<JsonCardDefinitionRecord>();
        _nonLegendariesByRarity = new Dictionary<CardRarity, List<JsonCardDefinitionRecord>>
        {
            [CardRarity.Common] = new(),
            [CardRarity.Uncommon] = new(),
            [CardRarity.Rare] = new(),
            [CardRarity.Unique] = new()
        };

        foreach (var card in database.Cards ?? new List<JsonCardDefinitionRecord>())
        {
            if (card == null || string.IsNullOrWhiteSpace(card.Id)) continue;
            if (string.Equals(card.Id, "Master", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(card.Id, "RobotFusion", StringComparison.OrdinalIgnoreCase)) continue;
            if (!cardsById.ContainsKey(card.Id)) cardsById[card.Id] = card;
            if (!card.IncludeInDraft) continue;
            if (card.Rarity == CardRarity.Legendary)
                _legendaries.Add(card);
            else
            {
                _nonLegendaries.Add(card);
                if (_nonLegendariesByRarity.TryGetValue(card.Rarity, out var bucket))
                    bucket.Add(card);
            }
        }

        _playerDecks = new List<PlayerDraftDeck>();
        var skipped = 0;
        if (!string.IsNullOrWhiteSpace(playerDecksJsonPath) && File.Exists(playerDecksJsonPath))
        {
            var dedup = new Dictionary<string, (int Wins, List<string> Cards)>(StringComparer.Ordinal);
            using var doc = JsonDocument.Parse(File.ReadAllText(playerDecksJsonPath, Encoding.UTF8));
            if (doc.RootElement.TryGetProperty("decks", out var decksElem) && decksElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var entry in decksElem.EnumerateArray())
                {
                    var wins = entry.TryGetProperty("wins", out var wEl) && wEl.TryGetInt32(out var w) ? w : 0;
                    if (!entry.TryGetProperty("cardIds", out var cardsEl) || cardsEl.ValueKind != JsonValueKind.Array)
                    {
                        skipped++;
                        continue;
                    }

                    var normalized = new List<string>(33);
                    var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                    var legCount = 0;
                    var valid = true;
                    foreach (var cidEl in cardsEl.EnumerateArray())
                    {
                        var rawId = cidEl.GetString()?.Trim();
                        if (string.IsNullOrEmpty(rawId) ||
                            string.Equals(rawId, "RobotFusion", StringComparison.OrdinalIgnoreCase) ||
                            !cardsById.TryGetValue(rawId, out var def) ||
                            !def.IncludeInDraft)
                        {
                            valid = false;
                            break;
                        }
                        if (def.Rarity == CardRarity.Legendary)
                        {
                            if (++legCount > 1) { valid = false; break; }
                        }
                        else
                        {
                            var nextCount = counts.TryGetValue(def.Id, out var cur) ? cur + 1 : 1;
                            if (nextCount > 3) { valid = false; break; }
                            counts[def.Id] = nextCount;
                        }
                        normalized.Add(def.Id);
                    }

                    if (!valid || normalized.Count != 33)
                    {
                        skipped++;
                        continue;
                    }

                    var sigList = new List<string>(normalized);
                    sigList.Sort(StringComparer.Ordinal);
                    var sig = string.Join("|", sigList);
                    if (!dedup.TryGetValue(sig, out var existing) || wins > existing.Wins)
                    {
                        dedup[sig] = (wins, normalized);
                    }
                }
            }

            foreach (var kv in dedup.Values.OrderByDescending(v => v.Wins))
            {
                var weight = 1.0 + Math.Max(0, kv.Wins) / 10.0;
                _playerDecks.Add(new PlayerDraftDeck(kv.Wins, weight, kv.Cards));
            }
        }

        SkippedPlayerDeckCount = skipped;
        _cumulativePlayerWeights = new double[_playerDecks.Count];
        double acc = 0;
        for (var i = 0; i < _playerDecks.Count; i++)
        {
            acc += _playerDecks[i].Weight;
            _cumulativePlayerWeights[i] = acc;
        }
        _totalPlayerWeight = acc;
    }

    public IReadOnlyList<string> SamplePlayerDeck(Random rng)
    {
        if (_playerDecks.Count == 0)
            throw new InvalidOperationException("No validated player draft decks loaded.");
        var target = rng.NextDouble() * _totalPlayerWeight;
        for (var i = 0; i < _cumulativePlayerWeights.Length; i++)
        {
            if (target <= _cumulativePlayerWeights[i]) return _playerDecks[i].CardIds;
        }
        return _playerDecks[^1].CardIds;
    }

    /// <summary>
    /// Builds a legal 33-card After333 draft deck using exact server DraftRarityWeights (66/20/10/4%)
    /// and 3-distinct-card offers. Alternates 50/50 between focused civilization drafters and
    /// multi-civilization goodstuff value drafters (mirroring real 33-win human player decks).
    /// </summary>
    public IReadOnlyList<string> BuildSimulatedDraftDeck(int legendaryIndex, Random rng, out string deckLabel)
    {
        var picked = new List<string>(33);
        var leg = _legendaries[Math.Abs(legendaryIndex) % _legendaries.Count];
        picked.Add(leg.Id);

        var civs = new[] { CardAffiliation.Fantasy, CardAffiliation.Murim, CardAffiliation.ScienceCivilization };
        var primaryCiv = leg.Affiliation != CardAffiliation.Neutral ? leg.Affiliation : civs[rng.Next(civs.Length)];
        var secondaryCiv = civs[(Array.IndexOf(civs, primaryCiv) + 1 + rng.Next(2)) % civs.Length];
        var multiCivGoodstuff = (rng.Next(2) == 1);

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var producerCount = 0;
        var spellCount = 0;
        var lowCurveCount = 0;
        var offerBuf = new List<JsonCardDefinitionRecord>(3);

        for (var slot = 0; slot < 32; slot++)
        {
            offerBuf.Clear();
            var guard = 0;
            while (offerBuf.Count < 3 && ++guard < 60)
            {
                var rarity = ChooseWeightedRarity(rng);
                if (!_nonLegendariesByRarity.TryGetValue(rarity, out var bucket) || bucket.Count == 0)
                    bucket = _nonLegendaries;
                var cand = bucket[rng.Next(bucket.Count)];
                if (counts.TryGetValue(cand.Id, out var curCount) && curCount >= 3) continue;
                var dup = false;
                for (var k = 0; k < offerBuf.Count; k++)
                {
                    if (string.Equals(offerBuf[k].Id, cand.Id, StringComparison.Ordinal)) { dup = true; break; }
                }
                if (!dup) offerBuf.Add(cand);
            }

            if (offerBuf.Count == 0)
            {
                var fallback = _nonLegendaries.First(c => !counts.TryGetValue(c.Id, out var cnt) || cnt < 3);
                offerBuf.Add(fallback);
            }

            JsonCardDefinitionRecord best = offerBuf[0];
            var bestScore = int.MinValue;
            for (var i = 0; i < offerBuf.Count; i++)
            {
                var cand = offerBuf[i];
                var sc = ScoreDraftCandidate(cand, primaryCiv, secondaryCiv, multiCivGoodstuff, producerCount, spellCount, lowCurveCount, rng);
                if (sc > bestScore)
                {
                    bestScore = sc;
                    best = cand;
                }
            }

            picked.Add(best.Id);
            counts[best.Id] = counts.TryGetValue(best.Id, out var c) ? c + 1 : 1;
            var bestGain = (best.TurnStartResourceGain?.Mana ?? 0) + (best.TurnStartResourceGain?.Qi ?? 0) +
                           (best.TurnStartResourceGain?.Power ?? 0) + (best.TurnStartResourceGain?.Gold ?? 0);
            if (bestGain > 0) producerCount++;
            if (best.DefinitionType != JsonCardDefinitionKind.Unit && best.DefinitionType != JsonCardDefinitionKind.Building) spellCount++;
            var bestCost = (best.Cost?.Mana ?? 0) + (best.Cost?.Qi ?? 0) + (best.Cost?.Power ?? 0) + (best.Cost?.Gold ?? 0);
            if (bestCost <= 4) lowCurveCount++;
        }

        deckLabel = $"{(multiCivGoodstuff ? "goodstuff" : "focused")}-{primaryCiv}-{leg.Id}";
        return picked;
    }

    private static int ScoreDraftCandidate(
        JsonCardDefinitionRecord cand,
        CardAffiliation primaryCiv,
        CardAffiliation secondaryCiv,
        bool multiCivGoodstuff,
        int producerCount,
        int spellCount,
        int lowCurveCount,
        Random rng)
    {
        var sc = 0;
        if (multiCivGoodstuff)
        {
            // Real 33-win player draft style: strong cross-civ spells, draw/ramp engines, and solid units.
            if (cand.Affiliation == primaryCiv) sc += 14;
            else if (cand.Affiliation == CardAffiliation.Neutral) sc += 12;
            else sc += 6;

            if (HighValueCrossCivSpells.Contains(cand.Id) && spellCount < 14) sc += 24;
            if (HighValueDrawOrEconomy.Contains(cand.Id)) sc += 22;
            if (cand.Rarity == CardRarity.Unique) sc += 12;
            else if (cand.Rarity == CardRarity.Rare) sc += 8;
        }
        else
        {
            // Focused civilization-aligned draft style.
            if (cand.Affiliation == primaryCiv) sc += 32;
            else if (cand.Affiliation == CardAffiliation.Neutral) sc += 18;
            else if (cand.Affiliation == secondaryCiv) sc += 8;

            if (HighValueDrawOrEconomy.Contains(cand.Id)) sc += 10;
            if (cand.Rarity == CardRarity.Unique) sc += 8;
            else if (cand.Rarity == CardRarity.Rare) sc += 5;
        }

        var totalCost = (cand.Cost?.Mana ?? 0) + (cand.Cost?.Qi ?? 0) + (cand.Cost?.Power ?? 0) + (cand.Cost?.Gold ?? 0);
        if (totalCost <= 4) sc += (lowCurveCount < 14 ? 12 : 5);
        else if (totalCost <= 6) sc += 6;
        else if (totalCost >= 9) sc -= 4;

        var gain = (cand.TurnStartResourceGain?.Mana ?? 0) + (cand.TurnStartResourceGain?.Qi ?? 0) +
                   (cand.TurnStartResourceGain?.Power ?? 0) + (cand.TurnStartResourceGain?.Gold ?? 0);
        if (gain > 0 && producerCount < 6) sc += 15;

        // Slight preference for units if deck is getting spell-heavy so drafted decks stay playable.
        if (cand.DefinitionType == JsonCardDefinitionKind.Unit && spellCount >= 12) sc += 12;

        sc += rng.Next(10);
        return sc;
    }

    private static CardRarity ChooseWeightedRarity(Random rng)
    {
        var roll = rng.Next(DraftRarityWeights.Common + DraftRarityWeights.Uncommon +
                            DraftRarityWeights.Rare + DraftRarityWeights.Unique);
        var acc = 0;
        for (var i = 0; i < NonLegendaryWeights.Length; i++)
        {
            acc += NonLegendaryWeights[i].Weight;
            if (roll < acc) return NonLegendaryWeights[i].Rarity;
        }
        return CardRarity.Common;
    }
}
