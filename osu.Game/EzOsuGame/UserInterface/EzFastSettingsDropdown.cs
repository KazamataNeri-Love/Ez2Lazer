// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays.Settings;
using osuTK;

namespace osu.Game.EzOsuGame.UserInterface
{
    /// <summary>
    /// 快速开合下拉菜单基类（不修改上游 <see cref="OsuDropdown{T}"/>），开合与尺寸动画时长为 80ms。
    /// </summary>
    public partial class EzFastSettingsDropdown<T> : SettingsDropdown<T>
    {
        public const double ANIMATION_DURATION = 80;

        protected override OsuDropdown<T> CreateDropdown() => new FastDropdownControl();

        protected partial class FastDropdownControl : DropdownControl
        {
            protected override DropdownMenu CreateMenu() => new FastDropdownMenu { MaxHeight = 200 };
        }

        internal partial class FastDropdownMenu : OsuDropdown<T>.OsuDropdownMenu
        {
            private bool wasOpened;
            private Vector2? targetSize;

            protected override void AnimateOpen()
            {
                wasOpened = true;
                this.FadeIn(ANIMATION_DURATION, Easing.OutQuint);
            }

            protected override void AnimateClose()
            {
                if (wasOpened)
                    this.FadeOut(ANIMATION_DURATION, Easing.OutQuint);
            }

            protected override void UpdateSize(Vector2 newSize)
            {
                if (newSize == targetSize)
                    return;

                targetSize = newSize;

                if (Direction == Direction.Vertical)
                {
                    Width = newSize.X;
                    this.ResizeHeightTo(newSize.Y, ANIMATION_DURATION, Easing.OutQuint);
                }
                else
                {
                    Height = newSize.Y;
                    this.ResizeWidthTo(newSize.X, ANIMATION_DURATION, Easing.OutQuint);
                }
            }
        }
    }

    /// <summary>
    /// 快速开合枚举下拉控件（不修改上游 <see cref="OsuDropdown{T}"/>），开合与尺寸动画时长为 80ms。
    /// </summary>
    public partial class EzFastSettingsEnumDropdown<T> : SettingsEnumDropdown<T>
        where T : struct, Enum
    {
        protected override OsuDropdown<T> CreateDropdown() => new FastEnumDropdownControl();

        protected partial class FastEnumDropdownControl : DropdownControl
        {
            protected override DropdownMenu CreateMenu() => new EzFastSettingsDropdown<T>.FastDropdownMenu { MaxHeight = 200 };
        }
    }

    /// <summary>
    /// 支持空字符串显示标签的快速开合字符串下拉控件。
    /// </summary>
    public partial class EzFastOptionalStringDropdown : EzFastSettingsDropdown<string>
    {
        public LocalisableString EmptyLabel { get; init; }

        protected override OsuDropdown<string> CreateDropdown() => new FastNoneLabelDropdown { EmptyLabel = EmptyLabel };

        private partial class FastNoneLabelDropdown : FastDropdownControl
        {
            public LocalisableString EmptyLabel { get; init; }

            protected override LocalisableString GenerateItemText(string item)
                => string.IsNullOrEmpty(item) ? EmptyLabel : item;
        }
    }
}
