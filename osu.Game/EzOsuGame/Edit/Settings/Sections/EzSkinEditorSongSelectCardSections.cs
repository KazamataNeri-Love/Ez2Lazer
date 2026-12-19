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
using osu.Game.Beatmaps;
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
    /// 谱面布局 X 轴偏移编辑目标模式。
    /// </summary>
    public enum EzSongSelectCardLayoutMode
    {
        Grouped,
        Flat,
    }

    /// <summary>
    /// 选歌卡片可创建组件目录，严格按 <see cref="EzSongSelectCardType"/> 过滤。
    /// </summary>
    public static class EzSongSelectCardElementCatalog
    {
        public const string KEY_STAR_RATING = "StarRating";
        public const string KEY_DIFFICULTY = "Difficulty";

        public sealed record Entry(string Key, string DisplayName, bool InGroupedSet, bool InGroupedDifficulty, bool InFlatStandalone);

        public static readonly Entry[] ALL =
        {
            new Entry("Title", "歌曲标题 (Title)", true, false, true),
            new Entry("Artist", "艺术家 (Artist)", true, false, true),
            new Entry("Status", "谱面状态 (Status)", true, false, true),
            new Entry("Spread", "难度分布条 (Spread)", true, false, false),
            new Entry("LocalRank", "本地评级 (LocalRank)", false, true, true),
            new Entry("Dan", "段位图标 (Dan)", false, true, true),
            new Entry(KEY_DIFFICULTY, "难度名称 (Difficulty)", false, true, true),
            new Entry("Creator", "谱师 (Creator)", false, true, true),
            new Entry("KeyMode", "键位数 (KeyMode)", false, true, true),
            new Entry(KEY_STAR_RATING, "星级数字 (StarRating)", false, true, true),
            new Entry("Bpm", "BPM", false, true, true),
            new Entry("Length", "时长 (Length)", false, true, true),
            new Entry("StarCounter", "星数图标 (StarCounter)", false, true, true),
            new Entry("SR", "SR 读数", false, true, true),
            new Entry("PP", "PP 读数", false, true, true),
            new Entry("KPS", "KPS 读数", false, true, true),
            new Entry("Tags", "技能标签 (Tags)", false, true, true),
        };

        public static IEnumerable<Entry> ForCardType(EzSongSelectCardType cardType) => cardType switch
        {
            EzSongSelectCardType.GroupedSet => ALL.Where(e => e.InGroupedSet),
            EzSongSelectCardType.GroupedDifficulty => ALL.Where(e => e.InGroupedDifficulty),
            _ => ALL.Where(e => e.InFlatStandalone),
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

        public static EzSongSelectCardType PreviewCardType { get; private set; } = EzSongSelectCardType.GroupedDifficulty;

        public static string SelectedInstanceId { get; private set; } = string.Empty;

        public static ScoreRank PreviewRank { get; private set; } = ScoreRank.S;

        public static event Action<EzSongSelectCardConfig>? ConfigChanged;

        public static event Action<EzSongSelectCardType>? PreviewCardTypeChanged;

        public static event Action<string>? SelectionChanged;

        public static event Action<ScoreRank>? PreviewRankChanged;

        public static EzSongSelectCardConfig EnsureLoaded(Storage storage)
        {
            if (!loaded)
            {
                currentConfig = EzSongSelectCardConfigStorage.Load(storage);
                loaded = true;
                ensureValidSelection();
            }

            return currentConfig;
        }

        public static EzSongSelectCardConfig CurrentConfig => currentConfig;

        public static EzCardComponentInstance? GetSelectedInstance(EzSongSelectCardConfig config, EzSongSelectCardType cardType)
        {
            var components = config.GetCardConfig(cardType).Components;
            if (components.Count == 0)
                return null;

            return components.FirstOrDefault(c => string.Equals(c.Id, SelectedInstanceId, StringComparison.Ordinal));
        }

        public static void SetPreviewCardType(EzSongSelectCardType cardType)
        {
            if (PreviewCardType == cardType)
                return;

            PreviewCardType = cardType;
            ensureValidSelection();
            PreviewCardTypeChanged?.Invoke(cardType);
        }

        public static void SelectInstance(string instanceId)
        {
            if (string.Equals(SelectedInstanceId, instanceId, StringComparison.Ordinal))
                return;

            SelectedInstanceId = instanceId;
            SelectionChanged?.Invoke(instanceId);
        }

        public static void SetPreviewRank(ScoreRank rank)
        {
            if (PreviewRank == rank)
                return;

            PreviewRank = rank;
            PreviewRankChanged?.Invoke(rank);
        }

        public static EzCardComponentInstance AddComponentInstance(Storage storage, EzSongSelectCardType cardType, string componentType)
        {
            var created = EzSongSelectCardTypeConfig.CreateComponentTemplate(componentType);

            MutateAndSave(storage, cfg =>
            {
                var typeConfig = cfg.GetCardConfig(cardType);
                int sameTypeCount = typeConfig.Components.Count(c => string.Equals(c.Type, componentType, StringComparison.Ordinal));
                if (sameTypeCount > 0)
                {
                    created.X += sameTypeCount * 12f;
                    created.Y += sameTypeCount * 8f;
                }

                typeConfig.Components.Add(created);
            });

            SelectInstance(created.Id);
            return created;
        }

        public static void DeleteComponentInstances(Storage storage, EzSongSelectCardType cardType, IReadOnlyCollection<string> instanceIds)
        {
            if (instanceIds.Count == 0)
                return;

            var idSet = new HashSet<string>(instanceIds, StringComparer.Ordinal);

            MutateAndSave(storage, cfg =>
            {
                var typeConfig = cfg.GetCardConfig(cardType);
                typeConfig.Components.RemoveAll(c => idSet.Contains(c.Id));
            });

            ensureValidSelection();
        }

        public static void BringInstancesToFront(Storage storage, EzSongSelectCardType cardType, IReadOnlyCollection<string> instanceIds)
        {
            if (instanceIds.Count == 0)
                return;

            var idSet = new HashSet<string>(instanceIds, StringComparer.Ordinal);

            MutateAndSave(storage, cfg =>
            {
                var list = cfg.GetCardConfig(cardType).Components;
                var others = list.Where(c => !idSet.Contains(c.Id)).ToList();
                var selected = list.Where(c => idSet.Contains(c.Id)).ToList();
                others.AddRange(selected);
                list.Clear();
                list.AddRange(others);
            });
        }

        public static void SendInstancesToBack(Storage storage, EzSongSelectCardType cardType, IReadOnlyCollection<string> instanceIds)
        {
            if (instanceIds.Count == 0)
                return;

            var idSet = new HashSet<string>(instanceIds, StringComparer.Ordinal);

            MutateAndSave(storage, cfg =>
            {
                var list = cfg.GetCardConfig(cardType).Components;
                var selected = list.Where(c => idSet.Contains(c.Id)).ToList();
                var others = list.Where(c => !idSet.Contains(c.Id)).ToList();
                selected.AddRange(others);
                list.Clear();
                list.AddRange(selected);
            });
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

        private static void ensureValidSelection()
        {
            var components = currentConfig.GetCardConfig(PreviewCardType).Components;
            if (components.Count == 0)
            {
                SelectInstance(string.Empty);
                return;
            }

            if (components.Any(c => string.Equals(c.Id, SelectedInstanceId, StringComparison.Ordinal)))
                return;

            var preferred = components.FirstOrDefault(c => string.Equals(c.Type, EzSongSelectCardElementCatalog.KEY_STAR_RATING, StringComparison.Ordinal))
                            ?? components[0];
            SelectInstance(preferred.Id);
        }
    }

    /// <summary>
    /// 选歌卡片「卡片」小节：总开关、卡片类型下拉、当前卡片高度滑条与紧凑实例列表（底 → 顶）。
    /// </summary>
    public partial class EzSongSelectCardGeneralSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<EzSongSelectCardType> cardTypeBindable = new Bindable<EzSongSelectCardType>(EzSongSelectCardEditorState.PreviewCardType);
        private readonly BindableFloat cardHeightBindable = new BindableFloat { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };

        private FillFlowContainer instanceListFlow = null!;
        private bool suppressWrite;

        public EzSongSelectCardGeneralSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_GENERAL)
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
                new EzFastSettingsEnumDropdown<EzSongSelectCardType>
                {
                    LabelText = "编辑与预览卡片类型",
                    Current = cardTypeBindable,
                },
                new SettingsSlider<float>
                {
                    LabelText = "当前卡片高度 (Height)",
                    Current = cardHeightBindable,
                    KeyboardStep = 1f,
                },
                new Box
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 1,
                    Colour = Color4.White.Opacity(0.12f),
                    Margin = new MarginPadding { Vertical = 4 },
                },
                new OsuSpriteText
                {
                    RelativeSizeAxes = Axes.X,
                    Text = "当前实例列表（底 → 顶）",
                    Font = OsuFont.Default.With(size: 13, weight: FontWeight.SemiBold),
                    Colour = Color4.White.Opacity(0.85f),
                },
                instanceListFlow = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 4),
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            cardTypeBindable.BindValueChanged(e => EzSongSelectCardEditorState.SetPreviewCardType(e.NewValue));
            cardHeightBindable.BindValueChanged(e =>
            {
                if (suppressWrite)
                    return;

                var cardType = EzSongSelectCardEditorState.PreviewCardType;
                EzSongSelectCardEditorState.MutateAndSave(storage, cfg => cfg.GetCardConfig(cardType).Height = e.NewValue);
            });

            EzSongSelectCardEditorState.ConfigChanged += onExternalConfigChanged;
            EzSongSelectCardEditorState.SelectionChanged += onExternalSelectionChanged;
            EzSongSelectCardEditorState.PreviewCardTypeChanged += onExternalCardTypeChanged;

            rebuildInstanceList();
            syncFromState();
        }

        private void onExternalConfigChanged(EzSongSelectCardConfig _) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            rebuildInstanceList();
            syncFromState();
        });

        private void onExternalSelectionChanged(string _) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            rebuildInstanceList();
        });

        private void onExternalCardTypeChanged(EzSongSelectCardType cardType) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            suppressWrite = true;
            try
            {
                cardTypeBindable.Value = cardType;
            }
            finally
            {
                suppressWrite = false;
            }

            rebuildInstanceList();
            syncFromState();
        });

        private void rebuildInstanceList()
        {
            instanceListFlow.Clear();

            var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
            var components = config.GetCardConfig(EzSongSelectCardEditorState.PreviewCardType).Components;
            string selectedId = EzSongSelectCardEditorState.SelectedInstanceId;

            if (components.Count == 0)
            {
                instanceListFlow.Add(new OsuSpriteText
                {
                    Text = "（暂无实例，请前往「组件库」添加）",
                    Font = OsuFont.Default.With(size: 12),
                    Colour = Color4.White.Opacity(0.5f),
                });
                return;
            }

            for (int i = 0; i < components.Count; i++)
            {
                var instance = components[i];
                bool isSelected = string.Equals(instance.Id, selectedId, StringComparison.Ordinal);

                instanceListFlow.Add(new InstanceRowButton(instance, i, isSelected)
                {
                    Action = () => EzSongSelectCardEditorState.SelectInstance(instance.Id),
                });
            }
        }

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var typeConfig = config.GetCardConfig(EzSongSelectCardEditorState.PreviewCardType);
                cardHeightBindable.Value = typeConfig.Height;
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
                EzSongSelectCardEditorState.PreviewCardTypeChanged -= onExternalCardTypeChanged;
            }

            base.Dispose(isDisposing);
        }

        private partial class InstanceRowButton : EzButton
        {
            public InstanceRowButton(EzCardComponentInstance instance, int zIndex, bool selected)
            {
                RelativeSizeAxes = Axes.X;
                Height = 28;
                Anchor = Anchor.TopLeft;
                Origin = Anchor.TopLeft;

                Add(new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 5,
                    BorderThickness = selected ? 1.5f : 1f,
                    BorderColour = selected ? new Color4(0.29f, 0.76f, 1f, 1f) : Color4.White.Opacity(0.14f),
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = selected ? new Color4(0.12f, 0.30f, 0.45f, 0.9f) : new Color4(0.11f, 0.11f, 0.14f, 0.85f),
                        },
                        new Box
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Width = 4,
                            RelativeSizeAxes = Axes.Y,
                            Colour = instance.Visible ? new Color4(0.32f, 0.85f, 0.48f, 1f) : Color4.White.Opacity(0.2f),
                        },
                        new OsuSpriteText
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            X = 10,
                            Text = $"#{zIndex}  {instance.Type}  [{instance.Id}]",
                            Font = OsuFont.Default.With(size: 11.5f, weight: selected ? FontWeight.Bold : FontWeight.Medium),
                            Colour = instance.Visible ? Color4.White : Color4.White.Opacity(0.55f),
                        },
                    },
                });
            }
        }
    }

    /// <summary>
    /// 选歌卡片「组件」属性检查器小节（仿写 <see cref="EzSkinEditorHudWorkspaceSection"/>）：
    /// 未选中仅显示提示文字；选中后展示完整变换、9 宫格 Anchor/Origin、层级、真删与星级私有属性。
    /// </summary>
    public partial class EzSongSelectCardInspectorSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly BindableBool elementVisibleBindable = new BindableBool(true);
        private readonly BindableFloat elementXBindable = new BindableFloat { MinValue = -600f, MaxValue = 600f, Precision = 1f };
        private readonly BindableFloat elementYBindable = new BindableFloat { MinValue = -300f, MaxValue = 300f, Precision = 1f };
        private readonly BindableFloat elementScaleXBindable = new BindableFloat { MinValue = -5f, MaxValue = 5f, Precision = 0.05f };
        private readonly BindableFloat elementScaleYBindable = new BindableFloat { MinValue = -5f, MaxValue = 5f, Precision = 0.05f };
        private readonly BindableFloat elementRotationBindable = new BindableFloat { MinValue = -180f, MaxValue = 180f, Precision = 1f };
        private readonly BindableFloat elementSizeBindable = new BindableFloat { MinValue = EzSongSelectCardConfig.MIN_ELEMENT_SIZE, MaxValue = 120f, Precision = 0.5f };
        private readonly Bindable<EzCardAnchor> elementAnchorBindable = new Bindable<EzCardAnchor>(EzCardAnchor.TopLeft);
        private readonly Bindable<EzCardAnchor> elementOriginBindable = new Bindable<EzCardAnchor>(EzCardAnchor.TopLeft);
        private readonly BindableBool useThemeGlyphsBindable = new BindableBool(true);
        private readonly Bindable<string> themeNameBindable = new Bindable<string>(string.Empty);
        private readonly BindableBool dynamicStarColourBindable = new BindableBool(true);

        private OsuSpriteText noSelectionMessage = null!;
        private OsuSpriteText selectedLabel = null!;
        private FillFlowContainer selectedPropsContainer = null!;
        private FillFlowContainer starGlyphPropsContainer = null!;
        private EzFastOptionalStringDropdown themeDropdown = null!;
        private bool suppressWrite;

        public EzSongSelectCardInspectorSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_INSPECTOR)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);
            EzGameThemeCandidates.Refresh(storage);

            Children = new Drawable[]
            {
                noSelectionMessage = new OsuSpriteText
                {
                    RelativeSizeAxes = Axes.X,
                    Text = EzEditorStrings.CARD_INSPECTOR_NO_SELECTION,
                    Font = OsuFont.Default.With(size: 13),
                    Colour = Color4.White.Opacity(0.75f),
                },
                selectedLabel = new OsuSpriteText
                {
                    RelativeSizeAxes = Axes.X,
                    Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                },
                selectedPropsContainer = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 6),
                    Children = new Drawable[]
                    {
                        new SettingsCheckbox
                        {
                            LabelText = "显示该实例 (Visible)",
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
                            LabelText = "X 缩放 (ScaleX)",
                            Current = elementScaleXBindable,
                            KeyboardStep = 0.05f,
                        },
                        new SettingsSlider<float>
                        {
                            LabelText = "Y 缩放 (ScaleY)",
                            Current = elementScaleYBindable,
                            KeyboardStep = 0.05f,
                        },
                        new SettingsSlider<float>
                        {
                            LabelText = "旋转角度 (Rotation)",
                            Current = elementRotationBindable,
                            KeyboardStep = 1f,
                        },
                        new SettingsSlider<float>
                        {
                            LabelText = "大小 / 字号",
                            Current = elementSizeBindable,
                            KeyboardStep = 0.5f,
                        },
                        new EzFastSettingsEnumDropdown<EzCardAnchor>
                        {
                            LabelText = "锚点 (Anchor)",
                            Current = elementAnchorBindable,
                        },
                        new EzFastSettingsEnumDropdown<EzCardAnchor>
                        {
                            LabelText = "原点 (Origin)",
                            Current = elementOriginBindable,
                        },
                        new SettingsButton
                        {
                            Text = "置于顶层 (Bring to Front)",
                            Action = () =>
                            {
                                string id = EzSongSelectCardEditorState.SelectedInstanceId;
                                if (!string.IsNullOrEmpty(id))
                                    EzSongSelectCardEditorState.BringInstancesToFront(storage, EzSongSelectCardEditorState.PreviewCardType, [id]);
                            },
                        },
                        new SettingsButton
                        {
                            Text = "置于底层 (Send to Back)",
                            Action = () =>
                            {
                                string id = EzSongSelectCardEditorState.SelectedInstanceId;
                                if (!string.IsNullOrEmpty(id))
                                    EzSongSelectCardEditorState.SendInstancesToBack(storage, EzSongSelectCardEditorState.PreviewCardType, [id]);
                            },
                        },
                        new SettingsButton
                        {
                            Text = "删除该实例 (True Delete)",
                            Action = () =>
                            {
                                string id = EzSongSelectCardEditorState.SelectedInstanceId;
                                if (!string.IsNullOrEmpty(id))
                                    EzSongSelectCardEditorState.DeleteComponentInstances(storage, EzSongSelectCardEditorState.PreviewCardType, [id]);
                            },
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
                    },
                },
            };

            refreshThemeDropdownItems();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            elementVisibleBindable.BindValueChanged(e => mutateSelectedInstance(i => i.Visible = e.NewValue));
            elementXBindable.BindValueChanged(e => mutateSelectedInstance(i => i.X = e.NewValue));
            elementYBindable.BindValueChanged(e => mutateSelectedInstance(i => i.Y = e.NewValue));
            elementScaleXBindable.BindValueChanged(e => mutateSelectedInstance(i => i.ScaleX = e.NewValue));
            elementScaleYBindable.BindValueChanged(e => mutateSelectedInstance(i => i.ScaleY = e.NewValue));
            elementRotationBindable.BindValueChanged(e => mutateSelectedInstance(i => i.Rotation = e.NewValue));
            elementSizeBindable.BindValueChanged(e => mutateSelectedInstance(i => i.Size = e.NewValue));
            elementAnchorBindable.BindValueChanged(e => mutateSelectedInstance(i => i.Anchor = e.NewValue));
            elementOriginBindable.BindValueChanged(e => mutateSelectedInstance(i => i.Origin = e.NewValue));
            useThemeGlyphsBindable.BindValueChanged(e => mutateSelectedInstance(i => i.UseThemeGlyphs = e.NewValue));
            themeNameBindable.BindValueChanged(e => mutateSelectedInstance(i => i.ThemeName = string.IsNullOrWhiteSpace(e.NewValue) ? null : e.NewValue));
            dynamicStarColourBindable.BindValueChanged(e =>
            {
                if (suppressWrite)
                    return;

                EzSongSelectCardEditorState.MutateAndSave(storage, cfg => cfg.UseDynamicStarRatingColour = e.NewValue);
            });

            EzSongSelectCardEditorState.ConfigChanged += onExternalStateChanged;
            EzSongSelectCardEditorState.SelectionChanged += onExternalSelectionChanged;
            EzSongSelectCardEditorState.PreviewCardTypeChanged += onExternalCardTypeChanged;

            syncFromState();
        }

        private void onExternalStateChanged(EzSongSelectCardConfig _) => Schedule(() =>
        {
            if (!IsDisposed)
                syncFromState();
        });

        private void onExternalSelectionChanged(string _) => Schedule(() =>
        {
            if (!IsDisposed)
                syncFromState();
        });

        private void onExternalCardTypeChanged(EzSongSelectCardType _) => Schedule(() =>
        {
            if (!IsDisposed)
                syncFromState();
        });

        private void mutateSelectedInstance(Action<EzCardComponentInstance> mutator)
        {
            if (suppressWrite)
                return;

            string instanceId = EzSongSelectCardEditorState.SelectedInstanceId;
            if (string.IsNullOrEmpty(instanceId))
                return;

            var cardType = EzSongSelectCardEditorState.PreviewCardType;

            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
            {
                var target = cfg.GetCardConfig(cardType).Components.FirstOrDefault(c => string.Equals(c.Id, instanceId, StringComparison.Ordinal));
                if (target != null)
                    mutator(target);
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

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var config = EzSongSelectCardEditorState.EnsureLoaded(storage);
                var cardType = EzSongSelectCardEditorState.PreviewCardType;
                var instance = EzSongSelectCardEditorState.GetSelectedInstance(config, cardType);

                if (instance == null)
                {
                    noSelectionMessage.Alpha = 1;
                    selectedLabel.Alpha = 0;
                    selectedPropsContainer.Alpha = 0;
                    starGlyphPropsContainer.Alpha = 0;
                    return;
                }

                noSelectionMessage.Alpha = 0;
                selectedLabel.Alpha = 1;
                selectedPropsContainer.Alpha = 1;
                selectedLabel.Text = $"当前实例：{EzSongSelectCardElementCatalog.GetDisplayName(instance.Type)} [{instance.Id}]";

                elementVisibleBindable.Value = instance.Visible;
                elementXBindable.Value = instance.X;
                elementYBindable.Value = instance.Y;
                elementScaleXBindable.Value = instance.ScaleX;
                elementScaleYBindable.Value = instance.ScaleY;
                elementRotationBindable.Value = instance.Rotation;
                elementSizeBindable.Value = instance.Size;
                elementAnchorBindable.Value = EzSongSelectCardConfig.NormalizeCardAnchor(instance.Anchor);
                elementOriginBindable.Value = EzSongSelectCardConfig.NormalizeCardAnchor(instance.Origin);

                bool isStarRating = string.Equals(instance.Type, EzSongSelectCardElementCatalog.KEY_STAR_RATING, StringComparison.Ordinal);
                starGlyphPropsContainer.Alpha = isStarRating ? 1 : 0;

                if (isStarRating)
                {
                    useThemeGlyphsBindable.Value = instance.UseThemeGlyphs ?? true;
                    themeNameBindable.Value = instance.ThemeName ?? string.Empty;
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
                EzSongSelectCardEditorState.ConfigChanged -= onExternalStateChanged;
                EzSongSelectCardEditorState.SelectionChanged -= onExternalSelectionChanged;
                EzSongSelectCardEditorState.PreviewCardTypeChanged -= onExternalCardTypeChanged;
            }

            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 选歌卡片「组件库」独立 Tab（仿写 <see cref="EzSkinEditorComponentLibrarySection"/>）：
    /// 严格按卡片类型过滤（4 / 13 / 16 项），复用共享 <see cref="EzComponentLibraryCardButton"/> 与真实组件工厂。
    /// </summary>
    public partial class EzSongSelectCardLibrarySection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Storage storage { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private Ez2ConfigManager? ezConfig { get; set; }

        [Resolved(canBeNull: true)]
        private IBindable<WorkingBeatmap>? workingBeatmap { get; set; }

        private FillFlowContainer cardLibraryFlow = null!;

        public EzSongSelectCardLibrarySection()
            : base(
                EzEditorStrings.GROUP_SONG_SELECT_CARD_LIBRARY,
                EzEditorStrings.CARD_LIBRARY_RAIL_PRIMARY,
                EzEditorStrings.LIBRARY_RAIL_COMPONENT)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardEditorState.EnsureLoaded(storage);

            Children = new Drawable[]
            {
                new OsuSpriteText
                {
                    RelativeSizeAxes = Axes.X,
                    Text = SectionTitle,
                    Font = OsuFont.Default.With(size: 15, weight: FontWeight.SemiBold),
                },
                new Box
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 1,
                    Colour = Colour4.White.Opacity(0.1f),
                    Margin = new MarginPadding { Vertical = 2 },
                },
                cardLibraryFlow = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(4),
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            EzSongSelectCardEditorState.PreviewCardTypeChanged += onPreviewCardTypeChanged;
            EzSongSelectCardEditorState.PreviewRankChanged += onPreviewRankChanged;
            rebuildLibraryCards();
        }

        private void onPreviewCardTypeChanged(EzSongSelectCardType _) => Schedule(() =>
        {
            if (!IsDisposed)
                rebuildLibraryCards();
        });

        private void onPreviewRankChanged(ScoreRank _) => Schedule(() =>
        {
            if (!IsDisposed)
                rebuildLibraryCards();
        });

        private void rebuildLibraryCards()
        {
            cardLibraryFlow.Clear();

            var cardType = EzSongSelectCardEditorState.PreviewCardType;
            var previewRank = EzSongSelectCardEditorState.PreviewRank;
            string globalTheme = ezConfig?.Get<string>(Ez2Setting.GameThemeName) ?? string.Empty;

            foreach (var entry in EzSongSelectCardElementCatalog.ForCardType(cardType))
            {
                string key = entry.Key;
                Drawable preview = EzSongSelectCardVisualFactory.Create(key, workingBeatmap?.Value, previewRank, globalTheme);

                cardLibraryFlow.Add(new EzComponentLibraryCardButton(preview, this, entry.DisplayName)
                {
                    Action = () => EzSongSelectCardEditorState.AddComponentInstance(storage, cardType, key),
                });
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
            {
                EzSongSelectCardEditorState.PreviewCardTypeChanged -= onPreviewCardTypeChanged;
                EzSongSelectCardEditorState.PreviewRankChanged -= onPreviewRankChanged;
            }

            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 选歌卡片「背景布局」小节：底图 PNG 去前缀相对路径下拉、统一 Background/Cover 变换（X/Y/ScaleX/ScaleY/Rotation/Anchor/Origin）、圆角与色值。
    /// </summary>
    public partial class EzSongSelectCardBackgroundSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<string> customBackgroundPathBindable = new Bindable<string>(string.Empty);
        private readonly BindableFloat cornerRadiusBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_CORNER_RADIUS, Precision = 1f };
        private readonly Bindable<Colour4> backgroundColourBindable = new Bindable<Colour4>(Color4.White);
        private readonly Bindable<Colour4> tintColourBindable = new Bindable<Colour4>(Color4.White);
        private readonly BindableBool difficultyTintEnabledBindable = new BindableBool(false);
        private readonly BindableFloat difficultyTintOpacityBindable = new BindableFloat { MinValue = 0f, MaxValue = 1f, Precision = 0.01f, Value = EzSongSelectCardTypeConfig.DEFAULT_DIFFICULTY_TINT_OPACITY };

        private readonly LayerTransformBindables backgroundBindables = new LayerTransformBindables();
        private readonly LayerTransformBindables coverBindables = new LayerTransformBindables();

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

            backgroundDropdown = new EzFastOptionalStringDropdown
            {
                LabelText = "自定义底图 (EzResources/SongSelect)",
                EmptyLabel = "无",
                Current = customBackgroundPathBindable,
            };

            var children = new List<Drawable>
            {
                backgroundDropdown,
                new SettingsButton
                {
                    Text = "重新扫描底图 PNG",
                    Action = refreshBackgroundItems,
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
                new SettingsCheckbox
                {
                    LabelText = "按难度渐变染色",
                    Current = difficultyTintEnabledBindable,
                },
                new SettingsSlider<float>
                {
                    LabelText = "难度染色强度",
                    Current = difficultyTintOpacityBindable,
                    KeyboardStep = 0.01f,
                    DisplayAsPercentage = true,
                },
            };

            children.AddRange(createLayerControls("自定义底图变换 (Background)", backgroundBindables));
            children.AddRange(createLayerControls("谱面封面变换 (Cover)", coverBindables));

            Children = children;
            refreshBackgroundItems();
        }

        private static IEnumerable<Drawable> createLayerControls(string heading, LayerTransformBindables b) =>
        [
            new Box
            {
                RelativeSizeAxes = Axes.X,
                Height = 1,
                Colour = Color4.White.Opacity(0.12f),
                Margin = new MarginPadding { Vertical = 4 },
            },
            new OsuSpriteText
            {
                RelativeSizeAxes = Axes.X,
                Text = heading,
                Font = OsuFont.Default.With(size: 13, weight: FontWeight.SemiBold),
                Colour = Color4.White.Opacity(0.9f),
            },
            new SettingsCheckbox { LabelText = "显示", Current = b.Visible },
            new SettingsSlider<float> { LabelText = "X 偏移", Current = b.X, KeyboardStep = 1f },
            new SettingsSlider<float> { LabelText = "Y 偏移", Current = b.Y, KeyboardStep = 1f },
            new SettingsSlider<float> { LabelText = "X 缩放 (ScaleX)", Current = b.ScaleX, KeyboardStep = 0.05f },
            new SettingsSlider<float> { LabelText = "Y 缩放 (ScaleY)", Current = b.ScaleY, KeyboardStep = 0.05f },
            new SettingsSlider<float> { LabelText = "旋转角度 (Rotation)", Current = b.Rotation, KeyboardStep = 1f },
            new EzFastSettingsEnumDropdown<EzCardAnchor> { LabelText = "锚点 (Anchor)", Current = b.Anchor },
            new EzFastSettingsEnumDropdown<EzCardAnchor> { LabelText = "原点 (Origin)", Current = b.Origin },
        ];

        protected override void LoadComplete()
        {
            base.LoadComplete();

            customBackgroundPathBindable.BindValueChanged(e => mutateTypeConfig(c => c.CustomBackgroundPath = e.NewValue ?? string.Empty));
            cornerRadiusBindable.BindValueChanged(e => mutateTypeConfig(c => c.CornerRadius = e.NewValue));
            backgroundColourBindable.BindValueChanged(e => mutateTypeConfig(c => c.BackgroundColour = EzSongSelectCardConfig.NormalizeHexColour(e.NewValue.ToHex(), EzSongSelectCardTypeConfig.DEFAULT_BACKGROUND_COLOUR)));
            tintColourBindable.BindValueChanged(e => mutateTypeConfig(c => c.TintColour = EzSongSelectCardConfig.NormalizeHexColour(e.NewValue.ToHex(), EzSongSelectCardTypeConfig.DEFAULT_TINT_COLOUR)));
            difficultyTintEnabledBindable.BindValueChanged(e => mutateTypeConfig(c => c.DifficultyTintEnabled = e.NewValue));
            difficultyTintOpacityBindable.BindValueChanged(e => mutateTypeConfig(c => c.DifficultyTintOpacity = e.NewValue));

            bindLayerTransform(backgroundBindables, c => c.Background);
            bindLayerTransform(coverBindables, c => c.Cover);

            EzSongSelectCardEditorState.PreviewCardTypeChanged += onPreviewCardTypeChanged;
            syncFromState();
        }

        private void bindLayerTransform(LayerTransformBindables b, Func<EzSongSelectCardTypeConfig, EzCardLayerTransform> selector)
        {
            b.Visible.BindValueChanged(e => mutateTypeConfig(c => selector(c).Visible = e.NewValue));
            b.X.BindValueChanged(e => mutateTypeConfig(c => selector(c).X = e.NewValue));
            b.Y.BindValueChanged(e => mutateTypeConfig(c => selector(c).Y = e.NewValue));
            b.ScaleX.BindValueChanged(e => mutateTypeConfig(c => selector(c).ScaleX = e.NewValue));
            b.ScaleY.BindValueChanged(e => mutateTypeConfig(c => selector(c).ScaleY = e.NewValue));
            b.Rotation.BindValueChanged(e => mutateTypeConfig(c => selector(c).Rotation = e.NewValue));
            b.Anchor.BindValueChanged(e => mutateTypeConfig(c => selector(c).Anchor = e.NewValue));
            b.Origin.BindValueChanged(e => mutateTypeConfig(c => selector(c).Origin = e.NewValue));
        }

        private void onPreviewCardTypeChanged(EzSongSelectCardType _) => Schedule(() =>
        {
            if (!IsDisposed)
                syncFromState();
        });

        private void mutateTypeConfig(Action<EzSongSelectCardTypeConfig> mutator)
        {
            if (suppressWrite)
                return;

            var cardType = EzSongSelectCardEditorState.PreviewCardType;
            EzSongSelectCardEditorState.MutateAndSave(storage, cfg => mutator(cfg.GetCardConfig(cardType)));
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
                var typeConfig = config.GetCardConfig(EzSongSelectCardEditorState.PreviewCardType);

                customBackgroundPathBindable.Value = typeConfig.CustomBackgroundPath ?? string.Empty;
                cornerRadiusBindable.Value = typeConfig.CornerRadius;
                backgroundColourBindable.Value = EzCustomCardLayoutCalculator.ParseColourOrDefault(typeConfig.BackgroundColour, Color4.Black);
                tintColourBindable.Value = EzCustomCardLayoutCalculator.ParseColourOrDefault(typeConfig.TintColour, Color4.White);
                difficultyTintEnabledBindable.Value = typeConfig.DifficultyTintEnabled;
                difficultyTintOpacityBindable.Value = typeConfig.DifficultyTintOpacity;

                backgroundBindables.Apply(typeConfig.Background);
                coverBindables.Apply(typeConfig.Cover);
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
                EzSongSelectCardEditorState.PreviewCardTypeChanged -= onPreviewCardTypeChanged;

            base.Dispose(isDisposing);
        }

        private sealed class LayerTransformBindables
        {
            public readonly BindableBool Visible = new BindableBool(true);
            public readonly BindableFloat X = new BindableFloat { MinValue = -600f, MaxValue = 600f, Precision = 1f };
            public readonly BindableFloat Y = new BindableFloat { MinValue = -300f, MaxValue = 300f, Precision = 1f };
            public readonly BindableFloat ScaleX = new BindableFloat { MinValue = -5f, MaxValue = 5f, Precision = 0.05f, Value = 1f };
            public readonly BindableFloat ScaleY = new BindableFloat { MinValue = -5f, MaxValue = 5f, Precision = 0.05f, Value = 1f };
            public readonly BindableFloat Rotation = new BindableFloat { MinValue = -180f, MaxValue = 180f, Precision = 1f };
            public readonly Bindable<EzCardAnchor> Anchor = new Bindable<EzCardAnchor>(EzCardAnchor.CentreLeft);
            public readonly Bindable<EzCardAnchor> Origin = new Bindable<EzCardAnchor>(EzCardAnchor.CentreLeft);

            public void Apply(EzCardLayerTransform transform)
            {
                Visible.Value = transform.Visible;
                X.Value = transform.X;
                Y.Value = transform.Y;
                ScaleX.Value = transform.ScaleX;
                ScaleY.Value = transform.ScaleY;
                Rotation.Value = transform.Rotation;
                Anchor.Value = EzSongSelectCardConfig.NormalizeCardAnchor(transform.Anchor);
                Origin.Value = EzSongSelectCardConfig.NormalizeCardAnchor(transform.Origin);
            }
        }
    }

    /// <summary>
    /// 选歌卡片「点灯样式」小节：当前卡片左侧灯带宽度与 F/D/C/B/A/S/SH/X/XH 九键带 Alpha 色表。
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

                var cardType = EzSongSelectCardEditorState.PreviewCardType;
                EzSongSelectCardEditorState.MutateAndSave(storage, cfg => cfg.GetCardConfig(cardType).LampStripWidth = e.NewValue);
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

            EzSongSelectCardEditorState.PreviewCardTypeChanged += onPreviewCardTypeChanged;
            syncFromState();
        }

        private void onPreviewCardTypeChanged(EzSongSelectCardType _) => Schedule(() =>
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
                lampStripWidthBindable.Value = config.GetCardConfig(EzSongSelectCardEditorState.PreviewCardType).LampStripWidth;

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
                EzSongSelectCardEditorState.PreviewCardTypeChanged -= onPreviewCardTypeChanged;

            base.Dispose(isDisposing);
        }
    }

    /// <summary>
    /// 选歌组「谱面布局」小节：仅保留 5 组相邻卡片间距与 Grouped/Flat X 轴偏移公式（三类卡片高度已迁回「谱面卡片」）。
    /// </summary>
    public partial class EzSongSelectCardLayoutSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<EzSongSelectCardLayoutMode> layoutModeBindable = new Bindable<EzSongSelectCardLayoutMode>(EzSongSelectCardLayoutMode.Grouped);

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

            spacingSetToSetBindable.BindValueChanged(e => mutateLayout(l => l.SpacingSetToSet = e.NewValue));
            spacingSetToDiffBindable.BindValueChanged(e => mutateLayout(l => l.SpacingSetToDifficulty = e.NewValue));
            spacingDiffToDiffBindable.BindValueChanged(e => mutateLayout(l => l.SpacingDifficultyToDifficulty = e.NewValue));
            spacingDiffToSetBindable.BindValueChanged(e => mutateLayout(l => l.SpacingDifficultyToSet = e.NewValue));
            spacingSingleToSingleBindable.BindValueChanged(e => mutateLayout(l => l.SpacingSingleToSingle = e.NewValue));

            layoutModeBindable.BindValueChanged(_ => syncXOffsetFromState());
            xOffsetModeBindable.BindValueChanged(e => mutateXOffset(e.NewValue, xOffsetBaseBindable.Value, xOffsetFactorBindable.Value));
            xOffsetBaseBindable.BindValueChanged(e => mutateXOffset(xOffsetModeBindable.Value, e.NewValue, xOffsetFactorBindable.Value));
            xOffsetFactorBindable.BindValueChanged(e => mutateXOffset(xOffsetModeBindable.Value, xOffsetBaseBindable.Value, e.NewValue));

            syncFromState();
        }

        private void mutateLayout(Action<EzSongSelectLayoutConfig> mutator)
        {
            if (suppressWrite)
                return;

            EzSongSelectCardEditorState.MutateAndSave(storage, cfg => mutator(cfg.Layout));
        }

        private void mutateXOffset(EzSongSelectCardXOffsetMode mode, float baseOffset, float factor)
        {
            if (suppressWrite)
                return;

            bool isFlat = layoutModeBindable.Value == EzSongSelectCardLayoutMode.Flat;
            EzSongSelectCardEditorState.MutateAndSave(storage, cfg =>
            {
                if (isFlat)
                {
                    cfg.Layout.FlatXOffsetMode = mode;
                    cfg.Layout.FlatXOffsetBase = baseOffset;
                    cfg.Layout.FlatXOffsetFactor = factor;
                }
                else
                {
                    cfg.Layout.GroupedXOffsetMode = mode;
                    cfg.Layout.GroupedXOffsetBase = baseOffset;
                    cfg.Layout.GroupedXOffsetFactor = factor;
                }
            });
        }

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var layout = EzSongSelectCardEditorState.EnsureLoaded(storage).Layout;

                spacingSetToSetBindable.Value = layout.SpacingSetToSet;
                spacingSetToDiffBindable.Value = layout.SpacingSetToDifficulty;
                spacingDiffToDiffBindable.Value = layout.SpacingDifficultyToDifficulty;
                spacingDiffToSetBindable.Value = layout.SpacingDifficultyToSet;
                spacingSingleToSingleBindable.Value = layout.SpacingSingleToSingle;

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
                var layout = EzSongSelectCardEditorState.EnsureLoaded(storage).Layout;
                bool isFlat = layoutModeBindable.Value == EzSongSelectCardLayoutMode.Flat;

                xOffsetModeBindable.Value = isFlat ? layout.FlatXOffsetMode : layout.GroupedXOffsetMode;
                xOffsetBaseBindable.Value = isFlat ? layout.FlatXOffsetBase : layout.GroupedXOffsetBase;
                xOffsetFactorBindable.Value = isFlat ? layout.FlatXOffsetFactor : layout.GroupedXOffsetFactor;
            }
            finally
            {
                suppressWrite = previous;
            }
        }
    }
}
