// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Cursor;

namespace osu.Game.Graphics.UserInterface
{
    public enum MobileContextMenuTriggerHost
    {
        ModPresetPanel,
        BeatmapLeaderboardScore,
        LeaderboardScore
    }

    /// <summary>
    /// Creates an optional explicit trigger for a context menu host.
    /// </summary>
    public interface IMobileContextMenuTriggerFactory
    {
        Drawable? CreateTrigger(IHasContextMenu target, MobileContextMenuTriggerHost host);
    }
}
