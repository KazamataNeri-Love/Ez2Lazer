// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Game.EzOsuGame.Localization;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.EzOsuGame.Edit.Components
{
    /// <summary>
    /// Ez-style replacement for the official <see cref="osu.Game.Overlays.SkinEditor.SkinComponentToolbox"/>.
    /// Lists the components that can be placed into the active editing layer; clicking one places it,
    /// persists the layout, and selects it. Global and ruleset-specific libraries are separate
    /// instances, each split by <see cref="EzHudComponentFamily"/>.
    /// </summary>
    public partial class EzSkinEditorComponentLibrarySection : EzSkinEditorSettingsGroup
    {
        private readonly bool rulesetScoped;
        private readonly EzHudComponentFamily family;
        private bool hasPlaceable;

        [Resolved(canBeNull: true)]
        private EzSkinEditorHudLayer? hudLayer { get; set; }

        [Resolved(canBeNull: true)]
        private ISkinComponentToolboxFilter? typeFilter { get; set; }

        [Resolved]
        private EzSkinEditorSceneBar sceneBar { get; set; } = null!;

        public EzSkinEditorComponentLibrarySection(bool rulesetScoped, EzHudComponentFamily family)
            : base(
                EzEditorStrings.LibraryPanelTitle(family, rulesetScoped),
                EzEditorStrings.LibraryRailFamilyName(family),
                EzEditorStrings.LIBRARY_RAIL_COMPONENT)
        {
            this.rulesetScoped = rulesetScoped;
            this.family = family;
            Spacing = new Vector2(0, 8);
        }

        private RulesetInfo? resolvedRuleset => rulesetScoped ? hudLayer?.CurrentRuleset : null;

        [BackgroundDependencyLoader]
        private void load()
        {
            if (hudLayer == null)
            {
                showMessage(EzEditorStrings.LIBRARY_PLACEHOLDER);
                return;
            }

            rebuild();
            hudLayer.ActiveTargetChanged += rebuild;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            sceneBar.ActiveLayer.BindValueChanged(_ => syncSectionVisible(hasPlaceable), true);
        }

        private void rebuild()
        {
            Clear();

            if (hudLayer == null)
            {
                showMessage(EzEditorStrings.LIBRARY_PLACEHOLDER);
                hasPlaceable = false;
                syncSectionVisible(hasPlaceable);
                return;
            }

            Add(new OsuSpriteText
            {
                RelativeSizeAxes = Axes.X,
                Text = SectionTitle,
                Font = OsuFont.Default.With(size: 15, weight: FontWeight.SemiBold),
            });

            Add(new Box
            {
                RelativeSizeAxes = Axes.X,
                Height = 1,
                Colour = Colour4.White.Opacity(0.1f),
                Margin = new MarginPadding { Vertical = 2 },
            });

            var list = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(4),
            };

            Add(list);

            RulesetInfo? target = resolvedRuleset;

            if (rulesetScoped && target == null)
            {
                list.Add(emptyLabel());
                hasPlaceable = false;
                syncSectionVisible(hasPlaceable);
                return;
            }

            int placeableCount = 0;

            foreach (var type in SerialisedDrawableInfo.GetAllAvailableDrawables(target))
            {
                if (EzHudComponentFamilyResolver.Resolve(type) != family)
                    continue;

                if (!EzSkinEditorHudWhitelist.IsAllowed(sceneBar.CurrentScene.Value, type))
                    continue;

                if (attemptAddComponent(list, type))
                    placeableCount++;
            }

            if (placeableCount == 0)
                list.Add(emptyLabel());

            hasPlaceable = placeableCount > 0;
            syncSectionVisible(hasPlaceable);
        }

        private void syncSectionVisible(bool hasPlaceable)
        {
            var layer = sceneBar.ActiveLayer.Value;

            bool layerAllows = rulesetScoped
                ? layer is EzHUDLayer.EzHudRuleset or EzHUDLayer.EzPlayfieldRuleset
                    or EzHUDLayer.EzBackgroundRuleset
                    or EzHUDLayer.SkinHudRuleset or EzHUDLayer.SkinPlayfieldRuleset
                : layer != EzHUDLayer.HudOff;

            SectionVisible.Value = layerAllows && hasPlaceable;
        }

        private OsuSpriteText emptyLabel() => new OsuSpriteText
        {
            RelativeSizeAxes = Axes.X,
            Text = EzEditorStrings.LIBRARY_EMPTY,
            Font = OsuFont.Default.With(size: 13),
        };

        private bool attemptAddComponent(FillFlowContainer list, Type type)
        {
            if (typeFilter?.IsExcluded(type) == true)
                return false;

            if (hudLayer == null)
                return false;

            SkinnableContainer? target = hudLayer.ActiveTarget;
            CompositeDrawable dependencySource = (CompositeDrawable?)target ?? hudLayer;

            try
            {
                Drawable instance = (Drawable)Activator.CreateInstance(type)!;
                var serialisable = (ISerialisableDrawable)instance;

                bool placeable = target == null
                    ? serialisable.CanBeSelected
                    : serialisable.CanBePlaced(target.Components);

                if (!placeable)
                {
                    instance.Dispose();
                    return false;
                }

                list.Add(new EzComponentLibraryCardButton(instance, dependencySource)
                {
                    Action = () => place(type),
                });

                return true;
            }
            catch (DependencyNotRegisteredException)
            {
                return false;
            }
            catch (Exception e)
            {
                Logger.Error(e, $"Ez skin component {type} could not be listed in the library");
                return false;
            }
        }

        private void place(Type type)
        {
            if (hudLayer?.TryPlaceComponent(type) != true)
                Logger.Log($"Could not place Ez skin component {type.Name}; the active layer rejected it.");
        }

        private void showMessage(LocalisableString text)
        {
            Child = new OsuSpriteText
            {
                RelativeSizeAxes = Axes.X,
                Text = text,
                Font = OsuFont.Default.With(size: 14),
            };
        }

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing && hudLayer != null)
                hudLayer.ActiveTargetChanged -= rebuild;

            base.Dispose(isDisposing);
        }
    }
}
