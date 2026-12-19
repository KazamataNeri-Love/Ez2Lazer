// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Skills;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.Graphics;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.HUD.SongSelectCard
{
    /// <summary>
    /// 卡片背景底色 + 原版 <see cref="PanelBeatmap"/> 水平难度渐变染色层（Depth = -40）。
    /// 持有卡片高度 <see cref="CardHeight"/>、圆角 <see cref="CornerRadius"/> 与难度染色开关/透明度。
    /// </summary>
    public partial class EzCardBackgroundElement : EzCardComponentBase
    {
        public const string DEFAULT_BACKGROUND_COLOUR = "#22222A";
        public const float DEFAULT_DIFFICULTY_TINT_OPACITY = 0.25f;
        public const double SAMPLE_STAR_RATING = 6.42;

        [SettingSource("卡片高度 (Height)", "当前卡片类型的目标高度（px）。")]
        public BindableFloat CardHeight { get; } = new BindableFloat(DEFAULT_CARD_HEIGHT_SET)
        {
            MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT,
            MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT,
            Precision = 1f,
        };

        [SettingSource("圆角半径 (CornerRadius)", "卡片圆角半径（px）。")]
        public new BindableFloat CornerRadius { get; } = new BindableFloat(10f)
        {
            MinValue = 0f,
            MaxValue = EzSongSelectCardConfig.MAX_CORNER_RADIUS,
            Precision = 1f,
        };

        [SettingSource("背景颜色", "卡片底色（#RRGGBB 或 #RRGGBBAA）。")]
        public BindableColour4 BackgroundColour { get; } = new BindableColour4(Color4Extensions.FromHex(DEFAULT_BACKGROUND_COLOUR));

        [SettingSource("启用难度渐变染色", "开启后叠加与原版 PanelBeatmap 一致的左侧水平难度渐变。")]
        public BindableBool DifficultyTintEnabled { get; } = new BindableBool();

        [SettingSource("难度染色透明度", "难度渐变起始透明度（0–1），向右渐隐至 0。")]
        public BindableFloat DifficultyTintOpacity { get; } = new BindableFloat(DEFAULT_DIFFICULTY_TINT_OPACITY)
        {
            MinValue = 0f,
            MaxValue = 1f,
            Precision = 0.01f,
        };

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private IBindable<WorkingBeatmap>? workingBeatmap { get; set; }

        private readonly Container clipContainer;
        private readonly Box backgroundBox;
        private readonly Box difficultyTintLayer;

        private Color4? lastAccentColour;
        private double lastStarRating = SAMPLE_STAR_RATING;

        internal (ColourInfo Colour, float Alpha) DifficultyTintState => (difficultyTintLayer.Colour, difficultyTintLayer.Alpha);

        public EzCardBackgroundElement()
            : base(DEPTH_BACKGROUND)
        {
            RelativeSizeAxes = Axes.Both;
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;

            InternalChild = clipContainer = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = CornerRadius.Value,
                Children = new Drawable[]
                {
                    backgroundBox = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = BackgroundColour.Value,
                    },
                    difficultyTintLayer = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Alpha = 0f,
                    },
                },
            };
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            if (workingBeatmap?.Value?.BeatmapInfo?.StarRating > 0)
                lastStarRating = workingBeatmap.Value.BeatmapInfo.StarRating;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            CornerRadius.BindValueChanged(e => clipContainer.CornerRadius = e.NewValue, true);
            BackgroundColour.BindValueChanged(e => backgroundBox.Colour = e.NewValue, true);
            DifficultyTintEnabled.BindValueChanged(_ => updateDifficultyTint());
            DifficultyTintOpacity.BindValueChanged(_ => updateDifficultyTint());
            updateDifficultyTint();
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            if (starRating > 0)
                lastStarRating = starRating;

            updateDifficultyTint();
        }

        public override void ApplyDifficultyTint(Color4? accentColour, double starRating)
        {
            lastAccentColour = accentColour;
            if (starRating > 0)
                lastStarRating = starRating;

            updateDifficultyTint();
        }

        private void updateDifficultyTint()
        {
            float opacity = Math.Clamp(DifficultyTintOpacity.Value, 0f, 1f);

            if (!DifficultyTintEnabled.Value || opacity <= 0f)
            {
                difficultyTintLayer.Alpha = 0f;
                return;
            }

            Color4 diffColour = lastAccentColour ?? colours?.ForStarDifficulty(lastStarRating) ?? Color4.White;
            difficultyTintLayer.Colour = ColourInfo.GradientHorizontal(diffColour.Opacity(opacity), diffColour.Opacity(0f));
            difficultyTintLayer.Alpha = 1f;
        }
    }

    /// <summary>
    /// 卡片封面层（Depth = -30），复用真实 <see cref="PanelSetBackground"/>，允许 X/Y 双轴自由缩放（绝不锁死 Scale.Y = 1）。
    /// </summary>
    public partial class EzCardCoverElement : EzCardComponentBase
    {
        private readonly PanelSetBackground coverBackground;

        [Resolved(canBeNull: true)]
        private IBindable<WorkingBeatmap>? workingBeatmap { get; set; }

        public WorkingBeatmap? CurrentBeatmap
        {
            get => coverBackground.Beatmap;
            set => coverBackground.Beatmap = value;
        }

        public EzCardCoverElement()
            : base(DEPTH_COVER)
        {
            RelativeSizeAxes = Axes.Both;
            Anchor = Anchor.CentreRight;
            Origin = Anchor.CentreRight;

            InternalChild = coverBackground = new PanelSetBackground();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            if (coverBackground.Beatmap == null && workingBeatmap != null)
                coverBackground.Beatmap = workingBeatmap.Value;
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            if (workingBeatmap != null)
                coverBackground.Beatmap = workingBeatmap;
        }
    }

    /// <summary>
    /// 卡片自定义底图 PNG 层（Depth = -20）。
    /// 下拉仅扫描 <c>EzResources/SongSelect</c> 下的 PNG 文件，存储与显示均去掉固定目录前缀，加载时防御 <c>..</c> 路径穿越。
    /// </summary>
    public partial class EzCardImageElement : EzCardComponentBase
    {
        [SettingSource("底图 PNG 相对路径", "相对 EzResources/SongSelect 目录的 PNG 文件路径（不含前缀）。")]
        public Bindable<string> ImagePath { get; } = new Bindable<string>(string.Empty);

        [SettingSource("图片染色 (Tint)", "底图着色乘数。")]
        public BindableColour4 TintColour { get; } = new BindableColour4(Color4.White);

        [Resolved(canBeNull: true)]
        private Storage? storage { get; set; }

        [Resolved(canBeNull: true)]
        private IRenderer? renderer { get; set; }

        private readonly Sprite imageSprite;
        private string loadedPath = string.Empty;
        private Texture? loadedTexture;

        public IReadOnlyList<string> AvailableImages => EzSongSelectCardPathHelper.ListAvailableBackgrounds(storage);

        public EzCardImageElement()
            : base(DEPTH_IMAGE)
        {
            AutoSizeAxes = Axes.Both;
            Anchor = Anchor.CentreLeft;
            Origin = Anchor.CentreLeft;

            InternalChild = imageSprite = new Sprite
            {
                Anchor = Anchor.CentreLeft,
                Origin = Anchor.CentreLeft,
                Alpha = 0f,
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            ImagePath.BindValueChanged(_ => reloadTexture(), true);
            TintColour.BindValueChanged(e => imageSprite.Colour = e.NewValue, true);
        }

        private void reloadTexture()
        {
            string requested = EzSongSelectCardPathHelper.NormalizeRelativeSubPath(ImagePath.Value);

            if (string.Equals(requested, loadedPath, StringComparison.Ordinal))
                return;

            releaseTexture();
            loadedPath = requested;

            if (string.IsNullOrEmpty(requested))
            {
                imageSprite.Alpha = 0f;
                return;
            }

            loadedTexture = EzSongSelectCardPathHelper.LoadTexture(requested, storage, renderer);
            imageSprite.Texture = loadedTexture;

            if (loadedTexture == null)
            {
                imageSprite.Alpha = 0f;
                return;
            }

            float targetHeight = Math.Max(24f, Parent?.DrawHeight > 0 ? Parent.DrawHeight : DEFAULT_CARD_HEIGHT_SET);
            float heightScale = targetHeight / loadedTexture.Height;
            imageSprite.Size = new osuTK.Vector2(loadedTexture.Width * heightScale, targetHeight);
            imageSprite.Alpha = 1f;
        }

        private void releaseTexture()
        {
            imageSprite.Texture = null;
            loadedTexture?.Dispose();
            loadedTexture = null;
        }

        protected override void Dispose(bool isDisposing)
        {
            releaseTexture();
            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 卡片成绩灯带层（Depth = -10），持有灯带宽度与九键灯色表（F/D/C/B/A/S/SH/X/XH）。
    /// </summary>
    public partial class EzCardLampElement : EzCardComponentBase
    {
        [SettingSource("灯带宽度", "左侧成绩灯带宽度（px）；设为 0 隐藏。")]
        public BindableFloat LampStripWidth { get; } = new BindableFloat(6f)
        {
            MinValue = 0f,
            MaxValue = EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH,
            Precision = 1f,
        };

        [SettingSource("灯色 F")]
        public BindableColour4 ColourF { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.F));

        [SettingSource("灯色 D")]
        public BindableColour4 ColourD { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.D));

        [SettingSource("灯色 C")]
        public BindableColour4 ColourC { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.C));

        [SettingSource("灯色 B")]
        public BindableColour4 ColourB { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.B));

        [SettingSource("灯色 A")]
        public BindableColour4 ColourA { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.A));

        [SettingSource("灯色 S")]
        public BindableColour4 ColourS { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.S));

        [SettingSource("灯色 SH")]
        public BindableColour4 ColourSH { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.SH));

        [SettingSource("灯色 X")]
        public BindableColour4 ColourX { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.X));

        [SettingSource("灯色 XH")]
        public BindableColour4 ColourXH { get; } = new BindableColour4(OsuColour.ForRank(ScoreRank.XH));

        private readonly Box strip;
        private ScoreRank? currentRank = ScoreRank.S;

        internal (Color4 Colour, float Alpha, float Width) StripState => (strip.Colour, strip.Alpha, strip.Width);

        public EzCardLampElement()
            : base(DEPTH_LAMP)
        {
            RelativeSizeAxes = Axes.Y;
            Width = LampStripWidth.Value;
            Anchor = Anchor.CentreLeft;
            Origin = Anchor.CentreLeft;

            InternalChild = strip = new Box
            {
                RelativeSizeAxes = Axes.Both,
                Colour = Color4.Transparent,
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            LampStripWidth.BindValueChanged(e =>
            {
                Width = e.NewValue;
                updateStrip();
            }, true);

            ColourF.BindValueChanged(_ => updateStrip());
            ColourD.BindValueChanged(_ => updateStrip());
            ColourC.BindValueChanged(_ => updateStrip());
            ColourB.BindValueChanged(_ => updateStrip());
            ColourA.BindValueChanged(_ => updateStrip());
            ColourS.BindValueChanged(_ => updateStrip());
            ColourSH.BindValueChanged(_ => updateStrip());
            ColourX.BindValueChanged(_ => updateStrip());
            ColourXH.BindValueChanged(_ => updateStrip());

            updateStrip();
        }

        public override void ApplyRank(ScoreRank? rank)
        {
            currentRank = rank;
            updateStrip();
        }

        public Colour4 GetColourForRank(ScoreRank rank) => rank switch
        {
            ScoreRank.XH => ColourXH.Value,
            ScoreRank.X => ColourX.Value,
            ScoreRank.SH => ColourSH.Value,
            ScoreRank.S => ColourS.Value,
            ScoreRank.A => ColourA.Value,
            ScoreRank.B => ColourB.Value,
            ScoreRank.C => ColourC.Value,
            ScoreRank.D => ColourD.Value,
            _ => ColourF.Value,
        };

        private void updateStrip()
        {
            if (currentRank == null || LampStripWidth.Value <= 0f)
            {
                strip.Alpha = 0f;
                strip.Colour = Color4.Transparent;
                return;
            }

            strip.Colour = GetColourForRank(currentRank.Value);
            strip.Alpha = 1f;
        }
    }
}
