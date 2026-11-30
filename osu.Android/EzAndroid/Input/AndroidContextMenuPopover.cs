// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osuTK;
using osuTK.Graphics;

namespace osu.Android.EzAndroid.Input
{
    /// <summary>
    /// A touch-friendly popover for navigating context menu items.
    /// </summary>
    public sealed partial class AndroidContextMenuPopover : OsuPopover
    {
        private const float content_width = 280;
        private const float max_content_height = 360;
        private const float row_height = 48;

        private readonly MenuItem[] rootItems;
        private readonly Stack<MenuItem> menuPath = new Stack<MenuItem>();
        private FillFlowContainer menuFlow = null!;
        private OsuColour colours = null!;

        public AndroidContextMenuPopover(MenuItem[] items)
        {
            rootItems = items;
            Content.Padding = new MarginPadding(5);
        }

        [BackgroundDependencyLoader]
        private void load(OsuColour colours)
        {
            this.colours = colours;

            Child = new FillFlowContainer
            {
                Width = content_width,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(3),
                Children = new Drawable[]
                {
                    new OsuScrollContainer
                    {
                        Width = content_width,
                        Height = max_content_height,
                        Child = menuFlow = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(3),
                        },
                    },
                },
            };

            updateMenu();
        }

        private void updateMenu()
        {
            menuFlow.Clear(true);

            if (menuPath.Count > 0)
            {
                menuFlow.Add(new MenuButton(CommonStrings.Back, () =>
                {
                    menuPath.Pop();
                    updateMenu();
                }, content_width, row_height));
            }

            IReadOnlyList<MenuItem> items = menuPath.Count == 0 ? rootItems : menuPath.Peek().Items;

            foreach (MenuItem item in items)
            {
                if (item is OsuMenuItemSpacer)
                {
                    menuFlow.Add(new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 10,
                    });
                    continue;
                }

                Color4 itemTextColour = item is OsuMenuItem { Type: MenuItemType.Destructive } ? colours.Red1 : Color4.White;

                if (item.Items.Count > 0)
                {
                    menuFlow.Add(new MenuButton(item.Text.Value, () =>
                    {
                        menuPath.Push(item);
                        updateMenu();
                    }, content_width, row_height, itemTextColour));
                    continue;
                }

                menuFlow.Add(new MenuButton(item.Text.Value, () =>
                {
                    Scheduler.AddDelayed(() => Hide(), 50);
                    item.Action.Value?.Invoke();
                }, content_width, row_height, itemTextColour));
            }
        }

        private sealed partial class MenuButton : OsuButton
        {
            private readonly Color4 textColour;

            public MenuButton(LocalisableString text, System.Action action, float width, float height, Color4 textColour = default)
            {
                Text = text;
                Action = action;
                Width = width;
                Height = height;
                this.textColour = textColour == default ? Color4.White : textColour;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                SpriteText.Colour = textColour;
            }
        }
    }
}
