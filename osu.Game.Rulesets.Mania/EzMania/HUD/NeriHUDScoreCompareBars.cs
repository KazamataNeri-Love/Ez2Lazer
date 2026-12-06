// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Fonts;
using osu.Game.EzOsuGame.HUD;
using osu.Game.EzOsuGame.Localization;
using osu.Game.EzOsuGame.Material;
using osu.Game.EzOsuGame.Scoring;
using osu.Game.EzOsuGame.Screens;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation.SkinComponents;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Mania.Scoring;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osuTK;
using osuTK.Graphics;
using Container = osu.Framework.Graphics.Containers.Container;

namespace osu.Game.Rulesets.Mania.EzMania.HUD
{
    public enum NeriScoreCompareBarDirection
    {
        [LocalisableDescription(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_DIRECTION_UPWARD))]
        Upward,

        [LocalisableDescription(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_DIRECTION_DOWNWARD))]
        Downward,

        [LocalisableDescription(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_DIRECTION_LEFTWARD))]
        Leftward,

        [LocalisableDescription(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_DIRECTION_RIGHTWARD))]
        Rightward,
    }

    /// <summary>
    /// Mania 专属 IIDX EX Score 比较柱：在 IIDX_HD / LR2_HD / Raja_NM 下比较 EX Score（2 × Perfect + Great），
    /// 并以跨组件背景层绘制 A / AA / AAA DJ LEVEL 门槛线；其余判定模式保留常规总分比较行为。
    /// </summary>
    [LocalisableDescription(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BARS_COMPONENT_NAME))]
    public partial class NeriHUDScoreCompareBars : EzHUDScoreRaceComponent, ISerialisableDrawable, IMaterialBackdropConsumer
    {
        private const float backdrop_blur_strength = 16;
        private const int static_ghost_query_limit = 10;

        private const float container_padding = 6;
        private const float vertical_track_top = 16;
        private const float vertical_label_area_height = 36;
        private const float vertical_threshold_label_width = 24;
        private const float vertical_threshold_label_gap = 4;

        private const float horizontal_title_width = 56;
        private const float horizontal_title_gap = 6;
        private const float horizontal_value_gap = 6;
        private const float horizontal_value_width = 52;
        private const float horizontal_threshold_label_height = 14;

        private static readonly int[] dj_level_ninths = { 6, 7, 8 };

        private static readonly LocalisableString[] dj_level_labels =
        {
            EzHUDStrings.IIDX_DJ_LEVEL_A,
            EzHUDStrings.IIDX_DJ_LEVEL_AA,
            EzHUDStrings.IIDX_DJ_LEVEL_AAA,
        };

        private static readonly HitResult[] basic_hit_results = Enum.GetValues<HitResult>().Where(r => r.IsBasic()).ToArray();

        public bool UsesFixedAnchor { get; set; }

        public bool WantsMaterialCapture => materialBackdrop.WantsMaterialCapture;

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION1_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION1_DESCRIPTION))]
        public Bindable<EzScoreRaceMetric> CompareCondition1Setting { get; } = new Bindable<EzScoreRaceMetric>(EzScoreRaceMetric.Accuracy);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION2_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION2_DESCRIPTION))]
        public Bindable<EzScoreRaceMetric> CompareCondition2Setting { get; } = new Bindable<EzScoreRaceMetric>(EzScoreRaceMetric.TotalScore);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_RACE_BAR_DIRECTION_LABEL), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_DIRECTION_DESCRIPTION))]
        public Bindable<NeriScoreCompareBarDirection> BarDirection { get; } = new Bindable<NeriScoreCompareBarDirection>(NeriScoreCompareBarDirection.Upward);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_BAR_HEIGHT_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_BAR_HEIGHT_DESCRIPTION))]
        public BindableNumber<float> BarHeight { get; } = new BindableNumber<float>(120)
        {
            MinValue = 40,
            MaxValue = 400,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_BAR_WIDTH_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_BAR_WIDTH_DESCRIPTION))]
        public BindableNumber<float> BarWidth { get; } = new BindableNumber<float>(38)
        {
            MinValue = 10,
            MaxValue = 80,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_SPACING_LABEL), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_BAR_SPACING_DESCRIPTION))]
        public BindableNumber<float> BarSpacing { get; } = new BindableNumber<float>(4)
        {
            MinValue = 0,
            MaxValue = 40,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_BORDER_THICKNESS_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_BORDER_THICKNESS_DESCRIPTION),
            SettingControlType = typeof(SettingsPercentageSlider<float>))]
        public BindableFloat BorderThicknessPercent { get; } = new BindableFloat(0.04f)
        {
            MinValue = 0,
            MaxValue = 0.3f,
            Precision = 0.01f,
        };

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_SHEEN_WIDTH_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_SHEEN_WIDTH_DESCRIPTION),
            SettingControlType = typeof(SettingsPercentageSlider<float>))]
        public BindableFloat SheenWidthPercent { get; } = new BindableFloat(0.12f)
        {
            MinValue = 0,
            MaxValue = 0.5f,
            Precision = 0.01f,
        };

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_SHOW_TITLE_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_SHOW_TITLE_DESCRIPTION))]
        public BindableBool ShowTitle { get; } = new BindableBool(true);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_SHOW_VALUE_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_SHOW_VALUE_DESCRIPTION))]
        public BindableBool ShowValue { get; } = new BindableBool(true);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_NOW_COLOUR_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_NOW_COLOUR_DESCRIPTION),
            SettingControlType = typeof(EzSettingsColour))]
        public BindableColour4 NowBarColour { get; } = new BindableColour4(Colour4.FromHex("99EB47").Opacity(0.85f));

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION1_COLOUR_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION1_COLOUR_DESCRIPTION),
            SettingControlType = typeof(EzSettingsColour))]
        public BindableColour4 CompareCondition1BarColour { get; } = new BindableColour4(Colour4.FromHex("2E576B").Opacity(0.85f));

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION2_COLOUR_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_CONDITION2_COLOUR_DESCRIPTION),
            SettingControlType = typeof(EzSettingsColour))]
        public BindableColour4 CompareCondition2BarColour { get; } = new BindableColour4(Colour4.FromHex("FFDD55").Opacity(0.85f));

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_THRESHOLD_COLOUR_LABEL), nameof(EzHUDStrings.IIDX_SCORE_COMPARE_THRESHOLD_COLOUR_DESCRIPTION),
            SettingControlType = typeof(EzSettingsColour))]
        public BindableColour4 ThresholdLineColour { get; } = new BindableColour4(Colour4.White.Opacity(0.55f));

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SCORE_COMPARE_BACKGROUND_VISIBLE_LABEL), nameof(EzHUDStrings.SCORE_COMPARE_BACKGROUND_VISIBLE_DESCRIPTION))]
        public BindableBool BackgroundVisible { get; } = new BindableBool(true);

        [SettingSource(typeof(SkinnableComponentStrings), nameof(SkinnableComponentStrings.CornerRadius), nameof(SkinnableComponentStrings.CornerRadiusDescription),
            SettingControlType = typeof(SettingsPercentageSlider<float>))]
        public new BindableFloat CornerRadius { get; } = new BindableFloat(0.12f)
        {
            MinValue = 0,
            MaxValue = 0.5f,
            Precision = 0.01f,
        };

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.BACKDROP_BLUR_LABEL), nameof(EzHUDStrings.BACKDROP_BLUR_DESCRIPTION))]
        public BindableBool BackdropBlurEnabled { get; } = new BindableBool(false);

        private readonly EzMaterialContainer materialBackdrop;
        private readonly Container backgroundLayer;
        private Container barsContainer = null!;
        private Container thresholdLayer = null!;
        private readonly Box[] thresholdLines = new Box[3];
        private readonly OsuSpriteText[] thresholdLabels = new OsuSpriteText[3];
        private readonly CompareBar[] bars = new CompareBar[3];

        private EzScoreRaceTimelineScoreProcessor? ghostProcessor1;
        private EzScoreRaceTimelineScoreProcessor? ghostProcessor2;
        private EzScoreRaceState? boundState1;
        private EzScoreRaceState? boundState2;
        private ScoreInfo? boundStaticScore1;
        private ScoreInfo? boundStaticScore2;

        private bool refreshScheduled;
        private long lastNowBarScore = long.MinValue;
        private long lastTheoreticalScore1 = long.MinValue;
        private long lastTheoreticalScore2 = long.MinValue;
        private double lastProcessorUpdateTime;
        private bool passiveMode;
        private EzScoreRaceService? interestService;

        private IBindableDictionary<string, EzScoreRaceState>? stateLookup;
        private IBindable<bool>? scoreRaceEnabled;

        private IBeatmap? cachedBeatmap;
        private int cachedMaximumPerfect;
        private bool hasCachedMaximumPerfect;
        private bool lastResolvedIidxMode;
        private long lastResolvedMaxEx = -1;

        public NeriHUDScoreCompareBars()
        {
            Width = 3 * BarWidth.Value + 2 * BarSpacing.Value + container_padding * 2;
            Height = BarHeight.Value + vertical_label_area_height + container_padding * 2;
            Masking = true;

            InternalChild = backgroundLayer = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Alpha = 0,
                Children = new Drawable[]
                {
                    materialBackdrop = new EzMaterialContainer(),
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = Color4.White.Opacity(0.12f),
                    },
                },
            };
        }

        /// <summary>
        /// 仅 IIDX_HD / LR2_HD / Raja_NM 启用 IIDX EX 计分比较与 DJ LEVEL 门槛线。
        /// </summary>
        public static bool IsIidxExJudgeMode(EzEnumJudgeMode? judgeMode)
            => judgeMode is EzEnumJudgeMode.IIDX_HD or EzEnumJudgeMode.LR2_HD or EzEnumJudgeMode.Raja_NM;

        public static long ComputeExScore(int perfect, int great)
        {
            if (perfect < 0 || great < 0)
                return 0;

            return 2L * perfect + great;
        }

        public static long ComputeMaxExScore(int maximumPerfect)
            => maximumPerfect > 0 ? 2L * maximumPerfect : 0;

        /// <summary>
        /// 计算 DJ LEVEL 门槛 EX（<c>ceil(ninths × MaxEX / 9)</c>，6=A / 7=AA / 8=AAA），全程整数防溢出。
        /// </summary>
        public static long ComputeDjLevelThresholdEx(long maxExScore, int ninths)
        {
            if (maxExScore <= 0 || ninths <= 0)
                return 0;

            long quotient = maxExScore / 9;
            long remainder = maxExScore % 9;
            return quotient * ninths + (remainder * ninths + 8) / 9;
        }

        public static long ComputeTheoreticalMaxExScore(IReadOnlyDictionary<HitResult, int> statistics, long maxExScore)
        {
            if (maxExScore <= 0)
                return 0;

            long judgedBasicCount = 0;

            for (int i = 0; i < basic_hit_results.Length; i++)
            {
                int count = statistics.GetValueOrDefault(basic_hit_results[i]);

                if (count > 0)
                    judgedBasicCount += count;
            }

            long theoreticalEx = 2L * judgedBasicCount;
            return Math.Min(theoreticalEx, maxExScore);
        }

        /// <summary>
        /// 静态回退模式下校验并计算历史成绩的 EX Score；分母与当前谱面不一致或统计非法时返回 false。
        /// </summary>
        public static bool TryComputeStaticGhostExScore(ScoreInfo? scoreInfo, int currentBeatmapMaxPerfect, out long exScore)
        {
            exScore = 0;

            if (scoreInfo == null || currentBeatmapMaxPerfect <= 0 || scoreInfo.Statistics.Count == 0)
                return false;

            if (!scoreInfo.MaximumStatistics.TryGetValue(HitResult.Perfect, out int scoreMaxPerfect)
                || scoreMaxPerfect != currentBeatmapMaxPerfect)
                return false;

            int perfect = scoreInfo.Statistics.GetValueOrDefault(HitResult.Perfect);
            int great = scoreInfo.Statistics.GetValueOrDefault(HitResult.Great);

            if (perfect < 0 || great < 0 || (long)perfect + great > scoreMaxPerfect)
                return false;

            exScore = ComputeExScore(perfect, great);
            return true;
        }

        private bool isIidxExMode => ScoreProcessor is ManiaScoreProcessor mania && IsIidxExJudgeMode(mania.JudgeModeOverride);

        private bool isLiveScoreRaceAvailable => ScoreRaceService != null && ScoreRaceService.Enabled.Value;

        protected override void LoadComplete()
        {
            barsContainer = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Padding = new MarginPadding(container_padding),
                Alpha = 0,
            };

            thresholdLayer = new Container
            {
                RelativeSizeAxes = Axes.None,
                Alpha = 0,
            };

            for (int i = 0; i < dj_level_ninths.Length; i++)
            {
                thresholdLines[i] = new Box
                {
                    RelativeSizeAxes = Axes.None,
                };

                thresholdLabels[i] = new OsuSpriteText
                {
                    Text = dj_level_labels[i],
                    Font = EzGameplayFont.GetFont(size: 9),
                };

                thresholdLayer.Add(thresholdLines[i]);
                thresholdLayer.Add(thresholdLabels[i]);
            }

            barsContainer.Add(thresholdLayer);

            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = new CompareBar();
                barsContainer.Add(bars[i]);
            }

            AddInternal(barsContainer);

            base.LoadComplete();

            BackgroundVisible.BindValueChanged(_ => updateBackgroundVisibility(), true);
            BackdropBlurEnabled.BindValueChanged(_ => SyncMaterialCaptureState(), true);

            CompareCondition1Setting.BindValueChanged(_ => refreshGhostBars(), true);
            CompareCondition2Setting.BindValueChanged(_ => refreshGhostBars(), true);
            BarDirection.BindValueChanged(_ => layoutBars());
            BarHeight.BindValueChanged(_ => layoutBars());
            BarWidth.BindValueChanged(_ => layoutBars());
            BarSpacing.BindValueChanged(_ => layoutBars());
            BorderThicknessPercent.BindValueChanged(_ => layoutBars());
            SheenWidthPercent.BindValueChanged(_ => layoutBars());

            NowBarColour.BindValueChanged(_ => onBarColourChanged());
            CompareCondition1BarColour.BindValueChanged(_ => onBarColourChanged());
            CompareCondition2BarColour.BindValueChanged(_ => onBarColourChanged());
            ThresholdLineColour.BindValueChanged(_ => updateThresholdColour(), true);

            ShowTitle.BindValueChanged(_ => updateTextVisibility(), true);
            ShowValue.BindValueChanged(_ => updateTextVisibility(), true);

            layoutBars();
        }

        private void updateTextVisibility()
        {
            foreach (var bar in bars)
                bar.SetTextVisibility(ShowTitle.Value, ShowValue.Value);
        }

        public void SyncMaterialCaptureState()
        {
            materialBackdrop.MaterialVisible = BackgroundVisible.Value && BackdropBlurEnabled.Value;
            materialBackdrop.BlurSigma = new Vector2(backdrop_blur_strength);
            materialBackdrop.SyncMaterialCaptureState();
        }

        protected override void Update()
        {
            base.Update();

            syncScoreProcessorState();
            updateCurrentAndTheoreticalBars();

            float effectiveCornerRadius = CornerRadius.Value * Math.Min(DrawWidth, DrawHeight);
            base.CornerRadius = effectiveCornerRadius;
            materialBackdrop.GlassCornerRadius = effectiveCornerRadius;

            if (passiveMode)
                return;

            if (Time.Current - lastProcessorUpdateTime >= 50)
            {
                ghostProcessor1?.UpdateScore();
                ghostProcessor2?.UpdateScore();
                lastProcessorUpdateTime = Time.Current;
            }
        }

        protected override void OnGameplayClockResolved(GameplayClockContainer clock)
        {
            base.OnGameplayClockResolved(clock);

            if (ghostProcessor1 != null)
                ghostProcessor1.ReferenceClock = clock;

            if (ghostProcessor2 != null)
                ghostProcessor2.ReferenceClock = clock;
        }

        protected override void OnSessionReady()
        {
            if (ScoreRaceService != null && scoreRaceEnabled == null)
            {
                scoreRaceEnabled = ScoreRaceService.Enabled.GetBoundCopy();
                scoreRaceEnabled.BindValueChanged(onScoreRaceEnabledChanged);
            }

            bindStateLookupWhenAvailable();
        }

        private void onScoreRaceEnabledChanged(ValueChangedEvent<bool> _)
            => bindStateLookupWhenAvailable();

        private void bindStateLookupWhenAvailable()
        {
            if (isLiveScoreRaceAvailable)
                activateLive();
            else
                activatePassive();
        }

        private void ensureGhostProcessors()
        {
            if (ghostProcessor1 != null)
                return;

            ghostProcessor1 = new EzScoreRaceTimelineScoreProcessor();
            ghostProcessor2 = new EzScoreRaceTimelineScoreProcessor();

            if (GameplayClockContainer != null)
            {
                ghostProcessor1.ReferenceClock = GameplayClockContainer;
                ghostProcessor2.ReferenceClock = GameplayClockContainer;
            }

            AddInternal(ghostProcessor1);
            AddInternal(ghostProcessor2);

            ghostProcessor1.SnapshotUpdated += onGhost1SnapshotUpdated;
            ghostProcessor2.SnapshotUpdated += onGhost2SnapshotUpdated;
        }

        private void onGhost1SnapshotUpdated(EzScoreTimelineSnapshot _) => updateGhostCompareBar(1);

        private void onGhost2SnapshotUpdated(EzScoreTimelineSnapshot _) => updateGhostCompareBar(2);

        private void activateLive()
        {
            passiveMode = false;
            boundStaticScore1 = null;
            boundStaticScore2 = null;

            var service = ScoreRaceService!;

            registerInterest(service);
            ensureGhostProcessors();

            if (stateLookup == null)
            {
                stateLookup = service.States.GetBoundCopy();
                stateLookup.BindCollectionChanged(onStatesChanged, true);
            }

            barsContainer.Alpha = 1;
            updateBackgroundVisibility();
            refreshPickedGhosts();
        }

        private void activatePassive()
        {
            passiveMode = true;

            unregisterInterest();

            if (stateLookup != null)
            {
                stateLookup.UnbindAll();
                stateLookup = null;
            }

            bindProcessorToState(ghostProcessor1, ref boundState1, null);
            bindProcessorToState(ghostProcessor2, ref boundState2, null);

            barsContainer.Alpha = 1;
            updateBackgroundVisibility();
            refreshStaticGhosts();
        }

        private void onStatesChanged(object? sender, NotifyDictionaryChangedEventArgs<string, EzScoreRaceState> e)
        {
            if (!refreshScheduled)
            {
                refreshScheduled = true;
                Scheduler.AddOnce(scheduleRefresh);
            }
        }

        private void scheduleRefresh()
        {
            refreshScheduled = false;

            if (!passiveMode)
                refreshPickedGhosts();
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
            {
                unregisterInterest();

                scoreRaceEnabled?.UnbindAll();
                scoreRaceEnabled = null;

                stateLookup?.UnbindAll();
                stateLookup = null;

                if (ghostProcessor1 != null)
                    ghostProcessor1.SnapshotUpdated -= onGhost1SnapshotUpdated;

                if (ghostProcessor2 != null)
                    ghostProcessor2.SnapshotUpdated -= onGhost2SnapshotUpdated;

                ghostProcessor1?.Dispose();
                ghostProcessor2?.Dispose();
            }

            base.Dispose(isDisposing);
        }

        private void registerInterest(EzScoreRaceService service)
        {
            if (interestService != null)
                return;

            service.RegisterInterest();
            interestService = service;
        }

        private void unregisterInterest()
        {
            if (interestService == null)
                return;

            interestService.UnregisterInterest();
            interestService = null;
        }

        private void refreshGhostBars()
        {
            lastTheoreticalScore1 = long.MinValue;
            lastTheoreticalScore2 = long.MinValue;

            if (passiveMode)
                refreshStaticGhosts();
            else
                refreshPickedGhosts();

            updateCurrentAndTheoreticalBars();
        }

        private void syncScoreProcessorState()
        {
            bool iidxMode = isIidxExMode;
            long maxEx = iidxMode ? ComputeMaxExScore(getCurrentBeatmapMaxPerfect()) : 0;

            if (iidxMode != lastResolvedIidxMode || maxEx != lastResolvedMaxEx)
            {
                lastResolvedIidxMode = iidxMode;
                lastResolvedMaxEx = maxEx;
                layoutBars();
            }
        }

        private int getCurrentBeatmapMaxPerfect()
        {
            if (ScoreProcessor == null)
                return 0;

            var beatmap = ScoreProcessor.Beatmap.Value;

            if (beatmap == null)
                return 0;

            if (hasCachedMaximumPerfect && ReferenceEquals(cachedBeatmap, beatmap))
                return cachedMaximumPerfect;

            try
            {
                cachedMaximumPerfect = ScoreProcessor.MaximumStatistics.GetValueOrDefault(HitResult.Perfect);
                cachedBeatmap = beatmap;
                hasCachedMaximumPerfect = true;
                return cachedMaximumPerfect;
            }
            catch (InvalidOperationException)
            {
                return 0;
            }
        }

        private long getLiveBarScore()
        {
            if (!isIidxExMode)
                return GetLiveDisplayScore();

            if (ScoreProcessor == null)
                return 0;

            int perfect = ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Perfect);
            int great = ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Great);
            return ComputeExScore(perfect, great);
        }

        private void updateCurrentAndTheoreticalBars()
        {
            long barScoreScale = getBarScoreScale();
            long nowBarScore = getLiveBarScore();

            if (nowBarScore != lastNowBarScore)
            {
                bars[0].UpdateValues(EzHUDStrings.SCORE_COMPARE_NOW_LABEL, formatScore(nowBarScore), nowBarScore, barScoreScale, getBarColour(0));
                lastNowBarScore = nowBarScore;
            }

            if (CompareCondition1Setting.Value == EzScoreRaceMetric.TheoreticalMaxScore)
                updateTheoreticalCompareBar(1, CompareCondition1Setting.Value, barScoreScale, ref lastTheoreticalScore1);

            if (CompareCondition2Setting.Value == EzScoreRaceMetric.TheoreticalMaxScore)
                updateTheoreticalCompareBar(2, CompareCondition2Setting.Value, barScoreScale, ref lastTheoreticalScore2);
        }

        private void updateGhostCompareBar(int conditionIndex)
        {
            var metric = conditionIndex == 1 ? CompareCondition1Setting.Value : CompareCondition2Setting.Value;

            if (metric == EzScoreRaceMetric.TheoreticalMaxScore)
                return;

            var processor = conditionIndex == 1 ? ghostProcessor1 : ghostProcessor2;
            long barScoreScale = getBarScoreScale();

            if (processor == null || !SupportsGhostRace)
            {
                bars[conditionIndex].UpdateValues(metric.GetLocalisableDescription(), string.Empty, 0, barScoreScale, getBarColour(conditionIndex), 0);
                return;
            }

            if (isIidxExMode)
            {
                var timeline = processor.State?.Timeline;

                if (timeline == null || barScoreScale <= 0)
                {
                    bars[conditionIndex].UpdateValues(metric.GetLocalisableDescription(), string.Empty, 0, barScoreScale, getBarColour(conditionIndex), 0);
                    return;
                }

                long barEx = ComputeExScore(processor.Perfect.Value, processor.Great.Value);
                long finalEx = ComputeExScore(timeline.FinalSnapshot.Perfect, timeline.FinalSnapshot.Great);
                string label = barEx > 0 ? formatScore(barEx) : string.Empty;

                bars[conditionIndex].UpdateValues(
                    metric.GetLocalisableDescription(),
                    label,
                    barEx,
                    barScoreScale,
                    getBarColour(conditionIndex),
                    finalEx);
                return;
            }

            long barScore = processor.TotalScore.Value;
            string scoreLabel = barScore > 0 ? formatScore(barScore) : string.Empty;
            bars[conditionIndex].UpdateValues(
                metric.GetLocalisableDescription(),
                scoreLabel,
                barScore,
                barScoreScale,
                getBarColour(conditionIndex),
                processor.State?.ScoreInfo.TotalScore);
        }

        private void updateStaticCompareBar(int conditionIndex)
        {
            var metric = conditionIndex == 1 ? CompareCondition1Setting.Value : CompareCondition2Setting.Value;

            if (metric == EzScoreRaceMetric.TheoreticalMaxScore)
                return;

            var scoreInfo = conditionIndex == 1 ? boundStaticScore1 : boundStaticScore2;
            long barScoreScale = getBarScoreScale();

            if (scoreInfo == null || !SupportsGhostRace)
            {
                bars[conditionIndex].UpdateValues(metric.GetLocalisableDescription(), string.Empty, 0, barScoreScale, getBarColour(conditionIndex));
                return;
            }

            if (isIidxExMode)
            {
                int currentMaxPerfect = getCurrentBeatmapMaxPerfect();

                if (!TryComputeStaticGhostExScore(scoreInfo, currentMaxPerfect, out long staticEx))
                {
                    bars[conditionIndex].UpdateValues(metric.GetLocalisableDescription(), string.Empty, 0, barScoreScale, getBarColour(conditionIndex), 0);
                    return;
                }

                string exLabel = staticEx > 0 ? formatScore(staticEx) : string.Empty;
                bars[conditionIndex].UpdateValues(
                    metric.GetLocalisableDescription(),
                    exLabel,
                    staticEx,
                    barScoreScale,
                    getBarColour(conditionIndex));
                return;
            }

            long barScore = scoreInfo.TotalScore;
            string label = barScore > 0 ? formatScore(barScore) : string.Empty;
            bars[conditionIndex].UpdateValues(
                metric.GetLocalisableDescription(),
                label,
                barScore,
                barScoreScale,
                getBarColour(conditionIndex));
        }

        private void updateTheoreticalCompareBar(int barIndex, EzScoreRaceMetric metric, long barScoreScale, ref long lastCachedScore)
        {
            long theoreticalScore = getTheoreticalScoreAtTime(barScoreScale);

            if (theoreticalScore == lastCachedScore)
                return;

            lastCachedScore = theoreticalScore;

            bars[barIndex].UpdateValues(
                metric.GetLocalisableDescription(),
                formatScore(theoreticalScore),
                theoreticalScore,
                barScoreScale,
                getBarColour(barIndex),
                barScoreScale);
        }

        private void refreshStaticGhosts()
        {
            var scores = QueryStaticGhostScores(EzScoreModFilter.Any, static_ghost_query_limit);

            boundStaticScore1 = pickBestScoreInfo(scores, CompareCondition1Setting.Value);
            boundStaticScore2 = pickBestScoreInfo(scores, CompareCondition2Setting.Value);

            updateStaticCompareBar(1);
            updateStaticCompareBar(2);
        }

        private void refreshPickedGhosts()
        {
            if (stateLookup == null || stateLookup.Count == 0)
            {
                bindProcessorToState(ghostProcessor1, ref boundState1, null);
                bindProcessorToState(ghostProcessor2, ref boundState2, null);
                updateGhostCompareBar(1);
                updateGhostCompareBar(2);
                return;
            }

            var states = stateLookup.Values.OrderByDescending(s => s.ScoreInfo.TotalScore).ToList();

            EzScoreRaceState? newState1 = pickBestState(states, CompareCondition1Setting.Value);
            EzScoreRaceState? newState2 = pickBestState(states, CompareCondition2Setting.Value);

            bindProcessorToState(ghostProcessor1, ref boundState1, newState1);
            bindProcessorToState(ghostProcessor2, ref boundState2, newState2);

            updateGhostCompareBar(1);
            updateGhostCompareBar(2);
        }

        private static EzScoreRaceState? pickBestState(List<EzScoreRaceState> states, EzScoreRaceMetric metric)
        {
            if (metric == EzScoreRaceMetric.TheoreticalMaxScore)
                return null;

            if (states.Count == 0)
                return null;

            if (metric == EzScoreRaceMetric.TotalScore)
                return states.OrderByDescending(s => s.ScoreInfo.TotalScore).ThenByDescending(s => s.ScoreInfo.Date).FirstOrDefault();

            return applyMetricOrdering(
                states,
                metric,
                s => s.ScoreInfo.TotalScore,
                s => s.ScoreInfo.Accuracy,
                s => s.ScoreInfo.MaxCombo,
                s => s.ScoreInfo.Statistics.Where(kv => kv.Key.IsMiss()).Sum(kv => kv.Value)
            ).FirstOrDefault();
        }

        private static ScoreInfo? pickBestScoreInfo(List<ScoreInfo> scores, EzScoreRaceMetric metric)
        {
            if (metric == EzScoreRaceMetric.TheoreticalMaxScore)
                return null;

            if (scores.Count == 0)
                return null;

            if (metric == EzScoreRaceMetric.TotalScore)
                return scores.OrderByDescending(s => s.TotalScore).ThenByDescending(s => s.Date).FirstOrDefault();

            return applyMetricOrdering(
                scores,
                metric,
                s => s.TotalScore,
                s => s.Accuracy,
                s => s.MaxCombo,
                EzLocalScoreQueries.GetMissCount
            ).FirstOrDefault();
        }

        private static IOrderedEnumerable<T> applyMetricOrdering<T>(
            IEnumerable<T> source,
            EzScoreRaceMetric metric,
            Func<T, long> totalScore,
            Func<T, double> accuracy,
            Func<T, int> combo,
            Func<T, int> missCount)
        {
            return metric switch
            {
                EzScoreRaceMetric.Accuracy => source.OrderByDescending(accuracy).ThenByDescending(totalScore),
                EzScoreRaceMetric.MaxCombo => source.OrderByDescending(combo).ThenByDescending(totalScore),
                EzScoreRaceMetric.MissCount => source.OrderBy(missCount).ThenByDescending(totalScore),
                _ => source.OrderByDescending(totalScore),
            };
        }

        private void bindProcessorToState(EzScoreRaceTimelineScoreProcessor? processor, ref EzScoreRaceState? currentBound, EzScoreRaceState? newState)
        {
            if (currentBound == newState)
                return;

            if (currentBound != null)
            {
                processor?.Reset();
                currentBound = null;
            }

            if (newState != null && processor != null)
            {
                processor.BindTo(newState);
                currentBound = newState;
            }
        }

        private void updateBackgroundVisibility()
        {
            backgroundLayer.Alpha = BackgroundVisible.Value ? 1 : 0;
            SyncMaterialCaptureState();
        }

        private Color4 getBarColour(int barIndex)
        {
            Colour4 colour = barIndex switch
            {
                0 => NowBarColour.Value,
                1 => CompareCondition1BarColour.Value,
                _ => CompareCondition2BarColour.Value,
            };

            return colour;
        }

        private void onBarColourChanged()
        {
            foreach (var bar in bars)
                bar.InvalidateColour();

            refreshCurrentBarValues();
        }

        private void refreshCurrentBarValues()
        {
            lastNowBarScore = long.MinValue;
            lastTheoreticalScore1 = long.MinValue;
            lastTheoreticalScore2 = long.MinValue;

            updateCurrentAndTheoreticalBars();

            if (passiveMode)
            {
                updateStaticCompareBar(1);
                updateStaticCompareBar(2);
            }
            else
            {
                updateGhostCompareBar(1);
                updateGhostCompareBar(2);
            }
        }

        private void updateThresholdColour()
        {
            Color4 colour = ThresholdLineColour.Value;

            for (int i = 0; i < thresholdLines.Length; i++)
            {
                thresholdLines[i].Colour = colour;
                thresholdLabels[i].Colour = colour;
            }
        }

        private static string formatScore(long score) => score.ToString("N0");

        private long getTheoreticalScoreAtTime(long barScoreScale)
        {
            if (ScoreProcessor == null)
                return 0;

            if (isIidxExMode)
                return ComputeTheoreticalMaxExScore(ScoreProcessor.Statistics, barScoreScale);

            return ScoreProcessor.GetTheoreticalPerfectJudgedDisplayScore();
        }

        private long getBarScoreScale()
        {
            if (isIidxExMode)
                return ComputeMaxExScore(getCurrentBeatmapMaxPerfect());

            if (ScoreProcessor != null && ScoreProcessor.MaximumTotalScore > 0)
                return ScoreProcessor.MaximumTotalScore;

            return (long)ScoreProcessor.MAX_SCORE;
        }

        private void layoutBars()
        {
            float barThickness = BarWidth.Value;
            float barAxisLength = BarHeight.Value;
            float spacing = BarSpacing.Value;
            var direction = BarDirection.Value;
            bool horizontal = isHorizontal(direction);
            bool showThresholds = isIidxExMode;
            float borderThickness = resolveBorderThickness(barThickness);
            float sheenWidth = resolveSheenWidth(barThickness, borderThickness);

            if (!horizontal)
            {
                float leftLabelOffset = showThresholds ? vertical_threshold_label_width + vertical_threshold_label_gap : 0;
                float trackWidth = bars.Length * barThickness + (bars.Length - 1) * spacing;

                Width = leftLabelOffset + trackWidth + container_padding * 2;
                Height = barAxisLength + vertical_label_area_height + container_padding * 2;

                layoutThresholdLayerVertical(showThresholds, direction, leftLabelOffset, trackWidth, barAxisLength);

                for (int i = 0; i < bars.Length; i++)
                {
                    var bar = bars[i];
                    bar.Configure(direction, barAxisLength, barThickness, borderThickness, sheenWidth);
                    bar.Anchor = Anchor.TopLeft;
                    bar.Origin = Anchor.TopLeft;
                    bar.X = leftLabelOffset + i * (barThickness + spacing);
                    bar.Y = 0;
                    bar.Width = barThickness;
                    bar.Height = barAxisLength + vertical_label_area_height;
                    bar.ResetVisualCache();
                }
            }
            else
            {
                float topThresholdOffset = showThresholds ? horizontal_threshold_label_height : 0;
                float trackLeftX = horizontal_title_width + horizontal_title_gap;
                float trackHeight = bars.Length * barThickness + (bars.Length - 1) * spacing;
                float totalBarWidth = trackLeftX + barAxisLength + horizontal_value_gap + horizontal_value_width;

                Width = totalBarWidth + container_padding * 2;
                Height = topThresholdOffset + trackHeight + container_padding * 2;

                layoutThresholdLayerHorizontal(showThresholds, direction, trackLeftX, topThresholdOffset, barAxisLength, trackHeight);

                for (int i = 0; i < bars.Length; i++)
                {
                    var bar = bars[i];
                    bar.Configure(direction, barAxisLength, barThickness, borderThickness, sheenWidth);
                    bar.Anchor = Anchor.TopLeft;
                    bar.Origin = Anchor.TopLeft;
                    bar.X = 0;
                    bar.Y = topThresholdOffset + i * (barThickness + spacing);
                    bar.Width = totalBarWidth;
                    bar.Height = barThickness;
                    bar.ResetVisualCache();
                }
            }

            updateThresholdColour();
            refreshCurrentBarValues();
        }

        private void layoutThresholdLayerVertical(bool visible, NeriScoreCompareBarDirection direction, float leftLabelOffset, float trackWidth, float barAxisLength)
        {
            thresholdLayer.Position = new Vector2(0, vertical_track_top);
            thresholdLayer.Size = new Vector2(leftLabelOffset + trackWidth, barAxisLength);

            long maxEx = visible ? ComputeMaxExScore(getCurrentBeatmapMaxPerfect()) : 0;

            if (!visible || maxEx <= 0)
            {
                thresholdLayer.Alpha = 0;
                return;
            }

            thresholdLayer.Alpha = 1;

            for (int i = 0; i < dj_level_ninths.Length; i++)
            {
                long thresholdEx = ComputeDjLevelThresholdEx(maxEx, dj_level_ninths[i]);
                float ratio = Math.Clamp((float)thresholdEx / maxEx, 0, 1);
                float lineY = direction == NeriScoreCompareBarDirection.Upward
                    ? barAxisLength * (1 - ratio)
                    : barAxisLength * ratio;

                var line = thresholdLines[i];
                line.Anchor = Anchor.TopLeft;
                line.Origin = Anchor.CentreLeft;
                line.Position = new Vector2(leftLabelOffset, lineY);
                line.Size = new Vector2(trackWidth, 1);

                var label = thresholdLabels[i];
                label.Anchor = Anchor.TopLeft;
                label.Origin = Anchor.CentreRight;
                label.Position = new Vector2(vertical_threshold_label_width, Math.Clamp(lineY, 5, Math.Max(5, barAxisLength - 5)));
            }
        }

        private void layoutThresholdLayerHorizontal(bool visible, NeriScoreCompareBarDirection direction, float trackLeftX, float topOffset, float barAxisLength, float trackHeight)
        {
            thresholdLayer.Position = new Vector2(trackLeftX, 0);
            thresholdLayer.Size = new Vector2(barAxisLength, topOffset + trackHeight);

            long maxEx = visible ? ComputeMaxExScore(getCurrentBeatmapMaxPerfect()) : 0;

            if (!visible || maxEx <= 0)
            {
                thresholdLayer.Alpha = 0;
                return;
            }

            thresholdLayer.Alpha = 1;

            for (int i = 0; i < dj_level_ninths.Length; i++)
            {
                long thresholdEx = ComputeDjLevelThresholdEx(maxEx, dj_level_ninths[i]);
                float ratio = Math.Clamp((float)thresholdEx / maxEx, 0, 1);
                float lineX = direction == NeriScoreCompareBarDirection.Rightward
                    ? barAxisLength * ratio
                    : barAxisLength * (1 - ratio);

                var line = thresholdLines[i];
                line.Anchor = Anchor.TopLeft;
                line.Origin = Anchor.TopCentre;
                line.Position = new Vector2(lineX, topOffset);
                line.Size = new Vector2(1, trackHeight);

                var label = thresholdLabels[i];
                label.Anchor = Anchor.TopLeft;
                label.Origin = Anchor.BottomCentre;
                label.Position = new Vector2(Math.Clamp(lineX, 6, Math.Max(6, barAxisLength - 6)), topOffset - 1);
            }
        }

        private static bool isHorizontal(NeriScoreCompareBarDirection direction)
            => direction is NeriScoreCompareBarDirection.Leftward or NeriScoreCompareBarDirection.Rightward;

        private float resolveBorderThickness(float barThickness)
        {
            if (BorderThicknessPercent.Value <= 0)
                return 0;

            return Math.Clamp(barThickness * BorderThicknessPercent.Value, 1, Math.Max(1, barThickness * 0.35f));
        }

        private float resolveSheenWidth(float barThickness, float borderThickness)
        {
            if (SheenWidthPercent.Value <= 0)
                return 0;

            return Math.Clamp(barThickness * SheenWidthPercent.Value, 0, Math.Max(0, barThickness - 2 * borderThickness));
        }

        private partial class CompareBar : CompositeDrawable
        {
            private const float min_bar_length = 3;

            private Container frame = null!;
            private Container fillReveal = null!;
            private Container fillBody = null!;
            private Box fillFirstHalf = null!;
            private Box fillSecondHalf = null!;
            private Box sheen = null!;
            private Box borderTop = null!;
            private Box borderBottom = null!;
            private Box borderLeft = null!;
            private Box borderRight = null!;
            private TruncatingSpriteText titleText = null!;
            private TruncatingSpriteText valueText = null!;
            private Container barTrack = null!;

            private NeriScoreCompareBarDirection direction = NeriScoreCompareBarDirection.Upward;
            private float maxBarLength;
            private float barThickness;
            private float borderThickness;
            private float sheenWidth;

            private LocalisableString lastTitle;
            private string lastValue = string.Empty;
            private float lastFillLength = -1;
            private float lastFrameLength = -1;
            private Color4 lastBarColour;
            private bool colourDirty;

            public CompareBar()
            {
                RelativeSizeAxes = Axes.None;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                InternalChildren = new Drawable[]
                {
                    titleText = new TruncatingSpriteText
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Font = EzGameplayFont.GetFont(size: 11),
                    },
                    barTrack = new Container
                    {
                        RelativeSizeAxes = Axes.None,
                        Child = frame = new Container
                        {
                            RelativeSizeAxes = Axes.None,
                            Children = new Drawable[]
                            {
                                fillReveal = new Container
                                {
                                    Masking = true,
                                    RelativeSizeAxes = Axes.X,
                                    Width = 1,
                                    Child = fillBody = new Container
                                    {
                                        RelativeSizeAxes = Axes.X,
                                        Width = 1,
                                        Children = new Drawable[]
                                        {
                                            fillFirstHalf = new Box
                                            {
                                                RelativeSizeAxes = Axes.Both,
                                                Size = new Vector2(0.5f, 1),
                                            },
                                            fillSecondHalf = new Box
                                            {
                                                Anchor = Anchor.TopRight,
                                                Origin = Anchor.TopRight,
                                                RelativeSizeAxes = Axes.Both,
                                                Size = new Vector2(0.5f, 1),
                                            },
                                            sheen = new Box
                                            {
                                                Anchor = Anchor.TopCentre,
                                                Origin = Anchor.TopCentre,
                                                RelativeSizeAxes = Axes.Y,
                                                Height = 1,
                                            },
                                        },
                                    },
                                },
                                borderTop = new Box
                                {
                                    Anchor = Anchor.TopLeft,
                                    Origin = Anchor.TopLeft,
                                    RelativeSizeAxes = Axes.X,
                                },
                                borderBottom = new Box
                                {
                                    Anchor = Anchor.BottomLeft,
                                    Origin = Anchor.BottomLeft,
                                    RelativeSizeAxes = Axes.X,
                                },
                                borderLeft = new Box
                                {
                                    Anchor = Anchor.TopLeft,
                                    Origin = Anchor.TopLeft,
                                    RelativeSizeAxes = Axes.Y,
                                    Height = 1,
                                },
                                borderRight = new Box
                                {
                                    Anchor = Anchor.TopRight,
                                    Origin = Anchor.TopRight,
                                    RelativeSizeAxes = Axes.Y,
                                    Height = 1,
                                },
                            },
                        },
                    },
                    valueText = new TruncatingSpriteText
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Font = OsuFont.GetFont(size: 11),
                    },
                };

                applyOrientationLayout();
            }

            public void Configure(NeriScoreCompareBarDirection barDirection, float maxLength, float thickness, float border, float sheenStripWidth)
            {
                bool orientationChanged = isHorizontal(direction) != isHorizontal(barDirection);

                direction = barDirection;
                maxBarLength = maxLength;
                barThickness = thickness;
                borderThickness = border;
                sheenWidth = sheenStripWidth;

                float borderAlpha = borderThickness > 0 ? 1 : 0;
                borderTop.Alpha = borderAlpha;
                borderBottom.Alpha = borderAlpha;
                borderLeft.Alpha = borderAlpha;
                borderRight.Alpha = borderAlpha;

                sheen.Alpha = sheenWidth > 0 ? 1 : 0;

                if (orientationChanged)
                    colourDirty = true;

                applyOrientationLayout();
            }

            private void applyOrientationLayout()
            {
                bool horizontal = isHorizontal(direction);

                if (!horizontal)
                {
                    titleText.Anchor = Anchor.TopCentre;
                    titleText.Origin = Anchor.TopCentre;
                    titleText.Position = Vector2.Zero;
                    titleText.MaxWidth = float.PositiveInfinity;

                    barTrack.Anchor = Anchor.TopLeft;
                    barTrack.Origin = Anchor.TopLeft;
                    barTrack.Position = new Vector2(0, vertical_track_top);
                    barTrack.Size = new Vector2(barThickness, maxBarLength);

                    valueText.Anchor = Anchor.TopCentre;
                    valueText.Origin = Anchor.TopCentre;
                    valueText.Position = new Vector2(0, vertical_track_top + maxBarLength + 3);
                    valueText.MaxWidth = float.PositiveInfinity;

                    frame.Width = barThickness;

                    fillReveal.RelativeSizeAxes = Axes.X;
                    fillReveal.Width = 1;

                    fillBody.RelativeSizeAxes = Axes.X;
                    fillBody.Width = 1;

                    fillFirstHalf.Anchor = Anchor.TopLeft;
                    fillFirstHalf.Origin = Anchor.TopLeft;
                    fillFirstHalf.Size = new Vector2(0.5f, 1);

                    fillSecondHalf.Anchor = Anchor.TopRight;
                    fillSecondHalf.Origin = Anchor.TopRight;
                    fillSecondHalf.Size = new Vector2(0.5f, 1);

                    sheen.Anchor = Anchor.TopCentre;
                    sheen.Origin = Anchor.TopCentre;
                    sheen.RelativeSizeAxes = Axes.Y;
                    sheen.Height = 1;
                    sheen.Width = sheenWidth;

                    applyBorderSize(frame.Height);
                }
                else
                {
                    float trackLeftX = horizontal_title_width + horizontal_title_gap;

                    titleText.Anchor = Anchor.CentreLeft;
                    titleText.Origin = Anchor.CentreRight;
                    titleText.Position = new Vector2(horizontal_title_width, 0);
                    titleText.MaxWidth = horizontal_title_width;

                    barTrack.Anchor = Anchor.CentreLeft;
                    barTrack.Origin = Anchor.CentreLeft;
                    barTrack.Position = new Vector2(trackLeftX, 0);
                    barTrack.Size = new Vector2(maxBarLength, barThickness);

                    valueText.Anchor = Anchor.CentreLeft;
                    valueText.Origin = Anchor.CentreLeft;
                    valueText.Position = new Vector2(trackLeftX + maxBarLength + horizontal_value_gap, 0);
                    valueText.MaxWidth = horizontal_value_width;

                    frame.Height = barThickness;

                    fillReveal.RelativeSizeAxes = Axes.Y;
                    fillReveal.Height = 1;

                    fillBody.RelativeSizeAxes = Axes.Y;
                    fillBody.Height = 1;

                    fillFirstHalf.Anchor = Anchor.TopLeft;
                    fillFirstHalf.Origin = Anchor.TopLeft;
                    fillFirstHalf.Size = new Vector2(1, 0.5f);

                    fillSecondHalf.Anchor = Anchor.BottomLeft;
                    fillSecondHalf.Origin = Anchor.BottomLeft;
                    fillSecondHalf.Size = new Vector2(1, 0.5f);

                    sheen.Anchor = Anchor.CentreLeft;
                    sheen.Origin = Anchor.CentreLeft;
                    sheen.RelativeSizeAxes = Axes.X;
                    sheen.Width = 1;
                    sheen.Height = sheenWidth;

                    applyBorderSize(frame.Width);
                }

                applyBarAnchor();
            }

            private void applyBarAnchor()
            {
                Anchor anchor = direction switch
                {
                    NeriScoreCompareBarDirection.Upward => Anchor.BottomCentre,
                    NeriScoreCompareBarDirection.Downward => Anchor.TopCentre,
                    NeriScoreCompareBarDirection.Leftward => Anchor.CentreRight,
                    _ => Anchor.CentreLeft,
                };

                frame.Anchor = frame.Origin = anchor;
                fillReveal.Anchor = fillReveal.Origin = anchor;
                fillBody.Anchor = fillBody.Origin = anchor;
            }

            private void applyBorderSize(float frameLength)
            {
                if (!isHorizontal(direction))
                {
                    float capHeight = Math.Min(borderThickness, Math.Max(0, frameLength) * 0.5f);
                    float capWidth = Math.Min(borderThickness, barThickness * 0.5f);

                    borderTop.Height = capHeight;
                    borderBottom.Height = capHeight;
                    borderLeft.Width = capWidth;
                    borderRight.Width = capWidth;
                }
                else
                {
                    float capWidth = Math.Min(borderThickness, Math.Max(0, frameLength) * 0.5f);
                    float capHeight = Math.Min(borderThickness, barThickness * 0.5f);

                    borderTop.Height = capHeight;
                    borderBottom.Height = capHeight;
                    borderLeft.Width = capWidth;
                    borderRight.Width = capWidth;
                }
            }

            public void ResetVisualCache()
            {
                lastFillLength = -1;
                lastFrameLength = -1;
                colourDirty = true;
            }

            public void InvalidateColour() => colourDirty = true;

            public void SetTextVisibility(bool showTitle, bool showValue)
            {
                titleText.Alpha = showTitle ? 1 : 0;
                valueText.Alpha = showValue ? 1 : 0;
            }

            public void UpdateValues(LocalisableString title, string value, long barScore, long maxBarScore, Color4 barColour, long? targetScore = null)
            {
                Alpha = 1;

                if (!lastTitle.Equals(title))
                {
                    titleText.Text = title;
                    lastTitle = title;
                }

                if (lastValue != value)
                {
                    valueText.Text = value;
                    lastValue = value;
                }

                bool horizontal = isHorizontal(direction);

                if (colourDirty || lastBarColour != barColour)
                {
                    buildBarColours(barColour, horizontal, out var firstFill, out var secondFill, out var sheenColour, out var borderColour);

                    fillFirstHalf.Colour = firstFill;
                    fillSecondHalf.Colour = secondFill;
                    sheen.Colour = sheenColour;

                    borderTop.Colour = borderBottom.Colour = borderLeft.Colour = borderRight.Colour = borderColour;
                    lastBarColour = barColour;
                    colourDirty = false;
                }

                float fillLength = getBarLength(barScore, maxBarScore);

                if (barScore > 0 && fillLength < min_bar_length)
                    fillLength = min_bar_length;

                float frameLength = targetScore is long target ? getBarLength(target, maxBarScore) : fillLength;

                if (frameLength < fillLength)
                    frameLength = fillLength;

                if (Math.Abs(lastFillLength - fillLength) < 0.01f && Math.Abs(lastFrameLength - frameLength) < 0.01f)
                    return;

                lastFillLength = fillLength;
                lastFrameLength = frameLength;

                if (!horizontal)
                {
                    frame.Width = barThickness;
                    frame.Height = frameLength;
                    fillReveal.Height = fillLength;
                    fillBody.Height = frameLength;
                }
                else
                {
                    frame.Height = barThickness;
                    frame.Width = frameLength;
                    fillReveal.Width = fillLength;
                    fillBody.Width = frameLength;
                }

                applyBorderSize(frameLength);
            }

            private float getBarLength(long score, long maxScore)
            {
                float ratio = maxScore <= 0 ? 0 : (float)score / maxScore;
                return maxBarLength * Math.Clamp(ratio, 0, 1);
            }

            private static void buildBarColours(Color4 baseColour, bool horizontal, out ColourInfo firstFill, out ColourInfo secondFill, out Color4 sheenColour, out ColourInfo borderColour)
            {
                Colour4 baseValue = baseColour;

                Colour4 edge = baseValue.Darken(0.22f);
                Colour4 centre = baseValue.Lighten(0.10f);

                if (!horizontal)
                {
                    firstFill = ColourInfo.GradientHorizontal(edge, centre);
                    secondFill = ColourInfo.GradientHorizontal(centre, edge);
                }
                else
                {
                    firstFill = ColourInfo.GradientVertical(edge, centre);
                    secondFill = ColourInfo.GradientVertical(centre, edge);
                }

                sheenColour = towardsWhite(baseValue, 0.55f);
                borderColour = towardsWhite(baseValue, 0.72f);
            }

            private static Colour4 towardsWhite(Colour4 colour, float amount)
            {
                float clamped = Math.Clamp(amount, 0, 1);

                return new Colour4(
                    colour.R + (1 - colour.R) * clamped,
                    colour.G + (1 - colour.G) * clamped,
                    colour.B + (1 - colour.B) * clamped,
                    colour.A);
            }
        }
    }
}
