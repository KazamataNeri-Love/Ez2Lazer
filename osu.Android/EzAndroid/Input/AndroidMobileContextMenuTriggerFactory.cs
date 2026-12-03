// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Cursor;
using osu.Game.Graphics.UserInterface;
using osuTK;

namespace osu.Android.EzAndroid.Input
{
    internal sealed class AndroidMobileContextMenuTriggerFactory : IMobileContextMenuTriggerFactory
    {
        public Drawable CreateTrigger(IHasContextMenu target, MobileContextMenuTriggerHost host)
        {
            float size = host == MobileContextMenuTriggerHost.LeaderboardScore ? 40 : 34;

            return new AndroidContextMenuTriggerButton(target)
            {
                Size = new Vector2(size),
            };
        }
    }
}
