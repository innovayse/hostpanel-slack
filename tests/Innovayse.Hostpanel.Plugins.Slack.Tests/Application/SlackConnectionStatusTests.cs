using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Application;

/// <summary>The admin's Test Connection button: it checks the credentials and never posts a message.</summary>
public sealed class SlackConnectionStatusTests
{
    /// <summary>A bot token Slack accepts is healthy, checked with <c>auth.test</c>.</summary>
    [Fact]
    public async Task Status_ValidBotToken_IsHealthy()
    {
        var harness = new PluginHarness().WithBot();
        harness.Server.Reply(HttpMethod.Post, SlackSamples.AuthTestPath, HttpStatusCode.OK, SlackSamples.AuthTestOk);

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal(SlackSamples.AuthTestPath, request.Path);
        Assert.Equal("Bearer " + SlackSamples.BotToken, request.Headers["Authorization"]);
    }

    /// <summary>A refused bot token is unavailable, and the detail holds no token.</summary>
    [Fact]
    public async Task Status_InvalidBotToken_IsUnavailable()
    {
        var harness = new PluginHarness().WithBot();
        harness.Server.Reply(HttpMethod.Post, SlackSamples.AuthTestPath, HttpStatusCode.OK, SlackSamples.InvalidAuth);

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.DoesNotContain(SlackSamples.BotToken, report.Detail ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>An incoming webhook cannot be checked without posting, so nothing is called.</summary>
    [Fact]
    public async Task Status_Webhook_CallsNothing()
    {
        var harness = new PluginHarness();

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        Assert.Empty(harness.Server.Requests);
        Assert.DoesNotContain(SlackSamples.WebhookSecret, report.Detail ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A webhook address on another host is unavailable, and its value is not shown.</summary>
    [Fact]
    public async Task Status_ForeignWebhookHost_IsUnavailable()
    {
        var harness = new PluginHarness().With("webhook_url", "https://hooks.example.com" + SlackSamples.WebhookPath);

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.DoesNotContain(SlackSamples.WebhookSecret, report.Detail ?? string.Empty, StringComparison.Ordinal);
        Assert.Empty(harness.Server.Requests);
    }
}
