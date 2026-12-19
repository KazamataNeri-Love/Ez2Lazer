// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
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
using osu.Game.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Edit.Screens
{
    /// <summary>
    /// 选歌组「谱面卡片」独立空背景放大预览屏。
    /// 使用与真实卡片完全一致的图层顺序与变换公式，并通过 <see cref="EzSongSelectCardBlueprintContainer"/>
    /// 复用官方 <c>SkinBlueprint</c> / 缩放 / 旋转 / 9 宫格 Anchor&amp;Origin / Z-order / 真删交互。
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

        private readonly BindableList<ISerialisableDrawable> sharedSelection = new BindableList<ISerialisableDrawable>();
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
                        Text = "点击选中 · 拖拽移动 · 8 向边角缩放 · 旋转手柄 · 右键 9 宫格 Anchor / Origin、置顶/置底与真删",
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

                if (sharedSelection[0] is EzSongSelectCardBlueprintProxy proxy)
                    EzSongSelectCardEditorState.SelectInstance(proxy.InstanceId);
            });

            gameThemeName.BindValueChanged(_ => applyConfigInPlace());
            EzSongSelectCardEditorState.ConfigChanged += onConfigChanged;
            EzSongSelectCardEditorState.PreviewCardTypeChanged += onPreviewCardTypeChanged;
            EzSongSelectCardEditorState.SelectionChanged += onSelectionChanged;
            EzSongSelectCardEditorState.PreviewRankChanged += onPreviewRankChanged;

            rebuildPreviewCards();
        }

        private void onConfigChanged(EzSongSelectCardConfig _) => Schedule(() =>
        {
            if (!IsDisposed)
                applyConfigInPlace();
        });

        private void onPreviewCardTypeChanged(EzSongSelectCardType _) => Schedule(() =>
        {
            if (!IsDisposed)
                rebuildPreviewCards();
        });

        private void onSelectionChanged(string instanceId) => Schedule(() =>
        {
            if (IsDisposed || blueprintContainer == null)
                return;

            suppressSelectionEcho = true;
            try
            {
                blueprintContainer.SelectById(instanceId);
            }
            finally
            {
                suppressSelectionEcho = false;
            }
        });

        private void onPreviewRankChanged(ScoreRank _) => Schedule(() =>
        {
            if (!IsDisposed)
                applyConfigInPlace();
        });

        private PreviewCardDrawable? getEditableCard() =>
            EzSongSelectCardEditorState.PreviewCardType == EzSongSelectCardType.GroupedSet ? activeSetCard : activeBeatmapCard;

        private void rebuildPreviewCards()
        {
            cardStack.Clear();
            activeSetCard = null;
            activeBeatmapCard = null;
            blueprintContainer = null;

            var cardType = EzSongSelectCardEditorState.PreviewCardType;
            var config = EzSongSelectCardEditorState.EnsureLoaded(storage);

            switch (cardType)
            {
                case EzSongSelectCardType.GroupedSet:
                    activeSetCard = new PreviewCardDrawable(EzSongSelectCardType.GroupedSet, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                    };
                    activeBeatmapCard = new PreviewCardDrawable(EzSongSelectCardType.GroupedDifficulty, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                        Alpha = 0.45f,
                    };
                    cardStack.Add(activeSetCard);
                    cardStack.Add(activeBeatmapCard);
                    break;

                case EzSongSelectCardType.GroupedDifficulty:
                    activeSetCard = new PreviewCardDrawable(EzSongSelectCardType.GroupedSet, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                        Alpha = 0.45f,
                    };
                    activeBeatmapCard = new PreviewCardDrawable(EzSongSelectCardType.GroupedDifficulty, storage, renderer, gameThemeName.Value)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Width = preview_card_width,
                    };
                    cardStack.Add(activeSetCard);
                    cardStack.Add(activeBeatmapCard);
                    break;

                default:
                    activeBeatmapCard = new PreviewCardDrawable(EzSongSelectCardType.FlatStandalone, storage, renderer, gameThemeName.Value)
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

            var editableCard = getEditableCard();

            if (editableCard != null)
            {
                blueprintContainer = new EzSongSelectCardBlueprintContainer(
                    sharedSelection,
                    onTransformCommitted: proxies =>
                    {
                        EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                        {
                            var typeConfig = cfg.GetCardConfig(cardType);

                            foreach (var proxy in proxies)
                            {
                                var target = typeConfig.Components.FirstOrDefault(c => string.Equals(c.Id, proxy.InstanceId, StringComparison.Ordinal));
                                if (target != null)
                                    proxy.CaptureToInstance(target);
                            }
                        });
                    },
                    onDeleteRequested: ids => EzSongSelectCardEditorState.DeleteComponentInstances(storage, cardType, ids),
                    onBringToFrontRequested: ids => EzSongSelectCardEditorState.BringInstancesToFront(storage, cardType, ids),
                    onSendToBackRequested: ids => EzSongSelectCardEditorState.SendInstancesToBack(storage, cardType, ids));

                editableCard.AttachBlueprintContainer(blueprintContainer);
                refreshBlueprintItems(editableCard);
            }

            string modeLabel = cardType switch
            {
                EzSongSelectCardType.GroupedSet => "分组曲包卡 (GroupedSet)",
                EzSongSelectCardType.GroupedDifficulty => "分组难度卡 (GroupedDifficulty)",
                _ => "不展开独立卡 (FlatStandalone)",
            };
            headerHint.Text = $"当前编辑：{modeLabel} · 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin、层级与真删";
        }

        private void applyConfigInPlace()
        {
            var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
            var rank = EzSongSelectCardEditorState.PreviewRank;
            string theme = gameThemeName.Value;

            bool setRebuilt = activeSetCard?.ApplyConfig(config, rank, theme) ?? false;
            bool beatmapRebuilt = activeBeatmapCard?.ApplyConfig(config, rank, theme) ?? false;

            var editableCard = getEditableCard();
            if (editableCard != null && (setRebuilt && editableCard == activeSetCard || beatmapRebuilt && editableCard == activeBeatmapCard))
                refreshBlueprintItems(editableCard);
        }

        private void refreshBlueprintItems(PreviewCardDrawable editableCard)
        {
            if (blueprintContainer == null)
                return;

            suppressSelectionEcho = true;
            try
            {
                blueprintContainer.SetItems(editableCard.GetBlueprintProxies());
                blueprintContainer.SelectById(EzSongSelectCardEditorState.SelectedInstanceId);
            }
            finally
            {
                suppressSelectionEcho = false;
            }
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
                EzSongSelectCardEditorState.PreviewCardTypeChanged -= onPreviewCardTypeChanged;
                EzSongSelectCardEditorState.SelectionChanged -= onSelectionChanged;
                EzSongSelectCardEditorState.PreviewRankChanged -= onPreviewRankChanged;
            }

            base.Dispose(isDisposing);
        }

        /// <summary>
        /// 单张预览卡片渲染器；子项顺序严格复用 <see cref="EzCustomCardLayoutCalculator.LAYER_ORDER"/>。
        /// </summary>
        internal partial class PreviewCardDrawable : Container
        {
            private readonly EzSongSelectCardType cardType;
            private readonly Storage storage;
            private readonly IRenderer? renderer;
            private readonly string initialTheme;

            private readonly Container clipContainer;
            private readonly Box backgroundBox;
            private readonly Container coverLayer;
            private readonly Sprite customBackgroundSprite;
            private readonly Box lampStrip;
            private readonly Container elementsContainer;
            private readonly List<EzSongSelectCardBlueprintProxy> proxies = new List<EzSongSelectCardBlueprintProxy>();

            private string loadedBackgroundPath = string.Empty;
            private Texture? loadedBackgroundTexture;
            private string currentComponentsSignature = "\0";

            internal string[] LayerChildNames => clipContainer.Children.Select(c => c.Name).ToArray();

            internal Container CoverLayerDrawable => coverLayer;

            public PreviewCardDrawable(EzSongSelectCardType cardType, Storage storage, IRenderer? renderer, string initialTheme)
            {
                this.cardType = cardType;
                this.storage = storage;
                this.renderer = renderer;
                this.initialTheme = initialTheme;

                Height = cardType == EzSongSelectCardType.GroupedDifficulty ? 60f : 80f;

                // 严格固化图层顺序：BackgroundBox < CoverLayer < CustomBackgroundLayer < LampStrip < ElementsContainer
                InternalChild = clipContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 10f,
                    Children = new Drawable[]
                    {
                        backgroundBox = new Box
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_BACKGROUND_BOX,
                            RelativeSizeAxes = Axes.Both,
                            Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(EzSongSelectCardTypeConfig.DEFAULT_BACKGROUND_COLOUR, Color4.Black),
                        },
                        coverLayer = new Container
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_COVER,
                            RelativeSizeAxes = Axes.Both,
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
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
                            Name = EzCustomCardLayoutCalculator.LAYER_CUSTOM_BACKGROUND,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Alpha = 0,
                        },
                        lampStrip = new Box
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_LAMP_STRIP,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            RelativeSizeAxes = Axes.Y,
                            Width = 6f,
                            Colour = Color4.Transparent,
                        },
                        elementsContainer = new Container
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_ELEMENTS,
                            RelativeSizeAxes = Axes.Both,
                        },
                    },
                };
            }

            public void AttachBlueprintContainer(EzSongSelectCardBlueprintContainer container) => AddInternal(container);

            public IReadOnlyList<EzSongSelectCardBlueprintProxy> GetBlueprintProxies() => proxies;

            /// <summary>
            /// 应用最新配置；当组件结构/顺序变更触发重建时返回 <c>true</c>。
            /// </summary>
            public bool ApplyConfig(EzSongSelectCardConfig config, ScoreRank previewRank, string globalTheme)
            {
                var typeConfig = config.GetCardConfig(cardType);

                Height = typeConfig.Height;
                clipContainer.CornerRadius = typeConfig.CornerRadius;
                backgroundBox.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(typeConfig.BackgroundColour, Color4.Black);

                EzCustomCardLayoutCalculator.ApplyLayerTransform(coverLayer, typeConfig.Cover);

                updateCustomBackground(typeConfig);

                lampStrip.Width = typeConfig.LampStripWidth;
                lampStrip.Colour = config.GetRankLampColour(previewRank);
                lampStrip.Alpha = typeConfig.LampStripWidth > 0 ? 1 : 0;

                bool rebuilt = false;
                string newSignature = EzCustomCardLayoutCalculator.BuildComponentsSignature(typeConfig.Components);
                if (!string.Equals(newSignature, currentComponentsSignature, StringComparison.Ordinal))
                {
                    currentComponentsSignature = newSignature;
                    rebuildProxies(typeConfig.Components);
                    rebuilt = true;
                }

                for (int i = 0; i < proxies.Count && i < typeConfig.Components.Count; i++)
                {
                    var proxy = proxies[i];
                    var instance = typeConfig.Components[i];

                    if (proxy.VisualContent is OsuSpriteText spriteText)
                        spriteText.Font = spriteText.Font.With(size: instance.Size);
                    else if (proxy.VisualContent is EzStarNumberText starText)
                    {
                        starText.FontSize = instance.Size;
                        starText.UseThemeGlyphs.Value = instance.UseThemeGlyphs ?? true;
                        starText.ThemeName.Value = string.IsNullOrWhiteSpace(instance.ThemeName) ? globalTheme : instance.ThemeName.Trim();
                        starText.UseDynamicColour.Value = config.UseDynamicStarRatingColour;
                    }
                    else
                    {
                        proxy.VisualContent.Scale = new Vector2(Math.Max(0.25f, instance.Size / 16f));
                    }

                    proxy.ApplyFromInstance(instance);
                }

                return rebuilt;
            }

            private void rebuildProxies(IReadOnlyList<EzCardComponentInstance> components)
            {
                proxies.Clear();
                elementsContainer.Clear(disposeChildren: true);

                foreach (var instance in components)
                {
                    Drawable visual = createVisualForType(instance.Type, initialTheme);
                    var proxy = new EzSongSelectCardBlueprintProxy(instance.Id, instance.Type, visual);
                    proxies.Add(proxy);
                    elementsContainer.Add(proxy);
                }
            }

            private void updateCustomBackground(EzSongSelectCardTypeConfig typeConfig)
            {
                var bgTransform = typeConfig.Background;

                if (!bgTransform.Visible)
                {
                    customBackgroundSprite.Alpha = 0;
                    return;
                }

                string requestedPath = typeConfig.CustomBackgroundPath ?? string.Empty;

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

                customBackgroundSprite.Size = EzCustomCardLayoutCalculator.CalculateBackgroundBaseSize(
                    loadedBackgroundTexture.Width,
                    loadedBackgroundTexture.Height,
                    typeConfig.Height);
                customBackgroundSprite.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(typeConfig.TintColour, Color4.White);
                EzCustomCardLayoutCalculator.ApplyLayerTransform(customBackgroundSprite, bgTransform);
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

            private static Drawable createVisualForType(string type, string initialTheme) => type switch
            {
                "Title" => createText("Sample Song Title", 20f, FontWeight.Bold),
                "Artist" => createText("Sample Artist", 14f, FontWeight.SemiBold, Color4.White.Opacity(0.85f)),
                "Status" => createBadge("RANKED", new Color4(0.24f, 0.65f, 0.96f, 1f)),
                "Spread" => createBadge("● ● ● ●", new Color4(0.35f, 0.35f, 0.42f, 0.9f)),
                "LocalRank" => createBadge("S", new Color4(0.95f, 0.78f, 0.25f, 1f)),
                "Dan" => createBadge("DAN", new Color4(0.55f, 0.36f, 0.95f, 1f)),
                EzSongSelectCardElementCatalog.KEY_DIFFICULTY => createText("ANOTHER", 16f, FontWeight.SemiBold),
                "Creator" => createText("Mapper Name", 12f, FontWeight.Medium, Color4.White.Opacity(0.75f)),
                "KeyMode" => createBadge("4K", new Color4(0.22f, 0.24f, 0.32f, 0.95f)),
                EzSongSelectCardElementCatalog.KEY_STAR_RATING => new EzStarNumberText
                {
                    StarRating = sample_star_rating,
                    ThemeName = { Value = initialTheme },
                },
                "Bpm" => createText("180 BPM", 12f, FontWeight.SemiBold),
                "Length" => createText("2:15", 12f, FontWeight.SemiBold),
                "StarCounter" => createText("★ ★ ★", 14f, FontWeight.Bold, new Color4(1f, 0.85f, 0.3f, 1f)),
                "SR" => createBadge("6.42*", new Color4(0.90f, 0.45f, 0.28f, 1f)),
                "PP" => createBadge("412pp", new Color4(0.25f, 0.62f, 0.85f, 1f)),
                "KPS" => createBadge("18.5", new Color4(0.28f, 0.72f, 0.56f, 1f)),
                "Tags" => createBadge("STREAM / TECH", new Color4(0.32f, 0.32f, 0.42f, 0.9f)),
                _ => createText(type, 14f, FontWeight.SemiBold),
            };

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
