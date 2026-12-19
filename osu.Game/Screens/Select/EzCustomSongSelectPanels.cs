// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Framework.Threading;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Collections;
using osu.Game.Database;
using osu.Game.EzOsuGame;
using osu.Game.EzOsuGame.Analysis;
using osu.Game.EzOsuGame.Beatmaps;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Skills;
using osu.Game.EzOsuGame.Skills.Dan;
using osu.Game.EzOsuGame.Skills.SSR;
using osu.Game.EzOsuGame.UI;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Graphics;
using osu.Game.Graphics.Carousel;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Overlays;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osuTK;
using osuTK.Graphics;
using LocalCommonStrings = osu.Game.Localisation.CommonStrings;
using WebCommonStrings = osu.Game.Resources.Localisation.Web.CommonStrings;

namespace osu.Game.Screens.Select
{
    /// <summary>
    /// Song Select 自定义卡片图层顺序、几何、间距、偏移与变换计算器。
    /// </summary>
    public static class EzCustomCardLayoutCalculator
    {
        public const string LAYER_BACKGROUND_BOX = "BackgroundBox";
        public const string LAYER_DIFFICULTY_TINT = "DifficultyTintLayer";
        public const string LAYER_COVER = "CoverLayer";
        public const string LAYER_CUSTOM_BACKGROUND = "CustomBackgroundLayer";
        public const string LAYER_LAMP_STRIP = "LampStrip";
        public const string LAYER_ELEMENTS = "ElementsContainer";

        /// <summary>
        /// 真实卡片与编辑器预览屏共享的固定图层顺序（从底到顶）。
        /// </summary>
        public static readonly string[] LAYER_ORDER =
        {
            LAYER_BACKGROUND_BOX,
            LAYER_DIFFICULTY_TINT,
            LAYER_COVER,
            LAYER_CUSTOM_BACKGROUND,
            LAYER_LAMP_STRIP,
            LAYER_ELEMENTS,
        };

        public static float CalculatePanelHeight(EzSongSelectCardConfig config, bool grouped, object model)
        {
            return model switch
            {
                GroupDefinition => PanelGroup.HEIGHT,
                GroupedBeatmapSet => config.GroupedSet.Height,
                GroupedBeatmap => grouped ? config.GroupedDifficulty.Height : config.FlatStandalone.Height,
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

        /// <summary>
        /// 底图 PNG 严格按目标卡片高度等比计算基础尺寸，绝不反向决定卡片高度。
        /// 缩放轴由 <see cref="ApplyLayerTransform"/> 的 <see cref="Drawable.Scale"/> 统一承担。
        /// </summary>
        public static Vector2 CalculateBackgroundBaseSize(float textureWidth, float textureHeight, float targetCardHeight)
        {
            if (textureWidth <= 0 || textureHeight <= 0 || targetCardHeight <= 0)
                return Vector2.Zero;

            float heightScale = targetCardHeight / textureHeight;
            return new Vector2(textureWidth * heightScale, targetCardHeight);
        }

        /// <summary>
        /// 底图 PNG 按目标卡片高度等比缩放并叠乘 <paramref name="scaleX"/> / <paramref name="scaleY"/>（宽度/高度显示尺寸）。
        /// </summary>
        public static Vector2 CalculateBackgroundSize(float textureWidth, float textureHeight, float targetCardHeight, float scaleX, float scaleY = 1f)
        {
            Vector2 baseSize = CalculateBackgroundBaseSize(textureWidth, textureHeight, targetCardHeight);
            if (baseSize == Vector2.Zero)
                return Vector2.Zero;

            float clampedScaleX = float.IsFinite(scaleX) && scaleX != 0 ? MathF.Abs(scaleX) : 1f;
            float clampedScaleY = float.IsFinite(scaleY) && scaleY != 0 ? MathF.Abs(scaleY) : 1f;
            return new Vector2(baseSize.X * clampedScaleX, baseSize.Y * clampedScaleY);
        }

        public static void ApplyLayerTransform(Drawable drawable, EzCardLayerTransform transform)
        {
            drawable.Anchor = EzSongSelectCardConfig.ToFrameworkAnchor(transform.Anchor);
            drawable.Origin = EzSongSelectCardConfig.ToFrameworkAnchor(transform.Origin);
            drawable.Position = new Vector2(transform.X, transform.Y);
            drawable.Scale = new Vector2(EzSongSelectCardConfig.ClampScale(transform.ScaleX), EzSongSelectCardConfig.ClampScale(transform.ScaleY));
            drawable.Rotation = EzSongSelectCardConfig.NormalizeRotation(transform.Rotation);
            drawable.Alpha = transform.Visible ? 1 : 0;
        }

        public static void ApplyComponentTransform(Drawable drawable, EzCardComponentInstance instance, bool multiplyScale = false)
        {
            drawable.Anchor = EzSongSelectCardConfig.ToFrameworkAnchor(instance.Anchor);
            drawable.Origin = EzSongSelectCardConfig.ToFrameworkAnchor(instance.Origin);
            drawable.Position = new Vector2(instance.X, instance.Y);
            drawable.Rotation = EzSongSelectCardConfig.NormalizeRotation(instance.Rotation);
            drawable.Alpha = instance.Visible ? 1 : 0;

            float sx = EzSongSelectCardConfig.ClampScale(instance.ScaleX);
            float sy = EzSongSelectCardConfig.ClampScale(instance.ScaleY);

            if (multiplyScale)
                drawable.Scale = new Vector2(drawable.Scale.X * sx, drawable.Scale.Y * sy);
            else
                drawable.Scale = new Vector2(sx, sy);
        }

        public static string BuildComponentsSignature(IReadOnlyList<EzCardComponentInstance> components)
        {
            if (components.Count == 0)
                return string.Empty;

            return string.Join('|', components.Select(c => $"{c.Id}:{c.Type}"));
        }

        public static Color4 ParseColourOrDefault(string? hex, Color4 fallback)
        {
            if (string.IsNullOrWhiteSpace(hex))
                return fallback;

            try
            {
                return Color4Extensions.FromHex(hex.Trim());
            }
            catch (ArgumentException)
            {
                return fallback;
            }
        }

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

    internal static class EzCustomCardTextureLoader
    {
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

        public static Texture? LoadFromPath(string? relativeSubPath, Storage? storage, IRenderer? renderer)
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

    public abstract partial class EzCustomSongSelectPanelBase : Panel
    {
        [Resolved]
        protected BeatmapCarousel Carousel { get; private set; } = null!;

        [Resolved]
        protected Ez2ConfigManager EzConfig { get; private set; } = null!;

        [Resolved(canBeNull: true)]
        private Storage? storage { get; set; }

        [Resolved(canBeNull: true)]
        private IRenderer? renderer { get; set; }

        protected Container CardClipContainer { get; private set; } = null!;
        protected Box CardBackgroundBox { get; private set; } = null!;
        protected Box DifficultyTintLayer { get; private set; } = null!;
        protected Container CoverLayer { get; private set; } = null!;
        protected Sprite CustomBackgroundSprite { get; private set; } = null!;
        protected Box LampStrip { get; private set; } = null!;
        protected Container ElementsContainer { get; private set; } = null!;

        private string loadedBackgroundPath = string.Empty;
        private Texture? loadedBackgroundTexture;
        private bool subscribedToConfigChanged;
        private string currentComponentsSignature = "\0";

        public abstract EzSongSelectCardType CardType { get; }

        protected bool IsGroupedMode => CardType != EzSongSelectCardType.FlatStandalone;

        protected EzSongSelectCardConfig CurrentConfig => Carousel.CustomCardConfig;

        protected EzSongSelectCardTypeConfig CurrentTypeConfig => CurrentConfig.GetCardConfig(CardType);

        protected EzCustomSongSelectPanelBase(float defaultPanelXOffset)
        {
            PanelXOffset = defaultPanelXOffset;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            var typeConfig = CurrentTypeConfig;
            Height = typeConfig.Height;

            // 严格固化图层顺序：BackgroundBox < DifficultyTintLayer < CoverLayer < CustomBackgroundLayer < LampStrip < ElementsContainer
            Content.Children = new Drawable[]
            {
                CardClipContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = typeConfig.CornerRadius,
                    Children = new Drawable[]
                    {
                        CardBackgroundBox = new Box
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_BACKGROUND_BOX,
                            RelativeSizeAxes = Axes.Both,
                            Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(typeConfig.BackgroundColour, Color4.FromHsl(new Vector4(0.66f, 0.1f, 0.15f, 1f))),
                        },
                        DifficultyTintLayer = new Box
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_DIFFICULTY_TINT,
                            RelativeSizeAxes = Axes.Both,
                            Alpha = 0,
                        },
                        CoverLayer = new Container
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_COVER,
                            RelativeSizeAxes = Axes.Both,
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                        },
                        CustomBackgroundSprite = new Sprite
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_CUSTOM_BACKGROUND,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Alpha = 0,
                        },
                        LampStrip = new Box
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_LAMP_STRIP,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            RelativeSizeAxes = Axes.Y,
                            Width = typeConfig.LampStripWidth,
                            Colour = Color4.Transparent,
                            Alpha = 0,
                        },
                        ElementsContainer = new Container
                        {
                            Name = EzCustomCardLayoutCalculator.LAYER_ELEMENTS,
                            RelativeSizeAxes = Axes.Both,
                        },
                    },
                },
            };

            BuildCoverContent(CoverLayer);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Carousel.CustomCardConfigChanged += onCustomCardConfigChanged;
            subscribedToConfigChanged = true;

            ApplyCustomCardStyle();
        }

        private void onCustomCardConfigChanged()
        {
            Schedule(() =>
            {
                if (!IsDisposed)
                    ApplyCustomCardStyle();
            });
        }

        protected abstract void BuildCoverContent(Container coverLayer);

        protected abstract void RebuildComponentInstances(IReadOnlyList<EzCardComponentInstance> components, Container elementsContainer);

        protected abstract void UpdateComponentInstances(IReadOnlyList<EzCardComponentInstance> components);

        protected virtual void ApplyCustomCardStyle()
        {
            var typeConfig = CurrentTypeConfig;

            Height = typeConfig.Height;
            TopLevelContent.CornerRadius = typeConfig.CornerRadius;
            CardClipContainer.CornerRadius = typeConfig.CornerRadius;
            CardBackgroundBox.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(
                typeConfig.BackgroundColour,
                EzCustomCardLayoutCalculator.ParseColourOrDefault(EzSongSelectCardTypeConfig.DEFAULT_BACKGROUND_COLOUR, Color4.Black));

            LampStrip.Width = typeConfig.LampStripWidth;

            updateCustomBackgroundLayer(typeConfig);
            EzCustomCardLayoutCalculator.ApplyLayerTransform(CoverLayer, typeConfig.Cover);

            string newSignature = EzCustomCardLayoutCalculator.BuildComponentsSignature(typeConfig.Components);
            if (!string.Equals(newSignature, currentComponentsSignature, StringComparison.Ordinal))
            {
                currentComponentsSignature = newSignature;
                RebuildComponentInstances(typeConfig.Components, ElementsContainer);
            }

            UpdateComponentInstances(typeConfig.Components);
        }

        private void updateCustomBackgroundLayer(EzSongSelectCardTypeConfig typeConfig)
        {
            var bgTransform = typeConfig.Background;

            if (!bgTransform.Visible)
            {
                CustomBackgroundSprite.Alpha = 0;
                return;
            }

            string requestedPath = typeConfig.CustomBackgroundPath ?? string.Empty;

            if (!string.Equals(requestedPath, loadedBackgroundPath, StringComparison.Ordinal))
            {
                releaseCustomBackgroundTexture();
                loadedBackgroundPath = requestedPath;
                loadedBackgroundTexture = EzCustomCardTextureLoader.LoadFromPath(requestedPath, storage, renderer);
                CustomBackgroundSprite.Texture = loadedBackgroundTexture;
            }

            if (loadedBackgroundTexture == null)
            {
                CustomBackgroundSprite.Alpha = 0;
                return;
            }

            CustomBackgroundSprite.Size = EzCustomCardLayoutCalculator.CalculateBackgroundBaseSize(
                loadedBackgroundTexture.Width,
                loadedBackgroundTexture.Height,
                typeConfig.Height);
            CustomBackgroundSprite.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(typeConfig.TintColour, Color4.White);
            EzCustomCardLayoutCalculator.ApplyLayerTransform(CustomBackgroundSprite, bgTransform);
        }

        protected void ApplyDifficultyTint(Color4 diffColour)
        {
            var typeConfig = CurrentTypeConfig;
            float opacity = Math.Clamp(typeConfig.DifficultyTintOpacity, 0f, 1f);

            if (!typeConfig.DifficultyTintEnabled || opacity <= 0f)
            {
                DifficultyTintLayer.Alpha = 0f;
                return;
            }

            ColourInfo tint = ColourInfo.GradientHorizontal(diffColour.Opacity(opacity), diffColour.Opacity(0f));
            if (!DifficultyTintLayer.Colour.Equals(tint))
                DifficultyTintLayer.Colour = tint;

            DifficultyTintLayer.Alpha = 1f;
        }

        protected void ApplyLampColour(ScoreRank? rank)
        {
            if (rank == null || CurrentTypeConfig.LampStripWidth <= 0)
            {
                LampStrip.Alpha = 0;
                LampStrip.Colour = Color4.Transparent;
                return;
            }

            LampStrip.Colour = CurrentConfig.GetRankLampColour(rank.Value);
            LampStrip.Alpha = 1;
        }

        protected override void Update()
        {
            base.Update();

            var layout = CurrentConfig.Layout;
            var mode = IsGroupedMode ? layout.GroupedXOffsetMode : layout.FlatXOffsetMode;

            if (mode != EzSongSelectCardXOffsetMode.Default && Item != null)
            {
                float targetHeight = Math.Max(1f, CurrentTypeConfig.Height);
                double selectedY = Carousel.CurrentSelectionYPosition;
                float distanceIndex = (float)((Item.CarouselYPosition - selectedY) / targetHeight);
                float baseOffset = IsGroupedMode ? layout.GroupedXOffsetBase : layout.FlatXOffsetBase;
                float factor = IsGroupedMode ? layout.GroupedXOffsetFactor : layout.FlatXOffsetFactor;
                TopLevelContent.X = EzCustomCardLayoutCalculator.CalculateXOffset(mode, baseOffset, factor, TopLevelContent.X, distanceIndex);
            }
        }

        private void releaseCustomBackgroundTexture()
        {
            if (CustomBackgroundSprite != null)
                CustomBackgroundSprite.Texture = null;

            loadedBackgroundTexture?.Dispose();
            loadedBackgroundTexture = null;
        }

        protected override void Dispose(bool isDisposing)
        {
            if (subscribedToConfigChanged)
                Carousel.CustomCardConfigChanged -= onCustomCardConfigChanged;

            releaseCustomBackgroundTexture();
            base.Dispose(isDisposing);
        }

        internal Vector2 CustomBackgroundDisplaySize => new Vector2(
            CustomBackgroundSprite.Size.X * MathF.Abs(CustomBackgroundSprite.Scale.X),
            CustomBackgroundSprite.Size.Y * MathF.Abs(CustomBackgroundSprite.Scale.Y));

        internal (ColourInfo Colour, float Alpha) DifficultyTintState => (DifficultyTintLayer.Colour, DifficultyTintLayer.Alpha);

        internal (Color4 Colour, float Alpha, float Width) LampStripState => (LampStrip.Colour, LampStrip.Alpha, LampStrip.Width);

        internal bool HasCustomBackgroundTexture => loadedBackgroundTexture != null;

        internal string[] LayerChildNames => CardClipContainer.Children.Select(c => c.Name).ToArray();

        internal Container CoverLayerDrawable => CoverLayer;

        internal Sprite CustomBackgroundLayerDrawable => CustomBackgroundSprite;

        internal Container ElementsLayerDrawable => ElementsContainer;
    }

    /// <summary>
    /// 自定义分组曲包标题卡（Grouped BeatmapSet）。
    /// </summary>
    public partial class EzCustomPanelBeatmapSet : EzCustomSongSelectPanelBase
    {
        public Bindable<HashSet<BeatmapInfo>?> VisibleBeatmaps { get; } = new Bindable<HashSet<BeatmapInfo>?>();

        private PanelSetBackground setBackground = null!;
        private ScheduledDelegate? scheduledBackgroundRetrieval;

        private readonly List<(string Id, string Type, Drawable Drawable)> activeInstances = new List<(string, string, Drawable)>();
        private readonly List<OsuSpriteText> titleTexts = new List<OsuSpriteText>();
        private readonly List<OsuSpriteText> artistTexts = new List<OsuSpriteText>();
        private readonly List<(Container Slot, BeatmapSetOnlineStatusPill Pill)> statusPills = new List<(Container, BeatmapSetOnlineStatusPill)>();
        private readonly List<(Container Slot, PanelBeatmapSet.SpreadDisplay Spread)> spreadDisplays = new List<(Container, PanelBeatmapSet.SpreadDisplay)>();

        internal Container? StatusPillSlot => statusPills.FirstOrDefault().Slot;

        internal BeatmapSetOnlineStatusPill? StatusPill => statusPills.FirstOrDefault().Pill;

        internal Container? SpreadDisplaySlot => spreadDisplays.FirstOrDefault().Slot;

        internal PanelBeatmapSet.SpreadDisplay? SpreadDisplay => spreadDisplays.FirstOrDefault().Spread;

        internal bool HasScheduledCoverRetrieval => scheduledBackgroundRetrieval != null && !scheduledBackgroundRetrieval.Cancelled;

        internal bool HasLoadedCoverBeatmap => setBackground.Beatmap != null;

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

        protected override void BuildCoverContent(Container coverLayer)
        {
            coverLayer.Child = setBackground = new PanelSetBackground();
        }

        protected override void RebuildComponentInstances(IReadOnlyList<EzCardComponentInstance> components, Container elementsContainer)
        {
            activeInstances.Clear();
            titleTexts.Clear();
            artistTexts.Clear();
            statusPills.Clear();
            spreadDisplays.Clear();
            elementsContainer.Clear(disposeChildren: true);

            foreach (var instance in components)
            {
                Drawable? created = instance.Type switch
                {
                    "Title" => createTitle(),
                    "Artist" => createArtist(),
                    "Status" => createStatus(),
                    "Spread" => createSpread(),
                    _ => null,
                };

                if (created == null)
                    continue;

                activeInstances.Add((instance.Id, instance.Type, created));
                elementsContainer.Add(created);
            }

            if (Item != null)
                populateBeatmapSetData(groupedBeatmapSet.BeatmapSet);
        }

        private OsuSpriteText createTitle()
        {
            var text = new OsuSpriteText
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                Font = OsuFont.Style.Heading1.With(typeface: Typeface.TitleAlternate),
            };
            titleTexts.Add(text);
            return text;
        }

        private OsuSpriteText createArtist()
        {
            var text = new OsuSpriteText
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
            };
            artistTexts.Add(text);
            return text;
        }

        private Container createStatus()
        {
            var pill = new BeatmapSetOnlineStatusPill
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                TextSize = OsuFont.Style.Caption2.Size,
                Animated = false,
            };
            var slot = new Container
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                AutoSizeAxes = Axes.Both,
                Child = pill,
            };
            statusPills.Add((slot, pill));
            return slot;
        }

        private Container createSpread()
        {
            var spread = new PanelBeatmapSet.SpreadDisplay
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                VisibleBeatmaps = { BindTarget = VisibleBeatmaps },
            };
            spread.Expanded.Value = Expanded.Value;

            var slot = new Container
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                AutoSizeAxes = Axes.Both,
                Child = spread,
            };
            spreadDisplays.Add((slot, spread));
            return slot;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Expanded.BindValueChanged(_ =>
            {
                foreach (var (_, spread) in spreadDisplays)
                    spread.Expanded.Value = Expanded.Value;
            }, true);
        }

        protected override void ApplyCustomCardStyle()
        {
            base.ApplyCustomCardStyle();
            updateCoverRetrievalState();
        }

        protected override void UpdateComponentInstances(IReadOnlyList<EzCardComponentInstance> components)
        {
            int instanceIndex = 0;

            foreach (var instance in components)
            {
                if (instanceIndex >= activeInstances.Count)
                    break;

                if (!string.Equals(activeInstances[instanceIndex].Id, instance.Id, StringComparison.Ordinal))
                    continue;

                var drawable = activeInstances[instanceIndex++].Drawable;

                switch (instance.Type)
                {
                    case "Title":
                        if (drawable is OsuSpriteText title)
                            title.Font = OsuFont.Style.Heading1.With(typeface: Typeface.TitleAlternate, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "Artist":
                        if (drawable is OsuSpriteText artist)
                            artist.Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "Status":
                        float statusScale = Math.Max(0.2f, instance.Size / OsuFont.Style.Caption2.Size);
                        drawable.Scale = new Vector2(statusScale);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "Spread":
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;
                }
            }
        }

        private void populateBeatmapSetData(BeatmapSetInfo beatmapSet)
        {
            var title = new RomanisableString(beatmapSet.Metadata.TitleUnicode, beatmapSet.Metadata.Title);
            var artist = new RomanisableString(beatmapSet.Metadata.ArtistUnicode, beatmapSet.Metadata.Artist);

            foreach (var t in titleTexts)
                t.Text = title;

            foreach (var a in artistTexts)
                a.Text = artist;

            foreach (var (_, pill) in statusPills)
                pill.Status = beatmapSet.Status;

            foreach (var (_, spread) in spreadDisplays)
                spread.BeatmapSet.Value = beatmapSet;
        }

        private void updateCoverRetrievalState()
        {
            if (Item == null || !CurrentTypeConfig.Cover.Visible)
            {
                scheduledBackgroundRetrieval?.Cancel();
                scheduledBackgroundRetrieval = null;
                setBackground.Beatmap = null;
                return;
            }

            if (scheduledBackgroundRetrieval != null && !scheduledBackgroundRetrieval.Cancelled)
                return;

            var beatmapSet = groupedBeatmapSet.BeatmapSet;
            scheduledBackgroundRetrieval = Scheduler.AddDelayed(s =>
            {
                if (Item == null || !CurrentTypeConfig.Cover.Visible)
                    return;

                setBackground.Beatmap = beatmaps.GetWorkingBeatmapIfNotCached(s.Beatmaps.MinBy(b => b.OnlineID));
            }, beatmapSet, BackgroundRetrievalDelayMs);
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();

            var beatmapSet = groupedBeatmapSet.BeatmapSet;

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = null;
            updateCoverRetrievalState();

            populateBeatmapSetData(beatmapSet);
        }

        protected override void FreeAfterUse()
        {
            base.FreeAfterUse();

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = null;
            setBackground.Beatmap = null;

            foreach (var (_, spread) in spreadDisplays)
                spread.BeatmapSet.Value = null;
        }

        public override MenuItem[] ContextMenuItems
        {
            get
            {
                if (Item == null)
                    return Array.Empty<MenuItem>();

                var beatmapSet = groupedBeatmapSet.BeatmapSet;
                List<MenuItem> items = new List<MenuItem>();

                if (Expanded.Value)
                {
                    if (songSelect is SoloSongSelect soloSongSelect)
                    {
                        items.Add(new OsuMenuItem(ButtonSystemStrings.Edit.ToSentence(), MenuItemType.Standard, () => soloSongSelect.Edit(soloSongSelect.Beatmap.Value.BeatmapInfo))
                        {
                            Icon = FontAwesome.Solid.PencilAlt
                        });
                        items.Add(new OsuMenuItemSpacer());
                    }
                }
                else
                {
                    items.Add(new OsuMenuItem(WebCommonStrings.ButtonsExpand.ToSentence(), MenuItemType.Highlighted, () => TriggerClick()));
                    items.Add(new OsuMenuItemSpacer());
                }

                if (beatmapSet.OnlineID > 0)
                {
                    items.Add(new OsuMenuItem(LocalisableString.Interpolate($@"{LocalCommonStrings.Details}..."), MenuItemType.Standard, () => beatmapOverlay?.FetchAndShowBeatmapSet(beatmapSet.OnlineID)));

                    if (beatmapSet.GetOnlineURL(api, ruleset.Value) is string url)
                        items.Add(new OsuMenuItem(LocalCommonStrings.CopyLink, MenuItemType.Standard, () => game?.CopyToClipboard(url)));

                    items.Add(new OsuMenuItemSpacer());
                }

                var collectionItems = realm.Realm.All<BeatmapCollection>()
                                           .OrderBy(c => c.Name)
                                           .AsEnumerable()
                                           .Select(createCollectionMenuItem)
                                           .ToList();

                if (manageCollectionsDialog != null)
                    collectionItems.Add(new OsuMenuItem(LocalisableString.Interpolate($@"{LocalCommonStrings.Manage}..."), MenuItemType.Standard, manageCollectionsDialog.Show));

                items.Add(new OsuMenuItem(LocalCommonStrings.Collections) { Items = collectionItems });

                if (beatmapSet.Beatmaps.Any(b => b.Hidden))
                    items.Add(new OsuMenuItem(SongSelectStrings.RestoreAllHidden, MenuItemType.Standard, () => songSelect?.RestoreAllHidden(beatmapSet)));

                items.Add(new OsuMenuItem(WebCommonStrings.ButtonsDelete, MenuItemType.Destructive, () => songSelect?.Delete(beatmapSet)));
                return items.ToArray();
            }
        }

        private MenuItem createCollectionMenuItem(BeatmapCollection collection)
        {
            var beatmapSet = groupedBeatmapSet.BeatmapSet;
            int countExisting = beatmapSet.Beatmaps.Count(b => collection.BeatmapMD5Hashes.Contains(b.MD5Hash));

            TernaryState state = countExisting == beatmapSet.Beatmaps.Count
                ? TernaryState.True
                : countExisting > 0
                    ? TernaryState.Indeterminate
                    : TernaryState.False;

            var liveCollection = collection.ToLive(realm);

            return new TernaryStateToggleMenuItem(collection.Name, MenuItemType.Standard, s =>
            {
                Task.Run(() => liveCollection.PerformWrite(c =>
                {
                    foreach (var b in beatmapSet.Beatmaps)
                    {
                        switch (s)
                        {
                            case TernaryState.True:
                                if (!c.BeatmapMD5Hashes.Contains(b.MD5Hash))
                                    c.BeatmapMD5Hashes.Add(b.MD5Hash);
                                break;

                            case TernaryState.False:
                                c.BeatmapMD5Hashes.Remove(b.MD5Hash);
                                break;
                        }
                    }
                }));
            })
            {
                State = { Value = state }
            };
        }
    }

    /// <summary>
    /// 含谱面读数、封面层与成绩点灯的多实例自定义卡片基类（用于分组难度卡与不展开独立卡）。
    /// </summary>
    public abstract partial class EzCustomBeatmapCardPanelBase : EzCustomSongSelectPanelBase
    {
        protected PanelSetBackground BeatmapCoverBackground { get; private set; } = null!;
        private ScheduledDelegate? scheduledCoverRetrieval;

        private readonly List<(string Id, string Type, Drawable Drawable)> activeInstances = new List<(string, string, Drawable)>();
        private readonly List<OsuSpriteText> titleTexts = new List<OsuSpriteText>();
        private readonly List<OsuSpriteText> artistTexts = new List<OsuSpriteText>();
        private readonly List<(Container Slot, BeatmapSetOnlineStatusPill Pill)> statusPills = new List<(Container, BeatmapSetOnlineStatusPill)>();
        private readonly List<PanelLocalRankDisplay> localRanks = new List<PanelLocalRankDisplay>();
        private readonly List<(Container Slot, EzDisplaySkillsDan Dan)> skillsDans = new List<(Container, EzDisplaySkillsDan)>();
        private readonly List<OsuSpriteText> variantTexts = new List<OsuSpriteText>();
        private readonly List<OsuSpriteText> difficultyTexts = new List<OsuSpriteText>();
        private readonly List<OsuSpriteText> authorTexts = new List<OsuSpriteText>();
        private readonly List<(EzStarNumberText Control, string? ThemeOverride)> starNumberTexts = new List<(EzStarNumberText, string?)>();
        private readonly List<StarCounter> starCounters = new List<StarCounter>();
        private readonly List<EzDisplaySR> displaySRs = new List<EzDisplaySR>();
        private readonly List<EzDisplayPP> displayPPs = new List<EzDisplayPP>();
        private readonly List<EzDisplayKps> displayKpsList = new List<EzDisplayKps>();
        private readonly List<EzDisplayTag> displayTags = new List<EzDisplayTag>();
        private readonly List<OsuSpriteText> bpmTexts = new List<OsuSpriteText>();
        private readonly List<OsuSpriteText> lengthTexts = new List<OsuSpriteText>();

        private ScoreRank? currentRank;
        private EzChartDanVerdict? lastChartDan;
        private EzSkillTag[] lastSkillTags = [];
        private EzSongSelectAnalysisDisplay.PanelMetrics lastKpsMetrics = EzSongSelectAnalysisDisplay.EMPTY;
        private double? lastSkillStar;
        private double? lastPerformancePoints;

        internal Container? DanSlot => skillsDans.FirstOrDefault().Slot;

        internal EzDisplaySkillsDan? DanDisplay => skillsDans.FirstOrDefault().Dan;

        internal Container? StatusSlot => statusPills.FirstOrDefault().Slot;

        internal BeatmapSetOnlineStatusPill? StatusDisplay => statusPills.FirstOrDefault().Pill;

        internal bool HasScheduledCoverRetrieval => scheduledCoverRetrieval != null && !scheduledCoverRetrieval.Cancelled;

        internal bool HasLoadedCoverBeatmap => BeatmapCoverBackground.Beatmap != null;

        private IBindable<StarDifficulty>? starDifficultyBindable;
        private CancellationTokenSource? starDifficultyCancellationSource;
        private StarDifficulty lastStarDifficulty;

        private IBindable<EzAnalysisResult>? ezAnalysisBindable;
        private IBindable<EzChartDanVerdict?>? chartDanBindable;
        private IBindable<EzSkillTag[]>? skillTagBindable;
        private CancellationTokenSource? ezAnalysisCancellationSource;
        private bool readoutsWereVisible;

        private Bindable<string> gameThemeName = null!;
        private string? scratchText;
        private bool showingStoredBaseline;
        private bool subscribedToBeatmapInvalidation;
        private Guid? liveStarBeatmapId;
        private int storedReloadGeneration;
        private (Guid Id, double Star, double Pp)? storedOfficialOverride;

        [Resolved]
        protected EzAnalysisCache EzAnalysisCache { get; private set; } = null!;

        [Resolved]
        protected BeatmapDifficultyCache DifficultyCache { get; private set; } = null!;

        [Resolved]
        protected BeatmapManager BeatmapManager { get; private set; } = null!;

        [Resolved]
        protected RealmAccess Realm { get; private set; } = null!;

        [Resolved]
        protected IBindable<RulesetInfo> Ruleset { get; private set; } = null!;

        [Resolved]
        protected IBindable<IReadOnlyList<Mod>> Mods { get; private set; } = null!;

        [Resolved]
        protected ISongSelect? SongSelect { get; set; }

        [Resolved(canBeNull: true)]
        private IPanelAccentColourProvider? accentColourProvider { get; set; }

        [Resolved]
        private OverlayColourProvider colourProvider { get; set; } = null!;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        protected BeatmapInfo Beatmap => ((GroupedBeatmap)Item!.Model).Beatmap;

        private bool supportsEzAnalysis => EzSSRUnit.SupportsRuleset(Ruleset.Value.OnlineID);

        protected EzCustomBeatmapCardPanelBase(float defaultPanelXOffset)
            : base(defaultPanelXOffset)
        {
        }

        protected override void BuildCoverContent(Container coverLayer)
        {
            coverLayer.Child = BeatmapCoverBackground = new PanelSetBackground();
        }

        protected override void RebuildComponentInstances(IReadOnlyList<EzCardComponentInstance> components, Container elementsContainer)
        {
            clearLocalRankSubscriptions();

            activeInstances.Clear();
            titleTexts.Clear();
            artistTexts.Clear();
            statusPills.Clear();
            localRanks.Clear();
            skillsDans.Clear();
            variantTexts.Clear();
            difficultyTexts.Clear();
            authorTexts.Clear();
            starNumberTexts.Clear();
            starCounters.Clear();
            displaySRs.Clear();
            displayPPs.Clear();
            displayKpsList.Clear();
            displayTags.Clear();
            bpmTexts.Clear();
            lengthTexts.Clear();

            elementsContainer.Clear(disposeChildren: true);

            foreach (var instance in components)
            {
                Drawable? created = createComponentDrawable(instance.Type);
                if (created == null)
                    continue;

                activeInstances.Add((instance.Id, instance.Type, created));
                elementsContainer.Add(created);
            }

            if (Item != null)
                populateBeatmapData();
        }

        private Drawable? createComponentDrawable(string type)
        {
            switch (type)
            {
                case "Title":
                {
                    var text = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Style.Heading2.With(typeface: Typeface.TitleAlternate, weight: FontWeight.Bold),
                    };
                    titleTexts.Add(text);
                    return text;
                }

                case "Artist":
                {
                    var text = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                    };
                    artistTexts.Add(text);
                    return text;
                }

                case "Status":
                {
                    var pill = new BeatmapSetOnlineStatusPill
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        TextSize = OsuFont.Style.Caption2.Size,
                        Animated = false,
                    };
                    var slot = new Container
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        AutoSizeAxes = Axes.Both,
                        Child = pill,
                    };
                    statusPills.Add((slot, pill));
                    return slot;
                }

                case "LocalRank":
                {
                    var rank = new PanelLocalRankDisplay
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                    };
                    rank.Rank.BindValueChanged(onLocalRankChanged);
                    localRanks.Add(rank);
                    return rank;
                }

                case "Dan":
                {
                    var dan = new EzDisplaySkillsDan
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        LayoutDirection = FillDirection.Horizontal,
                        PreferDanImage = true,
                        Alpha = 0,
                    };
                    var slot = new Container
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        AutoSizeAxes = Axes.Both,
                        Child = dan,
                    };
                    skillsDans.Add((slot, dan));
                    return slot;
                }

                case "KeyMode":
                {
                    var variant = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                        Alpha = 0,
                    };
                    variantTexts.Add(variant);
                    return variant;
                }

                case "Difficulty":
                {
                    var diff = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                    };
                    difficultyTexts.Add(diff);
                    return diff;
                }

                case "Creator":
                {
                    var author = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                        Colour = colourProvider.Content2,
                    };
                    authorTexts.Add(author);
                    return author;
                }

                case "StarRating":
                {
                    var star = new EzStarNumberText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                    };
                    star.UseDynamicColour.Value = CurrentConfig.UseDynamicStarRatingColour;
                    star.ThemeName.Value = gameThemeName.Value;
                    starNumberTexts.Add((star, null));
                    return star;
                }

                case "StarCounter":
                {
                    var counter = new StarCounter
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Scale = new Vector2(0.4f),
                    };
                    starCounters.Add(counter);
                    return counter;
                }

                case "SR":
                {
                    var sr = new EzDisplaySR(null, StarRatingDisplaySize.Small, animated: true)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Scale = new Vector2(0.875f),
                    };
                    displaySRs.Add(sr);
                    return sr;
                }

                case "PP":
                {
                    var pp = new EzDisplayPP(StarRatingDisplaySize.Small)
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Scale = new Vector2(0.875f),
                    };
                    displayPPs.Add(pp);
                    return pp;
                }

                case "KPS":
                {
                    var kps = new EzDisplayKps
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Scale = new Vector2(0.875f),
                    };
                    displayKpsList.Add(kps);
                    return kps;
                }

                case "Tags":
                {
                    var tag = new EzDisplayTag
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Alpha = 0.9f,
                    };
                    displayTags.Add(tag);
                    return tag;
                }

                case "Bpm":
                {
                    var bpm = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Numeric.With(size: 12f),
                    };
                    bpmTexts.Add(bpm);
                    return bpm;
                }

                case "Length":
                {
                    var length = new OsuSpriteText
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        Font = OsuFont.Numeric.With(size: 12f),
                    };
                    lengthTexts.Add(length);
                    return length;
                }

                default:
                    return null;
            }
        }

        private void onLocalRankChanged(ValueChangedEvent<ScoreRank?> e)
        {
            currentRank = e.NewValue;
            ApplyLampColour(currentRank);
        }

        private void clearLocalRankSubscriptions()
        {
            foreach (var rank in localRanks)
                rank.Rank.UnbindAll();
        }

        protected override void LoadComplete()
        {
            gameThemeName = EzConfig.GetBindable<string>(Ez2Setting.GameThemeName);
            gameThemeName.BindValueChanged(onGlobalGameThemeChanged, true);

            base.LoadComplete();

            Ruleset.BindValueChanged(_ =>
            {
                scratchText = null;
                lastKpsMetrics = EzSongSelectAnalysisDisplay.EMPTY;
                pushKpsMetrics();
                updateEzDisplay();
                updateKeyCount();

                if (Item != null)
                    computeStarRating();
            }, true);

            Mods.BindValueChanged(modsChanged =>
            {
                if (modsChanged.NewValue?.Count > 0)
                {
                    scratchText = null;
                    lastKpsMetrics = EzSongSelectAnalysisDisplay.EMPTY;
                    pushKpsMetrics();
                }

                updateKeyCount();

                if (Item != null)
                    computeStarRating();
            }, true);

            BeatmapManager.OnInvalidated += onWorkingBeatmapInvalidated;
            subscribedToBeatmapInvalidation = true;
        }

        protected override void ApplyCustomCardStyle()
        {
            base.ApplyCustomCardStyle();
            updateCoverRetrievalState();
            ApplyLampColour(currentRank);
            updateDifficultyTint();
        }

        private void onGlobalGameThemeChanged(ValueChangedEvent<string> e)
        {
            foreach (var (control, themeOverride) in starNumberTexts)
            {
                if (string.IsNullOrWhiteSpace(themeOverride))
                    control.ThemeName.Value = e.NewValue;
            }
        }

        protected override void UpdateComponentInstances(IReadOnlyList<EzCardComponentInstance> components)
        {
            int starIndex = 0;
            int instanceIndex = 0;

            foreach (var instance in components)
            {
                if (instanceIndex >= activeInstances.Count)
                    break;

                if (!string.Equals(activeInstances[instanceIndex].Id, instance.Id, StringComparison.Ordinal))
                    continue;

                var drawable = activeInstances[instanceIndex++].Drawable;

                switch (instance.Type)
                {
                    case "Title":
                        if (drawable is OsuSpriteText title)
                            title.Font = OsuFont.Style.Heading2.With(typeface: Typeface.TitleAlternate, weight: FontWeight.Bold, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "Artist":
                        if (drawable is OsuSpriteText artist)
                            artist.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "Status":
                        drawable.Scale = new Vector2(Math.Max(0.2f, instance.Size / OsuFont.Style.Caption2.Size));
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "LocalRank":
                        drawable.Scale = new Vector2(Math.Max(0.2f, instance.Size / 24f));
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "Dan":
                        drawable.Scale = new Vector2(Math.Max(0.2f, instance.Size / 24f));
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "KeyMode":
                        if (drawable is OsuSpriteText variant)
                            variant.Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "Difficulty":
                        if (drawable is OsuSpriteText diff)
                            diff.Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "Creator":
                        if (drawable is OsuSpriteText author)
                            author.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold, size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "StarRating":
                        if (drawable is EzStarNumberText star)
                        {
                            star.FontSize = instance.Size;
                            star.UseThemeGlyphs.Value = instance.UseThemeGlyphs ?? true;
                            string? themeOverride = string.IsNullOrWhiteSpace(instance.ThemeName) ? null : instance.ThemeName.Trim();
                            star.ThemeName.Value = themeOverride ?? gameThemeName.Value;
                            star.UseDynamicColour.Value = CurrentConfig.UseDynamicStarRatingColour;

                            if (starIndex < starNumberTexts.Count)
                                starNumberTexts[starIndex] = (star, themeOverride);
                            starIndex++;
                        }
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;

                    case "StarCounter":
                        drawable.Scale = new Vector2(Math.Max(0.15f, instance.Size / 35f));
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "SR":
                    case "PP":
                    case "KPS":
                        drawable.Scale = new Vector2(Math.Max(0.2f, instance.Size / 16f));
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "Tags":
                        drawable.Scale = new Vector2(Math.Max(0.2f, instance.Size / 14f));
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance, multiplyScale: true);
                        break;

                    case "Bpm":
                    case "Length":
                        if (drawable is OsuSpriteText numeric)
                            numeric.Font = OsuFont.Numeric.With(size: instance.Size);
                        EzCustomCardLayoutCalculator.ApplyComponentTransform(drawable, instance);
                        break;
                }
            }
        }

        private void updateCoverRetrievalState()
        {
            if (Item == null || !CurrentTypeConfig.Cover.Visible)
            {
                scheduledCoverRetrieval?.Cancel();
                scheduledCoverRetrieval = null;
                BeatmapCoverBackground.Beatmap = null;
                return;
            }

            if (scheduledCoverRetrieval != null && !scheduledCoverRetrieval.Cancelled)
                return;

            scheduledCoverRetrieval = Scheduler.AddDelayed(b =>
            {
                if (Item == null || !CurrentTypeConfig.Cover.Visible)
                    return;

                BeatmapCoverBackground.Beatmap = BeatmapManager.GetWorkingBeatmapIfNotCached(b);
            }, Beatmap, BackgroundRetrievalDelayMs);
        }

        private void populateBeatmapData()
        {
            var title = new RomanisableString(Beatmap.Metadata.TitleUnicode, Beatmap.Metadata.Title);
            var artist = new RomanisableString(Beatmap.Metadata.ArtistUnicode, Beatmap.Metadata.Artist);
            string diffName = Beatmap.DifficultyName;
            LocalisableString authorName = BeatmapsetsStrings.ShowDetailsMappedBy(Beatmap.Metadata.Author.Username);
            string bpmText = $"{Beatmap.BPM:0.#} BPM";
            string lengthText = EzCustomCardLayoutCalculator.FormatLength(Beatmap.Length);

            foreach (var t in titleTexts)
                t.Text = title;

            foreach (var a in artistTexts)
                a.Text = artist;

            foreach (var (_, pill) in statusPills)
                pill.Status = Beatmap.Status;

            foreach (var rank in localRanks)
                rank.Beatmap = Beatmap;

            foreach (var d in difficultyTexts)
                d.Text = diffName;

            foreach (var author in authorTexts)
                author.Text = authorName;

            foreach (var bpm in bpmTexts)
                bpm.Text = bpmText;

            foreach (var len in lengthTexts)
                len.Text = lengthText;

            foreach (var (star, _) in starNumberTexts)
                star.StarRating = lastStarDifficulty.Stars;

            foreach (var counter in starCounters)
                counter.Current = (float)lastStarDifficulty.Stars;

            foreach (var sr in displaySRs)
                sr.Current.Value = lastSkillStar;

            foreach (var pp in displayPPs)
                pp.Current.Value = lastPerformancePoints;

            pushKpsMetrics();

            foreach (var tag in displayTags)
            {
                tag.SetBeatmapMetadata(Beatmap);
                tag.SetSkillTags(lastSkillTags);
            }

            foreach (var (_, dan) in skillsDans)
                dan.ApplyChartDan(lastChartDan);

            updateKeyCount();
        }

        private void pushKpsMetrics()
        {
            foreach (var kps in displayKpsList)
                kps.SetKpsMetrics(lastKpsMetrics);
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();

            scheduledCoverRetrieval?.Cancel();
            scheduledCoverRetrieval = null;
            updateCoverRetrievalState();

            lastKpsMetrics = EzSongSelectAnalysisDisplay.EMPTY;
            populateBeatmapData();

            computeStarRating();
            updateKeyCount();
            updateEzDisplay();
            computeEzAnalysis();
        }

        protected override void FreeAfterUse()
        {
            base.FreeAfterUse();

            scheduledCoverRetrieval?.Cancel();
            scheduledCoverRetrieval = null;
            BeatmapCoverBackground.Beatmap = null;

            foreach (var rank in localRanks)
                rank.Beatmap = null;

            currentRank = null;
            ApplyLampColour(null);
            clearStarDifficultyBinding();
            lastStarDifficulty = default;
            storedOfficialOverride = null;
            storedReloadGeneration++;
            clearEzAnalysisBinding();
        }

        private void updateDifficultyTint()
        {
            var starColour = colours.ForStarDifficulty(lastStarDifficulty.Stars);
            var diffColour = Item != null
                ? accentColourProvider?.GetAccentColourFor(Beatmap) ?? starColour
                : starColour;

            if (AccentColour != diffColour)
                AccentColour = diffColour;

            ApplyDifficultyTint(diffColour);
        }

        protected override void Update()
        {
            base.Update();

            if (Item == null)
            {
                clearStarDifficultyBinding();
                storedReloadGeneration++;
                ezAnalysisCancellationSource?.Cancel();
                ezAnalysisCancellationSource?.Dispose();
                ezAnalysisCancellationSource = null;
                return;
            }

            bool visible = Item.IsVisible;

            if (visible && !readoutsWereVisible)
                applyHeldReadouts();

            readoutsWereVisible = visible;

            updateDifficultyTint();
        }

        private void onWorkingBeatmapInvalidated(WorkingBeatmap working)
        {
            Guid invalidatedId = working.BeatmapInfo.ID;

            Schedule(() =>
            {
                if (Item == null || Beatmap.ID != invalidatedId)
                    return;

                reloadStoredOfficial(invalidatedId);
            });
        }

        private void reloadStoredOfficial(Guid beatmapId)
        {
            int generation = ++storedReloadGeneration;

            Task.Run(() => Realm.Run(r =>
            {
                var live = r.Find<BeatmapInfo>(beatmapId);
                return live == null ? ((double Star, double Pp)?)null : (live.StarRating, live.PerformancePoints);
            })).ContinueWith(task =>
            {
                if (task.IsCanceled || task.IsFaulted)
                    return;

                var fresh = task.GetResultSafely();

                Schedule(() =>
                {
                    if (generation != storedReloadGeneration || fresh == null)
                        return;

                    if (Item == null || Beatmap.ID != beatmapId)
                        return;

                    storedOfficialOverride = (beatmapId, fresh.Value.Star, fresh.Value.Pp);

                    if (starDifficultyBindable == null)
                        paintStoredBaseline();
                });
            }, TaskScheduler.Default);
        }

        private void updateEzDisplay()
        {
            var values = EzAnalysisCache.ReadVariantValues(Beatmap, Mods.Value, EzReadoutValues.Live(lastStarDifficulty));

            if (showingStoredBaseline
                && lastStarDifficulty.PerformanceAttributes == null
                && EzRulesetReadout.Selected(Beatmap.Ruleset.OnlineID) is { } readout
                && EzRulesetReadout.IsOfficial(readout))
            {
                values = values with { PerformancePoints = null };
            }

            lastSkillStar = values.SkillStar;
            lastPerformancePoints = values.PerformancePoints;

            foreach (var sr in displaySRs)
                sr.Current.Value = lastSkillStar;

            foreach (var pp in displayPPs)
                pp.Current.Value = lastPerformancePoints;
        }

        private void clearEzAnalysisBinding(bool resetDisplay = true)
        {
            ezAnalysisBindable?.UnbindAll();
            ezAnalysisBindable = null;

            ezAnalysisCancellationSource?.Cancel();
            ezAnalysisCancellationSource?.Dispose();
            ezAnalysisCancellationSource = null;

            chartDanBindable?.UnbindAll();
            chartDanBindable = null;
            skillTagBindable?.UnbindAll();
            skillTagBindable = null;

            if (!resetDisplay)
                return;

            lastChartDan = null;
            lastSkillTags = [];
            lastSkillStar = null;
            lastPerformancePoints = null;
            lastKpsMetrics = EzSongSelectAnalysisDisplay.EMPTY;
            scratchText = null;

            foreach (var (_, dan) in skillsDans)
                dan.ApplyChartDan(null);

            foreach (var tag in displayTags)
            {
                tag.SetBeatmapMetadata(null);
                tag.SetSkillTags([]);
            }

            foreach (var sr in displaySRs)
                sr.Current.Value = null;

            pushKpsMetrics();

            foreach (var pp in displayPPs)
                pp.Current.Value = null;
        }

        private void updateKPS(EzAnalysisResult ezAnalysisResult)
        {
            if (Item == null || !Item.IsVisible)
                return;

            updateEzDisplay();

            if (!EzSongSelectAnalysisDisplay.ShouldApplyPanelKpsUpdate(ezAnalysisResult, Mods.Value))
                return;

            lastKpsMetrics = EzSongSelectAnalysisDisplay.Resolve(Beatmap, ezAnalysisResult, Mods.Value);
            pushKpsMetrics();
            updateEzDisplay();

            if (!supportsEzAnalysis || !Beatmap.SupportsSunnyStarRating())
                return;

            string? scratch = EzBeatmapCalculator.GetScratchFromPrecomputed(lastKpsMetrics.ManiaSummary?.ColumnCounts, lastKpsMetrics.MaxKps);
            if (scratch != null)
                scratchText = scratch;

            updateKeyCount();
        }

        private void computeEzAnalysis()
        {
            if (Item == null)
                return;

            clearEzAnalysisBinding(resetDisplay: false);
            ezAnalysisCancellationSource = new CancellationTokenSource();

            ezAnalysisBindable = EzAnalysisCache.GetBindableAnalysis(Beatmap, ezAnalysisCancellationSource.Token, Select.SongSelect.DIFFICULTY_CALCULATION_DEBOUNCE);
            ezAnalysisBindable.BindValueChanged(result => updateKPS(result.NewValue), true);

            chartDanBindable = EzAnalysisCache.GetBindableChartDan(Beatmap, ezAnalysisCancellationSource.Token);
            chartDanBindable.BindValueChanged(verdict =>
            {
                lastChartDan = verdict.NewValue;
                if (Item?.IsVisible == true)
                {
                    foreach (var (_, dan) in skillsDans)
                        dan.ApplyChartDan(lastChartDan);
                }
            }, true);

            skillTagBindable = EzAnalysisCache.GetBindableSkillTags(Beatmap, ezAnalysisCancellationSource.Token);
            skillTagBindable.BindValueChanged(tags =>
            {
                lastSkillTags = tags.NewValue;
                if (Item?.IsVisible == true)
                {
                    foreach (var tag in displayTags)
                        tag.SetSkillTags(lastSkillTags);
                }
            }, true);
        }

        private void computeStarRating()
        {
            if (Item == null)
            {
                clearStarDifficultyBinding();
                return;
            }

            if (EzSongSelectOfficialReadout.ShowsStoredBaseline(Beatmap, Ruleset.Value, Mods.Value))
            {
                clearStarDifficultyBinding();
                paintStoredBaseline();
                return;
            }

            showingStoredBaseline = false;

            if (starDifficultyBindable != null && liveStarBeatmapId == Beatmap.ID)
            {
                var current = starDifficultyBindable.Value;
                if (current.PerformanceAttributes == null && current.Stars <= 0 && lastStarDifficulty.Stars > 0)
                    applyPanelDifficulty(lastStarDifficulty);
                else
                    applyPanelDifficulty(current);

                return;
            }

            clearStarDifficultyBinding();

            starDifficultyCancellationSource = new CancellationTokenSource();
            liveStarBeatmapId = Beatmap.ID;

            starDifficultyBindable = DifficultyCache.GetBindableDifficulty(Beatmap, starDifficultyCancellationSource.Token, Select.SongSelect.DIFFICULTY_CALCULATION_DEBOUNCE);
            starDifficultyBindable.BindValueChanged(starDifficulty =>
            {
                if (Item?.IsVisible == true)
                    applyPanelDifficulty(starDifficulty.NewValue);
            });
        }

        private StarDifficulty storedOfficialDifficulty()
        {
            double star = Beatmap.StarRating;
            double pp = Beatmap.PerformancePoints;

            if (storedOfficialOverride is { } fresher && fresher.Id == Beatmap.ID)
            {
                star = fresher.Star;
                pp = fresher.Pp;
            }

            return EzSongSelectOfficialReadout.FromColumns(star, pp);
        }

        private void paintStoredBaseline()
        {
            showingStoredBaseline = true;
            applyPanelDifficulty(storedOfficialDifficulty());
        }

        private void clearStarDifficultyBinding()
        {
            starDifficultyBindable?.UnbindAll();
            starDifficultyBindable = null;
            liveStarBeatmapId = null;
            showingStoredBaseline = false;

            starDifficultyCancellationSource?.Cancel();
            starDifficultyCancellationSource?.Dispose();
            starDifficultyCancellationSource = null;
        }

        private void applyPanelDifficulty(in StarDifficulty starDifficulty)
        {
            lastStarDifficulty = starDifficulty;

            foreach (var (star, _) in starNumberTexts)
                star.StarRating = starDifficulty.Stars;

            foreach (var counter in starCounters)
                counter.Current = (float)starDifficulty.Stars;

            updateDifficultyTint();
            updateEzDisplay();
        }

        private void applyHeldReadouts()
        {
            if (starDifficultyBindable?.Value.DifficultyAttributes != null)
                applyPanelDifficulty(starDifficultyBindable.Value);

            if (ezAnalysisBindable != null)
                updateKPS(ezAnalysisBindable.Value);

            if (chartDanBindable != null)
            {
                lastChartDan = chartDanBindable.Value;
                foreach (var (_, dan) in skillsDans)
                    dan.ApplyChartDan(lastChartDan);
            }

            if (skillTagBindable != null)
            {
                lastSkillTags = skillTagBindable.Value;
                foreach (var tag in displayTags)
                    tag.SetSkillTags(lastSkillTags);
            }
        }

        private void updateKeyCount()
        {
            if (Item == null || variantTexts.Count == 0)
                return;

            var rulesetInstance = Ruleset.Value.CreateInstance();

            if (rulesetInstance.GameplayVariants.Count() > 1)
            {
                string display = scratchText != null
                    ? $"[{scratchText}] "
                    : $"[{rulesetInstance.GetVariantName(rulesetInstance.GetVariantForBeatmap(Beatmap, Mods.Value))}] ";

                foreach (var variantText in variantTexts)
                {
                    variantText.Text = LocalisableString.Interpolate($"{display}");
                    variantText.Colour = Colour4.LightPink.ToLinear();
                }

                // Respect per-instance visibility after setting text.
                int idx = 0;
                foreach (var instance in CurrentTypeConfig.Components)
                {
                    if (idx >= activeInstances.Count)
                        break;

                    if (!string.Equals(activeInstances[idx].Id, instance.Id, StringComparison.Ordinal))
                        continue;

                    if (instance.Type == "KeyMode")
                        activeInstances[idx].Drawable.Alpha = instance.Visible ? 1 : 0;

                    idx++;
                }
            }
            else
            {
                foreach (var variantText in variantTexts)
                    variantText.Alpha = 0;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            if (subscribedToBeatmapInvalidation)
                BeatmapManager.OnInvalidated -= onWorkingBeatmapInvalidated;

            clearLocalRankSubscriptions();
            clearStarDifficultyBinding();
            clearEzAnalysisBinding(resetDisplay: false);
            base.Dispose(isDisposing);
        }

        public override MenuItem[] ContextMenuItems
        {
            get
            {
                if (Item == null)
                    return Array.Empty<MenuItem>();

                List<MenuItem> items = new List<MenuItem>();
                if (SongSelect != null)
                    items.AddRange(SongSelect.GetForwardActions(Beatmap));

                return items.ToArray();
            }
        }
    }

    /// <summary>
    /// 自定义分组难度卡（Grouped Beatmap）。
    /// </summary>
    public partial class EzCustomPanelBeatmap : EzCustomBeatmapCardPanelBase
    {
        public override EzSongSelectCardType CardType => EzSongSelectCardType.GroupedDifficulty;

        public EzCustomPanelBeatmap()
            : base(60f)
        {
        }
    }

    /// <summary>
    /// 自定义不展开独立卡（Flat BeatmapStandalone）。
    /// </summary>
    public partial class EzCustomPanelBeatmapStandalone : EzCustomBeatmapCardPanelBase
    {
        public override EzSongSelectCardType CardType => EzSongSelectCardType.FlatStandalone;

        public EzCustomPanelBeatmapStandalone()
            : base(20f)
        {
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Selected.BindValueChanged(s => Expanded.Value = s.NewValue, true);
        }
    }
}
