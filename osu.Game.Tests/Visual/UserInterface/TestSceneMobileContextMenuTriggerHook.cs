// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.Leaderboards;
using osu.Game.Overlays;
using osu.Game.Overlays.Mods;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Screens.Select;
using osu.Game.Tests.Resources;
using osuTK;

namespace osu.Game.Tests.Visual.UserInterface
{
    public partial class TestSceneMobileContextMenuTriggerHook : OsuManualInputManagerTestScene
    {
        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Aquamarine);

        [Test]
        public void TestNoFactoryKeepsCardsUnchanged()
        {
            var scope = new TestScope(null)
            {
                Width = 600,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Children = createTargets()
            };

            AddStep("show cards without a trigger factory", () => Child = scope);
            AddUntilStep("wait for cards to load", () => scope.Children.All(c => c.IsLoaded));
            AddAssert("no trigger is attached", () => !scope.ChildrenOfType<TestTrigger>().Any());
        }

        [Test]
        public void TestInjectedTriggersAreMountedForEachHost()
        {
            var factory = new TestFactory();
            var scope = new TestScope(factory)
            {
                Width = 600,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Children = createTargets()
            };

            AddStep("show cards with a trigger factory", () => Child = scope);
            AddUntilStep("wait for cards to load", () => factory.Triggers.Count == 3 && factory.Triggers.All(t => t.IsLoaded));
            AddAssert("each trigger is mounted on its requested host", () =>
                scope.ChildrenOfType<ModPresetPanel>().Single().ChildrenOfType<TestTrigger>().Single().Host == MobileContextMenuTriggerHost.ModPresetPanel
                && scope.ChildrenOfType<BeatmapLeaderboardScore>().Single().ChildrenOfType<TestTrigger>().Single().Host == MobileContextMenuTriggerHost.BeatmapLeaderboardScore
                && scope.ChildrenOfType<LeaderboardScore>().Single().ChildrenOfType<TestTrigger>().Single().Host == MobileContextMenuTriggerHost.LeaderboardScore);
            AddAssert("factory receives each exact context menu target", () =>
                factory.Triggers.Single(t => t.Host == MobileContextMenuTriggerHost.ModPresetPanel).Target == scope.ChildrenOfType<ModPresetPanel>().Single()
                && factory.Triggers.Single(t => t.Host == MobileContextMenuTriggerHost.BeatmapLeaderboardScore).Target == scope.ChildrenOfType<BeatmapLeaderboardScore>().Single()
                && factory.Triggers.Single(t => t.Host == MobileContextMenuTriggerHost.LeaderboardScore).Target == scope.ChildrenOfType<LeaderboardScore>().Single());
        }

        private static Drawable[] createTargets() => new Drawable[]
        {
            new ModPresetPanel(new ModPreset
            {
                Name = "Test preset",
                Ruleset = new OsuRuleset().RulesetInfo,
                Mods = System.Array.Empty<osu.Game.Rulesets.Mods.Mod>()
            }.ToLiveUnmanaged())
            {
                Width = 600,
            },
            new BeatmapLeaderboardScore(TestResources.CreateTestScoreInfo(), sheared: false)
            {
                RelativeSizeAxes = Axes.X,
            },
            new LeaderboardScore(TestResources.CreateTestScoreInfo(), 1)
            {
                RelativeSizeAxes = Axes.X,
            },
        };

        private partial class TestScope : FillFlowContainer
        {
            private readonly TestFactory? factory;

            public TestScope(TestFactory? factory)
            {
                this.factory = factory;
            }

            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
            {
                var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

                if (factory != null)
                    dependencies.CacheAs<IMobileContextMenuTriggerFactory>(factory);

                return dependencies;
            }
        }

        private class TestFactory : IMobileContextMenuTriggerFactory
        {
            public readonly List<TestTrigger> Triggers = new List<TestTrigger>();

            public Drawable? CreateTrigger(IHasContextMenu target, MobileContextMenuTriggerHost host)
            {
                var trigger = new TestTrigger(target, host);
                Triggers.Add(trigger);
                return trigger;
            }
        }

        private partial class TestTrigger : Box
        {
            public readonly IHasContextMenu Target;
            public readonly MobileContextMenuTriggerHost Host;

            public TestTrigger(IHasContextMenu target, MobileContextMenuTriggerHost host)
            {
                Target = target;
                Host = host;
                Size = new Vector2(24);
            }
        }
    }
}
