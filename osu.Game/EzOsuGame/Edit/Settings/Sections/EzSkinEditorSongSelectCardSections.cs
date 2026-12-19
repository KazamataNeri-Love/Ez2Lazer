// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Platform;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Localization;
using osu.Game.EzOsuGame.Overlays;
using osu.Game.EzOsuGame.Screens;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays.Settings;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Edit.Settings.Sections
{
    /// <summary>
    /// 谱面卡片编辑与预览形式。
    /// </summary>
    public enum EzSongSelectCardPreviewMode
    {
        GroupedSet,
        GroupedDifficulty,
        FlatSingle,
    }

    /// <summary>
    /// 谱面布局 X 轴偏移编辑目标模式。
    /// </summary>
    public enum EzSongSelectCardLayoutMode
    {
        Grouped,
        Flat,
    }

    /// <summary>
    /// 选歌卡片可编辑组件目录（明确区分 <c>StarRating</c> 星级数字与 <c>Difficulty</c> 难度名称）。
    /// </summary>
    public static class EzSongSelectCardElementCatalog
    {
        public const string KEY_STAR_RATING = "StarRating";
        public const string KEY_DIFFICULTY = "Difficulty";

        public sealed record Entry(string Key, string DisplayName, bool IsSetCard, bool IsBeatmapCard);

        public static readonly Entry[] ALL =
        {
            new Entry("Title", "歌曲标题 (Title)", true, true),
            new Entry("Artist", "艺术家 (Artist)", true, true),
            new Entry("Status", "谱面状态 (Status)", true, true),
            new Entry("Spread", "难度分布条 (Spread)", true, false),
            new Entry("LocalRank", "本地评级 (LocalRank)", false, true),
            new Entry("Dan", "段位图标 (Dan)", false, true),
            new Entry(KEY_DIFFICULTY, "难度名称 (Difficulty)", false, true),
            new Entry("Creator", "谱师 (Creator)", false, true),
            new Entry("KeyMode", "键位数 (KeyMode)", false, true),
            new Entry(KEY_STAR_RATING, "星级数字 (StarRating)", false, true),
            new Entry("Bpm", "BPM", false, true),
            new Entry("Length", "时长 (Length)", false, true),
            new Entry("StarCounter", "星数图标 (StarCounter)", false, true),
            new Entry("SR", "SR 读数", false, true),
            new Entry("PP", "PP 读数", false, true),
            new Entry("KPS", "KPS 读数", false, true),
            new Entry("Tags", "技能标签 (Tags)", false, true),
        };

        public static IEnumerable<Entry> ForPreviewMode(EzSongSelectCardPreviewMode mode) => mode switch
        {
            EzSongSelectCardPreviewMode.GroupedSet => ALL.Where(e => e.IsSetCard),
            _ => ALL.Where(e => e.IsBeatmapCard),
        };

        public static string GetDisplayName(string key) =>
            ALL.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.Ordinal))?.DisplayName ?? key;
    }

    /// <summary>
    /// 谱面卡片编辑场景共享内存态（直连全局 <see cref="EzSongSelectCardConfigStorage"/>，不写入 EzSkin.json）。
    /// </summary>
    public static class EzSongSelectCardEditorState
    {
        private static EzSongSelectCardConfig currentConfig = new EzSongSelectCardConfig();
        private static bool loaded;

        public static EzSongSelectCardPreviewMode PreviewMode { get; private set; } = EzSongSelectCardPreviewMode.GroupedDifficulty;

        public static string SelectedElementKey { get; private set; } = EzSongSelectCardElementCatalog.KEY_STAR_RATING;

        public static ScoreRank PreviewRank { get; private set; } = ScoreRank.S;

        public static event Action<EzSongSelectCardConfig>? ConfigChanged;

        public static event Action<EzSongSelectCardPreviewMode>? PreviewModeChanged;

        public static event Action<string>? SelectionChanged;

        public static event Action<ScoreRank>? PreviewRankChanged;

        public static EzSongSelectCardConfig EnsureLoaded(Storage storage)
        {
            if (!loaded)
            {
                currentConfig = EzSongSelectCardConfigStorage.Load(storage);
                loaded = true;
            }

            return currentConfig;
        }

        public static EzSongSelectCardConfig CurrentConfig => currentConfig;

        public static EzSongSelectCardModeConfig GetModeConfig(EzSongSelectCardConfig config, EzSongSelectCardPreviewMode mode) =>
            mode == EzSongSelectCardPreviewMode.FlatSingle ? config.Flat : config.Grouped;

        public static EzSongSelectCardElementLayout EnsureElementLayout(EzSongSelectCardModeConfig modeConfig, string key)
        {
            modeConfig.Elements ??= EzSongSelectCardModeConfig.CreateDefaultElements();

            if (!modeConfig.Elements.TryGetValue(key, out EzSongSelectCardElementLayout? layout) || layout == null)
            {
                var defaults = EzSongSelectCardModeConfig.CreateDefaultElements();
                layout = defaults.TryGetValue(key, out var def) ? def.Clone() : new EzSongSelectCardElementLayout(true, 16f, 16f, 16f);
                modeConfig.Elements[key] = layout;
            }

            return layout;
        }

        public static void SetPreviewMode(EzSongSelectCardPreviewMode mode)
        {
            if (PreviewMode == mode)
                return;

            PreviewMode = mode;
            PreviewModeChanged?.Invoke(mode);

            var validEntries = EzSongSelectCardElementCatalog.ForPreviewMode(mode).ToList();
            if (validEntries.All(e => !string.Equals(e.Key, SelectedElementKey, StringComparison.Ordinal)) && validEntries.Count > 0)
                SelectElement(validEntries[0].Key);
        }

        public static void SelectElement(string key)
        {
            if (string.Equals(SelectedElementKey, key, StringComparison.Ordinal))
                return;

            SelectedElementKey = key;
            SelectionChanged?.Invoke(key);
        }

        public static void SetPreviewRank(ScoreRank rank)
        {
            if (PreviewRank == rank)
                return;

            PreviewRank = rank;
            PreviewRankChanged?.Invoke(rank);
        }

        public static void MutateAndSave(Storage storage, Action<EzSongSelectCardConfig> mutator, bool persist = true)
        {
            var config = EnsureLoaded(storage);
            mutator(config);
            config.Normalize();

            if (persist)
                EzSongSelectCardConfigStorage.Save(storage, config);

            ConfigChanged?.Invoke(config);
        }
    }

    /// <summary>
    /// 选歌卡片「组件布局」小节：组件库 Card 列表、当前选中组件 X/Y/Size 与星级数字私有属性。
    /// </summary>
    public partial class EzSongSelectCardComponentsSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<EzSongSelectCardPreviewMode> previewModeBindable = new Bindable<EzSongSelectCardPreviewMode>(EzSongSelectCardEditorState.PreviewMode);
        private readonly BindableBool elementVisibleBindable = new BindableBool(true);
        private readonly BindableFloat elementXBindable = new BindableFloat { MinValue = -600f, MaxValue = 600f, Precision = 1f };
        private readonly BindableFloat elementYBindable = new BindableFloat { MinValue = -300f, MaxValue = 300f, Precision = 1f };
        private readonly BindableFloat elementSizeBindable = new BindableFloat { MinValue = EzSongSelectCardConfig.MIN_ELEMENT_SIZE, MaxValue = 120f, Precision = 0.5f };
        private readonly Bindable<Anchor> elementAnchorBindable = new Bindable<Anchor>(Anchor.TopLeft);
        private readonly Bindable<Anchor> elementOriginBindable = new Bindable<Anchor>(Anchor.TopLeft);
        private readonly BindableBool useThemeGlyphsBindable = new BindableBool(true);
        private readonly Bindable<string> themeNameBindable = new Bindable<string>(string.Empty);
        private readonly BindableBool dynamicStarColourBindable = new BindableBool(true);

        private FillFlowContainer cardLibraryFlow = null!;
        private OsuSpriteText selectedLabel = null!;
        private FillFlowContainer starGlyphPropsContainer = null!;
        private EzFastOptionalStringDropdown themeDropdown = null!;
        private bool suppressWrite;

        public EzSongSelectCardComponentsSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_COMPONENTS)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);
            EzGameThemeCandidates.Refresh(storage);

            var customCardEnabled = ezConfig.GetBindable<bool>(Ez2Setting.SongSelectCustomCardEnabled);

            Children = new Drawable[]
            {
                new SettingsCheckbox
                {
                    LabelText = "启用自定义谱面卡片",
                    Current = customCardEnabled,
                },
                new EzFastSettingsEnumDropdown<EzSongSelectCardPreviewMode>
                {
                    LabelText = "编辑与预览形式",
                    Current = previewModeBindable,
                },
                new OsuSpriteText
                {
                    RelativeSizeAxes = Axes.X,
                    Text = "组件库（点击启用并选中）",
                    Font = OsuFont.Default.With(size: 13, weight: FontWeight.SemiBold),
                    Colour = Color4.White.Opacity(0.85f),
                },
                cardLibraryFlow = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Full,
                    Spacing = new Vector2(6),
                },
                new Box
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 1,
                    Colour = Color4.White.Opacity(0.12f),
                    Margin = new MarginPadding { Vertical = 4 },
                },
                selectedLabel = new OsuSpriteText
                {
                    RelativeSizeAxes = Axes.X,
                    Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                },
                new SettingsCheckbox
                {
                    LabelText = "显示该组件 (Visible)",
                    Current = elementVisibleBindable,
                },
                new SettingsSlider<float>
                {
                    LabelText = "X 偏移",
                    Current = elementXBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "Y 偏移",
                    Current = elementYBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "大小 / 字号",
                    Current = elementSizeBindable,
                    KeyboardStep = 0.5f,
                },
                new EzFastSettingsEnumDropdown<Anchor>
                {
                    LabelText = "锚点 (Anchor)",
                    Current = elementAnchorBindable,
                },
                new EzFastSettingsEnumDropdown<Anchor>
                {
                    LabelText = "原点 (Origin)",
                    Current = elementOriginBindable,
                },
                starGlyphPropsContainer = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 6),
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = 1,
                            Colour = Color4.White.Opacity(0.12f),
                            Margin = new MarginPadding { Vertical = 2 },
                        },
                        new OsuSpriteText
                        {
                            RelativeSizeAxes = Axes.X,
                            Text = "星级数字私有属性",
                            Font = OsuFont.Default.With(size: 13, weight: FontWeight.SemiBold),
                            Colour = new Color4(0.45f, 0.85f, 1f, 1f),
                        },
                        new SettingsCheckbox
                        {
                            LabelText = "使用主题字形",
                            Current = useThemeGlyphsBindable,
                        },
                        themeDropdown = new EzFastOptionalStringDropdown
                        {
                            LabelText = "主题字形",
                            EmptyLabel = "跟随全局主题",
                            Current = themeNameBindable,
                        },
                        new SettingsCheckbox
                        {
                            LabelText = "按星级动态染色",
                            Current = dynamicStarColourBindable,
                        },
                    },
                },
            };

            refreshThemeDropdownItems();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            previewModeBindable.BindValueChanged(e => EzSongSelectCardEditorState.SetPreviewMode(e.NewValue));
            elementVisibleBindable.BindValueChanged(e => mutateSelectedElement(l => l.Visible = e.NewValue));
            elementXBindable.BindValueChanged(e => mutateSelectedElement(l => l.X = e.NewValue));
            elementYBindable.BindValueChanged(e => mutateSelectedElement(l => l.Y = e.NewValue));
            elementSizeBindable.BindValueChanged(e => mutateSelectedElement(l => l.Size = e.NewValue));
            elementAnchorBindable.BindValueChanged(e => mutateSelectedElement(l => l.Anchor = e.NewValue));
            elementOriginBindable.BindValueChanged(e => mutateSelectedElement(l => l.Origin = e.NewValue));
            useThemeGlyphsBindable.BindValueChanged(e => mutateSelectedElement(l => l.UseThemeGlyphs = e.NewValue));
            themeNameBindable.BindValueChanged(e => mutateSelectedElement(l => l.ThemeName = string.IsNullOrWhiteSpace(e.NewValue) ? null : e.NewValue));
            dynamicStarColourBindable.BindValueChanged(e =>
            {
                if (suppressWrite)
                    return;

                EzSongSelectCardEditorState.MutateAndSave(storage, cfg => cfg.UseDynamicStarRatingColour = e.NewValue);
            });

            EzSongSelectCardEditorState.ConfigChanged += onExternalConfigChanged;
            EzSongSelectCardEditorState.SelectionChanged += onExternalSelectionChanged;
            EzSongSelectCardEditorState.PreviewModeChanged += onExternalPreviewModeChanged;

            rebuildLibraryCards();
            syncFromState();
        }

        private void onExternalConfigChanged(EzSongSelectCardConfig _) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            rebuildLibraryCards();
            syncFromState();
        });

        private void onExternalSelectionChanged(string _) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            rebuildLibraryCards();
            syncFromState();
        });

        private void onExternalPreviewModeChanged(EzSongSelectCardPreviewMode mode) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            previewModeBindable.Value = mode;
            rebuildLibraryCards();
            syncFromState();
        });

        private void mutateSelectedElement(Action<EzSongSelectCardElementLayout> mutator)
        {
            if (suppressWrite)
                return;

            string key = EzSongSelectCardEditorState.SelectedElementKey;
            var mode = EzSongSelectCardEditorState.PreviewMode;

            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
            {
                var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);
                mutator(layout);
            });
        }

        private void refreshThemeDropdownItems()
        {
            var items = new List<string> { string.Empty };

            foreach (string theme in EzGameThemeCandidates.Items)
            {
                if (!string.IsNullOrWhiteSpace(theme) && !items.Contains(theme, StringComparer.Ordinal))
                    items.Add(theme);
            }

            if (!string.IsNullOrWhiteSpace(themeNameBindable.Value) && !items.Contains(themeNameBindable.Value, StringComparer.Ordinal))
                items.Add(themeNameBindable.Value);

            themeDropdown.Items = items;
        }

        private void rebuildLibraryCards()
        {
            cardLibraryFlow.Clear();

            var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
            var mode = EzSongSelectCardEditorState.PreviewMode;
            var modeConfig = EzSongSelectCardEditorState.GetModeConfig(config, mode);
            string selectedKey = EzSongSelectCardEditorState.SelectedElementKey;

            foreach (var entry in EzSongSelectCardElementCatalog.ForPreviewMode(mode))
            {
                var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, entry.Key);
                bool isSelected = string.Equals(entry.Key, selectedKey, StringComparison.Ordinal);

                cardLibraryFlow.Add(new CardComponentButton(entry, layout.Visible, isSelected)
                {
                    Action = () =>
                    {
                        if (!layout.Visible)
                        {
                            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                            {
                                var targetMode = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                                var targetLayout = EzSongSelectCardEditorState.EnsureElementLayout(targetMode, entry.Key);
                                targetLayout.Visible = true;
                            });
                        }

                        EzSongSelectCardEditorState.SelectElement(entry.Key);
                    },
                });
            }
        }

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var modeConfig = EzSongSelectCardEditorState.GetModeConfig(config, EzSongSelectCardEditorState.PreviewMode);
                string key = EzSongSelectCardEditorState.SelectedElementKey;
                var layout = EzSongSelectCardEditorState.EnsureElementLayout(modeConfig, key);

                selectedLabel.Text = $"当前组件：{EzSongSelectCardElementCatalog.GetDisplayName(key)}";

                elementVisibleBindable.Value = layout.Visible;
                elementXBindable.Value = layout.X;
                elementYBindable.Value = layout.Y;
                elementSizeBindable.Value = layout.Size;
                elementAnchorBindable.Value = EzSongSelectCardConfig.NormalizeAnchor(layout.Anchor);
                elementOriginBindable.Value = EzSongSelectCardConfig.NormalizeAnchor(layout.Origin);

                bool isStarRating = string.Equals(key, EzSongSelectCardElementCatalog.KEY_STAR_RATING, StringComparison.Ordinal);
                starGlyphPropsContainer.Alpha = isStarRating ? 1 : 0;

                if (isStarRating)
                {
                    useThemeGlyphsBindable.Value = layout.UseThemeGlyphs ?? true;
                    themeNameBindable.Value = layout.ThemeName ?? string.Empty;
                    dynamicStarColourBindable.Value = config.UseDynamicStarRatingColour;
                    refreshThemeDropdownItems();
                }
            }
            finally
            {
                suppressWrite = false;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
            {
                EzSongSelectCardEditorState.ConfigChanged -= onExternalConfigChanged;
                EzSongSelectCardEditorState.SelectionChanged -= onExternalSelectionChanged;
                EzSongSelectCardEditorState.PreviewModeChanged -= onExternalPreviewModeChanged;
            }

            base.Dispose(isDisposing);
        }

        private partial class CardComponentButton : EzButton
        {
            public CardComponentButton(EzSongSelectCardElementCatalog.Entry entry, bool visible, bool selected)
            {
                Width = 148;
                Height = 40;
                Anchor = Anchor.TopLeft;
                Origin = Anchor.TopLeft;

                Add(new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 6,
                    BorderThickness = selected ? 2f : 1f,
                    BorderColour = selected
                        ? new Color4(0.29f, 0.76f, 1f, 1f)
                        : visible
                            ? Color4.White.Opacity(0.28f)
                            : Color4.White.Opacity(0.10f),
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = selected
                                ? new Color4(0.12f, 0.30f, 0.45f, 0.9f)
                                : visible
                                    ? new Color4(0.16f, 0.16f, 0.20f, 0.9f)
                                    : new Color4(0.08f, 0.08f, 0.10f, 0.75f),
                        },
                        new Box
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Width = 4,
                            RelativeSizeAxes = Axes.Y,
                            Colour = visible ? new Color4(0.32f, 0.85f, 0.48f, 1f) : Color4.White.Opacity(0.2f),
                        },
                        new OsuSpriteText
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            X = 12,
                            Text = entry.DisplayName,
                            Font = OsuFont.Default.With(size: 11.5f, weight: selected ? FontWeight.Bold : FontWeight.Medium),
                            Colour = visible ? Color4.White : Color4.White.Opacity(0.5f),
                        },
                    },
                });
            }
        }
    }

    /// <summary>
    /// 选歌卡片「背景布局」小节：底图 PNG 相对目录快速下拉、BG/Cover 偏移缩放、圆角与带 Alpha 底色/染色。
    /// </summary>
    public partial class EzSongSelectCardBackgroundSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<string> customBackgroundPathBindable = new Bindable<string>(string.Empty);
        private readonly BindableFloat backgroundOffsetXBindable = new BindableFloat { MinValue = -600f, MaxValue = 600f, Precision = 1f };
        private readonly BindableFloat backgroundScaleXBindable = new BindableFloat { MinValue = 0.2f, MaxValue = 3f, Precision = 0.05f };
        private readonly BindableFloat coverOffsetXBindable = new BindableFloat { MinValue = -600f, MaxValue = 600f, Precision = 1f };
        private readonly BindableFloat coverScaleXBindable = new BindableFloat { MinValue = 0.2f, MaxValue = 3f, Precision = 0.05f };
        private readonly BindableFloat cornerRadiusBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_CORNER_RADIUS, Precision = 1f };
        private readonly Bindable<Colour4> backgroundColourBindable = new Bindable<Colour4>(Color4.White);
        private readonly Bindable<Colour4> tintColourBindable = new Bindable<Colour4>(Color4.White);

        private EzFastOptionalStringDropdown backgroundDropdown = null!;
        private bool suppressWrite;

        public EzSongSelectCardBackgroundSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_BACKGROUND)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);

            Children = new Drawable[]
            {
                backgroundDropdown = new EzFastOptionalStringDropdown
                {
                    LabelText = "自定义底图 (EzResources/SongSelect)",
                    EmptyLabel = "无",
                    Current = customBackgroundPathBindable,
                },
                new SettingsButton
                {
                    Text = "重新扫描底图 PNG",
                    Action = refreshBackgroundItems,
                },
                new SettingsSlider<float>
                {
                    LabelText = "底图 X 偏移",
                    Current = backgroundOffsetXBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "底图 X 缩放",
                    Current = backgroundScaleXBindable,
                    KeyboardStep = 0.05f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "封面 X 偏移",
                    Current = coverOffsetXBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "封面 X 缩放",
                    Current = coverScaleXBindable,
                    KeyboardStep = 0.05f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "圆角半径",
                    Current = cornerRadiusBindable,
                    KeyboardStep = 1f,
                },
                new EzSettingsColour
                {
                    LabelText = "卡片底色",
                    Current = backgroundColourBindable,
                },
                new EzSettingsColour
                {
                    LabelText = "底图染色",
                    Current = tintColourBindable,
                },
            };

            refreshBackgroundItems();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            customBackgroundPathBindable.BindValueChanged(e => mutateStyle(s => s.CustomBackgroundPath = e.NewValue ?? string.Empty));
            backgroundOffsetXBindable.BindValueChanged(e => mutateStyle(s => s.BackgroundOffsetX = e.NewValue));
            backgroundScaleXBindable.BindValueChanged(e => mutateStyle(s => s.BackgroundScaleX = e.NewValue));
            coverOffsetXBindable.BindValueChanged(e => mutateStyle(s => s.CoverOffsetX = e.NewValue));
            coverScaleXBindable.BindValueChanged(e => mutateStyle(s => s.CoverScaleX = e.NewValue));
            cornerRadiusBindable.BindValueChanged(e => mutateStyle(s => s.CornerRadius = e.NewValue));
            backgroundColourBindable.BindValueChanged(e => mutateStyle(s => s.BackgroundColour = EzSongSelectCardConfig.NormalizeHexColour(e.NewValue.ToHex(), EzSongSelectCardStyle.DEFAULT_BACKGROUND_COLOUR)));
            tintColourBindable.BindValueChanged(e => mutateStyle(s => s.TintColour = EzSongSelectCardConfig.NormalizeHexColour(e.NewValue.ToHex(), EzSongSelectCardStyle.DEFAULT_TINT_COLOUR)));

            EzSongSelectCardEditorState.PreviewModeChanged += onPreviewModeChanged;
            syncFromState();
        }

        private void onPreviewModeChanged(EzSongSelectCardPreviewMode _) => Schedule(() =>
        {
            if (!IsDisposed)
                syncFromState();
        });

        private void mutateStyle(Action<EzSongSelectCardStyle> mutator)
        {
            if (suppressWrite)
                return;

            var mode = EzSongSelectCardEditorState.PreviewMode;
            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
            {
                var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                mutator(modeConfig.Style);
            });
        }

        private void refreshBackgroundItems()
        {
            var items = new List<string> { string.Empty };

            foreach (string path in EzCustomCardTextureLoader.ListAvailableBackgrounds(storage))
            {
                if (!items.Contains(path, StringComparer.OrdinalIgnoreCase))
                    items.Add(path);
            }

            if (!string.IsNullOrWhiteSpace(customBackgroundPathBindable.Value) && !items.Contains(customBackgroundPathBindable.Value, StringComparer.OrdinalIgnoreCase))
                items.Add(customBackgroundPathBindable.Value);

            backgroundDropdown.Items = items;
        }

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var style = EzSongSelectCardEditorState.GetModeConfig(config, EzSongSelectCardEditorState.PreviewMode).Style;

                customBackgroundPathBindable.Value = style.CustomBackgroundPath ?? string.Empty;
                backgroundOffsetXBindable.Value = style.BackgroundOffsetX;
                backgroundScaleXBindable.Value = style.BackgroundScaleX;
                coverOffsetXBindable.Value = style.CoverOffsetX;
                coverScaleXBindable.Value = style.CoverScaleX;
                cornerRadiusBindable.Value = style.CornerRadius;
                backgroundColourBindable.Value = EzCustomCardLayoutCalculator.ParseColourOrDefault(style.BackgroundColour, Color4.Black);
                tintColourBindable.Value = EzCustomCardLayoutCalculator.ParseColourOrDefault(style.TintColour, Color4.White);
                refreshBackgroundItems();
            }
            finally
            {
                suppressWrite = false;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
                EzSongSelectCardEditorState.PreviewModeChanged -= onPreviewModeChanged;

            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 选歌卡片「点灯样式」小节：左侧灯带宽度与 F/D/C/B/A/S/SH/X/XH 九键带 Alpha 色表。
    /// </summary>
    public partial class EzSongSelectCardLampSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly BindableFloat lampStripWidthBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH, Precision = 1f };
        private readonly Bindable<ScoreRank> previewRankBindable = new Bindable<ScoreRank>(EzSongSelectCardEditorState.PreviewRank);
        private readonly Dictionary<string, Bindable<Colour4>> rankColourBindables = new Dictionary<string, Bindable<Colour4>>(StringComparer.Ordinal);
        private bool suppressWrite;

        public EzSongSelectCardLampSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_LAMP)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);

            var children = new List<Drawable>
            {
                new EzFastSettingsEnumDropdown<ScoreRank>
                {
                    LabelText = "预览成绩评级",
                    Current = previewRankBindable,
                },
                new SettingsSlider<float>
                {
                    LabelText = "左侧灯带宽度",
                    Current = lampStripWidthBindable,
                    KeyboardStep = 1f,
                },
            };

            foreach (string key in EzSongSelectCardConfig.RANK_LAMP_KEYS)
            {
                var bindable = new Bindable<Colour4>(Color4.White);
                rankColourBindables[key] = bindable;

                children.Add(new EzSettingsColour
                {
                    LabelText = $"评级灯色 {key}",
                    Current = bindable,
                });
            }

            Children = children;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            previewRankBindable.BindValueChanged(e => EzSongSelectCardEditorState.SetPreviewRank(e.NewValue));
            lampStripWidthBindable.BindValueChanged(e =>
            {
                if (suppressWrite)
                    return;

                var mode = EzSongSelectCardEditorState.PreviewMode;
                EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
                {
                    var modeConfig = EzSongSelectCardEditorState.GetModeConfig(cfg, mode);
                    modeConfig.Style.LampStripWidth = e.NewValue;
                });
            });

            foreach (string key in EzSongSelectCardConfig.RANK_LAMP_KEYS)
            {
                string capturedKey = key;
                rankColourBindables[key].BindValueChanged(e =>
                {
                    if (suppressWrite)
                        return;

                    string hex = EzSongSelectCardConfig.NormalizeHexColour(e.NewValue.ToHex(), "#FFFFFF");
                    EzSongSelectCardEditorState.MutateAndSave(storage, cfg => cfg.RankLampColours[capturedKey] = hex);
                });
            }

            EzSongSelectCardEditorState.PreviewModeChanged += onPreviewModeChanged;
            syncFromState();
        }

        private void onPreviewModeChanged(EzSongSelectCardPreviewMode _) => Schedule(() =>
        {
            if (!IsDisposed)
                syncFromState();
        });

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var style = EzSongSelectCardEditorState.GetModeConfig(config, EzSongSelectCardEditorState.PreviewMode).Style;
                lampStripWidthBindable.Value = style.LampStripWidth;

                var defaults = EzSongSelectCardConfig.CreateDefaultRankLampColours();

                foreach (string key in EzSongSelectCardConfig.RANK_LAMP_KEYS)
                {
                    string raw = config.RankLampColours.TryGetValue(key, out string? found) ? found : defaults[key];
                    rankColourBindables[key].Value = EzCustomCardLayoutCalculator.ParseColourOrDefault(raw, Color4.White);
                }
            }
            finally
            {
                suppressWrite = false;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
                EzSongSelectCardEditorState.PreviewModeChanged -= onPreviewModeChanged;

            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 选歌组「谱面布局」小节：三类卡片高度、5 组相邻卡片间距与 X 轴偏移公式，联动真实 Song Select 列表。
    /// </summary>
    public partial class EzSongSelectCardLayoutSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<EzSongSelectCardLayoutMode> layoutModeBindable = new Bindable<EzSongSelectCardLayoutMode>(EzSongSelectCardLayoutMode.Grouped);
        private readonly BindableFloat setHeightBindable = new BindableFloat { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };
        private readonly BindableFloat diffHeightBindable = new BindableFloat { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };
        private readonly BindableFloat singleHeightBindable = new BindableFloat { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };

        private readonly BindableFloat spacingSetToSetBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingSetToDiffBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingDiffToDiffBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingDiffToSetBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingSingleToSingleBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };

        private readonly Bindable<EzSongSelectCardXOffsetMode> xOffsetModeBindable = new Bindable<EzSongSelectCardXOffsetMode>(EzSongSelectCardXOffsetMode.Default);
        private readonly BindableFloat xOffsetBaseBindable = new BindableFloat { MinValue = -300f, MaxValue = 300f, Precision = 1f };
        private readonly BindableFloat xOffsetFactorBindable = new BindableFloat { MinValue = -50f, MaxValue = 50f, Precision = 0.5f };

        private bool suppressWrite;

        public EzSongSelectCardLayoutSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_LAYOUT)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);
            var customCardEnabled = ezConfig.GetBindable<bool>(Ez2Setting.SongSelectCustomCardEnabled);

            Children = new Drawable[]
            {
                new SettingsCheckbox
                {
                    LabelText = "启用自定义谱面卡片",
                    Current = customCardEnabled,
                },
                new SettingsSlider<float>
                {
                    LabelText = "曲包标题卡高度 (Set)",
                    Current = setHeightBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "分组难度卡高度 (Difficulty)",
                    Current = diffHeightBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "不展开独立卡高度 (Single)",
                    Current = singleHeightBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "间距：Set → Set",
                    Current = spacingSetToSetBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "间距：Set → Difficulty",
                    Current = spacingSetToDiffBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "间距：Difficulty → Difficulty",
                    Current = spacingDiffToDiffBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "间距：Difficulty → Set",
                    Current = spacingDiffToSetBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "间距：Single → Single",
                    Current = spacingSingleToSingleBindable,
                    KeyboardStep = 1f,
                },
                new EzFastSettingsEnumDropdown<EzSongSelectCardLayoutMode>
                {
                    LabelText = "X 偏移编辑模式",
                    Current = layoutModeBindable,
                },
                new EzFastSettingsEnumDropdown<EzSongSelectCardXOffsetMode>
                {
                    LabelText = "X 偏移公式模式",
                    Current = xOffsetModeBindable,
                },
                new SettingsSlider<float>
                {
                    LabelText = "X 偏移基准 (Base)",
                    Current = xOffsetBaseBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "X 偏移系数 (Factor)",
                    Current = xOffsetFactorBindable,
                    KeyboardStep = 0.5f,
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            setHeightBindable.BindValueChanged(e => mutateBothStyles(s => s.SetCardHeight = e.NewValue));
            diffHeightBindable.BindValueChanged(e => mutateBothStyles(s => s.DifficultyCardHeight = e.NewValue));
            singleHeightBindable.BindValueChanged(e => mutateBothStyles(s => s.SingleCardHeight = e.NewValue));

            spacingSetToSetBindable.BindValueChanged(e => mutateBothStyles(s => s.SpacingSetToSet = e.NewValue));
            spacingSetToDiffBindable.BindValueChanged(e => mutateBothStyles(s => s.SpacingSetToDifficulty = e.NewValue));
            spacingDiffToDiffBindable.BindValueChanged(e => mutateBothStyles(s => s.SpacingDifficultyToDifficulty = e.NewValue));
            spacingDiffToSetBindable.BindValueChanged(e => mutateBothStyles(s => s.SpacingDifficultyToSet = e.NewValue));
            spacingSingleToSingleBindable.BindValueChanged(e => mutateBothStyles(s => s.SpacingSingleToSingle = e.NewValue));

            layoutModeBindable.BindValueChanged(_ => syncXOffsetFromState());
            xOffsetModeBindable.BindValueChanged(e => mutateXOffsetStyle(s => s.XOffsetMode = e.NewValue));
            xOffsetBaseBindable.BindValueChanged(e => mutateXOffsetStyle(s => s.XOffsetBase = e.NewValue));
            xOffsetFactorBindable.BindValueChanged(e => mutateXOffsetStyle(s => s.XOffsetFactor = e.NewValue));

            syncFromState();
        }

        private void mutateBothStyles(Action<EzSongSelectCardStyle> mutator)
        {
            if (suppressWrite)
                return;

            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
            {
                mutator(cfg.Grouped.Style);
                mutator(cfg.Flat.Style);
            });
        }

        private void mutateXOffsetStyle(Action<EzSongSelectCardStyle> mutator)
        {
            if (suppressWrite)
                return;

            bool isFlat = layoutModeBindable.Value == EzSongSelectCardLayoutMode.Flat;
            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
            {
                var style = isFlat ? cfg.Flat.Style : cfg.Grouped.Style;
                mutator(style);
            });
        }

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var grouped = config.Grouped.Style;
                var flat = config.Flat.Style;

                setHeightBindable.Value = grouped.SetCardHeight;
                diffHeightBindable.Value = grouped.DifficultyCardHeight;
                singleHeightBindable.Value = flat.SingleCardHeight;

                spacingSetToSetBindable.Value = grouped.SpacingSetToSet;
                spacingSetToDiffBindable.Value = grouped.SpacingSetToDifficulty;
                spacingDiffToDiffBindable.Value = grouped.SpacingDifficultyToDifficulty;
                spacingDiffToSetBindable.Value = grouped.SpacingDifficultyToSet;
                spacingSingleToSingleBindable.Value = flat.SpacingSingleToSingle;

                syncXOffsetFromState();
            }
            finally
            {
                suppressWrite = false;
            }
        }

        private void syncXOffsetFromState()
        {
            bool previous = suppressWrite;
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var style = layoutModeBindable.Value == EzSongSelectCardLayoutMode.Flat ? config.Flat.Style : config.Grouped.Style;

                xOffsetModeBindable.Value = style.XOffsetMode;
                xOffsetBaseBindable.Value = style.XOffsetBase;
                xOffsetFactorBindable.Value = style.XOffsetFactor;
            }
            finally
            {
                suppressWrite = previous;
            }
        }
    }
}
