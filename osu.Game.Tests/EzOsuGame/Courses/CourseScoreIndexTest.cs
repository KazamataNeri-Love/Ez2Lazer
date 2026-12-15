// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.EzOsuGame.Courses.Storage;
using osu.Game.EzOsuGame.LocalProfile;

namespace osu.Game.Tests.EzOsuGame.Courses
{
    [TestFixture]
    public class CourseScoreIndexTest
    {
        [Test]
        public void Reload_only_indexes_currently_verified_dan_score_relations()
        {
            using var storage = new TemporaryNativeStorage($"{nameof(CourseScoreIndexTest)}-{nameof(Reload_only_indexes_currently_verified_dan_score_relations)}");
            var relationStore = new DanCourseRelationStore(new EzLocalProfileDatabase(storage));
            Guid runId = Guid.NewGuid();
            Guid validScore = Guid.NewGuid();
            Guid deletedScore = Guid.NewGuid();

            relationStore.SaveRun(new DanCourseRunRelation
            {
                RunId = runId,
                CourseId = Guid.NewGuid(),
                CourseContentHash = "course-v1",
                Status = DanCourseRunStatus.Cleared,
                StartedAtMs = 10,
                CompletedAtMs = 20,
                Tracks = new[]
                {
                    new DanCourseTrackRelation
                    {
                        RunId = runId,
                        Order = 1,
                        BeatmapMd5 = "valid-md5",
                        ScoreId = validScore,
                        ScoreHash = "valid-hash",
                        StartHealth = 1,
                        EndHealth = 0.8,
                        Status = DanCourseTrackStatus.Passed,
                    },
                    new DanCourseTrackRelation
                    {
                        RunId = runId,
                        Order = 2,
                        BeatmapMd5 = "deleted-md5",
                        ScoreId = deletedScore,
                        ScoreHash = "deleted-hash",
                        StartHealth = 0.8,
                        EndHealth = 0.6,
                        Status = DanCourseTrackStatus.Passed,
                    },
                },
            }, id => id == validScore
                ? new DanCourseScoreIdentity { ScoreHash = "valid-hash", BeatmapMd5 = "valid-md5", DanMode = true }
                : new DanCourseScoreIdentity { ScoreHash = "deleted-hash", BeatmapMd5 = "deleted-md5", DanMode = true });

            var index = new CourseScoreIndex(relationStore);
            index.Reload(track => track.ScoreId == validScore);

            Assert.That(index.Count, Is.EqualTo(1));
            Assert.That(index.IsCourseScore(validScore), Is.True);
            Assert.That(index.IsCourseScore(deletedScore), Is.False);
        }
    }
}
