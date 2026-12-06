// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Track;
using osu.Framework.Logging;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.Screens;
using osu.Game.Screens.Menu;

namespace osu.Game.EzOsuGame.Startup
{
    /// <summary>启用自选开场音乐时强制走 Welcome，其余交回上游逻辑。</summary>
    public partial class EzIntroLoader : Loader
    {
        [Resolved(CanBeNull = true)]
        private Ez2ConfigManager? ezConfig { get; set; }

        protected override OsuScreen CreateLoadableScreen()
            => EzIntroMusic.IsEnabled(ezConfig) ? new IntroWelcome(() => new MainMenu()) : base.CreateLoadableScreen();
    }

    /// <summary>自选开场音乐的路径与音轨加载，启动流程与设置页共用。</summary>
    public static class EzIntroMusic
    {
        /// <summary>音频文件在 <c>EzResources</c> 下的存放目录。</summary>
        public const string RESOURCE_DIRECTORY = @"Intro";

        /// <summary>是否启用自选开场（不校验文件，缺失时由播放端回退）。</summary>
        public static bool IsEnabled(Ez2ConfigManager? ezConfig) => ezConfig?.Get<bool>(Ez2Setting.IntroCustomMusicEnabled) == true;

        /// <summary>配置的相对路径（<c>Intro/xxx.mp3</c>），未配置时为空串。</summary>
        public static string GetConfiguredPath(Ez2ConfigManager? ezConfig) => ezConfig?.Get<string>(Ez2Setting.IntroCustomMusicPath)?.Trim() ?? string.Empty;

        /// <summary>加载自选音轨；未启用、文件缺失或无法解码时返回 null，由调用方回退内置 Welcome 音乐。</summary>
        public static Track? TryLoadTrack(Ez2ConfigManager? ezConfig, EzResourceStore? resources, AudioManager audio)
        {
            string path = GetConfiguredPath(ezConfig);

            if (!IsEnabled(ezConfig) || resources == null || string.IsNullOrEmpty(path))
                return null;

            try
            {
                using Stream? stream = resources.GetEzResourceStream(path);
                if (stream == null)
                    return null;

                Track? track = audio.GetTrackStore(resources.Files).Get(path);

                // TrackBass 的时长在音频线程异步填充，Get 返回时恒为 0；先同步触发一次加载再判定可用性。
                if (track != null && track.Length == 0) track.Seek(0);

                if (track != null && track.Length > 0)
                    return track;

                track?.Dispose();
            }
            catch (Exception e)
            {
                Logger.Error(e, $"Failed to load custom intro music ({path}).");
            }

            return null;
        }
    }
}
