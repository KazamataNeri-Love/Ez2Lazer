// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.Pooling;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.UI;
using osu.Game.Graphics;
using osu.Game.Graphics.Carousel;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Select
{
    public abstract partial class Panel : PoolableDrawable, ICarouselPanel, IHasContextMenu
    {
        public const float CORNER_RADIUS = EzUIStyleV1.CORNER_RADIUS_WEDGE;

        internal const float ACTIVE_X_OFFSET = 25f;

        internal static float CalculateXOffset(float panelXOffset, bool isSelectedOrExpanded, bool isKeyboardSelected, bool isDifficultyOrStandalone)
        {
            float x = panelXOffset + CORNER_RADIUS;

            if (!isSelectedOrExpanded)
                x += isDifficultyOrStandalone ? ACTIVE_X_OFFSET * 2 : ACTIVE_X_OFFSET * 4;

            if (!isKeyboardSelected)
                x += ACTIVE_X_OFFSET;

            return x;
        }

        protected const float DURATION = 400;

        protected float PanelXOffset { get; init; }

        internal int BackgroundRetrievalDelayMs { get; set; } = 50;

        private Container backgroundContainer = null!;

        private Drawable activationFlash = null!;
        private Drawable hoverLayer = null!;

        /// <summary>
        /// Full-bleed acrylic glass (N). Visibility is driven by <see cref="materialUiMode"/>;
        /// subclasses hide classic colour overlays via <see cref="EzMaterialOverlayAlpha.BindHiddenWhenAcrylic"/>.
        /// </summary>
        protected EzMaterialPanelBackground PanelGlass { get; private set; } = null!;

        public Container TopLevelContent { get; private set; } = null!;

        private Container contentPaddingContainer = null!;
        protected Container Content { get; private set; } = null!;

        public Drawable Background
        {
            set => backgroundContainer.Child = value;
        }

        private Color4? accentColour;

        public Color4? AccentColour
        {
            get => accentColour;
            set
            {
                if (value == accentColour)
                    return;

                accentColour = value;
                updateAccentColour();
            }
        }

        public sealed override bool ReceivePositionalInputAt(Vector2 screenSpacePos)
        {
            if (item == null)
                return TopLevelContent.ReceivePositionalInputAt(screenSpacePos);

            var inputRectangle = TopLevelContent.DrawRectangle;

            // Cover the gaps introduced by the spacing between panels so that user mis-aims don't result in no-ops.
            inputRectangle = inputRectangle.Inflate(new MarginPadding
            {
                Top = item.CarouselInputLenienceAbove,
                Bottom = item.CarouselInputLenienceBelow,
            });

            return inputRectangle.Contains(TopLevelContent.ToLocalSpace(screenSpacePos));
        }

        [Resolved]
        private BeatmapCarousel? carousel { get; set; }

        private Bindable<EzMaterialUiMode> materialUiMode = null!;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider, OsuColour colours, Ez2ConfigManager ezConfig)
        {
            materialUiMode = ezConfig.GetBindable<EzMaterialUiMode>(Ez2Setting.MaterialUiMode);
            Anchor = Anchor.TopRight;
            Origin = Anchor.TopRight;

            RelativeSizeAxes = Axes.X;
            Height = CarouselItem.DEFAULT_HEIGHT;

            InternalChild = TopLevelContent = new Container
            {
                Masking = true,
                CornerRadius = CORNER_RADIUS,
                RelativeSizeAxes = Axes.Both,
                X = CORNER_RADIUS,
                Children = new[]
                {
                    // Full-bleed under accent strip + Content so Content's left corner radius
                    // reveals the same glass (no (| crescent seam against a strip-only background).
                    PanelGlass = new EzMaterialPanelBackground(EzUIStyleV1.PanelVeil, EzUIStyleV1.PanelFrameBufferScale)
                    {
                        // Capture starts in PrepareForUse. The carousel pool constructs every panel up front;
                        // leaving this on would pin a blur framebuffer for each card ever shown.
                        MaterialCaptureVisible = false,
                        MaterialCornerRadius = CORNER_RADIUS,
                        Alpha = 0,
                    },
                    backgroundContainer = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                    },
                    contentPaddingContainer = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = Content = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            CornerRadius = CORNER_RADIUS,
                            // TopLevelContent already clips to the same rounded rect.
                            Masking = false,
                        },
                    },
                    hoverLayer = new Box
                    {
                        Alpha = 0,
                        Colour = colours.Blue.Opacity(0.1f),
                        Blending = BlendingParameters.Additive,
                        RelativeSizeAxes = Axes.Both,
                    },
                    activationFlash = new Box
                    {
                        Colour = Color4.White.Opacity(0.4f),
                        Blending = BlendingParameters.Additive,
                        Alpha = 0f,
                        RelativeSizeAxes = Axes.Both,
                    },
                    new HoverSounds(),
                }
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Expanded.BindValueChanged(_ =>
            {
                updateSelectedState();
                updateXOffset();
            });

            Selected.BindValueChanged(_ =>
            {
                updateSelectedState();
                updateXOffset();
            }, true);

            KeyboardSelected.BindValueChanged(_ => updateXOffset(), true);

            // ON: show glass N. OFF: hide N. Classic overlays are hidden separately per-subclass.
            materialUiMode.BindValueChanged(e =>
            {
                PanelGlass.ClearTransforms();
                PanelGlass.Alpha = EzMaterialOverlayAlpha.IsEnabled(e.NewValue) ? 1f : 0f;
                updateSelectedState(animated: false);
            }, true);
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();

            // Slightly offset the flash animation based on the panel depth.
            // This assumes a minimum depth of -2 (groups).
            updateAccentColour();

            updateXOffset(animated: false);
            updateSelectedState(animated: false);

            PanelGlass.MaterialCaptureVisible = true;
            PanelGlass.SyncMaterialCaptureState();

            this.FadeIn(DURATION, Easing.OutQuint);
        }

        protected virtual float CalculateTargetXOffset() =>
            CalculateXOffset(PanelXOffset, Expanded.Value || Selected.Value, KeyboardSelected.Value, this is PanelBeatmap || this is PanelBeatmapStandalone);

        protected void RefreshXOffset(bool animated = true) => updateXOffset(animated);

        protected override void FreeAfterUse()
        {
            base.FreeAfterUse();

            Hide();

            // Important to set this to null to handle reuse scenarios correctly, see `Item` implementation.
            item = null;

            // Each card owns three blur textures (source, horizontal, full). Drop them on return
            // so selecting another set does not keep the previous cards' framebuffers.
            PanelGlass.MaterialCaptureVisible = false;
            PanelGlass.SyncMaterialCaptureState();
        }

        protected override bool OnClick(ClickEvent e)
        {
            // Item may be set to null before actual `FreeAfterUse`.
            // This is because Carousel knows to do this ahead of time and let the drawable fade/animate away.
            // See https://github.com/ppy/osu/blob/033e13cb3b79e6195ddcd9f659b04095aa52fd2f/osu.Game/Graphics/Carousel/Carousel.cs#L1132-L1135.
            if (item != null)
                carousel?.Activate(item);

            return true;
        }

        private void updateAccentColour()
        {
            updateSelectedState(animated: false);
        }

        private void updateSelectedState(bool animated = true)
        {
            bool selectedOrExpanded = Expanded.Value || Selected.Value;
            double duration = animated ? DURATION : 0;

            if (EzMaterialOverlayAlpha.IsEnabled(materialUiMode.Value))
            {
                // Acrylic: hollow outer glow on selection; no drop shadows (they flicker on blur).
                if (selectedOrExpanded)
                {
                    TopLevelContent.EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Glow,
                        Radius = 3,
                        Roundness = 1f,
                        Hollow = true,
                    };
                    var edgeEffectColour = accentColour ?? Color4Extensions.FromHex(@"4EBFFF");
                    TopLevelContent.FadeEdgeEffectTo(edgeEffectColour.Opacity(0.5f), duration, Easing.OutQuint);
                }
                else
                {
                    TopLevelContent.EdgeEffect = new EdgeEffectParameters();
                    TopLevelContent.FadeEdgeEffectTo(Color4.Transparent, duration, Easing.OutQuint);
                }
            }
            else
            {
                // Classic: right-edge BPM flash + coloured/drop shadows.
                var edgeEffectColour = accentColour ?? Color4Extensions.FromHex(@"4EBFFF");

                if (selectedOrExpanded)
                {
                    TopLevelContent.EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Shadow,
                        Radius = 2f,
                        Hollow = true,
                    };
                }
                else
                {
                    TopLevelContent.EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Shadow,
                        Radius = 4f,
                        Hollow = true,
                        Offset = new Vector2(0f, 1f),
                    };
                }

                TopLevelContent.FadeEdgeEffectTo(selectedOrExpanded ? edgeEffectColour.Opacity(0.8f) : Color4.Black.Opacity(0.2f), duration, Easing.OutQuint);
            }
        }

        private void updateXOffset(bool animated = true)
        {
            TopLevelContent.MoveToX(CalculateTargetXOffset(), animated ? DURATION : 0, Easing.OutQuint);
        }

        protected override bool OnHover(HoverEvent e)
        {
            hoverLayer.FadeIn(100, Easing.OutQuint);
            return true;
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            hoverLayer.FadeOut(1000, Easing.OutQuint);
            base.OnHoverLost(e);
        }

        public abstract MenuItem[]? ContextMenuItems { get; }

        #region ICarouselPanel

        private CarouselItem? item;

        public CarouselItem? Item
        {
            get => item;
            set
            {
                if (ReferenceEquals(item, value))
                    return;

                // If a new item is set and we already have an item, this is a special case of reuse.
                // See https://github.com/ppy/osu/blob/033e13cb3b79e6195ddcd9f659b04095aa52fd2f/osu.Game/Graphics/Carousel/Carousel.cs#L1071
                // To keep things simple, assume that we need to do a full refresh.
                //
                // In the future, this could be more contextual and check whether the associated model has actually changed.
                if (item != null && value != null)
                {
                    item = value;
                    PrepareForUse();
                }
                else
                    item = value;
            }
        }

        public BindableBool Selected { get; } = new BindableBool();
        public BindableBool Expanded { get; } = new BindableBool();
        public BindableBool KeyboardSelected { get; } = new BindableBool();

        public double DrawYPosition { get; set; }

        public virtual void Activated()
        {
            // Under acrylic, keep selection feedback to the hollow outer rim only —
            // a full-panel white flash reads as the whole card brightening.
            if (EzMaterialOverlayAlpha.IsEnabled(materialUiMode.Value))
                return;

            activationFlash.FadeOutFromOne(1000, Easing.OutQuint);
        }

        #endregion
    }
}
