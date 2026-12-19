// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Localisation;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.Layout;
using osu.Game.EzOsuGame.Localization;

namespace osu.Game.EzOsuGame.Edit.Scenes
{
    /// <summary>
    /// 选歌组「谱面卡片」场景：1:1 复刻原装 HUD 编辑器架构（上：HUD 属性设置，下：实时组件库）。
    /// </summary>
    public class SongSelectCardSceneStrategy : IEzSkinEditorSceneStrategy
    {
        private EzSkinEditorSettingsGroup[]? sections;

        public EzEditorSceneType SceneType => EzEditorSceneType.SongSelectCard;

        public EzEditorSceneGroup Group => EzEditorSceneGroup.SongSelect;

        public LocalisableString TabTitle => EzEditorStrings.TAB_SONG_SELECT_CARD;

        public bool SupportsHudLayer => true;

        public bool HoverExpandsSidebar => false;

        public EzLayoutRoot LayoutRoot => EzLayoutRoot.Theme;

        public void ReleaseCachedDrawables() => sections = null;

        public IReadOnlyList<EzSkinEditorSettingsGroup> Sections => sections ??=
            new[] { new EzSkinEditorHudWorkspaceSection() }
                .Concat(EzSkinEditorComponentLibrarySections.Create(rulesetScoped: false))
                .ToArray();
    }
}
