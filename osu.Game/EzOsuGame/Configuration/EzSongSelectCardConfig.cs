// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// 选歌卡片三种独立配置类型。
    /// </summary>
    public enum EzSongSelectCardType
    {
        GroupedSet,
        GroupedDifficulty,
        FlatStandalone,
    }

    /// <summary>
    /// 自定义底图与谱面封面共用的统一图层变换配置。
    /// </summary>
    public sealed class EzCardLayerTransform
    {
        public bool Visible { get; set; } = true;
        public float X { get; set; }
        public float Y { get; set; }
        public float ScaleX { get; set; } = 1f;
        public float ScaleY { get; set; } = 1f;
        public float Rotation { get; set; }
        public EzCardAnchor Anchor { get; set; } = EzCardAnchor.CentreLeft;
        public EzCardAnchor Origin { get; set; } = EzCardAnchor.CentreLeft;

        public void Normalize()
        {
            X = EzSongSelectCardConfig.ClampFinite(X, -2000f, 2000f, 0f);
            Y = EzSongSelectCardConfig.ClampFinite(Y, -2000f, 2000f, 0f);
            ScaleX = EzSongSelectCardConfig.ClampScale(ScaleX);
            ScaleY = EzSongSelectCardConfig.ClampScale(ScaleY);
            Rotation = EzSongSelectCardConfig.NormalizeRotation(Rotation);
            Anchor = EzSongSelectCardConfig.NormalizeCardAnchor(Anchor);
            Origin = EzSongSelectCardConfig.NormalizeCardAnchor(Origin);
        }

        public EzCardLayerTransform Clone() => new EzCardLayerTransform
        {
            Visible = Visible,
            X = X,
            Y = Y,
            ScaleX = ScaleX,
            ScaleY = ScaleY,
            Rotation = Rotation,
            Anchor = Anchor,
            Origin = Origin,
        };
    }

    /// <summary>
    /// 选歌卡片单个多实例信息组件配置；列表顺序即为渲染 Z-order（后项在上）。
    /// </summary>
    public sealed class EzCardComponentInstance
    {
        public string Id { get; set; } = NewId();
        public string Type { get; set; } = "Title";
        public bool Visible { get; set; } = true;
        public float X { get; set; }
        public float Y { get; set; }
        public float ScaleX { get; set; } = 1f;
        public float ScaleY { get; set; } = 1f;
        public float Rotation { get; set; }
        public float Size { get; set; } = 16f;
        public EzCardAnchor Anchor { get; set; } = EzCardAnchor.TopLeft;
        public EzCardAnchor Origin { get; set; } = EzCardAnchor.TopLeft;

        /// <summary>
        /// 仅星级数字组件使用：是否启用主题位图字形；为 <c>null</c> 时默认启用。
        /// </summary>
        public bool? UseThemeGlyphs { get; set; }

        /// <summary>
        /// 仅星级数字组件使用：指定主题名；为 <c>null</c> 或空白时跟随全局 <c>Ez2Setting.GameThemeName</c>。
        /// </summary>
        public string? ThemeName { get; set; }

        public EzCardComponentInstance()
        {
        }

        public EzCardComponentInstance(
            string type,
            bool visible,
            float x,
            float y,
            float size,
            EzCardAnchor anchor = EzCardAnchor.TopLeft,
            EzCardAnchor origin = EzCardAnchor.TopLeft,
            float scaleX = 1f,
            float scaleY = 1f,
            float rotation = 0f,
            bool? useThemeGlyphs = null,
            string? themeName = null,
            string? id = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? NewId() : id.Trim();
            Type = string.IsNullOrWhiteSpace(type) ? "Title" : type.Trim();
            Visible = visible;
            X = x;
            Y = y;
            ScaleX = scaleX;
            ScaleY = scaleY;
            Rotation = rotation;
            Size = size;
            Anchor = anchor;
            Origin = origin;
            UseThemeGlyphs = useThemeGlyphs;
            ThemeName = themeName;
        }

        public static string NewId() => Guid.NewGuid().ToString("N")[..8];

        public void Normalize()
        {
            Id = string.IsNullOrWhiteSpace(Id) ? NewId() : Id.Trim();
            Type = string.IsNullOrWhiteSpace(Type) ? "Title" : Type.Trim();
            X = EzSongSelectCardConfig.ClampFinite(X, -2000f, 2000f, 0f);
            Y = EzSongSelectCardConfig.ClampFinite(Y, -2000f, 2000f, 0f);
            ScaleX = EzSongSelectCardConfig.ClampScale(ScaleX);
            ScaleY = EzSongSelectCardConfig.ClampScale(ScaleY);
            Rotation = EzSongSelectCardConfig.NormalizeRotation(Rotation);
            Size = EzSongSelectCardConfig.ClampFinite(Size, EzSongSelectCardConfig.MIN_ELEMENT_SIZE, EzSongSelectCardConfig.MAX_ELEMENT_SIZE, 16f);
            Anchor = EzSongSelectCardConfig.NormalizeCardAnchor(Anchor);
            Origin = EzSongSelectCardConfig.NormalizeCardAnchor(Origin);
            ThemeName = string.IsNullOrWhiteSpace(ThemeName) ? null : ThemeName.Trim();
        }

        public EzCardComponentInstance Clone() => new EzCardComponentInstance(
            Type,
            Visible,
            X,
            Y,
            Size,
            Anchor,
            Origin,
            ScaleX,
            ScaleY,
            Rotation,
            UseThemeGlyphs,
            ThemeName,
            Id);
    }

    /// <summary>
    /// 单一卡片类型（曲包卡 / 难度卡 / 独立卡）的完全独立配置。
    /// </summary>
    public sealed class EzSongSelectCardTypeConfig
    {
        public const string DEFAULT_BACKGROUND_COLOUR = "#22222A";
        public const string DEFAULT_TINT_COLOUR = "#FFFFFF";
        public const float DEFAULT_DIFFICULTY_TINT_OPACITY = 0.25f;

        public float Height { get; set; } = 80f;
        public float CornerRadius { get; set; } = 10f;
        public string BackgroundColour { get; set; } = DEFAULT_BACKGROUND_COLOUR;
        public string TintColour { get; set; } = DEFAULT_TINT_COLOUR;

        /// <summary>
        /// 是否启用与原版 <c>PanelBeatmap</c> 对齐的左侧难度渐变染色层。
        /// </summary>
        public bool DifficultyTintEnabled { get; set; }

        /// <summary>
        /// 难度渐变染色层起始透明度（0–1），向右渐隐至 0。
        /// </summary>
        public float DifficultyTintOpacity { get; set; } = DEFAULT_DIFFICULTY_TINT_OPACITY;

        /// <summary>
        /// 自定义底图相对 <c>EzResources/SongSelect</c> 的子路径（不含固定目录前缀）。
        /// </summary>
        public string CustomBackgroundPath { get; set; } = string.Empty;

        public float LampStripWidth { get; set; } = 6f;

        public EzCardLayerTransform Cover { get; set; } = new EzCardLayerTransform
        {
            Visible = true,
            Anchor = EzCardAnchor.CentreRight,
            Origin = EzCardAnchor.CentreRight,
        };

        public EzCardLayerTransform Background { get; set; } = new EzCardLayerTransform
        {
            Visible = true,
            Anchor = EzCardAnchor.CentreLeft,
            Origin = EzCardAnchor.CentreLeft,
        };

        public List<EzCardComponentInstance> Components { get; set; } = new List<EzCardComponentInstance>();

        public static EzSongSelectCardTypeConfig CreateDefault(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedSet => new EzSongSelectCardTypeConfig
            {
                Height = 80f,
                DifficultyTintEnabled = false,
                DifficultyTintOpacity = DEFAULT_DIFFICULTY_TINT_OPACITY,
                Cover = new EzCardLayerTransform
                {
                    Visible = true,
                    Anchor = EzCardAnchor.CentreRight,
                    Origin = EzCardAnchor.CentreRight,
                },
                Background = new EzCardLayerTransform
                {
                    Visible = true,
                    Anchor = EzCardAnchor.CentreLeft,
                    Origin = EzCardAnchor.CentreLeft,
                },
                Components = CreateDefaultComponents(EzSongSelectCardType.GroupedSet),
            },
            EzSongSelectCardType.GroupedDifficulty => new EzSongSelectCardTypeConfig
            {
                Height = 60f,
                DifficultyTintEnabled = true,
                DifficultyTintOpacity = DEFAULT_DIFFICULTY_TINT_OPACITY,
                Cover = new EzCardLayerTransform
                {
                    Visible = false,
                    Anchor = EzCardAnchor.CentreRight,
                    Origin = EzCardAnchor.CentreRight,
                },
                Background = new EzCardLayerTransform
                {
                    Visible = true,
                    Anchor = EzCardAnchor.CentreLeft,
                    Origin = EzCardAnchor.CentreLeft,
                },
                Components = CreateDefaultComponents(EzSongSelectCardType.GroupedDifficulty),
            },
            _ => new EzSongSelectCardTypeConfig
            {
                Height = 80f,
                DifficultyTintEnabled = false,
                DifficultyTintOpacity = DEFAULT_DIFFICULTY_TINT_OPACITY,
                Cover = new EzCardLayerTransform
                {
                    Visible = true,
                    Anchor = EzCardAnchor.CentreRight,
                    Origin = EzCardAnchor.CentreRight,
                },
                Background = new EzCardLayerTransform
                {
                    Visible = true,
                    Anchor = EzCardAnchor.CentreLeft,
                    Origin = EzCardAnchor.CentreLeft,
                },
                Components = CreateDefaultComponents(EzSongSelectCardType.FlatStandalone),
            },
        };

        public static List<EzCardComponentInstance> CreateDefaultComponents(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedSet => new List<EzCardComponentInstance>
            {
                new EzCardComponentInstance("Title", true, 16f, 8f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Artist", true, 16f, 32f, 14f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Status", true, 16f, -8f, 11f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                new EzCardComponentInstance("Spread", true, -16f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
            },
            EzSongSelectCardType.GroupedDifficulty => new List<EzCardComponentInstance>
            {
                new EzCardComponentInstance("LocalRank", true, 12f, 0f, 24f, EzCardAnchor.CentreLeft, EzCardAnchor.CentreLeft),
                new EzCardComponentInstance("Dan", true, 48f, 6f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Difficulty", true, 84f, 8f, 16f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Creator", true, 84f, -8f, 12f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                new EzCardComponentInstance("KeyMode", true, -120f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                new EzCardComponentInstance("StarRating", true, -16f, 0f, 16f, EzCardAnchor.CentreRight, EzCardAnchor.CentreRight, useThemeGlyphs: true, themeName: null),
                new EzCardComponentInstance("Bpm", false, -16f, 8f, 12f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("Length", false, -16f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                new EzCardComponentInstance("StarCounter", false, -16f, -26f, 14f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                new EzCardComponentInstance("SR", false, -96f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("PP", false, -160f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("KPS", false, -224f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("Tags", false, 200f, -8f, 12f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
            },
            _ => new List<EzCardComponentInstance>
            {
                new EzCardComponentInstance("Title", true, 16f, 8f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Artist", true, 16f, 32f, 14f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Status", true, 16f, -8f, 11f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                new EzCardComponentInstance("LocalRank", true, 12f, 0f, 24f, EzCardAnchor.CentreLeft, EzCardAnchor.CentreLeft),
                new EzCardComponentInstance("Dan", true, 48f, 6f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Difficulty", true, 84f, 8f, 16f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                new EzCardComponentInstance("Creator", true, 84f, -8f, 12f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                new EzCardComponentInstance("KeyMode", true, -120f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                new EzCardComponentInstance("StarRating", true, -16f, 0f, 16f, EzCardAnchor.CentreRight, EzCardAnchor.CentreRight, useThemeGlyphs: true, themeName: null),
                new EzCardComponentInstance("Bpm", false, -16f, 8f, 12f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("Length", false, -16f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                new EzCardComponentInstance("StarCounter", false, -16f, -26f, 14f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                new EzCardComponentInstance("SR", false, -96f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("PP", false, -160f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("KPS", false, -224f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                new EzCardComponentInstance("Tags", false, 200f, -8f, 12f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
            },
        };

        public static EzCardComponentInstance CreateComponentTemplate(string type, string? id = null)
        {
            var template = type switch
            {
                "Title" => new EzCardComponentInstance("Title", true, 16f, 8f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                "Artist" => new EzCardComponentInstance("Artist", true, 16f, 32f, 14f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                "Status" => new EzCardComponentInstance("Status", true, 16f, -8f, 11f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                "Spread" => new EzCardComponentInstance("Spread", true, -16f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                "LocalRank" => new EzCardComponentInstance("LocalRank", true, 12f, 0f, 24f, EzCardAnchor.CentreLeft, EzCardAnchor.CentreLeft),
                "Dan" => new EzCardComponentInstance("Dan", true, 48f, 6f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                "Difficulty" => new EzCardComponentInstance("Difficulty", true, 84f, 8f, 16f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
                "Creator" => new EzCardComponentInstance("Creator", true, 84f, -8f, 12f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                "KeyMode" => new EzCardComponentInstance("KeyMode", true, -120f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                "StarRating" => new EzCardComponentInstance("StarRating", true, -16f, 0f, 16f, EzCardAnchor.CentreRight, EzCardAnchor.CentreRight, useThemeGlyphs: true, themeName: null),
                "Bpm" => new EzCardComponentInstance("Bpm", true, -16f, 8f, 12f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                "Length" => new EzCardComponentInstance("Length", true, -16f, -8f, 12f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                "StarCounter" => new EzCardComponentInstance("StarCounter", true, -16f, -26f, 14f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight),
                "SR" => new EzCardComponentInstance("SR", true, -96f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                "PP" => new EzCardComponentInstance("PP", true, -160f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                "KPS" => new EzCardComponentInstance("KPS", true, -224f, 8f, 14f, EzCardAnchor.TopRight, EzCardAnchor.TopRight),
                "Tags" => new EzCardComponentInstance("Tags", true, 200f, -8f, 12f, EzCardAnchor.BottomLeft, EzCardAnchor.BottomLeft),
                _ => new EzCardComponentInstance(type, true, 16f, 16f, 16f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft),
            };

            if (!string.IsNullOrWhiteSpace(id))
                template.Id = id.Trim();

            return template;
        }

        public void Normalize(EzSongSelectCardType type)
        {
            float defaultHeight = type == EzSongSelectCardType.GroupedDifficulty ? 60f : 80f;
            Height = EzSongSelectCardConfig.ClampFinite(Height, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT, defaultHeight);
            CornerRadius = EzSongSelectCardConfig.ClampFinite(CornerRadius, 0f, EzSongSelectCardConfig.MAX_CORNER_RADIUS, 10f);
            BackgroundColour = EzSongSelectCardConfig.NormalizeHexColour(BackgroundColour, DEFAULT_BACKGROUND_COLOUR);
            TintColour = EzSongSelectCardConfig.NormalizeHexColour(TintColour, DEFAULT_TINT_COLOUR);
            DifficultyTintOpacity = EzSongSelectCardConfig.ClampFinite(DifficultyTintOpacity, 0f, 1f, DEFAULT_DIFFICULTY_TINT_OPACITY);
            CustomBackgroundPath = EzSongSelectCardConfig.NormalizeBackgroundRelativePath(CustomBackgroundPath);
            LampStripWidth = EzSongSelectCardConfig.ClampFinite(LampStripWidth, 0f, EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH, 6f);

            Cover ??= new EzCardLayerTransform
            {
                Visible = type != EzSongSelectCardType.GroupedDifficulty,
                Anchor = EzCardAnchor.CentreRight,
                Origin = EzCardAnchor.CentreRight,
            };
            Cover.Normalize();

            Background ??= new EzCardLayerTransform
            {
                Visible = true,
                Anchor = EzCardAnchor.CentreLeft,
                Origin = EzCardAnchor.CentreLeft,
            };
            Background.Normalize();

            if (Components == null)
            {
                Components = CreateDefaultComponents(type);
                return;
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var cleaned = new List<EzCardComponentInstance>(Components.Count);

            foreach (var component in Components)
            {
                if (component == null)
                    continue;

                component.Normalize();

                while (!seenIds.Add(component.Id))
                    component.Id = EzCardComponentInstance.NewId();

                cleaned.Add(component);
            }

            Components = cleaned;
        }

        public EzSongSelectCardTypeConfig Clone() => new EzSongSelectCardTypeConfig
        {
            Height = Height,
            CornerRadius = CornerRadius,
            BackgroundColour = BackgroundColour,
            TintColour = TintColour,
            DifficultyTintEnabled = DifficultyTintEnabled,
            DifficultyTintOpacity = DifficultyTintOpacity,
            CustomBackgroundPath = CustomBackgroundPath,
            LampStripWidth = LampStripWidth,
            Cover = Cover.Clone(),
            Background = Background.Clone(),
            Components = Components.Select(c => c.Clone()).ToList(),
        };
    }

    /// <summary>
    /// 选歌列表「谱面布局」参数：5 组间距 + Grouped/Flat X 轴偏移公式。
    /// </summary>
    public sealed class EzSongSelectLayoutConfig
    {
        public float SpacingSetToSet { get; set; } = 4f;
        public float SpacingSetToDifficulty { get; set; } = 4f;
        public float SpacingDifficultyToDifficulty { get; set; } = 2f;
        public float SpacingDifficultyToSet { get; set; } = 4f;
        public float SpacingSingleToSingle { get; set; } = 4f;

        public EzSongSelectCardXOffsetMode GroupedXOffsetMode { get; set; } = EzSongSelectCardXOffsetMode.Default;
        public float GroupedXOffsetBase { get; set; }
        public float GroupedXOffsetFactor { get; set; } = 1f;

        public EzSongSelectCardXOffsetMode FlatXOffsetMode { get; set; } = EzSongSelectCardXOffsetMode.Default;
        public float FlatXOffsetBase { get; set; }
        public float FlatXOffsetFactor { get; set; } = 1f;

        public void Normalize()
        {
            SpacingSetToSet = EzSongSelectCardConfig.ClampFinite(SpacingSetToSet, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingSetToDifficulty = EzSongSelectCardConfig.ClampFinite(SpacingSetToDifficulty, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingDifficultyToDifficulty = EzSongSelectCardConfig.ClampFinite(SpacingDifficultyToDifficulty, 0f, EzSongSelectCardConfig.MAX_SPACING, 2f);
            SpacingDifficultyToSet = EzSongSelectCardConfig.ClampFinite(SpacingDifficultyToSet, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);
            SpacingSingleToSingle = EzSongSelectCardConfig.ClampFinite(SpacingSingleToSingle, 0f, EzSongSelectCardConfig.MAX_SPACING, 4f);

            if (!Enum.IsDefined(GroupedXOffsetMode))
                GroupedXOffsetMode = EzSongSelectCardXOffsetMode.Default;

            GroupedXOffsetBase = EzSongSelectCardConfig.ClampFinite(GroupedXOffsetBase, -1000f, 1000f, 0f);
            GroupedXOffsetFactor = EzSongSelectCardConfig.ClampFinite(GroupedXOffsetFactor, -100f, 100f, 1f);

            if (!Enum.IsDefined(FlatXOffsetMode))
                FlatXOffsetMode = EzSongSelectCardXOffsetMode.Default;

            FlatXOffsetBase = EzSongSelectCardConfig.ClampFinite(FlatXOffsetBase, -1000f, 1000f, 0f);
            FlatXOffsetFactor = EzSongSelectCardConfig.ClampFinite(FlatXOffsetFactor, -100f, 100f, 1f);
        }

        public EzSongSelectLayoutConfig Clone() => new EzSongSelectLayoutConfig
        {
            SpacingSetToSet = SpacingSetToSet,
            SpacingSetToDifficulty = SpacingSetToDifficulty,
            SpacingDifficultyToDifficulty = SpacingDifficultyToDifficulty,
            SpacingDifficultyToSet = SpacingDifficultyToSet,
            SpacingSingleToSingle = SpacingSingleToSingle,
            GroupedXOffsetMode = GroupedXOffsetMode,
            GroupedXOffsetBase = GroupedXOffsetBase,
            GroupedXOffsetFactor = GroupedXOffsetFactor,
            FlatXOffsetMode = FlatXOffsetMode,
            FlatXOffsetBase = FlatXOffsetBase,
            FlatXOffsetFactor = FlatXOffsetFactor,
        };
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
        public const float MIN_SCALE_MAGNITUDE = 0.1f;
        public const float MAX_SCALE_MAGNITUDE = 5f;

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
        /// 分组展开模式下的曲包标题卡配置。
        /// </summary>
        public EzSongSelectCardTypeConfig GroupedSet { get; set; } = EzSongSelectCardTypeConfig.CreateDefault(EzSongSelectCardType.GroupedSet);

        /// <summary>
        /// 分组展开模式下的难度子卡配置。
        /// </summary>
        public EzSongSelectCardTypeConfig GroupedDifficulty { get; set; } = EzSongSelectCardTypeConfig.CreateDefault(EzSongSelectCardType.GroupedDifficulty);

        /// <summary>
        /// 不展开模式下的独立卡配置。
        /// </summary>
        public EzSongSelectCardTypeConfig FlatStandalone { get; set; } = EzSongSelectCardTypeConfig.CreateDefault(EzSongSelectCardType.FlatStandalone);

        /// <summary>
        /// 谱面列表间距与 X 轴偏移公式配置。
        /// </summary>
        public EzSongSelectLayoutConfig Layout { get; set; } = new EzSongSelectLayoutConfig();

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
        /// 按卡片类型取得对应的独立配置对象。
        /// </summary>
        public EzSongSelectCardTypeConfig GetCardConfig(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedSet => GroupedSet,
            EzSongSelectCardType.GroupedDifficulty => GroupedDifficulty,
            _ => FlatStandalone,
        };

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
            GroupedSet ??= EzSongSelectCardTypeConfig.CreateDefault(EzSongSelectCardType.GroupedSet);
            GroupedSet.Normalize(EzSongSelectCardType.GroupedSet);

            GroupedDifficulty ??= EzSongSelectCardTypeConfig.CreateDefault(EzSongSelectCardType.GroupedDifficulty);
            GroupedDifficulty.Normalize(EzSongSelectCardType.GroupedDifficulty);

            FlatStandalone ??= EzSongSelectCardTypeConfig.CreateDefault(EzSongSelectCardType.FlatStandalone);
            FlatStandalone.Normalize(EzSongSelectCardType.FlatStandalone);

            Layout ??= new EzSongSelectLayoutConfig();
            Layout.Normalize();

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
            GroupedSet = GroupedSet.Clone(),
            GroupedDifficulty = GroupedDifficulty.Clone(),
            FlatStandalone = FlatStandalone.Clone(),
            Layout = Layout.Clone(),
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

        internal static float ClampScale(float value)
        {
            if (!float.IsFinite(value))
                return 1f;

            if (value < 0f)
                return Math.Clamp(value, -MAX_SCALE_MAGNITUDE, -MIN_SCALE_MAGNITUDE);

            return Math.Clamp(value, MIN_SCALE_MAGNITUDE, MAX_SCALE_MAGNITUDE);
        }

        internal static float NormalizeRotation(float value)
        {
            if (!float.IsFinite(value))
                return 0f;

            float wrapped = value % 360f;
            if (wrapped > 180f)
                wrapped -= 360f;
            else if (wrapped < -180f)
                wrapped += 360f;

            return wrapped;
        }

        internal static string NormalizeBackgroundRelativePath(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            return raw.Trim().Replace('\\', '/').TrimStart('/');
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
