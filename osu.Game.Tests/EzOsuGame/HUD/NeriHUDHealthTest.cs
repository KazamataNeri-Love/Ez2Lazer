// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Game.EzOsuGame.HUD;

namespace osu.Game.Tests.EzOsuGame.HUD
{
    [TestFixture]
    public class NeriHUDHealthTest
    {
        [TestCase(0, 0)]
        [TestCase(-0.5, 0)]
        [TestCase(-1, 0)]
        [TestCase(1e-5, 1)]
        [TestCase(0.005, 1)]
        [TestCase(0.01, 1)]
        [TestCase(0.29, 29)]
        [TestCase(0.5, 50)]
        [TestCase(0.9901, 100)]
        [TestCase(1.0, 100)]
        [TestCase(1.5, 100)]
        public void TestNormalisedHealthConversion(double normalisedHealth, int expected)
            => Assert.That(NeriHUDHealth.GetDisplayHealth(normalisedHealth), Is.EqualTo(expected));

        [Test]
        public void TestNaNHealthDisplaysZero()
            => Assert.That(NeriHUDHealth.GetDisplayHealth(double.NaN), Is.EqualTo(0));

        [Test]
        public void TestDirtyCheckSkipsUnchangedInteger()
        {
            Assert.That(NeriHUDHealth.NeedsRefresh(50, 50), Is.False);
            Assert.That(NeriHUDHealth.NeedsRefresh(0, 0), Is.False);
            Assert.That(NeriHUDHealth.NeedsRefresh(100, 100), Is.False);

            Assert.That(NeriHUDHealth.NeedsRefresh(50, 51), Is.True);
            Assert.That(NeriHUDHealth.NeedsRefresh(100, 0), Is.True);
        }

        [Test]
        public void TestFirstWriteAlwaysRefreshes()
        {
            // 构造后尚未写入文本时用 -1 标记，满血也必须在首帧落到 100。
            Assert.That(NeriHUDHealth.NeedsRefresh(-1, 100), Is.True);
            Assert.That(new NeriHUDHealth().LastDisplayedHealth, Is.EqualTo(100));
        }

        [Test]
        public void TestDifferentHealthMappingToSameIntegerDoesNotRefresh()
        {
            int first = NeriHUDHealth.GetDisplayHealth(0.5001);
            int second = NeriHUDHealth.GetDisplayHealth(0.5009);

            Assert.That(first, Is.EqualTo(51));
            Assert.That(second, Is.EqualTo(51));
            Assert.That(NeriHUDHealth.NeedsRefresh(first, second), Is.False);
        }
    }
}
