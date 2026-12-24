// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.EzOsuGame;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Fonts;
using osu.Game.EzOsuGame.HUD;
using osu.Game.EzOsuGame.Localization;
using osu.Game.EzOsuGame.Scoring;
using osu.Game.EzOsuGame.WarmUp;
using osu.Game.Graphics.Sprites;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.EzMania.Localization;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Rulesets.Mania.EzMania.HUD
{
    public enum NeriIidxJudgeDisplayMode
    {
        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_DISPLAY_TEXT_COMBO))]
        TextAndCombo,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_DISPLAY_COMBO_ONLY))]
        ComboOnly,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_DISPLAY_TEXT_ONLY))]
        TextOnly,
    }

    public enum NeriIidxDetailPosition
    {
        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_DETAIL_POS_OFF))]
        Off,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_DETAIL_POS_TYPE_A))]
        TypeA,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_DETAIL_POS_TYPE_B))]
        TypeB,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_DETAIL_POS_TYPE_C))]
        TypeC,
    }

    public enum NeriIidxFastSlowTrigger
    {
        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_TRIGGER_NON_PERFECT))]
        NonPerfect,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_TRIGGER_THRESHOLD))]
        ThresholdMs,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_TRIGGER_ALL))]
        AllNonZero,
    }

    public enum NeriIidxGhostTarget
    {
        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_TARGET_MYBEST))]
        MyBestThenTarget,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_TARGET_ONLY))]
        TargetOnly,
    }

    public enum NeriIidxGhostTargetRank
    {
        AAA,
        AA,
        A,
        Max,
    }

    public enum NeriIidxGhostColourMode
    {
        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_COLOUR_WR))]
        WhiteRed,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_COLOUR_W))]
        WhiteOnly,
    }

    public enum NeriIidxTimingBarPosition
    {
        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_POS_BELOW))]
        Below,

        [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_POS_ABOVE))]
        Above,
    }

    /// <summary>
    /// 1:1 复刻 IIDX 街机判定区的独立 Mania HUD 组件：
    /// 复用 <c>EzResources/GameTheme/{theme}/</c> 的判定字、数字、Early/Late 资产，
    /// 整合 120Hz PGREAT 三色彩闪、连击并排居中、FAST/SLOW（含可选盘轨分离）、
    /// 基于 EX Score（<c>2 × Perfect + Great</c>）的 Ghost 实时分差以及判定偏移条。
    /// </summary>
    [LocalisableDescription(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.NERI_HIT_RESULT_SCORE_COMPONENT_NAME))]
    public partial class NeriHUDHitResultScore : EzHUDScoreRaceComponent, ISerialisableDrawable, IEzGameplayWarmUp, IEzHudThemeTarget
    {
        // IIDX 120Hz PGREAT 12 步色序：w, b, b, b, b, p, p, p, p, w, w, w（0=b, 1=p, 2=w），每步 25/3 ms。
        private static readonly int[] pg_colour_sequence = { 2, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2 };
        private const double pg_step_ms = 25.0 / 3.0;
        private const int ghost_delta_clamp = 9999;
        private const float base_display_scale = 0.5f;
        private const float arcade_word_height = 112f;
        private const int max_timing_ticks = 32;
        private const int static_ghost_query_limit = 10;

        private static readonly Color4[] pg_fallback_tints =
        {
            new Color4(120, 215, 255, 255), // b
            new Color4(255, 145, 225, 255), // p
            Color4.White,                   // w
        };

        private static readonly Color4 fast_colour = new Color4(95, 175, 255, 255);
        private static readonly Color4 slow_colour = new Color4(255, 95, 95, 255);
        private static readonly Color4 just_colour = Color4.White;
        private static readonly Color4 ghost_negative_colour = new Color4(255, 88, 88, 255);

        private static readonly HitResult[] warm_up_results =
        {
            HitResult.Perfect,
            HitResult.Great,
            HitResult.Good,
            HitResult.Ok,
            HitResult.Meh,
            HitResult.Miss,
            HitResult.Poor,
        };

        private static readonly HitResult[] basic_hit_results = Enum.GetValues<HitResult>().Where(r => r.IsBasic()).ToArray();

        public bool UsesFixedAnchor { get; set; }

        EzHudThemeSlot IEzHudThemeTarget.Slot => EzHudThemeSlot.Judgement;

        Bindable<string> IEzHudThemeTarget.Theme => ThemeName;

        #region Settings

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_THEME_LABEL), nameof(EzHUDManiaStrings.IIDX_JUDGE_THEME_DESCRIPTION), SettingControlType = typeof(EzSelectorEnumList))]
        public Bindable<string> ThemeName { get; } = new Bindable<string>(EzSelectorEnumList.DEFAULT_NAME);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.HITRESULT_AUTO_MAP_JUDGEMODE_LABEL), nameof(EzHUDStrings.HITRESULT_AUTO_MAP_JUDGEMODE_DESCRIPTION))]
        public BindableBool AutoMapJudgeMode { get; } = new BindableBool(true);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.HITRESULT_JUDGEMODE_TEMPLATE_LABEL), nameof(EzHUDStrings.HITRESULT_JUDGEMODE_TEMPLATE_DESCRIPTION))]
        public Bindable<EzEnumJudgeMode> JudgeModeTemplate { get; } = new Bindable<EzEnumJudgeMode>(EzEnumJudgeMode.IIDX_HD);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.HITRESULT_BLENDING_LABEL), nameof(EzHUDStrings.HITRESULT_BLENDING_DESCRIPTION))]
        public Bindable<EzHUDHitResultScore.EzBlendMode> HitResultBlendMode { get; } = new Bindable<EzHUDHitResultScore.EzBlendMode>(EzHUDHitResultScore.EzBlendMode.Alpha);

        [SettingSource(typeof(EzHUDStrings), nameof(EzHUDStrings.SKIP_BETTER_JUDGEMENT), nameof(EzHUDStrings.SKIP_BETTER_JUDGEMENT_DESCRIPTION))]
        public Bindable<EzEnumHitResult> SkipBetterJudgement { get; } = new Bindable<EzEnumHitResult>();

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_DISPLAY_MODE_LABEL), nameof(EzHUDManiaStrings.IIDX_JUDGE_DISPLAY_MODE_DESCRIPTION))]
        public Bindable<NeriIidxJudgeDisplayMode> DisplayMode { get; } = new Bindable<NeriIidxJudgeDisplayMode>(NeriIidxJudgeDisplayMode.TextAndCombo);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_FONT_SIZE_LABEL), nameof(EzHUDManiaStrings.IIDX_JUDGE_FONT_SIZE_DESCRIPTION))]
        public BindableNumber<int> FontSizePercent { get; } = new BindableNumber<int>(100)
        {
            MinValue = 10,
            MaxValue = 300,
            Precision = 10,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_WORD_GAP_LABEL), nameof(EzHUDManiaStrings.IIDX_JUDGE_WORD_GAP_DESCRIPTION))]
        public BindableNumber<float> WordComboGap { get; } = new BindableNumber<float>(0)
        {
            MinValue = -100,
            MaxValue = 200,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_FLICKER_LABEL), nameof(EzHUDManiaStrings.IIDX_JUDGE_FLICKER_DESCRIPTION))]
        public BindableBool JudgeFlicker { get; } = new BindableBool(true);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_JUDGE_DURATION_LABEL), nameof(EzHUDManiaStrings.IIDX_JUDGE_DURATION_DESCRIPTION))]
        public BindableNumber<double> DisplayDuration { get; } = new BindableNumber<double>(500)
        {
            MinValue = 100,
            MaxValue = 2000,
            Precision = 10,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_POSITION_LABEL), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_POSITION_DESCRIPTION))]
        public Bindable<NeriIidxDetailPosition> FastSlowPosition { get; } = new Bindable<NeriIidxDetailPosition>(NeriIidxDetailPosition.TypeA);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_TRIGGER_LABEL), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_TRIGGER_DESCRIPTION))]
        public Bindable<NeriIidxFastSlowTrigger> FastSlowTrigger { get; } = new Bindable<NeriIidxFastSlowTrigger>(NeriIidxFastSlowTrigger.NonPerfect);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_THRESHOLD_LABEL), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_THRESHOLD_DESCRIPTION))]
        public BindableNumber<double> FastSlowThresholdMs { get; } = new BindableNumber<double>(18)
        {
            MinValue = 0,
            MaxValue = 100,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_SCRATCH_FS_LABEL), nameof(EzHUDManiaStrings.IIDX_SCRATCH_FS_DESCRIPTION))]
        public BindableBool ScratchFastSlow { get; } = new BindableBool(false);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_OFFSET_X_LABEL))]
        public BindableNumber<float> FastSlowOffsetX { get; } = new BindableNumber<float>(0)
        {
            MinValue = -300,
            MaxValue = 300,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_OFFSET_Y_LABEL))]
        public BindableNumber<float> FastSlowOffsetY { get; } = new BindableNumber<float>(0)
        {
            MinValue = -300,
            MaxValue = 300,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.TEXT_ALPHA_LABEL), nameof(EzHUDManiaStrings.TEXT_ALPHA_DESCRIPTION))]
        public BindableFloat FastSlowAlpha { get; } = new BindableFloat(1f)
        {
            MinValue = 0f,
            MaxValue = 1f,
            Precision = 0.05f,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_SHOW_MS_LABEL), nameof(EzHUDManiaStrings.IIDX_FAST_SLOW_SHOW_MS_DESCRIPTION))]
        public BindableBool ShowOffsetMs { get; } = new BindableBool(false);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_POSITION_LABEL), nameof(EzHUDManiaStrings.IIDX_GHOST_POSITION_DESCRIPTION))]
        public Bindable<NeriIidxDetailPosition> GhostPosition { get; } = new Bindable<NeriIidxDetailPosition>(NeriIidxDetailPosition.TypeA);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_TARGET_LABEL), nameof(EzHUDManiaStrings.IIDX_GHOST_TARGET_DESCRIPTION))]
        public Bindable<NeriIidxGhostTarget> GhostTarget { get; } = new Bindable<NeriIidxGhostTarget>(NeriIidxGhostTarget.MyBestThenTarget);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_RANK_LABEL), nameof(EzHUDManiaStrings.IIDX_GHOST_RANK_DESCRIPTION))]
        public Bindable<NeriIidxGhostTargetRank> GhostTargetRank { get; } = new Bindable<NeriIidxGhostTargetRank>(NeriIidxGhostTargetRank.AAA);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_COLOUR_LABEL), nameof(EzHUDManiaStrings.IIDX_GHOST_COLOUR_DESCRIPTION))]
        public Bindable<NeriIidxGhostColourMode> GhostColourMode { get; } = new Bindable<NeriIidxGhostColourMode>(NeriIidxGhostColourMode.WhiteRed);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_OFFSET_X_LABEL))]
        public BindableNumber<float> GhostOffsetX { get; } = new BindableNumber<float>(0)
        {
            MinValue = -300,
            MaxValue = 300,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_GHOST_OFFSET_Y_LABEL))]
        public BindableNumber<float> GhostOffsetY { get; } = new BindableNumber<float>(0)
        {
            MinValue = -300,
            MaxValue = 300,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_SHOW_LABEL), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_SHOW_DESCRIPTION))]
        public BindableBool ShowTimingBar { get; } = new BindableBool(true);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_POS_LABEL))]
        public Bindable<NeriIidxTimingBarPosition> TimingBarPosition { get; } = new Bindable<NeriIidxTimingBarPosition>(NeriIidxTimingBarPosition.Below);

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_OFFSET_Y_LABEL))]
        public BindableNumber<float> TimingBarOffsetY { get; } = new BindableNumber<float>(0)
        {
            MinValue = -200,
            MaxValue = 200,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_WIDTH_LABEL))]
        public BindableNumber<float> TimingBarWidth { get; } = new BindableNumber<float>(220)
        {
            MinValue = 80,
            MaxValue = 500,
            Precision = 5,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_HEIGHT_LABEL))]
        public BindableNumber<float> TimingBarHeight { get; } = new BindableNumber<float>(10)
        {
            MinValue = 4,
            MaxValue = 32,
            Precision = 1,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_RANGE_LABEL))]
        public BindableNumber<double> TimingBarRangeMs { get; } = new BindableNumber<double>(100)
        {
            MinValue = 20,
            MaxValue = 250,
            Precision = 5,
        };

        [SettingSource(typeof(EzHUDManiaStrings), nameof(EzHUDManiaStrings.IIDX_TIMING_BAR_FADE_LABEL))]
        public BindableNumber<double> TimingBarFadeDuration { get; } = new BindableNumber<double>(1000)
        {
            MinValue = 200,
            MaxValue = 3000,
            Precision = 50,
        };

        #endregion

        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private EzResourceStore resources { get; set; } = null!;

        [Resolved]
        private EzGameplayWarmUpService warmUpService { get; set; } = null!;

        private Bindable<EzEnumJudgeMode> maniaJudgeModeConfig = null!;
        private bool warmUpRegistered;

        // 视觉层：各层独立 Anchor/Origin 定位，不混用 FillFlow 左右分列。
        private Container judgeRowLayer = null!;
        private Sprite wordSprite = null!;
        private readonly List<Sprite> comboDigitSprites = new List<Sprite>();

        private Container fastSlowLayer = null!;
        private Sprite fastSlowSprite = null!;
        private OsuSpriteText fastSlowFallbackText = null!;
        private OsuSpriteText fastSlowMsText = null!;

        private Container scratchFastSlowLayer = null!;
        private Sprite scratchFastSlowSprite = null!;
        private OsuSpriteText scratchFastSlowFallbackText = null!;

        private Container ghostLayer = null!;
        private OsuSpriteText ghostDeltaText = null!;

        private Container timingBarLayer = null!;
        private Box timingBarBackground = null!;
        private Box timingBarCentreLine = null!;
        private Container timingBarTicksContainer = null!;
        private readonly Queue<Box> activeTimingTicks = new Queue<Box>();

        // 纹理缓存
        private readonly Dictionary<HitResult, Texture[]> wordFrameCache = new Dictionary<HitResult, Texture[]>();
        private readonly Texture?[][] digitCache = new Texture?[4][]; // 0=b, 1=p, 2=w, 3=y(default)
        private bool hasDedicatedPgDigits;
        private Texture? earlyTexture;
        private Texture? lateTexture;
        private Texture? scratchEarlyTexture;
        private Texture? scratchLateTexture;
        private BlendingParameters currentBlending = BlendingParameters.Mixture;

        // 运行态
        private HitResult? activeResult;
        private int activeCombo;
        private double judgeElapsedMs = double.MaxValue;
        private double fastSlowElapsedMs = double.MaxValue;
        private double scratchFastSlowElapsedMs = double.MaxValue;
        private double ghostElapsedMs = double.MaxValue;
        private bool lastIsFast;
        private double lastOffsetMs;
        private bool lastScratchIsFast;

        // Ghost 实时追踪
        private EzScoreRaceTimelineScoreProcessor? ghostProcessor;
        private EzScoreRaceState? boundGhostState;
        private ScoreInfo? boundStaticGhostScore;
        private IBindableDictionary<string, EzScoreRaceState>? stateLookup;
        private IBindable<bool>? scoreRaceEnabled;
        private EzScoreRaceService? interestService;
        private double lastGhostUpdateTime;
        private bool refreshGhostScheduled;
        private bool passiveGhostMode = true;
        private GameplayClockContainer? boundSeekClock;

        private bool isEditorPreview => ScoreProcessor == null;

        public NeriHUDHitResultScore()
        {
            Size = new Vector2(320, 120);
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            AlwaysPresent = true;

            // 在 BDL 登记预热，避免 PlayerLoader 门控快照漏掉。
            warmUpService.Register(this);
            warmUpRegistered = true;

            maniaJudgeModeConfig = ezConfig.GetBindable<EzEnumJudgeMode>(Ez2Setting.ManiaJudgeMode);

            InternalChildren = new Drawable[]
            {
                judgeRowLayer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.None,
                    Size = Vector2.Zero,
                    Alpha = 0,
                    Child = wordSprite = new Sprite
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                    },
                },
                fastSlowLayer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        fastSlowSprite = new Sprite
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Alpha = 0,
                        },
                        fastSlowFallbackText = new OsuSpriteText
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Font = EzGameplayFont.GetFont(size: 16),
                            Alpha = 0,
                        },
                        fastSlowMsText = new OsuSpriteText
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Font = EzGameplayFont.GetFont(size: 13),
                            Alpha = 0,
                        },
                    },
                },
                scratchFastSlowLayer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        scratchFastSlowSprite = new Sprite
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Alpha = 0,
                        },
                        scratchFastSlowFallbackText = new OsuSpriteText
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Font = EzGameplayFont.GetFont(size: 14),
                            Alpha = 0,
                        },
                    },
                },
                ghostLayer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Alpha = 0,
                    Child = ghostDeltaText = new OsuSpriteText
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Font = EzGameplayFont.GetFont(size: 18),
                    },
                },
                timingBarLayer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Masking = true,
                    Children = new Drawable[]
                    {
                        timingBarBackground = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black.Opacity(0.55f),
                        },
                        timingBarCentreLine = new Box
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            RelativeSizeAxes = Axes.Y,
                            Width = 2,
                            Colour = Color4.White.Opacity(0.85f),
                        },
                        timingBarTicksContainer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                    },
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // 组件级主题独立生效，刻意不订阅全局 Ez2Setting.GameThemeName。
            ThemeName.BindValueChanged(_ => reloadThemeResources(), true);

            AutoMapJudgeMode.BindValueChanged(e =>
            {
                JudgeModeTemplate.Disabled = e.NewValue;
                reloadThemeResources();
            }, true);

            JudgeModeTemplate.BindValueChanged(_ =>
            {
                if (!AutoMapJudgeMode.Value)
                    reloadThemeResources();
            });

            maniaJudgeModeConfig.BindValueChanged(_ =>
            {
                if (AutoMapJudgeMode.Value)
                    reloadThemeResources();
            });

            HitResultBlendMode.BindValueChanged(_ => applyBlendMode(), true);
            DisplayMode.BindValueChanged(_ => refreshVisualLayout());
            FontSizePercent.BindValueChanged(_ => refreshVisualLayout());
            WordComboGap.BindValueChanged(_ => refreshVisualLayout());
            JudgeFlicker.BindValueChanged(_ => refreshVisualLayout());

            FastSlowPosition.BindValueChanged(_ => refreshDetailPositions());
            FastSlowOffsetX.BindValueChanged(_ => refreshDetailPositions());
            FastSlowOffsetY.BindValueChanged(_ => refreshDetailPositions());
            FastSlowAlpha.BindValueChanged(_ => refreshVisualLayout());
            ScratchFastSlow.BindValueChanged(_ => refreshDetailPositions());
            ShowOffsetMs.BindValueChanged(_ => refreshVisualLayout());
            FastSlowTrigger.BindValueChanged(e => FastSlowThresholdMs.Disabled = e.NewValue != NeriIidxFastSlowTrigger.ThresholdMs, true);

            GhostPosition.BindValueChanged(_ => refreshDetailPositions());
            GhostOffsetX.BindValueChanged(_ => refreshDetailPositions());
            GhostOffsetY.BindValueChanged(_ => refreshDetailPositions());
            GhostColourMode.BindValueChanged(_ => refreshVisualLayout());
            GhostTarget.BindValueChanged(_ => refreshGhostDisplay());
            GhostTargetRank.BindValueChanged(_ => refreshGhostDisplay());

            ShowTimingBar.BindValueChanged(_ => layoutTimingBar());
            TimingBarPosition.BindValueChanged(_ => layoutTimingBar());
            TimingBarOffsetY.BindValueChanged(_ => layoutTimingBar());
            TimingBarWidth.BindValueChanged(_ => layoutTimingBar());
            TimingBarHeight.BindValueChanged(_ => layoutTimingBar());

            if (ScoreProcessor != null)
                ScoreProcessor.NewJudgement += onScoreProcessorJudgement;

            layoutTimingBar();
            refreshDetailPositions();

            if (isEditorPreview)
                renderEditorPreview();
        }

        protected override void OnGameplayClockResolved(GameplayClockContainer clock)
        {
            base.OnGameplayClockResolved(clock);

            if (boundSeekClock != null)
                boundSeekClock.OnSeek -= clearDisplay;

            boundSeekClock = clock;
            boundSeekClock.OnSeek += clearDisplay;

            if (ghostProcessor != null)
                ghostProcessor.ReferenceClock = clock;
        }

        protected override void OnSessionReady()
        {
            if (isEditorPreview)
                return;

            if (ScoreRaceService != null && scoreRaceEnabled == null)
            {
                scoreRaceEnabled = ScoreRaceService.Enabled.GetBoundCopy();
                scoreRaceEnabled.BindValueChanged(_ => bindGhostSource());
            }

            bindGhostSource();
        }

        protected override void Update()
        {
            base.Update();

            if (isEditorPreview)
                return;

            double dt = Math.Max(0, Clock.ElapsedFrameTime);

            if (activeResult.HasValue)
            {
                judgeElapsedMs += dt;
                updateJudgeAnimationFrame();
            }

            if (fastSlowElapsedMs < DisplayDuration.Value)
            {
                fastSlowElapsedMs += dt;
                if (fastSlowElapsedMs >= DisplayDuration.Value)
                    fastSlowLayer.Alpha = 0;
            }

            if (scratchFastSlowElapsedMs < DisplayDuration.Value)
            {
                scratchFastSlowElapsedMs += dt;
                if (scratchFastSlowElapsedMs >= DisplayDuration.Value)
                    scratchFastSlowLayer.Alpha = 0;
            }

            if (GhostPosition.Value == NeriIidxDetailPosition.TypeA && ghostElapsedMs < DisplayDuration.Value)
            {
                ghostElapsedMs += dt;
                if (ghostElapsedMs >= DisplayDuration.Value)
                    ghostLayer.Alpha = 0;
            }

            if (!passiveGhostMode && ghostProcessor != null && Time.Current - lastGhostUpdateTime >= 50)
            {
                ghostProcessor.UpdateScore();
                lastGhostUpdateTime = Time.Current;
            }
        }

        #region Pure Logic Helpers (Testable)

        /// <summary>
        /// 按 IIDX 120Hz 12 步序列计算当前 PGREAT 颜色索引（0=蓝, 1=粉, 2=白）。
        /// 关闭闪烁时恒返回 0（蓝）。
        /// </summary>
        public static int ComputePgColorIndex(double elapsedMs, bool flickerEnabled)
        {
            if (!flickerEnabled || elapsedMs < 0)
                return 0;

            int step = (int)Math.Floor(elapsedMs / pg_step_ms);
            return pg_colour_sequence[((step % pg_colour_sequence.Length) + pg_colour_sequence.Length) % pg_colour_sequence.Length];
        }

        /// <summary>
        /// 按 IIDX 街机 500ms 12 步节拍判断非 PGREAT 判定在 <paramref name="elapsedMs"/> 时是否可见。
        /// </summary>
        public static bool IsNonPgVisible(double elapsedMs, double durationMs, bool flickerEnabled)
        {
            if (durationMs <= 0 || elapsedMs < 0 || elapsedMs >= durationMs)
                return false;

            if (!flickerEnabled)
                return true;

            int step = (int)Math.Floor(elapsedMs * 12.0 / durationMs);
            return (step % 2) == 0;
        }

        /// <summary>
        /// 判断当前判定是否应显示 FAST / SLOW。
        /// </summary>
        public static bool ShouldShowFastSlow(HitResult result, double timeOffsetMs, NeriIidxFastSlowTrigger trigger, double thresholdMs)
        {
            if (Math.Abs(timeOffsetMs) < 0.0001)
                return false;

            return trigger switch
            {
                NeriIidxFastSlowTrigger.NonPerfect => result != HitResult.Perfect,
                NeriIidxFastSlowTrigger.ThresholdMs => Math.Abs(timeOffsetMs) >= thresholdMs,
                NeriIidxFastSlowTrigger.AllNonZero => true,
                _ => false,
            };
        }

        /// <summary>
        /// 判断某列是否为 7K1S（8 轨）或 14K2S（16 轨）的盘轨。
        /// </summary>
        public static bool IsScratchColumn(int columnIndex, int totalColumns)
        {
            if (totalColumns == 8)
                return columnIndex == 0;

            if (totalColumns == 16)
                return columnIndex == 0 || columnIndex == 15;

            return false;
        }

        /// <summary>
        /// 计算 Ez2Lazer EX Score：<c>2 × Perfect + Great</c>。
        /// </summary>
        public static long ComputeExScore(int perfect, int great)
        {
            if (perfect < 0 || great < 0)
                return 0;

            return 2L * perfect + great;
        }

        /// <summary>
        /// 按已判定基础音符数与目标等级线计算当前时刻目标 EX Score（向上取整防溢出）。
        /// </summary>
        public static long ComputeTargetExAtProgress(long judgedBasicCount, NeriIidxGhostTargetRank rank)
        {
            if (judgedBasicCount <= 0)
                return 0;

            long maxCurrentEx = 2L * judgedBasicCount;

            int ninths = rank switch
            {
                NeriIidxGhostTargetRank.A => 6,
                NeriIidxGhostTargetRank.AA => 7,
                NeriIidxGhostTargetRank.AAA => 8,
                _ => 9,
            };

            if (ninths >= 9)
                return maxCurrentEx;

            long q = maxCurrentEx / 9;
            long r = maxCurrentEx % 9;
            return q * ninths + (r * ninths + 8) / 9;
        }

        /// <summary>
        /// 将分差截断到 ±9999 并格式化为 IIDX 4 位零填充样式（如 <c>+0012</c> / <c>-0005</c>）。
        /// </summary>
        public static string FormatGhostDelta(long delta)
        {
            long clamped = Math.Clamp(delta, -ghost_delta_clamp, ghost_delta_clamp);
            return clamped >= 0
                ? $"+{clamped:0000}"
                : $"-{Math.Abs(clamped):0000}";
        }

        /// <summary>
        /// 将偏移毫秒映射到偏移条归一化位置 <c>[-1, 1]</c>。
        /// </summary>
        public static float ComputeTimingBarNormalizedX(double timeOffsetMs, double rangeMs)
        {
            if (rangeMs <= 0)
                return 0;

            return (float)Math.Clamp(timeOffsetMs / rangeMs, -1.0, 1.0);
        }

        #endregion

        #region Judgement Handling

        private void onScoreProcessorJudgement(JudgementResult judgement)
        {
            Schedule(() => handleJudgement(judgement));
        }

        private void handleJudgement(JudgementResult judgement)
        {
            if (!judgement.IsHit || judgement.HitObject.HitWindows == null)
                return;

            var hitResult = judgement.Type;
            if (!hitResult.IsBasic())
                return;

            // 偏移条消费全部有时间偏移的基础命中（不受 SkipBetterJudgement 影响）
            if (ShowTimingBar.Value && hitResult != HitResult.Miss && hitResult != HitResult.Poor)
                addTimingBarTick(judgement.TimeOffset, hitResult);

            // 更新 Ghost EX 实时分差
            updateGhostDisplay(fromJudgement: true);

            // FAST / SLOW
            if (FastSlowPosition.Value != NeriIidxDetailPosition.Off
                && hitResult != HitResult.Miss
                && hitResult != HitResult.Poor
                && ShouldShowFastSlow(hitResult, judgement.TimeOffset, FastSlowTrigger.Value, FastSlowThresholdMs.Value))
            {
                bool isFast = judgement.TimeOffset < 0;
                bool isScratch = ScratchFastSlow.Value && isJudgementOnScratchColumn(judgement);

                if (isScratch)
                {
                    lastScratchIsFast = isFast;
                    scratchFastSlowElapsedMs = 0;
                    applyScratchFastSlowVisual(isFast);
                }
                else
                {
                    lastIsFast = isFast;
                    lastOffsetMs = judgement.TimeOffset;
                    fastSlowElapsedMs = 0;
                    applyFastSlowVisual(isFast, judgement.TimeOffset);
                }
            }

            if (hitResult.GetIndexForOrderedDisplay() < SkipBetterJudgement.Value.GetIndexForOrderedDisplay())
                return;

            activeResult = hitResult;
            activeCombo = ScoreProcessor?.Combo.Value ?? 0;
            judgeElapsedMs = 0;

            rebuildJudgeRow(hitResult, activeCombo);
            updateJudgeAnimationFrame();
        }

        private bool isJudgementOnScratchColumn(JudgementResult judgement)
        {
            if (judgement.HitObject is not IHasColumn hasColumn)
                return false;

            if (ScoreProcessor?.Beatmap.Value is ManiaBeatmap maniaBeatmap)
                return IsScratchColumn(hasColumn.Column, maniaBeatmap.TotalColumns);

            return false;
        }

        #endregion

        #region Visual Rendering & Layout

        private float effectiveScale => base_display_scale * (FontSizePercent.Value / 100f);

        private void rebuildJudgeRow(HitResult result, int combo)
        {
            bool showWord = DisplayMode.Value != NeriIidxJudgeDisplayMode.ComboOnly;
            bool showCombo = DisplayMode.Value != NeriIidxJudgeDisplayMode.TextOnly && shouldShowComboForResult(result) && combo > 0;

            // 清理上一批连击字形
            foreach (var digit in comboDigitSprites)
                judgeRowLayer.Remove(digit, disposeImmediately: true);

            comboDigitSprites.Clear();

            float scale = effectiveScale;
            Texture? wordTex = getWordTexture(result, colorIndex: 0);

            float wordWidth = 0;
            float wordHeight = arcade_word_height * scale;

            if (showWord && wordTex != null)
            {
                wordSprite.Texture = wordTex;
                wordSprite.Size = new Vector2(wordTex.DisplayWidth * scale, wordTex.DisplayHeight * scale);
                wordSprite.Alpha = 1;
                wordSprite.Blending = currentBlending;
                wordWidth = wordSprite.Width;
                wordHeight = wordSprite.Height;
            }
            else
            {
                wordSprite.Alpha = 0;
            }

            string comboStr = showCombo ? combo.ToString(CultureInfo.InvariantCulture) : string.Empty;
            float comboTotalWidth = 0;
            float gap = showWord && showCombo && wordWidth > 0 ? WordComboGap.Value * scale : 0;

            if (comboStr.Length > 0)
            {
                float cursorX = wordWidth + gap;
                int blockIdx = result == HitResult.Perfect ? 0 : 3;

                for (int i = 0; i < comboStr.Length; i++)
                {
                    int digitVal = comboStr[i] - '0';
                    Texture? digitTex = getDigitTexture(blockIdx, digitVal);
                    if (digitTex == null)
                        continue;

                    float drawW = digitTex.DisplayWidth * scale;
                    float drawH = digitTex.DisplayHeight * scale;

                    // IIDX 110x112 拆层数字采用半宽步进（55px）还原霓虹叠字；常规主题全宽排布。
                    bool isIidxSplitDigit = hasDedicatedPgDigits && digitTex.DisplayWidth >= 100 && Math.Abs(digitTex.DisplayWidth - digitTex.DisplayHeight) <= 8;
                    float advance = isIidxSplitDigit ? drawW * 0.5f : drawW;

                    var sprite = new Sprite
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Texture = digitTex,
                        Size = new Vector2(drawW, drawH),
                        X = cursorX,
                        Blending = currentBlending,
                    };

                    comboDigitSprites.Add(sprite);
                    judgeRowLayer.Add(sprite);

                    cursorX += advance;
                    comboTotalWidth = Math.Max(comboTotalWidth, cursorX - (wordWidth + gap) + (drawW - advance));
                }
            }

            float totalWidth = wordWidth + gap + comboTotalWidth;
            judgeRowLayer.Size = new Vector2(totalWidth, Math.Max(wordHeight, 1));
            judgeRowLayer.Alpha = (showWord && wordTex != null) || comboDigitSprites.Count > 0 ? 1 : 0;
        }

        private void updateJudgeAnimationFrame()
        {
            if (!activeResult.HasValue)
            {
                judgeRowLayer.Alpha = 0;
                return;
            }

            double duration = DisplayDuration.Value;

            if (judgeElapsedMs >= duration)
            {
                activeResult = null;
                judgeRowLayer.Alpha = 0;
                return;
            }

            HitResult result = activeResult.Value;
            bool flicker = JudgeFlicker.Value;

            if (result == HitResult.Perfect)
            {
                int colorIdx = ComputePgColorIndex(judgeElapsedMs, flicker);
                var frames = getWordFrames(HitResult.Perfect);

                if (frames.Length >= 3)
                {
                    wordSprite.Texture = frames[colorIdx];
                    wordSprite.Colour = Color4.White;
                }
                else if (frames.Length > 0)
                {
                    wordSprite.Texture = frames[0];
                    wordSprite.Colour = flicker ? pg_fallback_tints[colorIdx] : pg_fallback_tints[0];
                }

                string comboStr = activeCombo.ToString(CultureInfo.InvariantCulture);

                for (int i = 0; i < comboDigitSprites.Count && i < comboStr.Length; i++)
                {
                    int digitVal = comboStr[i] - '0';

                    if (hasDedicatedPgDigits)
                    {
                        Texture? tex = getDigitTexture(colorIdx, digitVal);
                        if (tex != null)
                            comboDigitSprites[i].Texture = tex;

                        comboDigitSprites[i].Colour = Color4.White;
                    }
                    else
                    {
                        comboDigitSprites[i].Colour = flicker ? pg_fallback_tints[colorIdx] : pg_fallback_tints[0];
                    }
                }

                judgeRowLayer.Alpha = 1;
            }
            else
            {
                bool visible = IsNonPgVisible(judgeElapsedMs, duration, flicker);
                wordSprite.Colour = Color4.White;

                foreach (var sprite in comboDigitSprites)
                    sprite.Colour = Color4.White;

                judgeRowLayer.Alpha = visible ? 1 : 0;
            }
        }

        private void applyFastSlowVisual(bool isFast, double offsetMs)
        {
            Texture? tex = isFast ? earlyTexture : lateTexture;
            float scale = Math.Max(0.5f, effectiveScale * 1.4f);

            if (tex != null)
            {
                fastSlowSprite.Texture = tex;
                fastSlowSprite.Size = new Vector2(tex.DisplayWidth * scale, tex.DisplayHeight * scale);
                fastSlowSprite.Alpha = 1;
                fastSlowFallbackText.Alpha = 0;
            }
            else
            {
                fastSlowSprite.Alpha = 0;
                fastSlowFallbackText.Text = isFast ? "FAST" : "SLOW";
                fastSlowFallbackText.Colour = isFast ? fast_colour : slow_colour;
                fastSlowFallbackText.Alpha = 1;
            }

            if (ShowOffsetMs.Value)
            {
                fastSlowMsText.Text = $"{offsetMs:+0;-0}ms";
                fastSlowMsText.Colour = isFast ? fast_colour : slow_colour;
                fastSlowMsText.X = (tex != null ? fastSlowSprite.Width * 0.5f : 26f) + 6f;
                fastSlowMsText.Alpha = 1;
            }
            else
            {
                fastSlowMsText.Alpha = 0;
            }

            fastSlowLayer.Alpha = FastSlowAlpha.Value;
        }

        private void applyScratchFastSlowVisual(bool isFast)
        {
            Texture? tex = isFast
                ? (scratchEarlyTexture ?? earlyTexture)
                : (scratchLateTexture ?? lateTexture);
            float scale = Math.Max(0.5f, effectiveScale * 1.4f);

            if (tex != null)
            {
                scratchFastSlowSprite.Texture = tex;
                scratchFastSlowSprite.Size = new Vector2(tex.DisplayWidth * scale, tex.DisplayHeight * scale);
                scratchFastSlowSprite.Alpha = 1;
                scratchFastSlowFallbackText.Alpha = 0;
            }
            else
            {
                scratchFastSlowSprite.Alpha = 0;
                scratchFastSlowFallbackText.Text = isFast ? "S-FAST" : "S-SLOW";
                scratchFastSlowFallbackText.Colour = isFast ? fast_colour : slow_colour;
                scratchFastSlowFallbackText.Alpha = 1;
            }

            scratchFastSlowLayer.Alpha = FastSlowAlpha.Value;
        }

        private void refreshDetailPositions()
        {
            bool bothTypeA = FastSlowPosition.Value == NeriIidxDetailPosition.TypeA && GhostPosition.Value == NeriIidxDetailPosition.TypeA;
            float fsShiftX = bothTypeA ? (ScratchFastSlow.Value ? 24f : 48f) : 0f;
            float ghostShiftX = bothTypeA ? (ScratchFastSlow.Value ? -56f : -48f) : 0f;

            Vector2 fsBase = getDetailPresetPosition(FastSlowPosition.Value, isGhost: false);
            fastSlowLayer.Position = new Vector2(fsBase.X + fsShiftX + FastSlowOffsetX.Value, fsBase.Y + FastSlowOffsetY.Value);
            scratchFastSlowLayer.Position = new Vector2(fastSlowLayer.X, fastSlowLayer.Y - 18f);

            Vector2 ghostBase = getDetailPresetPosition(GhostPosition.Value, isGhost: true);
            ghostLayer.Position = new Vector2(ghostBase.X + ghostShiftX + GhostOffsetX.Value, ghostBase.Y + GhostOffsetY.Value);

            if (FastSlowPosition.Value == NeriIidxDetailPosition.Off)
            {
                fastSlowLayer.Alpha = 0;
                scratchFastSlowLayer.Alpha = 0;
            }

            if (GhostPosition.Value == NeriIidxDetailPosition.Off)
                ghostLayer.Alpha = 0;

            if (isEditorPreview)
                renderEditorPreview();
        }

        private Vector2 getDetailPresetPosition(NeriIidxDetailPosition pos, bool isGhost)
        {
            float halfWordH = (arcade_word_height * effectiveScale) * 0.5f;

            return pos switch
            {
                NeriIidxDetailPosition.TypeA => new Vector2(0, -(halfWordH + 18f)),
                NeriIidxDetailPosition.TypeB => new Vector2(isGhost ? -135f : 135f, 0),
                NeriIidxDetailPosition.TypeC => new Vector2(0, halfWordH + 18f),
                _ => Vector2.Zero,
            };
        }

        private void layoutTimingBar()
        {
            timingBarLayer.Alpha = ShowTimingBar.Value ? 1 : 0;
            timingBarLayer.Size = new Vector2(TimingBarWidth.Value, TimingBarHeight.Value);

            float halfWordH = (arcade_word_height * effectiveScale) * 0.5f;
            float baseY = TimingBarPosition.Value == NeriIidxTimingBarPosition.Above
                ? -(halfWordH + 38f)
                : (halfWordH + 38f);

            timingBarLayer.Position = new Vector2(0, baseY + TimingBarOffsetY.Value);
        }

        private void addTimingBarTick(double timeOffsetMs, HitResult hitResult)
        {
            float normX = ComputeTimingBarNormalizedX(timeOffsetMs, TimingBarRangeMs.Value);
            float halfW = (TimingBarWidth.Value - 4f) * 0.5f;

            Color4 tickColour = hitResult == HitResult.Perfect
                ? just_colour
                : (timeOffsetMs < 0 ? fast_colour : slow_colour);

            var tick = new Box
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                RelativeSizeAxes = Axes.Y,
                Width = 2f,
                X = normX * halfW,
                Colour = tickColour,
                Alpha = 0.95f,
            };

            timingBarTicksContainer.Add(tick);
            activeTimingTicks.Enqueue(tick);

            tick.FadeOut(TimingBarFadeDuration.Value, Easing.OutQuad).Expire();

            while (activeTimingTicks.Count > max_timing_ticks)
            {
                var oldest = activeTimingTicks.Dequeue();
                if (oldest.Parent != null)
                    oldest.Expire();
            }
        }

        private void refreshVisualLayout()
        {
            layoutTimingBar();
            refreshDetailPositions();

            if (isEditorPreview)
            {
                renderEditorPreview();
                return;
            }

            if (activeResult.HasValue)
            {
                rebuildJudgeRow(activeResult.Value, activeCombo);
                updateJudgeAnimationFrame();
            }

            if (fastSlowElapsedMs < DisplayDuration.Value)
                applyFastSlowVisual(lastIsFast, lastOffsetMs);

            if (scratchFastSlowElapsedMs < DisplayDuration.Value)
                applyScratchFastSlowVisual(lastScratchIsFast);

            refreshGhostDisplay();
        }

        private void renderEditorPreview()
        {
            activeResult = HitResult.Perfect;
            activeCombo = 123;
            judgeElapsedMs = 0;

            rebuildJudgeRow(HitResult.Perfect, 123);
            updateJudgeAnimationFrame();

            if (FastSlowPosition.Value != NeriIidxDetailPosition.Off)
            {
                applyFastSlowVisual(isFast: true, offsetMs: -14);
                if (ScratchFastSlow.Value)
                    applyScratchFastSlowVisual(isFast: false);
                else
                    scratchFastSlowLayer.Alpha = 0;
            }

            if (GhostPosition.Value != NeriIidxDetailPosition.Off)
                applyGhostVisual(12);
        }

        #endregion

        #region Ghost EX Score Tracking

        private void bindGhostSource()
        {
            if (ScoreRaceService != null && ScoreRaceService.Enabled.Value)
                activateLiveGhost();
            else
                activatePassiveGhost();
        }

        private void activateLiveGhost()
        {
            passiveGhostMode = false;
            boundStaticGhostScore = null;

            var service = ScoreRaceService!;
            if (interestService == null)
            {
                service.RegisterInterest();
                interestService = service;
            }

            if (ghostProcessor == null)
            {
                ghostProcessor = new EzScoreRaceTimelineScoreProcessor();
                if (GameplayClockContainer != null)
                    ghostProcessor.ReferenceClock = GameplayClockContainer;

                AddInternal(ghostProcessor);
                ghostProcessor.SnapshotUpdated += onGhostSnapshotUpdated;
            }

            if (stateLookup == null)
            {
                stateLookup = service.States.GetBoundCopy();
                stateLookup.BindCollectionChanged(onStatesChanged, true);
            }

            refreshPickedGhost();
        }

        private void activatePassiveGhost()
        {
            passiveGhostMode = true;
            unregisterGhostInterest();

            if (stateLookup != null)
            {
                stateLookup.UnbindAll();
                stateLookup = null;
            }

            bindGhostProcessorToState(null);

            var scores = QueryStaticGhostScores(EzScoreModFilter.Any, static_ghost_query_limit);
            boundStaticGhostScore = scores
                .OrderByDescending(s => ComputeExScore(s.Statistics.GetValueOrDefault(HitResult.Perfect), s.Statistics.GetValueOrDefault(HitResult.Great)))
                .ThenByDescending(s => s.TotalScore)
                .FirstOrDefault();
        }

        private void onStatesChanged(object? sender, NotifyDictionaryChangedEventArgs<string, EzScoreRaceState> e)
        {
            if (refreshGhostScheduled)
                return;

            refreshGhostScheduled = true;
            Scheduler.AddOnce(() =>
            {
                refreshGhostScheduled = false;
                if (!passiveGhostMode)
                    refreshPickedGhost();
            });
        }

        private void refreshPickedGhost()
        {
            if (stateLookup == null || stateLookup.Count == 0)
            {
                bindGhostProcessorToState(null);
                return;
            }

            var best = stateLookup.Values
                .OrderByDescending(s => ComputeExScore(s.ScoreInfo.Statistics.GetValueOrDefault(HitResult.Perfect), s.ScoreInfo.Statistics.GetValueOrDefault(HitResult.Great)))
                .ThenByDescending(s => s.ScoreInfo.TotalScore)
                .FirstOrDefault();

            bindGhostProcessorToState(best);
        }

        private void bindGhostProcessorToState(EzScoreRaceState? newState)
        {
            if (boundGhostState == newState)
                return;

            if (boundGhostState != null)
            {
                ghostProcessor?.Reset();
                boundGhostState = null;
            }

            if (newState != null && ghostProcessor != null)
            {
                ghostProcessor.BindTo(newState);
                boundGhostState = newState;
            }
        }

        private void onGhostSnapshotUpdated(EzScoreTimelineSnapshot _) => updateGhostDisplay(fromJudgement: false);

        private void refreshGhostDisplay()
        {
            if (isEditorPreview)
            {
                if (GhostPosition.Value != NeriIidxDetailPosition.Off)
                    applyGhostVisual(12);
                else
                    ghostLayer.Alpha = 0;

                return;
            }

            updateGhostDisplay(fromJudgement: false);
        }

        private void updateGhostDisplay(bool fromJudgement)
        {
            if (GhostPosition.Value == NeriIidxDetailPosition.Off || ScoreProcessor == null)
            {
                ghostLayer.Alpha = 0;
                return;
            }

            int perfect = ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Perfect);
            int great = ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Great);
            long liveEx = ComputeExScore(perfect, great);

            long judgedBasic = 0;
            for (int i = 0; i < basic_hit_results.Length; i++)
            {
                int count = ScoreProcessor.Statistics.GetValueOrDefault(basic_hit_results[i]);
                if (count > 0)
                    judgedBasic += count;
            }

            if (judgedBasic == 0)
            {
                ghostLayer.Alpha = 0;
                return;
            }

            long referenceEx = resolveReferenceEx(judgedBasic);
            long delta = liveEx - referenceEx;

            applyGhostVisual(delta);

            if (fromJudgement && GhostPosition.Value == NeriIidxDetailPosition.TypeA)
                ghostElapsedMs = 0;
        }

        private long resolveReferenceEx(long judgedBasic)
        {
            if (GhostTarget.Value == NeriIidxGhostTarget.MyBestThenTarget)
            {
                if (!passiveGhostMode && ghostProcessor?.State?.Timeline != null)
                    return ComputeExScore(ghostProcessor.Perfect.Value, ghostProcessor.Great.Value);

                if (boundStaticGhostScore != null && ScoreProcessor != null)
                {
                    int currentMaxPerfect = getCurrentBeatmapMaxPerfect();

                    if (currentMaxPerfect > 0 && NeriHUDScoreCompareBars.TryComputeStaticGhostExScore(boundStaticGhostScore, currentMaxPerfect, out long finalBestEx))
                    {
                        double progress = Math.Clamp((double)judgedBasic / currentMaxPerfect, 0.0, 1.0);
                        return (long)Math.Round(finalBestEx * progress);
                    }
                }
            }

            return ComputeTargetExAtProgress(judgedBasic, GhostTargetRank.Value);
        }

        private int getCurrentBeatmapMaxPerfect()
        {
            if (ScoreProcessor == null)
                return 0;

            try
            {
                return ScoreProcessor.MaximumStatistics.GetValueOrDefault(HitResult.Perfect);
            }
            catch (InvalidOperationException)
            {
                return 0;
            }
        }

        private void applyGhostVisual(long delta)
        {
            ghostDeltaText.Text = FormatGhostDelta(delta);
            ghostDeltaText.Colour = GhostColourMode.Value == NeriIidxGhostColourMode.WhiteRed && delta < 0
                ? ghost_negative_colour
                : Color4.White;
            ghostLayer.Alpha = 1;
        }

        #endregion

        #region Resource Loading & Warm-up

        private void reloadThemeResources()
        {
            wordFrameCache.Clear();

            string theme = EzGameThemeNames.Normalize(ThemeName.Value);
            EzEnumJudgeMode activeTemplate = resolveActiveTemplate();

            foreach (HitResult result in warm_up_results)
                wordFrameCache[result] = probeJudgementFrames(result, theme, activeTemplate);

            loadDigitBlock(0, $"GameTheme/{theme}/combo/number/b");
            loadDigitBlock(1, $"GameTheme/{theme}/combo/number/p");
            loadDigitBlock(2, $"GameTheme/{theme}/combo/number/w");
            loadDigitBlock(3, $"GameTheme/{theme}/combo/number");

            hasDedicatedPgDigits = digitCache[0] != null && digitCache[1] != null && digitCache[2] != null
                                   && digitCache[0]![0] != null && digitCache[1]![0] != null && digitCache[2]![0] != null;

            earlyTexture = resources.Get($"GameTheme/{theme}/Early", EzTextureUsage.Glyph);
            lateTexture = resources.Get($"GameTheme/{theme}/Late", EzTextureUsage.Glyph);
            scratchEarlyTexture = resources.Get($"GameTheme/{theme}/SEarly", EzTextureUsage.Glyph);
            scratchLateTexture = resources.Get($"GameTheme/{theme}/SLate", EzTextureUsage.Glyph);

            if (IsLoaded)
                refreshVisualLayout();
        }

        private void loadDigitBlock(int blockIdx, string baseDir)
        {
            var digits = new Texture?[10];
            for (int d = 0; d < 10; d++)
                digits[d] = resources.Get($"{baseDir}/{d}", EzTextureUsage.Glyph);

            digitCache[blockIdx] = digits;
        }

        private Texture[] getWordFrames(HitResult result)
            => wordFrameCache.TryGetValue(result, out var frames) ? frames : Array.Empty<Texture>();

        private Texture? getWordTexture(HitResult result, int colorIndex)
        {
            var frames = getWordFrames(result);
            if (frames.Length == 0)
                return null;

            return frames[Math.Clamp(colorIndex, 0, frames.Length - 1)];
        }

        private Texture? getDigitTexture(int blockIdx, int digit)
        {
            if (digit < 0 || digit > 9)
                return null;

            Texture? tex = digitCache[blockIdx]?[digit];
            return tex ?? digitCache[3]?[digit];
        }

        private Texture[] probeJudgementFrames(HitResult result, string theme, EzEnumJudgeMode activeTemplate)
        {
            Texture[] frames = probeJudgementVariantFrames(theme, EzHitResultNameTemplate.GetResourceName(activeTemplate, result));
            if (frames.Length > 0)
                return frames;

            return probeJudgementVariantFrames(theme, EzHitResultNameTemplate.GetFallbackResourceName(activeTemplate, result));
        }

        private Texture[] probeJudgementVariantFrames(string theme, string resultName)
        {
            if (string.IsNullOrEmpty(resultName))
                return Array.Empty<Texture>();

            return resources.GetTextureFrames(new EzAnimationRequest
            {
                Path = $"GameTheme/{theme}/judgement/{resultName}",
            });
        }

        private EzEnumJudgeMode resolveActiveTemplate()
            => AutoMapJudgeMode.Value ? maniaJudgeModeConfig.Value : JudgeModeTemplate.Value;

        private static bool shouldShowComboForResult(HitResult result)
            => result is HitResult.Perfect or HitResult.Great or HitResult.Good or HitResult.Ok;

        private void applyBlendMode()
        {
            currentBlending = HitResultBlendMode.Value switch
            {
                EzHUDHitResultScore.EzBlendMode.Additive => BlendingParameters.Additive,
                EzHUDHitResultScore.EzBlendMode.Multiply => new BlendingParameters
                {
                    Source = BlendingType.DstColor,
                    Destination = BlendingType.Zero,
                },
                _ => BlendingParameters.Mixture,
            };

            if (wordSprite != null)
                wordSprite.Blending = currentBlending;

            foreach (var sprite in comboDigitSprites)
                sprite.Blending = currentBlending;
        }

        public Task WarmUpAsync(CancellationToken cancellationToken)
        {
            string theme = EzGameThemeNames.Normalize(ThemeName.Value);
            EzEnumJudgeMode activeTemplate = resolveActiveTemplate();

            return EzGameplayWarmUpService.RunBlocking(() =>
            {
                var uploads = new List<Texture>();

                foreach (HitResult result in warm_up_results)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    uploads.AddRange(probeJudgementFrames(result, theme, activeTemplate));
                }

                foreach (string sub in new[] { "combo/number", "combo/number/b", "combo/number/p", "combo/number/w" })
                {
                    for (int d = 0; d < 10; d++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var tex = resources.Get($"GameTheme/{theme}/{sub}/{d}", EzTextureUsage.Glyph);
                        if (tex != null)
                            uploads.Add(tex);
                    }
                }

                foreach (string extra in new[] { "Early", "Late", "SEarly", "SLate" })
                {
                    var tex = resources.Get($"GameTheme/{theme}/{extra}", EzTextureUsage.Glyph);
                    if (tex != null)
                        uploads.Add(tex);
                }

                EzGameplayWarmUpService.WaitForUpload(uploads, cancellationToken);
            }, cancellationToken);
        }

        #endregion

        private void clearDisplay()
        {
            activeResult = null;
            judgeElapsedMs = double.MaxValue;
            fastSlowElapsedMs = double.MaxValue;
            scratchFastSlowElapsedMs = double.MaxValue;
            ghostElapsedMs = double.MaxValue;

            judgeRowLayer.Alpha = 0;
            fastSlowLayer.Alpha = 0;
            scratchFastSlowLayer.Alpha = 0;
            ghostLayer.Alpha = 0;

            timingBarTicksContainer.Clear();
            activeTimingTicks.Clear();
        }

        private void unregisterGhostInterest()
        {
            if (interestService == null)
                return;

            interestService.UnregisterInterest();
            interestService = null;
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
            {
                if (warmUpRegistered)
                    warmUpService.Unregister(this);

                if (ScoreProcessor != null)
                    ScoreProcessor.NewJudgement -= onScoreProcessorJudgement;

                if (boundSeekClock != null)
                {
                    boundSeekClock.OnSeek -= clearDisplay;
                    boundSeekClock = null;
                }

                unregisterGhostInterest();

                scoreRaceEnabled?.UnbindAll();
                scoreRaceEnabled = null;

                stateLookup?.UnbindAll();
                stateLookup = null;

                if (ghostProcessor != null)
                {
                    ghostProcessor.SnapshotUpdated -= onGhostSnapshotUpdated;
                    ghostProcessor.Dispose();
                    ghostProcessor = null;
                }
            }

            base.Dispose(isDisposing);
        }
    }
}
