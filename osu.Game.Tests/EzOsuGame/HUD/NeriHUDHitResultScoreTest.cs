// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Game.Rulesets.Mania.EzMania.HUD;
using osu.Game.Rulesets.Scoring;

namespace osu.Game.Tests.EzOsuGame.HUD
{
    [TestFixture]
    public class NeriHUDHitResultScoreTest
    {
        [Test]
        public void TestPg120HzColourSequenceMatchesIidxArcade()
        {
            // PG_SEQ = { w(2), b(0), b(0), b(0), b(0), p(1), p(1), p(1), p(1), w(2), w(2), w(2) }
            int[] expected = { 2, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2 };
            double stepMs = 25.0 / 3.0;

            for (int k = 0; k < 24; k++)
            {
                double t = k * stepMs + 0.1;
                Assert.That(NeriHUDHitResultScore.ComputePgColorIndex(t, flickerEnabled: true), Is.EqualTo(expected[k % 12]));
            }

            // 关闭闪烁时恒返回蓝色(0)。
            Assert.That(NeriHUDHitResultScore.ComputePgColorIndex(0, flickerEnabled: false), Is.EqualTo(0));
            Assert.That(NeriHUDHitResultScore.ComputePgColorIndex(55, flickerEnabled: false), Is.EqualTo(0));
        }

        [Test]
        public void TestNonPgBlinkCadenceOver500Ms()
        {
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(0, 500, flickerEnabled: true), Is.True);
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(45, 500, flickerEnabled: true), Is.False);
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(85, 500, flickerEnabled: true), Is.True);
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(500, 500, flickerEnabled: true), Is.False);

            // 关闭闪烁时 500ms 内常亮，500ms 后熄灭。
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(45, 500, flickerEnabled: false), Is.True);
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(499, 500, flickerEnabled: false), Is.True);
            Assert.That(NeriHUDHitResultScore.IsNonPgVisible(500, 500, flickerEnabled: false), Is.False);
        }

        [Test]
        public void TestFastSlowTriggersAndScratchLaneDetection()
        {
            Assert.That(NeriHUDHitResultScore.ShouldShowFastSlow(HitResult.Perfect, -12, NeriIidxFastSlowTrigger.NonPerfect, 18), Is.False);
            Assert.That(NeriHUDHitResultScore.ShouldShowFastSlow(HitResult.Great, -12, NeriIidxFastSlowTrigger.NonPerfect, 18), Is.True);
            Assert.That(NeriHUDHitResultScore.ShouldShowFastSlow(HitResult.Great, 0, NeriIidxFastSlowTrigger.AllNonZero, 18), Is.False);
            Assert.That(NeriHUDHitResultScore.ShouldShowFastSlow(HitResult.Perfect, 20, NeriIidxFastSlowTrigger.ThresholdMs, 18), Is.True);
            Assert.That(NeriHUDHitResultScore.ShouldShowFastSlow(HitResult.Perfect, 10, NeriIidxFastSlowTrigger.ThresholdMs, 18), Is.False);

            // 7K1S (8列) 与 14K2S (16列) 盘轨识别
            Assert.That(NeriHUDHitResultScore.IsScratchColumn(0, 8), Is.True);
            Assert.That(NeriHUDHitResultScore.IsScratchColumn(7, 8), Is.False);
            Assert.That(NeriHUDHitResultScore.IsScratchColumn(0, 16), Is.True);
            Assert.That(NeriHUDHitResultScore.IsScratchColumn(15, 16), Is.True);
            Assert.That(NeriHUDHitResultScore.IsScratchColumn(7, 16), Is.False);
            Assert.That(NeriHUDHitResultScore.IsScratchColumn(0, 7), Is.False);
        }

        [Test]
        public void TestExScoreTargetAndGhostDeltaFormatting()
        {
            Assert.That(NeriHUDHitResultScore.ComputeExScore(100, 25), Is.EqualTo(225));
            Assert.That(NeriHUDHitResultScore.ComputeExScore(-1, 10), Is.EqualTo(0));

            // 90 notes => MaxEX = 180 => AAA(8/9)=160, AA(7/9)=140, A(6/9)=120
            Assert.That(NeriHUDHitResultScore.ComputeTargetExAtProgress(90, NeriIidxGhostTargetRank.Max), Is.EqualTo(180));
            Assert.That(NeriHUDHitResultScore.ComputeTargetExAtProgress(90, NeriIidxGhostTargetRank.AAA), Is.EqualTo(160));
            Assert.That(NeriHUDHitResultScore.ComputeTargetExAtProgress(90, NeriIidxGhostTargetRank.AA), Is.EqualTo(140));
            Assert.That(NeriHUDHitResultScore.ComputeTargetExAtProgress(90, NeriIidxGhostTargetRank.A), Is.EqualTo(120));

            Assert.That(NeriHUDHitResultScore.FormatGhostDelta(0), Is.EqualTo("+0000"));
            Assert.That(NeriHUDHitResultScore.FormatGhostDelta(12), Is.EqualTo("+0012"));
            Assert.That(NeriHUDHitResultScore.FormatGhostDelta(-5), Is.EqualTo("-0005"));
            Assert.That(NeriHUDHitResultScore.FormatGhostDelta(12345), Is.EqualTo("+9999"));
            Assert.That(NeriHUDHitResultScore.FormatGhostDelta(-99999), Is.EqualTo("-9999"));
        }

        [Test]
        public void TestTimingBarNormalizedPositionClampsToRange()
        {
            Assert.That(NeriHUDHitResultScore.ComputeTimingBarNormalizedX(0, 100), Is.EqualTo(0f));
            Assert.That(NeriHUDHitResultScore.ComputeTimingBarNormalizedX(-50, 100), Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(NeriHUDHitResultScore.ComputeTimingBarNormalizedX(250, 100), Is.EqualTo(1f));
            Assert.That(NeriHUDHitResultScore.ComputeTimingBarNormalizedX(-250, 100), Is.EqualTo(-1f));
        }
    }
}
