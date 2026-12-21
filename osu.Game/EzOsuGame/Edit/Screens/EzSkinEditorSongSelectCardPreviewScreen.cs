// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.PolygonExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Select;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Edit.Screens
{
    /// <summary>
    /// 选歌组「谱面卡片」独立预览屏。
    /// 仅托管三类真实 <see cref="EzLayoutContainer"/> 卡片容器，所有蓝图交互、选择、缩放、旋转、
    /// 右键 9 宫格菜单、删除与 Undo/Redo 均由原装 <see cref="EzSkinEditorHudLayer"/> 接管。
    /// </summary>
    public partial class EzSkinEditorSongSelectCardPreviewScreen : OsuScreen
    {
        private const float default_card_width = 700f;
        private const float min_card_width = 500f;
        private const float max_fit_zoom = 3.0f;
        private const float min_fit_zoom = 0.5f;
        private const float stack_spacing = 10f;

        /// <summary>
        /// 按真实 <see cref="SongSelect"/> 右列宽度公式计算当前视口下的卡片逻辑宽度。
        /// </summary>
        public static float CalculateCardWidth(float viewportWidth, float viewportHeight)
        {
            if (viewportWidth <= 0f || viewportHeight <= 0f)
                return default_card_width;

            float widescreenBonusWidth = Math.Max(0f, viewportWidth / viewportHeight - 2f);
            float rightMax = default_card_width + widescreenBonusWidth * 300f;
            return Math.Clamp(viewportWidth * 0.5f, min_card_width, rightMax);
        }

        public override bool AllowExternalScreenChange => true;

        public override bool HideOverlaysOnEnter => false;

        public override bool? AllowGlobalTrackControl => false;

        protected override BackgroundScreen? CreateBackground() => null;

        [Resolved]
        private EzConfigLayoutStore layoutStore { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private EzSkinEditorSceneBar? sceneBar { get; set; }

        private Container viewport = null!;
        private Container zoomContainer = null!;
        private FillFlowContainer cardStack = null!;
        private OsuSpriteText headerHint = null!;

        private Container setCardHost = null!;
        private Container difficultyCardHost = null!;
        private Container standaloneCardHost = null!;

        private EzLayoutContainer setContainer = null!;
        private EzLayoutContainer difficultyContainer = null!;
        private EzLayoutContainer standaloneContainer = null!;

        private RightEdgeGuideOverlay setRightEdgeGuide = null!;
        private RightEdgeGuideOverlay difficultyRightEdgeGuide = null!;
        private RightEdgeGuideOverlay standaloneRightEdgeGuide = null!;

        private EzHUDLayer currentLayer = EzHUDLayer.SongSelectCardDifficulty;
        private float currentCardWidth = default_card_width;
        private EzSongSelectLayoutConfig currentLayout = new EzSongSelectLayoutConfig();

        private IBindable<EzHUDLayer>? activeLayerBindable;
        private IWorkingBeatmap? previewBeatmap;
        private RulesetInfo? previewRuleset;
        private readonly Bindable<RulesetInfo> previewRulesetBindable = new Bindable<RulesetInfo>();

        internal EzLayoutContainer SetContainer => setContainer;

        internal EzLayoutContainer DifficultyContainer => difficultyContainer;

        internal EzLayoutContainer StandaloneContainer => standaloneContainer;

        internal RightEdgeGuideOverlay SetRightEdgeGuide => setRightEdgeGuide;

        internal RightEdgeGuideOverlay DifficultyRightEdgeGuide => difficultyRightEdgeGuide;

        internal RightEdgeGuideOverlay StandaloneRightEdgeGuide => standaloneRightEdgeGuide;

        internal float CurrentCardWidth => currentCardWidth;

        internal string? PreviewBeatmapHash => previewBeatmap?.BeatmapInfo.Hash;

        internal bool PreviewComponentsLoaded =>
            setContainer.ComponentsLoaded && difficultyContainer.ComponentsLoaded && standaloneContainer.ComponentsLoaded;

        internal int PreviewDataApplyCount { get; private set; }

        internal int PreviewCardHostCount => cardStack.Count;

        internal bool AllPreviewCardsVisible =>
            PreviewCardHostCount == 3
            && isPreviewCardVisible(setCardHost)
            && isPreviewCardVisible(difficultyCardHost)
            && isPreviewCardVisible(standaloneCardHost);

        internal bool StandalonePreviewVisible =>
            cardStack.Contains(standaloneCardHost)
            && viewport.ScreenSpaceDrawQuad.Intersects(standaloneCardHost.ScreenSpaceDrawQuad);

        public EzSkinEditorSongSelectCardPreviewScreen(IWorkingBeatmap? previewBeatmap = null, RulesetInfo? previewRuleset = null)
        {
            this.previewBeatmap = previewBeatmap;
            this.previewRuleset = previewRuleset;
            if (previewRuleset != null)
                previewRulesetBindable.Value = previewRuleset;

            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
        }

        public void SetSource(IWorkingBeatmap? beatmap, RulesetInfo? ruleset)
        {
            bool unchanged = previewBeatmap?.BeatmapInfo.Hash == beatmap?.BeatmapInfo.Hash
                             && previewRuleset?.ShortName == ruleset?.ShortName;

            previewBeatmap = beatmap;
            previewRuleset = ruleset;

            if (ruleset != null)
                previewRulesetBindable.Value = ruleset;

            if (!unchanged && IsLoaded)
            {
                if (PreviewComponentsLoaded)
                    applyPreviewData();
                else
                    scheduleApplyPreviewData();
            }
        }

        protected override void LogoArriving(OsuLogo? logo, bool resuming)
        {
            base.LogoArriving(logo, resuming);
            logo?.FadeOut();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardDefaults.EnsureDefaultLayout(layoutStore, EzSongSelectCardType.GroupedSet);
            EzSongSelectCardDefaults.EnsureDefaultLayout(layoutStore, EzSongSelectCardType.GroupedDifficulty);
            EzSongSelectCardDefaults.EnsureDefaultLayout(layoutStore, EzSongSelectCardType.FlatStandalone);

            currentLayout = EzSongSelectCardConfigStorage.Load(storage).Layout.Clone();
            currentLayout.Normalize();

            setCardHost = createCardHost(EzSongSelectCardType.GroupedSet, out setContainer, out setRightEdgeGuide);
            difficultyCardHost = createCardHost(EzSongSelectCardType.GroupedDifficulty, out difficultyContainer, out difficultyRightEdgeGuide);
            standaloneCardHost = createCardHost(EzSongSelectCardType.FlatStandalone, out standaloneContainer, out standaloneRightEdgeGuide);
            applyLayout(currentLayout);

            setContainer.OnComponentsLoaded += _ => scheduleApplyPreviewData();
            difficultyContainer.OnComponentsLoaded += _ => scheduleApplyPreviewData();
            standaloneContainer.OnComponentsLoaded += _ => scheduleApplyPreviewData();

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
                        Text = "右上角下拉切换曲包卡 / 难度卡 / 独立卡 · 右侧编辑属性与添加组件",
                    },
                    zoomContainer = new Container
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        AutoSizeAxes = Axes.Both,
                        Child = cardStack = new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, stack_spacing),
                            Children = new Drawable[]
                            {
                                setCardHost,
                                difficultyCardHost,
                                standaloneCardHost,
                            },
                        },
                    },
                },
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            EzSongSelectCardConfigStorage.ConfigChanged += onCardConfigChanged;

            if (sceneBar != null)
            {
                activeLayerBindable = sceneBar.ActiveLayer.GetBoundCopy();
                activeLayerBindable.BindValueChanged(e => applyActiveLayer(e.NewValue), true);
            }
            else
            {
                applyActiveLayer(EzHUDLayer.SongSelectCardDifficulty);
            }

            scheduleApplyPreviewData();
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
                EzSongSelectCardConfigStorage.ConfigChanged -= onCardConfigChanged;

            base.Dispose(isDisposing);
        }

        private void onCardConfigChanged(EzSongSelectCardConfig config)
        {
            Schedule(() =>
            {
                if (IsDisposed)
                    return;

                applyLayout(config.Layout);
            });
        }

        private void applyPreviewData()
        {
            if (previewBeatmap == null || previewRuleset == null)
                return;

            PreviewDataApplyCount++;

            BeatmapInfo beatmap = (BeatmapInfo)previewBeatmap.BeatmapInfo;
            BeatmapSetInfo set = beatmap.BeatmapSet ?? new BeatmapSetInfo();
            WorkingBeatmap? working = previewBeatmap as WorkingBeatmap;
            HashSet<BeatmapInfo> visibleBeatmaps = new HashSet<BeatmapInfo>(set.Beatmaps);

            foreach (var container in new[] { setContainer, difficultyContainer, standaloneContainer })
            {
                if (!container.ComponentsLoaded)
                    continue;

                foreach (var receiver in container.Components.OfType<IEzCardDataReceiver>())
                {
                    receiver.ApplySetData(set);
                    receiver.ApplyBeatmapData(beatmap, working, beatmap.StarRating, 0, 0, 0, null, null);
                    receiver.ApplyRank(null);
                }

                foreach (var spread in container.Components.OfType<EzCardSpreadDisplay>())
                {
                    spread.Display.BeatmapSet.Value = null;
                    if (spread.Display.VisibleBeatmaps is Bindable<HashSet<BeatmapInfo>?> visible)
                        visible.Value = visibleBeatmaps;
                    spread.Display.BeatmapSet.Value = set;
                }

                foreach (var cover in container.Components.OfType<EzCardCoverElement>())
                    cover.CurrentBeatmap = working;
            }
        }

        private void scheduleApplyPreviewData()
        {
            if (!IsLoaded || previewBeatmap == null || previewRuleset == null)
                return;

            Schedule(() =>
            {
                if (IsDisposed || previewBeatmap == null || previewRuleset == null)
                    return;

                if (!setContainer.ComponentsLoaded || !difficultyContainer.ComponentsLoaded || !standaloneContainer.ComponentsLoaded)
                {
                    scheduleApplyPreviewData();
                    return;
                }

                applyPreviewData();
            });
        }

        private void applyLayout(EzSongSelectLayoutConfig layout)
        {
            var normalized = layout.Clone();
            normalized.Normalize();
            currentLayout = normalized;

            setCardHost.Height = normalized.SetCardHeight;
            difficultyCardHost.Height = normalized.DifficultyCardHeight;
            standaloneCardHost.Height = normalized.SingleCardHeight;

            updateGuide(setRightEdgeGuide, EzSongSelectCardType.GroupedSet);
            updateGuide(difficultyRightEdgeGuide, EzSongSelectCardType.GroupedDifficulty);
            updateGuide(standaloneRightEdgeGuide, EzSongSelectCardType.FlatStandalone);
        }

        private void updateGuide(RightEdgeGuideOverlay guide, EzSongSelectCardType type)
        {
            float defaultPanelXOffset = type switch
            {
                EzSongSelectCardType.GroupedDifficulty => 60f,
                EzSongSelectCardType.FlatStandalone or EzSongSelectCardType.GroupedSet => 20f,
                _ => 20f,
            };

            float selected = EzCustomCardLayoutCalculator.CalculateConfiguredPanelXOffset(
                currentLayout,
                type,
                defaultPanelXOffset,
                distanceIndex: 0f,
                isSelectedOrExpanded: true,
                isKeyboardSelected: true);

            float unselected = EzCustomCardLayoutCalculator.CalculateConfiguredPanelXOffset(
                currentLayout,
                type,
                defaultPanelXOffset,
                distanceIndex: 1f,
                isSelectedOrExpanded: false,
                isKeyboardSelected: false);

            guide.UpdateOffsets(selected, unselected);
        }

        public void ApplyActiveLayer(EzHUDLayer layer) => applyActiveLayer(layer);

        private void applyActiveLayer(EzHUDLayer layer)
        {
            currentLayer = layer;

            switch (layer)
            {
                case EzHUDLayer.SongSelectCardSet:
                    setCardHost.Show();
                    setCardHost.Alpha = 1f;
                    difficultyCardHost.Show();
                    difficultyCardHost.Alpha = 1f;
                    standaloneCardHost.Show();
                    standaloneCardHost.Alpha = 1f;
                    headerHint.Text = "当前编辑：曲包卡（分组 Set）· 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin";
                    break;

                case EzHUDLayer.SongSelectCardStandalone:
                    setCardHost.Show();
                    setCardHost.Alpha = 1f;
                    difficultyCardHost.Show();
                    difficultyCardHost.Alpha = 1f;
                    standaloneCardHost.Show();
                    standaloneCardHost.Alpha = 1f;
                    headerHint.Text = "当前编辑：独立卡（不展开 Standalone）· 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin";
                    break;

                case EzHUDLayer.HudOff:
                    setCardHost.Hide();
                    difficultyCardHost.Hide();
                    standaloneCardHost.Hide();
                    headerHint.Text = "HUD 已隐藏";
                    break;

                default:
                    setCardHost.Show();
                    setCardHost.Alpha = 1f;
                    difficultyCardHost.Show();
                    difficultyCardHost.Alpha = 1f;
                    standaloneCardHost.Show();
                    standaloneCardHost.Alpha = 1f;
                    headerHint.Text = "当前编辑：难度卡（分组 Difficulty）· 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin";
                    break;
            }
        }

        private bool isPreviewCardVisible(Container host) =>
            host.Alpha > 0.99f
            && viewport.ScreenSpaceDrawQuad.Intersects(host.ScreenSpaceDrawQuad);

        protected override void Update()
        {
            base.Update();

            if (viewport.DrawWidth <= 0 || viewport.DrawHeight <= 0)
                return;

            float cardWidth = CalculateCardWidth(viewport.DrawWidth, viewport.DrawHeight);

            if (Math.Abs(currentCardWidth - cardWidth) > 0.01f)
            {
                currentCardWidth = cardWidth;
                setCardHost.Width = cardWidth;
                difficultyCardHost.Width = cardWidth;
                standaloneCardHost.Width = cardWidth;
            }

            float stackHeight = setCardHost.Height
                                + stack_spacing
                                + difficultyCardHost.Height
                                + stack_spacing
                                + standaloneCardHost.Height;

            float availableWidth = Math.Max(200f, viewport.DrawWidth - 64f);
            float availableHeight = Math.Max(120f, viewport.DrawHeight - 104f);
            float fitWidth = availableWidth / cardWidth;
            float fitHeight = availableHeight / Math.Max(1f, stackHeight);
            float fitScale = Math.Clamp(Math.Min(fitWidth, fitHeight), min_fit_zoom, max_fit_zoom);
            zoomContainer.Scale = new Vector2(fitScale);
        }

        private Container createCardHost(EzSongSelectCardType type, out EzLayoutContainer layoutContainer, out RightEdgeGuideOverlay guideOverlay)
        {
            string layoutFile = EzSongSelectCardDefaults.GetLayoutFile(type);
            layoutContainer = new EzLayoutContainer(layoutStore, layoutFile, null)
            {
                RelativeSizeAxes = Axes.Both,
            };

            guideOverlay = new RightEdgeGuideOverlay();

            return new PreviewCardHostContainer(previewRulesetBindable)
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                Width = currentCardWidth,
                Height = EzSongSelectCardDefaults.GetDefaultHeight(type),
                Masking = true,
                CornerRadius = 10f,
                Children = new Drawable[]
                {
                    layoutContainer,
                    guideOverlay,
                },
            };
        }

        /// <summary>
        /// 非交互的屏幕右边缘偏移参考线叠加层：直观标注「选中态右边缘」与「未选中态右边缘」。
        /// </summary>
        internal sealed partial class RightEdgeGuideOverlay : CompositeDrawable
        {
            private Box unselectedArea = null!;
            private Box selectedArea = null!;
            private Box unselectedGuide = null!;
            private OsuSpriteText unselectedLabel = null!;
            private Box selectedGuide = null!;
            private OsuSpriteText selectedLabel = null!;

            public float SelectedOffset { get; private set; }

            public float UnselectedOffset { get; private set; }

            public override bool PropagatePositionalInputSubTree => false;

            public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) => false;

            protected override bool ShouldBeConsideredForInput(Drawable child) => false;

            internal bool CanConsiderChildForInput(Drawable child) => ShouldBeConsideredForInput(child);

            public RightEdgeGuideOverlay()
            {
                RelativeSizeAxes = Axes.Both;

                Color4 selectedColour = Color4Extensions.FromHex("#4EBFFF");
                Color4 unselectedColour = Color4Extensions.FromHex("#FFB347");

                InternalChildren = new Drawable[]
                {
                    // 未选中态下位于屏幕右边缘外的区域（浅遮罩）
                    unselectedArea = new Box
                    {
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        RelativeSizeAxes = Axes.Y,
                        Colour = unselectedColour.Opacity(0.08f),
                    },
                    // 选中态下仍位于屏幕右边缘外的区域（加深遮罩）
                    selectedArea = new Box
                    {
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        RelativeSizeAxes = Axes.Y,
                        Colour = selectedColour.Opacity(0.14f),
                    },
                    // 未选中态右边缘参考线
                    unselectedGuide = new Box
                    {
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        RelativeSizeAxes = Axes.Y,
                        Width = 1.5f,
                        Colour = unselectedColour.Opacity(0.85f),
                    },
                    unselectedLabel = new OsuSpriteText
                    {
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        Y = 2f,
                        Font = OsuFont.Default.With(size: 9, weight: FontWeight.SemiBold),
                        Colour = unselectedColour.Opacity(0.9f),
                        Text = "未选中态右边缘",
                    },
                    // 选中态右边缘参考线
                    selectedGuide = new Box
                    {
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        RelativeSizeAxes = Axes.Y,
                        Width = 1.5f,
                        Colour = selectedColour.Opacity(0.9f),
                    },
                    selectedLabel = new OsuSpriteText
                    {
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        Y = 2f,
                        Font = OsuFont.Default.With(size: 9, weight: FontWeight.SemiBold),
                        Colour = selectedColour.Opacity(0.95f),
                        Text = "选中态右边缘",
                    },
                };
            }

            public void UpdateOffsets(float selectedOffset, float unselectedOffset)
            {
                SelectedOffset = selectedOffset;
                UnselectedOffset = unselectedOffset;

                unselectedArea.Width = unselectedOffset;
                selectedArea.Width = selectedOffset;
                unselectedGuide.X = -unselectedOffset;
                unselectedLabel.X = -unselectedOffset - 4f;
                selectedGuide.X = -selectedOffset;
                selectedLabel.X = -selectedOffset - 4f;
            }
        }

        private partial class PreviewCardHostContainer : Container
        {
            private readonly Bindable<RulesetInfo> ruleset;

            public PreviewCardHostContainer(Bindable<RulesetInfo> ruleset)
            {
                this.ruleset = ruleset;
            }

            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
            {
                var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));
                SkinEditorPreviewDependencies.ApplyFallbacks(dependencies, parent);
                dependencies.CacheAs(ruleset);
                return dependencies;
            }
        }
    }
}
