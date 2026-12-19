// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Platform;
using osu.Game.Graphics;
using osu.Game.Scoring;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Configuration
{
    /// <summary>
    /// 选歌卡片 X 轴偏移公式模式。
    /// </summary>
    public enum EzSongSelectCardXOffsetMode
    {
        Default,
        None,
        Linear,
        Parabolic,
    }

    /// <summary>
    /// 选歌卡片单个信息组件的布局配置。
    /// </summary>
    public sealed class EzSongSelectCardElementLayout
    {
        public bool Visible { get; set; } = true;
        public float X { get; set; }
        public float Y { get; set; }
        public float Size { get; set; } = 16f;
        public Anchor Anchor { get; set; } = Anchor.TopLeft;
        public Anchor Origin { get; set; } = Anchor.TopLeft;

        /// <summary>
        /// 仅星级数字组件使用：是否启用主题位图字形；为 <c>null</c> 时默认启用。
        /// </summary>
        public bool? UseThemeGlyphs { get; set; }

        /// <summary>
        /// 仅星级数字组件使用：指定主题名；为 <c>null</c> 或空白时跟随全局 <c>Ez2Setting.GameThemeName</c>。
        /// </summary>
        public string? ThemeName { get; set; }

        public EzSongSelectCardElementLayout()
        {
        }

        public EzSongSelectCardElementLayout(
            bool visible,
            float x,
            float y,
            float size,
            Anchor anchor = Anchor.TopLeft,
            Anchor origin = Anchor.TopLeft,
            bool? useThemeGlyphs = null,
            string? themeName = null)
        {
            Visible = visible;
            X = x;
            Y = y;
            Size = size;
            Anchor = anchor;
            Origin = origin;
            UseThemeGlyphs = useThemeGlyphs;
            ThemeName = themeName;
        }

        public void Normalize()
        {
            X = EzSongSelectCardConfig.ClampFinite(X, -2000f, 2000f, 0f);
            Y = EzSongSelectCardConfig.ClampFinite(Y, -2000f, 2000f, 0f);
            Size = EzSongSelectCardConfig.ClampFinite(Size, EzSongSelectCardConfig.MIN_ELEMENT_SIZE, EzSongSelectCardConfig.MAX_ELEMENT_SIZE, 16f);
            Anchor = EzSongSelectCardConfig.NormalizeAnchor(Anchor);
            Origin = EzSongSelectCardConfig.NormalizeAnchor(Origin);
            ThemeName = string.IsNullOrWhiteSpace(ThemeName) ? null : ThemeName.Trim();
        }

        public EzSongSelectCardElementLayout Clone() => new EzSongSelectCardElementLayout(Visible, X, Y, Size, Anchor, Origin, UseThemeGlyphs, ThemeName);
    }

    /// <summary>
    /// 选歌卡片视觉样式与几何尺寸配置。
    /// </summary>
    public sealed class EzSongSelectCardStyle
    {
        public const string DEFAULT_BACKGROUND_COLOUR = "#22222A";
        public const string DEFAULT_TINT_COLOUR = "#FFFFFF";

        public float BackgroundOffsetX { get; set; }
        public float BackgroundScaleX { get; set; } = 1f;
        public float CoverOffsetX { get; set; }
        public float CoverScaleX { get; set; } = 1f;
        public string CustomBackgroundPath { get; set; } = string.Empty;
        public string BackgroundColour { get; set; } = DEFAULT_BACKGROUND_COLOUR;
        public string TintColour { get; set; } = DEFAULT_TINT_COLOUR;

        public float SetCardHeight { get; set; } = 80f;
        public float DifficultyCardHeight { get; set; } = 60f;
        public float SingleCardHeight { get; set; } = 80f;
        public float CornerRadius { get; set; } = 10f;

        public float SpacingSetToSet { get; set; } = 4f;
        public float SpacingSetToDifficulty { get; set; } = 4f;
        public float SpacingDifficultyToDifficulty { get; set; } = 2f;
        public float SpacingDifficultyToSet { get; set; } = 4f;
        public float SpacingSingleToSingle { get; set; } = 4f;

        public EzSongSelectCardXOffsetMode XOffsetMode { get; set; } = EzSongSelectCardXOffsetMode.Default;
        public float XOffsetBase { get; set; }
        public float XOffsetFactor { get; set; } = 1f;

        public float LampStripWidth { get; set; } = 6f;

        public void Normalize()
        {
            BackgroundOffsetX = EzSongSelectCardConfig.ClampFinite(BackgroundOffsetX, -2000f, 2000f, 0f);
            BackgroundScaleX = EzSongSelectCardConfig.ClampFinite(BackgroundScaleX, 0.1f, 5f, 1f);
            CoverOffsetX = EzSongSelectCardConfig.ClampFinite(CoverOffsetX, -2000f, 2000f, 0f);
            CoverScaleX = EzSongSelectCardConfig.ClampFinite(CoverScaleX, 0.1f, 5f, 1f);

            CustomBackgroundPath ??= string.Empty;
            BackgroundColour = EzSongSelectCardConfig.NormalizeHexColour(BackgroundColour, DEFAULT_BACKGROUND_COLOUR);
            TintColour = EzSongSelectCardConfig.NormalizeHexColour(TintColour, DEFAULT_TINT_COLOUR);

            SetCardHeight = EzSongSelectCardConfig.ClampFinite(SetCardHeight, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, 80f);
            DifficultyCardHeight = EzSongSelectCardConfig.ClampFinite(DifficultyCardHeight, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, 60f);
            SingleCardHeight = EzSongSelectCardConfig.ClampFinite(SingleCardHeight, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, 80f);
            CornerRadius = EzSongSelectCardConfig.ClampFinite(CornerRadius, 0f, EzSongSelectCardConfig.MAX_CORNER_RADIUS, 10f);

            SpacingSetToSet = EzSongSelectCardConfig.ClampFinite(SpacingSetToSet, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingSetToDifficulty = EzSongSelectCardConfig.ClampFinite(SpacingSetToDifficulty, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingDifficultyToDifficulty = EzSongSelectCardConfig.ClampFinite(SpacingDifficultyToDifficulty, 0f, EzSongSelectCardConfig.MAX_SPACING, 2f);
            SpacingDifficultyToSet = EzSongSelectCardConfig.ClampFinite(SpacingDifficultyToSet, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingSingleToSingle = EzSongSelectCardConfig.ClampFinite(SpacingSingleToSingle, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);

            if (!Enum.IsDefined(XOffsetMode))
                XOffsetMode = EzSongSelectCardXOffsetMode.Default;

            XOffsetBase = EzSongSelectCardConfig.ClampFinite(XOffsetBase, -1000f, 1000f, 0f);
            XOffsetFactor = EzSongSelectCardConfig.ClampFinite(XOffsetFactor, -100f, 100f, 1f);
            LampStripWidth = EzSongSelectCardConfig.ClampFinite(LampStripWidth, 0f, EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH, 6f);
        }

        public EzSongSelectCardStyle Clone() => new EzSongSelectCardStyle
        {
            BackgroundOffsetX = BackgroundOffsetX,
            BackgroundScaleX = BackgroundScaleX,
            CoverOffsetX = CoverOffsetX,
            CoverScaleX = CoverScaleX,
            CustomBackgroundPath = CustomBackgroundPath,
            BackgroundColour = BackgroundColour,
            TintColour = TintColour,
            SetCardHeight = SetCardHeight,
            DifficultyCardHeight = DifficultyCardHeight,
            SingleCardHeight = SingleCardHeight,
            CornerRadius = CornerRadius,
            SpacingSetToSet = SpacingSetToSet,
            SpacingSetToDifficulty = SpacingSetToDifficulty,
            SpacingDifficultyToDifficulty = SpacingDifficultyToDifficulty,
            SpacingDifficultyToSet = SpacingDifficultyToSet,
            SpacingSingleToSingle = SpacingSingleToSingle,
            XOffsetMode = XOffsetMode,
            XOffsetBase = XOffsetBase,
            XOffsetFactor = XOffsetFactor,
            LampStripWidth = LampStripWidth,
        };
    }

    /// <summary>
    /// 单一展示形式（分组展开形式或不展开形式）下的组件布局与卡片样式。
    /// </summary>
    public sealed class EzSongSelectCardModeConfig
    {
        public EzSongSelectCardStyle Style { get; set; } = new EzSongSelectCardStyle();

        public Dictionary<string, EzSongSelectCardElementLayout> Elements { get; set; } = CreateDefaultElements();

        public static Dictionary<string, EzSongSelectCardElementLayout> CreateDefaultElements() =>
            new Dictionary<string, EzSongSelectCardElementLayout>(StringComparer.Ordinal)
            {
                ["Title"] = new EzSongSelectCardElementLayout(true, 16f, 8f, 20f, Anchor.TopLeft, Anchor.TopLeft),
                ["Artist"] = new EzSongSelectCardElementLayout(true, 16f, 32f, 14f, Anchor.TopLeft, Anchor.TopLeft),
                ["Status"] = new EzSongSelectCardElementLayout(true, 16f, -8f, 11f, Anchor.BottomLeft, Anchor.BottomLeft),
                ["Spread"] = new EzSongSelectCardElementLayout(true, -16f, -8f, 12f, Anchor.BottomRight, Anchor.BottomRight),
                ["LocalRank"] = new EzSongSelectCardElementLayout(true, 12f, 0f, 24f, Anchor.CentreLeft, Anchor.CentreLeft),
                ["Dan"] = new EzSongSelectCardElementLayout(true, 48f, 6f, 20f, Anchor.TopLeft, Anchor.TopLeft),
                ["Difficulty"] = new EzSongSelectCardElementLayout(true, 84f, 8f, 16f, Anchor.TopLeft, Anchor.TopLeft),
                ["Creator"] = new EzSongSelectCardElementLayout(true, 84f, -8f, 12f, Anchor.BottomLeft, Anchor.BottomLeft),
                ["KeyMode"] = new EzSongSelectCardElementLayout(true, -120f, -8f, 12f, Anchor.BottomRight, Anchor.BottomRight),
                ["StarRating"] = new EzSongSelectCardElementLayout(true, -16f, 0f, 16f, Anchor.CentreRight, Anchor.CentreRight, useThemeGlyphs: true, themeName: null),
                ["Bpm"] = new EzSongSelectCardElementLayout(false, -16f, 8f, 12f, Anchor.TopRight, Anchor.TopRight),
                ["Length"] = new EzSongSelectCardElementLayout(false, -16f, -8f, 12f, Anchor.BottomRight, Anchor.BottomRight),
                ["StarCounter"] = new EzSongSelectCardElementLayout(false, -16f, -26f, 14f, Anchor.BottomRight, Anchor.BottomRight),
                ["SR"] = new EzSongSelectCardElementLayout(false, -96f, 8f, 14f, Anchor.TopRight, Anchor.TopRight),
                ["PP"] = new EzSongSelectCardElementLayout(false, -160f, 8f, 14f, Anchor.TopRight, Anchor.TopRight),
                ["KPS"] = new EzSongSelectCardElementLayout(false, -224f, 8f, 14f, Anchor.TopRight, Anchor.TopRight),
                ["Tags"] = new EzSongSelectCardElementLayout(false, 200f, -8f, 12f, Anchor.BottomLeft, Anchor.BottomLeft),
            };

        public void Normalize()
        {
            Style ??= new EzSongSelectCardStyle();
            Style.Normalize();

            var defaults = CreateDefaultElements();

            if (Elements == null)
            {
                Elements = defaults;
                return;
            }

            foreach (var (key, defaultLayout) in defaults)
            {
                if (!Elements.TryGetValue(key, out EzSongSelectCardElementLayout? layout) || layout == null)
                {
                    Elements[key] = defaultLayout;
                }
                else
                {
                    layout.Normalize();
                }
            }

            foreach (var key in new List<string>(Elements.Keys))
            {
                if (Elements[key] == null)
                    Elements.Remove(key);
                else if (!defaults.ContainsKey(key))
                    Elements[key].Normalize();
            }
        }

        public EzSongSelectCardModeConfig Clone()
        {
            var elements = new Dictionary<string, EzSongSelectCardElementLayout>(Elements.Count, StringComparer.Ordinal);

            foreach (var (key, value) in Elements)
                elements[key] = value.Clone();

            return new EzSongSelectCardModeConfig
            {
                Style = Style.Clone(),
                Elements = elements,
            };
        }
    }

    /// <summary>
    /// Song Select 自定义卡片与成绩点灯全局配置模型（独立于 per-skin EzSkin.json）。
    /// </summary>
    public sealed class EzSongSelectCardConfig
    {
        public const string FILENAME = "SongSelectCardConfig.json";

        public const float MIN_CARD_HEIGHT = 24f;
        public const float MAX_CARD_HEIGHT = 400f;
        public const float MAX_CORNER_RADIUS = 100f;
        public const float MAX_SPACING = 100f;
        public const float MAX_LAMP_STRIP_WIDTH = 80f;
        public const float MIN_ELEMENT_SIZE = 1f;
        public const float MAX_ELEMENT_SIZE = 200f;

        /// <summary>
        /// 九键成绩灯色表键顺序：<c>F/D/C/B/A/S/SH/X/XH</c>。
        /// </summary>
        public static readonly string[] RANK_LAMP_KEYS =
        {
            "F", "D", "C", "B", "A", "S", "SH", "X", "XH",
        };

        private static readonly ScoreRank[] rank_lamp_ranks =
        {
            ScoreRank.F,
            ScoreRank.D,
            ScoreRank.C,
            ScoreRank.B,
            ScoreRank.A,
            ScoreRank.S,
            ScoreRank.SH,
            ScoreRank.X,
            ScoreRank.XH,
        };

        private static readonly JsonSerializerOptions serializer_options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() },
        };

        /// <summary>
        /// 分组展开形式配置。
        /// </summary>
        public EzSongSelectCardModeConfig Grouped { get; set; } = new EzSongSelectCardModeConfig();

        /// <summary>
        /// 不展开形式配置。
        /// </summary>
        public EzSongSelectCardModeConfig Flat { get; set; } = new EzSongSelectCardModeConfig();

        /// <summary>
        /// 九键独立灯色表（键为 F/D/C/B/A/S/SH/X/XH，值为 #RRGGBB 或 #RRGGBBAA）。
        /// XH/X、SH/S 默认同色但各自独立成键。
        /// </summary>
        public Dictionary<string, string> RankLampColours { get; set; } = CreateDefaultRankLampColours();

        /// <summary>
        /// 是否按原始星级值对星级数字动态染色。
        /// </summary>
        public bool UseDynamicStarRatingColour { get; set; } = true;

        /// <summary>
        /// 创建与 <see cref="OsuColour.ForRank(ScoreRank)"/> 对齐的默认九键灯色表。
        /// </summary>
        public static Dictionary<string, string> CreateDefaultRankLampColours()
        {
            var dict = new Dictionary<string, string>(rank_lamp_ranks.Length, StringComparer.Ordinal);

            foreach (ScoreRank rank in rank_lamp_ranks)
                dict[GetRankKey(rank)] = formatRgbHex(OsuColour.ForRank(rank));

            return dict;
        }

        /// <summary>
        /// 获取指定评级对应的灯色键名。
        /// </summary>
        public static string GetRankKey(ScoreRank rank) => rank switch
        {
            ScoreRank.XH => "XH",
            ScoreRank.X => "X",
            ScoreRank.SH => "SH",
            ScoreRank.S => "S",
            ScoreRank.A => "A",
            ScoreRank.B => "B",
            ScoreRank.C => "C",
            ScoreRank.D => "D",
            _ => "F",
        };

        /// <summary>
        /// 解析指定评级对应的当前灯色；无效或缺失时回退至 <see cref="OsuColour.ForRank(ScoreRank)"/>。
        /// </summary>
        public Color4 GetRankLampColour(ScoreRank rank)
        {
            string key = GetRankKey(rank);

            if (RankLampColours != null && RankLampColours.TryGetValue(key, out string? hex) && tryParseHexColour(hex, out Color4 parsed))
                return parsed;

            return OsuColour.ForRank(rank);
        }

        /// <summary>
        /// 补齐缺字段并夹紧全部数值区间，确保不会出现 0/负高度或无效色值。
        /// </summary>
        public void Normalize()
        {
            Grouped ??= new EzSongSelectCardModeConfig();
            Grouped.Normalize();

            Flat ??= new EzSongSelectCardModeConfig();
            Flat.Normalize();

            var defaultColours = CreateDefaultRankLampColours();

            if (RankLampColours == null)
            {
                RankLampColours = defaultColours;
                return;
            }

            var normalized = new Dictionary<string, string>(RANK_LAMP_KEYS.Length, StringComparer.Ordinal);

            foreach (string key in RANK_LAMP_KEYS)
            {
                if (RankLampColours.TryGetValue(key, out string? raw) && tryParseHexColour(raw, out Color4 colour))
                    normalized[key] = formatHex(colour, hasAlpha: hasAlphaComponent(raw!));
                else
                    normalized[key] = defaultColours[key];
            }

            RankLampColours = normalized;
        }

        public EzSongSelectCardConfig Clone() => new EzSongSelectCardConfig
        {
            Grouped = Grouped.Clone(),
            Flat = Flat.Clone(),
            RankLampColours = new Dictionary<string, string>(RankLampColours, StringComparer.Ordinal),
            UseDynamicStarRatingColour = UseDynamicStarRatingColour,
        };

        public string Serialize()
        {
            var normalized = Clone();
            normalized.Normalize();
            return JsonSerializer.Serialize(normalized, serializer_options);
        }

        /// <summary>
        /// 解析 JSON 文本；空文本、损坏内容或异常结构均安全回退默认值，并自动执行字段补齐与夹紧。
        /// </summary>
        public static EzSongSelectCardConfig Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new EzSongSelectCardConfig();

            try
            {
                var config = JsonSerializer.Deserialize<EzSongSelectCardConfig>(json, serializer_options) ?? new EzSongSelectCardConfig();
                config.Normalize();
                return config;
            }
            catch (JsonException)
            {
                return new EzSongSelectCardConfig();
            }
        }

        internal static float ClampFinite(float value, float min, float max, float fallback)
        {
            if (!float.IsFinite(value))
                return fallback;

            return Math.Clamp(value, min, max);
        }

        internal static Anchor NormalizeAnchor(Anchor anchor)
        {
            if (!Enum.IsDefined(anchor) || anchor == Anchor.Custom)
                return Anchor.TopLeft;

            return anchor;
        }

        internal static string NormalizeHexColour(string? raw, string fallback)
        {
            if (tryParseHexColour(raw, out Color4 parsed))
                return formatHex(parsed, hasAlphaComponent(raw!));

            return fallback;
        }

        private static bool tryParseHexColour(string? raw, out Color4 colour)
        {
            colour = default;

            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string trimmed = raw.Trim();
            string hex = trimmed.StartsWith('#') ? trimmed[1..] : trimmed;

            if (hex.Length != 6 && hex.Length != 8)
                return false;

            try
            {
                colour = Color4Extensions.FromHex(trimmed);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static bool hasAlphaComponent(string raw)
        {
            string trimmed = raw.Trim();
            string hex = trimmed.StartsWith('#') ? trimmed[1..] : trimmed;
            return hex.Length == 8;
        }

        private static string formatRgbHex(Color4 colour)
        {
            byte r = (byte)Math.Clamp((int)Math.Round(colour.R * 255f), 0, 255);
            byte g = (byte)Math.Clamp((int)Math.Round(colour.G * 255f), 0, 255);
            byte b = (byte)Math.Clamp((int)Math.Round(colour.B * 255f), 0, 255);
            return $"#{r:X2}{g:X2}{b:X2}";
        }

        private static string formatHex(Color4 colour, bool hasAlpha)
        {
            if (!hasAlpha)
                return formatRgbHex(colour);

            byte a = (byte)Math.Clamp((int)Math.Round(colour.A * 255f), 0, 255);
            return $"{formatRgbHex(colour)}{a:X2}";
        }
    }

    /// <summary>
    /// Song Select 自定义卡片配置的全局用户目录 JSON 存取服务。
    /// </summary>
    public static class EzSongSelectCardConfigStorage
    {
        /// <summary>
        /// 配置成功写入磁盘后触发，参数为规范化后的配置副本。
        /// </summary>
        public static event Action<EzSongSelectCardConfig>? ConfigChanged;

        public static EzSongSelectCardConfig Load(Storage storage)
        {
            ArgumentNullException.ThrowIfNull(storage);

            try
            {
                if (!storage.Exists(EzSongSelectCardConfig.FILENAME))
                    return new EzSongSelectCardConfig();

                using var stream = storage.GetStream(EzSongSelectCardConfig.FILENAME);

                if (stream == null)
                    return new EzSongSelectCardConfig();

                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                return EzSongSelectCardConfig.Parse(reader.ReadToEnd());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return new EzSongSelectCardConfig();
            }
        }

        public static void Save(Storage storage, EzSongSelectCardConfig config)
        {
            ArgumentNullException.ThrowIfNull(storage);
            ArgumentNullException.ThrowIfNull(config);

            string json = config.Serialize();

            using var stream = storage.CreateFileSafely(EzSongSelectCardConfig.FILENAME);
            using var writer = new StreamWriter(stream, Encoding.UTF8);
            writer.Write(json);

            ConfigChanged?.Invoke(EzSongSelectCardConfig.Parse(json));
        }
    }
}
