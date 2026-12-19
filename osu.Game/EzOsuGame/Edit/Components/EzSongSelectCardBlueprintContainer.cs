// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Input.Events;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets.Edit;
using osu.Game.Screens.Edit;
using osu.Game.Screens.Edit.Compose.Components;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.EzOsuGame.Edit.Components
{
    /// <summary>
    /// 选歌卡片预览画布中的轻量 <see cref="ISerialisableDrawable"/> 代理容器：
    /// 直接复用官方 <see cref="SkinBlueprint"/>、<see cref="AnchorOriginVisualiser"/>、
    /// <see cref="SkinSelectionScaleHandler"/>、<see cref="SkinSelectionRotationHandler"/> 与 <see cref="SkinSelectionHandler"/>。
    /// 仅用于预览编辑器，不挂载于运行期 <c>BeatmapCarousel</c> 面板池。
    /// </summary>
    public partial class EzSongSelectCardBlueprintProxy : Container, ISerialisableDrawable
    {
        private Vector2 baseContentSize = new Vector2(24f, 16f);
        private bool instanceVisible = true;
        private bool isScaleOperationActive;

        public string InstanceId { get; }

        public string ComponentType { get; }

        public Drawable VisualContent { get; }

        public bool UsesFixedAnchor { get; set; } = true;

        public override bool IsPresent => base.IsPresent && instanceVisible;

        public bool CanBeSelected => instanceVisible;

        public bool CanBeMoved => true;

        public bool CanBeRotated => true;

        public bool CanBeScaled(Axes axis) => true;

        public EzSongSelectCardBlueprintProxy(string instanceId, string componentType, Drawable visualContent)
        {
            InstanceId = instanceId;
            ComponentType = componentType;
            VisualContent = visualContent;
            AutoSizeAxes = Axes.None;

            visualContent.Anchor = Anchor.TopLeft;
            visualContent.Origin = Anchor.TopLeft;
            Child = visualContent;
        }

        public void SetScaleOperationActive(bool active) => isScaleOperationActive = active;

        public void ApplyFromInstance(EzCardComponentInstance instance)
        {
            instanceVisible = instance.Visible;
            Anchor = EzSongSelectCardConfig.ToFrameworkAnchor(instance.Anchor);
            Origin = EzSongSelectCardConfig.ToFrameworkAnchor(instance.Origin);
            Position = new Vector2(instance.X, instance.Y);
            Scale = new Vector2(EzSongSelectCardConfig.ClampScale(instance.ScaleX), EzSongSelectCardConfig.ClampScale(instance.ScaleY));
            Rotation = EzSongSelectCardConfig.NormalizeRotation(instance.Rotation);
            Alpha = instance.Visible ? 1 : 0;

            syncSizeToVisualContent();
        }

        public void CaptureToInstance(EzCardComponentInstance target)
        {
            float ratioX = baseContentSize.X > 0.001f ? Width / baseContentSize.X : 1f;
            float ratioY = baseContentSize.Y > 0.001f ? Height / baseContentSize.Y : 1f;

            target.X = MathF.Round(Position.X, 1);
            target.Y = MathF.Round(Position.Y, 1);
            target.ScaleX = MathF.Round(EzSongSelectCardConfig.ClampScale(Scale.X * ratioX), 3);
            target.ScaleY = MathF.Round(EzSongSelectCardConfig.ClampScale(Scale.Y * ratioY), 3);
            target.Rotation = MathF.Round(EzSongSelectCardConfig.NormalizeRotation(Rotation), 1);
            target.Anchor = EzSongSelectCardConfig.FromFrameworkAnchor(Anchor);
            target.Origin = EzSongSelectCardConfig.FromFrameworkAnchor(Origin);
        }

        public void ResetSizeToContentAndSyncScale()
        {
            if (baseContentSize.X > 0.001f && baseContentSize.Y > 0.001f)
            {
                float ratioX = Width / baseContentSize.X;
                float ratioY = Height / baseContentSize.Y;
                Scale = new Vector2(
                    EzSongSelectCardConfig.ClampScale(Scale.X * ratioX),
                    EzSongSelectCardConfig.ClampScale(Scale.Y * ratioY));
                Size = baseContentSize;
            }
        }

        private void syncSizeToVisualContent()
        {
            float contentW = Math.Max(16f, VisualContent.DrawWidth * MathF.Abs(VisualContent.Scale.X));
            float contentH = Math.Max(16f, VisualContent.DrawHeight * MathF.Abs(VisualContent.Scale.Y));

            if (contentW > 16f || contentH > 16f || (baseContentSize.X <= 16f && baseContentSize.Y <= 16f))
            {
                baseContentSize = new Vector2(contentW, contentH);
                Size = baseContentSize;
            }
        }

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            if (!isScaleOperationActive)
            {
                float contentW = Math.Max(16f, VisualContent.DrawWidth * MathF.Abs(VisualContent.Scale.X));
                float contentH = Math.Max(16f, VisualContent.DrawHeight * MathF.Abs(VisualContent.Scale.Y));

                if (MathF.Abs(contentW - baseContentSize.X) > 0.5f || MathF.Abs(contentH - baseContentSize.Y) > 0.5f)
                {
                    baseContentSize = new Vector2(contentW, contentH);
                    Size = baseContentSize;
                }
            }
        }
    }

    /// <summary>
    /// 选歌卡片蓝图容器：仿照 <see cref="EzSkinEditorHudBlueprintContainer"/>，
    /// 直接复用 <see cref="SkinBlueprint"/>（含 <see cref="AnchorOriginVisualiser"/>）、
    /// <see cref="SkinSelectionScaleHandler"/>、<see cref="SkinSelectionRotationHandler"/> 与 <see cref="SkinSelectionHandler"/>。
    /// </summary>
    public partial class EzSongSelectCardBlueprintContainer : BlueprintContainer<ISerialisableDrawable>
    {
        private readonly SelectionSource selection;
        private readonly List<ISerialisableDrawable> registeredItems = new List<ISerialisableDrawable>();
        private bool isLoadedComplete;
        private string? pendingSelectionId;
        private readonly Action<IReadOnlyList<EzSongSelectCardBlueprintProxy>>? onTransformCommitted;
        private readonly Action<IReadOnlyList<string>>? onDeleteRequested;
        private readonly Action<IReadOnlyList<string>>? onBringToFrontRequested;
        private readonly Action<IReadOnlyList<string>>? onSendToBackRequested;

        [Cached(typeof(IEditorChangeHandler))]
        private readonly CardEditorChangeHandler changeHandler;

        public EzSongSelectCardBlueprintContainer(
            BindableList<ISerialisableDrawable> selection,
            Action<IReadOnlyList<EzSongSelectCardBlueprintProxy>>? onTransformCommitted = null,
            Action<IReadOnlyList<string>>? onDeleteRequested = null,
            Action<IReadOnlyList<string>>? onBringToFrontRequested = null,
            Action<IReadOnlyList<string>>? onSendToBackRequested = null)
        {
            this.selection = new SelectionSource(selection);
            this.onTransformCommitted = onTransformCommitted;
            this.onDeleteRequested = onDeleteRequested;
            this.onBringToFrontRequested = onBringToFrontRequested;
            this.onSendToBackRequested = onSendToBackRequested;
            changeHandler = new CardEditorChangeHandler(commitCurrentItems);
            RelativeSizeAxes = Axes.Both;
        }

        /// <summary>
        /// 共享选中列表持有者，避免 Framework <c>Dispose</c> 反射调用 <c>UnbindAll()</c> 清空外部订阅。
        /// </summary>
        private sealed class SelectionSource
        {
            public readonly BindableList<ISerialisableDrawable> Value;

            public SelectionSource(BindableList<ISerialisableDrawable> value)
            {
                Value = value;
            }
        }

        private sealed class CardEditorChangeHandler : IEditorChangeHandler
        {
            private readonly Action onCommitted;
            private int changeDepth;

            public event Action? OnStateChange;

            public CardEditorChangeHandler(Action onCommitted)
            {
                this.onCommitted = onCommitted;
            }

            public void BeginChange() => changeDepth++;

            public void EndChange()
            {
                if (changeDepth > 0)
                    changeDepth--;

                if (changeDepth == 0)
                {
                    onCommitted();
                    OnStateChange?.Invoke();
                }
            }

            public void SaveState()
            {
                if (changeDepth == 0)
                {
                    onCommitted();
                    OnStateChange?.Invoke();
                }
            }

            public void RestoreState(int direction)
            {
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            SelectedItems.BindTo(selection.Value);
            isLoadedComplete = true;

            if (pendingSelectionId != null)
            {
                string idToSelect = pendingSelectionId;
                pendingSelectionId = null;
                SelectById(idToSelect);
            }
        }

        public void SetItems(IEnumerable<EzSongSelectCardBlueprintProxy> newItems)
        {
            foreach (var existing in registeredItems.ToArray())
                RemoveBlueprintFor(existing);

            registeredItems.Clear();

            foreach (var item in newItems)
            {
                registeredItems.Add(item);
                AddBlueprintFor(item);
            }
        }

        public void SelectById(string? instanceId)
        {
            if (!isLoadedComplete)
            {
                pendingSelectionId = instanceId ?? string.Empty;
                return;
            }

            SelectedItems.Clear();

            if (string.IsNullOrEmpty(instanceId))
                return;

            var match = registeredItems
                .OfType<EzSongSelectCardBlueprintProxy>()
                .FirstOrDefault(p => string.Equals(p.InstanceId, instanceId, StringComparison.Ordinal));

            if (match != null)
                SelectedItems.Add(match);
        }

        private void commitCurrentItems()
        {
            var proxies = registeredItems.OfType<EzSongSelectCardBlueprintProxy>().ToArray();
            if (proxies.Length == 0)
                return;

            foreach (var proxy in proxies)
                proxy.ResetSizeToContentAndSyncScale();

            onTransformCommitted?.Invoke(proxies);
        }

        protected override void SelectAll()
        {
            SelectedItems.AddRange(registeredItems.Except(SelectedItems).ToArray());
        }

        protected override bool TryMoveBlueprints(DragEvent e, IList<(SelectionBlueprint<ISerialisableDrawable> blueprint, Vector2[] originalSnapPositions)> blueprints)
        {
            if (blueprints.Count == 0)
                return false;

            Vector2 screenSpaceDelta = e.ScreenSpaceMousePosition - e.ScreenSpaceLastMousePosition;
            return SelectionHandler.HandleMovement(new MoveSelectionEvent<ISerialisableDrawable>(blueprints[0].blueprint, screenSpaceDelta));
        }

        protected override SelectionHandler<ISerialisableDrawable> CreateSelectionHandler() =>
            new EzSongSelectCardSelectionHandler
            {
                OnTransformCommitted = commitCurrentItems,
                OnDeleteRequested = ids => onDeleteRequested?.Invoke(ids),
                OnBringToFrontRequested = ids => onBringToFrontRequested?.Invoke(ids),
                OnSendToBackRequested = ids => onSendToBackRequested?.Invoke(ids),
            };

        protected override SelectionBlueprint<ISerialisableDrawable> CreateBlueprintFor(ISerialisableDrawable component)
            => new SkinBlueprint(component);
    }

    /// <summary>
    /// 复用官方 <see cref="SkinSelectionHandler"/> 的旋转/缩放/翻转手柄、9 宫格 Anchor/Origin 右键菜单与重置项，
    /// 仅把真删除与 Z-order 调整接回选歌卡片多实例列表。
    /// </summary>
    public partial class EzSongSelectCardSelectionHandler : SkinSelectionHandler
    {
        public Action? OnTransformCommitted { get; set; }

        public Action<IReadOnlyList<string>>? OnDeleteRequested { get; set; }

        public Action<IReadOnlyList<string>>? OnBringToFrontRequested { get; set; }

        public Action<IReadOnlyList<string>>? OnSendToBackRequested { get; set; }

        protected override BindableList<ISerialisableDrawable> TransformSelectionSource => SelectedItems;

        public override bool HandleMovement(MoveSelectionEvent<ISerialisableDrawable> moveEvent)
        {
            bool moved = base.HandleMovement(moveEvent);
            if (moved)
                OnTransformCommitted?.Invoke();

            return moved;
        }

        public override bool HandleFlip(Direction direction, bool flipOverOrigin)
        {
            bool flipped = base.HandleFlip(direction, flipOverOrigin);
            if (flipped)
                OnTransformCommitted?.Invoke();

            return flipped;
        }

        protected override void DeleteItems(IEnumerable<ISerialisableDrawable> items)
        {
            string[] ids = items
                .OfType<EzSongSelectCardBlueprintProxy>()
                .Select(p => p.InstanceId)
                .ToArray();

            if (ids.Length == 0)
                return;

            OnDeleteRequested?.Invoke(ids);
        }

        protected override void BringSelectionToFront()
        {
            string[] ids = SelectedItems
                .OfType<EzSongSelectCardBlueprintProxy>()
                .Select(p => p.InstanceId)
                .ToArray();

            if (ids.Length == 0)
                return;

            OnBringToFrontRequested?.Invoke(ids);
        }

        protected override void SendSelectionToBack()
        {
            string[] ids = SelectedItems
                .OfType<EzSongSelectCardBlueprintProxy>()
                .Select(p => p.InstanceId)
                .ToArray();

            if (ids.Length == 0)
                return;

            OnSendToBackRequested?.Invoke(ids);
        }
    }
}
