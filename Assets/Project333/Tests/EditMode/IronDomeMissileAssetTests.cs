using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 2026-11-23: Iron Dome uses its own pixel-art interceptor and explosion (no longer the
    // high-resolution Missile.png and the shared Timed Bomb explosion).
    public sealed class IronDomeMissileAssetTests
    {
        private const string MissilePath = "Assets/Project333/Resources/Project333/Vfx/IronDome/MissileSheet.png";
        private const string ExplosionPath = "Assets/Project333/Resources/Project333/Vfx/IronDome/Explosion.png";
        private const string TimedBombExplosionPath = "Assets/Project333/Resources/Project333/SpellEffects/TimedBomb/Explosion.png";
        private const string OriginalExplosionPngHash = "1E8CD23CEEFC44D98F3EE3089CF1FE1CFBA0D359070ADC2AC6C19C4FD3F3DDF3";
        private const string OriginalExplosionMetaHash = "725132E4BDD0FC19277D1D18F9486AA03765A88C087BDFB97EA8D17FB59FB8EC";

        private static string Hash(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
        }

        private static void AssertPointSheet(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.alphaIsTransparency, Is.True);
        }

        [Test]
        public void MissileSheetHasTwoExhaustFramesAndATrailPuff()
        {
            AssertPointSheet(MissilePath);
            var frames = Resources.LoadAll<Sprite>(IronDomeMissileVfx.MissileResourcePath)
                .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(frames.Length, Is.EqualTo(3));
            for (var i = 0; i < 3; i++)
            {
                Assert.That(frames[i].name, Is.EqualTo("MissileSheet_" + i));
                Assert.That(AssetDatabase.GetAssetPath(frames[i]), Is.EqualTo(MissilePath));
                Assert.That(frames[i].rect, Is.EqualTo(new Rect(i * 256, 0, 256, 256)));
                Assert.That(frames[i].pivot, Is.EqualTo(new Vector2(128, 128)));
            }
        }

        [Test]
        public void ExplosionHasSixteenGridCellsInPlaybackOrder()
        {
            AssertPointSheet(ExplosionPath);
            var frames = Resources.LoadAll<Sprite>(IronDomeMissileVfx.ExplosionResourcePath)
                .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Assert.That(frames.Length, Is.EqualTo(IronDomeMissileVfx.ExplosionFrameCount));
            for (var i = 0; i < frames.Length; i++)
            {
                Assert.That(frames[i].name, Is.EqualTo("Explosion_" + i.ToString("00")));
                Assert.That(AssetDatabase.GetAssetPath(frames[i]), Is.EqualTo(ExplosionPath));
                Assert.That(frames[i].rect, Is.EqualTo(new Rect(i % 4 * 512, (3 - i / 4) * 512, 512, 512)));
            }
        }

        [Test]
        public void TimedBombExplosionIsLeftUntouched()
        {
            Assert.That(Hash(TimedBombExplosionPath), Is.EqualTo(OriginalExplosionPngHash));
            Assert.That(Hash(TimedBombExplosionPath + ".meta"), Is.EqualTo(OriginalExplosionMetaHash));
        }
    }
}
