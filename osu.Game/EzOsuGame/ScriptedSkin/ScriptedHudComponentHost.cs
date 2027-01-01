// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Game.Configuration;
using osu.Game.EzOsuGame.Edit;
using osu.Game.EzOsuGame.Layout;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays.Settings;
using osu.Game.Skinning;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.ScriptedSkin
{
    /// <summary>
    /// Describes an editable HUD region exposed by a scripted skin (<c>.csx</c>) to the Ez HUD editor.
    /// </summary>
    public readonly record struct ScriptedHudComponentDescriptor(
        string Id,
        string DisplayName,
        Vector2 DefaultPosition,
        Vector2 DefaultSize,
        GlobalSkinnableContainers Target = GlobalSkinnableContainers.SongSelect);

    /// <summary>
    /// Live transform and property snapshot pushed from a <see cref="ScriptedHudComponentHost"/>
    /// to its backing <see cref="IScriptedHudProvider"/>.
    /// </summary>
    public readonly record struct ScriptedHudComponentTransform(
        Vector2 Position,
        Vector2 Scale,
        float Rotation,
        float Alpha,
        bool Visible,
        string CustomPropsJson,
        Anchor Origin = Anchor.TopLeft,
        Vector2? NormalizedOffset = null);

    /// <summary>
    /// Describes a dynamic configurable property exposed by a scripted HUD component inside the Ez HUD editor.
    /// When <see cref="Options"/> is non-empty, the editor renders a native dropdown instead of a text box.
    /// </summary>
    public readonly record struct ScriptedHudPropertyDescriptor(
        string Key,
        string Label,
        string Description,
        string DefaultValue,
        IReadOnlyList<string>? Options = null);

    /// <summary>
    /// Optional interface implemented by scripted skin components (<c>.csx</c>) so their internal HUD regions
    /// can be discovered, moved, scaled, rotated, hidden, and configured in the built-in Ez HUD editor
    /// with stable cross-restart JSON persistence.
    /// </summary>
    public interface IScriptedHudProvider
    {
        IReadOnlyList<ScriptedHudComponentDescriptor> GetEditableHudComponents();

        void ApplyHudHostTransform(string componentId, ScriptedHudComponentTransform transform);

        void ResetHudHostTransform(string componentId);

        IReadOnlyList<ScriptedHudPropertyDescriptor> GetHudComponentProperties(string componentId)
            => Array.Empty<ScriptedHudPropertyDescriptor>();
    }

    /// <summary>
    /// Process-wide registry connecting live <see cref="IScriptedHudProvider"/> instances (compiled from <c>.csx</c>)
    /// to stable <see cref="ScriptedHudComponentHost"/> proxies persisted in layout JSON.
    /// </summary>
    public static class ScriptedHudComponentRegistry
    {
        private static readonly object sync_lock = new object();
        private static readonly List<IScriptedHudProvider> providers = new List<IScriptedHudProvider>();

        public static event Action? Changed;

        public static void Register(IScriptedHudProvider provider)
        {
            ArgumentNullException.ThrowIfNull(provider);

            bool added = false;
            lock (sync_lock)
            {
                if (!providers.Contains(provider))
                {
                    providers.Add(provider);
                    added = true;
                }
            }

            if (added)
                Changed?.Invoke();
        }

        public static void Unregister(IScriptedHudProvider provider)
        {
            bool removed;
            lock (sync_lock)
                removed = providers.Remove(provider);

            if (removed)
                Changed?.Invoke();
        }

        public static void Clear()
        {
            bool hadAny;
            lock (sync_lock)
            {
                hadAny = providers.Count > 0;
                providers.Clear();
            }

            if (hadAny)
                Changed?.Invoke();
        }

        public static IReadOnlyList<ScriptedHudComponentDescriptor> GetDescriptors(GlobalSkinnableContainers target)
        {
            var result = new List<ScriptedHudComponentDescriptor>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            lock (sync_lock)
            {
                for (int i = providers.Count - 1; i >= 0; i--)
                {
                    IReadOnlyList<ScriptedHudComponentDescriptor> list;
                    try
                    {
                        list = providers[i].GetEditableHudComponents();
                    }
                    catch
                    {
                        continue;
                    }

                    for (int j = 0; j < list.Count; j++)
                    {
                        var desc = list[j];
                        if (desc.Target != target || string.IsNullOrWhiteSpace(desc.Id))
                            continue;

                        if (seen.Add(desc.Id))
                            result.Add(desc);
                    }
                }
            }

            return result;
        }

        public static bool TryGetDescriptor(string componentId, out ScriptedHudComponentDescriptor descriptor)
        {
            if (string.IsNullOrWhiteSpace(componentId))
            {
                descriptor = default;
                return false;
            }

            lock (sync_lock)
            {
                for (int i = providers.Count - 1; i >= 0; i--)
                {
                    IReadOnlyList<ScriptedHudComponentDescriptor> list;
                    try
                    {
                        list = providers[i].GetEditableHudComponents();
                    }
                    catch
                    {
                        continue;
                    }

                    for (int j = 0; j < list.Count; j++)
                    {
                        if (string.Equals(list[j].Id, componentId, StringComparison.OrdinalIgnoreCase))
                        {
                            descriptor = list[j];
                            return true;
                        }
                    }
                }
            }

            descriptor = default;
            return false;
        }

        public static bool TryGetActiveProvider(string componentId, out IScriptedHudProvider? provider)
        {
            if (string.IsNullOrWhiteSpace(componentId))
            {
                provider = null;
                return false;
            }

            lock (sync_lock)
            {
                for (int i = providers.Count - 1; i >= 0; i--)
                {
                    var candidate = providers[i];
                    try
                    {
                        var list = candidate.GetEditableHudComponents();
                        for (int j = 0; j < list.Count; j++)
                        {
                            if (string.Equals(list[j].Id, componentId, StringComparison.OrdinalIgnoreCase))
                            {
                                provider = candidate;
                                return true;
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            provider = null;
            return false;
        }

        internal static void NotifyTransform(string componentId, ScriptedHudComponentTransform transform)
        {
            if (TryGetActiveProvider(componentId, out var provider) && provider != null)
            {
                try
                {
                    provider.ApplyHudHostTransform(componentId, transform);
                }
                catch
                {
                }
            }
        }

        internal static void NotifyReset(string componentId)
        {
            if (TryGetActiveProvider(componentId, out var provider) && provider != null)
            {
                try
                {
                    provider.ResetHudHostTransform(componentId);
                }
                catch
                {
                }
            }
        }
    }

    /// <summary>
    /// Stable <see cref="osu.Game"/> proxy component representing a scripted (<c>.csx</c>) HUD region
    /// inside the built-in Ez HUD editor. Because this type lives in <c>osu.Game</c>, layouts remain
    /// fully serialisable across game restarts and script recompilations.
    /// </summary>
    [EzHudComponentFamily(EzHudComponentFamily.Ez)]
    public partial class ScriptedHudComponentHost : CompositeDrawable, ISerialisableDrawable, IEzSceneHudComponent, IRuntimeSettingSource
    {
        private const string custom_props_label = "Custom Props (JSON)";
        private const string custom_props_description = "Optional key-value JSON passed through to the scripted HUD component.";

        public bool UsesFixedAnchor { get; set; } = true;

        public GlobalSkinnableContainers LayoutTarget => GlobalSkinnableContainers.SongSelect;

        [SettingSource("Component ID", "Scripted HUD component identifier exposed by the active .csx skin.")]
        public Bindable<string> ComponentId { get; } = new Bindable<string>(string.Empty);

        [SettingSource("Display Name", "Optional label shown for this scripted HUD proxy.")]
        public Bindable<string> DisplayName { get; } = new Bindable<string>(string.Empty);

        [SettingSource("HUD Alpha", "Opacity applied to the linked scripted HUD component.")]
        public BindableFloat HudAlpha { get; } = new BindableFloat(1f)
        {
            MinValue = 0.05f,
            MaxValue = 1f,
            Precision = 0.01f,
        };

        [SettingSource("HUD Visible", "Whether the linked scripted HUD component is shown.")]
        public BindableBool HudVisible { get; } = new BindableBool(true);

        [SettingSource(custom_props_label, custom_props_description, HideFromControls = true)]
        public Bindable<string> CustomPropsJson { get; } = new Bindable<string>(string.Empty);

        [SettingSource("Normalized Offset X", "Internal normalized horizontal layout offset relative to the provider descriptor.", HideFromControls = true)]
        public BindableFloat NormalizedOffsetX { get; } = new BindableFloat();

        [SettingSource("Normalized Offset Y", "Internal normalized vertical layout offset relative to the provider descriptor.", HideFromControls = true)]
        public BindableFloat NormalizedOffsetY { get; } = new BindableFloat();

        public bool IsLibraryPreview { get; internal set; }

        private OsuSpriteText? labelText;

        private Vector2 lastPosition;
        private Vector2 lastScale;
        private float lastRotation;
        private float lastAlpha;
        private bool lastVisible;
        private Anchor lastOrigin;
        private string lastProps = string.Empty;
        private string lastComponentId = string.Empty;
        private IScriptedHudProvider? lastProvider;
        private bool hasPushed;

        public ScriptedHudComponentHost()
        {
            Size = new Vector2(240, 96);
        }

        public ScriptedHudComponentHost(ScriptedHudComponentDescriptor descriptor)
            : this()
        {
            ComponentId.Value = descriptor.Id;
            DisplayName.Value = descriptor.DisplayName;
            Position = descriptor.DefaultPosition;
            Size = descriptor.DefaultSize;
            Anchor = Anchor.TopLeft;
            Origin = Anchor.TopLeft;
        }

        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> otherComponents)
        {
            string id = ComponentId.Value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(id))
                return true;

            return otherComponents.OfType<ScriptedHudComponentHost>()
                                  .All(other => !string.Equals(other.ComponentId.Value?.Trim(), id, StringComparison.OrdinalIgnoreCase));
        }

        internal void ApplyDescriptorGeometry(ScriptedHudComponentDescriptor descriptor)
        {
            Size = descriptor.DefaultSize;
            Position = descriptor.DefaultPosition + new Vector2(NormalizedOffsetX.Value, NormalizedOffsetY.Value) * descriptor.DefaultSize;
        }

        private void captureNormalizedOffset(ScriptedHudComponentDescriptor descriptor)
        {
            if (descriptor.DefaultSize.X <= 0.01f || descriptor.DefaultSize.Y <= 0.01f)
                return;

            NormalizedOffsetX.Value = (Position.X - descriptor.DefaultPosition.X) / descriptor.DefaultSize.X;
            NormalizedOffsetY.Value = (Position.Y - descriptor.DefaultPosition.Y) / descriptor.DefaultSize.Y;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            if (IsLibraryPreview)
            {
                InternalChildren = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = new Color4(90, 225, 255, 42),
                    },
                    labelText = new OsuSpriteText
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Font = OsuFont.GetFont(size: 16, weight: FontWeight.Bold),
                        Colour = Color4.White,
                        Text = resolveLabel(),
                    },
                };
            }

            ComponentId.BindValueChanged(onComponentIdChanged, false);
            DisplayName.BindValueChanged(_ => updateLabel(), false);
            HudAlpha.BindValueChanged(_ => pushTransformIfChanged(force: true), false);
            HudVisible.BindValueChanged(_ => pushTransformIfChanged(force: true), false);
            CustomPropsJson.BindValueChanged(_ => pushTransformIfChanged(force: true), false);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            ScriptedHudComponentRegistry.Changed += onRegistryChanged;
            updateLabel();
            pushTransformIfChanged(force: true);
        }

        protected override void Update()
        {
            base.Update();

            if (!IsLibraryPreview)
                pushTransformIfChanged(force: false);
        }

        private void onRegistryChanged()
        {
            if (IsLibraryPreview || IsDisposed)
                return;

            Schedule(() => pushTransformIfChanged(force: true));
        }

        private void onComponentIdChanged(ValueChangedEvent<string> e)
        {
            if (!IsLibraryPreview && !string.IsNullOrEmpty(lastComponentId)
                && !string.Equals(lastComponentId, e.NewValue, StringComparison.OrdinalIgnoreCase))
            {
                ScriptedHudComponentRegistry.NotifyReset(lastComponentId);
            }

            updateLabel();
            pushTransformIfChanged(force: true);
        }

        private void updateLabel()
        {
            if (labelText == null)
                return;

            labelText.Text = resolveLabel();
        }

        private string resolveLabel()
        {
            if (!string.IsNullOrWhiteSpace(DisplayName.Value))
                return DisplayName.Value;

            if (!string.IsNullOrWhiteSpace(ComponentId.Value))
                return ComponentId.Value;

            return "Scripted HUD";
        }

        /// <summary>
        /// Immediately pushes current transform and properties to the active <see cref="IScriptedHudProvider"/>.
        /// </summary>
        public void SyncToProvider() => pushTransformIfChanged(force: true);

        /// <summary>
        /// Exposes provider-declared properties through the standard settings-control pipeline.
        /// When the provider declares no structured properties, falls back to editing the raw JSON.
        /// </summary>
        public IEnumerable<RuntimeSetting> GetRuntimeSettings()
        {
            string id = ComponentId.Value?.Trim() ?? string.Empty;

            if (!string.IsNullOrEmpty(id)
                && ScriptedHudComponentRegistry.TryGetActiveProvider(id, out var provider)
                && provider != null)
            {
                IReadOnlyList<ScriptedHudPropertyDescriptor> props;
                try
                {
                    props = provider.GetHudComponentProperties(id);
                }
                catch
                {
                    props = Array.Empty<ScriptedHudPropertyDescriptor>();
                }

                var currentValues = parseCustomPropsDict(CustomPropsJson.Value);
                bool emittedAny = false;

                for (int i = 0; i < props.Count; i++)
                {
                    var prop = props[i];
                    if (string.IsNullOrWhiteSpace(prop.Key))
                        continue;

                    string initial = currentValues.TryGetValue(prop.Key, out string? existing) && existing != null
                        ? existing
                        : (prop.DefaultValue ?? string.Empty);

                    IReadOnlyList<string>? options = null;
                    if (prop.Options is { Count: > 0 } sourceOptions)
                        options = SettingSourceExtensions.BuildDropdownItems(sourceOptions, ref initial);

                    string capturedKey = prop.Key;
                    var bindable = new Bindable<string>(initial);
                    bindable.BindValueChanged(e => updateCustomPropValue(capturedKey, e.NewValue ?? string.Empty));

                    emittedAny = true;
                    yield return new RuntimeSetting(prop.Label, prop.Description, bindable, options);
                }

                if (emittedAny)
                    yield break;
            }

            yield return new RuntimeSetting(custom_props_label, custom_props_description, CustomPropsJson);
        }

        private static Dictionary<string, string> parseCustomPropsDict(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                var parsed = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                return parsed != null
                    ? new Dictionary<string, string>(parsed, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private void updateCustomPropValue(string key, string value)
        {
            var dict = parseCustomPropsDict(CustomPropsJson.Value);
            dict[key] = value;
            CustomPropsJson.Value = System.Text.Json.JsonSerializer.Serialize(dict);
            pushTransformIfChanged(force: true);
        }

        private void pushTransformIfChanged(bool force)
        {
            if (IsLibraryPreview)
                return;

            string id = ComponentId.Value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(id))
                return;

            ScriptedHudComponentRegistry.TryGetActiveProvider(id, out var provider);
            bool providerChanged = !ReferenceEquals(provider, lastProvider);

            string props = CustomPropsJson.Value ?? string.Empty;
            bool changed = force
                           || !hasPushed
                           || providerChanged
                           || !string.Equals(lastComponentId, id, StringComparison.OrdinalIgnoreCase)
                           || Position != lastPosition
                           || Scale != lastScale
                           || Rotation != lastRotation
                           || HudAlpha.Value != lastAlpha
                           || HudVisible.Value != lastVisible
                           || Origin != lastOrigin
                           || !string.Equals(lastProps, props, StringComparison.Ordinal);

            if (!changed)
                return;

            lastComponentId = id;
            lastProvider = provider;
            lastPosition = Position;
            lastScale = Scale;
            lastRotation = Rotation;
            lastAlpha = HudAlpha.Value;
            lastVisible = HudVisible.Value;
            lastOrigin = Origin;
            lastProps = props;
            hasPushed = true;

            Vector2? normalizedOffset = null;
            if (ScriptedHudComponentRegistry.TryGetDescriptor(id, out var currentDescriptor))
            {
                captureNormalizedOffset(currentDescriptor);
                normalizedOffset = new Vector2(NormalizedOffsetX.Value, NormalizedOffsetY.Value);
            }

            if (provider != null)
            {
                provider.ApplyHudHostTransform(id, new ScriptedHudComponentTransform(
                    Position,
                    Scale,
                    Rotation,
                    HudAlpha.Value,
                    HudVisible.Value,
                    props,
                    Origin,
                    normalizedOffset));

                // Re-query descriptor size after applying props (e.g. switching Mascot/QPro image)
                // so the editor selection box always hugs the real aspect-fitted image.
                if (ScriptedHudComponentRegistry.TryGetDescriptor(id, out var updatedDesc)
                    && updatedDesc.DefaultSize.X > 1f
                    && updatedDesc.DefaultSize.Y > 1f
                    && (Math.Abs(Size.X - updatedDesc.DefaultSize.X) > 0.5f || Math.Abs(Size.Y - updatedDesc.DefaultSize.Y) > 0.5f))
                {
                    Size = updatedDesc.DefaultSize;
                    captureNormalizedOffset(updatedDesc);
                }
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            ScriptedHudComponentRegistry.Changed -= onRegistryChanged;

            if (isDisposing && !IsLibraryPreview && !string.IsNullOrWhiteSpace(ComponentId.Value))
                ScriptedHudComponentRegistry.NotifyReset(ComponentId.Value.Trim());

            base.Dispose(isDisposing);
        }
    }
}
