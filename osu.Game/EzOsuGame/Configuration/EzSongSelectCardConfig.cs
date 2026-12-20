// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Textures;
using osu.Framework.Platform;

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
    /// 选歌卡片标准 9 宫格锚点/原点枚举（避免直接暴露 <see cref="Anchor"/> 的标志位与 Custom）。
    /// </summary>
    public enum EzCardAnchor
    {
        TopLeft,
        TopCentre,
        TopRight,
        CentreLeft,
        Centre,
        CentreRight,
        BottomLeft,
        BottomCentre,
        BottomRight,
    }

    /// <summary>
    /// 选歌卡片三种独立类型。
    /// </summary>
    public enum EzSongSelectCardType
    {
        GroupedSet,
        GroupedDifficulty,
        FlatStandalone,
    }

    /// <summary>
    /// 选歌列表「谱面布局」参数：三类卡片高度 + 5 组间距 + Grouped/Flat X 轴偏移公式。
    /// </summary>
    public sealed class EzSongSelectLayoutConfig
    {
        public float SetCardHeight { get; set; } = EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_SET;
        public float DifficultyCardHeight { get; set; } = EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_DIFFICULTY;
        public float SingleCardHeight { get; set; } = EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_STANDALONE;
        public float SelectedAnimationOffset { get; set; }

        public float SpacingSetToSet { get; set; } = 4f;
        public float SpacingSetToDifficulty { get; set; } = 4f;
        public float SpacingDifficultyToDifficulty { get; set; } = 2f;
        public float SpacingDifficultyToSet { get; set; } = 4f;
        public float SpacingSingleToSingle { get; set; } = 4f;

        public EzSongSelectCardXOffsetMode GroupedXOffsetMode { get; set; } = EzSongSelectCardXOffsetMode.Default;
        public float GroupedXOffsetBase { get; set; }
        public float GroupedXOffsetFactor { get; set; } = 1f;
        public EzSongSelectCardXOffsetMode GroupedDifficultyXOffsetMode { get; set; } = EzSongSelectCardXOffsetMode.Default;
        public float GroupedDifficultyXOffsetBase { get; set; }
        public float GroupedDifficultyXOffsetFactor { get; set; } = 1f;
        public float GroupedDifficultySelectedAnimationOffset { get; set; }

        public EzSongSelectCardXOffsetMode FlatXOffsetMode { get; set; } = EzSongSelectCardXOffsetMode.Default;
        public float FlatXOffsetBase { get; set; }
        public float FlatXOffsetFactor { get; set; } = 1f;

        public void Normalize()
        {
            SetCardHeight = EzSongSelectCardConfig.ClampFinite(SetCardHeight, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_SET);
            DifficultyCardHeight = EzSongSelectCardConfig.ClampFinite(DifficultyCardHeight, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_DIFFICULTY);
            SingleCardHeight = EzSongSelectCardConfig.ClampFinite(SingleCardHeight, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_STANDALONE);
            SelectedAnimationOffset = EzSongSelectCardConfig.ClampFinite(SelectedAnimationOffset, -1000f, 1000f, 0f);

            SpacingSetToSet = EzSongSelectCardConfig.ClampFinite(SpacingSetToSet, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingSetToDifficulty = EzSongSelectCardConfig.ClampFinite(SpacingSetToDifficulty, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingDifficultyToDifficulty = EzSongSelectCardConfig.ClampFinite(SpacingDifficultyToDifficulty, 0f, EzSongSelectCardConfig.MAX_SPACING, 2f);
            SpacingDifficultyToSet = EzSongSelectCardConfig.ClampFinite(SpacingDifficultyToSet, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingSingleToSingle = EzSongSelectCardConfig.ClampFinite(SpacingSingleToSingle, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);

            if (!Enum.IsDefined(GroupedXOffsetMode))
                GroupedXOffsetMode = EzSongSelectCardXOffsetMode.Default;

            GroupedXOffsetBase = EzSongSelectCardConfig.ClampFinite(GroupedXOffsetBase, -1000f, 1000f, 0f);
            GroupedXOffsetFactor = EzSongSelectCardConfig.ClampFinite(GroupedXOffsetFactor, -100f, 100f, 1f);

            if (!Enum.IsDefined(GroupedDifficultyXOffsetMode))
                GroupedDifficultyXOffsetMode = EzSongSelectCardXOffsetMode.Default;

            GroupedDifficultyXOffsetBase = EzSongSelectCardConfig.ClampFinite(GroupedDifficultyXOffsetBase, -1000f, 1000f, 0f);
            GroupedDifficultyXOffsetFactor = EzSongSelectCardConfig.ClampFinite(GroupedDifficultyXOffsetFactor, -100f, 100f, 1f);
            GroupedDifficultySelectedAnimationOffset = EzSongSelectCardConfig.ClampFinite(GroupedDifficultySelectedAnimationOffset, -1000f, 1000f, 0f);

            if (!Enum.IsDefined(FlatXOffsetMode))
                FlatXOffsetMode = EzSongSelectCardXOffsetMode.Default;

            FlatXOffsetBase = EzSongSelectCardConfig.ClampFinite(FlatXOffsetBase, -1000f, 1000f, 0f);
            FlatXOffsetFactor = EzSongSelectCardConfig.ClampFinite(FlatXOffsetFactor, -100f, 100f, 1f);
        }

        public EzSongSelectLayoutConfig Clone() => new EzSongSelectLayoutConfig
        {
            SetCardHeight = SetCardHeight,
            DifficultyCardHeight = DifficultyCardHeight,
            SingleCardHeight = SingleCardHeight,
            SelectedAnimationOffset = SelectedAnimationOffset,
            SpacingSetToSet = SpacingSetToSet,
            SpacingSetToDifficulty = SpacingSetToDifficulty,
            SpacingDifficultyToDifficulty = SpacingDifficultyToDifficulty,
            SpacingDifficultyToSet = SpacingDifficultyToSet,
            SpacingSingleToSingle = SpacingSingleToSingle,
            GroupedXOffsetMode = GroupedXOffsetMode,
            GroupedXOffsetBase = GroupedXOffsetBase,
            GroupedXOffsetFactor = GroupedXOffsetFactor,
            GroupedDifficultyXOffsetMode = GroupedDifficultyXOffsetMode,
            GroupedDifficultyXOffsetBase = GroupedDifficultyXOffsetBase,
            GroupedDifficultyXOffsetFactor = GroupedDifficultyXOffsetFactor,
            GroupedDifficultySelectedAnimationOffset = GroupedDifficultySelectedAnimationOffset,
            FlatXOffsetMode = FlatXOffsetMode,
            FlatXOffsetBase = FlatXOffsetBase,
            FlatXOffsetFactor = FlatXOffsetFactor,
        };
    }

    /// <summary>
    /// 选歌列表「谱面布局」全局配置与 9 宫格锚点/数值校验工具。
    /// 卡片组件本身由 3 份独立 <c>EzLayoutFiles</c> JSON（<c>SongSelectCardSet.json</c> /
    /// <c>SongSelectCardDifficulty.json</c> / <c>SongSelectCardStandalone.json</c>）管理，不在此重复存储。
    /// </summary>
    public sealed class EzSongSelectCardConfig
    {
        public const string FILENAME = "SongSelectCardConfig.json";

        public const float MIN_CARD_HEIGHT = 24f;
        public const float MAX_CARD_HEIGHT = 400f;
        public const float DEFAULT_CARD_HEIGHT_SET = 80f;
        public const float DEFAULT_CARD_HEIGHT_DIFFICULTY = 60f;
        public const float DEFAULT_CARD_HEIGHT_STANDALONE = 80f;
        public const float MAX_CORNER_RADIUS = 100f;
        public const float MAX_SPACING = 100f;
        public const float MAX_LAMP_STRIP_WIDTH = 80f;

        private static readonly JsonSerializerOptions serializer_options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() },
        };

        /// <summary>
        /// 谱面列表 5 组间距与 Grouped/Flat X 轴偏移公式配置。
        /// </summary>
        public EzSongSelectLayoutConfig Layout { get; set; } = new EzSongSelectLayoutConfig();

        /// <summary>
        /// 将标准 9 宫格 <see cref="EzCardAnchor"/> 转换为框架 <see cref="Anchor"/>。
        /// </summary>
        public static Anchor ToFrameworkAnchor(EzCardAnchor anchor) => anchor switch
        {
            EzCardAnchor.TopLeft => Anchor.TopLeft,
            EzCardAnchor.TopCentre => Anchor.TopCentre,
            EzCardAnchor.TopRight => Anchor.TopRight,
            EzCardAnchor.CentreLeft => Anchor.CentreLeft,
            EzCardAnchor.Centre => Anchor.Centre,
            EzCardAnchor.CentreRight => Anchor.CentreRight,
            EzCardAnchor.BottomLeft => Anchor.BottomLeft,
            EzCardAnchor.BottomCentre => Anchor.BottomCentre,
            EzCardAnchor.BottomRight => Anchor.BottomRight,
            _ => Anchor.TopLeft,
        };

        /// <summary>
        /// 将框架 <see cref="Anchor"/> 映射为标准 9 宫格 <see cref="EzCardAnchor"/>；标志位或 Custom 回退 <see cref="EzCardAnchor.TopLeft"/>。
        /// </summary>
        public static EzCardAnchor FromFrameworkAnchor(Anchor anchor) => anchor switch
        {
            Anchor.TopLeft => EzCardAnchor.TopLeft,
            Anchor.TopCentre => EzCardAnchor.TopCentre,
            Anchor.TopRight => EzCardAnchor.TopRight,
            Anchor.CentreLeft => EzCardAnchor.CentreLeft,
            Anchor.Centre => EzCardAnchor.Centre,
            Anchor.CentreRight => EzCardAnchor.CentreRight,
            Anchor.BottomLeft => EzCardAnchor.BottomLeft,
            Anchor.BottomCentre => EzCardAnchor.BottomCentre,
            Anchor.BottomRight => EzCardAnchor.BottomRight,
            _ => EzCardAnchor.TopLeft,
        };

        /// <summary>
        /// 规范化 <see cref="EzCardAnchor"/>；非法值安全回退 <see cref="EzCardAnchor.TopLeft"/>。
        /// </summary>
        public static EzCardAnchor NormalizeCardAnchor(EzCardAnchor anchor) =>
            Enum.IsDefined(anchor) ? anchor : EzCardAnchor.TopLeft;

        public void Normalize()
        {
            Layout ??= new EzSongSelectLayoutConfig();
            Layout.Normalize();
        }

        public EzSongSelectCardConfig Clone() => new EzSongSelectCardConfig
        {
            Layout = Layout.Clone(),
        };

        public string Serialize()
        {
            var normalized = Clone();
            normalized.Normalize();
            return JsonSerializer.Serialize(normalized, serializer_options);
        }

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
    }

    /// <summary>
    /// 卡片自定义底图 PNG 的路径扫描与安全加载工具（严格限制在 <c>EzResources/SongSelect</c> 目录内）。
    /// </summary>
    public static class EzSongSelectCardPathHelper
    {
        public static string NormalizeRelativeSubPath(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            return raw.Trim().Replace('\\', '/').TrimStart('/');
        }

        public static IReadOnlyList<string> ListAvailableBackgrounds(Storage? storage)
        {
            var results = new List<string>();

            if (storage == null)
                return results;

            try
            {
                string rootPath = storage.GetFullPath(EzModifyPath.SONG_SELECT_PATH);

                if (!Directory.Exists(rootPath))
                    return results;

                foreach (string file in Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories))
                {
                    if (!Path.GetExtension(file).Equals(".png", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string relative = Path.GetRelativePath(rootPath, file).Replace('\\', '/');
                    if (!string.IsNullOrWhiteSpace(relative))
                        results.Add(relative);
                }

                results.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return Array.Empty<string>();
            }

            return results;
        }

        /// <summary>
        /// 将相对 <c>EzResources/SongSelect</c> 的子路径安全拼接为存储相对路径；
        /// 拒绝绝对路径、空值、旧固定前缀以及任何 <c>..</c> 路径穿越。
        /// </summary>
        public static string? ResolveSafeBackgroundRelativePath(Storage? storage, string? relativeSubPath)
        {
            if (storage == null || string.IsNullOrWhiteSpace(relativeSubPath))
                return null;

            string trimmed = relativeSubPath.Trim();

            if (Path.IsPathRooted(trimmed) || trimmed.Contains(':'))
                return null;

            string normalized = trimmed.Replace('\\', '/');

            if (normalized.StartsWith('/'))
                return null;

            string prefixWithSlash = $"{EzModifyPath.SONG_SELECT_PATH}/";
            if (normalized.StartsWith(prefixWithSlash, StringComparison.OrdinalIgnoreCase))
                return null;

            string[] segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
                return null;

            foreach (string segment in segments)
            {
                if (segment is "." or "..")
                    return null;
            }

            string cleanSubPath = string.Join('/', segments);

            try
            {
                string rootFull = Path.GetFullPath(storage.GetFullPath(EzModifyPath.SONG_SELECT_PATH));
                string rootWithSep = rootFull.EndsWith(Path.DirectorySeparatorChar)
                    ? rootFull
                    : rootFull + Path.DirectorySeparatorChar;

                string candidateFull = Path.GetFullPath(Path.Combine(rootFull, cleanSubPath.Replace('/', Path.DirectorySeparatorChar)));

                if (!candidateFull.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                    return null;

                return $"{EzModifyPath.SONG_SELECT_PATH}/{cleanSubPath}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }
        }

        public static Texture? LoadTexture(string? relativeSubPath, Storage? storage, IRenderer? renderer)
        {
            if (storage == null || renderer == null)
                return null;

            string? safeStoragePath = ResolveSafeBackgroundRelativePath(storage, relativeSubPath);
            if (safeStoragePath == null)
                return null;

            try
            {
                if (!storage.Exists(safeStoragePath))
                    return null;

                using var stream = storage.GetStream(safeStoragePath);
                if (stream == null)
                    return null;

                var upload = new TextureUpload(stream);

                try
                {
                    var texture = renderer.CreateTexture(upload.Width, upload.Height);
                    texture.SetData(upload);
                    return texture;
                }
                catch
                {
                    upload.Dispose();
                    throw;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// 选歌列表「谱面布局」全局 JSON 存取服务。
    /// </summary>
    public static class EzSongSelectCardConfigStorage
    {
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
