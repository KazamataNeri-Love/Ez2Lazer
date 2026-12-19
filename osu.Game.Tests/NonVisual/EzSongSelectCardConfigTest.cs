// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using NUnit.Framework;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Testing;
using osu.Game.EzOsuGame;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.Graphics;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osuTK.Graphics;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class EzSongSelectCardConfigTest
    {
        private static readonly ScoreRank[] nine_ranks =
        {
            ScoreRank.F,
            ScoreRank.D,
            ScoreRank.C,
            ScoreRank.B,
            ScoreRank.A,
            ScoreRank.S,
            ScoreRank.SH,
            ScoreRank.X,
            ScoreRank.XH,
        };

        [Test]
        public void TestGlobalToggleDefaultsToFalse()
        {
            using var storage = new TemporaryNativeStorage("ez-song-select-card-toggle");
            var configManager = new Ez2ConfigManager(storage);

            Assert.That(configManager.Get<bool>(Ez2Setting.SongSelectCustomCardEnabled), Is.False);
        }

        [Test]
        public void TestDefaultRankLampColoursAlignWithForRank()
        {
            var config = new EzSongSelectCardConfig();

            Assert.That(config.RankLampColours.Keys, Is.EquivalentTo(EzSongSelectCardConfig.RANK_LAMP_KEYS));

            foreach (ScoreRank rank in nine_ranks)
                Assert.That(config.GetRankLampColour(rank), Is.EqualTo(OsuColour.ForRank(rank)), $"Rank {rank} mismatch");

            Assert.That(config.RankLampColours["XH"], Is.EqualTo(config.RankLampColours["X"]));
            Assert.That(config.RankLampColours["SH"], Is.EqualTo(config.RankLampColours["S"]));

            config.RankLampColours["XH"] = "#112233";
            config.RankLampColours["SH"] = "#445566";

            Assert.That(config.GetRankLampColour(ScoreRank.XH), Is.EqualTo(Color4Extensions.FromHex("#112233")));
            Assert.That(config.GetRankLampColour(ScoreRank.X), Is.EqualTo(OsuColour.ForRank(ScoreRank.X)));
            Assert.That(config.GetRankLampColour(ScoreRank.SH), Is.EqualTo(Color4Extensions.FromHex("#445566")));
            Assert.That(config.GetRankLampColour(ScoreRank.S), Is.EqualTo(OsuColour.ForRank(ScoreRank.S)));
        }

        [Test]
        public void TestDefaultsEnableDynamicStarRatingColourAndFallbackPolicy()
        {
            var config = new EzSongSelectCardConfig();

            Assert.That(config.UseDynamicStarRatingColour, Is.True);
            Assert.That(config.Grouped.Elements["StarRating"].UseThemeGlyphs, Is.True);
            Assert.That(config.Grouped.Elements["StarRating"].ThemeName, Is.Null);
            Assert.That(config.Grouped, Is.Not.Null);
            Assert.That(config.Flat, Is.Not.Null);
            Assert.That(config.Grouped.Style.SetCardHeight, Is.GreaterThan(0));
            Assert.That(config.Grouped.Style.DifficultyCardHeight, Is.GreaterThan(0));
            Assert.That(config.Grouped.Style.SingleCardHeight, Is.GreaterThan(0));
            Assert.That(config.Flat.Style.SetCardHeight, Is.GreaterThan(0));
            Assert.That(config.Flat.Style.DifficultyCardHeight, Is.GreaterThan(0));
            Assert.That(config.Flat.Style.SingleCardHeight, Is.GreaterThan(0));
        }

        [Test]
        public void TestStorageRoundTrip()
        {
            using var storage = new TemporaryNativeStorage("ez-song-select-card-config");
            var config = new EzSongSelectCardConfig
            {
                UseDynamicStarRatingColour = false,
            };

            config.Grouped.Style.SetCardHeight = 96f;
            config.Grouped.Style.DifficultyCardHeight = 52f;
            config.Grouped.Style.SingleCardHeight = 88f;
            config.Grouped.Style.CornerRadius = 14f;
            config.Grouped.Style.SpacingSetToDifficulty = 7f;
            config.Grouped.Style.LampStripWidth = 9f;
            config.Grouped.Style.BackgroundOffsetX = 12f;
            config.Grouped.Style.BackgroundScaleX = 1.25f;
            config.Grouped.Style.CoverOffsetX = -8f;
            config.Grouped.Style.CoverScaleX = 0.9f;
            config.Grouped.Style.CustomBackgroundPath = "EzResources/SongSelect/card.png";
            config.Grouped.Style.BackgroundColour = "#102030";
            config.Grouped.Style.TintColour = "#DDEEFF80";
            config.Grouped.Style.XOffsetMode = EzSongSelectCardXOffsetMode.Parabolic;
            config.Grouped.Style.XOffsetBase = 16f;
            config.Grouped.Style.XOffsetFactor = 0.5f;
            config.Grouped.Elements["Title"] = new EzSongSelectCardElementLayout(false, 22f, 11f, 24f, Anchor.TopRight, Anchor.TopRight);
            config.Grouped.Elements["StarRating"] = new EzSongSelectCardElementLayout(true, -16f, 0f, 18f, Anchor.CentreRight, Anchor.CentreRight, useThemeGlyphs: false, themeName: " MyTheme ");

            config.Flat.Style.SingleCardHeight = 72f;
            config.RankLampColours["XH"] = "#FFFFFF";
            config.RankLampColours["S"] = "#00FFAA";

            EzSongSelectCardConfigStorage.Save(storage, config);
            var loaded = EzSongSelectCardConfigStorage.Load(storage);

            Assert.That(loaded.UseDynamicStarRatingColour, Is.False);
            Assert.That(loaded.Grouped.Style.SetCardHeight, Is.EqualTo(96f));
            Assert.That(loaded.Grouped.Style.DifficultyCardHeight, Is.EqualTo(52f));
            Assert.That(loaded.Grouped.Style.SingleCardHeight, Is.EqualTo(88f));
            Assert.That(loaded.Grouped.Style.CornerRadius, Is.EqualTo(14f));
            Assert.That(loaded.Grouped.Style.SpacingSetToDifficulty, Is.EqualTo(7f));
            Assert.That(loaded.Grouped.Style.LampStripWidth, Is.EqualTo(9f));
            Assert.That(loaded.Grouped.Style.BackgroundOffsetX, Is.EqualTo(12f));
            Assert.That(loaded.Grouped.Style.BackgroundScaleX, Is.EqualTo(1.25f));
            Assert.That(loaded.Grouped.Style.CoverOffsetX, Is.EqualTo(-8f));
            Assert.That(loaded.Grouped.Style.CoverScaleX, Is.EqualTo(0.9f));
            Assert.That(loaded.Grouped.Style.CustomBackgroundPath, Is.EqualTo("EzResources/SongSelect/card.png"));
            Assert.That(loaded.Grouped.Style.BackgroundColour, Is.EqualTo("#102030"));
            Assert.That(loaded.Grouped.Style.TintColour, Is.EqualTo("#DDEEFF80"));
            Assert.That(loaded.Grouped.Style.XOffsetMode, Is.EqualTo(EzSongSelectCardXOffsetMode.Parabolic));
            Assert.That(loaded.Grouped.Style.XOffsetBase, Is.EqualTo(16f));
            Assert.That(loaded.Grouped.Style.XOffsetFactor, Is.EqualTo(0.5f));
            Assert.That(loaded.Grouped.Elements["Title"].Visible, Is.False);
            Assert.That(loaded.Grouped.Elements["Title"].X, Is.EqualTo(22f));
            Assert.That(loaded.Grouped.Elements["Title"].Y, Is.EqualTo(11f));
            Assert.That(loaded.Grouped.Elements["Title"].Size, Is.EqualTo(24f));
            Assert.That(loaded.Grouped.Elements["Title"].Anchor, Is.EqualTo(Anchor.TopRight));
            Assert.That(loaded.Grouped.Elements["Title"].Origin, Is.EqualTo(Anchor.TopRight));
            Assert.That(loaded.Grouped.Elements["StarRating"].UseThemeGlyphs, Is.False);
            Assert.That(loaded.Grouped.Elements["StarRating"].ThemeName, Is.EqualTo("MyTheme"));
            Assert.That(loaded.Flat.Style.SingleCardHeight, Is.EqualTo(72f));
            Assert.That(loaded.GetRankLampColour(ScoreRank.XH), Is.EqualTo(Color4.White));
            Assert.That(loaded.GetRankLampColour(ScoreRank.X), Is.EqualTo(OsuColour.ForRank(ScoreRank.X)));
            Assert.That(loaded.GetRankLampColour(ScoreRank.S), Is.EqualTo(Color4Extensions.FromHex("#00FFAA")));
            Assert.That(loaded.GetRankLampColour(ScoreRank.SH), Is.EqualTo(OsuColour.ForRank(ScoreRank.SH)));
        }

        [Test]
        public void TestMissingFileAndCorruptJsonFallbackToDefaults()
        {
            using var missingStorage = new TemporaryNativeStorage("ez-song-select-card-missing");
            var fromMissing = EzSongSelectCardConfigStorage.Load(missingStorage);

            Assert.That(fromMissing.Grouped.Style.SetCardHeight, Is.EqualTo(80f));
            Assert.That(fromMissing.RankLampColours.Keys, Is.EquivalentTo(EzSongSelectCardConfig.RANK_LAMP_KEYS));

            var fromCorrupt = EzSongSelectCardConfig.Parse("{not-valid-json");
            Assert.That(fromCorrupt.Grouped.Style.SetCardHeight, Is.EqualTo(80f));
            Assert.That(fromCorrupt.UseDynamicStarRatingColour, Is.True);
        }

        [Test]
        public void TestPartialJsonFillsMissingFieldsAndClampsInvalidValues()
        {
            const string json = """
                {
                  "Grouped": {
                    "Style": {
                      "SetCardHeight": 0,
                      "DifficultyCardHeight": -50,
                      "SingleCardHeight": 9999,
                      "CornerRadius": -5,
                      "SpacingSetToSet": -10,
                      "SpacingDifficultyToDifficulty": 500,
                      "LampStripWidth": 250,
                      "BackgroundScaleX": 0,
                      "BackgroundColour": "bad-colour",
                      "XOffsetMode": "Default"
                    },
                    "Elements": {
                      "Title": { "Visible": true, "X": 10, "Y": 10, "Size": -4 }
                    }
                  },
                  "RankLampColours": {
                    "XH": "#123456",
                    "D": "invalid"
                  }
                }
                """;

            var config = EzSongSelectCardConfig.Parse(json);

            Assert.That(config.Grouped.Style.SetCardHeight, Is.EqualTo(EzSongSelectCardConfig.MIN_CARD_HEIGHT));
            Assert.That(config.Grouped.Style.DifficultyCardHeight, Is.EqualTo(EzSongSelectCardConfig.MIN_CARD_HEIGHT));
            Assert.That(config.Grouped.Style.SingleCardHeight, Is.EqualTo(EzSongSelectCardConfig.MAX_CARD_HEIGHT));
            Assert.That(config.Grouped.Style.CornerRadius, Is.EqualTo(0f));
            Assert.That(config.Grouped.Style.SpacingSetToSet, Is.EqualTo(0f));
            Assert.That(config.Grouped.Style.SpacingDifficultyToDifficulty, Is.EqualTo(EzSongSelectCardConfig.MAX_SPACING));
            Assert.That(config.Grouped.Style.LampStripWidth, Is.EqualTo(EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH));
            Assert.That(config.Grouped.Style.BackgroundScaleX, Is.EqualTo(0.1f));
            Assert.That(config.Grouped.Style.BackgroundColour, Is.EqualTo(EzSongSelectCardStyle.DEFAULT_BACKGROUND_COLOUR));
            Assert.That(config.Grouped.Elements["Title"].Size, Is.EqualTo(EzSongSelectCardConfig.MIN_ELEMENT_SIZE));
            Assert.That(config.Grouped.Elements.ContainsKey("Artist"), Is.True);
            Assert.That(config.Flat, Is.Not.Null);
            Assert.That(config.RankLampColours.Keys, Is.EquivalentTo(EzSongSelectCardConfig.RANK_LAMP_KEYS));
            Assert.That(config.GetRankLampColour(ScoreRank.XH), Is.EqualTo(Color4Extensions.FromHex("#123456")));
            Assert.That(config.GetRankLampColour(ScoreRank.D), Is.EqualTo(OsuColour.ForRank(ScoreRank.D)));
            Assert.That(config.GetRankLampColour(ScoreRank.X), Is.EqualTo(OsuColour.ForRank(ScoreRank.X)));
        }

        [Test]
        public void TestNormalizeHandlesNonFiniteFloats()
        {
            var config = new EzSongSelectCardConfig();
            config.Grouped.Style.SetCardHeight = float.NaN;
            config.Grouped.Style.DifficultyCardHeight = float.PositiveInfinity;
            config.Grouped.Style.SingleCardHeight = float.NegativeInfinity;
            config.Grouped.Style.LampStripWidth = float.NaN;

            config.Normalize();

            Assert.That(config.Grouped.Style.SetCardHeight, Is.EqualTo(80f));
            Assert.That(config.Grouped.Style.DifficultyCardHeight, Is.EqualTo(60f));
            Assert.That(config.Grouped.Style.SingleCardHeight, Is.EqualTo(80f));
            Assert.That(config.Grouped.Style.LampStripWidth, Is.EqualTo(6f));
        }

        [Test]
        public void TestDefaultElementLayoutsAreNotStackedAtOriginAndNormalizeAnchorThemeName()
        {
            var elements = EzSongSelectCardModeConfig.CreateDefaultElements();

            Assert.That(elements["Title"].Anchor, Is.EqualTo(Anchor.TopLeft));
            Assert.That(elements["Status"].Anchor, Is.EqualTo(Anchor.BottomLeft));
            Assert.That(elements["Spread"].Anchor, Is.EqualTo(Anchor.BottomRight));
            Assert.That(elements["LocalRank"].Anchor, Is.EqualTo(Anchor.CentreLeft));
            Assert.That(elements["StarRating"].Anchor, Is.EqualTo(Anchor.CentreRight));
            Assert.That(elements["Creator"].Anchor, Is.EqualTo(Anchor.BottomLeft));
            Assert.That(elements["Difficulty"].Anchor, Is.EqualTo(Anchor.TopLeft));
            Assert.That(elements["Difficulty"].X, Is.Not.EqualTo(elements["Dan"].X));

            var layout = new EzSongSelectCardElementLayout(true, 10f, 10f, 16f, Anchor.Custom, (Anchor)99999, useThemeGlyphs: false, themeName: "   ");
            layout.Normalize();

            Assert.That(layout.Anchor, Is.EqualTo(Anchor.TopLeft));
            Assert.That(layout.Origin, Is.EqualTo(Anchor.TopLeft));
            Assert.That(layout.ThemeName, Is.Null);
            Assert.That(layout.UseThemeGlyphs, Is.False);
        }

        [Test]
        public void TestLegacyGlobalUseThemeStarRatingGlyphsJsonIsIgnored()
        {
            const string json = """
                {
                  "UseThemeStarRatingGlyphs": false,
                  "UseDynamicStarRatingColour": false
                }
                """;

            var config = EzSongSelectCardConfig.Parse(json);

            Assert.That(config.UseDynamicStarRatingColour, Is.False);
            Assert.That(config.Grouped.Elements["StarRating"].UseThemeGlyphs, Is.True);
        }

        [Test]
        public void TestListAvailableBackgroundsScansRelativeSongSelectPngs()
        {
            using var storage = new TemporaryNativeStorage("ez-song-select-bg-scan");

            Assert.That(EzCustomCardTextureLoader.ListAvailableBackgrounds(null), Is.Empty);
            Assert.That(EzCustomCardTextureLoader.ListAvailableBackgrounds(storage), Is.Empty);

            string root = storage.GetFullPath(EzModifyPath.SONG_SELECT_PATH, createIfNotExisting: true);
            string nested = Path.Combine(root, "pack");
            Directory.CreateDirectory(nested);

            File.WriteAllBytes(Path.Combine(root, "alpha.png"), [1]);
            File.WriteAllBytes(Path.Combine(root, "BETA.PNG"), [1]);
            File.WriteAllBytes(Path.Combine(root, "ignore.txt"), [1]);
            File.WriteAllBytes(Path.Combine(nested, "nested.png"), [1]);

            var list = EzCustomCardTextureLoader.ListAvailableBackgrounds(storage);

            Assert.That(list, Is.EqualTo(new[]
            {
                "EzResources/SongSelect/alpha.png",
                "EzResources/SongSelect/BETA.PNG",
                "EzResources/SongSelect/pack/nested.png",
            }));
        }
    }
}
