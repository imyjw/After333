using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261219-08: opponent intent phase 1 (server-AI telegraph).
    public sealed class OpponentIntentTelegraphTests
    {
        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [Test]
        public void Classify_FollowsTheUserDecisions()
        {
            BattleEventDto E(BattleEventType type, PlayerId source, bool sourceTile = false, bool targetTile = false) => new BattleEventDto
            {
                EventType = type, SourceOwnerId = source,
                SourceCoord = sourceTile ? new TileCoordDto { Column = 1, Row = 0 } : null,
                TargetCoord = targetTile ? new TileCoordDto { Column = 2, Row = 0 } : null
            };
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.CardPlayed, PlayerId.AI, targetTile: true)), Is.EqualTo(OpponentTelegraphKind.LiftOnly),
                "A summon only lifts its card back; the placement tile is not marked (user 2026-12-19).");
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.SpellCast, PlayerId.AI, targetTile: true)), Is.EqualTo(OpponentTelegraphKind.Target),
                "A targeted (or area) spell points at the chosen tile only (decision 2).");
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.SpellCast, PlayerId.AI)), Is.EqualTo(OpponentTelegraphKind.LiftOnly));
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.TrapInstalled, PlayerId.AI, targetTile: true)), Is.EqualTo(OpponentTelegraphKind.LiftOnly),
                "A hidden trap never shows a tile.");
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.AttackStarted, PlayerId.AI, true, true)), Is.EqualTo(OpponentTelegraphKind.Attack));
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.SpellCast, PlayerId.Player, targetTile: true)), Is.EqualTo(OpponentTelegraphKind.None),
                "Own actions are never telegraphed.");
            Assert.That(OpponentTelegraphRules.Classify(E(BattleEventType.TrapTriggered, PlayerId.AI)), Is.EqualTo(OpponentTelegraphKind.None));
            Assert.That(AiActionTiming.CalculateTelegraphSeconds(true, false, true), Is.EqualTo(0.35).Within(1e-9));
            Assert.That(AiActionTiming.CalculateTelegraphSeconds(false, true, true), Is.EqualTo(0.6).Within(1e-9));
            Assert.That(AiActionTiming.CalculateTelegraphSeconds(false, true, false), Is.EqualTo(0.25).Within(1e-9));
        }

        [UnityTest]
        public IEnumerator OpponentCardBackLiftsTowardTheBoardAndSettlesBack()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var host = new GameObject("OpponentHandIntentFixture", typeof(RectTransform));
            try
            {
                var hand = host.AddComponent<OpponentHandPresenter>();
                hand.PresentCount(5);
                yield return PlayerLoopFrames.Next(2);
                var backs = (Image[])typeof(OpponentHandPresenter).GetField("_cardBackImages", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hand);
                var rest = backs[2].rectTransform.anchoredPosition;
                var restScale = backs[2].rectTransform.localScale.x;

                Assert.That(hand.BeginIntentLift(2), Is.EqualTo(2));
                yield return WaitSeconds(0.3f);
                var lifted = backs[2].rectTransform;
                Assert.That(hand.LiftProgress, Is.EqualTo(1f));
                Assert.That(lifted.anchoredPosition.y, Is.LessThan(rest.y - 10f), "Moves down toward the board (the hand sits at the top).");
                Assert.That(lifted.localScale.x, Is.GreaterThan(restScale));
                Assert.That(lifted.GetSiblingIndex(), Is.EqualTo(lifted.parent.childCount - 1), "Drawn over its neighbours.");
                Assert.That(hand.TryGetCardBackScreenPosition(2, out _), Is.True);

                hand.EndIntentLift();
                yield return WaitSeconds(0.3f);
                Assert.That(hand.LiftProgress, Is.Zero);
                Assert.That(Vector2.Distance(backs[2].rectTransform.anchoredPosition, rest), Is.LessThan(0.5f));
                Assert.That(hand.BeginIntentLift(9), Is.EqualTo(4), "A slot past the backs on screen lifts the last one.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return PlayerLoopFrames.Next();
        }
    }
}
