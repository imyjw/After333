using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;

namespace Project333.Runtime.Presentation.Cards
{
    // CC-20261219-05 (user 2026-12-19): instead of a loading screen, every card's artwork loads in the background
    // once the start screen is up, one card after another with Resources.LoadAsync, while the player logs in or
    // looks at the menu. CardArtworkLibrary keeps them, so the owned-cards grid, deck building, the hand and card
    // packs find them ready. Screens that need a card earlier still load it synchronously; nothing waits on this.
    public sealed class CardArtworkWarmup : MonoBehaviour
    {
        private const string CardsResourcePath = "Project333/Data/cards";
        private static CardArtworkWarmup s_instance;

        public static bool IsRunning => s_instance != null;
        public static bool IsComplete { get; private set; }
        public static int TotalCount { get; private set; }
        public static int ProcessedCount { get; private set; }

        // Safe to call on every start-screen visit: it runs once per app session.
        public static void Begin()
        {
            if (!UnityEngine.Application.isPlaying || IsComplete || s_instance != null) return;
            var host = new GameObject(nameof(CardArtworkWarmup));
            host.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(host);
            s_instance = host.AddComponent<CardArtworkWarmup>();
        }

        public static IReadOnlyList<string> ReadCardIds()
        {
            var ids = new List<string>();
            var source = Resources.Load<TextAsset>(CardsResourcePath);
            if (source == null) return ids;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var card in JsonCardDefinitionDatabase.FromJson(source.text).Cards)
                if (card != null && !string.IsNullOrWhiteSpace(card.Id) && seen.Add(card.Id)) ids.Add(card.Id);
            return ids;
        }

        private IEnumerator Start()
        {
            var ids = ReadCardIds();
            TotalCount = ids.Count;
            ProcessedCount = 0;
            foreach (var id in ids)
            {
                yield return CardArtworkLibrary.PreloadAsync(id);
                ProcessedCount++;
            }

            IsComplete = true;
            s_instance = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(s_instance, this)) s_instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForDomainReloadOff()
        {
            s_instance = null;
            IsComplete = false;
            TotalCount = 0;
            ProcessedCount = 0;
        }
    }
}
