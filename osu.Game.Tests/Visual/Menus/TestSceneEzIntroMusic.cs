// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Game.EzOsuGame;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Overlays;
using osu.Game.EzOsuGame.Startup;
using osu.Game.Overlays;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.Menus
{
    /// <summary>
    /// 自选开场音乐：设置控件的导入 / 恢复默认，以及音频缺失时回退内置 Welcome 曲线。
    /// </summary>
    [TestFixture]
    public partial class TestSceneEzIntroMusic : OsuTestScene
    {
        [Resolved]
        private Ez2ConfigManager ezConfig { get; set; } = null!;

        [Resolved]
        private EzResourceStore ezResources { get; set; } = null!;

        [Resolved]
        private AudioManager audio { get; set; } = null!;

        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        private EzIntroMusicSettings settings = null!;

        private const string source_file = "intro-source.mp3";
        private const string stored_relative_path = "Intro/intro-source.mp3";

        [Test]
        public void TestImportAndRestore()
        {
            AddStep("create settings", () => Child = settings = new EzIntroMusicSettings(ezConfig, LocalStorage, null));

            AddStep("write source audio", () =>
            {
                using var source = TestResources.OpenResource("Samples/test-sample.mp3");
                using var destination = LocalStorage.GetStream(source_file, FileAccess.Write);
                source.CopyTo(destination);
            });

            AddStep("import selected audio", () => Assert.IsTrue(settings.ImportFile(new FileInfo(LocalStorage.GetFullPath(source_file)))));
            AddAssert("custom intro enabled", () => EzIntroMusic.IsEnabled(ezConfig));
            AddAssert("relative path stored", () => EzIntroMusic.GetConfiguredPath(ezConfig) == stored_relative_path);
            AddAssert("audio copied", () => LocalStorage.Exists($"{EzModifyPath.RESOURCES_PATH}/{stored_relative_path}"));

            AddStep("restore defaults", () => settings.RestoreDefaults());
            AddAssert("custom intro disabled", () => !EzIntroMusic.IsEnabled(ezConfig));
            AddAssert("path cleared", () => EzIntroMusic.GetConfiguredPath(ezConfig) == string.Empty);
            AddAssert("no custom track loads", () => EzIntroMusic.TryLoadTrack(ezConfig, ezResources, audio) == null);
        }

        [Test]
        public void TestMissingFileFallsBackToBuiltIn()
        {
            AddStep("enable custom intro with missing file", () =>
            {
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, "Intro/does-not-exist.mp3");
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, true);
            });

            AddAssert("still enabled", () => EzIntroMusic.IsEnabled(ezConfig));
            AddAssert("no custom track loads (built-in welcome plays)", () => EzIntroMusic.TryLoadTrack(ezConfig, ezResources, audio) == null);
            AddAssert("missing file does not clear config", () => EzIntroMusic.GetConfiguredPath(ezConfig) == "Intro/does-not-exist.mp3");

            AddStep("reset config", () => ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, false));
        }
    }
}
