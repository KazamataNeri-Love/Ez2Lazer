// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Reflection;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Game.Input;
using osu.Game.Screens.Play;

namespace osu.Game.Tests.Input
{
    [TestFixture]
    public partial class OsuUserInputManagerHookTest
    {
        [Test]
        public void TestRightClickFromLongTouchCanBeOverridden()
        {
            Assert.That(typeof(OsuUserInputManager).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null)?.IsFamilyOrAssembly, Is.True);

            var defaultManager = new TestOsuUserInputManager();
            Assert.That(defaultManager.AllowsRightClickFromLongTouch, Is.True);

            var overriddenManager = new NoLongTouchRightClickManager();
            Assert.That(overriddenManager.AllowsRightClickFromLongTouch, Is.False);

            ((Bindable<LocalUserPlayingState>)defaultManager.PlayingState).Value = LocalUserPlayingState.Playing;
            Assert.That(defaultManager.AllowsRightClickFromLongTouch, Is.False);
        }

        private partial class TestOsuUserInputManager : OsuUserInputManager
        {
            public bool AllowsRightClickFromLongTouch => AllowRightClickFromLongTouch;
        }

        private partial class NoLongTouchRightClickManager : TestOsuUserInputManager
        {
            protected override bool AllowRightClickFromLongTouch => false;
        }
    }
}
