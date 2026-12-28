// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Game.EzOsuGame.HUD.MusicPlayer;
using osu.Game.EzOsuGame.HUD.Results;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Screens.Menu;
using osu.Game.EzOsuGame.Screens.Visualizer;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Legacy;

namespace osu.Game.EzOsuGame.Edit
{
    /// <summary>
    /// Per-scene HUD library allow-list. Scene-specific types stay out of gameplay / song-select / skin HUD.
    /// </summary>
    public static class EzSkinEditorHudWhitelist
    {
        private static readonly HashSet<Type> results = new HashSet<Type>
        {
            typeof(EzResultsScorePanelList),
            typeof(ArgonScorePanelList),
            typeof(ArgonBeatmapInfoPanel),
            typeof(ArgonPlayerInfoPanel),
            typeof(ArgonResultsFooter),
            typeof(ArgonScoreRankDisplay),
            typeof(EzResultsNextStatisticsView),
            typeof(EzResultsOffsetGraph),
            typeof(EzResultsScoreComparison),
            typeof(EzResultsRankHud),
            typeof(EzResultsJudgementDistribution),
            typeof(EzResultsTimingDistribution),
            typeof(EzResultsTimingStatistics),
            typeof(EzResultsHitResultCount),
            typeof(EzResultsColumnTimingGraphs),
            typeof(EzResultsPerformanceBreakdown),
            typeof(EzResultsHealthGraph),
            typeof(ArgonScoreStatisticsGrid),
            typeof(ArgonTotalScorePanel),
            typeof(LegacyRankingBackgroundOverlay),
            typeof(LegacyRankingGrade),
            typeof(LegacyRankingHealthGraph),
            typeof(LegacyRankingPanel),
            typeof(LegacyRankingPerfectIndicator),
            typeof(LegacyOnlineRankingButton),
            typeof(LegacyRankingRetryButton),
            typeof(LegacyRankingWatchReplayButton),
        };

        private static readonly HashSet<Type> music_player = new HashSet<Type>
        {
            typeof(EzVisualizerBeatmapLogo),
            typeof(EzVisualizerPlaybackBar),
            typeof(EzMenuLogoVisualisation),
            typeof(EzVisualizerPlaylist),
        };

        private static readonly HashSet<Type> card_common_layers = new HashSet<Type>
        {
            typeof(EzCardBackgroundElement),
            typeof(EzCardCoverElement),
            typeof(EzCardImageElement),
            typeof(EzCardLampElement),
        };

        private static readonly HashSet<Type> card_set_info = new HashSet<Type>
        {
            typeof(EzCardTitleText),
            typeof(EzCardArtistText),
            typeof(EzCardStatusPill),
            typeof(EzCardSpreadDisplay),
        };

        private static readonly HashSet<Type> card_difficulty_info = new HashSet<Type>
        {
            typeof(EzCardLocalRank),
            typeof(EzCardDanDisplay),
            typeof(EzCardDifficultyText),
            typeof(EzCardCreatorText),
            typeof(EzCardKeyModeText),
            typeof(EzCardStarRatingNumber),
            typeof(EzCardBpmText),
            typeof(EzCardLengthText),
            typeof(EzCardStarCounter),
            typeof(EzCardSRDisplay),
            typeof(EzCardPPDisplay),
            typeof(EzCardKpsDisplay),
            typeof(EzCardTagsDisplay),
        };

        private static readonly HashSet<Type> card_set = union(card_common_layers, card_set_info);

        private static readonly HashSet<Type> card_difficulty = union(card_common_layers, card_difficulty_info);

        private static readonly HashSet<Type> card_standalone = union(
            union(card_common_layers, card_difficulty_info),
            new HashSet<Type>
            {
                typeof(EzCardTitleText),
                typeof(EzCardArtistText),
                typeof(EzCardStatusPill),
            });

        private static readonly HashSet<Type> card_all = union(union(card_set, card_difficulty), card_standalone);

        private static readonly HashSet<Type> scene_specific = union(union(results, music_player), card_all);

        public static bool IsAllowed(EzEditorSceneType scene, Type type) =>
            IsAllowed(scene, EzHUDLayer.EzHud, type);

        public static bool IsAllowed(EzEditorSceneType scene, EzHUDLayer layer, Type type) => scene switch
        {
            EzEditorSceneType.ResultsHud => results.Contains(type),
            EzEditorSceneType.MusicPlayerHud => music_player.Contains(type),
            EzEditorSceneType.SongSelectCard => layer switch
            {
                EzHUDLayer.SongSelectCardSet => card_set.Contains(type),
                EzHUDLayer.SongSelectCardDifficulty => card_difficulty.Contains(type),
                EzHUDLayer.SongSelectCardStandalone => card_standalone.Contains(type),
                _ => false,
            },
            _ => !scene_specific.Contains(type),
        };

        private static HashSet<Type> union(HashSet<Type> first, HashSet<Type> second)
        {
            var combined = new HashSet<Type>(first);
            combined.UnionWith(second);
            return combined;
        }
    }
}
