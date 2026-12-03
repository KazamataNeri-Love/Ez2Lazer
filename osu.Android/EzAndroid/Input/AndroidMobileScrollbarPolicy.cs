// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Graphics.Containers;

namespace osu.Android.EzAndroid.Input
{
    public class AndroidMobileScrollbarPolicy : IMobileScrollbarPolicy
    {
        public float CarouselScrollbarTouchWidth => 40;

        public float CarouselScrollbarVisualWidth => 16;

        public float CarouselScrollbarMinimumDimSize => 64;
    }
}
