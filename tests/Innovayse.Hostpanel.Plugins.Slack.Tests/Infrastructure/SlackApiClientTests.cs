using System.Net;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Infrastructure;

/// <summary>The API client: what a failure reveals and how Slack's answers are read.</summary>
public sealed class SlackApiClientTests
{
    /// <summary>Builds a client on the stub server.</summary>
    /// <param name="server">The stub server.</param>
    /// <param name="options">The options.</param>
    /// <returns>The client.</returns>
    private static SlackApiClient Client(StubHttpServer server, SlackClientOptions options)
    {
        var time = new FakeTimeProvider();
        return new SlackApiClient(new HttpClient(server), new PluginHttp(time), options, time);
    }

    /// <summary>A webhook that answers 200 with something other than <c>ok</c> is unreadable, not a success.</summary>
    [Fact]
    public async Task PostMessage_WebhookUnexpectedBody_IsUnreadable()
    {
        var server = new StubHttpServer();
        server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, "<html>login</html>");

        var failure = await Assert.ThrowsAsync<SlackApiException>(
            () => Client(server, SlackClientOptions.ForWebhook(new Uri(SlackSamples.WebhookUrl))).PostMessageAsync("hi", CancellationToken.None));

        Assert.Equal(SlackFailureKind.UnreadableAnswer, failure.Kind);
        Assert.DoesNotContain("login", failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(SlackSamples.WebhookSecret, failure.Message, StringComparison.Ordinal);
    }

    /// <summary>A rate limited Web API call carries Slack's wait and holds no token.</summary>
    [Fact]
    public async Task PostMessage_RateLimited_CarriesTheWait()
    {
        var server = new StubHttpServer();
        server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.TooManyRequests, SlackSamples.RateLimited, retryAfterSeconds: 30);

        var failure = await Assert.ThrowsAsync<SlackApiException>(
            () => Client(server, SlackClientOptions.ForBot(SlackSamples.BotToken, SlackSamples.ChannelId)).PostMessageAsync("hi", CancellationToken.None));

        Assert.Equal(SlackFailureKind.RateLimited, failure.Kind);
        Assert.Equal(TimeSpan.FromSeconds(30), failure.RetryAfter);
        Assert.Equal("ratelimited", failure.ErrorCode);
        Assert.DoesNotContain(SlackSamples.BotToken, failure.Message, StringComparison.Ordinal);
    }

    /// <summary>A webhook client never calls the Web API to check credentials.</summary>
    [Fact]
    public async Task CheckCredentials_Webhook_CallsNothing()
    {
        var server = new StubHttpServer();

        var checkedToken = await Client(server, SlackClientOptions.ForWebhook(new Uri(SlackSamples.WebhookUrl))).CheckCredentialsAsync(CancellationToken.None);

        Assert.False(checkedToken);
        Assert.Empty(server.Requests);
    }
}
