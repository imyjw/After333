using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.PvpServer.BattleSessions;

public sealed class PveAiDeckCatalog
{
    public const int MinimumDeckCount = 10;
    public const int RequiredDeckCount = MinimumDeckCount;
    public const int CardsPerDeck = 33;
    public const int MaxLegendaryCardsPerDeck = 1;
    public const string FileName = "pve_ai_decks.json";

    // 2026-12-07 사용자 결정: 희귀도별 장수 고정 규칙(전설1/유니크5/레어9/언커먼11/커먼7) 폐지.
    // 33장, 전설 최대 1장, 같은 비전설 최대 3장, includeInDraft 카드만 사용하는 덱 규칙은 유지한다.
    private static readonly Lazy<PveAiDeckCatalog> Cached = new(() =>
        FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", FileName)),
            PrototypeCardDefinitions.LoadCardDefinitionDatabase()));
    private readonly IReadOnlyList<PveAiDeck> _decks;

    private PveAiDeckCatalog(List<PveAiDeck> decks) => _decks = decks.AsReadOnly();
    public static PveAiDeckCatalog Default => Cached.Value;
    public IReadOnlyList<PveAiDeck> Decks => _decks;

    public PveAiDeck SelectDeck(Func<int, int>? selectIndex = null)
    {
        var index = selectIndex == null ? RandomNumberGenerator.GetInt32(_decks.Count) : selectIndex(_decks.Count);
        if (index < 0 || index >= _decks.Count)
            throw new InvalidOperationException("PvE AI deck selector returned an invalid index.");
        return _decks[index];
    }

    public static PveAiDeckCatalog FromJson(string json, JsonCardDefinitionDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        var input = JsonSerializer.Deserialize<CatalogInput>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw Invalid("The catalog is empty.");
        if (input.SchemaVersion != 1)
            throw Invalid("schemaVersion must be 1.");
        if (input.Decks == null || input.Decks.Count < MinimumDeckCount)
            throw Invalid($"At least {MinimumDeckCount} fixed decks are required.");

        var cards = database.Cards.ToDictionary(card => card.Id, StringComparer.OrdinalIgnoreCase);
        var deckIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var compositions = new HashSet<string>(StringComparer.Ordinal);
        var decks = new List<PveAiDeck>();
        foreach (var deck in input.Decks)
        {
            if (deck == null || string.IsNullOrWhiteSpace(deck.Id) || !deckIds.Add(deck.Id.Trim()))
                throw Invalid("Every deck needs a unique non-empty id.");
            if (deck.Cards == null || deck.Cards.Count == 0)
                throw Invalid($"{deck.Id}: cards must not be empty.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var legendaryCount = 0;
            var expanded = new List<string>(CardsPerDeck);
            foreach (var entry in deck.Cards)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.CardId) ||
                    !cards.TryGetValue(entry.CardId.Trim(), out var card))
                    throw Invalid($"{deck.Id}: unknown or empty cardId '{entry?.CardId}'.");
                if (!card.IncludeInDraft)
                    throw Invalid($"{deck.Id}: {card.Id} has includeInDraft=false.");
                if (!seen.Add(card.Id))
                    throw Invalid($"{deck.Id}: {card.Id} appears in multiple entries; use a single count.");
                var limit = card.Rarity == CardRarity.Legendary ? 1 : 3;
                if (entry.Count < 1 || entry.Count > limit)
                    throw Invalid($"{deck.Id}: {card.Id} count must be between 1 and {limit}.");
                if (card.Rarity == CardRarity.Legendary)
                    legendaryCount += entry.Count;
                expanded.AddRange(Enumerable.Repeat(card.Id, entry.Count));
            }

            if (legendaryCount > MaxLegendaryCardsPerDeck)
                throw Invalid($"{deck.Id}: at most {MaxLegendaryCardsPerDeck} Legendary card is allowed, found {legendaryCount}.");
            if (expanded.Count != CardsPerDeck)
                throw Invalid($"{deck.Id}: exactly {CardsPerDeck} cards are required.");

            var signature = JsonSerializer.Serialize(expanded.OrderBy(id => id, StringComparer.Ordinal).ToArray());
            if (!compositions.Add(signature))
                throw Invalid($"{deck.Id}: another deck has the same card composition.");
            decks.Add(new PveAiDeck(deck.Id.Trim(), expanded));
        }
        return new PveAiDeckCatalog(decks);
    }

    private static InvalidOperationException Invalid(string message) =>
        new($"Invalid {FileName}: {message}");

    public sealed class CatalogInput
    {
        public int SchemaVersion { get; set; }
        public List<DeckInput>? Decks { get; set; }
    }

    public sealed class DeckInput
    {
        public string? Id { get; set; }
        public List<CardInput>? Cards { get; set; }
    }

    public sealed class CardInput
    {
        public string? CardId { get; set; }
        public int Count { get; set; }
    }
}

public sealed class PveAiDeck
{
    internal PveAiDeck(string id, IEnumerable<string> cardIds)
    {
        Id = id;
        CardIds = Array.AsReadOnly(cardIds.ToArray());
    }

    public string Id { get; }
    public IReadOnlyList<string> CardIds { get; }
}
