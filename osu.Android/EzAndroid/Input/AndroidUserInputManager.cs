// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Input;

namespace osu.Android.EzAndroid.Input
{
    public partial class AndroidUserInputManager : OsuUserInputManager
    {
        protected override bool AllowRightClickFromLongTouch => false;
    }
}
