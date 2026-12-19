// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.EzOsuGame;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Overlays;
using osu.Game.EzOsuGame.Startup;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays;
using osu.Game.Screens.Menu;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.Menus
{
    [TestFixture]
    public partial class TestSceneEzIntroMusic : IntroTestScene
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
        private const string restore_relative_path = "Intro/intro-restore.mp3";

        protected override bool IntroReliesOnTrack => false;
        protected override IntroScreen CreateScreen() => new IntroWelcome();

        private void stageAudio(string storagePath)
        {
            using var source = TestResources.OpenResource("Samples/test-sample.mp3");
            using var destination = LocalStorage.GetStream(storagePath, FileAccess.Write);
            source.CopyTo(destination);
        }

        [Test]
        public void TestImportAndRestore()
        {
            AddStep("create settings", () => Child = settings = new EzIntroMusicSettings(ezConfig, LocalStorage, null));
            AddStep("write source audio", () => stageAudio(source_file));
            AddStep("import selected audio", () => Assert.IsTrue(settings.ImportFile(new FileInfo(LocalStorage.GetFullPath(source_file)))));
            AddAssert("custom intro enabled", () => EzIntroMusic.IsEnabled(ezConfig));
            AddAssert("relative path stored", () => EzIntroMusic.GetConfiguredPath(ezConfig) == stored_relative_path);
            AddAssert("audio copied", () => LocalStorage.Exists($"{EzModifyPath.RESOURCES_PATH}/{stored_relative_path}"));
            AddStep("restore defaults", () => settings.RestoreDefaults());
            AddAssert("custom intro disabled", () => !EzIntroMusic.IsEnabled(ezConfig));
            AddAssert("no custom track loads", () => EzIntroMusic.TryLoadTrack(ezConfig, ezResources, audio) == null);
        }

        [Test]
        public void TestFileNameRestoredAfterRecreation()
        {
            AddStep("stage custom audio", () => stageAudio($"{EzModifyPath.RESOURCES_PATH}/{restore_relative_path}"));
            AddStep("configure custom intro", () =>
            {
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, restore_relative_path);
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, true);
            });
            AddStep("create settings", () => Child = new PopoverContainer { RelativeSizeAxes = Axes.Both, Child = settings = new EzIntroMusicSettings(ezConfig, LocalStorage, null) });
            AddAssert("file selector shows saved file name", () => fileSelector().Current.Value?.Name == Path.GetFileName(restore_relative_path));
            AddStep("destroy and recreate settings", () => Child = new PopoverContainer { RelativeSizeAxes = Axes.Both, Child = settings = new EzIntroMusicSettings(ezConfig, LocalStorage, null) });
            AddAssert("file name shown again after recreation", () => fileSelector().Current.Value?.Name == Path.GetFileName(restore_relative_path));
            AddAssert("relative path kept", () => EzIntroMusic.GetConfiguredPath(ezConfig) == restore_relative_path);
            AddAssert("audio kept", () => LocalStorage.Exists($"{EzModifyPath.RESOURCES_PATH}/{restore_relative_path}"));
            AddStep("restore defaults", () => settings.RestoreDefaults());
            AddAssert("file selector cleared", () => fileSelector().Current.Value == null);
            AddStep("reset config", () => { ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, false); ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, string.Empty); });
        }

        private FormFileSelector fileSelector() => Child.ChildrenOfType<FormFileSelector>().Single();
        [Test]
        public void TestMissingFileFallsBackToBuiltIn()
        {
            AddStep("enable custom intro with missing file", () =>
            {
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, "Intro/does-not-exist.mp3");
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, true);
            });
            AddAssert("no custom track loads (built-in welcome plays)", () => EzIntroMusic.TryLoadTrack(ezConfig, ezResources, audio) == null);
            AddStep("reset config", () => ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, false));
        }

        [Test]
        public void TestCustomMusicPlaysDuringIntroAndStopsAtMenu()
        {
            AddStep("stage custom audio", () =>
            {
                stageAudio($"{EzModifyPath.RESOURCES_PATH}/{stored_relative_path}");
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, stored_relative_path);
                ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, true);
            });
            RestartIntro();
            AddAssert("resource stream exists", () => ezResources.GetEzResourceStream(EzIntroMusic.GetConfiguredPath(ezConfig)) != null);
            AddAssert("custom track loads", () => EzIntroMusic.TryLoadTrack(ezConfig, ezResources, audio) != null);
            AddUntilStep("custom track is playing", () => Intro.ChildrenOfType<DrawableTrack>().Any(t => t.IsRunning || t.CurrentTime > 0));
            WaitForMenu();
            AddStep("simulate menu push", () => Intro.OnSuspending(new ScreenTransitionEvent(Intro, Intro)));
            AddUntilStep("custom track stopped", () => Intro.ChildrenOfType<DrawableTrack>().All(t => !t.IsRunning));
            AddAssert("built-in track not started (no overlap)", () => !MusicController.CurrentTrack.IsRunning);
            AddStep("reset config", () => { ezConfig.SetValue(Ez2Setting.IntroCustomMusicEnabled, false); ezConfig.SetValue(Ez2Setting.IntroCustomMusicPath, string.Empty); });
        }
    }
}
