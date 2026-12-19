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
                new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = SettingsPanel.CONTENT_PADDING,
                    Child = new FormFileSelector(SupportedExtensions.AUDIO_EXTENSIONS)
                    {
                        Caption = EzSettingsStrings.INTRO_CUSTOM_MUSIC_FILE,
                        HintText = EzSettingsStrings.INTRO_CUSTOM_MUSIC_FILE_TOOLTIP,
                        Current = selectedFile,
                    },
                },
                new SettingsButtonV2
                {
                    Text = EzSettingsStrings.INTRO_CUSTOM_MUSIC_RESET,
                    TooltipText = EzSettingsStrings.INTRO_CUSTOM_MUSIC_RESET_TOOLTIP,
                    Action = RestoreDefaults,
                },
            };

            // 重建时先还原已保存的显示状态，再注册导入监听：还原赋值不得触发重新导入或覆盖用户音频。
            string savedPath = EzIntroMusic.GetConfiguredPath(ezConfig);
            if (!string.IsNullOrEmpty(savedPath))
                selectedFile.Value = new FileInfo(storage.GetFullPath($"{EzModifyPath.RESOURCES_PATH}/{savedPath}"));

            selectedFile.BindValueChanged(change => { if (change.NewValue != null) ImportFile(change.NewValue); });
        }

        public bool ImportFile(FileInfo source)
        {
            if (!source.Exists || Array.IndexOf(SupportedExtensions.AUDIO_EXTENSIONS, source.Extension.ToLowerInvariant()) < 0)
                return false;

            try
            {
                Storage introStorage = storage.GetStorageForDirectory($"{EzModifyPath.RESOURCES_PATH}/{EzIntroMusic.RESOURCE_DIRECTORY}");
                string fileName = Path.GetFileName(source.Name);
                // 参数左到右求值：先取目标路径、再整份读入内存，最后落盘——即使目标就是源文件也不会截断或共享冲突。
                File.WriteAllBytes(introStorage.GetFullPath(fileName), File.ReadAllBytes(source.FullName));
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

        public void RestoreDefaults()
        {
            ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, false);
            ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, string.Empty);
            selectedFile.Value = null;
        }
    }
}
