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
    /// Song Select 自定义卡片几何、间距、偏移与 PNG 缩放计算器。
    /// </summary>
    public static class EzCustomCardLayoutCalculator
    {
        public static float CalculatePanelHeight(EzSongSelectCardConfig config, bool grouped, object model)
        {
            return model switch
            {
                GroupDefinition => PanelGroup.HEIGHT,
                GroupedBeatmapSet => config.Grouped.Style.SetCardHeight,
                GroupedBeatmap => grouped ? config.Grouped.Style.DifficultyCardHeight : config.Flat.Style.SingleCardHeight,
                _ => CarouselItem.DEFAULT_HEIGHT,
            };
        }

        public static float CalculateSpacing(EzSongSelectCardConfig config, bool grouped, CarouselItem top, CarouselItem bottom)
        {
            if ((top.Model is GroupDefinition) ^ (bottom.Model is GroupDefinition))
                return BeatmapCarousel.SPACING * 2;

            if (top.Model is GroupDefinition && bottom.Model is GroupDefinition)
                return -BeatmapCarousel.SPACING;

            if (grouped)
            {
                var style = config.Grouped.Style;

                if (top.Model is GroupedBeatmapSet && bottom.Model is GroupedBeatmapSet)
                    return style.SpacingSetToSet;

                if (top.Model is GroupedBeatmapSet && bottom.Model is GroupedBeatmap)
                    return style.SpacingSetToDifficulty;

                if (top.Model is GroupedBeatmap && bottom.Model is GroupedBeatmap)
                    return style.SpacingDifficultyToDifficulty;

                if (top.Model is GroupedBeatmap && bottom.Model is GroupedBeatmapSet)
                    return style.SpacingDifficultyToSet;
            }
            else
            {
                return config.Flat.Style.SpacingSingleToSingle;
            }

            return BeatmapCarousel.SPACING;
        }

        public static float CalculateXOffset(EzSongSelectCardStyle style, float defaultXOffset, float distanceIndex)
        {
            return style.XOffsetMode switch
            {
                EzSongSelectCardXOffsetMode.None => style.XOffsetBase,
                EzSongSelectCardXOffsetMode.Linear => style.XOffsetBase + MathF.Abs(distanceIndex) * style.XOffsetFactor,
                EzSongSelectCardXOffsetMode.Parabolic => style.XOffsetBase + distanceIndex * distanceIndex * style.XOffsetFactor,
                _ => defaultXOffset,
            };
        }

        /// <summary>
        /// 底图 PNG 严格按目标卡片高度等比缩放（宽度随动并叠乘 <paramref name="scaleX"/>），绝不反向决定卡片高度。
        /// </summary>
        public static Vector2 CalculateBackgroundSize(float textureWidth, float textureHeight, float targetCardHeight, float scaleX)
        {
            if (textureWidth <= 0 || textureHeight <= 0 || targetCardHeight <= 0)
                return Vector2.Zero;

            float heightScale = targetCardHeight / textureHeight;
            float clampedScaleX = float.IsFinite(scaleX) && scaleX > 0 ? scaleX : 1f;
            return new Vector2(textureWidth * heightScale * clampedScaleX, targetCardHeight);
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

        public static EzSongSelectCardElementLayout GetElementLayout(EzSongSelectCardModeConfig modeConfig, string key, EzSongSelectCardElementLayout fallback)
        {
            if (modeConfig.Elements != null && modeConfig.Elements.TryGetValue(key, out EzSongSelectCardElementLayout? layout) && layout != null)
                return layout;

            return fallback;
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
                        results.Add($"{EzModifyPath.SONG_SELECT_PATH}/{relative}");
                }

                results.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return Array.Empty<string>();
            }

            return results;
        }

        public static Texture? LoadFromPath(string? path, Storage? storage, IRenderer? renderer)
        {
            if (string.IsNullOrWhiteSpace(path) || renderer == null)
                return null;

            string trimmed = path.Trim();
            string normalizedRelative = trimmed.Replace('\\', '/');

            try
            {
                Stream? stream = null;

                if (storage != null && storage.Exists(normalizedRelative))
                {
                    stream = storage.GetStream(normalizedRelative);
                }
                else if (storage != null && !string.Equals(trimmed, normalizedRelative, StringComparison.Ordinal) && storage.Exists(trimmed))
                {
                    stream = storage.GetStream(trimmed);
                }
                else if (Path.IsPathRooted(trimmed) && File.Exists(trimmed))
                {
                    stream = File.OpenRead(trimmed);
                }

                if (stream == null)
                    return null;

                using (stream)
                {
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
        protected Container CoverLayer { get; private set; } = null!;
        protected Sprite CustomBackgroundSprite { get; private set; } = null!;
        protected Box LampStrip { get; private set; } = null!;
        protected Container ElementsContainer { get; private set; } = null!;

        private string loadedBackgroundPath = string.Empty;
        private Texture? loadedBackgroundTexture;
        private bool subscribedToConfigChanged;

        protected abstract bool IsGroupedMode { get; }

        protected EzSongSelectCardConfig CurrentConfig => Carousel.CustomCardConfig;

        protected EzSongSelectCardModeConfig CurrentModeConfig => IsGroupedMode ? CurrentConfig.Grouped : CurrentConfig.Flat;

        protected EzSongSelectCardStyle CurrentStyle => CurrentModeConfig.Style;

        protected abstract float GetTargetCardHeight(EzSongSelectCardStyle style);

        protected EzCustomSongSelectPanelBase(float defaultPanelXOffset)
        {
            PanelXOffset = defaultPanelXOffset;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Height = GetTargetCardHeight(CurrentStyle);

            Content.Children = new Drawable[]
            {
                CardClipContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = CurrentStyle.CornerRadius,
                    Children = new Drawable[]
                    {
                        CardBackgroundBox = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(CurrentStyle.BackgroundColour, Color4.FromHsl(new Vector4(0.66f, 0.1f, 0.15f, 1f))),
                        },
                        CoverLayer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                        CustomBackgroundSprite = new Sprite
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Alpha = 0,
                        },
                        LampStrip = new Box
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            RelativeSizeAxes = Axes.Y,
                            Width = CurrentStyle.LampStripWidth,
                            Colour = Color4.Transparent,
                            Alpha = 0,
                        },
                        ElementsContainer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                    },
                },
            };

            BuildCustomContent(ElementsContainer, CoverLayer);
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

        protected abstract void BuildCustomContent(Container elementsContainer, Container coverLayer);

        protected virtual void ApplyCustomCardStyle()
        {
            var style = CurrentStyle;
            float targetHeight = GetTargetCardHeight(style);

            Height = targetHeight;
            TopLevelContent.CornerRadius = style.CornerRadius;
            CardClipContainer.CornerRadius = style.CornerRadius;
            CardBackgroundBox.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(
                style.BackgroundColour,
                EzCustomCardLayoutCalculator.ParseColourOrDefault(EzSongSelectCardStyle.DEFAULT_BACKGROUND_COLOUR, Color4.Black));

            LampStrip.Width = style.LampStripWidth;

            updateCustomBackgroundLayer(style, targetHeight);
            updateCoverLayerTransform(style);
            ApplyElementLayouts(CurrentModeConfig);
        }

        private void updateCustomBackgroundLayer(EzSongSelectCardStyle style, float targetHeight)
        {
            string requestedPath = style.CustomBackgroundPath ?? string.Empty;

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

            CustomBackgroundSprite.Size = EzCustomCardLayoutCalculator.CalculateBackgroundSize(
                loadedBackgroundTexture.Width,
                loadedBackgroundTexture.Height,
                targetHeight,
                style.BackgroundScaleX);
            CustomBackgroundSprite.X = style.BackgroundOffsetX;
            CustomBackgroundSprite.Colour = EzCustomCardLayoutCalculator.ParseColourOrDefault(style.TintColour, Color4.White);
            CustomBackgroundSprite.Alpha = 1;
        }

        private void updateCoverLayerTransform(EzSongSelectCardStyle style)
        {
            CoverLayer.X = style.CoverOffsetX;
            CoverLayer.Scale = new Vector2(Math.Max(0.1f, style.CoverScaleX), 1f);
        }

        protected abstract void ApplyElementLayouts(EzSongSelectCardModeConfig modeConfig);

        protected void ApplyLampColour(ScoreRank? rank)
        {
            if (rank == null || CurrentStyle.LampStripWidth <= 0)
            {
                LampStrip.Alpha = 0;
                LampStrip.Colour = Color4.Transparent;
                return;
            }

            LampStrip.Colour = CurrentConfig.GetRankLampColour(rank.Value);
            LampStrip.Alpha = 1;
        }

        protected static void ApplyElementLayout(Drawable drawable, EzSongSelectCardElementLayout layout, Action<float>? applySize = null)
        {
            drawable.Anchor = EzSongSelectCardConfig.NormalizeAnchor(layout.Anchor);
            drawable.Origin = EzSongSelectCardConfig.NormalizeAnchor(layout.Origin);
            drawable.Position = new Vector2(layout.X, layout.Y);
            applySize?.Invoke(layout.Size);
            drawable.Alpha = layout.Visible ? 1 : 0;
        }

        protected override void Update()
        {
            base.Update();

            var style = CurrentStyle;

            if (style.XOffsetMode != EzSongSelectCardXOffsetMode.Default && Item != null)
            {
                float targetHeight = Math.Max(1f, GetTargetCardHeight(style));
                double selectedY = Carousel.CurrentSelectionYPosition;
                float distanceIndex = (float)((Item.CarouselYPosition - selectedY) / targetHeight);
                float targetX = EzCustomCardLayoutCalculator.CalculateXOffset(style, TopLevelContent.X, distanceIndex);
                TopLevelContent.X = targetX;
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

        /// <summary>
        /// 仅用于测试核验当前底图 PNG 层实际尺寸。
        /// </summary>
        internal Vector2 CustomBackgroundDisplaySize => CustomBackgroundSprite.Size;

        /// <summary>
        /// 仅用于测试核验当前点灯色带颜色与可见度。
        /// </summary>
        internal (Color4 Colour, float Alpha, float Width) LampStripState => (LampStrip.Colour, LampStrip.Alpha, LampStrip.Width);

        /// <summary>
        /// 仅用于测试核验当前自定义背景贴图是否存在。
        /// </summary>
        internal bool HasCustomBackgroundTexture => loadedBackgroundTexture != null;
    }

    /// <summary>
    /// 自定义分组曲包标题卡（Grouped BeatmapSet）。
    /// </summary>
    public partial class EzCustomPanelBeatmapSet : EzCustomSongSelectPanelBase
    {
        public Bindable<HashSet<BeatmapInfo>?> VisibleBeatmaps { get; } = new Bindable<HashSet<BeatmapInfo>?>();

        private PanelSetBackground setBackground = null!;
        private ScheduledDelegate? scheduledBackgroundRetrieval;

        private OsuSpriteText titleText = null!;
        private OsuSpriteText artistText = null!;
        private Container statusPillSlot = null!;
        private BeatmapSetOnlineStatusPill statusPill = null!;
        private Container spreadDisplaySlot = null!;
        private PanelBeatmapSet.SpreadDisplay spreadDisplay = null!;

        /// <summary>
        /// 仅用于测试核验外层槽位显隐与内层数据刷新隔离。
        /// </summary>
        internal Container StatusPillSlot => statusPillSlot;

        /// <summary>
        /// 仅用于测试触发状态胶囊数据刷新。
        /// </summary>
        internal BeatmapSetOnlineStatusPill StatusPill => statusPill;

        /// <summary>
        /// 仅用于测试核验外层槽位显隐与内层数据刷新隔离。
        /// </summary>
        internal Container SpreadDisplaySlot => spreadDisplaySlot;

        /// <summary>
        /// 仅用于测试触发难度分布条数据刷新。
        /// </summary>
        internal PanelBeatmapSet.SpreadDisplay SpreadDisplay => spreadDisplay;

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

        protected override bool IsGroupedMode => true;

        protected override float GetTargetCardHeight(EzSongSelectCardStyle style) => style.SetCardHeight;

        public EzCustomPanelBeatmapSet()
            : base(20f)
        {
        }

        protected override void BuildCustomContent(Container elementsContainer, Container coverLayer)
        {
            coverLayer.Child = setBackground = new PanelSetBackground();

            elementsContainer.Children = new Drawable[]
            {
                titleText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Heading1.With(typeface: Typeface.TitleAlternate),
                },
                artistText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                },
                statusPillSlot = new Container
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    AutoSizeAxes = Axes.Both,
                    Child = statusPill = new BeatmapSetOnlineStatusPill
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        TextSize = OsuFont.Style.Caption2.Size,
                        Animated = false,
                    },
                },
                spreadDisplaySlot = new Container
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    AutoSizeAxes = Axes.Both,
                    Child = spreadDisplay = new PanelBeatmapSet.SpreadDisplay
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        VisibleBeatmaps = { BindTarget = VisibleBeatmaps },
                    },
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Expanded.BindValueChanged(_ => spreadDisplay.Expanded.Value = Expanded.Value, true);
        }

        protected override void ApplyElementLayouts(EzSongSelectCardModeConfig modeConfig)
        {
            ApplyElementLayout(titleText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Title", new EzSongSelectCardElementLayout(true, 16f, 8f, 20f, Anchor.TopLeft, Anchor.TopLeft)),
                size => titleText.Font = OsuFont.Style.Heading1.With(typeface: Typeface.TitleAlternate, size: size));
            ApplyElementLayout(artistText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Artist", new EzSongSelectCardElementLayout(true, 16f, 32f, 14f, Anchor.TopLeft, Anchor.TopLeft)),
                size => artistText.Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold, size: size));
            ApplyElementLayout(statusPillSlot, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Status", new EzSongSelectCardElementLayout(true, 16f, -8f, 11f, Anchor.BottomLeft, Anchor.BottomLeft)),
                size => statusPillSlot.Scale = new Vector2(Math.Max(0.2f, size / OsuFont.Style.Caption2.Size)));
            ApplyElementLayout(spreadDisplaySlot, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Spread", new EzSongSelectCardElementLayout(true, -16f, -8f, 12f, Anchor.BottomRight, Anchor.BottomRight)));
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();

            var beatmapSet = groupedBeatmapSet.BeatmapSet;

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = Scheduler.AddDelayed(s =>
            {
                if (Item == null)
                    return;

                setBackground.Beatmap = beatmaps.GetWorkingBeatmapIfNotCached(s.Beatmaps.MinBy(b => b.OnlineID));
            }, beatmapSet, BackgroundRetrievalDelayMs);

            titleText.Text = new RomanisableString(beatmapSet.Metadata.TitleUnicode, beatmapSet.Metadata.Title);
            artistText.Text = new RomanisableString(beatmapSet.Metadata.ArtistUnicode, beatmapSet.Metadata.Artist);
            statusPill.Status = beatmapSet.Status;
            spreadDisplay.BeatmapSet.Value = beatmapSet;
        }

        protected override void FreeAfterUse()
        {
            base.FreeAfterUse();

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = null;
            setBackground.Beatmap = null;
            spreadDisplay.BeatmapSet.Value = null;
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
    /// 含谱面读数与成绩点灯的自定义卡片基类（用于分组难度卡与不展开独立卡）。
    /// </summary>
    public abstract partial class EzCustomBeatmapCardPanelBase : EzCustomSongSelectPanelBase
    {
        protected PanelLocalRankDisplay LocalRank { get; private set; } = null!;
        protected Container SkillsDanSlot { get; private set; } = null!;
        protected EzDisplaySkillsDan SkillsDan { get; private set; } = null!;
        protected OsuSpriteText VariantText { get; private set; } = null!;
        protected OsuSpriteText DifficultyText { get; private set; } = null!;
        protected OsuSpriteText AuthorText { get; private set; } = null!;
        protected EzStarNumberText StarNumberText { get; private set; } = null!;
        protected StarCounter StarCounterDisplay { get; private set; } = null!;
        protected EzDisplaySR DisplaySR { get; private set; } = null!;
        protected EzDisplayPP DisplayPP { get; private set; } = null!;
        protected EzDisplayKps DisplayKps { get; private set; } = null!;
        protected EzDisplayTag DisplayTag { get; private set; } = null!;
        protected OsuSpriteText BpmText { get; private set; } = null!;
        protected OsuSpriteText LengthText { get; private set; } = null!;

        protected OsuSpriteText? TitleText { get; set; }
        protected OsuSpriteText? ArtistText { get; set; }
        protected Container? StatusPillSlot { get; set; }
        protected BeatmapSetOnlineStatusPill? StatusPill { get; set; }
        protected PanelSetBackground? BeatmapCoverBackground { get; set; }

        /// <summary>
        /// 仅用于测试核验段位外层槽位显隐与内层数据刷新隔离。
        /// </summary>
        internal Container DanSlot => SkillsDanSlot;

        /// <summary>
        /// 仅用于测试触发段位组件数据刷新。
        /// </summary>
        internal EzDisplaySkillsDan DanDisplay => SkillsDan;

        /// <summary>
        /// 仅用于测试核验独立卡状态胶囊外层槽位显隐。
        /// </summary>
        internal Container? StatusSlot => StatusPillSlot;

        /// <summary>
        /// 仅用于测试触发独立卡状态胶囊数据刷新。
        /// </summary>
        internal BeatmapSetOnlineStatusPill? StatusDisplay => StatusPill;

        private IBindable<StarDifficulty>? starDifficultyBindable;
        private CancellationTokenSource? starDifficultyCancellationSource;
        private StarDifficulty lastStarDifficulty;

        private IBindable<EzAnalysisResult>? ezAnalysisBindable;
        private IBindable<EzChartDanVerdict?>? chartDanBindable;
        private IBindable<EzSkillTag[]>? skillTagBindable;
        private CancellationTokenSource? ezAnalysisCancellationSource;
        private bool readoutsWereVisible;

        private Bindable<string> gameThemeName = null!;
        private string? starThemeOverride;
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
        protected ISongSelect? SongSelect { get; private set; }

        [Resolved(canBeNull: true)]
        private IPanelAccentColourProvider? accentColourProvider { get; set; }

        [Resolved]
        private OverlayColourProvider colourProvider { get; set; } = null!;

        protected BeatmapInfo Beatmap => ((GroupedBeatmap)Item!.Model).Beatmap;

        private bool supportsEzAnalysis => EzSSRUnit.SupportsRuleset(Ruleset.Value.OnlineID);

        protected EzCustomBeatmapCardPanelBase(float defaultPanelXOffset)
            : base(defaultPanelXOffset)
        {
        }

        protected override void BuildCustomContent(Container elementsContainer, Container coverLayer)
        {
            BuildExtraCoverLayer(coverLayer);
            BuildExtraHeaderElements(elementsContainer);

            elementsContainer.AddRange(new Drawable[]
            {
                LocalRank = new PanelLocalRankDisplay
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                },
                SkillsDanSlot = new Container
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    AutoSizeAxes = Axes.Both,
                    Child = SkillsDan = new EzDisplaySkillsDan
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        LayoutDirection = FillDirection.Horizontal,
                        PreferDanImage = true,
                        Alpha = 0,
                    },
                },
                VariantText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                    Alpha = 0,
                },
                DifficultyText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                },
                AuthorText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                },
                StarNumberText = new EzStarNumberText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                },
                StarCounterDisplay = new StarCounter
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Scale = new Vector2(0.4f),
                },
                DisplaySR = new EzDisplaySR(null, StarRatingDisplaySize.Small, animated: true)
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Scale = new Vector2(0.875f),
                },
                DisplayPP = new EzDisplayPP(StarRatingDisplaySize.Small)
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Scale = new Vector2(0.875f),
                },
                DisplayKps = new EzDisplayKps
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Scale = new Vector2(0.875f),
                },
                DisplayTag = new EzDisplayTag
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Alpha = 0.9f,
                },
                BpmText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Numeric.With(size: 12f),
                },
                LengthText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Numeric.With(size: 12f),
                },
            });
        }

        protected virtual void BuildExtraCoverLayer(Container coverLayer)
        {
        }

        protected virtual void BuildExtraHeaderElements(Container elementsContainer)
        {
        }

        protected override void LoadComplete()
        {
            AuthorText.Colour = colourProvider.Content2;
            gameThemeName = EzConfig.GetBindable<string>(Ez2Setting.GameThemeName);
            gameThemeName.BindValueChanged(onGlobalGameThemeChanged, true);

            LocalRank.Rank.BindValueChanged(e => ApplyLampColour(e.NewValue), true);

            base.LoadComplete();

            Ruleset.BindValueChanged(_ =>
            {
                scratchText = null;
                DisplayKps.SetKpsMetrics(EzSongSelectAnalysisDisplay.EMPTY);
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
                    DisplayKps.SetKpsMetrics(EzSongSelectAnalysisDisplay.EMPTY);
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

            applyStarGlyphSettings(CurrentModeConfig);
            StarNumberText.UseDynamicColour.Value = CurrentConfig.UseDynamicStarRatingColour;
            ApplyLampColour(LocalRank.CurrentRank);
        }

        private void onGlobalGameThemeChanged(ValueChangedEvent<string> e)
        {
            if (string.IsNullOrWhiteSpace(starThemeOverride))
                StarNumberText.ThemeName.Value = e.NewValue;
        }

        private void applyStarGlyphSettings(EzSongSelectCardModeConfig modeConfig)
        {
            // 绑定契约："StarRating" 绑定 EzStarNumberText（星级数字及其私有字形属性）；"Difficulty" 绑定难度名文本。
            EzSongSelectCardElementLayout? starLayout = modeConfig.Elements != null && modeConfig.Elements.TryGetValue("StarRating", out var found)
                ? found
                : null;

            StarNumberText.UseThemeGlyphs.Value = starLayout?.UseThemeGlyphs ?? true;
            starThemeOverride = string.IsNullOrWhiteSpace(starLayout?.ThemeName) ? null : starLayout.ThemeName.Trim();
            StarNumberText.ThemeName.Value = starThemeOverride ?? gameThemeName.Value;
        }

        protected override void ApplyElementLayouts(EzSongSelectCardModeConfig modeConfig)
        {
            if (TitleText != null)
            {
                ApplyElementLayout(TitleText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Title", new EzSongSelectCardElementLayout(true, 16f, 8f, 20f, Anchor.TopLeft, Anchor.TopLeft)),
                    size => TitleText.Font = OsuFont.Style.Heading2.With(typeface: Typeface.TitleAlternate, weight: FontWeight.Bold, size: size));
            }

            if (ArtistText != null)
            {
                ApplyElementLayout(ArtistText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Artist", new EzSongSelectCardElementLayout(true, 16f, 32f, 14f, Anchor.TopLeft, Anchor.TopLeft)),
                    size => ArtistText.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold, size: size));
            }

            if (StatusPillSlot != null)
            {
                ApplyElementLayout(StatusPillSlot, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Status", new EzSongSelectCardElementLayout(true, 16f, -8f, 11f, Anchor.BottomLeft, Anchor.BottomLeft)),
                    size => StatusPillSlot.Scale = new Vector2(Math.Max(0.2f, size / OsuFont.Style.Caption2.Size)));
            }

            ApplyElementLayout(LocalRank, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "LocalRank", new EzSongSelectCardElementLayout(true, 12f, 0f, 24f, Anchor.CentreLeft, Anchor.CentreLeft)),
                size => LocalRank.Scale = new Vector2(Math.Max(0.2f, size / 24f)));

            ApplyElementLayout(SkillsDanSlot, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Dan", new EzSongSelectCardElementLayout(true, 48f, 6f, 20f, Anchor.TopLeft, Anchor.TopLeft)),
                size => SkillsDanSlot.Scale = new Vector2(Math.Max(0.2f, size / 24f)));

            ApplyElementLayout(VariantText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "KeyMode", new EzSongSelectCardElementLayout(true, -120f, -8f, 12f, Anchor.BottomRight, Anchor.BottomRight)),
                size => VariantText.Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold, size: size));

            // 绑定契约："Difficulty" 为难度名文本；"StarRating" 为星级数字（见 applyStarGlyphSettings）。
            ApplyElementLayout(DifficultyText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Difficulty", new EzSongSelectCardElementLayout(true, 84f, 8f, 16f, Anchor.TopLeft, Anchor.TopLeft)),
                size => DifficultyText.Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold, size: size));

            ApplyElementLayout(AuthorText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Creator", new EzSongSelectCardElementLayout(true, 84f, -8f, 12f, Anchor.BottomLeft, Anchor.BottomLeft)),
                size => AuthorText.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold, size: size));

            ApplyElementLayout(StarNumberText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "StarRating", new EzSongSelectCardElementLayout(true, -16f, 0f, 16f, Anchor.CentreRight, Anchor.CentreRight, useThemeGlyphs: true, themeName: null)),
                size => StarNumberText.FontSize = size);

            ApplyElementLayout(StarCounterDisplay, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "StarCounter", new EzSongSelectCardElementLayout(false, -16f, -26f, 14f, Anchor.BottomRight, Anchor.BottomRight)),
                size => StarCounterDisplay.Scale = new Vector2(Math.Max(0.15f, size / 35f)));

            ApplyElementLayout(DisplaySR, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "SR", new EzSongSelectCardElementLayout(false, -96f, 8f, 14f, Anchor.TopRight, Anchor.TopRight)),
                size => DisplaySR.Scale = new Vector2(Math.Max(0.2f, size / 16f)));

            ApplyElementLayout(DisplayPP, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "PP", new EzSongSelectCardElementLayout(false, -160f, 8f, 14f, Anchor.TopRight, Anchor.TopRight)),
                size => DisplayPP.Scale = new Vector2(Math.Max(0.2f, size / 16f)));

            ApplyElementLayout(DisplayKps, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "KPS", new EzSongSelectCardElementLayout(false, -224f, 8f, 14f, Anchor.TopRight, Anchor.TopRight)),
                size => DisplayKps.Scale = new Vector2(Math.Max(0.2f, size / 16f)));

            ApplyElementLayout(DisplayTag, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Tags", new EzSongSelectCardElementLayout(false, 200f, -8f, 12f, Anchor.BottomLeft, Anchor.BottomLeft)),
                size => DisplayTag.Scale = new Vector2(Math.Max(0.2f, size / 14f)));

            ApplyElementLayout(BpmText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Bpm", new EzSongSelectCardElementLayout(false, -16f, 8f, 12f, Anchor.TopRight, Anchor.TopRight)),
                size => BpmText.Font = OsuFont.Numeric.With(size: size));

            ApplyElementLayout(LengthText, EzCustomCardLayoutCalculator.GetElementLayout(modeConfig, "Length", new EzSongSelectCardElementLayout(false, -16f, -8f, 12f, Anchor.BottomRight, Anchor.BottomRight)),
                size => LengthText.Font = OsuFont.Numeric.With(size: size));
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();

            LocalRank.Beatmap = Beatmap;
            DifficultyText.Text = Beatmap.DifficultyName;
            AuthorText.Text = BeatmapsetsStrings.ShowDetailsMappedBy(Beatmap.Metadata.Author.Username);
            BpmText.Text = $"{Beatmap.BPM:0.#} BPM";
            LengthText.Text = EzCustomCardLayoutCalculator.FormatLength(Beatmap.Length);

            DisplayKps.SetKpsMetrics(EzSongSelectAnalysisDisplay.EMPTY);

            computeStarRating();
            updateKeyCount();

            DisplayTag.SetBeatmapMetadata(Beatmap);
            updateEzDisplay();
            computeEzAnalysis();
        }

        protected override void FreeAfterUse()
        {
            base.FreeAfterUse();

            LocalRank.Beatmap = null;
            ApplyLampColour(null);
            clearStarDifficultyBinding();
            lastStarDifficulty = default;
            storedOfficialOverride = null;
            storedReloadGeneration++;
            clearEzAnalysisBinding();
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

            var diffColour = accentColourProvider?.GetAccentColourFor(Beatmap);
            if (diffColour != null && AccentColour != diffColour)
                AccentColour = diffColour;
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

            DisplaySR.Current.Value = values.SkillStar;
            DisplayPP.Current.Value = values.PerformancePoints;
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

            SkillsDan.ApplyChartDan(null);
            DisplayTag.SetBeatmapMetadata(null);
            DisplayTag.SetSkillTags([]);
            scratchText = null;
            DisplaySR.Current.Value = null;
            DisplayKps.SetKpsMetrics(EzSongSelectAnalysisDisplay.EMPTY);
            DisplayPP.Current.Value = null;
        }

        private void updateKPS(EzAnalysisResult ezAnalysisResult)
        {
            if (Item == null || !Item.IsVisible)
                return;

            updateEzDisplay();

            if (!EzSongSelectAnalysisDisplay.ShouldApplyPanelKpsUpdate(ezAnalysisResult, Mods.Value))
                return;

            var metrics = EzSongSelectAnalysisDisplay.Resolve(Beatmap, ezAnalysisResult, Mods.Value);
            DisplayKps.SetKpsMetrics(metrics);
            updateEzDisplay();

            if (!supportsEzAnalysis || !Beatmap.SupportsSunnyStarRating())
                return;

            string? scratch = EzBeatmapCalculator.GetScratchFromPrecomputed(metrics.ManiaSummary?.ColumnCounts, metrics.MaxKps);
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
                if (Item?.IsVisible == true)
                    SkillsDan.ApplyChartDan(verdict.NewValue);
            }, true);

            skillTagBindable = EzAnalysisCache.GetBindableSkillTags(Beatmap, ezAnalysisCancellationSource.Token);
            skillTagBindable.BindValueChanged(tags =>
            {
                if (Item?.IsVisible == true)
                    DisplayTag.SetSkillTags(tags.NewValue);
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
            StarNumberText.StarRating = starDifficulty.Stars;
            StarCounterDisplay.Current = (float)starDifficulty.Stars;
            updateEzDisplay();
        }

        private void applyHeldReadouts()
        {
            if (starDifficultyBindable?.Value.DifficultyAttributes != null)
                applyPanelDifficulty(starDifficultyBindable.Value);

            if (ezAnalysisBindable != null)
                updateKPS(ezAnalysisBindable.Value);

            if (chartDanBindable != null)
                SkillsDan.ApplyChartDan(chartDanBindable.Value);

            if (skillTagBindable != null)
                DisplayTag.SetSkillTags(skillTagBindable.Value);
        }

        private void updateKeyCount()
        {
            if (Item == null)
                return;

            var rulesetInstance = Ruleset.Value.CreateInstance();

            if (rulesetInstance.GameplayVariants.Count() > 1)
            {
                if (scratchText != null)
                {
                    VariantText.Alpha = CurrentModeConfig.Elements.TryGetValue("KeyMode", out var kl) && !kl.Visible ? 0 : 1;
                    VariantText.Text = LocalisableString.Interpolate($"[{scratchText}] ");
                    VariantText.Colour = Colour4.LightPink.ToLinear();
                    return;
                }

                int variant = rulesetInstance.GetVariantForBeatmap(Beatmap, Mods.Value);
                VariantText.Alpha = CurrentModeConfig.Elements.TryGetValue("KeyMode", out var layout) && !layout.Visible ? 0 : 1;
                VariantText.Text = LocalisableString.Interpolate($"[{rulesetInstance.GetVariantName(variant)}] ");
                VariantText.Colour = Colour4.LightPink.ToLinear();
            }
            else
                VariantText.Alpha = 0;
        }

        protected override void Dispose(bool isDisposing)
        {
            if (subscribedToBeatmapInvalidation)
                BeatmapManager.OnInvalidated -= onWorkingBeatmapInvalidated;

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
        protected override bool IsGroupedMode => true;

        protected override float GetTargetCardHeight(EzSongSelectCardStyle style) => style.DifficultyCardHeight;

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
        private ScheduledDelegate? scheduledBackgroundRetrieval;

        protected override bool IsGroupedMode => false;

        protected override float GetTargetCardHeight(EzSongSelectCardStyle style) => style.SingleCardHeight;

        public EzCustomPanelBeatmapStandalone()
            : base(20f)
        {
        }

        protected override void BuildExtraCoverLayer(Container coverLayer)
        {
            coverLayer.Child = BeatmapCoverBackground = new PanelSetBackground();
        }

        protected override void BuildExtraHeaderElements(Container elementsContainer)
        {
            elementsContainer.AddRange(new Drawable[]
            {
                TitleText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Heading2.With(typeface: Typeface.TitleAlternate, weight: FontWeight.Bold),
                },
                ArtistText = new OsuSpriteText
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold),
                },
                StatusPillSlot = new Container
                {
                    Anchor = Anchor.TopLeft,
                    Origin = Anchor.TopLeft,
                    AutoSizeAxes = Axes.Both,
                    Child = StatusPill = new BeatmapSetOnlineStatusPill
                    {
                        Anchor = Anchor.TopLeft,
                        Origin = Anchor.TopLeft,
                        TextSize = OsuFont.Style.Caption2.Size,
                        Animated = false,
                    },
                },
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            Selected.BindValueChanged(s => Expanded.Value = s.NewValue, true);
        }

        protected override void PrepareForUse()
        {
            base.PrepareForUse();

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = Scheduler.AddDelayed(b =>
            {
                if (Item == null)
                    return;

                if (BeatmapCoverBackground != null)
                    BeatmapCoverBackground.Beatmap = BeatmapManager.GetWorkingBeatmapIfNotCached(b);
            }, Beatmap, BackgroundRetrievalDelayMs);

            if (TitleText != null)
                TitleText.Text = new RomanisableString(Beatmap.Metadata.TitleUnicode, Beatmap.Metadata.Title);

            if (ArtistText != null)
                ArtistText.Text = new RomanisableString(Beatmap.Metadata.ArtistUnicode, Beatmap.Metadata.Artist);

            if (StatusPill != null)
                StatusPill.Status = Beatmap.Status;
        }

        protected override void FreeAfterUse()
        {
            base.FreeAfterUse();

            scheduledBackgroundRetrieval?.Cancel();
            scheduledBackgroundRetrieval = null;
            if (BeatmapCoverBackground != null)
                BeatmapCoverBackground.Beatmap = null;
        }
    }
}
