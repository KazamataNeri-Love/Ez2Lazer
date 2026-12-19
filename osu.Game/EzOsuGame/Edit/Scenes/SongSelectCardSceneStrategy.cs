// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Localisation;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Edit.Settings.Sections;
using osu.Game.EzOsuGame.Localization;

namespace osu.Game.EzOsuGame.Edit.Scenes
{
    /// <summary>
    /// 选歌组「谱面卡片」场景：独立空背景放大预览单卡或 Set+差分，提供组件布局、背景布局与点灯样式编辑。
    /// </summary>
    public class SongSelectCardSceneStrategy : IEzSkinEditorSceneStrategy
    {
        private EzSkinEditorSettingsGroup[]? sections;

        public EzEditorSceneGroup Group => EzEditorSceneGroup.SongSelect;

        public EzEditorSceneType SceneType => EzEditorSceneType.SongSelectCard;

        public LocalisableString TabTitle => EzEditorStrings.TAB_SONG_SELECT_CARD;

        public bool IsAvailable => true;

        public bool SupportsHudLayer => false;

        public void ReleaseCachedDrawables() => sections = null;

        public IReadOnlyList<EzSkinEditorSettingsGroup> Sections => sections ??= new EzSkinEditorSettingsGroup[]
        {
            new EzSongSelectCardComponentsSection(),
            new EzSongSelectCardBackgroundSection(),
            new EzSongSelectCardLampSection(),
        };
    }
}
