// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Threading;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Skills;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.EzOsuGame.Skills.Mina;
using osu.Game.EzOsuGame.UI;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.Leaderboards;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Rulesets;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.HUD.SongSelectCard
{
    internal static class EzCardSampleData
    {
        public const double STAR_RATING = 6.42;
        public const double PP = 412;
        public const double AVG_KPS = 18.5;
        public const double MAX_KPS = 24.0;
        public const double BPM = 180;
        public const double LENGTH_MS = 135_000;
        public const float TAGS_DEFAULT_WIDTH = 220f;

        public static BeatmapSetInfo CreateBeatmapSet(RulesetInfo? sourceRuleset = null)
        {
            var ruleset = sourceRuleset?.Clone() ?? new RulesetInfo
            {
                Name = @"osu!mania",
                ShortName = @"mania",
                OnlineID = 3,
                Available = true,
            };

            var metadata = new BeatmapMetadata
            {
                Title = "Sample Song Title",
                Artist = "Sample Artist",
                Author = new osu.Game.Models.RealmUser { Username = "Mapper Name" },
            };

            var beatmapList = new List<BeatmapInfo>();
            var set = new BeatmapSetInfo(beatmapList)
            {
                Status = BeatmapOnlineStatus.Ranked,
            };

            (string name, double sr)[] diffs =
            [
                ("EASY", 1.8),
                ("NORMAL", 3.1),
                ("HYPER", 4.9),
                ("ANOTHER", STAR_RATING),
            ];

            foreach (var (name, sr) in diffs)
            {
                beatmapList.Add(new BeatmapInfo(ruleset, new BeatmapDifficulty(), metadata)
                {
                    DifficultyName = name,
                    StarRating = sr,
                    BeatmapSet = set,
                });
            }

            return set;
        }

        public static EzChartDanVerdict CreateChartDan() => new EzChartDanVerdict
        {
            DominantAxis = EzMinaSkillAxis.Stream,
            Label = "7++",
            KeyCount = 4,
            Side = EzDanSide.Rc,
            OverallMsd = 20.5,
            RawDan = 7.8,
        };

        public static EzSkillTag[] CreateSkillTags() =>
        [
            new EzSkillTag("stream", new EzSkillChip("STREAM", "#4f8df5"), 20.5, 1.0),
            new EzSkillTag("tech", new EzSkillChip("TECH", "#9b6be8"), 16.2, 0.79),
        ];

        public static string FormatLength(double lengthMs)
        {
            if (!double.IsFinite(lengthMs) || lengthMs < 0)
                return "0:00";

            var span = TimeSpan.FromMilliseconds(lengthMs);
            return span.TotalHours >= 1
                ? $"{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}"
                : $"{span.Minutes}:{span.Seconds:00}";
        }
    }

    public partial class EzCardTitleText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardTitleText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = "Sample Song Title",
                Font = OsuFont.Style.Heading2.With(typeface: Typeface.TitleAlternate, weight: FontWeight.Bold),
                Colour = Color4.White,
            };
        }

        public override void ApplySetData(BeatmapSetInfo beatmapSet)
        {
            text.Text = beatmapSet.Metadata.TitleUnicode ?? beatmapSet.Metadata.Title;
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            text.Text = beatmap.Metadata.TitleUnicode ?? beatmap.Metadata.Title;
        }
    }

    public partial class EzCardArtistText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardArtistText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = "Sample Artist",
                Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                Colour = Color4.White.Opacity(0.85f),
            };
        }

        public override void ApplySetData(BeatmapSetInfo beatmapSet)
        {
            text.Text = beatmapSet.Metadata.ArtistUnicode ?? beatmapSet.Metadata.Artist;
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            text.Text = beatmap.Metadata.ArtistUnicode ?? beatmap.Metadata.Artist;
        }
    }

    public partial class EzCardStatusPill : EzCardComponentBase
    {
        private readonly BeatmapSetOnlineStatusPill pill;
        private BeatmapOnlineStatus pendingStatus;
        private ScheduledDelegate? pendingStatusUpdate;

        public EzCardStatusPill()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = pill = new BeatmapSetOnlineStatusPill
            {
                Animated = false,
                TextSize = OsuFont.Style.Caption2.Size,
                Status = BeatmapOnlineStatus.Ranked,
            };
        }

        public override void ApplySetData(BeatmapSetInfo beatmapSet)
        {
            queueStatus(beatmapSet.Status);
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            if (beatmap.BeatmapSet != null)
                queueStatus(beatmap.BeatmapSet.Status);
        }

        protected override void Update()
        {
            base.Update();
        }

        private void queueStatus(BeatmapOnlineStatus status)
        {
            pendingStatus = status;
            pendingStatusUpdate?.Cancel();
            pendingStatusUpdate = Schedule(applyPendingStatus);
        }

        private void applyPendingStatus()
        {
            pendingStatusUpdate = null;

            if (IsDisposed)
                return;

            if (!IsLoaded || !pill.IsLoaded || pill.Parent?.IsLoaded != true)
            {
                pendingStatusUpdate = Schedule(applyPendingStatus);
                return;
            }

            pill.Status = pendingStatus;
        }

        protected override void Dispose(bool isDisposing)
        {
            pendingStatusUpdate?.Cancel();
            base.Dispose(isDisposing);
        }
    }

    public partial class EzCardSpreadDisplay : EzCardComponentBase
    {
        private readonly PanelBeatmapSet.SpreadDisplay spread;

        public PanelBeatmapSet.SpreadDisplay Display => spread;

        public EzCardSpreadDisplay()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = spread = new PanelBeatmapSet.SpreadDisplay
            {
                BeatmapSet = { Value = EzCardSampleData.CreateBeatmapSet() },
            };
        }

        public override void ApplySetData(BeatmapSetInfo beatmapSet)
        {
            spread.BeatmapSet.Value = beatmapSet;
        }
    }

    public partial class EzCardLocalRank : EzCardComponentBase
    {
        private readonly UpdateableRank rankDisplay;

        public EzCardLocalRank()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = rankDisplay = new UpdateableRank(ScoreRank.S, animate: false)
            {
                Size = new Vector2(40, 20),
            };
        }

        public override void ApplyRank(ScoreRank? rank)
        {
            rankDisplay.Rank = rank;
            rankDisplay.Alpha = rank.HasValue ? 1f : 0f;
        }
    }

    public partial class EzCardDanDisplay : EzCardComponentBase
    {
        private readonly EzDisplaySkillsDan danDisplay;

        public EzCardDanDisplay()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = danDisplay = new EzDisplaySkillsDan
            {
                LayoutDirection = FillDirection.Horizontal,
                PreferDanImage = true,
            };
            danDisplay.ApplyChartDan(EzCardSampleData.CreateChartDan());
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            if (chartDan != null)
                danDisplay.ApplyChartDan(chartDan);
        }
    }

    public partial class EzCardDifficultyText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardDifficultyText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = "ANOTHER",
                Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                Colour = Color4.White,
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            text.Text = beatmap.DifficultyName;
        }
    }

    public partial class EzCardCreatorText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardCreatorText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = BeatmapsetsStrings.ShowDetailsMappedBy("Mapper Name"),
                Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                Colour = Color4.White.Opacity(0.75f),
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            text.Text = BeatmapsetsStrings.ShowDetailsMappedBy(beatmap.Metadata.Author.Username);
        }
    }

    public partial class EzCardKeyModeText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardKeyModeText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = "[4K] ",
                Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                Colour = Colour4.LightPink.ToLinear(),
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            if (beatmap.Ruleset.OnlineID == 3)
            {
                int keys = (int)Math.Round(beatmap.Difficulty.CircleSize);
                text.Text = $"[{keys}K] ";
                text.Alpha = 1f;
            }
            else
            {
                text.Text = string.Empty;
                text.Alpha = 0f;
            }
        }
    }

    public partial class EzCardStarRatingNumber : EzCardComponentBase
    {
        [SettingSource("使用主题字形", "启用后使用主题数字位图字形渲染星级。")]
        public BindableBool UseThemeGlyphs { get; } = new BindableBool(true);

        [SettingSource("主题字形名称", "留空时跟随全局主题。")]
        public Bindable<string> ThemeName { get; } = new Bindable<string>(string.Empty);

        [SettingSource("按星级动态染色", "按原始星级值动态着色星级数字。")]
        public BindableBool UseDynamicColour { get; } = new BindableBool(true);

        [Resolved(canBeNull: true)]
        private Ez2ConfigManager? ezConfig { get; set; }

        private readonly EzStarNumberText starText;
        private Bindable<string>? globalTheme;

        public EzCardStarRatingNumber()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = starText = new EzStarNumberText
            {
                StarRating = EzCardSampleData.STAR_RATING,
                UseThemeGlyphs = { Value = true },
                UseDynamicColour = { Value = true },
            };
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            globalTheme = ezConfig?.GetBindable<string>(Ez2Setting.GameThemeName);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            UseThemeGlyphs.BindValueChanged(e => starText.UseThemeGlyphs.Value = e.NewValue, true);
            UseDynamicColour.BindValueChanged(e => starText.UseDynamicColour.Value = e.NewValue, true);
            ThemeName.BindValueChanged(_ => syncTheme(), true);
            globalTheme?.BindValueChanged(_ => syncTheme());
        }

        private void syncTheme()
        {
            starText.ThemeName.Value = string.IsNullOrWhiteSpace(ThemeName.Value)
                ? globalTheme?.Value ?? string.Empty
                : ThemeName.Value.Trim();
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            starText.StarRating = starRating;
        }
    }

    public partial class EzCardBpmText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardBpmText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = $"{EzCardSampleData.BPM:0.#} BPM",
                Font = OsuFont.Numeric.With(size: 12f),
                Colour = Color4.White,
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            text.Text = $"{beatmap.BPM:0.#} BPM";
        }
    }

    public partial class EzCardLengthText : EzCardComponentBase
    {
        private readonly OsuSpriteText text;

        public EzCardLengthText()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = text = new OsuSpriteText
            {
                Text = EzCardSampleData.FormatLength(EzCardSampleData.LENGTH_MS),
                Font = OsuFont.Numeric.With(size: 12f),
                Colour = Color4.White,
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            text.Text = EzCardSampleData.FormatLength(beatmap.Length);
        }
    }

    public partial class EzCardStarCounter : EzCardComponentBase
    {
        private readonly StarCounter counter;

        public EzCardStarCounter()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = counter = new StarCounter
            {
                Scale = new Vector2(0.4f),
                Current = (float)EzCardSampleData.STAR_RATING,
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            counter.Current = (float)starRating;
        }
    }

    public partial class EzCardSRDisplay : EzCardComponentBase
    {
        private readonly EzDisplaySR display;

        public EzCardSRDisplay()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = display = new EzDisplaySR(null, StarRatingDisplaySize.Small, animated: false)
            {
                Current = { Value = EzCardSampleData.STAR_RATING },
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            display.Current.Value = starRating;
        }
    }

    public partial class EzCardPPDisplay : EzCardComponentBase
    {
        private readonly EzDisplayPP display;

        public EzCardPPDisplay()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = display = new EzDisplayPP(StarRatingDisplaySize.Small)
            {
                Current = { Value = EzCardSampleData.PP },
            };
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            display.Current.Value = pp;
        }
    }

    public partial class EzCardKpsDisplay : EzCardComponentBase
    {
        private readonly EzDisplayKps display;

        public EzCardKpsDisplay()
        {
            AutoSizeAxes = Axes.Both;
            InternalChild = display = new EzDisplayKps();
            display.SetKpsMetrics(EzCardSampleData.AVG_KPS, EzCardSampleData.MAX_KPS);
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            display.SetKpsMetrics(avgKps, maxKps);
        }
    }

    /// <summary>
    /// 技能标签组件。内部对自带 <c>RelativeSizeAxes = Axes.X</c> 的 <see cref="EzDisplayTag"/> 做显式定宽包装，
    /// 避免在组件库缩略图或 <c>SkinBlueprint</c> 中塌缩为 0 宽。
    /// </summary>
    public partial class EzCardTagsDisplay : EzCardComponentBase
    {
        public const float DEFAULT_TAGS_WIDTH = EzCardSampleData.TAGS_DEFAULT_WIDTH;

        private readonly EzDisplayTag tagDisplay;

        public EzCardTagsDisplay()
        {
            Width = DEFAULT_TAGS_WIDTH;
            AutoSizeAxes = Axes.Y;
            InternalChild = tagDisplay = new EzDisplayTag
            {
                Alpha = 0.9f,
            };
            tagDisplay.SetSkillTags(EzCardSampleData.CreateSkillTags());
        }

        public override void ApplyBeatmapData(BeatmapInfo beatmap, WorkingBeatmap? workingBeatmap, double starRating, double pp, double avgKps, double maxKps, EzChartDanVerdict? chartDan, EzSkillTag[]? skillTags)
        {
            tagDisplay.SetSkillTags(skillTags ?? Array.Empty<EzSkillTag>());
        }
    }
}
