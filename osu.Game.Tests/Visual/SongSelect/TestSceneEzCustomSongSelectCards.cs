// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Edit.Scenes;
using osu.Game.EzOsuGame.Edit.Screens;
using osu.Game.EzOsuGame.Edit.Settings.Sections;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.EzOsuGame.Skills.Mina;
using osu.Game.EzOsuGame.UI;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Graphics.Cursor;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.Leaderboards;
using osu.Game.Overlays.Settings;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Scoring;
using osu.Game.Screens.Edit.Compose.Components;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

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
            EzSongSelectCardGeneralSection generalSection = null!;

            AddStep("create editor sections", () =>
            {
                layoutSection = new EzSongSelectCardLayoutSection { Width = 320 };
                generalSection = new EzSongSelectCardGeneralSection { Width = 320 };
                Add(layoutSection);
                Add(generalSection);
            });

            AddAssert("layout section has no height sliders", () =>
                !layoutSection.ChildrenOfType<SettingsSlider<float>>()
                              .Any(s => s.LabelText.ToString().Contains("高度") || s.LabelText.ToString().Contains("Height")));

            AddAssert("card general section owns card height slider", () =>
                generalSection.ChildrenOfType<SettingsSlider<float>>()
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

        [Test]
        public void TestVisualFactoryReturnsAllSeventeenRealDrawables()
        {
            AddStep("verify all 17 catalog keys return real drawable types", () =>
            {
                Assert.That(EzSongSelectCardElementCatalog.ALL.Length, Is.EqualTo(17));

                Assert.That(EzSongSelectCardVisualFactory.Create("Title"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Artist"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Status"), Is.InstanceOf<BeatmapSetOnlineStatusPill>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Spread"), Is.InstanceOf<PanelBeatmapSet.SpreadDisplay>());
                Assert.That(EzSongSelectCardVisualFactory.Create("LocalRank"), Is.InstanceOf<UpdateableRank>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Dan"), Is.InstanceOf<EzDisplaySkillsDan>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Difficulty"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Creator"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("KeyMode"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("StarRating"), Is.InstanceOf<EzStarNumberText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Bpm"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("Length"), Is.InstanceOf<OsuSpriteText>());
                Assert.That(EzSongSelectCardVisualFactory.Create("StarCounter"), Is.InstanceOf<StarCounter>());
                Assert.That(EzSongSelectCardVisualFactory.Create("SR"), Is.InstanceOf<EzDisplaySR>());
                Assert.That(EzSongSelectCardVisualFactory.Create("PP"), Is.InstanceOf<EzDisplayPP>());
                Assert.That(EzSongSelectCardVisualFactory.Create("KPS"), Is.InstanceOf<EzDisplayKps>());

                var tagsDrawable = EzSongSelectCardVisualFactory.Create("Tags");
                Assert.That(tagsDrawable, Is.InstanceOf<Container>());
                var tagsContainer = (Container)tagsDrawable;
                Assert.That(tagsContainer.Width, Is.EqualTo(EzSongSelectCardVisualFactory.TAGS_PREVIEW_WIDTH).Within(0.01f));
                Assert.That(tagsContainer.Width, Is.GreaterThan(0));
                Assert.That(tagsContainer.Child, Is.InstanceOf<EzDisplayTag>());
            });
        }

        [Test]
        public void TestFiveTabsAndLibraryCountsAndCardButtonInput()
        {
            SongSelectCardSceneStrategy strategy = null!;
            EzSongSelectCardLibrarySection librarySection = null!;
            int initialCount = 0;

            AddStep("setup strategy and library section", () =>
            {
                EzSongSelectCardEditorState.EnsureLoaded(storage);
                strategy = new SongSelectCardSceneStrategy();

                EzSongSelectCardEditorState.SetPreviewCardType(EzSongSelectCardType.GroupedSet);
                librarySection = new EzSongSelectCardLibrarySection { Width = 320 };
                Add(librarySection);
            });

            AddAssert("strategy exposes 5 independent tabs", () =>
            {
                var types = strategy.Sections.Select(s => s.GetType()).ToArray();
                return types.Length == 5
                       && types[0] == typeof(EzSongSelectCardGeneralSection)
                       && types[1] == typeof(EzSongSelectCardInspectorSection)
                       && types[2] == typeof(EzSongSelectCardLibrarySection)
                       && types[3] == typeof(EzSongSelectCardBackgroundSection)
                       && types[4] == typeof(EzSongSelectCardLampSection);
            });

            AddWaitStep("wait for library rebuild", 4);

            AddAssert("GroupedSet yields 4 EzComponentLibraryCardButton items with input disabled on preview", () =>
            {
                var buttons = librarySection.ChildrenOfType<EzComponentLibraryCardButton>().ToArray();
                return buttons.Length == 4
                       && buttons.All(b => b.Height == EzComponentLibraryCardButton.DEFAULT_THUMBNAIL_HEIGHT + 24)
                       && buttons.All(b => b.ChildrenOfType<EzComponentLibraryCardButton.DependencyBorrowingContainer>().All(c => !c.PropagatePositionalInputSubTree && !c.PropagateNonPositionalInputSubTree));
            });

            AddStep("record GroupedSet component count and click first card button", () =>
            {
                initialCount = EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedSet.Components.Count;
                librarySection.ChildrenOfType<EzComponentLibraryCardButton>().First().TriggerClick();
            });

            AddAssert("clicking library button adds a new component instance", () =>
                EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedSet.Components.Count == initialCount + 1);

            AddStep("switch to GroupedDifficulty", () => EzSongSelectCardEditorState.SetPreviewCardType(EzSongSelectCardType.GroupedDifficulty));
            AddWaitStep("wait for library rebuild", 4);
            AddAssert("GroupedDifficulty yields 13 card buttons", () =>
                librarySection.ChildrenOfType<EzComponentLibraryCardButton>().Count() == 13);

            AddStep("switch to FlatStandalone", () => EzSongSelectCardEditorState.SetPreviewCardType(EzSongSelectCardType.FlatStandalone));
            AddWaitStep("wait for library rebuild", 4);
            AddAssert("FlatStandalone yields 16 card buttons", () =>
                librarySection.ChildrenOfType<EzComponentLibraryCardButton>().Count() == 16);
        }

        [Test]
        public void TestSetPreviewCardTypeUpdatesSelectionBeforeEvent()
        {
            string? observedSelection = null;
            EzSongSelectCardType? observedType = null;

            AddStep("verify event ordering on SetPreviewCardType", () =>
            {
                EzSongSelectCardEditorState.EnsureLoaded(storage);
                EzSongSelectCardEditorState.SetPreviewCardType(EzSongSelectCardType.GroupedSet);

                void handler(EzSongSelectCardType type)
                {
                    observedType = type;
                    observedSelection = EzSongSelectCardEditorState.SelectedInstanceId;
                }

                EzSongSelectCardEditorState.PreviewCardTypeChanged += handler;
                try
                {
                    EzSongSelectCardEditorState.SetPreviewCardType(EzSongSelectCardType.GroupedDifficulty);
                }
                finally
                {
                    EzSongSelectCardEditorState.PreviewCardTypeChanged -= handler;
                }

                Assert.That(observedType, Is.EqualTo(EzSongSelectCardType.GroupedDifficulty));
                var diffComponents = EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedDifficulty.Components;
                Assert.That(string.IsNullOrEmpty(observedSelection) || diffComponents.Any(c => c.Id == observedSelection), Is.True);
            });
        }

        [Test]
        public void TestDifficultyTintLayerDefaultsAndToggle()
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

            AddStep("create preview card", () =>
            {
                previewCard = new EzSkinEditorSongSelectCardPreviewScreen.PreviewCardDrawable(EzSongSelectCardType.GroupedDifficulty, storage, renderer, string.Empty);
                Add(previewCard);
            });

            AddStep("apply initial config to preview", () => previewCard.ApplyConfig(config, ScoreRank.S, string.Empty));
            AddWaitStep("wait for tint update", 3);

            AddAssert("real and preview GroupedDifficulty cards show difficulty tint", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return panel != null
                       && panel.DifficultyTintState.Alpha == 1f
                       && previewCard.DifficultyTintState.Alpha == 1f;
            });

            AddStep("disable difficulty tint", () =>
            {
                var disabled = config.Clone();
                disabled.GroupedDifficulty.DifficultyTintEnabled = false;
                Carousel.ApplyCustomCardConfig(disabled);
                previewCard.ApplyConfig(disabled, ScoreRank.S, string.Empty);
            });

            AddWaitStep("wait for tint disable", 3);

            AddAssert("real and preview difficulty tint hides when disabled", () =>
            {
                var panel = Carousel.ChildrenOfType<EzCustomPanelBeatmap>().FirstOrDefault(p => p.Item != null);
                return panel != null
                       && panel.DifficultyTintState.Alpha == 0f
                       && previewCard.DifficultyTintState.Alpha == 0f;
            });
        }

        [Test]
        public void TestPreviewScreenBlueprintManualInteractions()
        {
            EzSkinEditorSongSelectCardPreviewScreen previewScreen = null!;
            ScreenStack screenStack = null!;
            string targetId = string.Empty;
            float initialX = 0f;
            float initialY = 0f;
            float initialScaleX = 1f;
            float initialScaleY = 1f;
            float initialRotation = 0f;

            AddStep("setup preview screen with known component", () =>
            {
                EzSongSelectCardEditorState.EnsureLoaded(storage);
                EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                {
                    cfg.GroupedDifficulty.Components =
                    [
                        new EzCardComponentInstance("Title", true, 40f, 12f, 28f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft, id: "test-diff-1"),
                    ];
                });

                EzSongSelectCardEditorState.SetPreviewCardType(EzSongSelectCardType.GroupedDifficulty);
                EzSongSelectCardEditorState.SelectInstance("test-diff-1");
                targetId = "test-diff-1";

                screenStack = new ScreenStack { RelativeSizeAxes = Axes.Both };
                Add(screenStack);
                screenStack.Push(previewScreen = new EzSkinEditorSongSelectCardPreviewScreen());
            });

            AddUntilStep("wait for preview screen and blueprint loaded", () =>
                previewScreen.IsLoaded
                && previewScreen.ChildrenOfType<EzSongSelectCardBlueprintContainer>().Any()
                && previewScreen.ChildrenOfType<SkinBlueprint>().Any()
                && previewScreen.ChildrenOfType<SelectionBox>().Any());

            AddWaitStep("wait for layout settle", 5);

            AddAssert("initial SelectionBox is visible after LoadComplete", () =>
            {
                var selectionBox = previewScreen.ChildrenOfType<SelectionBox>().FirstOrDefault();
                return selectionBox != null && selectionBox.IsPresent && selectionBox.Alpha > 0;
            });

            AddStep("record initial transform", () =>
            {
                var inst = EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedDifficulty.Components.First(c => c.Id == targetId);
                initialX = inst.X;
                initialY = inst.Y;
                initialScaleX = inst.ScaleX;
                initialScaleY = inst.ScaleY;
                initialRotation = inst.Rotation;
            });

            Vector2 findClearBlueprintPoint()
            {
                var bp = previewScreen.ChildrenOfType<SkinBlueprint>().First();
                var q = bp.ScreenSpaceDrawQuad;
                var controls = previewScreen.ChildrenOfType<SelectionBoxControl>().Where(b => b.IsPresent).ToArray();

                foreach (float fy in new[] { 0.5f, 0.25f, 0.75f })
                {
                    foreach (float fx in new[] { 0.2f, 0.5f, 0.8f, 0.1f, 0.9f })
                    {
                        Vector2 candidate = q.TopLeft + (q.TopRight - q.TopLeft) * fx + (q.BottomLeft - q.TopLeft) * fy;
                        if (!controls.Any(c => c.ScreenSpaceDrawQuad.Contains(candidate)))
                            return candidate;
                    }
                }

                return bp.ScreenSpaceSelectionPoint;
            }

            AddStep("click blueprint to ensure selection and drag move", () =>
            {
                Vector2 start = findClearBlueprintPoint();
                InputManager.MoveMouseTo(start);
                InputManager.Click(MouseButton.Left);
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(start + new Vector2(40f, 12f));
                InputManager.ReleaseButton(MouseButton.Left);
            });

            AddWaitStep("wait after drag move", 3);

            AddAssert("drag move updates X/Y in config", () =>
            {
                var inst = EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedDifficulty.Components.First(c => c.Id == targetId);
                return inst.X != initialX || inst.Y != initialY;
            });

            AddStep("hover blueprint for context menu", () =>
                InputManager.MoveMouseTo(findClearBlueprintPoint()));

            AddWaitStep("wait for hover state", 2);

            AddStep("right click blueprint to open context menu", () => InputManager.Click(MouseButton.Right));

            AddWaitStep("wait for context menu", 3);

            AddAssert("context menu opens with Anchor/Origin/Delete items", () =>
            {
                var contextMenu = previewScreen.ChildrenOfType<OsuContextMenuContainer>().FirstOrDefault();
                var openMenu = contextMenu?.ChildrenOfType<OsuMenu>().FirstOrDefault(m => m.State == MenuState.Open);
                var hovered = InputManager.HoveredDrawables.Select(d => d.GetType().Name).ToArray();
                Assert.That(openMenu, Is.Not.Null, $"Menu stayed closed. hovered=[{string.Join(">", hovered)}]");

                var itemTexts = openMenu!.Items.Select(i => i.Text.Value.ToString()).ToArray();
                return itemTexts.Any(t => t.Contains("Anchor") || t.Contains("锚点"))
                       && itemTexts.Any(t => t.Contains("Origin") || t.Contains("原点"))
                       && itemTexts.Any(t => t.Contains("Delete") || t.Contains("删除"));
            });

            AddStep("dismiss context menu before handle drags", () => InputManager.Key(Key.Escape));

            AddWaitStep("wait for context menu close", 2);

            AddStep("drag bottom-right scale handle", () =>
            {
                var box = previewScreen.ChildrenOfType<SelectionBox>().First();
                var scaleHandle = box.ChildrenOfType<SelectionBoxScaleHandle>().LastOrDefault();
                Assert.That(scaleHandle, Is.Not.Null, "Scale handle should exist on SelectionBox");

                Vector2 start = scaleHandle!.ScreenSpaceDrawQuad.Centre;
                InputManager.MoveMouseTo(start);
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(start + new Vector2(36f, 20f));
                InputManager.ReleaseButton(MouseButton.Left);
            });

            AddWaitStep("wait after scale drag", 3);

            AddAssert("scale handle drag updates ScaleX or ScaleY in config", () =>
            {
                var inst = EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedDifficulty.Components.First(c => c.Id == targetId);
                return inst.ScaleX != initialScaleX || inst.ScaleY != initialScaleY;
            });

            AddStep("drag rotation handle", () =>
            {
                var box = previewScreen.ChildrenOfType<SelectionBox>().First();
                var rotHandle = box.ChildrenOfType<SelectionBoxRotationHandle>().FirstOrDefault();
                Assert.That(rotHandle, Is.Not.Null, "Rotation handle should exist on SelectionBox");

                Vector2 start = rotHandle!.ScreenSpaceDrawQuad.Centre;
                InputManager.MoveMouseTo(start);
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(start + new Vector2(40f, 30f));
                InputManager.ReleaseButton(MouseButton.Left);
            });

            AddWaitStep("wait after rotation drag", 3);

            AddAssert("rotation handle drag updates Rotation in config", () =>
            {
                var inst = EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedDifficulty.Components.First(c => c.Id == targetId);
                return inst.Rotation != initialRotation;
            });

            AddStep("trigger true delete via context menu handler", () =>
            {
                var handler = previewScreen.ChildrenOfType<EzSongSelectCardSelectionHandler>().First();
                var proxy = previewScreen.ChildrenOfType<EzSongSelectCardBlueprintProxy>().First(p => p.InstanceId == targetId);
                handler.OnDeleteRequested?.Invoke([proxy.InstanceId]);
            });

            AddWaitStep("wait after delete", 3);

            AddAssert("true delete removes instance from config", () =>
                EzSongSelectCardEditorState.EnsureLoaded(storage).GroupedDifficulty.Components.All(c => c.Id != targetId));
        }
    }
}
