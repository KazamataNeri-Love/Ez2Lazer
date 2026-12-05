// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using NUnit.Framework;
using osu.Framework.Timing;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.HUD;
using osu.Game.EzOsuGame.Scoring;
using osu.Game.Rulesets.Mania.EzMania.HUD;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace osu.Game.Tests.EzOsuGame.Scoring
{
    [TestFixture]
    public class NeriHUDScoreCompareBarsTest
    {
        [Test]
        public void TestIidxExJudgeModeSelection()
        {
            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(EzEnumJudgeMode.IIDX_HD), Is.True);
            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(EzEnumJudgeMode.LR2_HD), Is.True);
            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(EzEnumJudgeMode.Raja_NM), Is.True);

            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(EzEnumJudgeMode.Lazer), Is.False);
            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(EzEnumJudgeMode.StableClassic), Is.False);
            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(EzEnumJudgeMode.EZ2AC), Is.False);
            Assert.That(NeriHUDScoreCompareBars.IsIidxExJudgeMode(null), Is.False);
        }

        [Test]
        public void TestExAndMaxExCalculation()
        {
            Assert.That(NeriHUDScoreCompareBars.ComputeExScore(100, 25), Is.EqualTo(225));
            Assert.That(NeriHUDScoreCompareBars.ComputeExScore(0, 0), Is.EqualTo(0));
            Assert.That(NeriHUDScoreCompareBars.ComputeExScore(-1, 10), Is.EqualTo(0));
            Assert.That(NeriHUDScoreCompareBars.ComputeExScore(10, -1), Is.EqualTo(0));

            Assert.That(NeriHUDScoreCompareBars.ComputeMaxExScore(500), Is.EqualTo(1000));
            Assert.That(NeriHUDScoreCompareBars.ComputeMaxExScore(0), Is.EqualTo(0));
            Assert.That(NeriHUDScoreCompareBars.ComputeMaxExScore(-5), Is.EqualTo(0));
        }

        [Test]
        public void TestDjLevelThresholdIntegerBoundariesAndInvalidInputs()
        {
            Assert.That(NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(0, 6), Is.EqualTo(0));
            Assert.That(NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(-100, 7), Is.EqualTo(0));
            Assert.That(NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(100, 0), Is.EqualTo(0));
            Assert.That(NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(100, -1), Is.EqualTo(0));

            long[] maxExSamples = { 2, 9, 10, 18, 100, 1000, 123456, 3_000_000_000L };

            foreach (long maxEx in maxExSamples)
            {
                foreach (int ninths in new[] { 6, 7, 8 })
                {
                    long threshold = NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(maxEx, ninths);

                    // 达到门槛 EX 时 floor(EX * 9 / MaxEX) >= ninths，少 1 分则严格低于 ninths。
                    Assert.That(threshold * 9 / maxEx, Is.GreaterThanOrEqualTo(ninths), $"maxEx={maxEx}, k={ninths}");
                    Assert.That((threshold - 1) * 9 / maxEx, Is.LessThan(ninths), $"maxEx={maxEx}, k={ninths}");
                }
            }

            // 超大 long 不溢出
            long hugeMaxEx = long.MaxValue - 1;
            Assert.DoesNotThrow(() =>
            {
                long a = NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(hugeMaxEx, 6);
                long aa = NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(hugeMaxEx, 7);
                long aaa = NeriHUDScoreCompareBars.ComputeDjLevelThresholdEx(hugeMaxEx, 8);
                Assert.That(a, Is.GreaterThan(0));
                Assert.That(aa, Is.GreaterThan(a));
                Assert.That(aaa, Is.GreaterThan(aa));
                Assert.That(aaa, Is.LessThanOrEqualTo(hugeMaxEx));
            });
        }

        [Test]
        public void TestTheoreticalMaxExScore()
        {
            var stats = new Dictionary<HitResult, int>
            {
                [HitResult.Perfect] = 10,
                [HitResult.Great] = 5,
                [HitResult.Good] = 2,
                [HitResult.Miss] = 3,
                [HitResult.LargeTickHit] = 99,
            };

            // 已判定基础物件数 = 10 + 5 + 2 + 3 = 20 → 理论满分 EX = 40，不受 LargeTickHit 影响。
            Assert.That(NeriHUDScoreCompareBars.ComputeTheoreticalMaxExScore(stats, 100), Is.EqualTo(40));
            // 超过谱面 MaxEX 时钳制到 MaxEX。
            Assert.That(NeriHUDScoreCompareBars.ComputeTheoreticalMaxExScore(stats, 30), Is.EqualTo(30));
            Assert.That(NeriHUDScoreCompareBars.ComputeTheoreticalMaxExScore(stats, 0), Is.EqualTo(0));
        }

        [Test]
        public void TestStaticGhostDenominatorMismatchRejected()
        {
            var validScore = new ScoreInfo
            {
                TotalScore = 950000,
                Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Perfect] = 80,
                    [HitResult.Great] = 15,
                    [HitResult.Miss] = 5,
                },
                MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Perfect] = 100,
                },
            };

            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(validScore, 100, out long validEx), Is.True);
            Assert.That(validEx, Is.EqualTo(175));

            // 分母错配（如 StableClassic / EZ2AC 或改物件数 Mod）必须拒收。
            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(validScore, 120, out _), Is.False);

            // 缺失 MaximumStatistics[Perfect] 拒收。
            var missingMax = new ScoreInfo
            {
                TotalScore = 900000,
                Statistics = new Dictionary<HitResult, int> { [HitResult.Perfect] = 50 },
                MaximumStatistics = new Dictionary<HitResult, int>(),
            };
            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(missingMax, 100, out _), Is.False);

            // 缺失 Statistics 拒收。
            var missingStats = new ScoreInfo
            {
                TotalScore = 900000,
                Statistics = new Dictionary<HitResult, int>(),
                MaximumStatistics = new Dictionary<HitResult, int> { [HitResult.Perfect] = 100 },
            };
            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(missingStats, 100, out _), Is.False);

            // Perfect + Great 超过分母或负数统计拒收。
            var overflowStats = new ScoreInfo
            {
                Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Perfect] = 70,
                    [HitResult.Great] = 40,
                },
                MaximumStatistics = new Dictionary<HitResult, int> { [HitResult.Perfect] = 100 },
            };
            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(overflowStats, 100, out _), Is.False);
            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(null, 100, out _), Is.False);
            Assert.That(NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(validScore, 0, out _), Is.False);
        }

        [Test]
        public void TestTimelineProcessorSnapshotUpdatedHasNoOneTickLag()
        {
            var timeline = new EzScoreTimeline(new[]
            {
                new EzScoreTimelineSnapshot { ClockTime = 0, TotalScore = 0, Perfect = 0, Great = 0 },
                new EzScoreTimelineSnapshot { ClockTime = 1000, TotalScore = 250000, Perfect = 20, Great = 5, Accuracy = 0.95, HighestCombo = 25, MissCount = 0 },
                new EzScoreTimelineSnapshot { ClockTime = 2000, TotalScore = 500000, Perfect = 45, Great = 10, Accuracy = 0.96, HighestCombo = 55, MissCount = 1 },
            });

            Assert.That(timeline.FinalSnapshot.Perfect, Is.EqualTo(45));
            Assert.That(timeline.FinalSnapshot.Great, Is.EqualTo(10));
            Assert.That(NeriHUDScoreCompareBars.ComputeExScore(timeline.FinalSnapshot.Perfect, timeline.FinalSnapshot.Great), Is.EqualTo(100));

            var clock = new ManualClock { CurrentTime = 0 };
            var processor = new EzScoreRaceTimelineScoreProcessor { ReferenceClock = clock };
            var state = new EzScoreRaceState(new ScoreInfo { TotalScore = 999999 }, timeline);

            var observed = new List<(long totalScore, int perfect, int great, long snapshotScore, int snapshotPerfect, int snapshotGreat)>();
            processor.SnapshotUpdated += snap =>
            {
                observed.Add((
                    processor.TotalScore.Value,
                    processor.Perfect.Value,
                    processor.Great.Value,
                    snap.TotalScore,
                    snap.Perfect,
                    snap.Great));
            };

            processor.BindTo(state);
            clock.CurrentTime = 1000;
            processor.UpdateScore();
            clock.CurrentTime = 2000;
            processor.UpdateScore();

            Assert.That(observed.Count, Is.EqualTo(3));
            Assert.That(observed[1], Is.EqualTo((250000L, 20, 5, 250000L, 20, 5)));
            Assert.That(observed[2], Is.EqualTo((500000L, 45, 10, 500000L, 45, 10)));

            processor.Reset();
            Assert.That(processor.Perfect.Value, Is.EqualTo(0));
            Assert.That(processor.Great.Value, Is.EqualTo(0));
            Assert.That(observed[^1], Is.EqualTo((0L, 0, 0, 0L, 0, 0)));
        }

        [Test]
        public void TestScoreRaceServiceRecognizesNeriHUDScoreCompareBars()
        {
            Assert.That(EzScoreRaceService.IsScoreRaceHudType(typeof(NeriHUDScoreCompareBars)), Is.True);
            Assert.That(EzScoreRaceService.IsScoreRaceHudType(typeof(EzHUDScoreRaceComponent)), Is.False);
            Assert.That(EzScoreRaceService.ContainsScoreRaceHud(new NeriHUDScoreCompareBars()), Is.True);
        }
    }
}
