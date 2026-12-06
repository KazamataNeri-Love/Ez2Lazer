// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.EzOsuGame.HUD;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osu.Game.Tests.Gameplay;

namespace osu.Game.Tests.Visual.EzOsuGame
{
    public partial class TestSceneNeriHUDHealth : OsuTestScene
    {
        private NeriHUDHealth health = null!;
        private GameplayState? gameplayState;

        [Test]
        public void TestDiscoveryAndPreviewFallback()
        {
            AddStep("check global discovery scope", () =>
            {
                var globalTypes = SerialisedDrawableInfo.GetAllAvailableDrawables(null).ToList();
                var osuTypes = SerialisedDrawableInfo.GetAllAvailableDrawables(new OsuRuleset().RulesetInfo).ToList();

                Assert.That(globalTypes, Does.Contain(typeof(NeriHUDHealth)));
                Assert.That(osuTypes, Does.Not.Contain(typeof(NeriHUDHealth)));
            });

            AddStep("load in preview without health processor", () => loadHealth(useHealthProcessor: false));
            AddUntilStep("wait for health loaded", () => health.IsLoaded);
            AddUntilStep("shows full health", () => getDisplayedText() == "100");
            AddAssert("scaled to glyph target height", () =>
                health.Width > 0
                && Math.Abs(health.NumberText.Scale.Y - EzComboText.GLYPH_TARGET_HEIGHT / health.NumberText.Height) < 0.01f);
        }

        [Test]
        public void TestSerialisationRoundTrip()
        {
            AddStep("load in preview", () => loadHealth(useHealthProcessor: false));
            AddUntilStep("wait for health loaded", () => health.IsLoaded);

            AddStep("round-trip serialised info", () =>
            {
                health.UsesFixedAnchor = true;

                var info = health.CreateSerialisedInfo();
                var restored = (NeriHUDHealth)info.CreateInstance();

                Assert.That(restored.UsesFixedAnchor, Is.True);

                // AutoSizeAxes.Both 时不落固定宽高，皮肤编辑器放置回来仍按数字长度自适应。
                Assert.That(info.Width, Is.Null);
                Assert.That(info.Height, Is.Null);
            });
        }

        [Test]
        public void TestHealthFollowsProcessor()
        {
            AddStep("load with health processor", () => loadHealth(useHealthProcessor: true));
            AddUntilStep("wait for health loaded", () => health.IsLoaded);
            AddUntilStep("full health shows 100", () => getDisplayedText() == "100");

            AddStep("set half health", () => setHealth(0.5));
            AddUntilStep("shows 50", () => getDisplayedText() == "50");

            AddStep("set one percent health", () => setHealth(0.01));
            AddUntilStep("shows 1", () => getDisplayedText() == "1");

            AddStep("fail and drain health", () =>
            {
                gameplayState!.HealthProcessor.TriggerFailure();
                setHealth(0);
            });

            AddUntilStep("shows 0 while staying visible", () => getDisplayedText() == "0" && health.IsPresent && health.Alpha == 1);
        }

        [Test]
        public void TestDigitCountKeepsAnchorAndAutoSize()
        {
            AddStep("load with health processor", () => loadHealth(useHealthProcessor: true));
            AddUntilStep("wait for health loaded", () => health.IsLoaded);
            AddUntilStep("three digits visible", () => getDisplayedText() == "100" && health.Width > 0);
            AddWaitStep("wait for layout", 2);

            float oneDigitWidth = 0;
            float twoDigitWidth = 0;
            float threeDigitWidth = 0;

            AddStep("capture three-digit width", () => threeDigitWidth = health.Width);

            AddStep("drop to two digits", () => setHealth(0.5));
            AddUntilStep("shows two digits", () => getDisplayedText() == "50");
            AddWaitStep("wait for layout", 2);
            AddStep("capture two-digit width", () => twoDigitWidth = health.Width);

            AddStep("drop to one digit", () => setHealth(0.05));
            AddUntilStep("shows one digit", () => getDisplayedText() == "5");
            AddWaitStep("wait for layout", 2);
            AddStep("capture one-digit width", () => oneDigitWidth = health.Width);

            AddAssert("width grows with digit count", () => oneDigitWidth > 0 && twoDigitWidth > oneDigitWidth && threeDigitWidth > twoDigitWidth);
            AddAssert("height stays at glyph target", () => Math.Abs(health.Height - EzComboText.GLYPH_TARGET_HEIGHT) < 1f);
            AddAssert("number text keeps top-left anchor and origin",
                () => health.NumberText.Anchor == Anchor.TopLeft && health.NumberText.Origin == Anchor.TopLeft);
        }

        [Test]
        public void TestThemeTargetBindingAndSwitch()
        {
            AddStep("load in preview", () => loadHealth(useHealthProcessor: false));
            AddUntilStep("wait for health loaded", () => health.IsLoaded);

            AddAssert("slot is Health", () => ((IEzHudThemeTarget)health).Slot == EzHudThemeSlot.Health);
            AddAssert("theme target is component ThemeName", () => ((IEzHudThemeTarget)health).Theme == health.ThemeName);
            AddAssert("default theme synced on load", () => health.NumberText.ThemeName.Value == EzGameThemeNames.DEFAULT);

            AddStep("switch theme", () => health.ThemeName.Value = "Midnight_Run");
            AddAssert("number text follows component theme", () => health.NumberText.ThemeName.Value == "Midnight_Run");

            AddStep("clear theme", () => health.ThemeName.Value = string.Empty);
            AddAssert("empty normalised to default", () => health.NumberText.ThemeName.Value == EzGameThemeNames.DEFAULT);
        }

        [Test]
        public void TestThemeNameSerialisationRoundTrip()
        {
            AddStep("load in preview", () => loadHealth(useHealthProcessor: false));
            AddUntilStep("wait for health loaded", () => health.IsLoaded);

            AddStep("round-trip with custom theme", () =>
            {
                health.ThemeName.Value = "Midnight_Run";

                var info = health.CreateSerialisedInfo();
                var restored = (NeriHUDHealth)info.CreateInstance();

                Assert.That(restored.ThemeName.Value, Is.EqualTo("Midnight_Run"));
                Assert.That(((IEzHudThemeTarget)restored).Slot, Is.EqualTo(EzHudThemeSlot.Health));
            });
        }

        private string getDisplayedText() => health.NumberText.Text.ToString();

        private void setHealth(double value)
        {
            Assert.That(gameplayState, Is.Not.Null);
            gameplayState!.HealthProcessor.Health.Value = value;
        }

        private void loadHealth(bool useHealthProcessor)
        {
            health = new NeriHUDHealth
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
            };

            if (!useHealthProcessor)
            {
                gameplayState = null;
                Child = health;
                return;
            }

            gameplayState = TestGameplayState.Create(new OsuRuleset());
            Child = new HealthProcessorHost(gameplayState.HealthProcessor, health);
        }

        private partial class HealthProcessorHost : CompositeDrawable
        {
            [Cached(typeof(HealthProcessor))]
            private readonly HealthProcessor healthProcessor;

            public HealthProcessorHost(HealthProcessor healthProcessor, Drawable content)
            {
                this.healthProcessor = healthProcessor;

                RelativeSizeAxes = Axes.Both;
                InternalChild = content;
            }
        }
    }
}
