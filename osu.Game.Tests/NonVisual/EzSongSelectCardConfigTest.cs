// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.Linq;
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
        public void TestThreeCardTypesAreCompletelyIsolated()
        {
            var config = new EzSongSelectCardConfig();

            Assert.That(config.GroupedSet, Is.Not.SameAs(config.GroupedDifficulty));
            Assert.That(config.GroupedSet, Is.Not.SameAs(config.FlatStandalone));
            Assert.That(config.GroupedDifficulty, Is.Not.SameAs(config.FlatStandalone));

            Assert.That(config.GroupedSet.Cover.Visible, Is.True);
            Assert.That(config.GroupedDifficulty.Cover.Visible, Is.False);
            Assert.That(config.FlatStandalone.Cover.Visible, Is.True);

            config.GroupedSet.Height = 110f;
            config.GroupedSet.BackgroundColour = "#111111";
            config.GroupedSet.LampStripWidth = 12f;
            config.GroupedSet.CustomBackgroundPath = "set.png";
            config.GroupedSet.Cover.ScaleX = 1.5f;
            config.GroupedSet.Cover.ScaleY = 0.8f;

            config.GroupedDifficulty.Height = 50f;
            config.GroupedDifficulty.BackgroundColour = "#222222";
            config.GroupedDifficulty.LampStripWidth = 4f;
            config.GroupedDifficulty.CustomBackgroundPath = "diff.png";
            config.GroupedDifficulty.Cover.Visible = true;
            config.GroupedDifficulty.Cover.ScaleY = 1.2f;

            config.FlatStandalone.Height = 92f;
            config.FlatStandalone.BackgroundColour = "#333333";

            Assert.That(config.GroupedSet.Height, Is.EqualTo(110f));
            Assert.That(config.GroupedDifficulty.Height, Is.EqualTo(50f));
            Assert.That(config.FlatStandalone.Height, Is.EqualTo(92f));
            Assert.That(config.GroupedSet.BackgroundColour, Is.EqualTo("#111111"));
            Assert.That(config.GroupedDifficulty.BackgroundColour, Is.EqualTo("#222222"));
            Assert.That(config.FlatStandalone.BackgroundColour, Is.EqualTo("#333333"));
            Assert.That(config.GroupedSet.LampStripWidth, Is.EqualTo(12f));
            Assert.That(config.GroupedDifficulty.LampStripWidth, Is.EqualTo(4f));
            Assert.That(config.GroupedSet.CustomBackgroundPath, Is.EqualTo("set.png"));
            Assert.That(config.GroupedDifficulty.CustomBackgroundPath, Is.EqualTo("diff.png"));
            Assert.That(config.GroupedSet.Cover.ScaleX, Is.EqualTo(1.5f));
            Assert.That(config.GroupedSet.Cover.ScaleY, Is.EqualTo(0.8f));
            Assert.That(config.GroupedDifficulty.Cover.Visible, Is.True);
            Assert.That(config.GroupedDifficulty.Cover.ScaleY, Is.EqualTo(1.2f));
            Assert.That(config.FlatStandalone.Cover.ScaleX, Is.EqualTo(1f));
            Assert.That(config.FlatStandalone.Cover.ScaleY, Is.EqualTo(1f));

            // Mutating a component in GroupedSet must not affect FlatStandalone.
            var setTitle = config.GroupedSet.Components.First(c => c.Type == "Title");
            var flatTitle = config.FlatStandalone.Components.First(c => c.Type == "Title");
            setTitle.X = 123f;
            Assert.That(flatTitle.X, Is.Not.EqualTo(123f));
        }

        [Test]
        public void TestMultiInstanceComponentsOrderAndTrueDeleteRoundTrip()
        {
            using var storage = new TemporaryNativeStorage("ez-song-select-card-multi");
            var config = new EzSongSelectCardConfig();

            config.GroupedSet.Components =
            [
                new EzCardComponentInstance("Title", true, 10f, 5f, 20f, EzCardAnchor.TopLeft, EzCardAnchor.TopLeft, scaleX: 1.2f, scaleY: 0.9f, rotation: 15f, id: "title-a"),
                new EzCardComponentInstance("Title", false, -10f, -5f, 14f, EzCardAnchor.BottomRight, EzCardAnchor.BottomRight, scaleX: -1f, scaleY: 1.5f, rotation: -30f, id: "title-b"),
                new EzCardComponentInstance("Artist", true, 24f, 36f, 13f, EzCardAnchor.CentreLeft, EzCardAnchor.CentreLeft, id: "artist-1"),
            ];

            // Spread and Status were truly deleted and must NOT reappear after Normalize / round-trip.
            EzSongSelectCardConfigStorage.Save(storage, config);
            var loaded = EzSongSelectCardConfigStorage.Load(storage);

            Assert.That(loaded.GroupedSet.Components.Select(c => c.Id), Is.EqualTo(new[] { "title-a", "title-b", "artist-1" }));
            Assert.That(loaded.GroupedSet.Components.Any(c => c.Type == "Spread"), Is.False);
            Assert.That(loaded.GroupedSet.Components.Any(c => c.Type == "Status"), Is.False);

            var first = loaded.GroupedSet.Components[0];
            var second = loaded.GroupedSet.Components[1];

            Assert.That(first.Type, Is.EqualTo("Title"));
            Assert.That(first.Visible, Is.True);
            Assert.That(first.X, Is.EqualTo(10f));
            Assert.That(first.Y, Is.EqualTo(5f));
            Assert.That(first.ScaleX, Is.EqualTo(1.2f));
            Assert.That(first.ScaleY, Is.EqualTo(0.9f));
            Assert.That(first.Rotation, Is.EqualTo(15f));
            Assert.That(first.Anchor, Is.EqualTo(EzCardAnchor.TopLeft));
            Assert.That(first.Origin, Is.EqualTo(EzCardAnchor.TopLeft));

            Assert.That(second.Type, Is.EqualTo("Title"));
            Assert.That(second.Visible, Is.False);
            Assert.That(second.X, Is.EqualTo(-10f));
            Assert.That(second.Y, Is.EqualTo(-5f));
            Assert.That(second.ScaleX, Is.EqualTo(-1f));
            Assert.That(second.ScaleY, Is.EqualTo(1.5f));
            Assert.That(second.Rotation, Is.EqualTo(-30f));
            Assert.That(second.Anchor, Is.EqualTo(EzCardAnchor.BottomRight));
            Assert.That(second.Origin, Is.EqualTo(EzCardAnchor.BottomRight));

            // Deleting all components persists empty list cleanly.
            loaded.GroupedSet.Components.Clear();
            EzSongSelectCardConfigStorage.Save(storage, loaded);
            var reloadedEmpty = EzSongSelectCardConfigStorage.Load(storage);
            Assert.That(reloadedEmpty.GroupedSet.Components, Is.Empty);
        }

        [Test]
        public void TestEzCardAnchorStrictNineValuesAndFallback()
        {
            var values = Enum.GetValues<EzCardAnchor>();
            Assert.That(values.Length, Is.EqualTo(9));

            foreach (var cardAnchor in values)
            {
                Anchor frameworkAnchor = EzSongSelectCardConfig.ToFrameworkAnchor(cardAnchor);
                Assert.That(EzSongSelectCardConfig.FromFrameworkAnchor(frameworkAnchor), Is.EqualTo(cardAnchor));
            }

            Assert.That(EzSongSelectCardConfig.FromFrameworkAnchor(Anchor.Custom), Is.EqualTo(EzCardAnchor.TopLeft));
            Assert.That(EzSongSelectCardConfig.FromFrameworkAnchor(Anchor.x0 | Anchor.y0), Is.EqualTo(EzCardAnchor.TopLeft));
            Assert.That(EzSongSelectCardConfig.FromFrameworkAnchor((Anchor)99999), Is.EqualTo(EzCardAnchor.TopLeft));
            Assert.That(EzSongSelectCardConfig.NormalizeCardAnchor((EzCardAnchor)999), Is.EqualTo(EzCardAnchor.TopLeft));

            var component = new EzCardComponentInstance("Title", true, 10f, 10f, 16f, (EzCardAnchor)123, (EzCardAnchor)(-1), useThemeGlyphs: false, themeName: "   ");
            component.Normalize();
            Assert.That(component.Anchor, Is.EqualTo(EzCardAnchor.TopLeft));
            Assert.That(component.Origin, Is.EqualTo(EzCardAnchor.TopLeft));
            Assert.That(component.ThemeName, Is.Null);
            Assert.That(component.UseThemeGlyphs, Is.False);
        }

        [Test]
        public void TestStorageRoundTripWithTransformsAndLayout()
        {
            using var storage = new TemporaryNativeStorage("ez-song-select-card-config");
            var config = new EzSongSelectCardConfig
            {
                UseDynamicStarRatingColour = false,
            };

            config.GroupedSet.Height = 96f;
            config.GroupedSet.CornerRadius = 14f;
            config.GroupedSet.LampStripWidth = 9f;
            config.GroupedSet.CustomBackgroundPath = "pack/card.png";
            config.GroupedSet.BackgroundColour = "#102030";
            config.GroupedSet.TintColour = "#DDEEFF80";
            config.GroupedSet.Background = new EzCardLayerTransform
            {
                Visible = true,
                X = 12f,
                Y = -4f,
                ScaleX = 1.25f,
                ScaleY = 0.85f,
                Rotation = 5f,
                Anchor = EzCardAnchor.CentreLeft,
                Origin = EzCardAnchor.CentreLeft,
            };
            config.GroupedSet.Cover = new EzCardLayerTransform
            {
                Visible = true,
                X = -8f,
                Y = 6f,
                ScaleX = 0.9f,
                ScaleY = 1.4f,
                Rotation = -12f,
                Anchor = EzCardAnchor.CentreRight,
                Origin = EzCardAnchor.CentreRight,
            };

            config.GroupedDifficulty.Height = 52f;
            config.GroupedDifficulty.Components.First(c => c.Type == "StarRating").UseThemeGlyphs = false;
            config.GroupedDifficulty.Components.First(c => c.Type == "StarRating").ThemeName = " MyTheme ";
            config.FlatStandalone.Height = 72f;

            config.Layout.SpacingSetToDifficulty = 7f;
            config.Layout.GroupedXOffsetMode = EzSongSelectCardXOffsetMode.Parabolic;
            config.Layout.GroupedXOffsetBase = 16f;
            config.Layout.GroupedXOffsetFactor = 0.5f;
            config.Layout.FlatXOffsetMode = EzSongSelectCardXOffsetMode.Linear;
            config.Layout.FlatXOffsetBase = 4f;
            config.Layout.FlatXOffsetFactor = 2f;

            config.RankLampColours["XH"] = "#FFFFFF";
            config.RankLampColours["S"] = "#00FFAA";

            EzSongSelectCardConfigStorage.Save(storage, config);
            var loaded = EzSongSelectCardConfigStorage.Load(storage);

            Assert.That(loaded.UseDynamicStarRatingColour, Is.False);
            Assert.That(loaded.GroupedSet.Height, Is.EqualTo(96f));
            Assert.That(loaded.GroupedDifficulty.Height, Is.EqualTo(52f));
            Assert.That(loaded.FlatStandalone.Height, Is.EqualTo(72f));
            Assert.That(loaded.GroupedSet.CornerRadius, Is.EqualTo(14f));
            Assert.That(loaded.GroupedSet.LampStripWidth, Is.EqualTo(9f));
            Assert.That(loaded.GroupedSet.CustomBackgroundPath, Is.EqualTo("pack/card.png"));
            Assert.That(loaded.GroupedSet.BackgroundColour, Is.EqualTo("#102030"));
            Assert.That(loaded.GroupedSet.TintColour, Is.EqualTo("#DDEEFF80"));

            Assert.That(loaded.GroupedSet.Background.X, Is.EqualTo(12f));
            Assert.That(loaded.GroupedSet.Background.Y, Is.EqualTo(-4f));
            Assert.That(loaded.GroupedSet.Background.ScaleX, Is.EqualTo(1.25f));
            Assert.That(loaded.GroupedSet.Background.ScaleY, Is.EqualTo(0.85f));
            Assert.That(loaded.GroupedSet.Background.Rotation, Is.EqualTo(5f));

            Assert.That(loaded.GroupedSet.Cover.X, Is.EqualTo(-8f));
            Assert.That(loaded.GroupedSet.Cover.Y, Is.EqualTo(6f));
            Assert.That(loaded.GroupedSet.Cover.ScaleX, Is.EqualTo(0.9f));
            Assert.That(loaded.GroupedSet.Cover.ScaleY, Is.EqualTo(1.4f));
            Assert.That(loaded.GroupedSet.Cover.Rotation, Is.EqualTo(-12f));

            Assert.That(loaded.Layout.SpacingSetToDifficulty, Is.EqualTo(7f));
            Assert.That(loaded.Layout.GroupedXOffsetMode, Is.EqualTo(EzSongSelectCardXOffsetMode.Parabolic));
            Assert.That(loaded.Layout.GroupedXOffsetBase, Is.EqualTo(16f));
            Assert.That(loaded.Layout.GroupedXOffsetFactor, Is.EqualTo(0.5f));
            Assert.That(loaded.Layout.FlatXOffsetMode, Is.EqualTo(EzSongSelectCardXOffsetMode.Linear));
            Assert.That(loaded.Layout.FlatXOffsetBase, Is.EqualTo(4f));
            Assert.That(loaded.Layout.FlatXOffsetFactor, Is.EqualTo(2f));

            var star = loaded.GroupedDifficulty.Components.First(c => c.Type == "StarRating");
            Assert.That(star.UseThemeGlyphs, Is.False);
            Assert.That(star.ThemeName, Is.EqualTo("MyTheme"));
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

            Assert.That(fromMissing.GroupedSet.Height, Is.EqualTo(80f));
            Assert.That(fromMissing.GroupedDifficulty.Height, Is.EqualTo(60f));
            Assert.That(fromMissing.FlatStandalone.Height, Is.EqualTo(80f));
            Assert.That(fromMissing.RankLampColours.Keys, Is.EquivalentTo(EzSongSelectCardConfig.RANK_LAMP_KEYS));

            var fromCorrupt = EzSongSelectCardConfig.Parse("{not-valid-json");
            Assert.That(fromCorrupt.GroupedSet.Height, Is.EqualTo(80f));
            Assert.That(fromCorrupt.UseDynamicStarRatingColour, Is.True);
        }

        [Test]
        public void TestPartialJsonFillsMissingFieldsAndClampsInvalidValues()
        {
            const string json = """
                {
                  "GroupedSet": {
                    "Height": 0,
                    "CornerRadius": -5,
                    "LampStripWidth": 250,
                    "BackgroundColour": "bad-colour",
                    "Background": { "ScaleX": 0, "ScaleY": 99, "Rotation": 400 },
                    "Components": [
                      { "Id": "dup", "Type": "Title", "Visible": true, "X": 10, "Y": 10, "Size": -4 },
                      { "Id": "dup", "Type": "Artist", "Visible": true, "X": 10, "Y": 20, "Size": 12 }
                    ]
                  },
                  "GroupedDifficulty": {
                    "Height": -50
                  },
                  "FlatStandalone": {
                    "Height": 9999
                  },
                  "Layout": {
                    "SpacingSetToSet": -10,
                    "SpacingDifficultyToDifficulty": 500
                  },
                  "RankLampColours": {
                    "XH": "#123456",
                    "D": "invalid"
                  }
                }
                """;

            var config = EzSongSelectCardConfig.Parse(json);

            Assert.That(config.GroupedSet.Height, Is.EqualTo(EzSongSelectCardConfig.MIN_CARD_HEIGHT));
            Assert.That(config.GroupedDifficulty.Height, Is.EqualTo(EzSongSelectCardConfig.MIN_CARD_HEIGHT));
            Assert.That(config.FlatStandalone.Height, Is.EqualTo(EzSongSelectCardConfig.MAX_CARD_HEIGHT));
            Assert.That(config.GroupedSet.CornerRadius, Is.EqualTo(0f));
            Assert.That(config.Layout.SpacingSetToSet, Is.EqualTo(0f));
            Assert.That(config.Layout.SpacingDifficultyToDifficulty, Is.EqualTo(EzSongSelectCardConfig.MAX_SPACING));
            Assert.That(config.GroupedSet.LampStripWidth, Is.EqualTo(EzSongSelectCardConfig.MAX_LAMP_STRIP_WIDTH));
            Assert.That(config.GroupedSet.Background.ScaleX, Is.EqualTo(EzSongSelectCardConfig.MIN_SCALE_MAGNITUDE));
            Assert.That(config.GroupedSet.Background.ScaleY, Is.EqualTo(EzSongSelectCardConfig.MAX_SCALE_MAGNITUDE));
            Assert.That(config.GroupedSet.Background.Rotation, Is.EqualTo(40f).Within(0.001f));
            Assert.That(config.GroupedSet.BackgroundColour, Is.EqualTo(EzSongSelectCardTypeConfig.DEFAULT_BACKGROUND_COLOUR));
            Assert.That(config.GroupedSet.Components.Count, Is.EqualTo(2));
            Assert.That(config.GroupedSet.Components[0].Id, Is.Not.EqualTo(config.GroupedSet.Components[1].Id));
            Assert.That(config.GroupedSet.Components[0].Size, Is.EqualTo(EzSongSelectCardConfig.MIN_ELEMENT_SIZE));
            Assert.That(config.RankLampColours.Keys, Is.EquivalentTo(EzSongSelectCardConfig.RANK_LAMP_KEYS));
            Assert.That(config.GetRankLampColour(ScoreRank.XH), Is.EqualTo(Color4Extensions.FromHex("#123456")));
            Assert.That(config.GetRankLampColour(ScoreRank.D), Is.EqualTo(OsuColour.ForRank(ScoreRank.D)));
            Assert.That(config.GetRankLampColour(ScoreRank.X), Is.EqualTo(OsuColour.ForRank(ScoreRank.X)));
        }

        [Test]
        public void TestNormalizeHandlesNonFiniteFloats()
        {
            var config = new EzSongSelectCardConfig();
            config.GroupedSet.Height = float.NaN;
            config.GroupedDifficulty.Height = float.PositiveInfinity;
            config.FlatStandalone.Height = float.NegativeInfinity;
            config.GroupedSet.LampStripWidth = float.NaN;
            config.GroupedSet.Cover.ScaleY = float.NaN;
            config.GroupedSet.Cover.Rotation = float.PositiveInfinity;

            config.Normalize();

            Assert.That(config.GroupedSet.Height, Is.EqualTo(80f));
            Assert.That(config.GroupedDifficulty.Height, Is.EqualTo(60f));
            Assert.That(config.FlatStandalone.Height, Is.EqualTo(80f));
            Assert.That(config.GroupedSet.LampStripWidth, Is.EqualTo(6f));
            Assert.That(config.GroupedSet.Cover.ScaleY, Is.EqualTo(1f));
            Assert.That(config.GroupedSet.Cover.Rotation, Is.EqualTo(0f));
        }

        [Test]
        public void TestListAvailableBackgroundsStripsPrefixAndRejectsTraversal()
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
                "alpha.png",
                "BETA.PNG",
                "pack/nested.png",
            }));

            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "pack/nested.png"),
                Is.EqualTo($"{EzModifyPath.SONG_SELECT_PATH}/pack/nested.png"));
            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "../secret.png"), Is.Null);
            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "pack/../../secret.png"), Is.Null);
            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "..\\secret.png"), Is.Null);
            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "/etc/passwd.png"), Is.Null);
            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "C:\\Windows\\system32\\evil.png"), Is.Null);
            Assert.That(EzCustomCardTextureLoader.ResolveSafeBackgroundRelativePath(storage, "EzResources/SongSelect/alpha.png"), Is.Null);
        }

        [Test]
        public void TestDifficultyTintDefaultsAndClampAndRoundTrip()
        {
            var config = new EzSongSelectCardConfig();

            Assert.That(config.GroupedDifficulty.DifficultyTintEnabled, Is.True);
            Assert.That(config.GroupedDifficulty.DifficultyTintOpacity, Is.EqualTo(0.25f));
            Assert.That(config.GroupedSet.DifficultyTintEnabled, Is.False);
            Assert.That(config.GroupedSet.DifficultyTintOpacity, Is.EqualTo(0.25f));
            Assert.That(config.FlatStandalone.DifficultyTintEnabled, Is.False);
            Assert.That(config.FlatStandalone.DifficultyTintOpacity, Is.EqualTo(0.25f));

            config.GroupedDifficulty.DifficultyTintOpacity = 2.5f;
            config.GroupedSet.DifficultyTintOpacity = -0.3f;
            config.FlatStandalone.DifficultyTintOpacity = float.NaN;
            config.Normalize();

            Assert.That(config.GroupedDifficulty.DifficultyTintOpacity, Is.EqualTo(1f));
            Assert.That(config.GroupedSet.DifficultyTintOpacity, Is.EqualTo(0f));
            Assert.That(config.FlatStandalone.DifficultyTintOpacity, Is.EqualTo(EzSongSelectCardTypeConfig.DEFAULT_DIFFICULTY_TINT_OPACITY));

            using var storage = new TemporaryNativeStorage("ez-song-select-diff-tint");
            config.GroupedSet.DifficultyTintEnabled = true;
            config.GroupedSet.DifficultyTintOpacity = 0.42f;
            config.GroupedDifficulty.DifficultyTintEnabled = false;
            config.GroupedDifficulty.DifficultyTintOpacity = 0.15f;

            EzSongSelectCardConfigStorage.Save(storage, config);
            var loaded = EzSongSelectCardConfigStorage.Load(storage);

            Assert.That(loaded.GroupedSet.DifficultyTintEnabled, Is.True);
            Assert.That(loaded.GroupedSet.DifficultyTintOpacity, Is.EqualTo(0.42f).Within(0.001f));
            Assert.That(loaded.GroupedDifficulty.DifficultyTintEnabled, Is.False);
            Assert.That(loaded.GroupedDifficulty.DifficultyTintOpacity, Is.EqualTo(0.15f).Within(0.001f));
        }
    }
}
