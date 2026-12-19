using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Project333.Runtime.Presentation.Cards
{
    public static class CardArtworkLibrary
    {
        private const string ResourceFolder = "Project333/CardArtwork";

        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly HashSet<string> MissingCardIds = new HashSet<string>(StringComparer.Ordinal);

        public static bool TryGetArtwork(string cardId, out Sprite artwork)
        {
            artwork = null;

            if (string.IsNullOrWhiteSpace(cardId))
            {
                return false;
            }

            if (SpriteCache.TryGetValue(cardId, out artwork))
            {
                return artwork != null;
            }

            if (MissingCardIds.Contains(cardId))
            {
                return false;
            }

            artwork = LoadArtwork(cardId);
            if (artwork == null)
            {
                MissingCardIds.Add(cardId);
                return false;
            }

            SpriteCache[cardId] = artwork;
            return true;
        }

        // Number of card artworks resolved so far (loaded or known missing). Lets screens and tests check lazy loading.
        public static int ResolvedArtworkCount => SpriteCache.Count + MissingCardIds.Count;

        public static bool IsResolved(string cardId) =>
            !string.IsNullOrWhiteSpace(cardId) && (SpriteCache.ContainsKey(cardId) || MissingCardIds.Contains(cardId));

        // Loads one card's artwork with Resources.LoadAsync so the texture is read off the main thread, then caches
        // it like TryGetArtwork (CardArtworkWarmup loads every card this way from the start screen, CC-20261219-05).
        // Aliases and texture-only imports fall back to the normal synchronous lookup once the request ends.
        public static IEnumerator PreloadAsync(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId) || IsResolved(cardId)) yield break;
            var request = Resources.LoadAsync<Sprite>($"{ResourceFolder}/{cardId}");
            yield return request;
            if (IsResolved(cardId)) yield break; // A synchronous lookup won while the request ran.
            if (request.asset is Sprite sprite && sprite != null)
            {
                SpriteCache[cardId] = sprite;
                yield break;
            }

            TryGetArtwork(cardId, out _);
        }

        public static void ClearCacheForTests()
        {
            SpriteCache.Clear();
            MissingCardIds.Clear();
        }

        private static Sprite LoadArtwork(string cardId)
        {
            var resourcePath = $"{ResourceFolder}/{cardId}";
            var artwork = LoadArtworkAtPath(resourcePath, cardId);
            if (artwork != null)
            {
                return artwork;
            }

            // Keep the dedicated portrait first; share the existing Orc portrait
            // only while the user has not supplied an OrcChieftain image.
            if (string.Equals(cardId, "OrcChieftain", StringComparison.Ordinal))
                return LoadArtworkAtPath($"{ResourceFolder}/OrcWarrior", cardId);

            // Reuse Skeleton only until the user supplies a dedicated archer portrait.
            if (string.Equals(cardId, "SkeletonArcher", StringComparison.Ordinal))
                return LoadArtworkAtPath($"{ResourceFolder}/Skeleton", cardId);

            // Combat-log hidden cards prefer OpponentCardBack2 and fall back to the older back.
            if (string.Equals(cardId, "OpponentCardBack2", StringComparison.Ordinal))
                return LoadArtworkAtPath($"{ResourceFolder}/OpponentCardBack", cardId);

            // Use the canonical identifier; dedicated art wins.
            if (string.Equals(cardId, "ElfElder", StringComparison.Ordinal))
                return LoadArtworkAtPath($"{ResourceFolder}/ElfLongbowScout", cardId);

            var displayCaseCardId = ToDisplayCaseCardId(cardId);
            if (!string.Equals(displayCaseCardId, cardId, StringComparison.Ordinal))
            {
                return LoadArtworkAtPath($"{ResourceFolder}/{displayCaseCardId}", cardId);
            }

            return null;
        }

        private static Sprite LoadArtworkAtPath(string resourcePath, string cardId)
        {
            var importedSprite = Resources.Load<Sprite>(resourcePath);
            if (importedSprite != null)
            {
                return importedSprite;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.name = $"{cardId}_ArtworkSprite";
            return sprite;
        }

        private static string ToDisplayCaseCardId(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                return string.Empty;
            }

            return char.ToUpperInvariant(cardId[0]) + cardId.Substring(1);
        }
    }
}
