// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Background.Pixiv;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Localization;
using osu.Game.EzOsuGame.Overlays;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Rulesets;

namespace osu.Game.Overlays.Settings.Sections.UserInterface
{
    public partial class MainMenuSettings : SettingsSubsection
    {
        protected override LocalisableString Header => UserInterfaceStrings.MainMenuHeader;

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager config, Ez2ConfigManager ezConfig,
                          PixivBackgroundCoordinator pixivBackgroundCoordinator,
                          INotificationOverlay? notifications, Storage storage)
        {
            var backgroundSource = config.GetBindable<BackgroundSource>(OsuSetting.MenuBackgroundSource);

            Children = new Drawable[]
            {
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = UserInterfaceStrings.ShowMenuTips,
                    Current = config.GetBindable<bool>(OsuSetting.MenuTips)
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = EzSettingsStrings.HIDE_MAIN_MENU_ONLINE_BANNER,
                    HintText = EzSettingsStrings.HIDE_MAIN_MENU_ONLINE_BANNER_TOOLTIP,
                    Current = ezConfig.GetBindable<bool>(Ez2Setting.HideMainMenuOnlineBanner),
                })
                {
                    Keywords = new[] { "main menu", "banner", "news", "advertisement", "ui" }
                },
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = UserInterfaceStrings.InterfaceVoices,
                    Current = config.GetBindable<bool>(OsuSetting.MenuVoice)
                })
                {
                    Keywords = new[] { "intro", "welcome" },
                },
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = UserInterfaceStrings.OsuMusicTheme,
                    Current = config.GetBindable<bool>(OsuSetting.MenuMusic)
                })
                {
                    Keywords = new[] { "intro", "welcome" },
                },
                new SettingsItemV2(new FormEnumDropdown<IntroSequence>
                {
                    Caption = UserInterfaceStrings.IntroSequence,
                    Current = config.GetBindable<IntroSequence>(OsuSetting.IntroSequence),
                }),
                new EzIntroMusicSettings(ezConfig, storage, notifications),
                new SettingsItemV2(new FormEnumDropdown<SoloSongSelectSource>
                {
                    Caption = EzSongSelectStrings.SOLO_SCREEN_SOURCE,
                    HintText = EzSongSelectStrings.SOLO_SCREEN_SOURCE_DESCRIPTION,
                    Current = ezConfig.GetBindable<SoloSongSelectSource>(Ez2Setting.SoloSongSelectSource),
                }),
                new SettingsItemV2(new FormEnumDropdown<BackgroundSource>
                {
                    Caption = UserInterfaceStrings.BackgroundSource,
                    Current = backgroundSource,
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = EzSettingsStrings.SONG_SELECT_EZ_BACKGROUND,
                    HintText = EzSettingsStrings.SONG_SELECT_EZ_BACKGROUND_TOOLTIP,
                    Current = ezConfig.GetBindable<bool>(Ez2Setting.SongSelectUseEzBackground),
                }),
                new EzPixivBackgroundSettings(ezConfig, pixivBackgroundCoordinator, notifications, backgroundSource),
                new SettingsItemV2(new FormEnumDropdown<SeasonalBackgroundMode>
                {
                    Caption = UserInterfaceStrings.SeasonalBackgrounds,
                    HintText = UserInterfaceStrings.SeasonalBackgroundsDescription,
                    Current = config.GetBindable<SeasonalBackgroundMode>(OsuSetting.SeasonalBackgroundMode),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = UserInterfaceStrings.FestiveTheming,
                    HintText = UserInterfaceStrings.FestiveThemingDescription,
                    Current = config.GetBindable<bool>(OsuSetting.FestiveTheming)
                })
                {
                    Keywords = new[] { "christmas", "xmas" },
                },
            };
        }
    }
}
