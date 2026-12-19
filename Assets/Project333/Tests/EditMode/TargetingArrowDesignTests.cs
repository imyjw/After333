using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261219-09: the targeting arrow is one smooth arched band with an outlined head and a target reticle.
    public sealed class TargetingArrowDesignTests
    {
        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator Arrow_IsAContinuousBand_WithReticleOnlyOnALegalTarget()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var host = new GameObject("ArrowDesignFixture");
            try
            {
                var arrow = host.AddComponent<DragAttackArrowView>();
                var from = new Vector2(Screen.width * .2f, Screen.height * .3f);
                var to = new Vector2(Screen.width * .75f, Screen.height * .55f);
                arrow.ShowOrUpdateFromScreen(from, to, false);
                yield return WaitSeconds(.25f); // Past the 0.12 s reveal.

                var bands = arrow.GetComponentsInChildren<ArrowRibbonGraphic>(true);
                Assert.That(bands.Select(b => b.name), Is.EquivalentTo(new[] { "ShadowBand", "OutlineBand", "BodyBand", "FlowingCore" }));
                Assert.That(bands.All(b => b.enabled && !b.raycastTarget), Is.True);
                var body = bands.Single(b => b.name == "BodyBand");
                var helper = new VertexHelper();
                typeof(ArrowRibbonGraphic).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null)
                    .Invoke(body, new object[] { helper });
                Assert.That(helper.currentVertCount, Is.EqualTo(ArrowRibbonGraphic.SampleCount * 2), "One continuous strip, not scattered pieces.");
                helper.Dispose();

                Assert.That(arrow.IsReticleVisible, Is.False, "No reticle while searching.");
                var searching = arrow.CurrentArrowHeadColor;
                Assert.That(searching.a, Is.EqualTo(1f), "Opaque, so overlapping layers never show through.");
                Assert.That(arrow.ApexLocalPoint.y, Is.GreaterThan((arrow.StartLocalPoint.y + arrow.EndLocalPoint.y) * .5f + 20f), "Arched.");

                arrow.ShowOrUpdateFromScreen(from, to, true);
                yield return WaitSeconds(.05f);
                Assert.That(arrow.IsReticleVisible, Is.True, "Locked on: reticle over the target.");
                Assert.That(arrow.CurrentArrowHeadColor.r, Is.GreaterThan(searching.r), "Brighter once locked on.");
                var head = arrow.GetComponentsInChildren<Image>(true).Single(i => i.name == "ArrowHead").rectTransform;
                var reticle = arrow.GetComponentsInChildren<Image>(true).Single(i => i.name == "TargetReticle").rectTransform;
                Assert.That(Vector2.Distance(reticle.anchoredPosition, arrow.EndLocalPoint), Is.LessThan(.5f));
                Assert.That(Vector2.Distance(head.anchoredPosition, arrow.EndLocalPoint), Is.LessThan(head.sizeDelta.x * .5f),
                    "The head's tip sits on the end point.");

                arrow.Hide();
                Assert.That(arrow.IsVisible, Is.False);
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
