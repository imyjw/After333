using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Presentation.Draft
{
    public interface IDraftOverlayHost
    {
        void SelectDraftCard(string cardId);

        void ReturnFromDraftOverlay();

        bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset cardAsset);
    }

    // Optional: a host that can ask the server for a new deck-building offer (CC-20261212-01).
    // Only the real DeckBuilding host implements it; tutorial and other hosts show no reroll button.
    public interface IDraftOfferRerollHost
    {
        void RerollDraftOffer();
    }
}
