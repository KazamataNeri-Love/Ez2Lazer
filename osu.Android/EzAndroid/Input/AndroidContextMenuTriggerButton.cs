// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Game.Graphics.Containers;
using osuTK;

namespace osu.Android.EzAndroid.Input
{
    /// <summary>
    /// An explicit touch target that opens the latest context menu items for its target.
    /// </summary>
    public sealed partial class AndroidContextMenuTriggerButton : OsuClickableContainer, IHasPopover
    {
        private readonly Func<MenuItem[]?> getMenuItems;
        private MenuItem[] menuItems = Array.Empty<MenuItem>();

        public AndroidContextMenuTriggerButton(Func<MenuItem[]?> getMenuItems)
        {
            this.getMenuItems = getMenuItems;

            Size = new Vector2(40);
            TooltipText = "More options";

            Child = new SpriteIcon
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Size = new Vector2(16),
                Icon = FontAwesome.Solid.EllipsisV,
            };
        }

        public AndroidContextMenuTriggerButton(IHasContextMenu target)
            : this(() => target.ContextMenuItems)
        {
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            RefreshMenuState();
        }

        public Popover GetPopover() => new AndroidContextMenuPopover(menuItems);

        public void RefreshMenuState()
        {
            menuItems = getMenuItems() ?? Array.Empty<MenuItem>();
            Enabled.Value = menuItems.Length > 0;
            Alpha = Enabled.Value ? 1 : 0;
        }

        protected override bool OnMouseDown(MouseDownEvent e)
        {
            base.OnMouseDown(e);
            return true;
        }

        protected override bool OnClick(ClickEvent e)
        {
            RefreshMenuState();

            if (Enabled.Value)
                this.ShowPopover();

            return true;
        }

    }
}
