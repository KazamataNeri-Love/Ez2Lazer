// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Runtime.CompilerServices;
using osu.Framework.Audio.Track;
using osu.Framework.Logging;
using osu.Game.Audio;
using osu.Game.Beatmaps;

namespace osu.Game.EzOsuGame.Audio
{
    /// <summary>
    /// Preview track backed by a local <see cref="IWorkingBeatmap"/> instead of the online preview CDN.
    /// </summary>
    public partial class EzLocalBeatmapPreviewTrack : PreviewTrack
    {
        private readonly IWorkingBeatmap workingBeatmap;
        private Track? borrowedTrack;

        public EzLocalBeatmapPreviewTrack(IWorkingBeatmap workingBeatmap)
        {
            this.workingBeatmap = workingBeatmap;

            Started += () => logDiagnostics("started");
            Stopped += () =>
            {
                if (Track != null)
                    Track.Looping = false;

                logDiagnostics("stopped");
            };
        }

        protected override Track? GetTrack()
        {
            workingBeatmap.LoadTrack();
            workingBeatmap.PrepareTrackForPreview(true);
            Track? track = workingBeatmap.Track;
            borrowedTrack = track;
            logDiagnostics("get-track", track);
            return track;
        }

        public string DiagnosticState => formatDiagnostics(Track);

        public void ForceStopBorrowedTrack()
        {
            if (borrowedTrack == null)
                return;

            borrowedTrack.Stop();
            borrowedTrack.Seek(0);
            borrowedTrack.Looping = false;
            logDiagnostics("force-stopped", borrowedTrack);
        }

        private void logDiagnostics(string eventName, Track? track = null)
            => Logger.Log($"[CoursePreviewDiag] preview event={eventName} {formatDiagnostics(track ?? Track)}");

        private string formatDiagnostics(Track? track)
        {
            var info = workingBeatmap.BeatmapInfo;
            string beatmap = info == null
                ? "beatmap=null"
                : $"beatmapId={info.OnlineID} md5={info.MD5Hash} hash={info.Hash}";

            return $"{beatmap} trackId={(track == null ? 0 : RuntimeHelpers.GetHashCode(track))} loaded={track?.IsLoaded ?? false} running={track?.IsRunning ?? false} looping={track?.Looping ?? false} time={track?.CurrentTime ?? 0:0.###}";
        }

        /// <summary>
        /// The preview borrows the gameplay <see cref="IWorkingBeatmap"/> track; disposing it would break song select / replay.
        /// </summary>
        protected override bool DisposeTrack => false;

        protected override void Dispose(bool isDisposing)
        {
            if (Track != null)
                Track.Completed -= Stop;

            base.Dispose(isDisposing);
        }
    }
}
