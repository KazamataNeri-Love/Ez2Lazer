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
using osu.Game.Utils;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.EzOsuGame.ScriptedSkin
{
    public enum ScriptedHudLayoutSource
    {
        Any,
        Ez,
        Skin,
    }

    /// <summary>
    /// Describes an editable HUD region exposed by a scripted skin (<c>.csx</c>) to the Ez HUD editor.
    /// </summary>
    public readonly record struct ScriptedHudComponentDescriptor(
        string Id,
        string DisplayName,
        Vector2 DefaultPosition,
        Vector2 DefaultSize,
        GlobalSkinnableContainers Target = GlobalSkinnableContainers.SongSelect,
        string? RulesetShortName = null,
        string? LayoutFile = null,
        ScriptedHudLayoutSource Source = ScriptedHudLayoutSource.Any);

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
        Anchor Origin = Anchor.TopLeft)
    {
        /// <summary>
        /// Legacy compatibility value. New hosts should persist only <see cref="Position"/>.
        /// </summary>
        public Vector2? NormalizedOffset { get; init; }
    }

    /// <summary>
    /// Describes a dynamic configurable property exposed by a scripted HUD component inside the Ez HUD editor.
    /// When <see cref="Options"/> is non-empty, the editor renders a native dropdown instead of a text box.
    /// </summary>
    public readonly record struct ScriptedHudPropertyDescriptor(
        string Key,
        string Label,
        string Description,
        object DefaultValue,
        IReadOnlyList<string>? Options = null);

    /// <summary>
    /// Optional interface implemented by scripted skin components (<c>.csx</c>) so their internal HUD regions
    /// can be discovered, moved, scaled, rotated, hidden, and configured in the built-in Ez HUD editor
    /// with stable cross-restart JSON persistence.
    /// </summary>
    public interface IScriptedHudProvider
    {
        IReadOnlyList<ScriptedHudComponentDescriptor> GetEditableHudComponents();

        void ApplyHudHostTransform(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source, ScriptedHudComponentTransform transform);

        void ResetHudHostTransform(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source);

        IReadOnlyList<ScriptedHudPropertyDescriptor> GetHudComponentProperties(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source)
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

        public static IReadOnlyList<ScriptedHudComponentDescriptor> GetDescriptors(GlobalSkinnableContainerLookup lookup, string? layoutFile = null, ScriptedHudLayoutSource source = ScriptedHudLayoutSource.Any)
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
                        if (!matches(desc, lookup, layoutFile, source) || string.IsNullOrWhiteSpace(desc.Id))
                            continue;

                        if (seen.Add(desc.Id))
                            result.Add(desc);
                    }
                }
            }

            return result;
        }

        public static bool TryGetDescriptor(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source, out ScriptedHudComponentDescriptor descriptor)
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
                        if (string.Equals(list[j].Id, componentId, StringComparison.OrdinalIgnoreCase)
                            && matches(list[j], target, rulesetShortName, layoutFile, source))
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

        public static bool TryGetActiveProvider(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source, out IScriptedHudProvider? provider)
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
                            if (string.Equals(list[j].Id, componentId, StringComparison.OrdinalIgnoreCase)
                                && matches(list[j], target, rulesetShortName, layoutFile, source))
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

        internal static void NotifyTransform(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source, ScriptedHudComponentTransform transform)
        {
            if (TryGetActiveProvider(componentId, target, rulesetShortName, layoutFile, source, out var provider) && provider != null)
            {
                try
                {
                    provider.ApplyHudHostTransform(componentId, target, rulesetShortName, layoutFile, source, transform);
                }
                catch
                {
                }
            }
        }

        internal static void NotifyReset(string componentId, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source)
        {
            if (TryGetActiveProvider(componentId, target, rulesetShortName, layoutFile, source, out var provider) && provider != null)
            {
                try
                {
                    provider.ResetHudHostTransform(componentId, target, rulesetShortName, layoutFile, source);
                }
                catch
                {
                }
            }
        }

        private static bool matches(ScriptedHudComponentDescriptor descriptor, GlobalSkinnableContainerLookup lookup, string? layoutFile, ScriptedHudLayoutSource source)
            => matches(descriptor, lookup.Lookup, lookup.Ruleset?.ShortName, layoutFile, source);

        private static bool matches(ScriptedHudComponentDescriptor descriptor, GlobalSkinnableContainers target, string? rulesetShortName, string? layoutFile, ScriptedHudLayoutSource source)
            => descriptor.Target == target
               && string.Equals(normaliseRuleset(descriptor.RulesetShortName), normaliseRuleset(rulesetShortName), StringComparison.OrdinalIgnoreCase)
               && string.Equals(normaliseLayoutFile(descriptor.LayoutFile, target), normaliseLayoutFile(layoutFile, target), StringComparison.OrdinalIgnoreCase)
               && (descriptor.Source == ScriptedHudLayoutSource.Any || descriptor.Source == source);

        private static string? normaliseRuleset(string? shortName)
            => string.IsNullOrWhiteSpace(shortName) ? null : shortName.Trim();

        private static string? normaliseLayoutFile(string? layoutFile, GlobalSkinnableContainers target)
        {
            if (string.IsNullOrWhiteSpace(layoutFile))
                return null;

            string file = layoutFile.Trim();
            string? defaultFile = target switch
            {
                GlobalSkinnableContainers.SongSelect => EzLayoutFiles.SONG_SELECT,
                GlobalSkinnableContainers.MainHUDComponents => EzLayoutFiles.MAIN_HUD,
                GlobalSkinnableContainers.Playfield => EzLayoutFiles.PLAYFIELD,
                GlobalSkinnableContainers.Background => EzLayoutFiles.BACKGROUND,
                GlobalSkinnableContainers.Results => EzLayoutFiles.RESULTS,
                GlobalSkinnableContainers.MusicPlayer => EzLayoutFiles.MUSIC_PLAYER,
                GlobalSkinnableContainers.GlobalBackground => EzLayoutFiles.GLOBAL_BACKGROUND,
                _ => null,
            };

            return string.Equals(file, defaultFile, StringComparison.OrdinalIgnoreCase) ? null : file;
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

        public GlobalSkinnableContainers LayoutTarget => Target.Value;

        [SettingSource("Layout Target", "Native skin layout target containing this scripted HUD component.", HideFromControls = true)]
        public Bindable<GlobalSkinnableContainers> Target { get; } = new Bindable<GlobalSkinnableContainers>(GlobalSkinnableContainers.SongSelect);

        [SettingSource("Ruleset Scope", "Optional ruleset scope for this scripted HUD component.", HideFromControls = true)]
        public Bindable<string> RulesetShortName { get; } = new Bindable<string>(string.Empty);

        [SettingSource("Layout File", "Optional custom native layout file containing this component.", HideFromControls = true)]
        public Bindable<string> LayoutFile { get; } = new Bindable<string>(string.Empty);

        [SettingSource("Layout Source", "Native layout store containing this component.", HideFromControls = true)]
        public Bindable<ScriptedHudLayoutSource> LayoutSource { get; } = new Bindable<ScriptedHudLayoutSource>(ScriptedHudLayoutSource.Any);

        [SettingSource("Component ID", "Scripted HUD component identifier exposed by the active .csx skin.", HideFromControls = true)]
        public Bindable<string> ComponentId { get; } = new Bindable<string>(string.Empty);

        [SettingSource("Display Name", "Optional label shown for this scripted HUD proxy.", HideFromControls = true)]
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

        public bool IsLibraryPreview { get; internal set; }

        internal bool SkipProviderResetOnDispose { get; set; }

        private OsuSpriteText? labelText;

        private Vector2 lastPosition;
        private Vector2 lastScale;
        private float lastRotation;
        private float lastAlpha;
        private bool lastVisible;
        private Anchor lastOrigin;
        private string lastProps = string.Empty;
        private string lastComponentId = string.Empty;
        private GlobalSkinnableContainers lastTarget;
        private string lastRulesetShortName = string.Empty;
        private string lastLayoutFile = string.Empty;
        private ScriptedHudLayoutSource lastLayoutSource;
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
            Target.Value = descriptor.Target;
            RulesetShortName.Value = descriptor.RulesetShortName ?? string.Empty;
            LayoutFile.Value = descriptor.LayoutFile ?? string.Empty;
            LayoutSource.Value = descriptor.Source;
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
                ScriptedHudComponentRegistry.NotifyReset(lastComponentId, lastTarget, lastRulesetShortName, lastLayoutFile, lastLayoutSource);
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

        internal void ApplyToProvider(IScriptedHudProvider provider)
        {
            string id = ComponentId.Value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(id))
                return;

            provider.ApplyHudHostTransform(id, Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value, createTransform());
        }

        private ScriptedHudComponentTransform createTransform()
            => new ScriptedHudComponentTransform(Position, Scale, Rotation, HudAlpha.Value, HudVisible.Value, CustomPropsJson.Value ?? string.Empty, Origin);

        /// <summary>
        /// Exposes provider-declared properties through the standard settings-control pipeline.
        /// When the provider declares no structured properties, falls back to editing the raw JSON.
        /// </summary>
        public IEnumerable<RuntimeSetting> GetRuntimeSettings()
        {
            string id = ComponentId.Value?.Trim() ?? string.Empty;

            if (!string.IsNullOrEmpty(id)
                && ScriptedHudComponentRegistry.TryGetActiveProvider(id, Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value, out var provider)
                && provider != null)
            {
                IReadOnlyList<ScriptedHudPropertyDescriptor> props;
                try
                {
                    props = provider.GetHudComponentProperties(id, Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value);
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

                    object initial = currentValues.TryGetValue(prop.Key, out string? existing) && existing != null
                        ? coerceRuntimeSettingValue(existing, prop.DefaultValue)
                        : prop.DefaultValue;
                    IReadOnlyList<string>? options = prop.Options;
                    if (options is { Count: > 0 } sourceOptions && initial is string current)
                    {
                        List<string> normalizedOptions = SettingSourceExtensions.BuildDropdownItems(sourceOptions, ref current);
                        initial = current;
                        options = normalizedOptions;
                    }

                    string capturedKey = prop.Key;
                    IBindable bindable = createRuntimeBindable(initial);
                    bindRuntimeBindable(bindable, () => updateCustomPropValue(capturedKey, bindable));

                    emittedAny = true;
                    yield return new RuntimeSetting(prop.Label, prop.Description, bindable, options);
                }

                if (emittedAny)
                    yield break;
            }

            yield return new RuntimeSetting(custom_props_label, custom_props_description, CustomPropsJson);
        }

        private static IBindable createRuntimeBindable(object value)
        {
            return value switch
            {
                float f => new BindableFloat(f),
                double d => new BindableDouble(d),
                int i => new BindableInt(i),
                bool b => new BindableBool(b),
                Colour4 colour => new BindableColour4(colour),
                _ => new Bindable<string>(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty),
            };
        }

        private static object coerceRuntimeSettingValue(string value, object defaultValue)
        {
            try
            {
                return defaultValue switch
                {
                    float => float.Parse(value, System.Globalization.CultureInfo.InvariantCulture),
                    double => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture),
                    int => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture),
                    bool => bool.Parse(value),
                    Colour4 => Colour4.FromHex(value),
                    _ => value,
                };
            }
            catch
            {
                return defaultValue;
            }
        }

        private static void bindRuntimeBindable(IBindable bindable, Action changed)
        {
            switch (bindable)
            {
                case BindableNumber<float> f:
                    f.BindValueChanged(_ => changed());
                    break;
                case BindableNumber<double> d:
                    d.BindValueChanged(_ => changed());
                    break;
                case BindableNumber<int> i:
                    i.BindValueChanged(_ => changed());
                    break;
                case BindableColour4 colour:
                    colour.BindValueChanged(_ => changed());
                    break;
                case Bindable<bool> b:
                    b.BindValueChanged(_ => changed());
                    break;
                case Bindable<string> s:
                    s.BindValueChanged(_ => changed());
                    break;
            }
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

        private void updateCustomPropValue(string key, IBindable bindable)
        {
            var dict = parseCustomPropsDict(CustomPropsJson.Value);
            object value = BindableValueAccessor.GetValue(bindable);
            dict[key] = value is Colour4 colour
                ? colour.ToHex()
                : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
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

            ScriptedHudComponentRegistry.TryGetActiveProvider(id, Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value, out var provider);
            bool providerChanged = !ReferenceEquals(provider, lastProvider);

            string props = CustomPropsJson.Value ?? string.Empty;
            bool changed = force
                           || !hasPushed
                           || providerChanged
                           || Target.Value != lastTarget
                           || !string.Equals(RulesetShortName.Value, lastRulesetShortName, StringComparison.OrdinalIgnoreCase)
                           || !string.Equals(LayoutFile.Value, lastLayoutFile, StringComparison.OrdinalIgnoreCase)
                           || LayoutSource.Value != lastLayoutSource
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
            lastTarget = Target.Value;
            lastRulesetShortName = RulesetShortName.Value ?? string.Empty;
            lastLayoutFile = LayoutFile.Value ?? string.Empty;
            lastLayoutSource = LayoutSource.Value;
            lastProvider = provider;
            lastPosition = Position;
            lastScale = Scale;
            lastRotation = Rotation;
            lastAlpha = HudAlpha.Value;
            lastVisible = HudVisible.Value;
            lastOrigin = Origin;
            lastProps = props;
            hasPushed = true;

            if (provider != null)
            {
                provider.ApplyHudHostTransform(id, Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value, createTransform());

                // Re-query descriptor size after applying props (e.g. switching Mascot/QPro image)
                // so the editor selection box always hugs the real aspect-fitted image.
                if (ScriptedHudComponentRegistry.TryGetDescriptor(id, Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value, out var updatedDesc)
                    && updatedDesc.DefaultSize.X > 1f
                    && updatedDesc.DefaultSize.Y > 1f
                    && (Math.Abs(Size.X - updatedDesc.DefaultSize.X) > 0.5f || Math.Abs(Size.Y - updatedDesc.DefaultSize.Y) > 0.5f))
                {
                    Size = updatedDesc.DefaultSize;
                }
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            ScriptedHudComponentRegistry.Changed -= onRegistryChanged;

            if (isDisposing && !IsLibraryPreview && !SkipProviderResetOnDispose && !string.IsNullOrWhiteSpace(ComponentId.Value))
                ScriptedHudComponentRegistry.NotifyReset(ComponentId.Value.Trim(), Target.Value, RulesetShortName.Value, LayoutFile.Value, LayoutSource.Value);

            base.Dispose(isDisposing);
        }
    }
}
