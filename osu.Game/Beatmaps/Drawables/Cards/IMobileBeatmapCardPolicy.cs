// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Beatmaps.Drawables.Cards
{
    /// <summary>
    /// Provides optional tap-based expansion behavior for beatmap cards on mobile.
    /// </summary>
    public interface IMobileBeatmapCardPolicy
    {
        /// <summary>
        /// Whether tapping a card toggles its expanded state instead of invoking its default action.
        /// </summary>
        bool UseTapToToggleExpansion { get; }

        /// <summary>
        /// The action-button width while card details are expanded.
        /// </summary>
        float ButtonsExpandedWidth { get; }

        /// <summary>
        /// Notifies that a card became the active expanded card.
        /// </summary>
        void NotifyExpanded(BeatmapCard card);

        /// <summary>
        /// Notifies on the update thread that a card is no longer expanded or is being removed.
        /// Implementations should only clear the tracked card when <paramref name="card"/> is the current expanded card.
        /// </summary>
        void NotifyCollapsed(BeatmapCard card);

        /// <summary>
        /// Collapses the active expanded card, if any.
        /// </summary>
        void CollapseCurrent();
    }
}
