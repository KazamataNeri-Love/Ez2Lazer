// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Threading;
using osu.Game.Beatmaps;
using osu.Game.Collections;
using osu.Game.Database;
using osu.Game.EzOsuGame.Analysis;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Layout;
using osu.Game.EzOsuGame.Skills;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.Graphics;
using osu.Game.Graphics.Carousel;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.API;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osuTK.Graphics;

namespace osu.Game.Screens.Select
{
    /// <summary>
    /// 选歌列表自定义卡片几何、间距与 X 轴偏移计算器。
    /// </summary>
    public static class EzCustomCardLayoutCalculator
    {
        public static float CalculatePanelHeight(float setHeight, float difficultyHeight, float standaloneHeight, bool grouped, object model)
        {
            return model switch
            {
                GroupDefinition => PanelGroup.HEIGHT,
                GroupedBeatmapSet => setHeight,
                GroupedBeatmap => grouped ? difficultyHeight : standaloneHeight,
                _ => CarouselItem.DEFAULT_HEIGHT,
            };
        }

        public static float CalculateSpacing(EzSongSelectCardConfig config, bool grouped, CarouselItem top, CarouselItem bottom)
        {
            if ((top.Model is GroupDefinition) ^ (bottom.Model is GroupDefinition))
                return BeatmapCarousel.SPACING * 2;

            if (top.Model is GroupDefinition && bottom.Model is GroupDefinition)
                return -BeatmapCarousel.SPACING;

            var layout = config.Layout;

            if (grouped)
            {
                if (top.Model is GroupedBeatmapSet && bottom.Model is GroupedBeatmapSet)
                    return layout.SpacingSetToSet;

                if (top.Model is GroupedBeatmapSet && bottom.Model is GroupedBeatmap)
                    return layout.SpacingSetToDifficulty;

                if (top.Model is GroupedBeatmap && bottom.Model is GroupedBeatmap)
                    return layout.SpacingDifficultyToDifficulty;

                if (top.Model is GroupedBeatmap && bottom.Model is GroupedBeatmapSet)
                    return layout.SpacingDifficultyToSet;
            }
            else
            {
                return layout.SpacingSingleToSingle;
            }

            return BeatmapCarousel.SPACING;
        }

        public static float CalculateXOffset(EzSongSelectCardXOffsetMode mode, float baseOffset, float factor, float defaultXOffset, float distanceIndex)
        {
            return mode switch
            {
                EzSongSelectCardXOffsetMode.None => baseOffset,
                EzSongSelectCardXOffsetMode.Linear => baseOffset + MathF.Abs(distanceIndex) * factor,
                EzSongSelectCardXOffsetMode.Parabolic => baseOffset + distanceIndex * distanceIndex * factor,
                _ => defaultXOffset,
            };
        }

        public static float CalculatePanelXOffset(
            EzSongSelectCardXOffsetMode mode,
            float baseOffset,
            float factor,
            float defaultPanelXOffset,
            float distanceIndex,
            float selectedAnimationOffset,
            bool isSelectedOrExpanded,
            bool isKeyboardSelected,
            bool isDifficultyOrStandalone)
        {
            float defaultSelectedOffset = Panel.CalculateXOffset(defaultPanelXOffset, isSelectedOrExpanded: true, isKeyboardSelected: true, isDifficultyOrStandalone);
            float stateOffset = Panel.CalculateXOffset(defaultPanelXOffset, isSelectedOrExpanded, isKeyboardSelected, isDifficultyOrStandalone);

            float formulaOffset = mode == EzSongSelectCardXOffsetMode.Default
                ? defaultSelectedOffset
                : CalculateXOffset(mode, baseOffset, factor, defaultSelectedOffset, distanceIndex);

            return formulaOffset
                   + stateOffset - defaultSelectedOffset
                   + (isSelectedOrExpanded ? selectedAnimationOffset : 0f);
        }

        public static float CalculateConfiguredPanelXOffset(
            EzSongSelectLayoutConfig layout,
            EzSongSelectCardType cardType,
            float defaultPanelXOffset,
            float distanceIndex,
            bool isSelectedOrExpanded,
            bool isKeyboardSelected)
        {
            (EzSongSelectCardXOffsetMode mode, float baseOffset, float factor, float selectedAnimationOffset) = cardType switch
            {
                EzSongSelectCardType.GroupedDifficulty =>
                    (layout.GroupedDifficultyXOffsetMode, layout.GroupedDifficultyXOffsetBase, layout.GroupedDifficultyXOffsetFactor, layout.GroupedDifficultySelectedAnimationOffset),
                EzSongSelectCardType.FlatStandalone =>
                    (layout.FlatXOffsetMode, layout.FlatXOffsetBase, layout.FlatXOffsetFactor, layout.SelectedAnimationOffset),
                _ =>
                    (layout.GroupedXOffsetMode, layout.GroupedXOffsetBase, layout.GroupedXOffsetFactor, layout.SelectedAnimationOffset),
            };

            return CalculatePanelXOffset(
                mode,
                baseOffset,
                factor,
                defaultPanelXOffset,
                distanceIndex,
                selectedAnimationOffset,
                isSelectedOrExpanded,
                isKeyboardSelected,
                cardType is EzSongSelectCardType.GroupedDifficulty or EzSongSelectCardType.FlatStandalone);
        }
    }

    /// <summary>
    /// 自定义选歌卡片基类：直接承载与编辑器同源的 <see cref="EzLayoutContainer"/>，
    /// 仅在布局变更事件时重载容器，滚动回收（<c>PrepareForUse</c>）只通过 <see cref="IEzCardDataReceiver"/> 更新数据。
    /// </summary>
    public abstract partial class EzCustomSongSelectPanelBase : Panel
    {
        [Resolved]
        protected BeatmapCarousel Carousel { get; private set; } = null!;

        [Resolved]
        protected EzConfigLayoutStore LayoutStore { get; private set; } = null!;

        private EzLayoutContainer layoutContainer = null!;
        private IEzCardDataReceiver[] receivers = Array.Empty<IEzCardDataReceiver>();
        private bool subscribedToConfigChanged;
        private bool lastSelected;
        private bool lastKeyboardSelected;
        private bool lastExpanded;
        private float lastDistanceIndex = float.NaN;
        private double offsetAnimationUntil;

        public abstract EzSongSelectCardType CardType { get; }

        protected EzSongSelectCardConfig CurrentConfig => Carousel.CustomCardConfig;

        internal EzLayoutContainer CardLayoutContainer => layoutContainer;

        protected EzCustomSongSelectPanelBase(float defaultPanelXOffset)
        {
            PanelXOffset = defaultPanelXOffset;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardDefaults.EnsureDefaultLayout(LayoutStore, CardType);
            Height = Carousel.GetCustomCardHeight(CardType);

            layoutContainer = new EzLayoutContainer(LayoutStore, EzSongSelectCardDefaults.GetLayoutFile(CardType), null)
            {
                RelativeSizeAxes = Axes.Both,
            };
            layoutContainer.OnComponentsLoaded += _ =>
            {
                cacheReceivers();
                syncHeightAndCornerRadius();

                if (Item != null)
                    ReapplyCurrentData();

                RefreshXOffset();
            };

            Content.Child = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = 10f,
                Child = layoutContainer,
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Carousel.CustomCardConfigChanged += onCustomCardConfigChanged;
            subscribedToConfigChanged = true;

            syncHeightAndCornerRadius();
            cacheReceivers();
        }

        private void onCustomCardConfigChanged()
        {
            Schedule(() =>
            {
                if (IsDisposed)
                    return;

                layoutContainer.LoadFromStore();
                syncHeightAndCornerRadius();
                RefreshXOffset();
            });
        }

        private void cacheReceivers()
        {
            receivers = layoutContainer.Components.OfType<IEzCardDataReceiver>().ToArray();
        }

        private void syncHeightAndCornerRadius()
        {
            var bg = layoutContainer.Components.OfType<EzCardBackgroundElement>().FirstOrDefault();
            float targetHeight = Math.Clamp(
                Carousel.GetCustomCardHeight(CardType),
                EzSongSelectCardConfig.MIN_CARD_HEIGHT,
                EzSongSelectCardConfig.MAX_CARD_HEIGHT);

            Height = targetHeight;

            if (bg != null)
            {
                TopLevelContent.CornerRadius = bg.CornerRadius.Value;
                if (Content.Child is Container clip)
                    clip.CornerRadius = bg.CornerRadius.Value;
            }
        }

        protected void DispatchSetData(BeatmapSetInfo beatmapSet)
        {
            foreach (var receiver in receivers)
                receiver.ApplySetData(beatmapSet);
        }

        protected void DispatchBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            foreach (var receiver in receivers)
                receiver.ApplyBeatmapData(beatmap, workingBeatmap, starRating, pp, avgKps, maxKps, chartDan, skillTags);
        }

        protected void DispatchRank(ScoreRank? rank)
        {
            foreach (var receiver in receivers)
                receiver.ApplyRank(rank);
        }

        protected void DispatchDifficultyTint(Color4? accentColour, double starRating)
        {
            foreach (var receiver in receivers)
                receiver.ApplyDifficultyTint(accentColour, starRating);
        }

        protected abstract void ReapplyCurrentData();

        protected override void Update()
        {
            base.Update();

            if (Item == null)
                return;

            var layout = CurrentConfig.Layout;
            bool selectedOrExpanded = Expanded.Value || Selected.Value;
            bool isDifficultyOrStandalone = CardType is EzSongSelectCardType.GroupedDifficulty or EzSongSelectCardType.FlatStandalone;
            float targetHeight = Math.Max(1f, Carousel.GetCustomCardHeight(CardType));
            float distanceIndex = (float)((Item.CarouselYPosition - Carousel.CurrentSelectionYPosition) / targetHeight);

            bool stateChanged = selectedOrExpanded != (lastExpanded || lastSelected)
                                || KeyboardSelected.Value != lastKeyboardSelected;
            bool distanceChanged = !float.IsFinite(lastDistanceIndex) || Math.Abs(distanceIndex - lastDistanceIndex) > 0.001f;

            if (stateChanged)
            {
                RefreshXOffset();
                offsetAnimationUntil = Time.Current + DURATION;
            }
            else if (distanceChanged && Time.Current >= offsetAnimationUntil)
                RefreshXOffset(animated: false);

            lastSelected = Selected.Value;
            lastKeyboardSelected = KeyboardSelected.Value;
            lastExpanded = Expanded.Value;
            lastDistanceIndex = distanceIndex;
        }

        protected override float CalculateTargetXOffset()
        {
            if (Item == null)
                return base.CalculateTargetXOffset();

            var layout = CurrentConfig.Layout;
            float targetHeight = Math.Max(1f, Carousel.GetCustomCardHeight(CardType));
            float distanceIndex = (float)((Item.CarouselYPosition - Carousel.CurrentSelectionYPosition) / targetHeight);

            return EzCustomCardLayoutCalculator.CalculateConfiguredPanelXOffset(
                layout,
                CardType,
                PanelXOffset,
                distanceIndex,
                Expanded.Value || Selected.Value,
                KeyboardSelected.Value);
        }

        protected override void Dispose(bool isDisposing)
        {
            if (subscribedToConfigChanged)
                Carousel.CustomCardConfigChanged -= onCustomCardConfigChanged;

            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 自定义分组曲包标题卡（Grouped BeatmapSet）。
    /// </summary>
    public partial class EzCustomPanelBeatmapSet : EzCustomSongSelectPanelBase
    {
        public Bindable<HashSet<BeatmapInfo>?> VisibleBeatmaps { get; } = new Bindable<HashSet<BeatmapInfo>?>();

        private ScheduledDelegate? scheduledBackgroundRetrieval;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private BeatmapSetOverlay? beatmapOverlay { get; set; }

        [Resolved]
        private ISongSelect? songSelect { get; set; }

        [Resolved]
        private OsuGame? game { get; set; }

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private IBindable<RulesetInfo> ruleset { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved]
        private ManageCollectionsDialog? manageCollectionsDialog { get; set; }

        private GroupedBeatmapSet groupedBeatmapSet => (GroupedBeatmapSet)Item!.Model;

        public override EzSongSelectCardType CardType => EzSongSelectCardType.GroupedSet;

        public EzCustomPanelBeatmapSet()
            : base(20f)
        {
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Expanded.BindValueChanged(_ =>
            {
                foreach (var spread in CardLayoutContainer.Components.OfType<EzCardSpreadDisplay>())
                    spread.Display.Expanded.Value = Expanded.Value;
            }, true);
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();
            ReapplyCurrentData();
        }

        protected override void ReapplyCurrentData()
        {
            if (Item == null)
                return;

            var set = groupedBeatmapSet.BeatmapSet;
            DispatchSetData(set);
            DispatchRank(null);

            foreach (var spread in CardLayoutContainer.Components.OfType<EzCardSpreadDisplay>())
            {
                spread.Display.VisibleBeatmaps.UnbindBindings();
                spread.Display.VisibleBeatmaps.BindTo(VisibleBeatmaps);
                spread.Display.Expanded.Value = Expanded.Value;
            }

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = Schedule(() =>
            {
                if (Item == null)
                    return;

                var rep = groupedBeatmapSet.BeatmapSet.Beatmaps.FirstOrDefault();
                if (rep == null)
                    return;

                var working = beatmaps.GetWorkingBeatmap(rep);
                foreach (var cover in CardLayoutContainer.Components.OfType<EzCardCoverElement>())
                    cover.CurrentBeatmap = working;
            });
        }

        protected override void FreeAfterUse()
        {
            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = null;
            base.FreeAfterUse();
        }

        public override MenuItem[] ContextMenuItems
        {
            get
            {
                if (Item == null)
                    return Array.Empty<MenuItem>();

                List<MenuItem> items = new List<MenuItem>();

                if (beatmapOverlay != null && groupedBeatmapSet.BeatmapSet.OnlineID > 0)
                    items.Add(new OsuMenuItem("Details...", MenuItemType.Standard, () => beatmapOverlay.FetchAndShowBeatmapSet(groupedBeatmapSet.BeatmapSet.OnlineID)));

                return items.ToArray();
            }
        }
    }

    /// <summary>
    /// 自定义分组难度子卡（Grouped Difficulty）。
    /// </summary>
    public partial class EzCustomPanelBeatmap : EzCustomSongSelectPanelBase
    {
        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private IPanelAccentColourProvider? accentColourProvider { get; set; }

        [Resolved(canBeNull: true)]
        private EzAnalysisCache? ezAnalysisCache { get; set; }

        [Resolved(canBeNull: true)]
        private EzSkillProvider? skillProvider { get; set; }

        [Resolved(canBeNull: true)]
        private ISongSelect? songSelect { get; set; }

        [Resolved(canBeNull: true)]
        private IBindable<IReadOnlyList<Mod>>? mods { get; set; }

        private CancellationTokenSource? loadCancellation;
        private double lastStarRating;
        private double lastPp;
        private double lastAvgKps;
        private double lastMaxKps;
        private ScoreRank? lastRank;
        private EzChartDanVerdict? lastChartDan;
        private EzSkillTag[]? lastSkillTags;

        private GroupedBeatmap groupedBeatmap => (GroupedBeatmap)Item!.Model;

        public override EzSongSelectCardType CardType => EzSongSelectCardType.GroupedDifficulty;

        public EzCustomPanelBeatmap()
            : base(60f)
        {
        }

        protected EzCustomPanelBeatmap(float defaultPanelXOffset)
            : base(defaultPanelXOffset)
        {
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();
            ReapplyCurrentData();
        }

        protected override void ReapplyCurrentData()
        {
            if (Item == null)
                return;

            var beatmap = groupedBeatmap.Beatmap;
            lastStarRating = beatmap.StarRating;
            lastPp = 0;
            lastAvgKps = 0;
            lastMaxKps = 0;
            lastRank = Carousel.GetLocalTopRank(beatmap.ID);
            lastChartDan = null;
            lastSkillTags = null;

            Color4? accent = accentColourProvider?.GetAccentColourFor(beatmap);
            var working = CardType == EzSongSelectCardType.FlatStandalone ? beatmaps.GetWorkingBeatmap(beatmap) : null;

            DispatchBeatmapData(beatmap, working, lastStarRating, lastPp, lastAvgKps, lastMaxKps, lastChartDan, lastSkillTags);
            DispatchRank(lastRank);
            DispatchDifficultyTint(accent, lastStarRating);

            loadCancellation?.Cancel();
            loadCancellation?.Dispose();
            loadCancellation = new CancellationTokenSource();
            var token = loadCancellation.Token;

            _ = populateAsyncMetrics(beatmap, accent, token);
        }

        private async Task populateAsyncMetrics(BeatmapInfo beatmap, Color4? accent, CancellationToken token)
        {
            await Task.CompletedTask.ConfigureAwait(false);
        }

        protected override void FreeAfterUse()
        {
            loadCancellation?.Cancel();
            loadCancellation?.Dispose();
            loadCancellation = null;
            base.FreeAfterUse();
        }

        public override MenuItem[] ContextMenuItems => Array.Empty<MenuItem>();
    }

    /// <summary>
    /// 自定义不展开独立卡（Flat Standalone）。
    /// </summary>
    public partial class EzCustomPanelBeatmapStandalone : EzCustomPanelBeatmap
    {
        public override EzSongSelectCardType CardType => EzSongSelectCardType.FlatStandalone;

        public EzCustomPanelBeatmapStandalone()
            : base(20f)
        {
        }
    }
}
