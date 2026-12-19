// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Bindables;
using osu.Framework.Graphics;

namespace osu.Game.EzOsuGame.Edit
{
    public interface IEzSkinEditorSceneSelector
    {
        Bindable<EzEditorSceneType> CurrentScene { get; }

        void SetSceneVisible(EzEditorSceneType scene, bool visible);
    }

    public interface IEzSkinEditorLayoutPolicy
    {
        bool UseHorizontalSceneSelector { get; }

        float HorizontalSceneSelectorHeight { get; }

        Drawable CreateHorizontalSceneSelector(out IEzSkinEditorSceneSelector selector);
    }
}
