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
    /// 选歌组「谱面布局」场景：联动真实 Song Select 列表调整 5 组相邻间距与 X 轴偏移公式（三类卡片高度归属「谱面卡片」）。
    /// </summary>
    public class SongSelectLayoutSceneStrategy : IEzSkinEditorSceneStrategy
    {
        private EzSkinEditorSettingsGroup[]? sections;

        public EzEditorSceneGroup Group => EzEditorSceneGroup.SongSelect;

        public EzEditorSceneType SceneType => EzEditorSceneType.SongSelectLayout;

        public LocalisableString TabTitle => EzEditorStrings.TAB_SONG_SELECT_LAYOUT;

        public bool IsAvailable => true;

        public bool SupportsHudLayer => false;

        public void ReleaseCachedDrawables() => sections = null;

        public IReadOnlyList<EzSkinEditorSettingsGroup> Sections => sections ??= new EzSkinEditorSettingsGroup[]
        {
            new EzSongSelectCardLayoutSection(),
        };
    }
}
