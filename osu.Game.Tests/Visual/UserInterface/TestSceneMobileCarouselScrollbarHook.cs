// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using System.Reflection;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osu.Game.Graphics.Carousel;
using osu.Game.Graphics.Containers;

namespace osu.Game.Tests.Visual.UserInterface
{
    public partial class TestSceneMobileCarouselScrollbarHook : OsuManualInputManagerTestScene
    {
        [Test]
        public void TestDefaultScrollbar()
        {
            var scrollbar = createScrollbar(null);

            AddAssert("default touch width is unchanged", () => scrollbar.Width == 20);
            AddAssert("default visual width is unchanged", () => scrollbar.ChildrenOfType<Circle>().Single().Width == 0.5f);
            AddAssert("default minimum size is unchanged", () => getMinimumDimSize(scrollbar) == 30);
        }

        [Test]
        public void TestInjectedScrollbarPolicy()
        {
            var scrollbar = createScrollbar(new TestPolicy());

            AddAssert("policy touch width is applied", () => scrollbar.Width == 44);
            AddAssert("policy visual width is applied", () => scrollbar.ChildrenOfType<Circle>().Single().Width == 0.25f);
            AddAssert("policy minimum size is applied", () => getMinimumDimSize(scrollbar) == 72);
        }

        private Drawable createScrollbar(IMobileScrollbarPolicy? policy)
        {
            var carousel = new TestCarousel();
            var scrollbar = carousel.CreateScrollbar();
            var scope = new PolicyScope(policy) { Child = scrollbar };
            AddStep("load scrollbar", () => Child = scope);
            AddUntilStep("wait for scrollbar", () => scrollbar.IsLoaded);
            return scrollbar;
        }

        private static float getMinimumDimSize(Drawable scrollbar) =>
            (float)scrollbar.GetType().GetProperty("MinimumDimSize", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scrollbar)!;

        private partial class PolicyScope(IMobileScrollbarPolicy? policy) : Container
        {
            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
            {
                var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));
                if (policy != null)
                    dependencies.CacheAs(policy);
                return dependencies;
            }
        }

        private partial class TestCarousel : Carousel<int>
        {
            protected override Drawable GetDrawableForDisplay(CarouselItem item) => new Box();
            public Drawable CreateScrollbar() => new TestScrollContainer().CreateTestScrollbar();

            private partial class TestScrollContainer : ScrollContainer
            {
                public Drawable CreateTestScrollbar() => base.CreateScrollbar(Direction.Vertical);
            }
        }

        private class TestPolicy : IMobileScrollbarPolicy
        {
            public float CarouselScrollbarTouchWidth => 44;
            public float CarouselScrollbarVisualWidth => 11;
            public float CarouselScrollbarMinimumDimSize => 72;
        }
    }
}
