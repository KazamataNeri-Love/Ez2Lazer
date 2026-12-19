// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Logging;
using osu.Game.EzOsuGame.UserInterface;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays.SkinEditor;
using osuTK;

namespace osu.Game.EzOsuGame.Edit.Components
{
    /// <summary>
    /// 共享的组件库缩略图卡片按钮：上方遮罩预览区实时渲染真实 <see cref="Drawable"/>（禁用输入并等比缩放居中），下方居中显示名称标签。
    /// 同时服务于 HUD 组件库与选歌谱面卡片组件库。
    /// </summary>
    public partial class EzComponentLibraryCardButton : EzButton
    {
        public const float DEFAULT_THUMBNAIL_HEIGHT = 72;

        private readonly Drawable component;
        private readonly DependencyBorrowingContainer innerContainer;

        public Drawable PreviewComponent => component;

        public EzComponentLibraryCardButton(
            Drawable component,
            CompositeDrawable? dependencySource,
            string? label = null,
            float thumbnailHeight = DEFAULT_THUMBNAIL_HEIGHT)
        {
            this.component = component;

            RelativeSizeAxes = Axes.X;
            Height = thumbnailHeight + 24;

            Add(new Container
            {
                RelativeSizeAxes = Axes.X,
                Height = thumbnailHeight,
                Anchor = Anchor.TopCentre,
                Origin = Anchor.TopCentre,
                Masking = true,
                Padding = new MarginPadding(8),
                Child = innerContainer = new DependencyBorrowingContainer(component, dependencySource)
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                },
            });

            Add(new OsuSpriteText
            {
                Text = string.IsNullOrEmpty(label) ? component.GetType().Name : label,
                Anchor = Anchor.BottomCentre,
                Origin = Anchor.BottomCentre,
                Font = OsuFont.Default.With(size: 12),
            });

            component.Anchor = Anchor.Centre;
            component.Origin = Anchor.Centre;
        }

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            if (component.DrawSize != Vector2.Zero && component.DrawWidth > 0 && component.DrawHeight > 0)
            {
                float bestScale = Math.Min(
                    innerContainer.DrawWidth / component.DrawWidth,
                    innerContainer.DrawHeight / component.DrawHeight);

                if (float.IsFinite(bestScale) && bestScale > 0)
                    innerContainer.Scale = new Vector2(bestScale);
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing && component.Parent == null)
                component.Dispose();

            base.Dispose(isDisposing);
        }

        internal partial class DependencyBorrowingContainer : Container
        {
            private readonly Drawable preview;
            private readonly CompositeDrawable? donor;

            public DependencyBorrowingContainer(Drawable preview, CompositeDrawable? donor)
            {
                this.preview = preview;
                this.donor = donor;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                if (donor == null)
                    return;

                try
                {
                    LoadComponent(preview);
                }
                catch (Exception e) when (SkinEditorPreviewDependencies.IsUnplaceable(e))
                {
                    preview.Dispose();
                    return;
                }
                catch (Exception e)
                {
                    Logger.Log($"Ez skin component {preview.GetType().Name} preview could not be loaded ({e.GetType().Name}).");
                    preview.Dispose();
                    return;
                }

                Child = preview;
            }

            protected override bool ShouldBeConsideredForInput(Drawable child) => false;

            public override bool PropagateNonPositionalInputSubTree => false;

            public override bool PropagatePositionalInputSubTree => false;

            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
            {
                var baseDependencies = base.CreateChildDependencies(parent);
                if (donor == null)
                    return baseDependencies;

                var dependencies = new DependencyContainer(donor.Dependencies);

                if (baseDependencies.TryGet<global::osu.Game.Overlays.SkinEditor.SkinEditor>(out var skinEditor))
                    dependencies.CacheAs(skinEditor);

                SkinEditorPreviewDependencies.ApplyFallbacks(dependencies, donor.Dependencies);

                return dependencies;
            }
        }
    }
}
