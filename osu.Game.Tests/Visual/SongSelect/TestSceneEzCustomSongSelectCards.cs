// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Testing;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.UI;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Tests.Visual.SongSelect
{
    public partial class TestSceneEzCustomSongSelectCards : BeatmapCarouselTestScene
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private IRenderer renderer { get; set; } = null!;

        [Test]
        public void TestDisabledKeepsVanillaPanels()
        {
            AddStep("disable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, false));
            AddBeatmaps(3, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            ApplyToFilterAndWaitForFilter("default filter", _ => { });

            AddAssert("uses vanilla set panels", () => Carousel.ChildrenOfType<PanelBeatmapSet>().Any());
            AddAssert("no custom set panels", () => !Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().Any());
        }

        [Test]
        public void TestGroupedCustomCardHeightsAndPools()
        {
            const float set_height = 96f;
            const float diff_height = 72f;

            var config = new EzSongSelectCardConfig();
            config.Grouped.Style.SetCardHeight = set_height;
            config.Grouped.Style.DifficultyCardHeight = diff_height;

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(3, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply custom config", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });

            AddAssert("uses custom set panels", () => Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().Any());
            AddAssert("no vanilla set panels", () => !Carousel.ChildrenOfType<PanelBeatmapSet>().Any());
            AddAssert("set panel height matches item DrawHeight", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.Height == set_height && panel.Item!.DrawHeight == set_height;
            });

            SelectNextSet();
            WaitForFiltering();

            AddAssert("uses custom beatmap panels", () => Carousel.ChildrenOfType<EzCustomPanelBeatmap>().Any(p => p.Item != null));
            AddAssert("beatmap panel height matches item DrawHeight", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.Height == diff_height && panel.Item!.DrawHeight == diff_height;
            });
        }

        [Test]
        public void TestFlatStandaloneCustomCardHeightAndPools()
        {
            const float single_height = 104f;

            var config = new EzSongSelectCardConfig();
            config.Flat.Style.SingleCardHeight = single_height;

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(2, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply custom config", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("sort by difficulty (flat mode)", c => c.Sort = SortMode.Difficulty);

            AddAssert("uses custom standalone panels", () => Carousel.ChildrenOfType<EzCustomPanelBeatmapStandalone>().Any(p => p.Item != null));
            AddAssert("no vanilla standalone panels", () => !Carousel.ChildrenOfType<PanelBeatmapStandalone>().Any());
            AddAssert("standalone height matches item DrawHeight", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmapStandalone>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.Height == single_height && panel.Item!.DrawHeight == single_height;
            });
        }

        [Test]
        public void TestBackgroundScaleAndXOffsetMath()
        {
            AddStep("verify background PNG height-based scaling", () =>
            {
                Vector2 size = EzCustomCardLayoutCalculator.CalculateBackgroundSize(textureWidth: 400f, textureHeight: 200f, targetCardHeight: 80f, scaleX: 1.5f);
                Assert.That(size.Y, Is.EqualTo(80f).Within(0.001f));
                Assert.That(size.X, Is.EqualTo(240f).Within(0.001f));

                Vector2 invalid = EzCustomCardLayoutCalculator.CalculateBackgroundSize(0f, 0f, 80f, 1f);
                Assert.That(invalid, Is.EqualTo(Vector2.Zero));
            });

            AddStep("verify X offset formulas", () =>
            {
                var style = new EzSongSelectCardStyle
                {
                    XOffsetMode = EzSongSelectCardXOffsetMode.None,
                    XOffsetBase = 12f,
                    XOffsetFactor = 5f,
                };
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(style, 99f, 2f), Is.EqualTo(12f));

                style.XOffsetMode = EzSongSelectCardXOffsetMode.Linear;
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(style, 99f, -3f), Is.EqualTo(27f));

                style.XOffsetMode = EzSongSelectCardXOffsetMode.Parabolic;
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(style, 99f, -3f), Is.EqualTo(57f));

                style.XOffsetMode = EzSongSelectCardXOffsetMode.Default;
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(style, 99f, -3f), Is.EqualTo(99f));
            });
        }

        [Test]
        public void TestLampStripTurnsOffWithoutLocalScore()
        {
            var config = new EzSongSelectCardConfig();
            config.Grouped.Style.LampStripWidth = 8f;
            config.RankLampColours["S"] = "#00FFAA";

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(1, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply custom config", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });
            SelectNextSet();
            WaitForFiltering();

            AddAssert("lamp strip is off without local score", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.LampStripState.Alpha == 0 && panel.LampStripState.Width == 8f;
            });

            AddAssert("PanelLocalRankDisplay exposes null rank without score", () =>
            {
                var rankDisplay = Carousel.ChildrenOfType<PanelLocalRankDisplay>().FirstOrDefault();
                return rankDisplay != null && rankDisplay.CurrentRank == null && rankDisplay.Rank.Value == null;
            });

            AddStep("verify custom rank lamp colour lookup", () =>
            {
                Color4 sColour = config.GetRankLampColour(ScoreRank.S);
                Assert.That(sColour.G, Is.EqualTo(1f).Within(0.01f));
            });
        }

        [Test]
        public void TestStarNumberFormattingAndPartialGlyphFallback()
        {
            EzStarNumberText glyphText = null!;
            EzStarNumberText partialMissingText = null!;

            AddStep("create star number texts", () =>
            {
                var white = renderer.WhitePixel;

                glyphText = new EzStarNumberText(_ => white)
                {
                    StarRating = 2.92,
                    FontSize = 20f,
                };

                partialMissingText = new EzStarNumberText(path => path.EndsWith("/9", System.StringComparison.Ordinal) ? null : white)
                {
                    StarRating = 2.92,
                    FontSize = 20f,
                };

                Add(glyphText);
                Add(partialMissingText);
            });

            AddAssert("formats with space replacing decimal point", () =>
                glyphText.FormattedText == "2 92" && partialMissingText.FormattedText == "2 92");

            AddAssert("uses bitmap glyphs when all digits exist", () => glyphText.IsUsingThemeGlyphs);

            AddAssert("falls back to whole normal numeric text when any glyph is missing", () =>
                !partialMissingText.IsUsingThemeGlyphs
                && partialMissingText.ChildrenOfType<OsuSpriteText>().Any(t => t.Text.ToString() == "2 92" && t.Alpha > 0));

            AddAssert("never draws any star icon inside EzStarNumberText", () =>
                !glyphText.ChildrenOfType<StarCounter>().Any()
                && !partialMissingText.ChildrenOfType<StarCounter>().Any());
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
        }
    }
}
