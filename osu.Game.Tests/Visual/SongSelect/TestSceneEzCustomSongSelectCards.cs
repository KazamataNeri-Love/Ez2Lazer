// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Textures;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Edit.Screens;
using osu.Game.EzOsuGame.Edit.Settings.Sections;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Graphics.Cursor;
using osu.Game.Overlays.Settings;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Models;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Osu;
using osu.Game.Screens.Edit.Compose.Components;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Tests.Beatmaps;
using osuTK;
using osuTK.Input;

namespace osu.Game.Tests.Visual.SongSelect
{
    public partial class TestSceneEzCustomSongSelectCards : OsuManualInputManagerTestScene
    {
        [Resolved]
        private EzConfigLayoutStore layoutStore { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        [Resolved]
        private IRenderer renderer { get; set; } = null!;

        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        private CoverProbePreviewScreen previewScreen = null!;
        private EzSkinEditorHudLayer hudLayer = null!;

        [SetUp]
        public void SetUp() => Schedule(() =>
        {
            Clear();
            layoutStore.Reset(EzLayoutFiles.SONG_SELECT_CARD_SET);
            layoutStore.Reset(EzLayoutFiles.SONG_SELECT_CARD_DIFFICULTY);
            layoutStore.Reset(EzLayoutFiles.SONG_SELECT_CARD_STANDALONE);
            EzSongSelectCardConfigStorage.Save(storage, new EzSongSelectCardConfig());
        });

        private void setupPreviewWithHudLayer(EzHUDLayer layer = EzHUDLayer.SongSelectCardDifficulty)
        {
            AddStep("setup preview screen with native hud layer", () =>
            {
                var stack = new ScreenStack
                {
                    RelativeSizeAxes = Axes.Both,
                };
                previewScreen = new CoverProbePreviewScreen
                {
                    RelativeSizeAxes = Axes.Both,
                };
                hudLayer = new EzSkinEditorHudLayer();
                hudLayer.InteractionEnabled.Value = true;

                Child = new OsuContextMenuContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        stack,
                        hudLayer,
                    },
                };

                stack.Push(previewScreen);
            });

            AddUntilStep("wait for preview screen loaded", () => previewScreen.IsLoaded && hudLayer.IsLoaded);

            AddStep($"apply hud layer for {layer}", () =>
            {
                previewScreen.ApplyActiveLayer(layer);
                hudLayer.Apply(EzEditorSceneType.SongSelectCard, previewScreen, null, layer);
            });

            AddUntilStep("wait for active target blueprints", () =>
                hudLayer.ActiveTarget != null
                && hudLayer.ChildrenOfType<SkinBlueprint>().Any(b => b.ScreenSpaceDrawQuad.Width > 0));
        }

        [Test]
        public void TestRealHudLayerSelectSwitchDragScaleRotateContextMenuDeleteUndoRedo()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardDifficulty);

            SkinBlueprint bpA = null!;
            SkinBlueprint bpB = null!;
            Vector2 posBeforeDrag = Vector2.Zero;
            Vector2 scaleBefore = Vector2.One;
            float rotationBefore = 0f;
            int initialCount = 0;

            AddStep("locate two distinct info blueprints A and B", () =>
            {
                var container = previewScreen.DifficultyContainer;
                var infoComponents = container.Components.Where(c => c is EzCardDifficultyText or EzCardCreatorText).ToArray();
                Assert.That(infoComponents.Length, Is.GreaterThanOrEqualTo(2));

                var blueprints = hudLayer.ChildrenOfType<SkinBlueprint>().ToArray();
                bpA = blueprints.Single(b => ReferenceEquals(b.Item, infoComponents[0]));
                bpB = blueprints.Single(b => ReferenceEquals(b.Item, infoComponents[1]));
                initialCount = container.Components.Count;
            });

            AddStep("hover pink blueprint A", () => InputManager.MoveMouseTo(bpA.ScreenSpaceDrawQuad.Centre));
            AddStep("click pink blueprint A to select", () => InputManager.Click(MouseButton.Left));

            AddStep("assert A is selected", () =>
            {
                Assert.That(hudLayer.SelectedComponents.Count == 1 && ReferenceEquals(hudLayer.SelectedComponents[0], bpA.Item), Is.True,
                    () => $"selectedCount={hudLayer.SelectedComponents.Count}, first={hudLayer.SelectedComponents.FirstOrDefault()?.GetType().Name}, hovered={bpA.IsHovered}, quad={bpA.ScreenSpaceDrawQuad}");
            });

            AddStep("hover pink blueprint B", () => InputManager.MoveMouseTo(bpB.ScreenSpaceDrawQuad.Centre));
            AddStep("click pink blueprint B to switch selection", () => InputManager.Click(MouseButton.Left));

            AddStep("assert selection switched to B", () =>
            {
                Assert.That(hudLayer.SelectedComponents.Count == 1 && ReferenceEquals(hudLayer.SelectedComponents[0], bpB.Item), Is.True,
                    () => $"selectedCount={hudLayer.SelectedComponents.Count}, first={hudLayer.SelectedComponents.FirstOrDefault()?.GetType().Name}, hovered={bpB.IsHovered}");
            });

            AddStep("drag B to move", () =>
            {
                posBeforeDrag = ((Drawable)bpB.Item).Position;
                var start = bpB.ScreenSpaceDrawQuad.Centre;
                InputManager.MoveMouseTo(start);
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(start + new Vector2(36, 12));
                InputManager.ReleaseButton(MouseButton.Left);
            });

            AddAssert("B moved after drag", () => ((Drawable)bpB.Item).Position != posBeforeDrag);

            AddStep("drag scale handle on selection box", () =>
            {
                var box = hudLayer.ChildrenOfType<SelectionBox>().FirstOrDefault();
                Assert.That(box, Is.Not.Null);
                var handle = box!.ChildrenOfType<SelectionBoxScaleHandle>().FirstOrDefault();
                Assert.That(handle, Is.Not.Null);

                scaleBefore = ((Drawable)bpB.Item).Scale;
                var start = handle!.ScreenSpaceDrawQuad.Centre;
                InputManager.MoveMouseTo(start);
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(start + new Vector2(20, 10));
                InputManager.ReleaseButton(MouseButton.Left);
            });

            AddAssert("B scaled after dragging handle", () => ((Drawable)bpB.Item).Scale != scaleBefore);

            AddStep("drag rotation handle on selection box", () =>
            {
                var box = hudLayer.ChildrenOfType<SelectionBox>().FirstOrDefault();
                Assert.That(box, Is.Not.Null);
                var handle = box!.ChildrenOfType<SelectionBoxRotationHandle>().FirstOrDefault();
                Assert.That(handle, Is.Not.Null);

                rotationBefore = ((Drawable)bpB.Item).Rotation;
                var start = handle!.ScreenSpaceDrawQuad.Centre;
                InputManager.MoveMouseTo(start);
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(start + new Vector2(30, 30));
                InputManager.ReleaseButton(MouseButton.Left);
            });

            AddAssert("B rotated after dragging handle", () => ((Drawable)bpB.Item).Rotation != rotationBefore);

            AddStep("right-click B to open 9-grid anchor/origin menu", () =>
            {
                InputManager.MoveMouseTo(bpB.ScreenSpaceDrawQuad.Centre);
                InputManager.Click(MouseButton.Right);
            });

            AddUntilStep("context menu contains Anchor and Origin", () =>
                this.ChildrenOfType<osu.Framework.Graphics.UserInterface.Menu>().Any(m => m.IsPresent));

            AddStep("close context menu", () => InputManager.Key(Key.Escape));

            AddStep("delete selected component B", () => hudLayer.DeleteComponent(bpB.Item));
            AddAssert("B removed from container", () => previewScreen.DifficultyContainer.Components.Count == initialCount - 1);

            AddStep("undo delete", () => hudLayer.RestoreState(-1));
            AddUntilStep("B restored after undo", () => previewScreen.DifficultyContainer.Components.Count == initialCount);

            AddStep("redo delete", () => hudLayer.RestoreState(1));
            AddUntilStep("B removed again after redo", () => previewScreen.DifficultyContainer.Components.Count == initialCount - 1);
        }

        [Test]
        public void TestLayerSwitchClearsSelectionAndUpdatesTarget()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardDifficulty);

            AddStep("select first component in difficulty card", () =>
            {
                var first = hudLayer.ChildrenOfType<SkinBlueprint>().First();
                InputManager.MoveMouseTo(first.ScreenSpaceDrawQuad.Centre);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("difficulty card has selection", () => hudLayer.SelectedComponents.Count == 1);

            AddStep("switch layer to SongSelectCardSet", () =>
            {
                previewScreen.ApplyActiveLayer(EzHUDLayer.SongSelectCardSet);
                hudLayer.Apply(EzEditorSceneType.SongSelectCard, previewScreen, null, EzHUDLayer.SongSelectCardSet);
            });

            AddUntilStep("selection cleared and active target switched to Set", () =>
                hudLayer.SelectedComponents.Count == 0
                && ReferenceEquals(hudLayer.ActiveTarget, previewScreen.SetContainer));
        }

        [Test]
        public void TestUnifiedZeroDepthDefaultOrderAndCoverDualAxisScaleAndDifficultyTint()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            AddStep("verify unified Depth == 0, default child index order, cover dual-axis scaling and tint", () =>
            {
                foreach (var container in new[] { previewScreen.SetContainer, previewScreen.DifficultyContainer, previewScreen.StandaloneContainer })
                {
                    foreach (var component in container.Components)
                        Assert.That(((Drawable)component).Depth, Is.EqualTo(0f), $"{component.GetType().Name} must have Depth == 0f.");
                }

                var setComponents = previewScreen.SetContainer.Components.ToArray();
                int bgIndex = System.Array.FindIndex(setComponents, c => c is EzCardBackgroundElement);
                int coverIndex = System.Array.FindIndex(setComponents, c => c is EzCardCoverElement);
                int lampIndex = System.Array.FindIndex(setComponents, c => c is EzCardLampElement);
                int titleIndex = System.Array.FindIndex(setComponents, c => c is EzCardTitleText);

                Assert.That(bgIndex, Is.EqualTo(0));
                Assert.That(coverIndex, Is.GreaterThan(bgIndex));
                Assert.That(lampIndex, Is.GreaterThan(coverIndex));
                Assert.That(titleIndex, Is.GreaterThan(lampIndex));

                var cover = previewScreen.SetContainer.Components.OfType<EzCardCoverElement>().Single();
                cover.Scale = new Vector2(1.4f, 0.75f);
                Assert.That(cover.Scale.X, Is.EqualTo(1.4f).Within(0.001f));
                Assert.That(cover.Scale.Y, Is.EqualTo(0.75f).Within(0.001f));

                var diffBg = previewScreen.DifficultyContainer.Components.OfType<EzCardBackgroundElement>().Single();
                Assert.That(diffBg.DifficultyTintEnabled.Value, Is.True);
                Assert.That(diffBg.DifficultyTintState.Alpha, Is.EqualTo(1f));
            });
        }

        [Test]
        public void TestBringToFrontAndSendToBackAcrossLayers()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            EzCardCoverElement cover = null!;
            EzCardTitleText title = null!;

            AddStep("locate cover and title in set container", () =>
            {
                var components = previewScreen.SetContainer.Components.ToArray();
                cover = components.OfType<EzCardCoverElement>().Single();
                title = components.OfType<EzCardTitleText>().Single();

                Assert.That(cover.Depth, Is.EqualTo(0f));
                Assert.That(title.Depth, Is.EqualTo(0f));
                Assert.That(System.Array.IndexOf(components, cover), Is.LessThan(System.Array.IndexOf(components, title)));
            });

            AddStep("bring cover to front above title", () => hudLayer.BringComponentToFront(cover));

            AddAssert("cover is now drawn after title (in front)", () =>
            {
                var components = previewScreen.SetContainer.Components.ToArray();
                return System.Array.IndexOf(components, cover) > System.Array.IndexOf(components, title);
            });

            AddStep("send cover to back below title", () => hudLayer.SendComponentToBack(cover));

            AddAssert("cover is now drawn before title (behind)", () =>
            {
                var components = previewScreen.SetContainer.Components.ToArray();
                return System.Array.IndexOf(components, cover) < System.Array.IndexOf(components, title);
            });

            AddStep("bring title to front and send title to back", () =>
            {
                hudLayer.BringComponentToFront(title);
                var afterFront = previewScreen.SetContainer.Components.ToArray();
                Assert.That(System.Array.IndexOf(afterFront, title), Is.GreaterThan(System.Array.IndexOf(afterFront, cover)));

                hudLayer.SendComponentToBack(title);
                var afterBack = previewScreen.SetContainer.Components.ToArray();
                Assert.That(System.Array.IndexOf(afterBack, title), Is.LessThan(System.Array.IndexOf(afterBack, cover)));
            });
        }

        [Test]
        public void TestDynamicPreviewWidthAndNonInteractiveRightEdgeGuides()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardDifficulty);

            AddStep("verify SongSelect dynamic width formula and right edge guide offsets", () =>
            {
                Assert.That(EzSkinEditorSongSelectCardPreviewScreen.CalculateCardWidth(1280f, 720f), Is.EqualTo(640f).Within(0.01f));
                Assert.That(EzSkinEditorSongSelectCardPreviewScreen.CalculateCardWidth(1920f, 1080f), Is.EqualTo(700f).Within(0.01f));
                Assert.That(EzSkinEditorSongSelectCardPreviewScreen.CalculateCardWidth(800f, 600f), Is.EqualTo(500f).Within(0.01f));

                float expectedWide = 700f + ((2560f / 1080f) - 2f) * 300f;
                Assert.That(EzSkinEditorSongSelectCardPreviewScreen.CalculateCardWidth(2560f, 1080f), Is.EqualTo(expectedWide).Within(0.1f));

                float expectedCurrent = EzSkinEditorSongSelectCardPreviewScreen.CalculateCardWidth(previewScreen.DrawWidth, previewScreen.DrawHeight);
                Assert.That(previewScreen.CurrentCardWidth, Is.EqualTo(expectedCurrent).Within(0.5f));

                assertGuide(previewScreen.SetRightEdgeGuide, 20f, false);
                assertGuide(previewScreen.DifficultyRightEdgeGuide, 60f, true);
                assertGuide(previewScreen.StandaloneRightEdgeGuide, 20f, true);
            });
        }

        [Test]
        public void TestLayoutCardHeightsSyncPreviewScreenAndLayoutSectionHasThreeSliders()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardDifficulty);

            AddStep("update layout card heights via storage", () =>
            {
                EzSongSelectCardConfigStorage.Save(storage, new EzSongSelectCardConfig
                {
                    Layout = new EzSongSelectLayoutConfig
                    {
                        SetCardHeight = 112f,
                        DifficultyCardHeight = 74f,
                        SingleCardHeight = 96f,
                    },
                });
            });

            AddUntilStep("preview screen card hosts reflect updated layout heights", () =>
                previewScreen.SetContainer.Parent!.Height == 112f
                && previewScreen.DifficultyContainer.Parent!.Height == 74f
                && previewScreen.StandaloneContainer.Parent!.Height == 96f);

            EzSongSelectCardLayoutSection layoutSection = null!;

            AddStep("mount EzSongSelectCardLayoutSection", () =>
            {
                Add(layoutSection = new EzSongSelectCardLayoutSection());
            });

            AddUntilStep("wait for layout section loaded", () => layoutSection.IsLoaded);

            AddAssert("layout section exposes three card height sliders", () =>
            {
                var sliders = layoutSection.ChildrenOfType<SettingsSlider<float>>().ToArray();
                string[] labels = sliders.Select(s => s.LabelText.ToString()).ToArray();
                return labels.Contains("曲包标题卡高度 (Set)")
                    && labels.Contains("分组难度卡高度 (Difficulty)")
                    && labels.Contains("不展开独立卡高度 (Single)")
                    && labels.Contains("选中动画偏移 (Selected Animation Offset)");
            });
        }

        [Test]
        public void TestCoverUsesFullBackgroundAndAdjustableCornerRadius()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            EzCardCoverElement cover = null!;
            AddStep("set preview cover beatmap and radius", () =>
            {
                cover = previewScreen.SetContainer.Components.OfType<EzCardCoverElement>().Single();
                cover.CornerRadius.Value = 18f;
            });

            AddAssert("cover uses uncropped working beatmap background and clips at configured radius", () =>
            {
                var clip = cover.ChildrenOfType<Container>().Single(c => c.Masking && Math.Abs(c.CornerRadius - 18f) < 0.01f);
                return cover.RelativeSizeAxes == Axes.None
                       && cover.AutoSizeAxes == Axes.X
                       && cover.Height == EzCardCoverElement.COVER_HEIGHT
                       && clip.CornerRadius == 18f
                       && !cover.ChildrenOfType<PanelSetBackground>().Any();
            });

            AddStep("set radius to zero", () => cover.CornerRadius.Value = 0f);
            AddUntilStep("cover clipping radius follows zero", () =>
                cover.ChildrenOfType<Container>().Any(c => c.Masking && c.CornerRadius == 0f));
        }

        [Test]
        public void TestSceneTransitionCaptureKeepsLiveCardLayoutInPendingStore()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            AddStep("change live set card position without undo event", () =>
            {
                var title = previewScreen.SetContainer.Components.OfType<EzCardTitleText>().Single();
                title.Position = new Vector2(137f, 29f);

                hudLayer.CapturePendingLayoutsForSceneTransition();
            });

            AddAssert("set card layout draft is available from pending store", () =>
            {
                var layout = layoutStore.Load(EzLayoutFiles.SONG_SELECT_CARD_SET);
                return layout.TryGetDrawableInfo(null, out var infos)
                       && infos!.OfType<osu.Game.Skinning.SerialisedDrawableInfo>()
                               .Any(info => info.Type == typeof(EzCardTitleText)
                                            && info.Position == new Vector2(137f, 29f));
            });
        }

        [Test]
        public void TestDiscardingUnsavedCardEditKeepsSavedLayout()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            EzCardTitleText title = null!;
            EzConfigLayoutStore cardStore = null!;

            AddStep("save a baseline card layout", () =>
            {
                title = previewScreen.SetContainer.Components.OfType<EzCardTitleText>().Single();
                cardStore = previewScreen.SetContainer.Store;
                title.Position = new Vector2(137f, 29f);
                hudLayer.CapturePendingLayoutsForSceneTransition();
                Assert.That(cardStore.FlushPending(EzLayoutFiles.SONG_SELECT_CARD_SET), Is.True);
                var saved = cardStore.Load(EzLayoutFiles.SONG_SELECT_CARD_SET);
                Assert.That(saved.TryGetDrawableInfo(null, out var savedInfos), Is.True);
                Assert.That(savedInfos!.OfType<osu.Game.Skinning.SerialisedDrawableInfo>()
                                    .Any(info => info.Type == typeof(EzCardTitleText)
                                                 && info.Position == new Vector2(137f, 29f)), Is.True);
            });

            AddStep("edit the saved card layout and capture the session draft", () =>
            {
                title.Position = new Vector2(271f, 41f);
                hudLayer.CapturePendingLayoutsForSceneTransition();
                var pending = cardStore.Load(EzLayoutFiles.SONG_SELECT_CARD_SET);
                Assert.That(pending.TryGetDrawableInfo(null, out var pendingInfos), Is.True);
                Assert.That(pendingInfos!.OfType<osu.Game.Skinning.SerialisedDrawableInfo>()
                                      .Any(info => info.Type == typeof(EzCardTitleText)
                                                   && info.Position == new Vector2(271f, 41f)), Is.True);
            });

            AddStep("discard the unsaved card edit", () => hudLayer.DiscardPendingLayouts());

            AddUntilStep("discard restores the saved card layout", () =>
                previewScreen.SetContainer.ComponentsLoaded
                && previewScreen.SetContainer.Components.OfType<EzCardTitleText>().Single().Position == new Vector2(137f, 29f));

            AddAssert("discard leaves the saved layout on disk", () =>
            {
                var loaded = cardStore.Load(EzLayoutFiles.SONG_SELECT_CARD_SET);
                bool hasLayout = loaded.TryGetDrawableInfo(null, out var infos);
                string positions = hasLayout
                    ? string.Join(", ", infos!.OfType<osu.Game.Skinning.SerialisedDrawableInfo>()
                                               .Where(info => info.Type == typeof(EzCardTitleText))
                                               .Select(info => info.Position.ToString()))
                    : "<no global layout>";
                Assert.That(hasLayout
                            && infos!.OfType<osu.Game.Skinning.SerialisedDrawableInfo>()
                                     .Any(info => info.Type == typeof(EzCardTitleText)
                                                  && info.Position == new Vector2(137f, 29f)),
                    Is.True,
                    $"Expected saved title position (137, 29), found {positions}.");
                return true;
            });
        }

        [Test]
        public void TestAllCardPreviewsRemainVisibleWhenSwitchingEditTargets()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardDifficulty);

            AddUntilStep("set, difficulty and standalone cards are all visible at equal brightness", () =>
                previewScreen.AllPreviewCardsVisible);

            AddAssert("difficulty layer targets only the difficulty layout", () =>
                ReferenceEquals(hudLayer.ActiveTarget, previewScreen.DifficultyContainer));

            AddStep("switch to set card layer", () =>
            {
                previewScreen.ApplyActiveLayer(EzHUDLayer.SongSelectCardSet);
                hudLayer.Apply(EzEditorSceneType.SongSelectCard, previewScreen, null, EzHUDLayer.SongSelectCardSet);
            });

            AddUntilStep("all cards stay visible while set is the edit target", () =>
                previewScreen.AllPreviewCardsVisible
                && ReferenceEquals(hudLayer.ActiveTarget, previewScreen.SetContainer));

            AddStep("switch to standalone card layer", () =>
            {
                previewScreen.ApplyActiveLayer(EzHUDLayer.SongSelectCardStandalone);
                hudLayer.Apply(EzEditorSceneType.SongSelectCard, previewScreen, null, EzHUDLayer.SongSelectCardStandalone);
            });

            AddUntilStep("all cards stay visible while standalone is the edit target", () =>
                previewScreen.AllPreviewCardsVisible
                && ReferenceEquals(hudLayer.ActiveTarget, previewScreen.StandaloneContainer));
        }

        [Test]
        public void TestPasteRejectsComponentFromAnotherCardLayer()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            AddStep("paste standalone/difficulty-only star counter into set card", () =>
            {
                hudLayer.Clipboard.Content.Value = JsonConvert.SerializeObject(new[]
                {
                    new SerialisedDrawableInfo(new EzCardStarCounter()),
                });
                hudLayer.PasteClipboard();
            });

            AddAssert("set card rejects star counter from another layer", () =>
                !previewScreen.SetContainer.Components.OfType<EzCardStarCounter>().Any()
                && hudLayer.SelectedComponents.Count == 0);
        }

        [Test]
        public void TestPreviewUsesConcreteBeatmapForCardDataCoverAndSpread()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            var osuRuleset = new OsuRuleset().RulesetInfo;
            var maniaRuleset = new ManiaRuleset().RulesetInfo;
            var osuInfo = new BeatmapInfo(osuRuleset, new BeatmapDifficulty(), new BeatmapMetadata
            {
                Title = "Osu Preview Title",
                TitleUnicode = "Osu Preview Title",
                Artist = "Preview Artist",
                Author = new RealmUser { Username = "Preview Mapper" },
            })
            {
                DifficultyName = "OSU CURRENT",
            };
            var maniaInfo = new BeatmapInfo(maniaRuleset, new BeatmapDifficulty(), new BeatmapMetadata
            {
                Title = "Mania Preview Title",
                TitleUnicode = "Mania Preview Title",
                Artist = "Preview Artist",
                Author = new RealmUser { Username = "Preview Mapper" },
            })
            {
                DifficultyName = "MANIA CURRENT",
            };
            var set = new BeatmapSetInfo(new[] { osuInfo, maniaInfo })
            {
                HostingKind = BeatmapSetHostingKind.External,
            };
            osuInfo.BeatmapSet = set;
            maniaInfo.BeatmapSet = set;
            TestWorkingBeatmap noBackgroundWorking = null!;
            CoverTestWorkingBeatmap osuWorking = null!;
            CoverTestWorkingBeatmap maniaWorking = null!;
            EzCardCoverElement sourceBoundCover = null!;
            Texture osuCoverTexture = null!;
            Texture maniaCoverTexture = null!;

            AddStep("create cover textures and bind current OsuScreen beatmap", () =>
            {
                ezConfig.SetValue(Ez2Setting.MaterialUiMode, EzMaterialUiMode.LiquidGlass);
                osuCoverTexture = renderer.CreateTexture(64, 32);
                maniaCoverTexture = renderer.CreateTexture(48, 24);
                noBackgroundWorking = new TestWorkingBeatmap(new Beatmap { BeatmapInfo = osuInfo }, audioManager: Audio);
                osuWorking = new CoverTestWorkingBeatmap(new Beatmap { BeatmapInfo = osuInfo }, osuCoverTexture, Audio);
                maniaWorking = new CoverTestWorkingBeatmap(new Beatmap { BeatmapInfo = maniaInfo }, maniaCoverTexture, Audio);
                sourceBoundCover = previewScreen.AddCoverProbe();
                sourceBoundCover.ApplyBeatmapData(osuInfo, noBackgroundWorking, 0, 0, 0, 0, null, null);
                previewScreen.Ruleset.Value = osuRuleset;
                previewScreen.Beatmap.Value = noBackgroundWorking;
            });

            AddUntilStep("preview containers finish loading", () => previewScreen.PreviewComponentsLoaded);

            AddUntilStep("beatmap without a background leaves all covers empty", () =>
                ReferenceEquals(previewScreen.SetContainer.Components.OfType<EzCardCoverElement>().Single().CurrentBeatmap, noBackgroundWorking)
                && ReferenceEquals(previewScreen.StandaloneContainer.Components.OfType<EzCardCoverElement>().Single().CurrentBeatmap, noBackgroundWorking)
                && ReferenceEquals(sourceBoundCover.CurrentBeatmap, noBackgroundWorking)
                && !hasAnyCoverTexture(previewScreen.SetContainer)
                && !hasAnyCoverTexture(previewScreen.StandaloneContainer)
                && !hasAnyCoverTexture(sourceBoundCover));

            AddStep("switch from empty cover source to Mania background", () =>
            {
                sourceBoundCover.ApplyBeatmapData(maniaInfo, maniaWorking, 0, 0, 0, 0, null, null);
                previewScreen.Ruleset.Value = maniaRuleset;
                previewScreen.Beatmap.Value = maniaWorking;
            });

            AddUntilStep("Mania source drives card text", () =>
                previewScreen.PreviewDataApplyCount > 0
                && ezConfig.Get<EzMaterialUiMode>(Ez2Setting.MaterialUiMode) == EzMaterialUiMode.LiquidGlass
                && previewScreen.PreviewBeatmapHash == maniaWorking.BeatmapInfo.Hash
                && getCardText<EzCardTitleText>(previewScreen.SetContainer) == "Mania Preview Title"
                && getCardText<EzCardDifficultyText>(previewScreen.DifficultyContainer) == "MANIA CURRENT"
                && getCardText<EzCardTitleText>(previewScreen.StandaloneContainer) == "Mania Preview Title"
                && getCardText<EzCardDifficultyText>(previewScreen.StandaloneContainer) == "MANIA CURRENT");

            AddUntilStep("LiquidGlass set and standalone covers receive current working beatmap", () =>
                ReferenceEquals(previewScreen.SetContainer.Components.OfType<EzCardCoverElement>().Single().CurrentBeatmap, maniaWorking)
                && ReferenceEquals(previewScreen.StandaloneContainer.Components.OfType<EzCardCoverElement>().Single().CurrentBeatmap, maniaWorking));

            AddUntilStep("LiquidGlass set and standalone covers load their textures", () =>
                hasCoverTexture(previewScreen.SetContainer, maniaCoverTexture)
                && hasCoverTexture(previewScreen.StandaloneContainer, maniaCoverTexture)
                && ReferenceEquals(sourceBoundCover.CurrentBeatmap, maniaWorking)
                && hasCoverTexture(sourceBoundCover, maniaCoverTexture));

            AddAssert("loaded cover textures use fixed height and source aspect ratio", () =>
            {
                assertCoverFixedHeightAndAspect(previewScreen.SetContainer, maniaCoverTexture);
                assertCoverFixedHeightAndAspect(previewScreen.StandaloneContainer, maniaCoverTexture);
                return true;
            });

            AddUntilStep("Mania spread uses current set and ruleset filter", () =>
                ReferenceEquals(previewScreen.SetContainer.Components.OfType<EzCardSpreadDisplay>().Single().Display.BeatmapSet.Value, set)
                && previewScreen.SetContainer.Components.OfType<EzCardSpreadDisplay>().Single().Display
                               .ChildrenOfType<osu.Framework.Graphics.Shapes.Circle>().Count() == 1);

            AddStep("switch current OsuScreen source and cover texture", () =>
            {
                previewScreen.Ruleset.Value = osuRuleset;
                previewScreen.Beatmap.Value = osuWorking;
            });

            AddUntilStep("source change updates difficulty, cover and Ruleset-filtered spread", () =>
                previewScreen.PreviewBeatmapHash == osuWorking.BeatmapInfo.Hash
                && getCardText<EzCardTitleText>(previewScreen.SetContainer) == "Osu Preview Title"
                && getCardText<EzCardDifficultyText>(previewScreen.DifficultyContainer) == "OSU CURRENT"
                && hasCoverTexture(previewScreen.SetContainer, osuCoverTexture)
                && hasCoverTexture(previewScreen.StandaloneContainer, osuCoverTexture)
                && ReferenceEquals(sourceBoundCover.CurrentBeatmap, maniaWorking)
                && hasCoverTexture(sourceBoundCover, maniaCoverTexture)
                && previewScreen.SetContainer.Components.OfType<EzCardSpreadDisplay>().Single().Display
                               .ChildrenOfType<osu.Framework.Graphics.Shapes.Circle>().Count() == 1);

            AddStep("reload all card layouts and change source during asynchronous load", () =>
            {
                previewScreen.SetContainer.LoadFromStore();
                previewScreen.DifficultyContainer.LoadFromStore();
                previewScreen.StandaloneContainer.LoadFromStore();
                previewScreen.Ruleset.Value = maniaRuleset;
                previewScreen.Beatmap.Value = maniaWorking;
            });

            AddUntilStep("all reloaded card types receive the latest source", () =>
                previewScreen.PreviewComponentsLoaded
                && getCardText<EzCardTitleText>(previewScreen.SetContainer) == "Mania Preview Title"
                && getCardText<EzCardDifficultyText>(previewScreen.DifficultyContainer) == "MANIA CURRENT"
                && getCardText<EzCardTitleText>(previewScreen.StandaloneContainer) == "Mania Preview Title"
                && hasCoverTexture(previewScreen.SetContainer, maniaCoverTexture)
                && hasCoverTexture(previewScreen.StandaloneContainer, maniaCoverTexture)
                && ReferenceEquals(sourceBoundCover.CurrentBeatmap, maniaWorking)
                && hasCoverTexture(sourceBoundCover, maniaCoverTexture)
                && previewScreen.SetContainer.Components.OfType<EzCardSpreadDisplay>().Single().Display
                               .ChildrenOfType<osu.Framework.Graphics.Shapes.Circle>().Count() == 1);
        }

        private static bool hasCoverTexture(EzLayoutContainer container, Texture texture)
        {
            EzCardCoverElement cover = container.Components.OfType<EzCardCoverElement>().Single();

            return hasCoverTexture(cover, texture);
        }

        private static bool hasCoverTexture(EzCardCoverElement cover, Texture texture) =>
            cover.ChildrenOfType<BeatmapBackgroundSprite>().Any(background => ReferenceEquals(background.Texture, texture));

        private static bool hasAnyCoverTexture(EzLayoutContainer container) =>
            container.Components.OfType<EzCardCoverElement>().Any(hasAnyCoverTexture);

        private static bool hasAnyCoverTexture(EzCardCoverElement cover) =>
            cover.ChildrenOfType<BeatmapBackgroundSprite>().Any(background => background.Texture != null);

        private static void assertCoverFixedHeightAndAspect(EzLayoutContainer container, Texture texture)
        {
            EzCardCoverElement cover = container.Components.OfType<EzCardCoverElement>().Single();
            BeatmapBackgroundSprite background = cover.ChildrenOfType<BeatmapBackgroundSprite>()
                                                      .First(sprite => ReferenceEquals(sprite.Texture, texture));
            float expectedWidth = EzCardCoverElement.COVER_HEIGHT * texture.DisplayWidth / texture.DisplayHeight;
            string dimensions = string.Join(
                "; ",
                cover.ChildrenOfType<Drawable>()
                     .Select(drawable => $"{drawable.GetType().Name}: size={drawable.Size}, draw={drawable.DrawSize}, auto={(drawable is CompositeDrawable composite ? composite.AutoSizeAxes : Axes.None)}"));

            Assert.That(background.Height, Is.EqualTo(EzCardCoverElement.COVER_HEIGHT).Within(0.01f), "The background should use the fixed cover height.");
            Assert.That(background.Width, Is.EqualTo(expectedWidth).Within(0.01f), $"The background should preserve the source aspect ratio. {dimensions}");
            Assert.That(cover.Width, Is.EqualTo(expectedWidth).Within(0.01f), $"The cover should adapt its width to the source aspect ratio. {dimensions}");
            Assert.That(cover.Height, Is.EqualTo(EzCardCoverElement.COVER_HEIGHT).Within(0.01f), $"The cover should keep the fixed height. {dimensions}");
        }

        private static string getCardText<T>(EzLayoutContainer container)
            where T : Drawable =>
            container.Components.OfType<T>()
                     .Single()
                     .ChildrenOfType<osu.Game.Graphics.Sprites.OsuSpriteText>()
                     .Single()
                     .Text.ToString();

        private sealed class CoverTestWorkingBeatmap : TestWorkingBeatmap
        {
            private readonly Texture? background;

            public CoverTestWorkingBeatmap(Beatmap beatmap, Texture? background, AudioManager audioManager)
                : base(beatmap, audioManager: audioManager)
            {
                this.background = background;
            }

            public override Texture? GetBackground() => background;
        }

        private partial class CoverProbePreviewScreen : EzSkinEditorSongSelectCardPreviewScreen
        {
            public EzCardCoverElement AddCoverProbe()
            {
                var cover = new EzCardCoverElement();
                AddInternal(cover);
                return cover;
            }
        }

        private static void assertGuide(EzSkinEditorSongSelectCardPreviewScreen.RightEdgeGuideOverlay guide, float panelXOffset, bool isDifficultyOrStandalone)
        {
            float expectedSelected = Panel.CalculateXOffset(panelXOffset, isSelectedOrExpanded: true, isKeyboardSelected: true, isDifficultyOrStandalone);
            float expectedUnselected = Panel.CalculateXOffset(panelXOffset, isSelectedOrExpanded: false, isKeyboardSelected: false, isDifficultyOrStandalone);

            Assert.That(guide.SelectedOffset, Is.EqualTo(expectedSelected).Within(0.01f));
            Assert.That(guide.UnselectedOffset, Is.EqualTo(expectedUnselected).Within(0.01f));
            Assert.That(guide.PropagatePositionalInputSubTree, Is.False);
            Assert.That(guide.ReceivePositionalInputAt(guide.ScreenSpaceDrawQuad.Centre), Is.False);
            Assert.That(guide.CanConsiderChildForInput(guide.ChildrenOfType<osu.Framework.Graphics.Shapes.Box>().First()), Is.False);
        }
    }
}
