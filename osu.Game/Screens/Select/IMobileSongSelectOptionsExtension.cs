// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays;

namespace osu.Game.Screens.Select
{
    /// <summary>
    /// Provides optional mobile-specific actions for the song select options popover.
    /// </summary>
    public interface IMobileSongSelectOptionsExtension
    {
        bool ShowRestoreAllHidden { get; }

        Drawable CreateSubmenuButton(OsuMenuItem submenuItem, OverlayColourProvider colourProvider);
    }
}
