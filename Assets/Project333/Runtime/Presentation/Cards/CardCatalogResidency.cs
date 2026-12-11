using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;

namespace Project333.Runtime.Presentation.Cards
{
    // 2026-12-11 (CC-20261211-02): every card asset holds its board sprite and animator, so any scene that
    // references the card catalog (Draft, Deck Building, Owned Cards, Battle, Tutorial) loads all unit and
    // building animation sheets (~330 textures). The start screen and shop do not reference it, so Unity's
    // unused-asset cleanup dropped the whole set there and every later entry loaded it again (seconds each
    // time). Keeping a static reference keeps a catalog resident after its first load. Peak memory does
    // not grow: a battle already loads the full catalog.
    public static class CardCatalogResidency
    {
        private static readonly List<CardDefinitionCatalogAsset> RetainedCatalogs = new List<CardDefinitionCatalogAsset>();

        public static int RetainedCount => RetainedCatalogs.Count;

        public static bool IsRetained(CardDefinitionCatalogAsset catalog) =>
            catalog != null && RetainedCatalogs.Contains(catalog);

        public static void Retain(CardDefinitionCatalogAsset catalog)
        {
            if (catalog == null || RetainedCatalogs.Contains(catalog)) return;
            RetainedCatalogs.Add(catalog);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForDomainReloadOff() => RetainedCatalogs.Clear();
    }
}
