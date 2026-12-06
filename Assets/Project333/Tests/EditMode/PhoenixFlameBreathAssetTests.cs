using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class PhoenixFlameBreathAssetTests
    {
        private const string Sheet = "Assets/Project333/Resources/Project333/Presentation/Phoenix/PhoenixFlameSheet.png";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type AssetsType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.PhoenixPresentationAssets", true);

        [Test]
        public void FlameSheetIsSixPointImportedStreamFrames()
        {
            var importer = AssetImporter.GetAtPath(Sheet) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(sprites.Length, Is.EqualTo(6));
            for (var i = 0; i < 6; i++)
                Assert.That(sprites[i].rect, Is.EqualTo(new Rect(i * 384, 0, 384, 128)));
            var frames = (IReadOnlyList<Sprite>)AssetsType.GetProperty("FlameFrames", Static).GetValue(null);
            Assert.That(frames.Count, Is.EqualTo(6));
            Assert.That(frames.Select(f => f.name), Is.EqualTo(sprites.Select(s => s.name)));
        }

        [Test]
        public void BreathStartsOnTheOpenBeakFramesOfTheAttackClip()
        {
            var windup = (float)AssetsType.GetField("WindupDuration", Static).GetValue(null);
            var anchor = AssetsType.GetMethod("GetMouthAnchor", Static);
            // Attack.anim: 12fps, frames 1-2 have the beak open in front of the head.
            Assert.That(Mathf.FloorToInt(windup * 12f + 0.001f), Is.EqualTo(1));
            var open1 = (Vector2)anchor.Invoke(null, new object[] { 1.5f / 12f });
            var closed = (Vector2)anchor.Invoke(null, new object[] { 0.5f / 12f });
            Assert.That(open1.x, Is.EqualTo(0.72f).Within(0.001f));
            Assert.That(open1.y, Is.LessThan(closed.y));
        }
    }
}
