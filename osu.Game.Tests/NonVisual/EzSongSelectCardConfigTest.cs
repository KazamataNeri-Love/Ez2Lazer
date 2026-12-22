// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Platform;
using osu.Game.Configuration;
using osu.Game.EzOsuGame;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Edit.Scenes;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Skinning;
using osu.Game.Screens.Select;
using osu.Game.Scoring;
using osuTK.Graphics;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class EzSongSelectCardConfigTest
    {
        [Test]
        public void TestSceneStrategyMatchesNativeHudArchitecture()
        {
            var strategy = new SongSelectCardSceneStrategy();

            Assert.That(strategy.SceneType, Is.EqualTo(EzEditorSceneType.SongSelectCard));
            Assert.That(strategy.Group, Is.EqualTo(EzEditorSceneGroup.SongSelect));
            Assert.That(strategy.SupportsHudLayer, Is.True);
            Assert.That(strategy.HoverExpandsSidebar, Is.False);
            Assert.That(strategy.LayoutRoot, Is.EqualTo(EzLayoutRoot.Theme));

            var expectedSections = new[] { typeof(EzSkinEditorHudWorkspaceSection) }
                .Concat(Enum.GetValues<EzHudComponentFamily>().Select(_ => typeof(EzSkinEditorComponentLibrarySection)))
                .ToArray();

            Assert.That(strategy.Sections.Select(s => s.GetType()).ToArray(), Is.EqualTo(expectedSections));
        }

        [Test]
        public void TestLayerOptionsAndLayoutFilesAreStrictlyIsolated()
        {
            var layers = EzSkinEditorLayerOptions.For(EzEditorSceneType.SongSelectCard).Select(d => d.Layer).ToArray();
            Assert.That(layers, Is.EqualTo(new[]
            {
                EzHUDLayer.HudOff,
                EzHUDLayer.SongSelectCardSet,
                EzHUDLayer.SongSelectCardDifficulty,
                EzHUDLayer.SongSelectCardStandalone,
            }));

            Assert.That(EzSkinEditorLayerOptions.UsesEzLayoutStore(EzHUDLayer.SongSelectCardSet), Is.True);
            Assert.That(EzSkinEditorLayerOptions.UsesEzLayoutStore(EzHUDLayer.SongSelectCardDifficulty), Is.True);
            Assert.That(EzSkinEditorLayerOptions.UsesEzLayoutStore(EzHUDLayer.SongSelectCardStandalone), Is.True);

            Assert.That(EzLayoutFiles.SkinLookup(EzLayoutFiles.SONG_SELECT_CARD_SET, null)?.Lookup, Is.EqualTo(GlobalSkinnableContainers.SongSelectCardSet));
            Assert.That(EzLayoutFiles.SkinLookup(EzLayoutFiles.SONG_SELECT_CARD_DIFFICULTY, null)?.Lookup, Is.EqualTo(GlobalSkinnableContainers.SongSelectCardDifficulty));
            Assert.That(EzLayoutFiles.SkinLookup(EzLayoutFiles.SONG_SELECT_CARD_STANDALONE, null)?.Lookup, Is.EqualTo(GlobalSkinnableContainers.SongSelectCardStandalone));

            Assert.That(EzSkinEditorLayerOptions.ResolveLookup(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardSet, null)?.Lookup, Is.EqualTo(GlobalSkinnableContainers.SongSelectCardSet));
            Assert.That(EzSkinEditorLayerOptions.ResolveLookup(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardDifficulty, null)?.Lookup, Is.EqualTo(GlobalSkinnableContainers.SongSelectCardDifficulty));
            Assert.That(EzSkinEditorLayerOptions.ResolveLookup(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardStandalone, null)?.Lookup, Is.EqualTo(GlobalSkinnableContainers.SongSelectCardStandalone));
            Assert.That(EzSkinEditorLayerOptions.ResolveLookup(EzEditorSceneType.SongSelectCard, EzHUDLayer.HudOff, null), Is.Null);
        }

        [Test]
        public void TestWhitelistStrictlyIsolatesCardLayersAndOtherScenes()
        {
            Type[] commonLayers =
            [
                typeof(EzCardBackgroundElement),
                typeof(EzCardCoverElement),
                typeof(EzCardImageElement),
                typeof(EzCardLampElement),
            ];

            foreach (var layerType in commonLayers)
            {
                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardSet, layerType), Is.True);
                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardDifficulty, layerType), Is.True);
                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardStandalone, layerType), Is.True);

                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.GameplayHud, layerType), Is.False);
                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.ResultsHud, layerType), Is.False);
                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.MusicPlayerHud, layerType), Is.False);
                Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectHud, layerType), Is.False);
            }

            // Spread only in Set
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardSet, typeof(EzCardSpreadDisplay)), Is.True);
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardDifficulty, typeof(EzCardSpreadDisplay)), Is.False);
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardStandalone, typeof(EzCardSpreadDisplay)), Is.False);

            // Difficulty / Standalone info components excluded from Set
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardSet, typeof(EzCardStarRatingNumber)), Is.False);
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardDifficulty, typeof(EzCardStarRatingNumber)), Is.True);
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardStandalone, typeof(EzCardStarRatingNumber)), Is.True);

            // Title/Artist/Status allowed in Set and Standalone, excluded from Difficulty
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardSet, typeof(EzCardTitleText)), Is.True);
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardDifficulty, typeof(EzCardTitleText)), Is.False);
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardStandalone, typeof(EzCardTitleText)), Is.True);

            // Non-card HUD components excluded from SongSelectCard
            Assert.That(EzSkinEditorHudWhitelist.IsAllowed(EzEditorSceneType.SongSelectCard, EzHUDLayer.SongSelectCardSet, typeof(osu.Game.EzOsuGame.HUD.Results.EzResultsScorePanelList)), Is.False);
        }

        [Test]
        public void TestCardAnchorIsStrictlyNineGridAndNoBareFrameworkAnchorSettingSource()
        {
            Assert.That(Enum.GetValues<EzCardAnchor>().Length, Is.EqualTo(9));

            var baseType = typeof(EzCardComponentBase);
            var settingProps = baseType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                       .Where(p => p.GetCustomAttribute<SettingSourceAttribute>() != null)
                                       .ToArray();

            Assert.That(settingProps.Any(p => p.PropertyType == typeof(Bindable<Anchor>) || p.PropertyType == typeof(Anchor)), Is.False,
                "EzCardComponentBase must never expose bare osu.Framework.Graphics.Anchor as a SettingSource.");
            Assert.That(settingProps.Any(p => p.Name == nameof(EzCardComponentBase.CardAnchor) && p.PropertyType == typeof(Bindable<EzCardAnchor>)), Is.True);
            Assert.That(settingProps.Any(p => p.Name == nameof(EzCardComponentBase.CardOrigin) && p.PropertyType == typeof(Bindable<EzCardAnchor>)), Is.True);

            foreach (var anchor in Enum.GetValues<EzCardAnchor>())
            {
                var fw = EzSongSelectCardConfig.ToFrameworkAnchor(anchor);
                Assert.That(EzSongSelectCardConfig.FromFrameworkAnchor(fw), Is.EqualTo(anchor));
            }
        }

        [Test]
        public void TestDefaultLayoutsOrderAndUnifiedZeroDepth()
        {
            var setDefaults = EzSongSelectCardDefaults.CreateDefaultComponents(EzSongSelectCardType.GroupedSet);
            var diffDefaults = EzSongSelectCardDefaults.CreateDefaultComponents(EzSongSelectCardType.GroupedDifficulty);
            var standaloneDefaults = EzSongSelectCardDefaults.CreateDefaultComponents(EzSongSelectCardType.FlatStandalone);

            foreach (var group in new[] { setDefaults, diffDefaults, standaloneDefaults })
            {
                foreach (var component in group)
                {
                    Assert.That(component.Depth, Is.EqualTo(0f),
                        $"{component.GetType().Name} must use unified Depth == 0f (no hardcoded depth bucket).");
                }
            }

            Assert.That(new EzCardImageElement().Depth, Is.EqualTo(0f));

            assertDefaultChildOrder(setDefaults, expectCover: true);
            assertDefaultChildOrder(diffDefaults, expectCover: false);
            assertDefaultChildOrder(standaloneDefaults, expectCover: true);

            // GroupedDifficulty: difficulty tint enabled by default, no Cover by default
            var diffBg = diffDefaults.OfType<EzCardBackgroundElement>().Single();
            Assert.That(diffBg.DifficultyTintEnabled.Value, Is.True);
        }

        private static void assertDefaultChildOrder(Drawable[] components, bool expectCover)
        {
            int bgIndex = Array.FindIndex(components, c => c is EzCardBackgroundElement);
            int coverIndex = Array.FindIndex(components, c => c is EzCardCoverElement);
            int imageIndex = Array.FindIndex(components, c => c is EzCardImageElement);
            int lampIndex = Array.FindIndex(components, c => c is EzCardLampElement);
            int firstInfoIndex = Array.FindIndex(components, c => c is not (EzCardBackgroundElement or EzCardCoverElement or EzCardImageElement or EzCardLampElement));

            Assert.That(bgIndex, Is.EqualTo(0));
            Assert.That(lampIndex, Is.GreaterThan(bgIndex));
            Assert.That(firstInfoIndex, Is.GreaterThan(lampIndex));

            if (expectCover)
            {
                Assert.That(coverIndex, Is.GreaterThan(bgIndex));
                Assert.That(coverIndex, Is.LessThan(lampIndex));
            }
            else
            {
                Assert.That(coverIndex, Is.EqualTo(-1));
            }

            if (imageIndex >= 0)
            {
                Assert.That(imageIndex, Is.GreaterThan(coverIndex >= 0 ? coverIndex : bgIndex));
                Assert.That(imageIndex, Is.LessThan(lampIndex));
            }
        }

        [Test]
        public void TestImagePathHelperStripsPrefixAndRejectsTraversal()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"ez-card-path-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                var storage = new NativeStorage(tempDir);
                string root = Path.Combine(tempDir, EzModifyPath.SONG_SELECT_PATH.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.Combine(root, "sub"));
                File.WriteAllBytes(Path.Combine(root, "a.png"), [1, 2, 3]);
                File.WriteAllBytes(Path.Combine(root, "sub", "b.png"), [1, 2, 3]);
                File.WriteAllBytes(Path.Combine(root, "ignore.jpg"), [1, 2, 3]);

                var available = EzSongSelectCardPathHelper.ListAvailableBackgrounds(storage);
                Assert.That(available, Is.EqualTo(new[] { "a.png", "sub/b.png" }));

                Assert.That(EzSongSelectCardPathHelper.ResolveSafeBackgroundRelativePath(storage, "sub/b.png"),
                    Is.EqualTo($"{EzModifyPath.SONG_SELECT_PATH}/sub/b.png"));
                Assert.That(EzSongSelectCardPathHelper.ResolveSafeBackgroundRelativePath(storage, "../secret.png"), Is.Null);
                Assert.That(EzSongSelectCardPathHelper.ResolveSafeBackgroundRelativePath(storage, "sub/../../secret.png"), Is.Null);
                Assert.That(EzSongSelectCardPathHelper.ResolveSafeBackgroundRelativePath(storage, $"{EzModifyPath.SONG_SELECT_PATH}/a.png"), Is.Null);
                Assert.That(EzSongSelectCardPathHelper.ResolveSafeBackgroundRelativePath(storage, "/abs/a.png"), Is.Null);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void TestLayoutConfigSerializeRoundTripAndClamp()
        {
            var defaults = new EzSongSelectLayoutConfig();
            Assert.That(defaults.SetCardHeight, Is.EqualTo(80f));
            Assert.That(defaults.DifficultyCardHeight, Is.EqualTo(60f));
            Assert.That(defaults.SingleCardHeight, Is.EqualTo(80f));
            Assert.That(defaults.SelectedAnimationOffset, Is.EqualTo(0f));

            var config = new EzSongSelectCardConfig
            {
                Layout = new EzSongSelectLayoutConfig
                {
                    SetCardHeight = 104f,
                    DifficultyCardHeight = 72f,
                    SingleCardHeight = 96f,
                    SelectedAnimationOffset = 18f,
                    SpacingSetToSet = 12f,
                    SpacingSetToDifficulty = 6f,
                    SpacingDifficultyToDifficulty = 3f,
                    SpacingDifficultyToSet = 9f,
                    SpacingSingleToSingle = 8f,
                    GroupedXOffsetMode = EzSongSelectCardXOffsetMode.Linear,
                    GroupedXOffsetBase = 10f,
                    GroupedXOffsetFactor = 2.5f,
                    GroupedDifficultyXOffsetMode = EzSongSelectCardXOffsetMode.Parabolic,
                    GroupedDifficultyXOffsetBase = 22f,
                    GroupedDifficultyXOffsetFactor = 0.75f,
                    GroupedDifficultySelectedAnimationOffset = 14f,
                    FlatXOffsetMode = EzSongSelectCardXOffsetMode.Parabolic,
                    FlatXOffsetBase = -5f,
                    FlatXOffsetFactor = 0.5f,
                },
            };

            var cloned = config.Layout.Clone();
            Assert.That(cloned.SetCardHeight, Is.EqualTo(104f));
            Assert.That(cloned.DifficultyCardHeight, Is.EqualTo(72f));
            Assert.That(cloned.SingleCardHeight, Is.EqualTo(96f));
            Assert.That(cloned.SelectedAnimationOffset, Is.EqualTo(18f));
            Assert.That(cloned.GroupedDifficultyXOffsetBase, Is.EqualTo(22f));
            Assert.That(cloned.GroupedDifficultySelectedAnimationOffset, Is.EqualTo(14f));

            var parsed = EzSongSelectCardConfig.Parse(config.Serialize());
            Assert.That(parsed.Layout.SetCardHeight, Is.EqualTo(104f));
            Assert.That(parsed.Layout.DifficultyCardHeight, Is.EqualTo(72f));
            Assert.That(parsed.Layout.SingleCardHeight, Is.EqualTo(96f));
            Assert.That(parsed.Layout.SelectedAnimationOffset, Is.EqualTo(18f));
            Assert.That(parsed.Layout.SpacingSetToSet, Is.EqualTo(12f));
            Assert.That(parsed.Layout.GroupedXOffsetMode, Is.EqualTo(EzSongSelectCardXOffsetMode.Linear));
            Assert.That(parsed.Layout.GroupedDifficultyXOffsetMode, Is.EqualTo(EzSongSelectCardXOffsetMode.Parabolic));
            Assert.That(parsed.Layout.GroupedDifficultyXOffsetBase, Is.EqualTo(22f));
            Assert.That(parsed.Layout.GroupedDifficultyXOffsetFactor, Is.EqualTo(0.75f));
            Assert.That(parsed.Layout.GroupedDifficultySelectedAnimationOffset, Is.EqualTo(14f));
            Assert.That(parsed.Layout.FlatXOffsetMode, Is.EqualTo(EzSongSelectCardXOffsetMode.Parabolic));

            parsed.Layout.SetCardHeight = 5f;
            parsed.Layout.DifficultyCardHeight = 999f;
            parsed.Layout.SingleCardHeight = float.NaN;
            parsed.Layout.SelectedAnimationOffset = 9999f;
            parsed.Layout.GroupedDifficultySelectedAnimationOffset = -9999f;
            parsed.Layout.SpacingSetToSet = 9999f;
            parsed.Normalize();
            Assert.That(parsed.Layout.SetCardHeight, Is.EqualTo(EzSongSelectCardConfig.MIN_CARD_HEIGHT));
            Assert.That(parsed.Layout.DifficultyCardHeight, Is.EqualTo(EzSongSelectCardConfig.MAX_CARD_HEIGHT));
            Assert.That(parsed.Layout.SingleCardHeight, Is.EqualTo(80f));
            Assert.That(parsed.Layout.SelectedAnimationOffset, Is.EqualTo(1000f));
            Assert.That(parsed.Layout.GroupedDifficultySelectedAnimationOffset, Is.EqualTo(-1000f));
            Assert.That(parsed.Layout.SpacingSetToSet, Is.EqualTo(EzSongSelectCardConfig.MAX_SPACING));
        }

        [Test]
        public void TestCustomCardOffsetComposesSelectionStateAndConfiguredAnimationOffset()
        {
            float selected = EzCustomCardLayoutCalculator.CalculatePanelXOffset(
                EzSongSelectCardXOffsetMode.Linear,
                baseOffset: 30f,
                factor: 4f,
                defaultPanelXOffset: 20f,
                distanceIndex: 2f,
                selectedAnimationOffset: 12f,
                isSelectedOrExpanded: true,
                isKeyboardSelected: true,
                isDifficultyOrStandalone: false);

            float unselected = EzCustomCardLayoutCalculator.CalculatePanelXOffset(
                EzSongSelectCardXOffsetMode.Linear,
                baseOffset: 30f,
                factor: 4f,
                defaultPanelXOffset: 20f,
                distanceIndex: 2f,
                selectedAnimationOffset: 12f,
                isSelectedOrExpanded: false,
                isKeyboardSelected: false,
                isDifficultyOrStandalone: false);

            Assert.That(selected, Is.EqualTo(50f).Within(0.01f));
            Assert.That(unselected, Is.EqualTo(163f).Within(0.01f));
        }

        [Test]
        public void TestGroupedSetAndDifficultyOffsetsAreIndependent()
        {
            var layout = new EzSongSelectLayoutConfig
            {
                GroupedXOffsetMode = EzSongSelectCardXOffsetMode.Linear,
                GroupedXOffsetBase = 10f,
                GroupedXOffsetFactor = 2f,
                SelectedAnimationOffset = 5f,
                GroupedDifficultyXOffsetMode = EzSongSelectCardXOffsetMode.Linear,
                GroupedDifficultyXOffsetBase = 40f,
                GroupedDifficultyXOffsetFactor = 3f,
                GroupedDifficultySelectedAnimationOffset = 20f,
            };

            float setOffset = EzCustomCardLayoutCalculator.CalculateConfiguredPanelXOffset(
                layout,
                EzSongSelectCardType.GroupedSet,
                defaultPanelXOffset: 20f,
                distanceIndex: 1f,
                isSelectedOrExpanded: true,
                isKeyboardSelected: true);

            float difficultyOffset = EzCustomCardLayoutCalculator.CalculateConfiguredPanelXOffset(
                layout,
                EzSongSelectCardType.GroupedDifficulty,
                defaultPanelXOffset: 60f,
                distanceIndex: 1f,
                isSelectedOrExpanded: true,
                isKeyboardSelected: true);

            Assert.That(setOffset, Is.EqualTo(17f).Within(0.01f));
            Assert.That(difficultyOffset, Is.EqualTo(63f).Within(0.01f));
        }

        [Test]
        public void TestCardBackgroundElementNoLongerExposesCardHeight()
        {
            var bgType = typeof(EzCardBackgroundElement);
            Assert.That(bgType.GetProperty("CardHeight", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance), Is.Null);
            Assert.That(bgType.GetProperty(nameof(EzCardBackgroundElement.CornerRadius), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), Is.Not.Null);
            Assert.That(bgType.GetProperty(nameof(EzCardBackgroundElement.BackgroundColour), BindingFlags.Public | BindingFlags.Instance), Is.Not.Null);
            Assert.That(bgType.GetProperty(nameof(EzCardBackgroundElement.DifficultyTintEnabled), BindingFlags.Public | BindingFlags.Instance), Is.Not.Null);
            Assert.That(bgType.GetProperty(nameof(EzCardBackgroundElement.DifficultyTintOpacity), BindingFlags.Public | BindingFlags.Instance), Is.Not.Null);
        }

        [Test]
        public void TestCardImagePathUsesDropdownSelector()
        {
            var property = typeof(EzCardImageElement).GetProperty(nameof(EzCardImageElement.ImagePath), BindingFlags.Public | BindingFlags.Instance);
            var source = property?.GetCustomAttribute<SettingSourceAttribute>();

            Assert.That(source, Is.Not.Null);
            Assert.That(source!.SettingControlType, Is.EqualTo(typeof(EzCardImageElement.CardImageSelectorControl)));
        }

        [Test]
        public void TestCardLampIidxAnimationFrameMapping()
        {
            var baseColour = (Colour4)Color4.White;

            var normal = EzCardLampElement.GetIidxAnimationColours(ScoreRank.D, baseColour);
            Assert.That(normal, Has.Count.EqualTo(2));
            Assert.That(normal[1].R, Is.EqualTo(normal[0].R * 0.8f).Within(0.001f));
            Assert.That(normal[1].G, Is.EqualTo(normal[0].G * 0.8f).Within(0.001f));
            Assert.That(normal[1].B, Is.EqualTo(normal[0].B * 0.8f).Within(0.001f));

            Assert.That(EzCardLampElement.GetIidxAnimationColours(ScoreRank.F, baseColour), Has.Count.EqualTo(2));
            Assert.That(EzCardLampElement.GetIidxAnimationColours(ScoreRank.X, baseColour), Has.Count.EqualTo(2));
            Assert.That(EzCardLampElement.GetIidxAnimationColours(ScoreRank.XH, baseColour), Has.Count.EqualTo(3));
        }

        [Test]
        public void TestCardLampAnimationSettingsAreExposed()
        {
            Assert.That(typeof(EzCardLampElement).GetProperty(nameof(EzCardLampElement.AnimationMode))?.GetCustomAttribute<SettingSourceAttribute>(), Is.Not.Null);
            Assert.That(typeof(EzCardLampElement).GetProperty(nameof(EzCardLampElement.AnimationCycleDurationMs))?.GetCustomAttribute<SettingSourceAttribute>(), Is.Not.Null);
        }

        [Test]
        public void TestCardLampAnimationSamplingCapsUpdatesWithoutChangingFastCycleResolution()
        {
            Assert.That(EzCardLampElement.GetAnimationSampleInterval(600), Is.EqualTo(1000.0 / 60).Within(0.001));
            Assert.That(EzCardLampElement.GetAnimationSampleInterval(50), Is.EqualTo(12.5).Within(0.001));
            Assert.That(EzCardLampElement.GetAnimationSampleInterval(0), Is.EqualTo(1000.0 / 60).Within(0.001));
        }
    }
}
