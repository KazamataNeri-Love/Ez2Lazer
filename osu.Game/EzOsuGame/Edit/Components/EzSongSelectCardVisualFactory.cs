// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.EzOsuGame.Edit.Settings.Sections;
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

namespace osu.Game.EzOsuGame.Edit.Components
{
    /// <summary>
    /// 选歌谱面卡片真实组件工厂：同时服务于「谱面卡片」预览画布与组件库实时缩略图。
    /// 每一项均直接构造与 <c>EzCustomSongSelectPanels</c> 相同的真实 <see cref="Drawable"/> 类型，不使用占位徽章。
    /// </summary>
    public static class EzSongSelectCardVisualFactory
    {
        public const double SAMPLE_STAR_RATING = 6.42;
        public const double SAMPLE_PP = 412;
        public const double SAMPLE_AVG_KPS = 18.5;
        public const double SAMPLE_MAX_KPS = 24.0;
        public const double SAMPLE_BPM = 180;
        public const double SAMPLE_LENGTH_MS = 135_000;
        public const float TAGS_PREVIEW_WIDTH = 220f;

        /// <summary>
        /// 按组件键创建真实预览 <see cref="Drawable"/>。
        /// 优先读取 <paramref name="workingBeatmap"/>；缺失时使用内存游离示例数据（不写入 Realm）。
        /// </summary>
        public static Drawable Create(
            string componentType,
            WorkingBeatmap? workingBeatmap = null,
            ScoreRank previewRank = ScoreRank.S,
            string globalTheme = "")
        {
            var beatmapInfo = workingBeatmap?.BeatmapInfo;
            var beatmapSet = beatmapInfo?.BeatmapSet;
            var metadata = workingBeatmap?.Metadata ?? beatmapInfo?.Metadata;

            double starRating = beatmapInfo?.StarRating > 0 ? beatmapInfo.StarRating : SAMPLE_STAR_RATING;
            string title = !string.IsNullOrWhiteSpace(metadata?.Title) ? metadata.Title : "Sample Song Title";
            string artist = !string.IsNullOrWhiteSpace(metadata?.Artist) ? metadata.Artist : "Sample Artist";
            string difficulty = !string.IsNullOrWhiteSpace(beatmapInfo?.DifficultyName) ? beatmapInfo.DifficultyName : "ANOTHER";
            string author = !string.IsNullOrWhiteSpace(metadata?.Author?.Username) ? metadata.Author.Username : "Mapper Name";
            double bpm = beatmapInfo?.BPM > 0 ? beatmapInfo.BPM : SAMPLE_BPM;
            double lengthMs = beatmapInfo?.Length > 0 ? beatmapInfo.Length : SAMPLE_LENGTH_MS;
            var status = beatmapSet?.Status ?? BeatmapOnlineStatus.Ranked;

            switch (componentType)
            {
                case "Title":
                    return new OsuSpriteText
                    {
                        Text = title,
                        Font = OsuFont.Style.Heading2.With(typeface: Typeface.TitleAlternate, weight: FontWeight.Bold),
                        Colour = Color4.White,
                    };

                case "Artist":
                    return new OsuSpriteText
                    {
                        Text = artist,
                        Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                        Colour = Color4.White.Opacity(0.85f),
                    };

                case "Status":
                    return new BeatmapSetOnlineStatusPill
                    {
                        Animated = false,
                        TextSize = OsuFont.Style.Caption2.Size,
                        Status = status,
                    };

                case "Spread":
                    return new PanelBeatmapSet.SpreadDisplay
                    {
                        BeatmapSet = { Value = beatmapSet ?? createSampleBeatmapSet(beatmapInfo?.Ruleset) },
                    };

                case "LocalRank":
                    return new UpdateableRank(previewRank, animate: false)
                    {
                        Size = new Vector2(40, 20),
                    };

                case "Dan":
                {
                    var dan = new EzDisplaySkillsDan
                    {
                        LayoutDirection = FillDirection.Horizontal,
                        PreferDanImage = true,
                    };
                    dan.ApplyChartDan(createSampleChartDan());
                    return dan;
                }

                case EzSongSelectCardElementCatalog.KEY_DIFFICULTY:
                    return new OsuSpriteText
                    {
                        Text = difficulty,
                        Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                        Colour = Color4.White,
                    };

                case "Creator":
                    return new OsuSpriteText
                    {
                        Text = BeatmapsetsStrings.ShowDetailsMappedBy(author),
                        Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                        Colour = Color4.White.Opacity(0.75f),
                    };

                case "KeyMode":
                    return new OsuSpriteText
                    {
                        Text = "[4K] ",
                        Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                        Colour = Colour4.LightPink.ToLinear(),
                    };

                case EzSongSelectCardElementCatalog.KEY_STAR_RATING:
                    return new EzStarNumberText
                    {
                        StarRating = starRating,
                        ThemeName = { Value = globalTheme ?? string.Empty },
                        UseThemeGlyphs = { Value = true },
                        UseDynamicColour = { Value = true },
                    };

                case "Bpm":
                    return new OsuSpriteText
                    {
                        Text = $"{bpm:0.#} BPM",
                        Font = OsuFont.Numeric.With(size: 12f),
                        Colour = Color4.White,
                    };

                case "Length":
                    return new OsuSpriteText
                    {
                        Text = EzCustomCardLayoutCalculator.FormatLength(lengthMs),
                        Font = OsuFont.Numeric.With(size: 12f),
                        Colour = Color4.White,
                    };

                case "StarCounter":
                    return new StarCounter
                    {
                        Scale = new Vector2(0.4f),
                        Current = (float)starRating,
                    };

                case "SR":
                    return new EzDisplaySR(null, StarRatingDisplaySize.Small, animated: false)
                    {
                        Current = { Value = starRating },
                    };

                case "PP":
                    return new EzDisplayPP(StarRatingDisplaySize.Small)
                    {
                        Current = { Value = SAMPLE_PP },
                    };

                case "KPS":
                {
                    var kps = new EzDisplayKps();
                    kps.SetKpsMetrics(SAMPLE_AVG_KPS, SAMPLE_MAX_KPS);
                    return kps;
                }

                case "Tags":
                {
                    var tag = new EzDisplayTag
                    {
                        Alpha = 0.9f,
                    };
                    tag.SetSkillTags(createSampleSkillTags());

                    // EzDisplayTag 自带 RelativeSizeAxes = Axes.X 与 AutoSizeAxes = Axes.Y，必须外包定宽容器。
                    return new Container
                    {
                        Width = TAGS_PREVIEW_WIDTH,
                        AutoSizeAxes = Axes.Y,
                        Child = tag,
                    };
                }

                default:
                    return new OsuSpriteText
                    {
                        Text = componentType,
                        Font = OsuFont.Default.With(size: 14f, weight: FontWeight.SemiBold),
                        Colour = Color4.White,
                    };
            }
        }

        private static BeatmapSetInfo createSampleBeatmapSet(RulesetInfo? sourceRuleset)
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
                ("ANOTHER", SAMPLE_STAR_RATING),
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

        private static EzChartDanVerdict createSampleChartDan() => new EzChartDanVerdict
        {
            DominantAxis = EzMinaSkillAxis.Stream,
            Label = "7++",
            KeyCount = 4,
            Side = EzDanSide.Rc,
            OverallMsd = 20.5,
            RawDan = 7.8,
        };

        private static EzSkillTag[] createSampleSkillTags() =>
        [
            new EzSkillTag("stream", new EzSkillChip("STREAM", "#4f8df5"), 20.5, 1.0),
            new EzSkillTag("tech", new EzSkillChip("TECH", "#9b6be8"), 16.2, 0.79),
        ];
    }
}
