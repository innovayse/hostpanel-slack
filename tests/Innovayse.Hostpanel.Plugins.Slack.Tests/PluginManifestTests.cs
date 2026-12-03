using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Notifications;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Slack.Application;
using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests;

/// <summary>The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.</summary>
public sealed class PluginManifestTests
{
    /// <summary>Reads the manifest the way the SDK types describe it: camelCase names, enum names in any case.</summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Loads the manifest as written in the repository.</summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest Load()
    {
        return JsonSerializer.Deserialize<PluginManifest>(PluginFiles.ReadManifestText(), Options)!;
    }

    /// <summary>The manifest declares version 2, an App plugin, and the id the code reads its settings under.</summary>
    [Fact]
    public void Manifest_DeclaresAV2AppPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.App, manifest.Type);
        Assert.Equal(SlackNotificationPlugin.PluginId, manifest.Id);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The plugin declares the endpoints and notification channel capabilities and the admin test route, and implements
    /// the contracts behind them. It receives nothing from Slack, so no callback and no client route is declared.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheTestRouteOnly()
    {
        var manifest = Load();

        Assert.Equal(
            new[] { PluginCapabilities.Endpoints, PluginCapabilities.NotificationChannel },
            manifest.Capabilities.ToArray());
        Assert.True(typeof(IPluginEndpoints).IsAssignableFrom(typeof(SlackNotificationPlugin)));
        Assert.True(typeof(INotificationChannelPlugin).IsAssignableFrom(typeof(SlackNotificationPlugin)));
        Assert.True(typeof(IPluginStatus).IsAssignableFrom(typeof(SlackNotificationPlugin)));

        var admin = Assert.Single(manifest.Api.Admin);
        Assert.Equal(PluginRouteMethod.Post, admin.Method);
        Assert.Equal(SlackNotificationPlugin.TestRoute, admin.Path);

        Assert.Empty(manifest.Api.Callbacks);
        Assert.Empty(manifest.Api.Client);
        Assert.Empty(manifest.ExternalOrigins);
    }

    /// <summary>
    /// The plugin has one public constructor, the factory one the activator calls. It takes the plugin store, which is
    /// how the host's activator knows to pass the plugin-wide store.
    /// </summary>
    [Fact]
    public void Plugin_ExposesOnlyTheFactoryConstructorToTheActivator()
    {
        var constructor = Assert.Single(typeof(SlackNotificationPlugin).GetConstructors());

        Assert.DoesNotContain(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(TimeProvider));
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IHttpClientFactory));
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPluginStore));
    }

    /// <summary>The plugin compiles against the SDK major the host requires.</summary>
    [Fact]
    public void Plugin_IsBuiltAgainstSdkThree()
    {
        var sdk = typeof(SlackNotificationPlugin).Assembly.GetReferencedAssemblies().Single(name => name.Name == "Hostpanel.Sdk");

        Assert.Equal(3, sdk.Version!.Major);
    }

    /// <summary>The entry point names the plugin class.</summary>
    [Fact]
    public void Manifest_EntryPointIsThePlugin()
    {
        var type = typeof(SlackNotificationPlugin).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(SlackNotificationPlugin), type);
    }

    /// <summary>The manifest version equals the assembly version, so a release cannot ship a stale manifest.</summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(SlackNotificationPlugin).Assembly.GetName().Version!;

        Assert.Equal(Version.Parse(Load().Version), new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>
    /// The webhook address and the bot token are the two secret settings. Neither is required on its own: exactly one way
    /// to post is checked by the settings reader.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTypedSettings()
    {
        var settings = Load().GetSettings().ToDictionary(s => s.Key);

        Assert.Equal(PluginSettingType.Secret, settings[SlackConfigKeys.WebhookUrl].Type);
        Assert.Equal(PluginSettingType.Secret, settings[SlackConfigKeys.BotToken].Type);
        Assert.Equal(2, settings.Values.Count(s => s.Type == PluginSettingType.Secret));
        Assert.All(settings.Values, s => Assert.False(s.Required));
    }

    /// <summary>The template default in the manifest is the one the code falls back to.</summary>
    [Fact]
    public void Manifest_TemplateDefaultMatchesTheCode()
    {
        var settings = Load().GetSettings().ToDictionary(s => s.Key);

        Assert.Equal(MessageTemplate.Default, settings[SlackConfigKeys.MessageTemplate].Default);
    }

    /// <summary>The host chooses the events, so the manifest declares no per event switch and no admin address.</summary>
    [Fact]
    public void Manifest_DeclaresNoEventSwitchesAndNoAdminAddress()
    {
        var keys = Load().GetSettings().Select(s => s.Key).ToArray();

        Assert.DoesNotContain(keys, key => key.StartsWith("event_", StringComparison.Ordinal));
        Assert.DoesNotContain("admin_url", keys);
    }

    /// <summary>Every setting key the code reads is declared, and nothing is declared that the code ignores.</summary>
    [Fact]
    public void Manifest_DeclaresExactlyTheKeysTheCodeReads()
    {
        var declared = Load().GetSettings().Select(s => s.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var read = SlackConfigKeys.All.OrderBy(k => k, StringComparer.Ordinal).ToArray();

        Assert.Equal(read, declared);
    }

    /// <summary>English, Russian and Armenian define the same keys, none of them empty.</summary>
    [Fact]
    public void Manifest_DefinesTheSameTextKeysInEveryLanguage()
    {
        var locales = Load().Locales;

        Assert.Equal(new[] { "en", "hy", "ru" }, locales.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        foreach (var (name, texts) in locales)
        {
            Assert.Equal(
                locales["en"].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                texts.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
            Assert.All(texts.Values, text => Assert.False(string.IsNullOrWhiteSpace(text), $"A text of locale {name} is empty."));
        }
    }

    /// <summary>Every label and description of a setting is a text key that exists in the English locale.</summary>
    [Fact]
    public void Manifest_SettingTextsAreKeysOfTheEnglishLocale()
    {
        var manifest = Load();

        foreach (var setting in manifest.GetSettings())
        {
            Assert.Contains(setting.Label, manifest.Locales["en"].Keys);
            Assert.NotNull(setting.Description);
            Assert.Contains(setting.Description, manifest.Locales["en"].Keys);
        }
    }

    /// <summary>The icon the manifest names ships beside it and is a plain SVG with a role and a title.</summary>
    [Fact]
    public void Manifest_IconIsAPlainSvgInsideThePackage()
    {
        using var manifest = PluginFiles.ReadManifest();
        var icon = manifest.RootElement.GetProperty("icon").GetString();

        Assert.Equal("assets/icon.svg", icon);
        Assert.Matches("^#[0-9a-fA-F]{6}$", manifest.RootElement.GetProperty("color").GetString());

        // XDocument.Load refuses a DTD by default, so an entity cannot pull in anything external.
        var root = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, icon!)).Root
            ?? throw new InvalidOperationException("The icon has no root.");
        Assert.Equal("svg", root.Name.LocalName);
        Assert.Equal("http://www.w3.org/2000/svg", root.Name.NamespaceName);
        Assert.Equal("img", root.Attribute("role")?.Value);
        Assert.Equal("Slack", root.Elements().Single(element => element.Name.LocalName == "title").Value);

        string[] forbidden = ["script", "foreignObject", "iframe", "object", "embed", "image", "a", "animate", "set"];
        foreach (var element in root.DescendantsAndSelf())
        {
            Assert.DoesNotContain(element.Name.LocalName, forbidden);
            foreach (var attribute in element.Attributes().Where(a => a.Name.LocalName != "xmlns"))
            {
                Assert.False(
                    attribute.Name.LocalName.StartsWith("on", StringComparison.OrdinalIgnoreCase),
                    $"Event handler {attribute.Name.LocalName} is not allowed.");
                Assert.DoesNotContain("javascript:", attribute.Value, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("http", attribute.Value, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
