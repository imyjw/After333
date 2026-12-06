using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class HuashanSwordQiPresentationTests
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type AssetsType => typeof(TileTextView).Assembly.GetType("Project333.Runtime.Presentation.Battle.HuashanSwordQiPresentationAssets", true);

        [TestCase("LaunchFrames", 3)]
        [TestCase("FlyFrames", 4)]
        [TestCase("HitFrames", 4)]
        public void SwordQiSheetsLoadAsOrdered512Cells(string property, int count)
        {
            var frames = (IReadOnlyList<Sprite>)AssetsType.GetProperty(property, Static).GetValue(null);
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(count));
            for (var i = 0; i < frames.Count; i++)
            {
                Assert.That(frames[i].rect.width, Is.EqualTo(512f));
                Assert.That(frames[i].rect.height, Is.EqualTo(512f));
                Assert.That(frames[i].rect.x, Is.EqualTo(i * 512f));
            }
        }

        [Test]
        public void BothHuashanPiercingUnitsUseSwordQiAndRearRowFlightIsShorter()
        {
            Assert.That(AssetsType.GetField("CardId", Static).GetValue(null), Is.EqualTo("Huashan_1st_Disciple"));
            var isAttacker = AssetsType.GetMethod("IsSwordQiAttacker", Static);
            Assert.That((bool)isAttacker.Invoke(null, new object[] { "Huashan_1st_Disciple" }), Is.True);
            Assert.That((bool)isAttacker.Invoke(null, new object[] { "HuashanElder" }), Is.True);
            Assert.That((bool)isAttacker.Invoke(null, new object[] { "Assassin" }), Is.True);
            Assert.That((bool)isAttacker.Invoke(null, new object[] { "MasterAssassin" }), Is.True);
            Assert.That((bool)isAttacker.Invoke(null, new object[] { "ShaolinAbbot" }), Is.False);
            var usesPiercing = AssetsType.GetMethod("UsesPiercingSwordQi", Static);
            Assert.That((bool)usesPiercing.Invoke(null, new object[] { "Huashan_1st_Disciple" }), Is.True);
            Assert.That((bool)usesPiercing.Invoke(null, new object[] { "HuashanElder" }), Is.True);
            Assert.That((bool)usesPiercing.Invoke(null, new object[] { "Assassin" }), Is.False);
            Assert.That((bool)usesPiercing.Invoke(null, new object[] { "MasterAssassin" }), Is.False);
            var flight = AssetsType.GetMethod("GetFlightDuration", Static);
            var shortHop = (float)flight.Invoke(null, new object[] { .25f });
            var pierceToRear = (float)flight.Invoke(null, new object[] { 1.25f });
            Assert.That(shortHop, Is.LessThan(pierceToRear));
            var max = (float)AssetsType.GetField("MaxTotalDuration", Static).GetValue(null);
            Assert.That(max, Is.LessThan(1f));
        }
    }
}
