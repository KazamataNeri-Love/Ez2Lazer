// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Platform;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Edit.Settings.Sections;
using osu.Game.EzOsuGame.UI;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Select;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Edit.Screens
{
    /// <summary>
    /// 选歌组「谱面卡片」独立空背景放大预览屏。
    /// 单独渲染 1 张卡片（或 Set + 差分），支持直接拖拽改 X/Y、右键 9 宫格锚点/原点与删除隐藏，不触发 <c>BeatmapCarousel.FilterAsync</c>。
    /// </summary>
    public partial class EzSkinEditorSongSelectCardPreviewScreen : OsuScreen
    {
        private const float preview_card_width = 620f;
        private const float preview_zoom = 1.45f;
        private const double sample_star_rating = 6.42;

        public override bool AllowExternalScreenChange => true;

        public override bool HideOverlaysOnEnter => false;

        public override bool? AllowGlobalTrackControl => false;

        protected override BackgroundScreen? CreateBackground() => null;

        [Resolved]
        private Storage storage { get; set; } = null!;

        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private IRenderer? renderer { get; set; }

        private Container viewport = null!;
        private Container zoomContainer = null!;
        private FillFlowContainer cardStack = null!;
        private OsuSpriteText headerHint = null!;

        private PreviewCardDrawable? activeSetCard;
        private PreviewCardDrawable? activeBeatmapCard;
        private EzSongSelectCardBlueprintContainer? blueprintContainer;

        private readonly BindableList<EzSongSelectCardBlueprintItem> sharedSelection = new BindableList<EzSongSelectCardBlueprintItem>();
        private Bindable<string> gameThemeName = null!;
        private bool suppressSelectionEcho;

        public EzSkinEditorSongSelectCardPreviewScreen()
        {
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
        }

        protected override void LogoArriving(OsuLogo? logo, bool resuming)
        {
            base.LogoArriving(logo, resuming);
            logo?.FadeOut();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);
            gameThemeName = ezConfig.GetBindable<string>(Ez2Setting.GameThemeName);

            AddInternal(viewport = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = new Color4(0.06f, 0.06f, 0.09f, 1f),
                    },
                    headerHint = new OsuSpriteText
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Y = 22,
                        Font = OsuFont.Default.With(size: 13),
                        Colour = Color4.White.Opacity(0.65f),
                        Text = "点击选中组件 · 拖拽调整 X/Y · 右键设置 Anchor / Origin 或隐藏组件",
                    },
                    zoomContainer = new Container
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        AutoSizeAxes = Axes.Both,
                        Scale = new Vector2(preview_zoom),
                        Child = cardStack = new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 10),
                        },
                    },
                },
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            sharedSelection.BindCollectionChanged((_, _) =>
            {
                if (suppressSelectionEcho || sharedSelection.Count == 0)
                    return;

                EzSongSelectCardEditorState.SelectElement(sharedSelection[0].Key);
            });

            gameThemeName.BindValueChanged(_ => applyConfigInPlace());
            EzSongSelectCardEditorState.ConfigChanged += onConfigChanged;
            EzSongSelectCardEditorState.PreviewModeChanged += onPreviewModeChanged;
            EzSongSelectCardEditorState.SelectionChanged += onSelectionChanged;
            EzSongSelectCardEditorState.PreviewRankChanged += onPreviewRankChanged;

            rebuildPreviewCards();
        }

        private void onConfigChanged(EzSongSelectCardConfig _) => Schedule(() =>
        {
            if (!IsDisposed)
                applyConfigInPlace();
        });

        private void onPreviewModeChanged(EzSongSelectCardPreviewMode _) => Schedule(() =>
        {
            if (!IsDisposed)
                rebuildPreviewCards();
        });

        private void onSelectionChanged(string key) => Schedule(() =>
        {
            if (IsDisposed || blueprintContainer == null)
                return;

            suppressSelectionEcho = true;
            try
            {
                blueprintContainer.SelectByKey(key);
            }
            finally
            {
                suppressSelectionEcho = false;
            }
        });

        private void onPreviewRankChanged(osu.Game.Scoring.ScoreRank _) => Schedule(() =>
        {
            if (!IsDisposed)
                applyConfigInPlace();
        });

        private void rebuildPreviewCards()
        {
            cardStack.Clear();
            activeSetCard = null;
            activeBeatmapCard = null;
            blueprintContainer = null;

            var mode = EzSongSelectCardEditorState.PreviewMode;
            var config = EzSongSelectCardEditorState.EnsureLoaded(storage);

            switch (mode)
            {
                case EzSongSelectCardPreviewMode.GroupedSet:
                    activeSetCard = new PreviewCardDrawable(isSetCard: true, isGrouped: true, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                    };
                    activeBeatmapCard = new PreviewCardDrawable(isSetCard: false, isGrouped: true, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                        Alpha = 0.45f,
                    };
                    cardStack.Add(activeSetCard);
                    cardStack.Add(activeBeatmapCard);
                    break;

                case EzSongSelectCardPreviewMode.GroupedDifficulty:
                    activeSetCard = new PreviewCardDrawable(isSetCard: true, isGrouped: true, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                        Alpha = 0.45f,
                    };
                    activeBeatmapCard = new PreviewCardDrawable(isSetCard: false, isGrouped: true, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                    };
                    cardStack.Add(activeSetCard);
                    cardStack.Add(activeBeatmapCard);
                    break;

                default:
                    activeBeatmapCard = new PreviewCardDrawable(isSetCard: false, isGrouped: false, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                    };
                    cardStack.Add(activeBeatmapCard);
                    break;
            }

            activeSetCard?.ApplyConfig(config, EzSongSelectCardEditorState.PreviewRank, gameThemeName.Value);
            activeBeatmapCard?.ApplyConfig(config, EzSongSelectCardEditorState.PreviewRank, gameThemeName.Value);

            var editableCard = mode == EzSongSelectCardPreviewMode.GroupedSet ? activeSetCard : activeBeatmapCard;

            if (editableCard != null)
            {
                blueprintContainer = new EzSongSelectCardBlueprintContainer(
                    sharedSelection,
                    onPositionChanged: (key, pos) =>
                    {
                        EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                        {
                            var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                            var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);
                            layout.X = MathF.Round(pos.X, 1);
                            layout.Y = MathF.Round(pos.Y, 1);
                        });
                    },
                    onAnchorChanged: (key, anchor) =>
                    {
                        EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                        {
                            var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                            var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);
                            layout.Anchor = anchor;
                        });
                    },
                    onOriginChanged: (key, origin) =>
                    {
                        EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                        {
                            var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                            var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);
                            layout.Origin = origin;
                        });
                    },
                    onDeleteRequested: key =>
                    {
                        EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                        {
                            var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                            var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);
                            layout.Visible = false;
                        });
                    });

                editableCard.AttachBlueprintContainer(blueprintContainer);
                blueprintContainer.SetItems(editableCard.GetBlueprintItems());

                suppressSelectionEcho = true;
                try
                {
                    blueprintContainer.SelectByKey(EzSongSelectCardEditorState.SelectedElementKey);
                }
                finally
                {
                    suppressSelectionEcho = false;
                }
            }

            string modeLabel = mode switch
            {
                EzSongSelectCardPreviewMode.GroupedSet => "分组曲包卡 (Set)",
                EzSongSelectCardPreviewMode.GroupedDifficulty => "分组难度卡 (Difficulty)",
                _ => "不展开独立卡 (Single)",
            };
            headerHint.Text = $"当前编辑：{modeLabel} · 点击选中组件 · 拖拽调整 X/Y · 右键设置 Anchor / Origin 或隐藏";
        }

        private void applyConfigInPlace()
        {
            var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
            var rank = EzSongSelectCardEditorState.PreviewRank;
            string theme = gameThemeName.Value;

            activeSetCard?.ApplyConfig(config, rank, theme);
            activeBeatmapCard?.ApplyConfig(config, rank, theme);
        }

        protected override void Update()
        {
            base.Update();

            if (viewport.DrawWidth <= 0 || viewport.DrawHeight <= 0)
                return;

            float availableWidth = Math.Max(200f, viewport.DrawWidth - 64f);
            float fitScale = Math.Clamp(availableWidth / preview_card_width, 0.75f, preview_zoom);
            zoomContainer.Scale = new Vector2(fitScale);
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
            {
                EzSongSelectCardEditorState.ConfigChanged -= onConfigChanged;
                EzSongSelectCardEditorState.PreviewModeChanged -= onPreviewModeChanged;
                EzSongSelectCardEditorState.SelectionChanged -= onSelectionChanged;
                EzSongSelectCardEditorState.PreviewRankChanged -= onPreviewRankChanged;
            }

            base.Dispose(isDisposing);
        }

        private partial class PreviewCardDrawable : Container
        {
            private readonly bool isSetCard;
            private readonly bool isGrouped;
            private readonly Storage storage;
            private readonly IRenderer? renderer;

            private readonly Container clipContainer;
            private readonly Box backgroundBox;
            private readonly Container coverLayer;
            private readonly Sprite customBackgroundSprite;
            private readonly Box lampStrip;
            private readonly Container elementsContainer;
            private readonly Dictionary<string, Drawable> elements = new Dictionary<string, Drawable>(StringComparer.Ordinal);
            private readonly EzStarNumberText? starNumberText;

            private string loadedBackgroundPath = string.Empty;
            private Texture? loadedBackgroundTexture;

            public PreviewCardDrawable(bool isSetCard, bool isGrouped, Storage storage, IRenderer? renderer, string initialTheme)
            {
                this.isSetCard = isSetCard;
                this.isGrouped = isGrouped;
                this.storage = storage;
                this.renderer = renderer;

                Height = isSetCard ? 80f : isGrouped ? 60f : 80f;

                InternalChild = clipContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 10f,
                    Children = new Drawable[]
                    {
                        backgroundBox = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(EzSongSelectCardStyle.DEFAULT_BACKGROUND_COLOUR, Color4.Black),
                        },
                        coverLayer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new Container
                            {
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Width = 240,
                                RelativeSizeAxes = Axes.Y,
                                Children = new Drawable[]
                                {
                                    new Box
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Colour = new Color4(0.28f, 0.34f, 0.48f, 0.35f),
                                    },
                                    new OsuSpriteText
                                    {
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Text = "COVER",
                                        Font = OsuFont.Default.With(size: 11, weight: FontWeight.SemiBold),
                                        Colour = Color4.White.Opacity(0.35f),
                                    },
                                },
                            },
                        },
                        customBackgroundSprite = new Sprite
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Alpha = 0,
                        },
                        lampStrip = new Box
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            RelativeSizeAxes = Axes.Y,
                            Width = 6f,
                            Colour = Color4.Transparent,
                        },
                        elementsContainer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                    },
                };

                if (isSetCard)
                {
                    addElement("Title", createText("Sample Song Title", 20f, FontWeight.Bold));
                    addElement("Artist", createText("Sample Artist", 14f, FontWeight.SemiBold, Color4.White.Opacity(0.85f)));
                    addElement("Status", createBadge("RANKED", new Color4(0.24f, 0.65f, 0.96f, 1f)));
                    addElement("Spread", createBadge("● ● ● ●", new Color4(0.35f, 0.35f, 0.42f, 0.9f)));
                }
                else
                {
                    if (!isGrouped)
                    {
                        addElement("Title", createText("Sample Song Title", 20f, FontWeight.Bold));
                        addElement("Artist", createText("Sample Artist", 14f, FontWeight.SemiBold, Color4.White.Opacity(0.85f)));
                        addElement("Status", createBadge("RANKED", new Color4(0.24f, 0.65f, 0.96f, 1f)));
                    }

                    addElement("LocalRank", createBadge("S", new Color4(0.95f, 0.78f, 0.25f, 1f)));
                    addElement("Dan", createBadge("DAN", new Color4(0.55f, 0.36f, 0.95f, 1f)));
                    addElement(EzSongSelectCardElementCatalog.KEY_DIFFICULTY, createText("ANOTHER", 16f, FontWeight.SemiBold));
                    addElement("Creator", createText("Mapper Name", 12f, FontWeight.Medium, Color4.White.Opacity(0.75f)));
                    addElement("KeyMode", createBadge("4K", new Color4(0.22f, 0.24f, 0.32f, 0.95f)));

                    starNumberText = new EzStarNumberText
                    {
                        StarRating = sample_star_rating,
                        ThemeName = { Value = initialTheme },
                    };
                    addElement(EzSongSelectCardElementCatalog.KEY_STAR_RATING, starNumberText);

                    addElement("Bpm", createText("180 BPM", 12f, FontWeight.SemiBold));
                    addElement("Length", createText("2:15", 12f, FontWeight.SemiBold));
                    addElement("StarCounter", createText("★ ★ ★", 14f, FontWeight.Bold, new Color4(1f, 0.85f, 0.3f, 1f)));
                    addElement("SR", createBadge("6.42*", new Color4(0.90f, 0.45f, 0.28f, 1f)));
                    addElement("PP", createBadge("412pp", new Color4(0.25f, 0.62f, 0.85f, 1f)));
                    addElement("KPS", createBadge("18.5", new Color4(0.28f, 0.72f, 0.56f, 1f)));
                    addElement("Tags", createBadge("STREAM / TECH", new Color4(0.32f, 0.32f, 0.42f, 0.9f)));
                }
            }

            public void AttachBlueprintContainer(EzSongSelectCardBlueprintContainer container) => AddInternal(container);

            public IEnumerable<EzSongSelectCardBlueprintItem> GetBlueprintItems()
            {
                foreach (var (key, drawable) in elements)
                    yield return new EzSongSelectCardBlueprintItem(key, drawable);
            }

            public void ApplyConfig(EzSongSelectCardConfig config, osu.Game.Scoring.ScoreRank previewRank, string globalTheme)
            {
                var modeConfig = isGrouped ? config.Grouped : config.Flat;
                var style = modeConfig.Style;

                float targetHeight = isSetCard ? style.SetCardHeight : isGrouped ? style.DifficultyCardHeight : style.SingleCardHeight;
                Height = targetHeight;
                clipContainer.CornerRadius = style.CornerRadius;
                backgroundBox.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(style.BackgroundColour, Color4.Black);

                coverLayer.X = style.CoverOffsetX;
                coverLayer.Scale = new Vector2(Math.Max(0.1f, style.CoverScaleX), 1f);

                updateCustomBackground(style, targetHeight);

                lampStrip.Width = style.LampStripWidth;
                lampStrip.Colour = config.GetRankLampColour(previewRank);
                lampStrip.Alpha = style.LampStripWidth > 0 ? 1 : 0;

                foreach (var (key, drawable) in elements)
                {
                    var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);
                    drawable.Anchor = EzSongSelectCardConfig.NormalizeAnchor(layout.Anchor);
                    drawable.Origin = EzSongSelectCardConfig.NormalizeAnchor(layout.Origin);
                    drawable.Position = new Vector2(layout.X, layout.Y);
                    drawable.Alpha = layout.Visible ? 1 : 0;

                    if (drawable is OsuSpriteText spriteText)
                        spriteText.Font = spriteText.Font.With(size: layout.Size);
                    else if (drawable is EzStarNumberText starText)
                    {
                        starText.FontSize = layout.Size;
                        starText.UseThemeGlyphs.Value = layout.UseThemeGlyphs ?? true;
                        starText.ThemeName.Value = string.IsNullOrWhiteSpace(layout.ThemeName) ? globalTheme : layout.ThemeName.Trim();
                        starText.UseDynamicColour.Value = config.UseDynamicStarRatingColour;
                    }
                    else
                    {
                        drawable.Scale = new Vector2(Math.Max(0.25f, layout.Size / 16f));
                    }
                }
            }

            private void addElement(string key, Drawable drawable)
            {
                elements[key] = drawable;
                elementsContainer.Add(drawable);
            }

            private void updateCustomBackground(EzSongSelectCardStyle style, float targetHeight)
            {
                string requestedPath = style.CustomBackgroundPath ?? string.Empty;

                if (!string.Equals(requestedPath, loadedBackgroundPath, StringComparison.Ordinal))
                {
                    releaseTexture();
                    loadedBackgroundPath = requestedPath;
                    loadedBackgroundTexture = EzCustomCardTextureLoader.LoadFromPath(requestedPath, storage, renderer);
                    customBackgroundSprite.Texture = loadedBackgroundTexture;
                }

                if (loadedBackgroundTexture == null)
                {
                    customBackgroundSprite.Alpha = 0;
                    return;
                }

                customBackgroundSprite.Size = EzCustomCardLayoutCalculator.CalculateBackgroundSize(
                    loadedBackgroundTexture.Width,
                    loadedBackgroundTexture.Height,
                    targetHeight,
                    style.BackgroundScaleX);
                customBackgroundSprite.X = style.BackgroundOffsetX;
                customBackgroundSprite.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(style.TintColour, Color4.White);
                customBackgroundSprite.Alpha = 1;
            }

            private void releaseTexture()
            {
                customBackgroundSprite.Texture = null;
                loadedBackgroundTexture?.Dispose();
                loadedBackgroundTexture = null;
            }

            protected override void Dispose(bool isDisposing)
            {
                releaseTexture();
                base.Dispose(isDisposing);
            }

            private static OsuSpriteText createText(string text, float size, FontWeight weight, Color4? colour = null) => new OsuSpriteText
            {
                Text = text,
                Font = OsuFont.Default.With(size: size, weight: weight),
                Colour = colour ?? Color4.White,
            };

            private static Container createBadge(string label, Color4 backgroundColour) => new Container
            {
                AutoSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = 4f,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = backgroundColour,
                    },
                    new OsuSpriteText
                    {
                        Text = label,
                        Margin = new MarginPadding { Horizontal = 6, Vertical = 2 },
                        Font = OsuFont.Default.With(size: 11, weight: FontWeight.Bold),
                        Colour = Color4.White,
                    },
                },
            };
        }
    }
}
