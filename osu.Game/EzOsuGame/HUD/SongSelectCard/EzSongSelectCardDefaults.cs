// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Graphics;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.EzOsuGame.HUD.SongSelectCard
{
    /// <summary>
    /// 三类谱面卡片的原装 HUD 默认布局工厂与 <see cref="EzConfigLayoutStore"/> 辅助。
    /// </summary>
    public static class EzSongSelectCardDefaults
    {
        public static string GetLayoutFile(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedSet => EzLayoutFiles.SONG_SELECT_CARD_SET,
            EzSongSelectCardType.GroupedDifficulty => EzLayoutFiles.SONG_SELECT_CARD_DIFFICULTY,
            _ => EzLayoutFiles.SONG_SELECT_CARD_STANDALONE,
        };

        public static GlobalSkinnableContainers GetContainerType(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedSet => GlobalSkinnableContainers.SongSelectCardSet,
            EzSongSelectCardType.GroupedDifficulty => GlobalSkinnableContainers.SongSelectCardDifficulty,
            _ => GlobalSkinnableContainers.SongSelectCardStandalone,
        };

        public static float GetDefaultHeight(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedDifficulty => EzCardComponentBase.DEFAULT_CARD_HEIGHT_DIFFICULTY,
            _ => EzCardComponentBase.DEFAULT_CARD_HEIGHT_SET,
        };

        public static Drawable[] CreateDefaultComponents(EzSongSelectCardType type) => type switch
        {
            EzSongSelectCardType.GroupedSet =>
            [
                new EzCardBackgroundElement
                {
                    CardHeight = { Value = EzCardComponentBase.DEFAULT_CARD_HEIGHT_SET },
                    DifficultyTintEnabled = { Value = false },
                },
                new EzCardCoverElement(),
                new EzCardLampElement(),
                place(new EzCardTitleText(), Anchor.TopLeft, Anchor.TopLeft, 16f, 8f),
                place(new EzCardArtistText(), Anchor.TopLeft, Anchor.TopLeft, 16f, 34f),
                place(new EzCardStatusPill(), Anchor.BottomLeft, Anchor.BottomLeft, 16f, -8f),
                place(new EzCardSpreadDisplay(), Anchor.BottomRight, Anchor.BottomRight, -16f, -8f),
            ],
            EzSongSelectCardType.GroupedDifficulty =>
            [
                new EzCardBackgroundElement
                {
                    CardHeight = { Value = EzCardComponentBase.DEFAULT_CARD_HEIGHT_DIFFICULTY },
                    DifficultyTintEnabled = { Value = true },
                    DifficultyTintOpacity = { Value = EzCardBackgroundElement.DEFAULT_DIFFICULTY_TINT_OPACITY },
                },
                // 分组难度卡默认不放 Cover（零默认性能开销），但组件库白名单允许用户手动放置。
                new EzCardLampElement(),
                place(new EzCardLocalRank(), Anchor.CentreLeft, Anchor.CentreLeft, 12f, 0f),
                place(new EzCardDanDisplay(), Anchor.TopLeft, Anchor.TopLeft, 58f, 6f),
                place(new EzCardDifficultyText(), Anchor.TopLeft, Anchor.TopLeft, 96f, 8f),
                place(new EzCardCreatorText(), Anchor.BottomLeft, Anchor.BottomLeft, 96f, -8f),
                place(new EzCardKeyModeText(), Anchor.BottomRight, Anchor.BottomRight, -120f, -8f),
                place(new EzCardStarRatingNumber(), Anchor.CentreRight, Anchor.CentreRight, -16f, 0f),
            ],
            _ =>
            [
                new EzCardBackgroundElement
                {
                    CardHeight = { Value = EzCardComponentBase.DEFAULT_CARD_HEIGHT_STANDALONE },
                    DifficultyTintEnabled = { Value = false },
                },
                new EzCardCoverElement(),
                new EzCardLampElement(),
                place(new EzCardTitleText(), Anchor.TopLeft, Anchor.TopLeft, 16f, 6f),
                place(new EzCardArtistText(), Anchor.TopLeft, Anchor.TopLeft, 16f, 30f),
                place(new EzCardStatusPill(), Anchor.BottomLeft, Anchor.BottomLeft, 16f, -6f),
                place(new EzCardLocalRank(), Anchor.CentreLeft, Anchor.CentreLeft, 12f, 0f),
                place(new EzCardDifficultyText(), Anchor.TopRight, Anchor.TopRight, -16f, 8f),
                place(new EzCardCreatorText(), Anchor.TopRight, Anchor.TopRight, -16f, 28f),
                place(new EzCardKeyModeText(), Anchor.BottomRight, Anchor.BottomRight, -110f, -8f),
                place(new EzCardStarRatingNumber(), Anchor.BottomRight, Anchor.BottomRight, -16f, -6f),
            ],
        };

        public static SerialisedDrawableInfo[] CreateDefaultSerialisedInfos(EzSongSelectCardType type) =>
            CreateDefaultComponents(type).Select(d => d.CreateSerialisedInfo()).ToArray();

        /// <summary>
        /// 若对应 JSON 尚无任何组件定义，则向 <paramref name="store"/> 写入默认模板（仅内存捕获或持久化由 <paramref name="persist"/> 决定）。
        /// </summary>
        public static void EnsureDefaultLayout(EzConfigLayoutStore store, EzSongSelectCardType type, bool persist = false)
        {
            string file = GetLayoutFile(type);
            var existing = store.Load(file);

            if (existing.TryGetDrawableInfo(null, out var infos) && infos.Length > 0)
                return;

            var defaults = CreateDefaultSerialisedInfos(type);
            existing.Update(null, defaults);

            if (persist)
                store.Save(file, existing);
            else
                store.Capture(file, null, defaults);
        }

        public static float ResolveCardHeight(EzConfigLayoutStore store, EzSongSelectCardType type)
        {
            string file = GetLayoutFile(type);
            var layout = store.Load(file);

            if (!layout.TryGetDrawableInfo(null, out var infos) || infos.Length == 0)
                return GetDefaultHeight(type);

            foreach (var info in infos)
            {
                if (info.Type == typeof(EzCardBackgroundElement)
                    && info.Settings.TryGetValue(nameof(EzCardBackgroundElement.CardHeight), out object? raw)
                    && raw != null)
                {
                    if (TryParseFloat(raw, out float parsed))
                        return Math.Clamp(parsed, EzSongSelectCardConfig.MIN_CARD_HEIGHT, EzSongSelectCardConfig.MAX_CARD_HEIGHT);
                }
            }

            return GetDefaultHeight(type);
        }

        private static bool TryParseFloat(object raw, out float value)
        {
            switch (raw)
            {
                case float f when float.IsFinite(f):
                    value = f;
                    return true;

                case double d when double.IsFinite(d):
                    value = (float)d;
                    return true;

                case int i:
                    value = i;
                    return true;

                case long l:
                    value = l;
                    return true;

                default:
                    if (float.TryParse(raw.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s) && float.IsFinite(s))
                    {
                        value = s;
                        return true;
                    }

                    value = 0f;
                    return false;
            }
        }

        private static T place<T>(T component, Anchor anchor, Anchor origin, float x, float y)
            where T : EzCardComponentBase
        {
            component.Anchor = anchor;
            component.Origin = origin;
            component.Position = new Vector2(x, y);
            component.CardAnchor.Value = EzSongSelectCardConfig.FromFrameworkAnchor(anchor);
            component.CardOrigin.Value = EzSongSelectCardConfig.FromFrameworkAnchor(origin);
            return component;
        }
    }
}
