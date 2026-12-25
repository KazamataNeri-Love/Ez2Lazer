// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Graphics.Containers;
using osu.Game.Beatmaps;
using osu.Game.EzOsuGame.Edit;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class EzResultsV2EditorPreviewTest
    {
        [Test]
        public void TestResultsScreenV2RecognisedByRegistryAndHosts()
        {
            Assert.That(EzSkinEditorSceneRegistry.IsResultsScreen(typeof(SoloResultsScreenV2)), Is.True);
            Assert.That(EzSkinEditorSceneRegistry.IsResultsScreen(typeof(SoloResultsScreen)), Is.True);
            Assert.That(EzSkinEditorSceneRegistry.IsResultsScreen(typeof(MainMenu)), Is.False);
            Assert.That(EzSkinEditorSceneRegistry.IsResultsScreen(null), Is.False);

            Assert.That(EzSkinEditorSceneRegistry.ResolveCurrentScene(typeof(SoloResultsScreenV2)), Is.EqualTo(EzEditorSceneType.ResultsHud));
            Assert.That(typeof(OsuScreen).IsAssignableFrom(typeof(SoloResultsScreenV2)), Is.True);
            Assert.That(typeof(CompositeDrawable).IsAssignableFrom(typeof(SoloResultsScreenV2)), Is.True);
        }

        [Test]
        public void TestCreateEditorPreviewScorePopulatesStatisticsAndGraphs()
        {
            var score = EzSkinEditorOverlay.CreateEditorPreviewScore(new BeatmapInfo(), new ManiaRuleset().RulesetInfo, new APIUser { Username = "Preview" });

            Assert.That(score.Statistics, Contains.Key(HitResult.Perfect));
            Assert.That(score.Statistics, Contains.Key(HitResult.Great));
            Assert.That(score.Statistics, Contains.Key(HitResult.Good));
            Assert.That(score.Statistics, Contains.Key(HitResult.Ok));
            Assert.That(score.Statistics, Contains.Key(HitResult.Meh));
            Assert.That(score.Statistics, Contains.Key(HitResult.Miss));

            Assert.That(score.HitEvents, Is.Not.Empty);
            Assert.That(score.HitEvents.Any(e => e.TimeOffset < 0), Is.True);
            Assert.That(score.HitEvents.Any(e => e.TimeOffset > 0), Is.True);
            Assert.That(score.HitEvents.All(e => e.GameplayRate.HasValue && e.HitObject != null), Is.True);
            Assert.That(score.HitEvents.CalculateAverageHitError(), Is.Not.Null);
            Assert.That(score.HitEvents.CalculateUnstableRate()?.EventCount, Is.GreaterThan(0));

            Assert.That(score.HealthGraph.Count, Is.GreaterThanOrEqualTo(2));

            for (int i = 0; i < score.HealthGraph.Count; i++)
            {
                Assert.That(score.HealthGraph[i].Health, Is.InRange(0, 1));
                if (i > 0)
                    Assert.That(score.HealthGraph[i].Time, Is.GreaterThan(score.HealthGraph[i - 1].Time));
            }
        }
    }
}
