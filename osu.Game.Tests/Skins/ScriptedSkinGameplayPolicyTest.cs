// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input;
using osu.Framework.Input.Events;
using osu.Framework.Input.States;
using osu.Framework.Testing;
using osu.Framework.Timing;
using osu.Game.Audio;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.ScriptedSkin;
using osu.Game.Input.Bindings;
using osu.Game.IO;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osu.Game.Tests.Visual;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Tests.Skins
{
    [HeadlessTest]
    public partial class ScriptedSkinGameplayPolicyTest : OsuManualInputManagerTestScene
    {
        private OsuConfigManager localConfig = null!;

        [BackgroundDependencyLoader]
        private void load()
        {
            Dependencies.Cache(localConfig = new OsuConfigManager(LocalStorage));
        }

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("reset audio offset", () => localConfig.SetValue(OsuSetting.AudioOffset, 0.0));
        }

        [Test]
        public void TestNonScriptedSkinReturnsDefault()
        {
            AddStep("verify null and non-scripted skins", () =>
            {
                assertPolicyEquals(EzScriptedSkinGameplayPolicy.Read(null), EzScriptedSkinGameplayPolicy.Default);

                var countingSkin = new CountingNonScriptedSkin();
                var policy = EzScriptedSkinGameplayPolicy.Read(countingSkin);

                Assert.That(countingSkin.GetConfigCallCount, Is.EqualTo(0));
                assertPolicyEquals(policy, EzScriptedSkinGameplayPolicy.Default);
            });
        }

        [Test]
        public void TestClampingAndInvalidNumbers()
        {
            AddStep("verify clamping bounds", () =>
            {
                var lowScript = new StubScriptedSkin(new Dictionary<string, object>
                {
                    [EzScriptedSkinGameplayPolicy.KEY_INTRO_LEAD_IN_MS] = -500.0,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_DELAY_MS] = 250.0,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_FC_DELAY_MS] = -100.0,
                    [EzScriptedSkinGameplayPolicy.KEY_DISABLE_FAIL_ANIMATION] = true,
                    [EzScriptedSkinGameplayPolicy.KEY_FAIL_DURATION_MS] = -10.0,
                    [EzScriptedSkinGameplayPolicy.KEY_FAIL_AUDIO_MODE] = "  STOP  ",
                });

                var lowPolicy = EzScriptedSkinGameplayPolicy.Read(createWrapper(lowScript));
                Assert.That(lowPolicy.IntroLeadInMs, Is.EqualTo(0));
                Assert.That(lowPolicy.OutroDelayMs, Is.EqualTo(1000));
                Assert.That(lowPolicy.OutroFcDelayMs, Is.EqualTo(1000));
                Assert.That(lowPolicy.DisableFailAnimation, Is.True);
                Assert.That(lowPolicy.FailDurationMs, Is.EqualTo(0));
                Assert.That(lowPolicy.FailAudioMode, Is.EqualTo(EzScriptedFailAudioMode.Stop));

                var highScript = new StubScriptedSkin(new Dictionary<string, object>
                {
                    [EzScriptedSkinGameplayPolicy.KEY_INTRO_LEAD_IN_MS] = 99999.0,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_DELAY_MS] = 99999.0,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_FC_DELAY_MS] = 99999.0,
                    [EzScriptedSkinGameplayPolicy.KEY_DISABLE_FAIL_ANIMATION] = false,
                    [EzScriptedSkinGameplayPolicy.KEY_FAIL_DURATION_MS] = 99999.0,
                    [EzScriptedSkinGameplayPolicy.KEY_FAIL_AUDIO_MODE] = "FaDe",
                });

                var highPolicy = EzScriptedSkinGameplayPolicy.Read(createWrapper(highScript));
                Assert.That(highPolicy.IntroLeadInMs, Is.EqualTo(15000));
                Assert.That(highPolicy.OutroDelayMs, Is.EqualTo(30000));
                Assert.That(highPolicy.OutroFcDelayMs, Is.EqualTo(30000));
                Assert.That(highPolicy.DisableFailAnimation, Is.False);
                Assert.That(highPolicy.FailDurationMs, Is.EqualTo(15000));
                Assert.That(highPolicy.FailAudioMode, Is.EqualTo(EzScriptedFailAudioMode.Fade));
            });

            AddStep("verify NaN, infinity, and unknown fail audio mode fall back to defaults", () =>
            {
                var invalidScript = new StubScriptedSkin(new Dictionary<string, object>
                {
                    [EzScriptedSkinGameplayPolicy.KEY_INTRO_LEAD_IN_MS] = double.NaN,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_DELAY_MS] = double.PositiveInfinity,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_FC_DELAY_MS] = double.NegativeInfinity,
                    [EzScriptedSkinGameplayPolicy.KEY_FAIL_DURATION_MS] = double.NaN,
                    [EzScriptedSkinGameplayPolicy.KEY_FAIL_AUDIO_MODE] = "invalid_mode",
                });

                var policy = EzScriptedSkinGameplayPolicy.Read(createWrapper(invalidScript));
                assertPolicyEquals(policy, EzScriptedSkinGameplayPolicy.Default);
            });
        }

        [Test]
        public void TestFcDelayFallbackToOutroDelay()
        {
            AddStep("verify outro_fc_delay_ms falls back to outro_delay_ms and respects explicit override", () =>
            {
                var fallbackScript = new StubScriptedSkin(new Dictionary<string, object>
                {
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_DELAY_MS] = 2400.0,
                });

                var fallbackPolicy = EzScriptedSkinGameplayPolicy.Read(createWrapper(fallbackScript));
                Assert.That(fallbackPolicy.OutroDelayMs, Is.EqualTo(2400));
                Assert.That(fallbackPolicy.OutroFcDelayMs, Is.EqualTo(2400));
                Assert.That(fallbackPolicy.GetOutroDelayMs(isFullCombo: false), Is.EqualTo(2400));
                Assert.That(fallbackPolicy.GetOutroDelayMs(isFullCombo: true), Is.EqualTo(2400));

                var invalidFcScript = new StubScriptedSkin(new Dictionary<string, object>
                {
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_DELAY_MS] = 2800.0,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_FC_DELAY_MS] = double.NaN,
                });

                var invalidFcPolicy = EzScriptedSkinGameplayPolicy.Read(createWrapper(invalidFcScript));
                Assert.That(invalidFcPolicy.OutroFcDelayMs, Is.EqualTo(2800));

                var distinctScript = new StubScriptedSkin(new Dictionary<string, object>
                {
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_DELAY_MS] = 2000.0,
                    [EzScriptedSkinGameplayPolicy.KEY_OUTRO_FC_DELAY_MS] = 4500.0,
                });

                var distinctPolicy = EzScriptedSkinGameplayPolicy.Read(createWrapper(distinctScript));
                Assert.That(distinctPolicy.GetOutroDelayMs(isFullCombo: false), Is.EqualTo(2000));
                Assert.That(distinctPolicy.GetOutroDelayMs(isFullCombo: true), Is.EqualTo(4500));
            });

            AddStep("verify Full Combo evaluation handles StableClassic combo growth and explicit IsComboHit=false breaks", () =>
            {
                var ruleset = new OsuRuleset();
                var beatmap = new Beatmap
                {
                    HitObjects =
                    {
                        new HitCircle { StartTime = 1000 },
                        new HitCircle { StartTime = 2000 },
                    }
                };

                var processor = ruleset.CreateScoreProcessor();
                processor.ApplyBeatmap(beatmap);

                Assert.That(EzScriptedSkinGameplayPolicy.IsFullCombo(processor), Is.False);

                foreach (var obj in beatmap.HitObjects)
                    processor.ApplyResult(new JudgementResult(obj, obj.Judgement) { Type = HitResult.Great });

                Assert.That(EzScriptedSkinGameplayPolicy.IsFullCombo(processor), Is.True);

                // Simulate StableClassic hold combo ticks pushing Combo above MaximumCombo.
                processor.Combo.Value += 5;
                processor.HighestCombo.Value = processor.Combo.Value;
                Assert.That(processor.Combo.Value, Is.GreaterThan(processor.MaximumCombo));
                Assert.That(EzScriptedSkinGameplayPolicy.IsFullCombo(processor), Is.True);

                // Explicit IsComboHit == false (e.g. O2/BMS Bad) must break FC even though Meh.BreaksCombo() is false.
                var badResult = new JudgementResult(beatmap.HitObjects[0], beatmap.HitObjects[0].Judgement)
                {
                    Type = HitResult.Meh,
                    IsComboHit = false,
                };
                Assert.That(EzScriptedSkinGameplayPolicy.IsComboBreakingResult(badResult), Is.True);
                Assert.That(EzScriptedSkinGameplayPolicy.IsFullCombo(processor, recordedComboBreaks: 1), Is.False);

                // Normal miss must break FC.
                processor.ApplyResult(new JudgementResult(beatmap.HitObjects[0], beatmap.HitObjects[0].Judgement) { Type = HitResult.Miss });
                Assert.That(EzScriptedSkinGameplayPolicy.IsFullCombo(processor), Is.False);
            });
        }

        [Test]
        public void TestMasterClockMinimumIntroLeadInAndSkipBoundary()
        {
            MasterGameplayClockContainer shortClock = null!;
            SkipOverlay shortSkipOverlay = null!;
            MasterGameplayClockContainer longClock = null!;
            SkipOverlay longSkipOverlay = null!;
            MasterGameplayClockContainer defaultClock = null!;
            double shortTimeBeforeSkip = 0;

            AddStep("setup short-intro beatmap with 3000ms beatmap lead-in", () =>
            {
                var beatmap = createBeatmapWithFirstObject(500);
                var working = new ClockBackedTestWorkingBeatmap(beatmap, null, new FramedClock(new ManualClock()), Audio);

                shortClock = new MasterGameplayClockContainer(working, 500);
                double? skipDestination = shortClock.ApplyMinimumIntroLeadIn(3000, 500);

                Assert.That(shortClock.StartTime, Is.EqualTo(-2500));
                Assert.That(skipDestination, Is.EqualTo(-2500));

                shortClock.Add(shortSkipOverlay = new SkipOverlay(skipDestination!.Value + MasterGameplayClockContainer.MINIMUM_SKIP_TIME)
                {
                    RequestSkip = () => shortClock.Skip(),
                });

                Child = shortClock;
                shortClock.Reset(startClock: false);
            });

            AddUntilStep("short-intro skip overlay expires automatically", () => !shortSkipOverlay.IsAlive);

            AddStep("attempt Skip() on short-intro clock", () =>
            {
                shortTimeBeforeSkip = shortClock.CurrentTime;
                shortClock.Skip(fullLength: true);
            });

            AddAssert("short-intro Skip() does not cut protected lead-in", () => shortClock.CurrentTime, () => Is.EqualTo(shortTimeBeforeSkip).Within(10));

            AddStep("setup long-intro beatmap with 3000ms beatmap lead-in", () =>
            {
                var beatmap = createBeatmapWithFirstObject(15000);
                var working = new ClockBackedTestWorkingBeatmap(beatmap, null, new FramedClock(new ManualClock()), Audio);

                longClock = new MasterGameplayClockContainer(working, 14000);
                double? skipDestination = longClock.ApplyMinimumIntroLeadIn(3000, 15000);

                Assert.That(longClock.StartTime, Is.EqualTo(0));
                Assert.That(skipDestination, Is.EqualTo(12000));

                longClock.Add(longSkipOverlay = new SkipOverlay(skipDestination!.Value + MasterGameplayClockContainer.MINIMUM_SKIP_TIME)
                {
                    RequestSkip = () => longClock.Skip(),
                });

                Child = longClock;
                longClock.Reset(startClock: false);
            });

            AddAssert("long-intro skip overlay stays alive", () => longSkipOverlay.IsAlive);

            AddStep("perform intro Skip() on long-intro clock", () => longClock.Skip());
            AddAssert("Skip() lands at protectedIntroStart (12000)", () => longClock.CurrentTime, () => Is.EqualTo(12000).Within(10));

            AddStep("perform second Skip(fullLength: true)", () => longClock.Skip(fullLength: true));
            AddAssert("second Skip() stays at protectedIntroStart (12000)", () => longClock.CurrentTime, () => Is.EqualTo(12000).Within(10));

            AddStep("setup zero lead-in clock", () =>
            {
                var beatmap = createBeatmapWithFirstObject(15000);
                var working = new ClockBackedTestWorkingBeatmap(beatmap, null, new FramedClock(new ManualClock()), Audio);

                defaultClock = new MasterGameplayClockContainer(working, 14000);
                double? skipDestination = defaultClock.ApplyMinimumIntroLeadIn(0, 15000);

                Assert.That(skipDestination, Is.Null);
                Assert.That(defaultClock.StartTime, Is.EqualTo(0));

                Child = defaultClock;
                defaultClock.Reset(startClock: false);
            });

            AddStep("perform Skip() with zero lead-in", () => defaultClock.Skip());
            AddAssert("zero lead-in preserves upstream skip boundary (13000)", () => defaultClock.CurrentTime, () => Is.EqualTo(13000).Within(10));
        }

        [Test]
        public void TestFailAnimationDisableVisualAndStopAudio()
        {
            ClockBackedTestWorkingBeatmap working = null!;
            FailAnimationContainer failContainer = null!;
            Container childContent = null!;
            int completeCount = 0;

            AddStep("setup FailAnimationContainer with DisableVisualAnimation=true and Stop audio", () =>
            {
                completeCount = 0;
                var ruleset = new OsuRuleset();
                var beatmap = createBeatmapWithFirstObject(1000);
                working = new ClockBackedTestWorkingBeatmap(beatmap, null, new FramedClock(new ManualClock()), Audio);
                Beatmap.Value = working;
                working.Track.Start();

                var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo);
                var drawableRuleset = ruleset.CreateDrawableRulesetWith(playable, Array.Empty<Mod>());

                childContent = new Container { RelativeSizeAxes = Axes.Both, Child = drawableRuleset };

                Child = new MasterGameplayClockContainer(working, 0)
                {
                    Child = failContainer = new FailAnimationContainer(drawableRuleset)
                    {
                        DisableVisualAnimation = true,
                        FailDuration = 2980,
                        FailAudioMode = EzScriptedFailAudioMode.Stop,
                        OnComplete = () => completeCount++,
                        Child = childContent,
                    },
                };
            });

            AddStep("start fail animation", () => failContainer.Start());

            AddAssert("track stopped and muted immediately without frequency slowdown", () =>
                !working.Track.IsRunning
                && Math.Abs(working.Track.AggregateVolume.Value) < 0.001
                && Math.Abs(working.Track.AggregateFrequency.Value - 1) < 0.001
                && completeCount == 0);

            AddAssert("no visual distortion or masking applied", () =>
            {
                var contentContainer = (Container)childContent.Parent!;
                return !contentContainer.Masking
                       && contentContainer.Scale == Vector2.One
                       && contentContainer.Rotation == 0
                       && contentContainer.Colour.Equals((ColourInfo)Color4.White);
            });

            AddStep("accelerate fail via FinishTransforms(true) (Esc path)", () => failContainer.FinishTransforms(true));
            AddAssert("OnComplete fired once", () => completeCount == 1);

            AddStep("stop fail container to release audio adjustments", () => failContainer.Stop());
            AddAssert("track volume and frequency restored", () =>
                Math.Abs(working.Track.AggregateVolume.Value - 1) < 0.001
                && Math.Abs(working.Track.AggregateFrequency.Value - 1) < 0.001);

            AddStep("setup zero fail duration container", () =>
            {
                completeCount = 0;
                var ruleset = new OsuRuleset();
                var beatmap = createBeatmapWithFirstObject(1000);
                working = new ClockBackedTestWorkingBeatmap(beatmap, null, new FramedClock(new ManualClock()), Audio);
                Beatmap.Value = working;
                working.Track.Start();

                var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo);
                var drawableRuleset = ruleset.CreateDrawableRulesetWith(playable, Array.Empty<Mod>());

                Child = new MasterGameplayClockContainer(working, 0)
                {
                    Child = failContainer = new FailAnimationContainer(drawableRuleset)
                    {
                        DisableVisualAnimation = true,
                        FailDuration = 0,
                        FailAudioMode = EzScriptedFailAudioMode.Stop,
                        OnComplete = () => completeCount++,
                        Child = drawableRuleset,
                    },
                };
            });

            AddStep("start zero-duration fail animation", () => failContainer.Start());
            AddUntilStep("zero-duration OnComplete fired promptly", () => completeCount == 1);

            AddStep("setup Fade audio mode container", () =>
            {
                completeCount = 0;
                var ruleset = new OsuRuleset();
                var beatmap = createBeatmapWithFirstObject(1000);
                working = new ClockBackedTestWorkingBeatmap(beatmap, null, new FramedClock(new ManualClock()), Audio);
                Beatmap.Value = working;
                working.Track.Start();

                var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo);
                var drawableRuleset = ruleset.CreateDrawableRulesetWith(playable, Array.Empty<Mod>());

                Child = new MasterGameplayClockContainer(working, 0)
                {
                    Child = failContainer = new FailAnimationContainer(drawableRuleset)
                    {
                        DisableVisualAnimation = true,
                        FailDuration = 1200,
                        FailAudioMode = EzScriptedFailAudioMode.Fade,
                        OnComplete = () => completeCount++,
                        Child = drawableRuleset,
                    },
                };
            });

            AddStep("start Fade fail animation", () => failContainer.Start());
            AddAssert("Fade mode leaves frequency untouched", () => Math.Abs(working.Track.AggregateFrequency.Value - 1) < 0.001);

            AddStep("finish Fade fail animation and stop container", () =>
            {
                failContainer.FinishTransforms(true);
                Assert.That(completeCount, Is.EqualTo(1));
                Assert.That(working.Track.IsRunning, Is.False);
                failContainer.Stop();
            });

            AddAssert("Fade mode volume adjustment cleaned up on Stop()", () => Math.Abs(working.Track.AggregateVolume.Value - 1) < 0.001);
        }

        [Test]
        public void TestOutroSkipCooldownAndManualTrigger()
        {
            ManualClock manualClock = null!;
            FramedClock framedClock = null!;
            EzScriptedOutroSkipHandler handler = null!;
            int skipCount = 0;

            void setClock(double time)
            {
                manualClock.CurrentTime = time;
                framedClock.ProcessFrame();
            }

            AddStep("setup EzScriptedOutroSkipHandler with ManualClock", () =>
            {
                skipCount = 0;
                manualClock = new ManualClock { CurrentTime = 1000 };
                framedClock = new FramedClock(manualClock);
                framedClock.ProcessFrame();

                Child = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Clock = framedClock,
                    ProcessCustomClock = false,
                    Child = handler = new EzScriptedOutroSkipHandler
                    {
                        RequestSkip = () => skipCount++,
                    },
                };
            });

            AddStep("inactive handler does not accept input", () =>
            {
                Assert.That(handler.IsActive, Is.False);
                Assert.That(handler.IsPresent, Is.False);
                Assert.That(handler.ReceivePositionalInputAt(Vector2.Zero), Is.False);
                Assert.That(handler.TryTriggerSkip(), Is.False);
                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.SkipCutscene)), Is.False);
                Assert.That(skipCount, Is.EqualTo(0));
            });

            AddStep("activate handler at t=1000", () =>
            {
                setClock(1000);
                handler.Activate();
                Assert.That(handler.IsActive, Is.True);
                Assert.That(handler.IsPresent, Is.True);
            });

            AddStep("within 600ms cooldown (t=1599), inputs are ignored while Back/SkipCutscene are swallowed", () =>
            {
                setClock(1599);

                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.SkipCutscene)), Is.True);
                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.Back)), Is.True);

                InputManager.MoveMouseTo(handler);
                InputManager.Click(MouseButton.Left);
                InputManager.BeginTouch(new Touch(TouchSource.Touch1, handler.ScreenSpaceDrawQuad.Centre));
                InputManager.EndTouch(new Touch(TouchSource.Touch1, handler.ScreenSpaceDrawQuad.Centre));

                Assert.That(skipCount, Is.EqualTo(0));
                Assert.That(handler.IsActive, Is.True);
            });

            AddStep("after 600ms (t=1600), repeat and gameplay keys do not trigger; SkipCutscene triggers once", () =>
            {
                setClock(1600);

                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.SkipCutscene, repeat: true)), Is.False);
                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.Back, repeat: true)), Is.False);

                InputManager.PressKey(Key.D);
                InputManager.ReleaseKey(Key.D);
                Assert.That(skipCount, Is.EqualTo(0));

                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.SkipCutscene)), Is.True);
                Assert.That(skipCount, Is.EqualTo(1));
                Assert.That(handler.IsActive, Is.False);
            });

            AddStep("deactivate and re-activate for Back trigger", () =>
            {
                setClock(2000);
                handler.Deactivate();
                handler.Activate();
            });

            AddStep("trigger via Back after cooldown", () =>
            {
                setClock(2600);
                Assert.That(handler.OnPressed(new KeyBindingPressEvent<GlobalAction>(new InputState(), GlobalAction.Back)), Is.True);
                Assert.That(skipCount, Is.EqualTo(2));
            });

            AddStep("re-activate for mouse click trigger", () =>
            {
                setClock(3000);
                handler.Activate();
            });

            AddStep("trigger via left mouse click after cooldown", () =>
            {
                setClock(3600);
                InputManager.MoveMouseTo(handler);
                InputManager.Click(MouseButton.Left);
                Assert.That(skipCount, Is.EqualTo(3));
            });

            AddStep("re-activate for touch tap trigger", () =>
            {
                setClock(4000);
                handler.Activate();
            });

            AddStep("trigger via touch tap after cooldown", () =>
            {
                setClock(4600);
                InputManager.BeginTouch(new Touch(TouchSource.Touch1, handler.ScreenSpaceDrawQuad.Centre));
                InputManager.EndTouch(new Touch(TouchSource.Touch1, handler.ScreenSpaceDrawQuad.Centre));
                Assert.That(skipCount, Is.EqualTo(4));
            });
        }

        private static Beatmap createBeatmapWithFirstObject(double firstObjectTime)
        {
            var beatmap = new Beatmap
            {
                BeatmapInfo =
                {
                    Ruleset = new OsuRuleset().RulesetInfo,
                    Difficulty = new BeatmapDifficulty(),
                },
                HitObjects =
                {
                    new HitCircle { StartTime = firstObjectTime },
                    new HitCircle { StartTime = firstObjectTime + 1000 },
                }
            };

            return beatmap;
        }

        private static ScriptedSkinWrapper createWrapper(IScriptedSkin script) =>
            new ScriptedSkinWrapper(skinSource: null!, resources: null!, scriptedSkin: script);

        private static void assertPolicyEquals(EzScriptedSkinGameplayPolicy actual, EzScriptedSkinGameplayPolicy expected)
        {
            Assert.That(actual.IntroLeadInMs, Is.EqualTo(expected.IntroLeadInMs));
            Assert.That(actual.OutroDelayMs, Is.EqualTo(expected.OutroDelayMs));
            Assert.That(actual.OutroFcDelayMs, Is.EqualTo(expected.OutroFcDelayMs));
            Assert.That(actual.DisableFailAnimation, Is.EqualTo(expected.DisableFailAnimation));
            Assert.That(actual.FailDurationMs, Is.EqualTo(expected.FailDurationMs));
            Assert.That(actual.FailAudioMode, Is.EqualTo(expected.FailAudioMode));
        }

        private class CountingNonScriptedSkin : Skin
        {
            public int GetConfigCallCount { get; private set; }

            public CountingNonScriptedSkin()
                : base(new SkinInfo { Name = "NonScripted" }, resources: null!)
            {
            }

            public override Drawable? GetDrawableComponent(ISkinComponentLookup lookup) => null;
            public override Texture? GetTexture(string componentName, WrapMode wrapModeS, WrapMode wrapModeT) => null;
            public override ISample? GetSample(ISampleInfo sampleInfo) => null;

            public override IBindable<TValue>? GetConfig<TLookup, TValue>(TLookup lookup)
            {
                GetConfigCallCount++;
                return null;
            }
        }

        private class StubScriptedSkin : IScriptedSkin
        {
            private readonly IReadOnlyDictionary<string, object> values;

            public StubScriptedSkin(IReadOnlyDictionary<string, object> values)
            {
                this.values = values;
            }

            public string Name => "StubScriptedSkin";
            public string Author => "Test";
            public Version Version => new Version(1, 0);

            public void Initialize(ISkinSource baseSkin, IStorageResourceProvider resources)
            {
            }

            public Drawable? GetDrawableComponent(ISkinComponentLookup lookup) => null;
            public Texture? GetTexture(string componentName, WrapMode wrapModeS = default, WrapMode wrapModeT = default) => null;
            public ISample? GetSample(ISampleInfo sampleInfo) => null;

            public IBindable<TValue>? GetConfig<TLookup, TValue>(TLookup lookup)
                where TLookup : notnull
                where TValue : notnull
            {
                if (lookup is string key && values.TryGetValue(key, out object? raw) && raw is TValue typed)
                    return new Bindable<TValue>(typed);

                return null;
            }

            public void Dispose()
            {
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            localConfig?.Dispose();
            base.Dispose(isDisposing);
        }
    }
}
