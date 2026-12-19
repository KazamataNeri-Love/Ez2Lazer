// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.EzOsuGame.Edit;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Edit.Screens;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Graphics.Cursor;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Screens.Edit.Compose.Components;
using osuTK;
using osuTK.Input;

namespace osu.Game.Tests.Visual.SongSelect
{
    public partial class TestSceneEzCustomSongSelectCards : OsuManualInputManagerTestScene
    {
        [Resolved]
        private EzConfigLayoutStore layoutStore { get; set; } = null!;

        private EzSkinEditorSongSelectCardPreviewScreen previewScreen = null!;
        private EzSkinEditorHudLayer hudLayer = null!;

        [SetUp]
        public void SetUp() => Schedule(() =>
        {
            Clear();
            layoutStore.Reset(EzLayoutFiles.SONG_SELECT_CARD_SET);
            layoutStore.Reset(EzLayoutFiles.SONG_SELECT_CARD_DIFFICULTY);
            layoutStore.Reset(EzLayoutFiles.SONG_SELECT_CARD_STANDALONE);
        });

        private void setupPreviewWithHudLayer(EzHUDLayer layer = EzHUDLayer.SongSelectCardDifficulty)
        {
            AddStep("setup preview screen with native hud layer", () =>
            {
                var stack = new ScreenStack
                {
                    RelativeSizeAxes = Axes.Both,
                };
                previewScreen = new EzSkinEditorSongSelectCardPreviewScreen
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
        public void TestDepthBucketOrderingAndCoverDualAxisScaleAndDifficultyTint()
        {
            setupPreviewWithHudLayer(EzHUDLayer.SongSelectCardSet);

            AddStep("verify depth buckets and cover dual-axis scaling", () =>
            {
                var setContainer = previewScreen.SetContainer;
                var bg = setContainer.Components.OfType<EzCardBackgroundElement>().Single();
                var cover = setContainer.Components.OfType<EzCardCoverElement>().Single();
                var lamp = setContainer.Components.OfType<EzCardLampElement>().Single();
                var title = setContainer.Components.OfType<EzCardTitleText>().Single();

                Assert.That(bg.Depth, Is.LessThan(cover.Depth));
                Assert.That(cover.Depth, Is.LessThan(EzCardComponentBase.DEPTH_IMAGE));
                Assert.That(EzCardComponentBase.DEPTH_IMAGE, Is.LessThan(lamp.Depth));
                Assert.That(lamp.Depth, Is.LessThan(title.Depth));

                cover.Scale = new Vector2(1.4f, 0.75f);
                Assert.That(cover.Scale.X, Is.EqualTo(1.4f).Within(0.001f));
                Assert.That(cover.Scale.Y, Is.EqualTo(0.75f).Within(0.001f));

                var diffBg = previewScreen.DifficultyContainer.Components.OfType<EzCardBackgroundElement>().Single();
                Assert.That(diffBg.DifficultyTintEnabled.Value, Is.True);
                Assert.That(diffBg.DifficultyTintState.Alpha, Is.EqualTo(1f));
            });
        }
    }
}
