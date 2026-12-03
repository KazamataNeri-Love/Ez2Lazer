// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Graphics.Containers
{
    /// <summary>
    /// Provides optional sizing for the carousel scrollbar on touch devices.
    /// </summary>
    public interface IMobileScrollbarPolicy
    {
        /// <summary>
        /// The width of the scrollbar's touch target.
        /// </summary>
        float CarouselScrollbarTouchWidth { get; }

        /// <summary>
        /// The resting width of the visible scrollbar.
        /// </summary>
        float CarouselScrollbarVisualWidth { get; }

        /// <summary>
        /// The minimum length of the scrollbar thumb.
        /// </summary>
        float CarouselScrollbarMinimumDimSize { get; }
    }
}
