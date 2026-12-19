// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Screens;
using osu.Game.EzOsuGame.Edit.Settings.Sections;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.EzOsuGame.Skills.Mina;
using osu.Game.EzOsuGame.UI;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays.Settings;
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

        [Resolved]
        private Storage storage { get; set; } = null!;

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
            config.GroupedSet.Height = set_height;
            config.GroupedDifficulty.Height = diff_height;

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
            config.FlatStandalone.Height = single_height;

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
            AddStep("verify background PNG height-based dual-axis scaling", () =>
            {
                Vector2 size = EzCustomCardLayoutCalculator.CalculateBackgroundSize(textureWidth: 400f, textureHeight: 200f, targetCardHeight: 80f, scaleX: 1.5f, scaleY: 0.75f);
                Assert.That(size.Y, Is.EqualTo(60f).Within(0.001f));
                Assert.That(size.X, Is.EqualTo(240f).Within(0.001f));

                Vector2 invalid = EzCustomCardLayoutCalculator.CalculateBackgroundSize(0f, 0f, 80f, 1f);
                Assert.That(invalid, Is.EqualTo(Vector2.Zero));
            });

            AddStep("verify X offset formulas", () =>
            {
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(EzSongSelectCardXOffsetMode.None, 12f, 5f, 99f, 2f), Is.EqualTo(12f));
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(EzSongSelectCardXOffsetMode.Linear, 12f, 5f, 99f, -3f), Is.EqualTo(27f));
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(EzSongSelectCardXOffsetMode.Parabolic, 12f, 5f, 99f, -3f), Is.EqualTo(57f));
                Assert.That(EzCustomCardLayoutCalculator.CalculateXOffset(EzSongSelectCardXOffsetMode.Default, 12f, 5f, 99f, -3f), Is.EqualTo(99f));
            });
        }

        [Test]
        public void TestCoverLayerDualAxisScaleAndDifficultyCoverOptIn()
        {
            var config = new EzSongSelectCardConfig();
            config.GroupedSet.Cover = new EzCardLayerTransform
            {
                Visible = true,
                X = -10f,
                Y = 5f,
                ScaleX = 1.3f,
                ScaleY = 0.7f,
                Rotation = 8f,
                Anchor = EzCardAnchor.CentreRight,
                Origin = EzCardAnchor.CentreRight,
            };

            // GroupedDifficulty defaults to Cover.Visible == false.
            Assert.That(config.GroupedDifficulty.Cover.Visible, Is.False);

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(1, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply custom config", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });
            SelectNextSet();
            WaitForFiltering();

            AddAssert("set cover applies dual-axis ScaleX/ScaleY and rotation", () =>
            {
                var setPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                return setPanel != null
                       && setPanel.CoverLayerDrawable.Scale == new Vector2(1.3f, 0.7f)
                       && setPanel.CoverLayerDrawable.Position == new Vector2(-10f, 5f)
                       && setPanel.CoverLayerDrawable.Rotation == 8f
                       && setPanel.CoverLayerDrawable.Alpha == 1f;
            });

            AddAssert("difficulty card defaults to cover hidden without scheduling retrieval", () =>
            {
                var diffPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return diffPanel != null
                       && diffPanel.CoverLayerDrawable.Alpha == 0f
                       && !diffPanel.HasScheduledCoverRetrieval
                       && !diffPanel.HasLoadedCoverBeatmap;
            });

            AddStep("enable difficulty cover with dual-axis scale", () =>
            {
                var updated = config.Clone();
                updated.GroupedDifficulty.Cover.Visible = true;
                updated.GroupedDifficulty.Cover.ScaleX = 1.2f;
                updated.GroupedDifficulty.Cover.ScaleY = 0.6f;
                Carousel.ApplyCustomCardConfig(updated);
            });

            AddWaitStep("wait for cover update", 4);

            AddAssert("difficulty card mounts cover layer and applies ScaleX/ScaleY", () =>
            {
                var diffPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return diffPanel != null
                       && diffPanel.CoverLayerDrawable.Alpha == 1f
                       && diffPanel.CoverLayerDrawable.Scale == new Vector2(1.2f, 0.6f)
                       && (diffPanel.HasScheduledCoverRetrieval || diffPanel.HasLoadedCoverBeatmap);
            });
        }

        [Test]
        public void TestLayerOrderMatchesSharedContract()
        {
            var config = new EzSongSelectCardConfig();
            EzSkinEditorSongSelectCardPreviewScreen.PreviewCardDrawable previewCard = null!;

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(1, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply custom config", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });
            SelectNextSet();
            WaitForFiltering();

            AddStep("create preview card drawable", () =>
            {
                previewCard = new EzSkinEditorSongSelectCardPreviewScreen.PreviewCardDrawable(EzSongSelectCardType.GroupedDifficulty, storage, renderer, string.Empty);
                Add(previewCard);
            });

            AddAssert("real set panel layer order matches contract", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.LayerChildNames.SequenceEqual(EzCustomCardLayoutCalculator.LAYER_ORDER);
            });

            AddAssert("real difficulty panel layer order matches contract", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.LayerChildNames.SequenceEqual(EzCustomCardLayoutCalculator.LAYER_ORDER);
            });

            AddAssert("preview card layer order matches contract", () =>
                previewCard.LayerChildNames.SequenceEqual(EzCustomCardLayoutCalculator.LAYER_ORDER));
        }

        [Test]
        public void TestHeightControlsMovedFromLayoutToCardSection()
        {
            EzSongSelectCardLayoutSection layoutSection = null!;
            EzSongSelectCardComponentsSection componentsSection = null!;

            AddStep("create editor sections", () =>
            {
                layoutSection = new EzSongSelectCardLayoutSection { Width = 320 };
                componentsSection = new EzSongSelectCardComponentsSection { Width = 320 };
                Add(layoutSection);
                Add(componentsSection);
            });

            AddAssert("layout section has no height sliders", () =>
                !layoutSection.ChildrenOfType<SettingsSlider<float>>()
                              .Any(s => s.LabelText.ToString().Contains("高度") || s.LabelText.ToString().Contains("Height")));

            AddAssert("card components section owns card height slider", () =>
                componentsSection.ChildrenOfType<SettingsSlider<float>>()
                                 .Any(s => s.LabelText.ToString().Contains("高度") && s.LabelText.ToString().Contains("Height")));
        }

        [Test]
        public void TestLampStripTurnsOffWithoutLocalScore()
        {
            var config = new EzSongSelectCardConfig();
            config.GroupedDifficulty.LampStripWidth = 8f;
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

        [Test]
        public void TestHiddenSlotsResistInternalDataRefresh()
        {
            var config = new EzSongSelectCardConfig();
            config.GroupedSet.Components.First(c => c.Type == "Status").Visible = false;
            config.GroupedSet.Components.First(c => c.Type == "Spread").Visible = false;
            config.GroupedDifficulty.Components.First(c => c.Type == "Dan").Visible = false;

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(1, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply config hiding Status/Spread/Dan", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });
            SelectNextSet();
            WaitForFiltering();

            AddStep("refresh inner Status, Spread and Dan controls", () =>
            {
                var setPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().First(p => p.Item != null);
                var beatmapSet = ((GroupedBeatmapSet)setPanel.Item!.Model).BeatmapSet;
                setPanel.StatusPill!.Status = BeatmapOnlineStatus.Ranked;
                setPanel.SpreadDisplay!.BeatmapSet.Value = null;
                setPanel.SpreadDisplay!.BeatmapSet.Value = beatmapSet;

                var beatmapPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().First(p => p.Item != null);
                beatmapPanel.DanDisplay!.ApplyChartDan(new EzChartDanVerdict
                {
                    RawDan = 7.5,
                    Label = "7+",
                    KeyCount = 4,
                    DominantAxis = EzMinaSkillAxis.Stream,
                });
            });

            AddWaitStep("wait for inner state updates", 2);

            AddAssert("outer slots remain hidden (Alpha == 0)", () =>
            {
                var setPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                var beatmapPanel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return setPanel != null
                       && beatmapPanel != null
                       && setPanel.StatusPillSlot!.Alpha == 0
                       && setPanel.SpreadDisplaySlot!.Alpha == 0
                       && beatmapPanel.DanSlot!.Alpha == 0;
            });
        }

        [Test]
        public void TestPureVisualConfigUpdateSkipsRefilterAndGeometryCoalesces()
        {
            var initialConfig = new EzSongSelectCardConfig();
            initialConfig.GroupedSet.Height = 80f;

            int filterCountBeforeVisualUpdate = 0;
            EzCustomPanelBeatmapSet? setPanelBefore = null;

            AddStep("enable custom cards", () => ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true));
            AddBeatmaps(2, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply initial config", () => Carousel.ApplyCustomCardConfig(initialConfig, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });

            AddStep("capture baseline panel and filter count", () =>
            {
                filterCountBeforeVisualUpdate = Carousel.FilterCount;
                setPanelBefore = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                Assert.That(setPanelBefore, Is.Not.Null);
            });

            AddStep("apply pure visual config changes", () =>
            {
                var visualConfig = initialConfig.Clone();
                visualConfig.GroupedSet.BackgroundColour = "#334455";
                visualConfig.GroupedSet.LampStripWidth = 10f;
                visualConfig.RankLampColours["S"] = "#11FF99";
                visualConfig.GroupedSet.Components.First(c => c.Type == "Title").X = 32f;
                Carousel.ApplyCustomCardConfig(visualConfig);
            });

            AddWaitStep("wait for in-place style refresh", 4);

            AddAssert("pure visual update does not trigger refilter or rebuild panel", () =>
            {
                var setPanelAfter = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                return Carousel.FilterCount == filterCountBeforeVisualUpdate
                       && ReferenceEquals(setPanelBefore, setPanelAfter)
                       && setPanelAfter != null
                       && setPanelAfter.LampStripState.Width == 10f;
            });

            AddStep("apply consecutive geometry changes in same tick", () =>
            {
                var first = initialConfig.Clone();
                first.GroupedSet.Height = 92f;
                Carousel.ApplyCustomCardConfig(first);

                var second = initialConfig.Clone();
                second.GroupedSet.Height = 96f;
                Carousel.ApplyCustomCardConfig(second);
            });

            WaitForFiltering();

            AddAssert("consecutive geometry changes coalesce to a single refilter", () =>
                Carousel.FilterCount == filterCountBeforeVisualUpdate + 1);

            AddAssert("set panel height reflects latest geometry config", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmapSet>().FirstOrDefault(p => p.Item != null);
                return panel != null && panel.Height == 96f && panel.Item!.DrawHeight == 96f;
            });
        }

        [Test]
        public void TestPrivateStarGlyphSettingsDoNotMutateGlobalTheme()
        {
            string? originalGlobalTheme = null;
            var config = new EzSongSelectCardConfig();
            var starCfg = config.GroupedDifficulty.Components.First(c => c.Type == "StarRating");
            starCfg.X = -20f;
            starCfg.Y = 0f;
            starCfg.Size = 18f;
            starCfg.Anchor = EzCardAnchor.CentreRight;
            starCfg.Origin = EzCardAnchor.CentreRight;
            starCfg.UseThemeGlyphs = false;
            starCfg.ThemeName = "CustomCardTheme";

            AddStep("record global theme and enable custom cards", () =>
            {
                originalGlobalTheme = ezConfig.Get<string>(Ez2Setting.GameThemeName);
                ezConfig.SetValue(Ez2Setting.SongSelectCustomCardEnabled, true);
            });

            AddBeatmaps(1, fixedDifficultiesPerSet: 2);
            CreateCarousel();
            AddStep("apply config with private star glyph settings", () => Carousel.ApplyCustomCardConfig(config, enabled: true));
            ApplyToFilterAndWaitForFilter("default filter", _ => { });
            SelectNextSet();
            WaitForFiltering();

            AddAssert("star number reads private UseThemeGlyphs, ThemeName and Anchor/Origin", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                var star = panel?.ChildrenOfType<EzStarNumberText>().FirstOrDefault();
                return star != null
                       && !star.UseThemeGlyphs.Value
                       && !star.IsUsingThemeGlyphs
                       && star.ThemeName.Value == "CustomCardTheme"
                       && star.Anchor == Anchor.CentreRight
                       && star.Origin == Anchor.CentreRight;
            });

            AddAssert("global GameThemeName is unchanged", () =>
                ezConfig.Get<string>(Ez2Setting.GameThemeName) == originalGlobalTheme);

            AddStep("clear private ThemeName to follow global theme", () =>
            {
                var updated = config.Clone();
                var updatedStar = updated.GroupedDifficulty.Components.First(c => c.Type == "StarRating");
                updatedStar.ThemeName = null;
                updatedStar.UseThemeGlyphs = true;
                Carousel.ApplyCustomCardConfig(updated);
            });

            AddWaitStep("wait for style update", 4);

            AddAssert("star number follows global GameThemeName when private ThemeName is null", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                var star = panel?.ChildrenOfType<EzStarNumberText>().FirstOrDefault();
                return star != null
                       && star.UseThemeGlyphs.Value
                       && star.ThemeName.Value == originalGlobalTheme;
            });
        }
    }
}
