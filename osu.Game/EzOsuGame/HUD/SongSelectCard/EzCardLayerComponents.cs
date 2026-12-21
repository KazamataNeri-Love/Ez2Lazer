// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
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
using osu.Game.Beatmaps.Drawables;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Skills;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Graphics;
using osu.Game.Overlays.Settings;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.HUD.SongSelectCard
{
    /// <summary>
    /// 卡片背景底色 + 原版 <see cref="PanelBeatmap"/> 水平难度渐变染色层。
    /// 持有圆角 <see cref="CornerRadius"/>、底色与难度染色开关/透明度（三类卡片高度由「谱面布局」<see cref="EzSongSelectLayoutConfig"/> 统一管理）。
    /// </summary>
    public partial class EzCardBackgroundElement : EzCardComponentBase
    {
        public const string DEFAULT_BACKGROUND_COLOUR = "#22222A";
        public const float DEFAULT_DIFFICULTY_TINT_OPACITY = 0.25f;
        public const double SAMPLE_STAR_RATING = 6.42;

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
    /// 卡片封面层，读取完整 Beatmap 背景并保持原图构图。
    /// </summary>
    public partial class EzCardCoverElement : EzCardComponentBase
    {
        [SettingSource("封面圆角半径 (CornerRadius)", "只裁切封面图片的圆角半径（px）。")]
        public new BindableFloat CornerRadius { get; } = new BindableFloat(10f)
        {
            MinValue = 0f,
            MaxValue = EzSongSelectCardConfig.MAX_CORNER_RADIUS,
            Precision = 1f,
        };

        [Resolved(canBeNull: true)]
        private IBindable<WorkingBeatmap>? workingBeatmap { get; set; }

        private readonly Container clipContainer;
        private readonly FullBeatmapCover coverBackground;
        private WorkingBeatmap? currentBeatmap;
        private Action<ValueChangedEvent<WorkingBeatmap>>? workingBeatmapChanged;

        public WorkingBeatmap? CurrentBeatmap
        {
            get => currentBeatmap;
            set
            {
                if (ReferenceEquals(currentBeatmap, value))
                    return;

                string? currentHash = getBackgroundFileHash(currentBeatmap);
                string? nextHash = getBackgroundFileHash(value);

                if (currentHash != null && currentHash == nextHash)
                    return;

                currentBeatmap = value;
                updateCoverSource();
            }
        }

        public EzCardCoverElement()
        {
            RelativeSizeAxes = Axes.None;
            AutoSizeAxes = Axes.Both;
            Anchor = Anchor.CentreRight;
            Origin = Anchor.CentreRight;

            InternalChild = clipContainer = new Container
            {
                RelativeSizeAxes = Axes.None,
                AutoSizeAxes = Axes.Both,
                Masking = true,
                MaskingSmoothness = 2f,
                CornerRadius = CornerRadius.Value,
                Child = coverBackground = new FullBeatmapCover(),
            };
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            if (workingBeatmap != null)
                currentBeatmap = workingBeatmap.Value;

            updateCoverSource();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            CornerRadius.BindValueChanged(e => clipContainer.CornerRadius = e.NewValue, true);

            if (workingBeatmap != null)
            {
                workingBeatmapChanged = e => CurrentBeatmap = e.NewValue;
                workingBeatmap.BindValueChanged(workingBeatmapChanged, true);
            }
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            if (workingBeatmap != null)
                CurrentBeatmap = workingBeatmap;
        }

        private void updateCoverSource() => coverBackground.Model = currentBeatmap;

        private static string? getBackgroundFileHash(WorkingBeatmap? working)
            => working?.BeatmapSetInfo.GetFile(working.Metadata.BackgroundFile)?.File.Hash;

        private partial class FullBeatmapCover : ModelBackedDrawable<WorkingBeatmap>
        {
            private const double unload_delay = 10000;

            public FullBeatmapCover()
            {
                RelativeSizeAxes = Axes.None;
                AutoSizeAxes = Axes.Both;
            }

            public new WorkingBeatmap? Model
            {
                get => base.Model;
                set => base.Model = value;
            }

            protected override double LoadDelay => 50;

            protected override double TransformDuration => 400;

            protected override DelayedLoadWrapper CreateDelayedLoadWrapper(Func<Drawable> createContentFunc, double timeBeforeLoad)
            {
                Vector2 initialSize = Size;

                if (initialSize.X <= 0 || initialSize.Y <= 0)
                    initialSize = Vector2.One;

                return new NaturalDelayedLoadWrapper(createContentFunc, timeBeforeLoad, unload_delay, initialSize);
            }

            protected override Drawable CreateDrawable(WorkingBeatmap? model)
            {
                if (model == null)
                    return Empty();

                return new BeatmapBackgroundSprite(model)
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Alpha = 0.7f,
                };
            }

            private partial class NaturalDelayedLoadWrapper : DelayedLoadUnloadWrapper
            {
                public NaturalDelayedLoadWrapper(Func<Drawable> createContentFunc, double timeBeforeLoad, double timeBeforeUnload, Vector2 initialSize)
                    : base(createContentFunc, timeBeforeLoad, timeBeforeUnload)
                {
                    RelativeSizeAxes = Axes.None;
                    Size = initialSize;
                }

                protected override void EndDelayedLoad(Drawable content)
                {
                    // DelayedLoadWrapper does not size itself to non-composite content, so preserve the loaded texture's natural size for its auto-sized parents.
                    Size = content.Size;
                    base.EndDelayedLoad(content);
                }
            }
        }
    }

    /// <summary>
    /// 卡片自定义底图 PNG 层。
    /// 下拉仅扫描 <c>EzResources/SongSelect</c> 下的 PNG 文件，存储与显示均去掉固定目录前缀，加载时防御 <c>..</c> 路径穿越。
    /// </summary>
    public partial class EzCardImageElement : EzCardComponentBase
    {
        [SettingSource("底图 PNG", "从 EzResources/SongSelect 中选择底图；空项表示不显示底图。", SettingControlType = typeof(CardImageSelectorControl))]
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

        public partial class CardImageSelectorControl : EzFastSettingsDropdown<string>
        {
            protected override void LoadComplete()
            {
                base.LoadComplete();

                var source = (EzCardImageElement)SettingSourceObject;
                var items = source.AvailableImages
                                  .Select(EzSongSelectCardPathHelper.NormalizeRelativeSubPath)
                                  .Where(path => path.Length > 0)
                                  .Distinct(StringComparer.OrdinalIgnoreCase)
                                  .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                                  .ToList();

                items.Insert(0, string.Empty);

                string current = EzSongSelectCardPathHelper.NormalizeRelativeSubPath(source.ImagePath.Value);
                if (current.Length > 0 && !items.Contains(current, StringComparer.OrdinalIgnoreCase))
                    items.Insert(0, current);

                source.ImagePath.Value = current;
                Items = items;
            }
        }

        public EzCardImageElement()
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
    /// 卡片成绩灯带层，持有灯带宽度与九键灯色表（F/D/C/B/A/S/SH/X/XH）。
    /// </summary>
    public enum EzCardLampAnimationMode
    {
        Static,
        IidxReference,
    }

    public partial class EzCardLampElement : EzCardComponentBase
    {
        [SettingSource("灯带宽度", "左侧成绩灯带宽度（px）；设为 0 隐藏。")]
        public BindableFloat LampStripWidth { get; } = new BindableFloat(6f)
        {
            MinValue = 0f,
            MaxValue = EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH,
            Precision = 1f,
        };

        [SettingSource("灯效模式", "静态显示或使用 IIDX 参考评级灯效。")]
        public Bindable<EzCardLampAnimationMode> AnimationMode { get; } = new Bindable<EzCardLampAnimationMode>(EzCardLampAnimationMode.Static);

        [SettingSource("闪灯周期 (ms)", "基础完整循环周期；F 较慢，X/XH 较快。")]
        public BindableFloat AnimationCycleDurationMs { get; } = new BindableFloat(600f)
        {
            MinValue = 100f,
            MaxValue = 3000f,
            Precision = 10f,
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
        private Colour4[] animationColours = Array.Empty<Colour4>();
        private bool animationColoursDirty = true;
        private bool animationCycleDirty = true;
        private double animationCycleDuration;
        private double lastAnimationSampleTime = double.NegativeInfinity;

        private const double max_animation_update_interval = 1000.0 / 60;

        internal (Color4 Colour, float Alpha, float Width) StripState => (strip.Colour, strip.Alpha, strip.Width);

        public EzCardLampElement()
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
            AnimationMode.BindValueChanged(_ =>
            {
                animationColoursDirty = true;
                updateStrip();
            });
            AnimationCycleDurationMs.BindValueChanged(_ =>
            {
                animationCycleDirty = true;
                lastAnimationSampleTime = double.NegativeInfinity;
                updateStrip();
            });

            updateStrip();
        }

        public override void ApplyRank(ScoreRank? rank)
        {
            currentRank = rank;
            animationColoursDirty = true;
            animationCycleDirty = true;
            lastAnimationSampleTime = double.NegativeInfinity;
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

        internal static IReadOnlyList<Colour4> GetIidxAnimationColours(ScoreRank rank, Colour4 rankColour)
        {
            return rank switch
            {
                ScoreRank.F => new[] { (Colour4)Color4Extensions.FromHex("#CC0000"), (Colour4)Color4Extensions.FromHex("#330000") },
                ScoreRank.D => getBreathingColours(Color4Extensions.FromHex("#9933FF")),
                ScoreRank.C or ScoreRank.B => getBreathingColours(Color4Extensions.FromHex("#00E676")),
                ScoreRank.A => getBreathingColours(Color4Extensions.FromHex("#00BFFF")),
                ScoreRank.S or ScoreRank.SH => getBreathingColours(Color4.White),
                ScoreRank.X => new[] { (Colour4)Color4Extensions.FromHex("#FF2200"), (Colour4)Color4Extensions.FromHex("#FFD600") },
                ScoreRank.XH => new[] { (Colour4)Color4Extensions.FromHex("#00FFFF"), (Colour4)Color4Extensions.FromHex("#FFFF00"), (Colour4)Color4Extensions.FromHex("#FFFFFF") },
                _ => getBreathingColours((Color4)rankColour),
            };
        }

        private static Colour4[] getBreathingColours(Color4 colour)
        {
            Colour4 linear = colour;
            return [linear, scaleRgb(linear, 0.8f)];
        }

        private static Colour4 scaleRgb(Colour4 colour, float scale) =>
            new Colour4(colour.R * scale, colour.G * scale, colour.B * scale, colour.A);

        internal static double GetAnimationSampleInterval(double cycleDurationMs) =>
            double.IsFinite(cycleDurationMs) && cycleDurationMs > 0
                ? Math.Min(max_animation_update_interval, cycleDurationMs / 4)
                : max_animation_update_interval;

        protected override void Update()
        {
            base.Update();

            if (AnimationMode.Value != EzCardLampAnimationMode.IidxReference
                || currentRank == null
                || LampStripWidth.Value <= 0f
                || !IsPresent)
                return;

            if (animationCycleDirty)
                updateAnimationCycle();

            if (Time.Current - lastAnimationSampleTime < GetAnimationSampleInterval(animationCycleDuration))
                return;

            updateStrip();
        }

        private void updateStrip()
        {
            if (currentRank == null || LampStripWidth.Value <= 0f)
            {
                strip.Alpha = 0f;
                strip.Colour = Color4.Transparent;
                return;
            }

            Colour4 rankColour = GetColourForRank(currentRank.Value);

            if (AnimationMode.Value == EzCardLampAnimationMode.Static)
            {
                setStripColour(rankColour);
                strip.Alpha = 1f;
                return;
            }

            if (animationColoursDirty)
            {
                animationColours = GetIidxAnimationColours(currentRank.Value, rankColour).ToArray();
                animationColoursDirty = false;
            }

            if (animationCycleDirty)
                updateAnimationCycle();

            double phase = (Time.Current % animationCycleDuration) / animationCycleDuration;
            setStripColour(interpolateAnimation(animationColours, phase));
            strip.Alpha = 1f;
            lastAnimationSampleTime = Time.Current;
        }

        private void updateAnimationCycle()
        {
            if (currentRank == null)
                return;

            animationCycleDuration = Math.Max(1, AnimationCycleDurationMs.Value * getCycleMultiplier(currentRank.Value));
            animationCycleDirty = false;
        }

        private void setStripColour(Colour4 colour)
        {
            if (strip.Colour != (Color4)colour)
                strip.Colour = colour;
        }

        private static double getCycleMultiplier(ScoreRank rank) => rank switch
        {
            ScoreRank.F => 1.5,
            ScoreRank.X or ScoreRank.XH => 0.5,
            _ => 1,
        };

        private static Colour4 interpolateAnimation(IReadOnlyList<Colour4> colours, double phase)
        {
            if (colours.Count == 0)
                return Color4.Transparent;

            if (colours.Count == 1)
                return colours[0];

            float position = (float)(Math.Clamp(phase, 0, 0.999999) * colours.Count);
            int index = (int)position;
            float amount = position - index;
            Colour4 from = colours[index];
            Colour4 to = colours[(index + 1) % colours.Count];

            return new Colour4(
                from.R + (to.R - from.R) * amount,
                from.G + (to.G - from.G) * amount,
                from.B + (to.B - from.B) * amount,
                from.A + (to.A - from.A) * amount);
        }
    }
}
