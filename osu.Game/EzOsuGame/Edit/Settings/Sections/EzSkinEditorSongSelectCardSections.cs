// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Platform;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Localization;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Overlays.Settings;
using osuTK;

namespace osu.Game.EzOsuGame.Edit.Settings.Sections
{
    /// <summary>
    /// 谱面布局 X 轴偏移编辑目标模式。
    /// </summary>
    public enum EzSongSelectCardLayoutMode
    {
        GroupedSet,
        GroupedDifficulty,
        Flat,
    }

    /// <summary>
    /// 「谱面布局」小节：启用总开关、三类卡片高度、5 组间距、X 轴偏移公式与选中动画偏移。
    /// </summary>
    public partial class EzSongSelectCardLayoutSection : EzSkinEditorSettingsGroup
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private Storage storage { get; set; } = null!;

        private readonly Bindable<EzSongSelectCardLayoutMode> layoutModeBindable = new Bindable<EzSongSelectCardLayoutMode>(EzSongSelectCardLayoutMode.GroupedSet);

        private readonly BindableFloat setCardHeightBindable = new BindableFloat(EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_SET) { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };
        private readonly BindableFloat difficultyCardHeightBindable = new BindableFloat(EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_DIFFICULTY) { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };
        private readonly BindableFloat singleCardHeightBindable = new BindableFloat(EzSongSelectCardConfig.DEFAULT_CARD_HEIGHT_STANDALONE) { MinValue = EzSongSelectCardConfig.MIN_CARD_HEIGHT, MaxValue = EzSongSelectCardConfig.MAX_CARD_HEIGHT, Precision = 1f };

        private readonly BindableFloat spacingSetToSetBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingSetToDiffBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingDiffToDiffBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingDiffToSetBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };
        private readonly BindableFloat spacingSingleToSingleBindable = new BindableFloat { MinValue = 0f, MaxValue = EzSongSelectCardConfig.MAX_SPACING, Precision = 1f };

        private readonly Bindable<EzSongSelectCardXOffsetMode> xOffsetModeBindable = new Bindable<EzSongSelectCardXOffsetMode>(EzSongSelectCardXOffsetMode.Default);
        private readonly BindableFloat xOffsetBaseBindable = new BindableFloat { MinValue = -300f, MaxValue = 300f, Precision = 1f };
        private readonly BindableFloat xOffsetFactorBindable = new BindableFloat { MinValue = -50f, MaxValue = 50f, Precision = 0.5f };
        private readonly BindableFloat selectedAnimationOffsetBindable = new BindableFloat { MinValue = -1000f, MaxValue = 1000f, Precision = 1f };

        private EzSongSelectCardConfig currentConfig = new EzSongSelectCardConfig();
        private bool suppressWrite;

        public EzSongSelectCardLayoutSection()
            : base(EzEditorStrings.GROUP_SONG_SELECT_CARD_LAYOUT)
        {
            Spacing = new Vector2(0, 8);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            currentConfig = EzSongSelectCardConfigStorage.Load(storage);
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
                    Current = setCardHeightBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "分组难度卡高度 (Difficulty)",
                    Current = difficultyCardHeightBindable,
                    KeyboardStep = 1f,
                },
                new SettingsSlider<float>
                {
                    LabelText = "不展开独立卡高度 (Single)",
                    Current = singleCardHeightBindable,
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
                    LabelText = "X 偏移编辑目标",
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
                new SettingsSlider<float>
                {
                    LabelText = "选中动画偏移 (Selected Animation Offset)",
                    Current = selectedAnimationOffsetBindable,
                    KeyboardStep = 1f,
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            setCardHeightBindable.BindValueChanged(e => mutateLayout(l => l.SetCardHeight = e.NewValue));
            difficultyCardHeightBindable.BindValueChanged(e => mutateLayout(l => l.DifficultyCardHeight = e.NewValue));
            singleCardHeightBindable.BindValueChanged(e => mutateLayout(l => l.SingleCardHeight = e.NewValue));

            spacingSetToSetBindable.BindValueChanged(e => mutateLayout(l => l.SpacingSetToSet = e.NewValue));
            spacingSetToDiffBindable.BindValueChanged(e => mutateLayout(l => l.SpacingSetToDifficulty = e.NewValue));
            spacingDiffToDiffBindable.BindValueChanged(e => mutateLayout(l => l.SpacingDifficultyToDifficulty = e.NewValue));
            spacingDiffToSetBindable.BindValueChanged(e => mutateLayout(l => l.SpacingDifficultyToSet = e.NewValue));
            spacingSingleToSingleBindable.BindValueChanged(e => mutateLayout(l => l.SpacingSingleToSingle = e.NewValue));

            layoutModeBindable.BindValueChanged(_ => syncXOffsetFromState());
            xOffsetModeBindable.BindValueChanged(e => mutateXOffset(e.NewValue, xOffsetBaseBindable.Value, xOffsetFactorBindable.Value));
            xOffsetBaseBindable.BindValueChanged(e => mutateXOffset(xOffsetModeBindable.Value, e.NewValue, xOffsetFactorBindable.Value));
            xOffsetFactorBindable.BindValueChanged(e => mutateXOffset(xOffsetModeBindable.Value, xOffsetBaseBindable.Value, e.NewValue));
            selectedAnimationOffsetBindable.BindValueChanged(e => mutateSelectedAnimationOffset(e.NewValue));

            syncFromState();
        }

        private void mutateLayout(Action<EzSongSelectLayoutConfig> mutator)
        {
            if (suppressWrite)
                return;

            mutator(currentConfig.Layout);
            currentConfig.Normalize();
            EzSongSelectCardConfigStorage.Save(storage, currentConfig);
        }

        private void mutateXOffset(EzSongSelectCardXOffsetMode mode, float baseOffset, float factor)
        {
            if (suppressWrite)
                return;

            switch (layoutModeBindable.Value)
            {
                case EzSongSelectCardLayoutMode.Flat:
                    currentConfig.Layout.FlatXOffsetMode = mode;
                    currentConfig.Layout.FlatXOffsetBase = baseOffset;
                    currentConfig.Layout.FlatXOffsetFactor = factor;
                    break;

                case EzSongSelectCardLayoutMode.GroupedDifficulty:
                    currentConfig.Layout.GroupedDifficultyXOffsetMode = mode;
                    currentConfig.Layout.GroupedDifficultyXOffsetBase = baseOffset;
                    currentConfig.Layout.GroupedDifficultyXOffsetFactor = factor;
                    break;

                default:
                    currentConfig.Layout.GroupedXOffsetMode = mode;
                    currentConfig.Layout.GroupedXOffsetBase = baseOffset;
                    currentConfig.Layout.GroupedXOffsetFactor = factor;
                    break;
            }

            currentConfig.Normalize();
            EzSongSelectCardConfigStorage.Save(storage, currentConfig);
        }

        private void mutateSelectedAnimationOffset(float value)
        {
            if (suppressWrite)
                return;

            if (layoutModeBindable.Value == EzSongSelectCardLayoutMode.GroupedDifficulty)
                currentConfig.Layout.GroupedDifficultySelectedAnimationOffset = value;
            else
                currentConfig.Layout.SelectedAnimationOffset = value;

            currentConfig.Normalize();
            EzSongSelectCardConfigStorage.Save(storage, currentConfig);
        }

        private void syncFromState()
        {
            suppressWrite = true;

            try
            {
                var layout = currentConfig.Layout;

                setCardHeightBindable.Value = layout.SetCardHeight;
                difficultyCardHeightBindable.Value = layout.DifficultyCardHeight;
                singleCardHeightBindable.Value = layout.SingleCardHeight;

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
                var layout = currentConfig.Layout;
                (EzSongSelectCardXOffsetMode mode, float baseOffset, float factor, float animationOffset) = layoutModeBindable.Value switch
                {
                    EzSongSelectCardLayoutMode.Flat =>
                        (layout.FlatXOffsetMode, layout.FlatXOffsetBase, layout.FlatXOffsetFactor, layout.SelectedAnimationOffset),
                    EzSongSelectCardLayoutMode.GroupedDifficulty =>
                        (layout.GroupedDifficultyXOffsetMode, layout.GroupedDifficultyXOffsetBase, layout.GroupedDifficultyXOffsetFactor, layout.GroupedDifficultySelectedAnimationOffset),
                    _ =>
                        (layout.GroupedXOffsetMode, layout.GroupedXOffsetBase, layout.GroupedXOffsetFactor, layout.SelectedAnimationOffset),
                };

                xOffsetModeBindable.Value = mode;
                xOffsetBaseBindable.Value = baseOffset;
                xOffsetFactorBindable.Value = factor;
                selectedAnimationOffsetBindable.Value = animationOffset;
            }
            finally
            {
                suppressWrite = previous;
            }
        }
    }
}
