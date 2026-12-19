using System.Collections;
using NUnit.Framework;
using Project333.Runtime.Presentation.Cards;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Project333.Tests.EditMode
{
    // CC-20261219-02: the owned-cards grid prefetches its next page with CardArtworkLibrary.PreloadAsync.
    public sealed class CardArtworkPreloadTests
    {
        [TearDown]
        public void ClearCache() => CardArtworkLibrary.ClearCacheForTests();

        [UnityTearDown]
        public IEnumerator ExitPlay()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator StartScreenWarmup_LoadsEveryCardInTheBackgroundOnce()
        {
            // CC-20261219-05: the start screen calls Begin; every card of cards.json ends up cached.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            CardArtworkLibrary.ClearCacheForTests();
            var ids = CardArtworkWarmup.ReadCardIds();
            Assert.That(ids.Count, Is.GreaterThan(100));
            CardArtworkWarmup.Begin();
            CardArtworkWarmup.Begin();
            Assert.That(Object.FindObjectsByType<CardArtworkWarmup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(1),
                "Repeated start-screen visits do not start a second warmup.");
            Assert.That(CardArtworkLibrary.IsResolved(ids[ids.Count - 1]), Is.False, "It does not block the caller.");
            var deadline = Time.realtimeSinceStartup + 60f;
            while (!CardArtworkWarmup.IsComplete && Time.realtimeSinceStartup < deadline) yield return PlayerLoopFrames.Next();
            Assert.That(CardArtworkWarmup.IsComplete, Is.True);
            Assert.That(CardArtworkWarmup.ProcessedCount, Is.EqualTo(ids.Count));
            foreach (var id in ids) Assert.That(CardArtworkLibrary.IsResolved(id), Is.True, id);
            yield return PlayerLoopFrames.Next();
            Assert.That(Object.FindObjectsByType<CardArtworkWarmup>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty, "The host removes itself.");
            CardArtworkWarmup.Begin();
            Assert.That(CardArtworkWarmup.IsRunning, Is.False, "Once per app session.");
        }

        [UnityTest]
        public IEnumerator PreloadCachesTheSameSpriteAsTheSynchronousLookup_AndToleratesMissingCards()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            CardArtworkLibrary.ClearCacheForTests();
            Assert.That(CardArtworkLibrary.IsResolved("Goblin"), Is.False);
            yield return CardArtworkLibrary.PreloadAsync("Goblin");
            Assert.That(CardArtworkLibrary.IsResolved("Goblin"), Is.True);
            Assert.That(CardArtworkLibrary.TryGetArtwork("Goblin", out var preloaded), Is.True);

            CardArtworkLibrary.ClearCacheForTests();
            Assert.That(CardArtworkLibrary.TryGetArtwork("Goblin", out var direct), Is.True);
            Assert.That(preloaded, Is.SameAs(direct), "Both paths hand out the same imported sprite.");

            yield return CardArtworkLibrary.PreloadAsync("no-such-card");
            Assert.That(CardArtworkLibrary.IsResolved("no-such-card"), Is.True, "Missing art is remembered, not retried.");
            Assert.That(CardArtworkLibrary.TryGetArtwork("no-such-card", out _), Is.False);
        }
    }
}
