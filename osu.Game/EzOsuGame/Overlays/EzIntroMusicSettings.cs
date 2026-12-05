// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Localization;
using osu.Game.EzOsuGame.Startup;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.Settings;
using osu.Game.Utils;
using osuTK;

namespace osu.Game.EzOsuGame.Overlays
{
    /// <summary>「主菜单 → 启动动画」下的自选开场音乐：开关、文件选择与恢复默认。</summary>
    public partial class EzIntroMusicSettings : FillFlowContainer
    {
        private readonly Ez2ConfigManager ezConfig;
        private readonly Storage storage;
        private readonly INotificationOverlay? notifications;
        private readonly Bindable<FileInfo?> selectedFile = new Bindable<FileInfo?>();

        public EzIntroMusicSettings(Ez2ConfigManager ezConfig, Storage storage, INotificationOverlay? notifications)
        {
            this.ezConfig = ezConfig;
            this.storage = storage;
            this.notifications = notifications;
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Direction = FillDirection.Vertical;
            Spacing = new Vector2(0, SettingsSection.ITEM_SPACING_V2);

            Children = new Drawable[]
            {
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = EzSettingsStrings.INTRO_CUSTOM_MUSIC_ENABLED,
                    HintText = EzSettingsStrings.INTRO_CUSTOM_MUSIC_ENABLED_TOOLTIP,
                    Current = ezConfig.GetBindable<bool>(Ez2Setting.IntroCustomMusicEnabled),
                }),
                new FormFileSelector(SupportedExtensions.AUDIO_EXTENSIONS)
                {
                    Caption = EzSettingsStrings.INTRO_CUSTOM_MUSIC_FILE,
                    HintText = EzSettingsStrings.INTRO_CUSTOM_MUSIC_FILE_TOOLTIP,
                    Current = selectedFile,
                },
                new SettingsButtonV2
                {
                    Text = EzSettingsStrings.INTRO_CUSTOM_MUSIC_RESET,
                    TooltipText = EzSettingsStrings.INTRO_CUSTOM_MUSIC_RESET_TOOLTIP,
                    Action = RestoreDefaults,
                },
            };

            selectedFile.BindValueChanged(change => { if (change.NewValue != null) ImportFile(change.NewValue); });
        }

        /// <summary>复制音频到 <c>EzResources/Intro/</c> 并写入配置；失败时保留原设置。</summary>
        public bool ImportFile(FileInfo source)
        {
            if (!source.Exists || Array.IndexOf(SupportedExtensions.AUDIO_EXTENSIONS, source.Extension.ToLowerInvariant()) < 0)
                return false;

            try
            {
                Storage introStorage = storage.GetStorageForDirectory($"{EzModifyPath.RESOURCES_PATH}/{EzIntroMusic.RESOURCE_DIRECTORY}");
                string fileName = Path.GetFileName(source.Name);

                // 先整份读入再写出：即使目标就是该文件本身也不会截断源文件。
                using (Stream output = introStorage.GetStream(fileName, FileAccess.Write, FileMode.Create))
                    output.Write(File.ReadAllBytes(source.FullName));
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, $"{EzIntroMusic.RESOURCE_DIRECTORY}/{fileName}");
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, true);
                return true;
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to import custom intro music.");
                notifications?.Post(new SimpleNotification { Text = EzSettingsStrings.INTRO_CUSTOM_MUSIC_IMPORT_FAILED });
                return false;
            }
        }

        /// <summary>退出自定义开场并清除所选音乐，恢复原「启动动画」设置。</summary>
        public void RestoreDefaults()
        {
            ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, false);
            ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, string.Empty);
            selectedFile.Value = null;
        }
    }
}
