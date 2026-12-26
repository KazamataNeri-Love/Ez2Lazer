// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Track;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Containers;
using osu.Framework.IO.Stores;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Overlays;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Select;
using osu.Game.Skinning;

namespace osu.Game.EzOsuGame.Audio
{
    /// <summary>
    /// 皮肤系统 BGM 所处的屏幕上下文。
    /// </summary>
    public enum EzSkinBgmScreenContext
    {
        None,
        MainMenu,
        SongSelect,
    }

    /// <summary>
    /// 游戏级皮肤系统 BGM 与选歌定时试听预览控制器。
    /// 负责在主界面与选歌之间按屏幕上下文管理独立系统 BGM 音轨（同轨不断流、零全局 Duck），
    /// 并以分通道淡入淡出调度外部试听片段或谱面预览音频。
    /// </summary>
    public partial class EzSkinBgmController : CompositeDrawable
    {
        private const double bgm_fade_in_ms = 350.0;
        private const double bgm_duck_for_preview_ms = 250.0;
        private const double bgm_restore_after_preview_ms = 300.0;
        private const double preview_fade_in_ms = 100.0;
        private const double preview_fade_out_cancel_ms = 120.0;
        private const double host_preview_fade_out_end_ms = 300.0;

        [Resolved]
        private AudioManager audioManager { get; set; } = null!;

        [Resolved]
        private SkinManager skinManager { get; set; } = null!;

        [Resolved]
        private MusicController musicController { get; set; } = null!;

        private EzSkinBgmScreenContext screenContext = EzSkinBgmScreenContext.None;

        private IBindable<string>? menuBgmPathBindable;
        private IBindable<string>? selectBgmPathBindable;
        private IBindable<bool>? songPreviewEnabledBindable;
        private IBindable<bool>? songPreviewLoopBindable;
        private IBindable<double>? songPreviewCutoffSecBindable;

        private DrawableTrack? systemBgmTrack;
        private ITrackStore? systemBgmStore;
        private string? activeSystemBgmPath;
        private readonly BindableDouble systemBgmVolume = new BindableDouble(1.0) { MinValue = 0.0, MaxValue = 1.0 };
        private double systemBgmVolumeTarget = 1.0;
        private double systemBgmVolumeRatePerMs = 1.0 / bgm_fade_in_ms;

        private DrawableTrack? externalPreviewTrack;
        private ITrackStore? externalPreviewStore;
        private readonly BindableDouble externalPreviewVolume = new BindableDouble(0.0) { MinValue = 0.0, MaxValue = 1.0 };
        private double externalPreviewVolumeTarget;
        private double externalPreviewVolumeRatePerMs = 1.0 / preview_fade_in_ms;
        private double externalPreviewDurationSec;

        private DrawableTrack? fadingOutPreviewTrack;
        private ITrackStore? fadingOutPreviewStore;
        private readonly BindableDouble fadingOutPreviewVolume = new BindableDouble(0.0) { MinValue = 0.0, MaxValue = 1.0 };
        private double fadingOutPreviewRatePerMs = 1.0 / preview_fade_out_cancel_ms;

        private ITrack? attachedHostTrack;
        private readonly BindableDouble hostPreviewVolume = new BindableDouble(1.0) { MinValue = 0.0, MaxValue = 1.0 };
        private double hostPreviewVolumeTarget = 1.0;
        private double hostPreviewVolumeRatePerMs = 1.0 / preview_fade_in_ms;

        private SongSelect? attachedSongSelect;
        private Action? songSelectStartHostPreview;
        private Action? songSelectStopHostPreview;
        private Action? songSelectRestoreDefaultAudio;
        private IBindable<bool>? chartPreviewExpanded;

        private PreviewChannel activePreviewChannel = PreviewChannel.None;
        private bool fadingOutHostPreview;
        private string? activePreviewSongKey;
        private string? completedPreviewSongKey;
        private double previewElapsedSec;
        private double hostPreviewCutoffSec;

        private enum PreviewChannel
        {
            None,
            ExternalFile,
            HostBeatmap,
        }

        /// <summary>
        /// 当前屏幕是否由皮肤系统 BGM 接管（主界面或选歌且皮肤提供了有效 BGM 路径）。
        /// </summary>
        public bool IsActive => resolveDesiredSystemBgmPath() != null;

        /// <summary>
        /// 选歌界面是否配置了有效的皮肤选歌系统 BGM。
        /// </summary>
        public bool HasSkinSelectBgm => resolveBgmPathForContext(EzSkinBgmScreenContext.SongSelect) != null;

        /// <summary>
        /// 宿主选歌是否应抑制默认谱面预览播放（系统 BGM 处于主导态且当前未放行宿主谱面试听）。
        /// </summary>
        public bool ShouldSuppressHostBeatmapPreview =>
            screenContext == EzSkinBgmScreenContext.SongSelect
            && IsActive
            && activePreviewChannel != PreviewChannel.HostBeatmap
            && !fadingOutHostPreview;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            skinManager.SourceChanged += onSkinSourceChanged;
            musicController.TrackChanged += onMusicControllerTrackChanged;
            rebindSkinConfigs();
        }

        /// <summary>
        /// 由 <see cref="OsuGame.ScreenChanged"/> 通知顶层屏幕切换。
        /// </summary>
        public void NotifyScreenChanged(IOsuScreen? newScreen)
        {
            var nextContext = newScreen switch
            {
                MainMenu => EzSkinBgmScreenContext.MainMenu,
                SongSelect => EzSkinBgmScreenContext.SongSelect,
                _ => EzSkinBgmScreenContext.None,
            };

            SetScreenContext(nextContext);
        }

        /// <summary>
        /// 显式切换当前屏幕上下文并同步系统 BGM。
        /// </summary>
        public void SetScreenContext(EzSkinBgmScreenContext nextContext)
        {
            if (screenContext == nextContext)
            {
                syncSystemBgmPlayback(restoreDefaultMusicIfStopped: false);
                return;
            }

            if (screenContext == EzSkinBgmScreenContext.SongSelect && nextContext != EzSkinBgmScreenContext.SongSelect)
            {
                stopAllPreviewsImmediate(stopHostTrack: nextContext == EzSkinBgmScreenContext.MainMenu);
                activePreviewSongKey = null;
                completedPreviewSongKey = null;
            }

            screenContext = nextContext;
            syncSystemBgmPlayback(restoreDefaultMusicIfStopped: false);
        }

        /// <summary>
        /// 选歌屏幕进入前台时注册宿主预览回调并立即同步系统 BGM。
        /// </summary>
        internal void AttachSongSelect(
            SongSelect songSelect,
            Action startHostPreview,
            Action stopHostPreview,
            Action restoreDefaultAudio,
            IBindable<bool>? isChartPreviewExpanded)
        {
            attachedSongSelect = songSelect;
            songSelectStartHostPreview = startHostPreview;
            songSelectStopHostPreview = stopHostPreview;
            songSelectRestoreDefaultAudio = restoreDefaultAudio;
            chartPreviewExpanded = isChartPreviewExpanded;

            activePreviewSongKey = null;
            completedPreviewSongKey = null;
            stopAllPreviewsImmediate(stopHostTrack: false);

            screenContext = EzSkinBgmScreenContext.SongSelect;
            syncSystemBgmPlayback(restoreDefaultMusicIfStopped: false);
        }

        /// <summary>
        /// 选歌屏幕离开前台时解绑回调并停止皮肤试听通道。
        /// </summary>
        internal void DetachSongSelect(SongSelect songSelect)
        {
            if (!ReferenceEquals(attachedSongSelect, songSelect))
                return;

            bool stopHostTrack = false;
            stopAllPreviewsImmediate(stopHostTrack);

            attachedSongSelect = null;
            songSelectStartHostPreview = null;
            songSelectStopHostPreview = null;
            songSelectRestoreDefaultAudio = null;
            chartPreviewExpanded = null;
            activePreviewSongKey = null;
            completedPreviewSongKey = null;
        }

        /// <summary>
        /// 请求触发选歌曲目试听：优先播放指定外部试听片段（如 IIDX <c>_pre.mp3</c>），
        /// 未提供外部片段时通过宿主 <see cref="MusicController"/> 播放定时谱面预览，结束后自动淡回系统 BGM。
        /// </summary>
        public void RequestSongPreview(string songKey, string? externalPreviewPath = null, double fallbackDurationSec = 10.0)
        {
            if (string.IsNullOrEmpty(songKey) || screenContext != EzSkinBgmScreenContext.SongSelect || !IsActive)
                return;

            if (!isSongPreviewEnabled())
            {
                CancelSongPreview(clearCompletedState: false);
                return;
            }

            if (string.Equals(activePreviewSongKey, songKey, StringComparison.Ordinal)
                && activePreviewChannel != PreviewChannel.None
                && !fadingOutHostPreview)
            {
                return;
            }

            if (string.Equals(completedPreviewSongKey, songKey, StringComparison.Ordinal))
                return;

            completedPreviewSongKey = null;
            activePreviewSongKey = songKey;
            previewElapsedSec = 0.0;

            bool useExternal = !string.IsNullOrEmpty(externalPreviewPath) && File.Exists(externalPreviewPath);

            if (useExternal)
            {
                stopHostPreviewImmediate(stopTrack: true);
                beginExternalPreview(externalPreviewPath!);
                return;
            }

            moveExternalPreviewToFadeOut(preview_fade_out_cancel_ms);
            beginHostBeatmapPreview(fallbackDurationSec);
        }

        /// <summary>
        /// 对无有效试听片段的曲目（例如占位/缺失 <c>_pre</c>）保持系统 BGM，并记录同曲切换不重试听。
        /// </summary>
        public void SuppressSongPreviewForMissingTrack(string songKey)
        {
            CancelSongPreview(clearCompletedState: false);
            completedPreviewSongKey = songKey;
            activePreviewSongKey = songKey;
        }

        /// <summary>
        /// 取消当前正在播放的试听并平滑恢复系统 BGM。
        /// </summary>
        public void CancelSongPreview(bool clearCompletedState = false)
        {
            if (clearCompletedState)
                completedPreviewSongKey = null;

            activePreviewSongKey = null;
            previewElapsedSec = 0.0;

            if (activePreviewChannel == PreviewChannel.ExternalFile)
            {
                moveExternalPreviewToFadeOut(preview_fade_out_cancel_ms);
                activePreviewChannel = PreviewChannel.None;
            }
            else if (activePreviewChannel == PreviewChannel.HostBeatmap)
            {
                beginFadeOutHostPreview(preview_fade_out_cancel_ms);
            }

            if (IsActive)
                rampSystemBgmVolume(1.0, bgm_restore_after_preview_ms);
        }

        protected override void Update()
        {
            base.Update();

            double dt = Math.Clamp(Time.Elapsed, 0.0, 50.0);
            if (dt <= 0.0)
                return;

            stepVolumeRamp(systemBgmVolume, systemBgmVolumeTarget, systemBgmVolumeRatePerMs, dt);
            stepVolumeRamp(externalPreviewVolume, externalPreviewVolumeTarget, externalPreviewVolumeRatePerMs, dt);

            if (fadingOutPreviewTrack != null)
            {
                stepVolumeRamp(fadingOutPreviewVolume, 0.0, fadingOutPreviewRatePerMs, dt);
                if (fadingOutPreviewVolume.Value <= 0.001 || !fadingOutPreviewTrack.IsRunning)
                    disposeFadingOutPreview();
            }

            if (attachedHostTrack != null)
                stepVolumeRamp(hostPreviewVolume, hostPreviewVolumeTarget, hostPreviewVolumeRatePerMs, dt);

            if (fadingOutHostPreview)
            {
                if (attachedHostTrack == null || hostPreviewVolume.Value <= 0.001)
                {
                    stopHostPreviewImmediate(stopTrack: true);
                    fadingOutHostPreview = false;
                }
            }

            updateActivePreviewLifecycle(dt);
        }

        private void updateActivePreviewLifecycle(double dtMs)
        {
            if (activePreviewChannel == PreviewChannel.None || fadingOutHostPreview)
                return;

            if (screenContext != EzSkinBgmScreenContext.SongSelect || !IsActive)
            {
                stopAllPreviewsImmediate(stopHostTrack: false);
                return;
            }

            if (chartPreviewExpanded?.Value == true)
                return;

            previewElapsedSec += dtMs / 1000.0;
            bool loopPreview = isSongPreviewLoop();
            double customCutoffSec = getSongPreviewCutoffSec();

            if (activePreviewChannel == PreviewChannel.ExternalFile)
            {
                if (externalPreviewTrack == null)
                {
                    finishPreviewAndRestoreSystemBgm(fadeOutExternal: false);
                    return;
                }

                if (loopPreview)
                    return;

                bool hitCustomCutoff = customCutoffSec > 0.0 && previewElapsedSec >= customCutoffSec;
                bool hitNaturalEnd = externalPreviewTrack.HasCompleted
                                     || (!externalPreviewTrack.IsRunning && previewElapsedSec > 0.25)
                                     || (externalPreviewDurationSec > 0.2 && previewElapsedSec >= externalPreviewDurationSec - 0.05);

                if (hitCustomCutoff)
                    finishPreviewAndRestoreSystemBgm(fadeOutExternal: true);
                else if (hitNaturalEnd)
                    finishPreviewAndRestoreSystemBgm(fadeOutExternal: false);
            }
            else if (activePreviewChannel == PreviewChannel.HostBeatmap)
            {
                if (loopPreview)
                    return;

                double effectiveDuration = customCutoffSec > 0.0 ? customCutoffSec : hostPreviewCutoffSec;
                if (effectiveDuration > 0.0 && previewElapsedSec >= effectiveDuration)
                {
                    completedPreviewSongKey = activePreviewSongKey;
                    activePreviewSongKey = null;
                    beginFadeOutHostPreview(host_preview_fade_out_end_ms);
                    rampSystemBgmVolume(1.0, bgm_restore_after_preview_ms);
                }
            }
        }

        private void finishPreviewAndRestoreSystemBgm(bool fadeOutExternal)
        {
            completedPreviewSongKey = activePreviewSongKey;
            activePreviewSongKey = null;

            if (fadeOutExternal)
                moveExternalPreviewToFadeOut(preview_fade_out_cancel_ms);
            else
                disposeExternalPreviewImmediate();

            activePreviewChannel = PreviewChannel.None;
            rampSystemBgmVolume(1.0, bgm_restore_after_preview_ms);
        }

        private void beginExternalPreview(string previewFilePath)
        {
            moveExternalPreviewToFadeOut(preview_fade_out_cancel_ms);

            try
            {
                string? dir = Path.GetDirectoryName(previewFilePath);
                string? file = Path.GetFileName(previewFilePath);
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(file))
                {
                    activePreviewChannel = PreviewChannel.None;
                    return;
                }

                var resourceStore = new StorageBackedResourceStore(new NativeStorage(dir));
                var trackStore = audioManager.GetTrackStore(resourceStore);
                var track = trackStore.Get(file);

                if (track != null && track.Length == 0)
                    track.Seek(0);

                if (track == null || track.Length <= 0)
                {
                    track?.Dispose();
                    trackStore.Dispose();
                    activePreviewChannel = PreviewChannel.None;
                    return;
                }

                track.Looping = isSongPreviewLoop();
                externalPreviewDurationSec = track.Length / 1000.0;
                externalPreviewStore = trackStore;
                externalPreviewTrack = new DrawableTrack(track);

                externalPreviewVolume.Value = 0.0;
                externalPreviewTrack.AddAdjustment(AdjustableProperty.Volume, externalPreviewVolume);
                AddInternal(externalPreviewTrack);

                activePreviewChannel = PreviewChannel.ExternalFile;
                externalPreviewTrack.Start();
                rampExternalPreviewVolume(1.0, preview_fade_in_ms);
                rampSystemBgmVolume(0.0, bgm_duck_for_preview_ms);
            }
            catch (Exception ex)
            {
                Logger.Log($"[EzSkinBgm] Failed to load preview track ({previewFilePath}): {ex.Message}", LoggingTarget.Runtime, LogLevel.Important);
                disposeExternalPreviewImmediate();
                activePreviewChannel = PreviewChannel.None;
                rampSystemBgmVolume(1.0, bgm_restore_after_preview_ms);
            }
        }

        private void beginHostBeatmapPreview(double fallbackDurationSec)
        {
            fadingOutHostPreview = false;
            activePreviewChannel = PreviewChannel.HostBeatmap;
            hostPreviewCutoffSec = Math.Max(1.0, fallbackDurationSec);

            attachHostPreviewTrack(musicController.CurrentTrack, initialVolume: 0.0);
            songSelectStartHostPreview?.Invoke();
            attachHostPreviewTrack(musicController.CurrentTrack, initialVolume: 0.0);

            if (attachedHostTrack != null)
                attachedHostTrack.Looping = true;

            rampHostPreviewVolume(1.0, preview_fade_in_ms);
            rampSystemBgmVolume(0.0, bgm_duck_for_preview_ms);
        }

        private void beginFadeOutHostPreview(double durationMs)
        {
            if (activePreviewChannel != PreviewChannel.HostBeatmap && !fadingOutHostPreview)
                return;

            activePreviewChannel = PreviewChannel.None;

            if (attachedHostTrack == null)
            {
                songSelectStopHostPreview?.Invoke();
                fadingOutHostPreview = false;
                return;
            }

            fadingOutHostPreview = true;
            rampHostPreviewVolume(0.0, durationMs);
        }

        private void stopHostPreviewImmediate(bool stopTrack)
        {
            fadingOutHostPreview = false;

            if (activePreviewChannel == PreviewChannel.HostBeatmap)
                activePreviewChannel = PreviewChannel.None;

            detachHostPreviewTrack();

            if (stopTrack)
                songSelectStopHostPreview?.Invoke();
        }

        private void attachHostPreviewTrack(ITrack? track, double initialVolume)
        {
            if (ReferenceEquals(attachedHostTrack, track))
                return;

            detachHostPreviewTrack();

            if (track == null || track.IsDummyDevice)
                return;

            hostPreviewVolume.Value = initialVolume;
            track.AddAdjustment(AdjustableProperty.Volume, hostPreviewVolume);
            attachedHostTrack = track;
        }

        private void detachHostPreviewTrack()
        {
            if (attachedHostTrack != null)
            {
                attachedHostTrack.RemoveAdjustment(AdjustableProperty.Volume, hostPreviewVolume);
                attachedHostTrack = null;
            }

            hostPreviewVolume.Value = 1.0;
            hostPreviewVolumeTarget = 1.0;
        }

        private void onMusicControllerTrackChanged(IWorkingBeatmap beatmap, TrackChangeDirection direction)
        {
            if (activePreviewChannel != PreviewChannel.HostBeatmap && !fadingOutHostPreview)
                return;

            double currentVol = hostPreviewVolume.Value;
            attachHostPreviewTrack(beatmap.Track, currentVol);
            if (attachedHostTrack != null)
                attachedHostTrack.Looping = true;
        }

        private void onSkinSourceChanged() => Schedule(rebindSkinConfigs);

        private void rebindSkinConfigs()
        {
            unbindSkinConfigs();

            var skin = skinManager.CurrentSkin.Value;
            if (skin != null)
            {
                menuBgmPathBindable = skin.GetConfig<string, string>("ez/skin/menu_bgm_path");
                selectBgmPathBindable = skin.GetConfig<string, string>("ez/skin/select_bgm_path");
                songPreviewEnabledBindable = skin.GetConfig<string, bool>("ez/skin/song_preview_enabled");
                songPreviewLoopBindable = skin.GetConfig<string, bool>("ez/skin/song_preview_loop");
                songPreviewCutoffSecBindable = skin.GetConfig<string, double>("ez/skin/song_preview_cutoff_sec");

                menuBgmPathBindable?.BindValueChanged(_ => Schedule(() => syncSystemBgmPlayback(restoreDefaultMusicIfStopped: true)));
                selectBgmPathBindable?.BindValueChanged(_ => Schedule(() => syncSystemBgmPlayback(restoreDefaultMusicIfStopped: true)));
                songPreviewEnabledBindable?.BindValueChanged(e => Schedule(() =>
                {
                    if (!e.NewValue)
                        CancelSongPreview(clearCompletedState: false);
                }));
                songPreviewLoopBindable?.BindValueChanged(e => Schedule(() =>
                {
                    if (externalPreviewTrack != null)
                        externalPreviewTrack.Looping = e.NewValue;
                }));
                songPreviewCutoffSecBindable?.BindValueChanged(_ => { });
            }

            syncSystemBgmPlayback(restoreDefaultMusicIfStopped: true);
        }

        private void unbindSkinConfigs()
        {
            menuBgmPathBindable?.UnbindAll();
            menuBgmPathBindable = null;

            selectBgmPathBindable?.UnbindAll();
            selectBgmPathBindable = null;

            songPreviewEnabledBindable?.UnbindAll();
            songPreviewEnabledBindable = null;

            songPreviewLoopBindable?.UnbindAll();
            songPreviewLoopBindable = null;

            songPreviewCutoffSecBindable?.UnbindAll();
            songPreviewCutoffSecBindable = null;
        }

        private string? resolveDesiredSystemBgmPath() => resolveBgmPathForContext(screenContext);

        private string? resolveBgmPathForContext(EzSkinBgmScreenContext context)
        {
            string? rawPath = context switch
            {
                EzSkinBgmScreenContext.MainMenu => menuBgmPathBindable?.Value?.Trim(),
                EzSkinBgmScreenContext.SongSelect => selectBgmPathBindable != null
                    ? selectBgmPathBindable.Value?.Trim()
                    : menuBgmPathBindable?.Value?.Trim(),
                _ => null,
            };

            if (string.IsNullOrEmpty(rawPath) || !File.Exists(rawPath))
                return null;

            return rawPath;
        }

        private void syncSystemBgmPlayback(bool restoreDefaultMusicIfStopped)
        {
            string? desiredPath = resolveDesiredSystemBgmPath();

            if (desiredPath == null)
            {
                bool hadActiveBgm = systemBgmTrack != null || activePreviewChannel != PreviewChannel.None || fadingOutHostPreview;
                stopAllPreviewsImmediate(stopHostTrack: false);
                stopSystemBgmImmediate();

                if (hadActiveBgm && restoreDefaultMusicIfStopped)
                {
                    if (screenContext == EzSkinBgmScreenContext.MainMenu)
                        musicController.EnsurePlayingSomething();
                    else if (screenContext == EzSkinBgmScreenContext.SongSelect)
                        songSelectRestoreDefaultAudio?.Invoke();
                }

                return;
            }

            if (activePreviewChannel != PreviewChannel.HostBeatmap && !fadingOutHostPreview)
            {
                if (musicController.CurrentTrack?.IsRunning == true)
                    musicController.CurrentTrack.Stop();

                if (screenContext == EzSkinBgmScreenContext.SongSelect)
                    songSelectStopHostPreview?.Invoke();
            }

            if (systemBgmTrack != null && string.Equals(activeSystemBgmPath, desiredPath, StringComparison.OrdinalIgnoreCase))
            {
                if (!systemBgmTrack.IsRunning)
                    systemBgmTrack.Start();

                if (activePreviewChannel == PreviewChannel.None)
                    rampSystemBgmVolume(1.0, bgm_fade_in_ms);

                return;
            }

            stopSystemBgmImmediate();

            try
            {
                string? dir = Path.GetDirectoryName(desiredPath);
                string? file = Path.GetFileName(desiredPath);

                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(file))
                    return;

                var resourceStore = new StorageBackedResourceStore(new NativeStorage(dir));
                var trackStore = audioManager.GetTrackStore(resourceStore);
                var track = trackStore.Get(file);

                if (track != null && track.Length == 0)
                    track.Seek(0);

                if (track == null || track.Length <= 0)
                {
                    track?.Dispose();
                    trackStore.Dispose();
                    return;
                }

                track.Looping = true;
                systemBgmStore = trackStore;
                systemBgmTrack = new DrawableTrack(track);
                activeSystemBgmPath = desiredPath;

                systemBgmVolume.Value = 0.0;
                systemBgmTrack.AddAdjustment(AdjustableProperty.Volume, systemBgmVolume);

                AddInternal(systemBgmTrack);
                systemBgmTrack.Start();

                double targetVol = activePreviewChannel == PreviewChannel.None ? 1.0 : 0.0;
                rampSystemBgmVolume(targetVol, bgm_fade_in_ms);
            }
            catch (Exception ex)
            {
                Logger.Log($"[EzSkinBgm] Failed to load system BGM ({desiredPath}): {ex.Message}", LoggingTarget.Runtime, LogLevel.Important);
                stopSystemBgmImmediate();
            }
        }

        private void stopSystemBgmImmediate()
        {
            if (systemBgmTrack != null)
            {
                systemBgmTrack.Stop();
                systemBgmTrack.RemoveAdjustment(AdjustableProperty.Volume, systemBgmVolume);
                RemoveInternal(systemBgmTrack, true);
                systemBgmTrack = null;
            }

            systemBgmStore?.Dispose();
            systemBgmStore = null;
            activeSystemBgmPath = null;
            systemBgmVolume.Value = 1.0;
            systemBgmVolumeTarget = 1.0;
        }

        private void stopAllPreviewsImmediate(bool stopHostTrack)
        {
            disposeExternalPreviewImmediate();
            disposeFadingOutPreview();
            stopHostPreviewImmediate(stopHostTrack);
            activePreviewChannel = PreviewChannel.None;
            previewElapsedSec = 0.0;
        }

        private void moveExternalPreviewToFadeOut(double fadeOutMs)
        {
            if (externalPreviewTrack == null)
                return;

            disposeFadingOutPreview();

            fadingOutPreviewTrack = externalPreviewTrack;
            fadingOutPreviewStore = externalPreviewStore;
            externalPreviewTrack = null;
            externalPreviewStore = null;
            externalPreviewDurationSec = 0.0;

            double currentVol = externalPreviewVolume.Value;
            fadingOutPreviewTrack.RemoveAdjustment(AdjustableProperty.Volume, externalPreviewVolume);
            fadingOutPreviewVolume.Value = currentVol;
            fadingOutPreviewTrack.AddAdjustment(AdjustableProperty.Volume, fadingOutPreviewVolume);
            fadingOutPreviewRatePerMs = Math.Max(0.0005, currentVol / Math.Max(1.0, fadeOutMs));
        }

        private void disposeExternalPreviewImmediate()
        {
            if (externalPreviewTrack != null)
            {
                externalPreviewTrack.Stop();
                externalPreviewTrack.RemoveAdjustment(AdjustableProperty.Volume, externalPreviewVolume);
                RemoveInternal(externalPreviewTrack, true);
                externalPreviewTrack = null;
            }

            externalPreviewStore?.Dispose();
            externalPreviewStore = null;
            externalPreviewDurationSec = 0.0;
            externalPreviewVolume.Value = 0.0;
            externalPreviewVolumeTarget = 0.0;
        }

        private void disposeFadingOutPreview()
        {
            if (fadingOutPreviewTrack != null)
            {
                fadingOutPreviewTrack.Stop();
                fadingOutPreviewTrack.RemoveAdjustment(AdjustableProperty.Volume, fadingOutPreviewVolume);
                RemoveInternal(fadingOutPreviewTrack, true);
                fadingOutPreviewTrack = null;
            }

            fadingOutPreviewStore?.Dispose();
            fadingOutPreviewStore = null;
            fadingOutPreviewVolume.Value = 0.0;
        }

        private void rampSystemBgmVolume(double target, double durationMs)
        {
            systemBgmVolumeTarget = Math.Clamp(target, 0.0, 1.0);
            double delta = Math.Abs(systemBgmVolumeTarget - systemBgmVolume.Value);
            systemBgmVolumeRatePerMs = delta <= 0.0001 ? 1.0 : delta / Math.Max(1.0, durationMs);
        }

        private void rampExternalPreviewVolume(double target, double durationMs)
        {
            externalPreviewVolumeTarget = Math.Clamp(target, 0.0, 1.0);
            double delta = Math.Abs(externalPreviewVolumeTarget - externalPreviewVolume.Value);
            externalPreviewVolumeRatePerMs = delta <= 0.0001 ? 1.0 : delta / Math.Max(1.0, durationMs);
        }

        private void rampHostPreviewVolume(double target, double durationMs)
        {
            hostPreviewVolumeTarget = Math.Clamp(target, 0.0, 1.0);
            double delta = Math.Abs(hostPreviewVolumeTarget - hostPreviewVolume.Value);
            hostPreviewVolumeRatePerMs = delta <= 0.0001 ? 1.0 : delta / Math.Max(1.0, durationMs);
        }

        private static void stepVolumeRamp(BindableDouble volume, double target, double ratePerMs, double dtMs)
        {
            double cur = volume.Value;
            if (Math.Abs(cur - target) <= 0.0005)
            {
                if (cur != target)
                    volume.Value = target;
                return;
            }

            double step = ratePerMs * dtMs;
            volume.Value = cur < target
                ? Math.Min(target, cur + step)
                : Math.Max(target, cur - step);
        }

        private bool isSongPreviewEnabled() => songPreviewEnabledBindable?.Value ?? true;

        private bool isSongPreviewLoop() => songPreviewLoopBindable?.Value ?? false;

        private double getSongPreviewCutoffSec() => Math.Max(0.0, songPreviewCutoffSecBindable?.Value ?? 0.0);

        protected override void Dispose(bool isDisposing)
        {
            if (skinManager != null)
                skinManager.SourceChanged -= onSkinSourceChanged;

            if (musicController != null)
                musicController.TrackChanged -= onMusicControllerTrackChanged;

            unbindSkinConfigs();
            stopAllPreviewsImmediate(stopHostTrack: false);
            stopSystemBgmImmediate();

            base.Dispose(isDisposing);
        }
    }
}
