using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 2026-11-30: PowerPlant's user-authored Active.png plays once when its active effect is used.
    public sealed class PowerPlantActiveAnimationTests
    {
        private const string Folder = "Assets/Building/PowerPlant/";

        [Test]
        public void ControllerHasNonLoopingActiveStateBuiltFromActiveSheet()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "PowerPlant.controller");
            Assert.That(controller, Is.Not.Null);
            var state = controller.layers[0].stateMachine.states
                .Single(s => s.state.name == PowerPlantRules.ActiveAnimationStateName).state;
            var clip = state.motion as AnimationClip;
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.isLooping, Is.False, "Active plays once, then the tile returns to Idle.");
            Assert.That(clip.length, Is.EqualTo(PowerPlantRules.ActiveAnimationDurationSeconds).Within(0.01f));

            var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b => b.propertyName == "m_Sprite");
            var frames = AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(k => k.value as Sprite).ToArray();
            Assert.That(frames.All(frame => frame != null), Is.True);
            Assert.That(frames.All(frame => AssetDatabase.GetAssetPath(frame) == Folder + "Active.png"), Is.True);
            Assert.That(frames.Select(frame => frame.name).Distinct().ToArray(),
                Is.EqualTo(new[] { "Active_0", "Active_1", "Active_2", "Active_3" }));
            Assert.That(frames.All(frame => frame.rect.width == 512f && frame.rect.height == 512f), Is.True);
        }

        [Test]
        public void IdleAndOtherStatesAreUnchanged()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "PowerPlant.controller");
            var names = controller.layers[0].stateMachine.states.Select(s => s.state.name).OrderBy(n => n).ToArray();
            Assert.That(names, Is.EqualTo(new[] { "Active", "BeAttacked", "Death", "Drained", "Idle", "Run" }));
            Assert.That(controller.layers[0].stateMachine.defaultState.name, Is.EqualTo("Idle"));
        }
    }
}
