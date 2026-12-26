// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.EzOsuGame.Screens.Select;
using osu.Game.Online.API;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class EzSongSelectThemeHostTest
    {
        [Test]
        public void TestComputeExScoreAndDjLevelMatchesIidxFormula()
        {
            var score = createScore(
                beatmapId: Guid.NewGuid(),
                rank: ScoreRank.S,
                perfect: 450,
                great: 40,
                good: 10,
                meh: 0,
                miss: 0);

            int ex = EzSongSelectLocalScoreCache.ComputeExScore(score);
            int maxEx = EzSongSelectLocalScoreCache.ComputeMaxExScore(score);

            Assert.That(ex, Is.EqualTo(940));
            Assert.That(maxEx, Is.EqualTo(1000));
            Assert.That(EzSongSelectLocalScoreCache.ComputeDjLevel((double)ex / maxEx), Is.EqualTo("AAA"));
            Assert.That(EzSongSelectLocalScoreCache.ComputeMissCount(score), Is.EqualTo(0));
            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(score), Is.EqualTo(EzIidxClearLamp.FullCombo));
        }

        [Test]
        public void TestClearLampPrecedenceAcrossModsAndFail()
        {
            Guid beatmapId = Guid.NewGuid();

            var fail = createScore(beatmapId, ScoreRank.F, 100, 50, 20, 10, 20);
            var assist = createScore(beatmapId, ScoreRank.C, 200, 50, 20, 5, 5, "NF");
            var easy = createScore(beatmapId, ScoreRank.B, 250, 50, 10, 2, 3, "EZ");
            var clear = createScore(beatmapId, ScoreRank.A, 300, 50, 10, 1, 2);
            var hard = createScore(beatmapId, ScoreRank.A, 320, 40, 10, 1, 1, "SD");
            var exHard = createScore(beatmapId, ScoreRank.S, 350, 30, 5, 0, 1, "HR");

            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(fail), Is.EqualTo(EzIidxClearLamp.Failed));
            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(assist), Is.EqualTo(EzIidxClearLamp.AssistClear));
            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(easy), Is.EqualTo(EzIidxClearLamp.EasyClear));
            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(clear), Is.EqualTo(EzIidxClearLamp.Clear));
            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(hard), Is.EqualTo(EzIidxClearLamp.HardClear));
            Assert.That(EzSongSelectLocalScoreCache.ComputeClearLamp(exHard), Is.EqualTo(EzIidxClearLamp.ExHardClear));
        }

        [Test]
        public void TestBuildFromScoresAggregatesBestLampExScoreAndPlayerSummary()
        {
            Guid mapA = Guid.NewGuid();
            Guid mapB = Guid.NewGuid();

            var scores = new[]
            {
                // mapA: first attempt failed with higher EX, second attempt cleared with lower EX
                createScore(mapA, ScoreRank.F, 400, 50, 10, 5, 35),
                createScore(mapA, ScoreRank.A, 380, 50, 20, 2, 3),
                // mapB: full combo AAA
                createScore(mapB, ScoreRank.S, 460, 40, 0, 0, 0),
            };

            var (byMap, summary) = EzSongSelectLocalScoreCache.BuildFromScores(scores);

            Assert.That(byMap.Count, Is.EqualTo(2));
            Assert.That(byMap[mapA].BestLamp, Is.EqualTo(EzIidxClearLamp.Clear));
            Assert.That(byMap[mapA].BestExScore, Is.EqualTo(850));
            Assert.That(byMap[mapA].BestMissCount, Is.EqualTo(5));
            Assert.That(byMap[mapA].PlayCount, Is.EqualTo(2));

            Assert.That(byMap[mapB].BestLamp, Is.EqualTo(EzIidxClearLamp.FullCombo));
            Assert.That(byMap[mapB].BestDjLevel, Is.EqualTo("AAA"));
            Assert.That(byMap[mapB].BestMissCount, Is.EqualTo(0));

            Assert.That(summary.PlayedCharts, Is.EqualTo(2));
            Assert.That(summary.ClearedCharts, Is.EqualTo(2));
            Assert.That(summary.FullComboCharts, Is.EqualTo(1));
            Assert.That(summary.AaaCharts, Is.EqualTo(2));
            Assert.That(summary.TotalDjPoint, Is.GreaterThan(0));
        }

        private static ScoreInfo createScore(
            Guid beatmapId,
            ScoreRank rank,
            int perfect,
            int great,
            int good,
            int meh,
            int miss,
            params string[] modAcronyms)
        {
            var score = new ScoreInfo
            {
                BeatmapInfo = new BeatmapInfo { ID = beatmapId },
                Rank = rank,
                Accuracy = 0.95,
                Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Perfect] = perfect,
                    [HitResult.Great] = great,
                    [HitResult.Good] = good,
                    [HitResult.Meh] = meh,
                    [HitResult.Miss] = miss,
                },
                APIMods = Array.ConvertAll(modAcronyms, a => new APIMod { Acronym = a }),
            };

            return score;
        }
    }
}
