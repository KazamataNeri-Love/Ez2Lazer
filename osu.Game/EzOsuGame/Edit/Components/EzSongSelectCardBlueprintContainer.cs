// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Game.Graphics.UserInterface;
using osu.Game.Rulesets.Edit;
using osu.Game.Screens.Edit.Compose.Components;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Edit.Components
{
    /// <summary>
    /// 选歌卡片蓝图层的单个可编辑元素条目。
    /// </summary>
    public sealed class EzSongSelectCardBlueprintItem
    {
        public string Key { get; }

        public Drawable Target { get; }

        public EzSongSelectCardBlueprintItem(string key, Drawable target)
        {
            Key = key;
            Target = target;
        }
    }

    /// <summary>
    /// 轻量选歌卡片蓝图容器：支持点击选中、拖拽改 X/Y、右键 9 宫格 Anchor/Origin 菜单及删除隐藏（Visible = false）。
    /// 不依赖 <c>SkinnableContainer</c> 或 <c>EzSkinJsonSession</c>。
    /// </summary>
    public partial class EzSongSelectCardBlueprintContainer : BlueprintContainer<EzSongSelectCardBlueprintItem>
    {
        private readonly SelectionSource selection;
        private readonly List<EzSongSelectCardBlueprintItem> items = new List<EzSongSelectCardBlueprintItem>();
        private readonly Action<string, Vector2>? onPositionChanged;
        private readonly Action<string, Anchor>? onAnchorChanged;
        private readonly Action<string, Anchor>? onOriginChanged;
        private readonly Action<string>? onDeleteRequested;

        public EzSongSelectCardBlueprintContainer(
            BindableList<EzSongSelectCardBlueprintItem> selection,
            Action<string, Vector2>? onPositionChanged = null,
            Action<string, Anchor>? onAnchorChanged = null,
            Action<string, Anchor>? onOriginChanged = null,
            Action<string>? onDeleteRequested = null)
        {
            this.selection = new SelectionSource(selection);
            this.onPositionChanged = onPositionChanged;
            this.onAnchorChanged = onAnchorChanged;
            this.onOriginChanged = onOriginChanged;
            this.onDeleteRequested = onDeleteRequested;
            RelativeSizeAxes = Axes.Both;
        }

        /// <summary>
        /// 共享选中列表持有者，避免 Framework <c>Dispose</c> 反射调用 <c>UnbindAll()</c> 清空外部订阅。
        /// </summary>
        private sealed class SelectionSource
        {
            public readonly BindableList<EzSongSelectCardBlueprintItem> Value;

            public SelectionSource(BindableList<EzSongSelectCardBlueprintItem> value)
            {
                Value = value;
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            SelectedItems.BindTo(selection.Value);
        }

        public void SetItems(IEnumerable<EzSongSelectCardBlueprintItem> newItems)
        {
            foreach (var existing in items.ToArray())
                RemoveBlueprintFor(existing);

            items.Clear();

            foreach (var item in newItems)
            {
                items.Add(item);
                AddBlueprintFor(item);
            }
        }

        public void SelectByKey(string? key)
        {
            SelectedItems.Clear();

            if (string.IsNullOrEmpty(key))
                return;

            var match = items.FirstOrDefault(i => string.Equals(i.Key, key, StringComparison.Ordinal));
            if (match != null)
                SelectedItems.Add(match);
        }

        protected override void SelectAll()
        {
            SelectedItems.AddRange(items.Except(SelectedItems).ToArray());
        }

        protected override bool TryMoveBlueprints(DragEvent e, IList<(SelectionBlueprint<EzSongSelectCardBlueprintItem> blueprint, Vector2[] originalSnapPositions)> blueprints)
        {
            if (blueprints.Count == 0)
                return false;

            Vector2 screenSpaceDelta = e.ScreenSpaceMousePosition - e.ScreenSpaceLastMousePosition;
            return SelectionHandler.HandleMovement(new MoveSelectionEvent<EzSongSelectCardBlueprintItem>(blueprints[0].blueprint, screenSpaceDelta));
        }

        protected override SelectionHandler<EzSongSelectCardBlueprintItem> CreateSelectionHandler() =>
            new EzSongSelectCardSelectionHandler
            {
                OnPositionChanged = onPositionChanged,
                OnAnchorChanged = onAnchorChanged,
                OnOriginChanged = onOriginChanged,
                OnDeleteRequested = onDeleteRequested,
            };

        protected override SelectionBlueprint<EzSongSelectCardBlueprintItem> CreateBlueprintFor(EzSongSelectCardBlueprintItem item)
            => new EzSongSelectCardSelectionBlueprint(item);

        private partial class EzSongSelectCardSelectionBlueprint : SelectionBlueprint<EzSongSelectCardBlueprintItem>
        {
            private readonly Box outlineTop;
            private readonly Box outlineBottom;
            private readonly Box outlineLeft;
            private readonly Box outlineRight;
            private readonly Box hoverFill;

            public override bool IsSelectable => Item.Target.Alpha > 0;

            public EzSongSelectCardSelectionBlueprint(EzSongSelectCardBlueprintItem item)
                : base(item)
            {
                RelativeSizeAxes = Axes.None;

                InternalChildren = new Drawable[]
                {
                    hoverFill = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = Color4.White,
                        Alpha = 0,
                    },
                    outlineTop = new Box { RelativeSizeAxes = Axes.X, Height = 1.5f, Anchor = Anchor.TopLeft, Origin = Anchor.TopLeft },
                    outlineBottom = new Box { RelativeSizeAxes = Axes.X, Height = 1.5f, Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft },
                    outlineLeft = new Box { RelativeSizeAxes = Axes.Y, Width = 1.5f, Anchor = Anchor.TopLeft, Origin = Anchor.TopLeft },
                    outlineRight = new Box { RelativeSizeAxes = Axes.Y, Width = 1.5f, Anchor = Anchor.TopRight, Origin = Anchor.TopRight },
                };
            }

            protected override void Update()
            {
                base.Update();

                if (Item.Target.Parent == null)
                {
                    Alpha = 0;
                    return;
                }

                Quad quad = Item.Target.ScreenSpaceDrawQuad;
                Vector2 topLeft = Parent!.ToLocalSpace(quad.TopLeft);
                Vector2 bottomRight = Parent.ToLocalSpace(quad.BottomRight);
                Vector2 size = bottomRight - topLeft;

                Position = topLeft - new Vector2(2);
                Size = new Vector2(Math.Max(16, size.X + 4), Math.Max(16, size.Y + 4));

                bool visible = Item.Target.Alpha > 0;
                Alpha = visible ? 1 : 0;

                Color4 borderColour = IsSelected
                    ? new Color4(0.29f, 0.76f, 1f, 1f)
                    : IsHovered
                        ? new Color4(1f, 0.9f, 0.35f, 0.9f)
                        : new Color4(1f, 1f, 1f, 0.18f);

                outlineTop.Colour = borderColour;
                outlineBottom.Colour = borderColour;
                outlineLeft.Colour = borderColour;
                outlineRight.Colour = borderColour;
                hoverFill.Alpha = IsSelected ? 0.10f : IsHovered ? 0.06f : 0f;
            }

            public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) =>
                Item.Target.Alpha > 0 && base.ReceivePositionalInputAt(screenSpacePos);

            public override Vector2 ScreenSpaceSelectionPoint => Item.Target.ScreenSpaceDrawQuad.Centre;
        }

        private partial class EzSongSelectCardSelectionHandler : SelectionHandler<EzSongSelectCardBlueprintItem>
        {
            private static readonly (Anchor Anchor, string Label)[] anchor_grid =
            {
                (Anchor.TopLeft, "左上 (TopLeft)"),
                (Anchor.TopCentre, "中上 (TopCentre)"),
                (Anchor.TopRight, "右上 (TopRight)"),
                (Anchor.CentreLeft, "左中 (CentreLeft)"),
                (Anchor.Centre, "居中 (Centre)"),
                (Anchor.CentreRight, "右中 (CentreRight)"),
                (Anchor.BottomLeft, "左下 (BottomLeft)"),
                (Anchor.BottomCentre, "中下 (BottomCentre)"),
                (Anchor.BottomRight, "右下 (BottomRight)"),
            };

            public Action<string, Vector2>? OnPositionChanged { get; set; }

            public Action<string, Anchor>? OnAnchorChanged { get; set; }

            public Action<string, Anchor>? OnOriginChanged { get; set; }

            public Action<string>? OnDeleteRequested { get; set; }

            public override bool HandleMovement(MoveSelectionEvent<EzSongSelectCardBlueprintItem> moveEvent)
            {
                if (SelectedItems.Count == 0)
                    return false;

                var firstTarget = SelectedItems[0].Target;
                if (firstTarget.Parent == null)
                    return false;

                Vector2 localDelta = firstTarget.Parent.ToLocalSpace(moveEvent.ScreenSpaceDelta) - firstTarget.Parent.ToLocalSpace(Vector2.Zero);

                foreach (var item in SelectedItems)
                {
                    Vector2 nextPos = item.Target.Position + localDelta;
                    item.Target.Position = nextPos;
                    OnPositionChanged?.Invoke(item.Key, nextPos);
                }

                return true;
            }

            protected override void DeleteItems(IEnumerable<EzSongSelectCardBlueprintItem> items)
            {
                foreach (var item in items.ToArray())
                    OnDeleteRequested?.Invoke(item.Key);
            }

            protected override IEnumerable<MenuItem> GetContextMenuItemsForSelection(IEnumerable<SelectionBlueprint<EzSongSelectCardBlueprintItem>> selection)
            {
                var selected = SelectedItems.ToArray();
                if (selected.Length == 0)
                    yield break;

                yield return new OsuMenuItem("锚点 (Anchor)")
                {
                    Items = anchor_grid.Select(entry => (MenuItem)new OsuMenuItem(
                        entry.Label,
                        selected.Length == 1 && selected[0].Target.Anchor == entry.Anchor ? MenuItemType.Highlighted : MenuItemType.Standard,
                        () =>
                        {
                            foreach (var item in selected)
                                OnAnchorChanged?.Invoke(item.Key, entry.Anchor);
                        })).ToArray(),
                };

                yield return new OsuMenuItem("原点 (Origin)")
                {
                    Items = anchor_grid.Select(entry => (MenuItem)new OsuMenuItem(
                        entry.Label,
                        selected.Length == 1 && selected[0].Target.Origin == entry.Anchor ? MenuItemType.Highlighted : MenuItemType.Standard,
                        () =>
                        {
                            foreach (var item in selected)
                                OnOriginChanged?.Invoke(item.Key, entry.Anchor);
                        })).ToArray(),
                };

                yield return new OsuMenuItemSpacer();

                yield return new OsuMenuItem("隐藏组件 (Visible = false)", MenuItemType.Destructive, () => DeleteItems(selected));
            }
        }
    }
}
