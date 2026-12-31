// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Testing;
using osu.Game.EzOsuGame.ScriptedSkin;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public partial class ScriptedHudComponentHostTest : TestScene
    {
        private sealed class FakeScriptedHudProvider : IScriptedHudProvider
        {
            public readonly Dictionary<string, ScriptedHudComponentTransform> Applied = new Dictionary<string, ScriptedHudComponentTransform>(StringComparer.OrdinalIgnoreCase);
            public readonly List<string> ResetIds = new List<string>();
            public readonly Dictionary<string, IReadOnlyList<ScriptedHudPropertyDescriptor>> Properties = new Dictionary<string, IReadOnlyList<ScriptedHudPropertyDescriptor>>(StringComparer.OrdinalIgnoreCase);
            private readonly IReadOnlyList<ScriptedHudComponentDescriptor> descriptors;

            public FakeScriptedHudProvider(params ScriptedHudComponentDescriptor[] descriptors)
            {
                this.descriptors = descriptors;
            }

            public IReadOnlyList<ScriptedHudComponentDescriptor> GetEditableHudComponents() => descriptors;

            public void ApplyHudHostTransform(string componentId, ScriptedHudComponentTransform transform)
                => Applied[componentId] = transform;

            public void ResetHudHostTransform(string componentId)
                => ResetIds.Add(componentId);

            public IReadOnlyList<ScriptedHudPropertyDescriptor> GetHudComponentProperties(string componentId)
                => Properties.TryGetValue(componentId, out var properties) ? properties : Array.Empty<ScriptedHudPropertyDescriptor>();
        }

        [TearDown]
        public void TearDown()
        {
            ScriptedHudComponentRegistry.Clear();
        }

        [Test]
        public void TestScriptedHudComponentDiscoveryPlacementAndJsonRoundTrip()
        {
            var descriptor = new ScriptedHudComponentDescriptor(
                "mascot",
                "Mascot & QPro",
                new Vector2(0, 78),
                new Vector2(546, 869),
                GlobalSkinnableContainers.SongSelect);

            var providerA = new FakeScriptedHudProvider(descriptor);
            ScriptedHudComponentRegistry.Register(providerA);

            var discovered = ScriptedHudComponentRegistry.GetDescriptors(GlobalSkinnableContainers.SongSelect);
            Assert.That(discovered, Has.Count.EqualTo(1));
            Assert.That(discovered[0].Id, Is.EqualTo("mascot"));
            Assert.That(discovered[0].DisplayName, Is.EqualTo("Mascot & QPro"));

            // Place host proxy and edit position / scale / rotation / origin / alpha / visibility / custom props.
            var original = new ScriptedHudComponentHost(descriptor)
            {
                Position = new Vector2(120, 95),
                Scale = new Vector2(1.25f, 1.25f),
                Rotation = 12.5f,
                Origin = Anchor.BottomCentre,
            };
            original.HudAlpha.Value = 0.65f;
            original.HudVisible.Value = false;
            original.CustomPropsJson.Value = "{\"mascot\":\"miku\"}";

            Assert.That(original.CanBePlaced(new ISerialisableDrawable[] { new ScriptedHudComponentHost(descriptor) }), Is.False);
            Assert.That(original.CanBePlaced(new ISerialisableDrawable[] { new ScriptedHudComponentHost(descriptor with { Id = "radar" }) }), Is.True);

            // Serialise via the exact same SerialisedDrawableInfo pipeline as EzConfigLayoutStore.
            var info = original.CreateSerialisedInfo();
            string json = JsonConvert.SerializeObject(info, Formatting.Indented);
            Assert.That(json, Does.Contain(nameof(ScriptedHudComponentHost)));
            Assert.That(json, Does.Not.Contain("Submission#"));

            // Simulate full game restart: clear registry & register a brand-new provider instance.
            ScriptedHudComponentRegistry.Clear();
            var providerB = new FakeScriptedHudProvider(descriptor);
            ScriptedHudComponentRegistry.Register(providerB);

            var restoredInfo = JsonConvert.DeserializeObject<SerialisedDrawableInfo>(json)!;
            Assert.That(restoredInfo.Type, Is.EqualTo(typeof(ScriptedHudComponentHost)));

            var restored = (ScriptedHudComponentHost)restoredInfo.CreateInstance();
            Assert.That(restored.ComponentId.Value, Is.EqualTo("mascot"));
            Assert.That(restored.DisplayName.Value, Is.EqualTo("Mascot & QPro"));
            Assert.That(restored.Position, Is.EqualTo(new Vector2(120, 95)));
            Assert.That(restored.Scale, Is.EqualTo(new Vector2(1.25f, 1.25f)));
            Assert.That(restored.Rotation, Is.EqualTo(12.5f));
            Assert.That(restored.Origin, Is.EqualTo(Anchor.BottomCentre));
            Assert.That(restored.HudAlpha.Value, Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(restored.HudVisible.Value, Is.False);
            Assert.That(restored.CustomPropsJson.Value, Is.EqualTo("{\"mascot\":\"miku\"}"));

            restored.ApplyToProvider(providerB);
            Assert.That(providerB.Applied.TryGetValue("mascot", out var applied), Is.True);
            Assert.That(applied.Position, Is.EqualTo(new Vector2(120, 95)));
            Assert.That(applied.Scale, Is.EqualTo(new Vector2(1.25f, 1.25f)));
            Assert.That(applied.Rotation, Is.EqualTo(12.5f));
            Assert.That(applied.Origin, Is.EqualTo(Anchor.BottomCentre));
            Assert.That(applied.Alpha, Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(applied.Visible, Is.False);
            Assert.That(applied.CustomPropsJson, Is.EqualTo("{\"mascot\":\"miku\"}"));

            original.Dispose();
            restored.Dispose();
        }

        [Test]
        public void TestRuntimeSettingsExposeProviderPropertiesAndPersistToJson()
        {
            var descriptor = new ScriptedHudComponentDescriptor(
                "mascot",
                "Mascot & QPro",
                new Vector2(0, 78),
                new Vector2(546, 869),
                GlobalSkinnableContainers.SongSelect);

            var provider = new FakeScriptedHudProvider(descriptor);
            provider.Properties["mascot"] = new[]
            {
                new ScriptedHudPropertyDescriptor("character", "Character", "Choose a character", "01", new[] { "01", "02", "Off" }),
            };
            ScriptedHudComponentRegistry.Register(provider);

            var host = new ScriptedHudComponentHost(descriptor);
            var settings = host.GetRuntimeSettings().ToArray();

            Assert.That(settings, Has.Length.EqualTo(1));
            Assert.That(settings[0].Label.ToString(), Is.EqualTo("Character"));
            Assert.That(settings[0].Options, Is.EqualTo(new[] { "01", "02", "Off" }));

            settings[0].Current.Value = "Off";

            Assert.That(host.CustomPropsJson.Value, Does.Contain("\"character\":\"Off\""));
            Assert.That(provider.Applied.TryGetValue("mascot", out var applied), Is.True);
            Assert.That(applied.CustomPropsJson, Does.Contain("\"character\":\"Off\""));

            host.Dispose();
        }

        [Test]
        public void TestRuntimeSettingsFallBackToRawJsonWithoutProviderProperties()
        {
            var descriptor = new ScriptedHudComponentDescriptor(
                "custom",
                "Custom",
                Vector2.Zero,
                new Vector2(120, 48),
                GlobalSkinnableContainers.SongSelect);

            var host = new ScriptedHudComponentHost(descriptor);
            var settings = host.GetRuntimeSettings().ToArray();

            Assert.That(settings, Has.Length.EqualTo(1));
            Assert.That(settings[0].Current, Is.SameAs(host.CustomPropsJson));
            Assert.That(settings[0].Options, Is.Null);

            host.Dispose();
        }
    }
}
