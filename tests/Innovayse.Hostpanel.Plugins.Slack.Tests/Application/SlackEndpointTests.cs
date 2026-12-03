using System.Net;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Application;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Application;

/// <summary>The admin's test route, which posts a real test message.</summary>
public sealed class SlackEndpointTests
{
    /// <summary>Builds a call.</summary>
    /// <param name="harness">The harness whose store the call carries.</param>
    /// <param name="area">The panel.</param>
    /// <param name="route">The route.</param>
    /// <returns>The call.</returns>
    private static PluginCall Call(PluginHarness harness, PluginArea area, string route)
    {
        return new PluginCall
        {
            Area = area,
            Method = PluginRouteMethod.Post,
            Route = route,
            Language = "en",
            Caller = new PluginCaller { UserRef = "admin" },
            Host = new PlainHostApi(),
            Store = harness.Store,
            Headers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
            Body = ReadOnlyMemory<byte>.Empty,
            ContentType = "application/json",
        };
    }

    /// <summary>Reads the text a problem reply shows.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The code and the detail.</returns>
    private static string TextOf(PluginReply reply)
    {
        return reply.Code + " " + reply.Detail;
    }

    /// <summary>The test route posts the fixed test message to the webhook.</summary>
    [Fact]
    public async Task Test_Webhook_PostsTheTestMessage()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, SlackSamples.WebhookOk);

        var reply = await harness.Plugin().HandleAsync(Call(harness, PluginArea.Admin, SlackNotificationPlugin.TestRoute), CancellationToken.None);

        Assert.Equal((int)HttpStatusCode.OK, reply.Status);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Contains(SlackNotifier.TestMessage, request.Body, StringComparison.Ordinal);
    }

    /// <summary>A refused test answers 502 with Slack's code and no secret.</summary>
    [Fact]
    public async Task Test_Refused_Answers502WithoutASecret()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.NotFound, SlackSamples.WebhookNoService);

        var reply = await harness.Plugin().HandleAsync(Call(harness, PluginArea.Admin, SlackNotificationPlugin.TestRoute), CancellationToken.None);

        Assert.Equal((int)HttpStatusCode.BadGateway, reply.Status);
        Assert.Equal("slack_refused", reply.Code);
        Assert.Contains("no_service", TextOf(reply), StringComparison.Ordinal);
        Assert.DoesNotContain(SlackSamples.WebhookSecret, TextOf(reply), StringComparison.Ordinal);
    }

    /// <summary>A rate limited test answers 503.</summary>
    [Fact]
    public async Task Test_RateLimited_Answers503()
    {
        var harness = new PluginHarness().WithBot();
        harness.Server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.TooManyRequests, SlackSamples.RateLimited, retryAfterSeconds: 60);

        var reply = await harness.Plugin().HandleAsync(Call(harness, PluginArea.Admin, SlackNotificationPlugin.TestRoute), CancellationToken.None);

        Assert.Equal((int)HttpStatusCode.ServiceUnavailable, reply.Status);
    }

    /// <summary>An unconfigured plugin answers 409 and calls nothing.</summary>
    [Fact]
    public async Task Test_NotConfigured_Answers409()
    {
        var harness = new PluginHarness().With("webhook_url", null);

        var reply = await harness.Plugin().HandleAsync(Call(harness, PluginArea.Admin, SlackNotificationPlugin.TestRoute), CancellationToken.None);

        Assert.Equal((int)HttpStatusCode.Conflict, reply.Status);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Any other route, or the test route outside the admin panel, is not found.</summary>
    [Fact]
    public async Task Handle_UnknownRoute_Answers404()
    {
        var harness = new PluginHarness();

        var client = await harness.Plugin().HandleAsync(Call(harness, PluginArea.Client, SlackNotificationPlugin.TestRoute), CancellationToken.None);
        var other = await harness.Plugin().HandleAsync(Call(harness, PluginArea.Admin, "/other"), CancellationToken.None);

        Assert.Equal((int)HttpStatusCode.NotFound, client.Status);
        Assert.Equal((int)HttpStatusCode.NotFound, other.Status);
        Assert.Empty(harness.Server.Requests);
    }
}
