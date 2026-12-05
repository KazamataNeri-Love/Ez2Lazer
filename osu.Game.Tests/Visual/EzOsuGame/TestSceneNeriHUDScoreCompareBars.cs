// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Scoring;
using osu.Game.Graphics.Sprites;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.EzMania.HUD;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mania.Scoring;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.Leaderboards;
using osu.Game.Skinning;
using osu.Game.Tests.Gameplay;
using osuTK.Graphics;

namespace osu.Game.Tests.Visual.EzOsuGame
{
    public partial class TestSceneNeriHUDScoreCompareBars : OsuTestScene
    {
        private NeriHUDScoreCompareBars bars = null!;
        private ManiaScoreProcessor scoreProcessor = null!;
        private GameplayState gameplayState = null!;
        private GameplayClockContainer gameplayClock = null!;

        [Test]
        public void TestDiscoveryScopeAndSerialisationRoundTrip()
        {
            AddStep("verify ruleset discovery scope", () =>
            {
                var maniaTypes = SerialisedDrawableInfo.GetAllAvailableDrawables(new ManiaRuleset().RulesetInfo).ToList();
                var globalTypes = SerialisedDrawableInfo.GetAllAvailableDrawables(null).ToList();
                var osuTypes = SerialisedDrawableInfo.GetAllAvailableDrawables(new OsuRuleset().RulesetInfo).ToList();

                Assert.That(maniaTypes, Does.Contain(typeof(NeriHUDScoreCompareBars)));
                Assert.That(globalTypes, Does.Not.Contain(typeof(NeriHUDScoreCompareBars)));
                Assert.That(osuTypes, Does.Not.Contain(typeof(NeriHUDScoreCompareBars)));
            });

            AddStep("load component and round-trip serialisation", () =>
            {
                loadHarness(EzEnumJudgeMode.IIDX_HD, noteCount: 100);
            });

            AddUntilStep("wait for bars loaded", () => bars.IsLoaded);

            AddStep("modify settings and verify serialisation round-trip", () =>
            {
                var expectedThresholdColour = Colour4.FromHex("33CCFFB3");
                bars.BarDirection.Value = NeriScoreCompareBarDirection.Rightward;
                bars.BarHeight.Value = 180;
                bars.BarWidth.Value = 30;
                bars.BarSpacing.Value = 12;
                bars.ThresholdLineColour.Value = expectedThresholdColour;

                var info = bars.CreateSerialisedInfo();
                var restored = (NeriHUDScoreCompareBars)info.CreateInstance();

                Assert.That(restored.BarDirection.Value, Is.EqualTo(NeriScoreCompareBarDirection.Rightward));
                Assert.That(restored.BarHeight.Value, Is.EqualTo(180));
                Assert.That(restored.BarWidth.Value, Is.EqualTo(30));
                Assert.That(restored.BarSpacing.Value, Is.EqualTo(12));
                Assert.That(restored.ThresholdLineColour.Value, Is.EqualTo(expectedThresholdColour));
            });
        }

        [TestCase(EzEnumJudgeMode.IIDX_HD, true)]
        [TestCase(EzEnumJudgeMode.LR2_HD, true)]
        [TestCase(EzEnumJudgeMode.Raja_NM, true)]
        [TestCase(EzEnumJudgeMode.Lazer, false)]
        public void TestJudgeModesAndUnifiedThresholds(EzEnumJudgeMode judgeMode, bool expectIidxEx)
        {
            AddStep($"load with {judgeMode}", () => loadHarness(judgeMode, noteCount: 90));
            AddUntilStep("wait for bars loaded", () => bars.IsLoaded);

            AddStep("apply judgements and verify EX / threshold layer", () =>
            {
                // 60 Perfect + 20 Great → EX = 140, MaxEX = 180
                for (int i = 0; i < 60; i++)
                    scoreProcessor.ApplyResult(new JudgementResult(new Note(), new Judgement()) { Type = HitResult.Perfect });
                for (int i = 0; i < 20; i++)
                    scoreProcessor.ApplyResult(new JudgementResult(new Note(), new Judgement()) { Type = HitResult.Great });
            });

            AddUntilStep("wait for update", () =>
            {
                var labels = getThresholdLabels();
                return labels.Count == 3 && (expectIidxEx ? getThresholdLayer().Alpha > 0.5f : getThresholdLayer().Alpha < 0.1f);
            });

            AddAssert("verify single group of A/AA/AAA labels", () =>
            {
                var labels = getThresholdLabels();
                return labels.Select(l => l.Text.ToString()).SequenceEqual(new[] { "A", "AA", "AAA" });
            });

            if (expectIidxEx)
            {
                AddAssert("verify EX value displayed on current bar", () =>
                    bars.ChildrenOfType<OsuSpriteText>().Any(t => t.Text.ToString() == "140"));
            }
        }

        [Test]
        public void TestThresholdColourSpacingFourDirectionsAndImmediateBarHeightSync()
        {
            AddStep("load IIDX_HD harness", () => loadHarness(EzEnumJudgeMode.IIDX_HD, noteCount: 90));
            AddUntilStep("wait for bars loaded", () => bars.IsLoaded);

            AddStep("apply 70 Perfect for visible bar fill", () =>
            {
                bars.CompareCondition1Setting.Value = EzScoreRaceMetric.TheoreticalMaxScore;

                for (int i = 0; i < 70; i++)
                    scoreProcessor.ApplyResult(new JudgementResult(new Note(), new Judgement()) { Type = HitResult.Perfect });
            });

            AddStep("update threshold colour and alpha", () =>
            {
                bars.ThresholdLineColour.Value = new Colour4(1f, 0.4f, 0.2f, 0.35f);
            });

            AddAssert("threshold lines and labels reflect new colour and alpha", () =>
            {
                Color4 expected = new Colour4(1f, 0.4f, 0.2f, 0.35f);
                return getThresholdLines().All(b => b.Colour.AverageColour == expected)
                       && getThresholdLabels().All(l => l.Colour.AverageColour == expected);
            });

            AddStep("adjust BarSpacing and verify width grows", () =>
            {
                float widthBefore = bars.Width;
                bars.BarSpacing.Value = 20;
                Assert.That(bars.Width, Is.EqualTo(widthBefore + 32).Within(0.1f));
            });

            AddStep("verify BarHeight slider immediately updates threshold layer and bars", () =>
            {
                bars.BarHeight.Value = 120;
                float lineYBefore = getThresholdLines()[0].Y;
                float heightBefore = bars.Height;

                bars.BarHeight.Value = 240;
                float lineYAfter = getThresholdLines()[0].Y;
                float heightAfter = bars.Height;

                // Upward 模式下 A 门槛 = 6/9 = 2/3，lineY = BarHeight * (1 - 2/3) = BarHeight / 3。
                Assert.That(lineYBefore, Is.EqualTo(40).Within(0.5f));
                Assert.That(lineYAfter, Is.EqualTo(80).Within(0.5f));
                Assert.That(heightAfter, Is.EqualTo(heightBefore + 120).Within(0.5f));
            });

            AddStep("switch to Downward direction", () =>
            {
                bars.BarDirection.Value = NeriScoreCompareBarDirection.Downward;
                // Downward 模式下 A 门槛 lineY = BarHeight * 2/3 = 160。
                Assert.That(getThresholdLines()[0].Y, Is.EqualTo(160).Within(0.5f));
                Assert.That(getThresholdLines()[0].Height, Is.EqualTo(1));
                Assert.That(getThresholdLines()[0].Width, Is.GreaterThan(10));
            });

            AddStep("switch to Rightward direction", () =>
            {
                bars.BarDirection.Value = NeriScoreCompareBarDirection.Rightward;
                // Rightward 模式下门槛线垂直于 X 轴（Width == 1，Height > 10），A 门槛 lineX = 240 * 2/3 = 160。
                Assert.That(getThresholdLines()[0].Width, Is.EqualTo(1));
                Assert.That(getThresholdLines()[0].Height, Is.GreaterThan(10));
                Assert.That(getThresholdLines()[0].X, Is.EqualTo(160).Within(0.5f));
            });

            AddStep("switch to Leftward direction", () =>
            {
                bars.BarDirection.Value = NeriScoreCompareBarDirection.Leftward;
                // Leftward 模式下 A 门槛 lineX = 240 * (1 - 2/3) = 80。
                Assert.That(getThresholdLines()[0].Width, Is.EqualTo(1));
                Assert.That(getThresholdLines()[0].Height, Is.GreaterThan(10));
                Assert.That(getThresholdLines()[0].X, Is.EqualTo(80).Within(0.5f));
            });
        }

        private void loadHarness(EzEnumJudgeMode judgeMode, int noteCount)
        {
            var mania = new ManiaRuleset();
            gameplayState = TestGameplayState.Create(mania);
            gameplayClock = new GameplayClockContainer(new osu.Framework.Audio.Track.TrackVirtual(60000), false, false);

            var beatmap = new ManiaBeatmap(new StageDefinition(4));
            for (int i = 0; i < noteCount; i++)
                beatmap.HitObjects.Add(new Note { StartTime = i * 100, Column = i % 4 });

            scoreProcessor = new ManiaScoreProcessor { JudgeModeOverride = judgeMode };
            scoreProcessor.ApplyBeatmap(beatmap);

            bars = new NeriHUDScoreCompareBars
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
            };

            Child = new DependencyContainerHost(gameplayState, scoreProcessor, gameplayClock, bars);
        }

        private Container getThresholdLayer()
            => bars.ChildrenOfType<Container>().First(c => c.Children.OfType<OsuSpriteText>().Count() == 3
                                                           && c.Children.OfType<Box>().Count() == 3);

        private List<Box> getThresholdLines() => getThresholdLayer().Children.OfType<Box>().ToList();

        private List<OsuSpriteText> getThresholdLabels() => getThresholdLayer().Children.OfType<OsuSpriteText>().ToList();

        private partial class DependencyContainerHost : CompositeDrawable
        {
            [Cached]
            private readonly GameplayState gameplayState;

            [Cached(typeof(ScoreProcessor))]
            private readonly ScoreProcessor scoreProcessor;

            [Cached(typeof(IGameplayClock))]
            private readonly IGameplayClock gameplayClock;

            [Cached(typeof(IGameplayLeaderboardProvider))]
            private readonly EmptyGameplayLeaderboardProvider leaderboardProvider = new EmptyGameplayLeaderboardProvider();

            public DependencyContainerHost(GameplayState gameplayState, ScoreProcessor scoreProcessor, IGameplayClock gameplayClock, Drawable content)
            {
                this.gameplayState = gameplayState;
                this.scoreProcessor = scoreProcessor;
                this.gameplayClock = gameplayClock;

                RelativeSizeAxes = Axes.Both;
                InternalChild = content;
            }
        }
    }
}
