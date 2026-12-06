using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using TMPro;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // User decision 2026-11-24: damage numbers use ThaleahFat with outline/shadow, a +/- sign,
    // a colour per damage type and a pop-in punch with a hop (damage) or soft rise (heal).
    public sealed class DamageNumberStyleTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void NumbersCarryASign()
        {
            var format = typeof(TileTextView).GetMethod("FormatValuePopup", Any);
            Assert.That(format.Invoke(null, new object[] { 12, false, false }), Is.EqualTo("-12"));
            Assert.That(format.Invoke(null, new object[] { 20, true, false }), Is.EqualTo("+20"));
            Assert.That(format.Invoke(null, new object[] { 24, false, true }), Is.EqualTo("-24!"), "치명타 adds an exclamation mark");
            Assert.That(format.Invoke(null, new object[] { 20, true, true }), Is.EqualTo("+20"), "heals are never critical");
        }

        [Test]
        public void ThaleahFatFontLoadsWithDigitsAndSigns()
        {
            var host = new GameObject("DamageNumberFont");
            try
            {
                var view = host.AddComponent<TileTextView>();
                var font = (TMP_FontAsset)typeof(TileTextView).GetMethod("ResolveValuePopupFont", Any).Invoke(view, null);
                Assert.That(font, Is.Not.Null);
                Assert.That(font.faceInfo.familyName, Is.EqualTo("ThaleahFat"));
                Assert.That(font.HasCharacters("0123456789+-", out _, false, true), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void EachDamageTypeHasItsOwnColourAndHealIsSeparate()
        {
            var host = new GameObject("DamageNumberColour");
            try
            {
                var view = host.AddComponent<TileTextView>();
                var resolve = typeof(TileTextView).GetMethod("ResolveValuePopupColor", Any);
                Color Colour(bool heal, DamageType type, bool critical = false) => (Color)resolve.Invoke(view, new object[] { heal, type, critical });
                var physical = Colour(false, DamageType.Physical);
                var magic = Colour(false, DamageType.Magic);
                var fixedDamage = Colour(false, DamageType.Fixed);
                var heal = Colour(true, DamageType.Physical);
                Assert.That(physical, Is.Not.EqualTo(magic));
                Assert.That(physical, Is.Not.EqualTo(fixedDamage));
                Assert.That(magic, Is.Not.EqualTo(fixedDamage));
                Assert.That(heal.g, Is.GreaterThan(heal.r), "heal stays green");
                Assert.That(magic.b, Is.GreaterThan(magic.g), "magic reads purple/blue");
                Assert.That(physical.r, Is.GreaterThan(physical.b), "physical reads orange");
                var critical = Colour(false, DamageType.Magic, true);
                Assert.That(critical.r > .9f && critical.g > .8f && critical.b < .4f, Is.True, "치명타 is yellow for any damage type");
                Assert.That(Colour(true, DamageType.Physical, true), Is.EqualTo(heal));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void MotionPunchesInHopsForDamageRisesForHealAndHoldsBeforeFading()
        {
            var evaluate = typeof(TileTextView).GetMethod("EvaluateValuePopupMotion", Any);
            (float scale, Vector2 offset, float alpha) At(float elapsed, bool heal, int stack = 0, bool critical = false)
            {
                var args = new object[] { elapsed, 1f, 26f, heal, stack, 0f, Vector2.zero, 0f, critical };
                evaluate.Invoke(null, args);
                return ((float)args[5], (Vector2)args[6], (float)args[7]);
            }

            Assert.That(At(0f, false).scale, Is.LessThan(0.5f), "starts small");
            Assert.That(At(0.06f, false).scale, Is.GreaterThan(1.2f), "overshoots");
            Assert.That(At(0.3f, false).scale, Is.EqualTo(1f).Within(0.001f), "settles");

            var peak = At(0.35f, false).offset.y;
            Assert.That(peak, Is.GreaterThan(At(0.1f, false).offset.y));
            Assert.That(At(1f, false).offset.y, Is.LessThan(peak), "damage falls back after the hop");
            Assert.That(At(0.5f, false, 0).offset.x, Is.GreaterThan(0f));
            Assert.That(At(0.5f, false, 1).offset.x, Is.LessThan(0f), "stacked hits drift the other way");

            Assert.That(At(1f, true).offset.y, Is.GreaterThan(At(0.5f, true).offset.y), "heal keeps rising");
            Assert.That(At(0.5f, true).offset.x, Is.Zero);

            Assert.That(At(0.6f, false).alpha, Is.EqualTo(1f), "fully visible while readable");
            Assert.That(At(0.9f, false).alpha, Is.InRange(0.01f, 0.99f));
            Assert.That(At(1f, false).alpha, Is.EqualTo(0f).Within(0.001f));

            // 치명타 shakes during the first 0.4 seconds, then follows the ordinary path.
            Assert.That(Vector2.Distance(At(0.05f, false, 0, true).offset, At(0.05f, false).offset), Is.GreaterThan(0.5f));
            Assert.That(Vector2.Distance(At(0.5f, false, 0, true).offset, At(0.5f, false).offset), Is.LessThan(0.001f));
        }

        [Test]
        public void BiggerHitsAndCriticalsShowBiggerNumbers()
        {
            var size = typeof(TileTextView).GetMethod("ResolveValuePopupSizeMultiplier", Any);
            float Size(int amount, bool critical = false) => (float)size.Invoke(null, new object[] { amount, critical });
            Assert.That(Size(3), Is.EqualTo(1f));
            Assert.That(Size(5), Is.EqualTo(1f));
            Assert.That(Size(20), Is.GreaterThan(1.25f), "a typical 20 hit is visibly bigger");
            Assert.That(Size(40), Is.GreaterThan(Size(20) + 0.3f));
            Assert.That(Size(60), Is.EqualTo(2f).Within(0.001f));
            Assert.That(Size(999), Is.EqualTo(2f).Within(0.001f), "capped");
            Assert.That(Size(30, true), Is.GreaterThan(Size(30) * 1.2f), "치명타 is bigger still");
        }

        [Test]
        public void BlockedHitsUseAGreyColour()
        {
            var host = new GameObject("BlockedColour");
            try
            {
                var view = host.AddComponent<TileTextView>();
                var grey = (Color)typeof(TileTextView).GetField("_blockedPopupColor", Any).GetValue(view);
                Assert.That(Mathf.Abs(grey.r - grey.g) < .05f && Mathf.Abs(grey.g - grey.b) < .08f, Is.True, "neutral grey");
                Assert.That(typeof(TileTextView).GetMethod("QueueBlockedPopup", Any), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
