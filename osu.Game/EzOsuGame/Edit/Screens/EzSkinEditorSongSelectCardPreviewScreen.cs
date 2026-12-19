// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Game.EzOsuGame.Configuration;
using osu.Game.EzOsuGame.Edit.Components;
using osu.Game.EzOsuGame.HUD.SongSelectCard;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.Edit.Screens
{
    /// <summary>
    /// 选歌组「谱面卡片」独立预览屏。
    /// 仅托管三类真实 <see cref="EzLayoutContainer"/> 卡片容器，所有蓝图交互、选择、缩放、旋转、
    /// 右键 9 宫格菜单、删除与 Undo/Redo 均由原装 <see cref="EzSkinEditorHudLayer"/> 接管。
    /// </summary>
    public partial class EzSkinEditorSongSelectCardPreviewScreen : OsuScreen
    {
        public const float PREVIEW_CARD_WIDTH = 620f;
        private const float preview_zoom = 1.45f;

        public override bool AllowExternalScreenChange => true;

        public override bool HideOverlaysOnEnter => false;

        public override bool? AllowGlobalTrackControl => false;

        protected override BackgroundScreen? CreateBackground() => null;

        [Resolved]
        private EzConfigLayoutStore layoutStore { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private EzSkinEditorSceneBar? sceneBar { get; set; }

        private Container viewport = null!;
        private Container zoomContainer = null!;
        private FillFlowContainer cardStack = null!;
        private OsuSpriteText headerHint = null!;

        private Container setCardHost = null!;
        private Container difficultyCardHost = null!;
        private Container standaloneCardHost = null!;

        private EzLayoutContainer setContainer = null!;
        private EzLayoutContainer difficultyContainer = null!;
        private EzLayoutContainer standaloneContainer = null!;

        private IBindable<EzHUDLayer>? activeLayerBindable;

        internal EzLayoutContainer SetContainer => setContainer;

        internal EzLayoutContainer DifficultyContainer => difficultyContainer;

        internal EzLayoutContainer StandaloneContainer => standaloneContainer;

        public EzSkinEditorSongSelectCardPreviewScreen()
        {
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
        }

        protected override void LogoArriving(OsuLogo? logo, bool resuming)
        {
            base.LogoArriving(logo, resuming);
            logo?.FadeOut();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            EzSongSelectCardDefaults.EnsureDefaultLayout(layoutStore, EzSongSelectCardType.GroupedSet);
            EzSongSelectCardDefaults.EnsureDefaultLayout(layoutStore, EzSongSelectCardType.GroupedDifficulty);
            EzSongSelectCardDefaults.EnsureDefaultLayout(layoutStore, EzSongSelectCardType.FlatStandalone);

            setCardHost = createCardHost(EzSongSelectCardType.GroupedSet, out setContainer);
            difficultyCardHost = createCardHost(EzSongSelectCardType.GroupedDifficulty, out difficultyContainer);
            standaloneCardHost = createCardHost(EzSongSelectCardType.FlatStandalone, out standaloneContainer);

            AddInternal(viewport = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = new Color4(0.06f, 0.06f, 0.09f, 1f),
                    },
                    headerHint = new OsuSpriteText
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Y = 22,
                        Font = OsuFont.Default.With(size: 13),
                        Colour = Color4.White.Opacity(0.65f),
                        Text = "右上角下拉切换曲包卡 / 难度卡 / 独立卡 · 右侧编辑属性与添加组件",
                    },
                    zoomContainer = new Container
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        AutoSizeAxes = Axes.Both,
                        Scale = new Vector2(preview_zoom),
                        Child = cardStack = new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 10),
                            Children = new Drawable[]
                            {
                                setCardHost,
                                difficultyCardHost,
                                standaloneCardHost,
                            },
                        },
                    },
                },
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (sceneBar != null)
            {
                activeLayerBindable = sceneBar.ActiveLayer.GetBoundCopy();
                activeLayerBindable.BindValueChanged(e => applyActiveLayer(e.NewValue), true);
            }
            else
            {
                applyActiveLayer(EzHUDLayer.SongSelectCardDifficulty);
            }
        }

        public void ApplyActiveLayer(EzHUDLayer layer) => applyActiveLayer(layer);

        private void applyActiveLayer(EzHUDLayer layer)
        {
            switch (layer)
            {
                case EzHUDLayer.SongSelectCardSet:
                    setCardHost.Show();
                    setCardHost.Alpha = 1f;
                    difficultyCardHost.Show();
                    difficultyCardHost.Alpha = 0.4f;
                    standaloneCardHost.Hide();
                    headerHint.Text = "当前编辑：曲包卡（分组 Set）· 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin";
                    break;

                case EzHUDLayer.SongSelectCardStandalone:
                    setCardHost.Hide();
                    difficultyCardHost.Hide();
                    standaloneCardHost.Show();
                    standaloneCardHost.Alpha = 1f;
                    headerHint.Text = "当前编辑：独立卡（不展开 Standalone）· 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin";
                    break;

                case EzHUDLayer.HudOff:
                    setCardHost.Hide();
                    difficultyCardHost.Hide();
                    standaloneCardHost.Hide();
                    headerHint.Text = "HUD 已隐藏";
                    break;

                default:
                    setCardHost.Show();
                    setCardHost.Alpha = 0.4f;
                    difficultyCardHost.Show();
                    difficultyCardHost.Alpha = 1f;
                    standaloneCardHost.Hide();
                    headerHint.Text = "当前编辑：难度卡（分组 Difficulty）· 点击选中 · 拖拽/8 向缩放/旋转 · 右键 9 宫格 Anchor/Origin";
                    break;
            }
        }

        protected override void Update()
        {
            base.Update();

            syncCardHeight(setCardHost, setContainer, EzCardComponentBase.DEFAULT_CARD_HEIGHT_SET);
            syncCardHeight(difficultyCardHost, difficultyContainer, EzCardComponentBase.DEFAULT_CARD_HEIGHT_DIFFICULTY);
            syncCardHeight(standaloneCardHost, standaloneContainer, EzCardComponentBase.DEFAULT_CARD_HEIGHT_STANDALONE);

            if (viewport.DrawWidth <= 0 || viewport.DrawHeight <= 0)
                return;

            float availableWidth = Math.Max(200f, viewport.DrawWidth - 64f);
            float fitScale = Math.Clamp(availableWidth / PREVIEW_CARD_WIDTH, 0.75f, preview_zoom);
            zoomContainer.Scale = new Vector2(fitScale);
        }

        private static void syncCardHeight(Container host, EzLayoutContainer container, float fallbackHeight)
        {
            var bg = container.Components.OfType<EzCardBackgroundElement>().FirstOrDefault();
            float targetHeight = Math.Clamp(
                bg?.CardHeight.Value ?? fallbackHeight,
                EzSongSelectCardConfig.MIN_CARD_HEIGHT,
                EzSongSelectCardConfig.MAX_CARD_HEIGHT);

            if (Math.Abs(host.Height - targetHeight) > 0.01f)
                host.Height = targetHeight;
        }

        private Container createCardHost(EzSongSelectCardType type, out EzLayoutContainer layoutContainer)
        {
            string layoutFile = EzSongSelectCardDefaults.GetLayoutFile(type);
            layoutContainer = new EzLayoutContainer(layoutStore, layoutFile, null)
            {
                RelativeSizeAxes = Axes.Both,
            };

            return new PreviewCardHostContainer
            {
                Anchor = Anchor.TopLeft,
                Origin = Anchor.TopLeft,
                Width = PREVIEW_CARD_WIDTH,
                Height = EzSongSelectCardDefaults.GetDefaultHeight(type),
                Masking = true,
                CornerRadius = 10f,
                Child = layoutContainer,
            };
        }

        private partial class PreviewCardHostContainer : Container
        {
            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
            {
                var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));
                SkinEditorPreviewDependencies.ApplyFallbacks(dependencies, parent);
                return dependencies;
            }
        }
    }
}
