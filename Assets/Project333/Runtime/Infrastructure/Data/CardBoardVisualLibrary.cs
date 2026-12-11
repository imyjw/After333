using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project333.Runtime.Infrastructure.Data
{
    // 2026-12-11 (CC-20261211-03): loads CardBoardVisualAsset by card id from Resources.
    // - LoadNow: blocking (edit mode, Owned Cards detail, the legacy BoardSprite/BoardAnimatorController API).
    // - RequestLoad / Preload: background loads for battle (own deck at battle start, an opponent card when
    //   it is revealed). A battle tile shows the still card picture until the request finishes.
    // Loaded visuals are kept while a scene that shows units is open and released when that scene unloads,
    // before Unity's unused-asset sweep of the next Single scene load, so the sheets are freed there.
    public static class CardBoardVisualLibrary
    {
        private static readonly Dictionary<string, CardBoardVisualAsset> Loaded = new Dictionary<string, CardBoardVisualAsset>(StringComparer.Ordinal);
        private static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, List<Action<CardBoardVisualAsset>>> Waiting =
            new Dictionary<string, List<Action<CardBoardVisualAsset>>>(StringComparer.Ordinal);
        private static readonly HashSet<string> ScenesWithUnits = new HashSet<string>(StringComparer.Ordinal)
        {
            "Battle_VSlice", "OwnedCards_VSlice", "Tutorial_VSlice"
        };

        public static int LoadedCount => Loaded.Count;
        public static int PendingCount => Waiting.Count;

        public static bool TryGetLoaded(string cardId, out CardBoardVisualAsset visual)
        {
            visual = null;
            if (string.IsNullOrWhiteSpace(cardId)) return false;
            if (Loaded.TryGetValue(cardId, out visual) && visual != null) return true;
            Loaded.Remove(cardId);
            visual = null;
            return false;
        }

        public static bool IsKnownMissing(string cardId) => !string.IsNullOrWhiteSpace(cardId) && Missing.Contains(cardId);

        public static bool IsPending(string cardId) => !string.IsNullOrWhiteSpace(cardId) && Waiting.ContainsKey(cardId);

        public static CardBoardVisualAsset LoadNow(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId) || Missing.Contains(cardId)) return null;
            if (TryGetLoaded(cardId, out var visual)) return visual;
            visual = Resources.Load<CardBoardVisualAsset>(CardBoardVisualAsset.ResourcePathFor(cardId));
            Remember(cardId, visual);
            return visual;
        }

        // onLoaded runs on the main thread with the visual (null when the card has none). Runs at once when
        // the visual is already loaded or known to be missing.
        public static void RequestLoad(string cardId, Action<CardBoardVisualAsset> onLoaded = null)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                onLoaded?.Invoke(null);
                return;
            }

            if (TryGetLoaded(cardId, out var loaded) || Missing.Contains(cardId))
            {
                onLoaded?.Invoke(loaded);
                return;
            }

            if (Waiting.TryGetValue(cardId, out var callbacks))
            {
                if (onLoaded != null) callbacks.Add(onLoaded);
                return;
            }

            callbacks = new List<Action<CardBoardVisualAsset>>();
            if (onLoaded != null) callbacks.Add(onLoaded);
            Waiting[cardId] = callbacks;
            var request = Resources.LoadAsync<CardBoardVisualAsset>(CardBoardVisualAsset.ResourcePathFor(cardId));
            if (request == null)
            {
                Complete(cardId, null);
                return;
            }

            if (request.isDone)
            {
                Complete(cardId, request.asset as CardBoardVisualAsset);
                return;
            }

            request.completed += _ => Complete(cardId, request.asset as CardBoardVisualAsset);
        }

        public static void Preload(IEnumerable<string> cardIds)
        {
            if (cardIds == null) return;
            foreach (var cardId in cardIds) RequestLoad(cardId);
        }

        // Editor/tests: drop what is known about a card after its visual asset changed.
        public static void Forget(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId)) return;
            Loaded.Remove(cardId);
            Missing.Remove(cardId);
        }

        public static void ReleaseAll()
        {
            Loaded.Clear();
            Missing.Clear();
        }

        public static void ResetForTests()
        {
            ReleaseAll();
            Waiting.Clear();
        }

        private static void Complete(string cardId, CardBoardVisualAsset visual)
        {
            Remember(cardId, visual);
            if (!Waiting.TryGetValue(cardId, out var callbacks)) return;
            Waiting.Remove(cardId);
            foreach (var callback in callbacks)
            {
                try { callback?.Invoke(visual); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        private static void Remember(string cardId, CardBoardVisualAsset visual)
        {
            if (visual != null) Loaded[cardId] = visual;
            else Missing.Add(cardId);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ResetForTests();
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private static void HandleSceneUnloaded(Scene scene)
        {
            // Pending requests keep their callbacks; a tile destroyed with the scene ignores its callback.
            if (ScenesWithUnits.Contains(scene.name)) ReleaseAll();
        }
    }
}
