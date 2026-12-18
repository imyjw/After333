using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Project333.Tests.EditMode
{
    // CC-20261218-08: 60 fps by default with a 30/60 setting; mulligan cards open the long-press preview.
    public sealed class FrameRateAndMulliganPreviewTests
    {
        private int _savedRate;
        private int _savedTarget;

        [SetUp]
        public void SetUp()
        {
            _savedRate = After333DisplaySettings.FrameRate;
            _savedTarget = UnityEngine.Application.targetFrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            After333DisplaySettings.SetFrameRate(_savedRate);
            UnityEngine.Application.targetFrameRate = _savedTarget;
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void FrameRate_DefaultsTo60_AndTheSettingAppliesAndSaves()
        {
            PlayerPrefs.DeleteKey(After333DisplaySettings.FrameRateKey);
            After333DisplaySettings.Load();
            Assert.That(After333DisplaySettings.FrameRate, Is.EqualTo(60), "60 fps by default.");

            After333DisplaySettings.SetFrameRate(30);
            Assert.That(After333DisplaySettings.FrameRate, Is.EqualTo(30));
            Assert.That(PlayerPrefs.GetInt(After333DisplaySettings.FrameRateKey), Is.EqualTo(30));
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(30), "Applies in the Editor as in built apps.");
            After333DisplaySettings.SetFrameRate(60);
            Assert.That(After333DisplaySettings.FrameRate, Is.EqualTo(60));
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(60));

            Assert.That(After333DisplaySettings.Normalize(45), Is.EqualTo(60));
            Assert.That(After333DisplaySettings.Normalize(-1), Is.EqualTo(30), "Only 30 and 60 exist.");
        }

        [UnityTest]
        public IEnumerator MulliganCards_OpenTheLongPressPreviewForTheirOwnCard()
        {
            BattleMulliganDesignTestScene.Load();
            yield return new EnterPlayMode();
            var fixture = BattleMulliganDesignTestScene.Current();
            var state = BattleMulliganDesignTestScene.State("Goblin", "SkeletonArcher", "ManaPond", "Goblin", "ManaPond");
            fixture.Presenter.Present(state);
            yield return null;

            var cards = fixture.ActiveCards;
            Assert.That(cards.Length, Is.EqualTo(5));
            foreach (var card in cards)
                Assert.That(card.GetComponent<CardHoldPreview>(), Is.Not.Null, card.name);
            Assert.That(fixture.Presenter.ResolveHoldPreviewIdentity(1), Is.EqualTo("SkeletonArcher|1"));
            Assert.That(fixture.Presenter.ResolveHoldPreviewIdentity(7), Is.Null, "No card, no preview.");

            var owner = cards[1].GetComponent<CardHoldPreview>();
            typeof(BattleMulliganOverlayPresenter).GetMethod("ShowCardHoldPreview", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(fixture.Presenter, new object[] { owner, 1 });
            Assert.That(DeckCardPreviewOverlay.IsVisibleFor(owner), Is.True);
            DeckCardPreviewOverlay.HideFor(owner);
            Assert.That(fixture.Presenter.SelectedCardCount, Is.Zero, "Opening the preview does not mark the card for replacement.");
        }
    }
}
