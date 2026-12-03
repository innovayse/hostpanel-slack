using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Notifications;
using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Application;

/// <summary>
/// Delivering a message of the host through the plugin's <see cref="INotificationChannelPlugin"/> contract, against the
/// stub Slack server: what is posted, what the host is answered, and that a redelivery never posts a duplicate.
/// </summary>
public sealed class SlackDeliverTests
{
    /// <summary>The text of the sample staff message, as the host would write it.</summary>
    private const string PaidText = "Invoice INV-1042 was paid.";

    /// <summary>Builds a staff message about invoice INV-1042 with a link into the admin panel.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="text">The text.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The message.</returns>
    private static NotificationMessage Staff(
        string eventId = "evt-1", string text = PaidText, string kind = NotificationEventKinds.InvoicePaid)
    {
        return NotificationMessage.Create(
            eventId, kind, NotificationAudience.Staff, "en", text, "INV-1042", new Uri(SlackSamples.InvoiceAdminUrl), null, null, DateTimeOffset.UnixEpoch);
    }

    /// <summary>Reads a string member of the JSON body of a request the plugin sent.</summary>
    /// <param name="request">The recorded request.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The value, or <see langword="null"/> when the member is missing.</returns>
    private static string? Member(RecordedRequest request, string name)
    {
        using var document = JsonDocument.Parse(request.Body);
        return document.RootElement.TryGetProperty(name, out var value) ? value.ToString() : null;
    }

    /// <summary>A staff message is posted once to the webhook with the host's text and the admin link, and is delivered.</summary>
    [Fact]
    public async Task Deliver_Webhook_PostsTheTextAndTheLinkAndIsDelivered()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, SlackSamples.WebhookOk);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        Assert.True(result.IsWellFormed());
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal("hooks.slack.com", request.Host);
        Assert.StartsWith("application/json", request.Headers["Content-Type"], StringComparison.Ordinal);
        Assert.Equal(PaidText + " <" + SlackSamples.InvoiceAdminUrl + ">", Member(request, "text"));
        Assert.Null(Member(request, "channel"));
        Assert.Equal("False", Member(request, "unfurl_links"));
    }

    /// <summary>With a bot token, the message goes to <c>chat.postMessage</c> with a bearer token and the channel id.</summary>
    [Fact]
    public async Task Deliver_BotToken_PostsToTheChannelWithABearerToken()
    {
        var harness = new PluginHarness().WithBot();
        harness.Server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.OK, SlackSamples.PostMessageOk);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal("slack.com", request.Host);
        Assert.Equal("Bearer " + SlackSamples.BotToken, request.Headers["Authorization"]);
        Assert.Equal(SlackSamples.ChannelId, Member(request, "channel"));
        Assert.Equal(PaidText + " <" + SlackSamples.InvoiceAdminUrl + ">", Member(request, "text"));
    }

    /// <summary>The operator's template can use the record number, and an unknown kind is posted from the host's text.</summary>
    [Fact]
    public async Task Deliver_TemplateWithNumber_AndUnknownKind_PostsFromTheText()
    {
        var harness = new PluginHarness().With("message_template", "*Paid* {number}: {text}");
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, SlackSamples.WebhookOk);

        await harness.Plugin().DeliverAsync(Staff(kind: "billing.something_new"), CancellationToken.None);

        Assert.Equal("*Paid* INV-1042: " + PaidText, Member(Assert.Single(harness.Server.Requests), "text"));
    }

    /// <summary>The host's text is escaped, so it can never notify a whole channel or disguise a link.</summary>
    [Fact]
    public async Task Deliver_TextWithSlackControls_IsEscaped()
    {
        var harness = new PluginHarness().With("message_template", "{text}");
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, SlackSamples.WebhookOk);

        await harness.Plugin().DeliverAsync(Staff(text: "<!channel> & <https://evil.example|bank>"), CancellationToken.None);

        Assert.Equal(
            "&lt;!channel&gt; &amp; &lt;https://evil.example|bank&gt;", Member(Assert.Single(harness.Server.Requests), "text"));
    }

    /// <summary>A redelivery of the same event id after a success posts nothing and is delivered.</summary>
    [Fact]
    public async Task Deliver_SameEventTwice_PostsOnce()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, SlackSamples.WebhookOk);
        var plugin = harness.Plugin();

        await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var again = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, again.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, SlackSamples.WebhookPath));
    }

    /// <summary>A 429 with a short <c>Retry-After</c> is waited out and the message is posted once.</summary>
    [Fact]
    public async Task Deliver_ShortRateLimit_BacksOffAndPostsOnce()
    {
        var harness = new PluginHarness().WithBot();
        harness.Server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.TooManyRequests, SlackSamples.RateLimited, retryAfterSeconds: 1);
        harness.Server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.OK, SlackSamples.PostMessageOk);
        var plugin = harness.Plugin();

        var result = await harness.RunAsync(() => plugin.DeliverAsync(Staff(), CancellationToken.None));

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        Assert.Equal(2, harness.Server.Count(HttpMethod.Post, SlackSamples.PostMessagePath));
    }

    /// <summary>A long rate limit is not waited out: the host is answered a retry with Slack's wait.</summary>
    [Fact]
    public async Task Deliver_LongRateLimit_AnswersARetryWithTheWait()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.TooManyRequests, string.Empty, retryAfterSeconds: 30);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, result.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(30), result.RetryAfter);
        Assert.Equal(FailureReasons.RateLimited, result.Reason);
        Assert.True(result.IsWellFormed());
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, SlackSamples.WebhookPath));
    }

    /// <summary>A retry after a rate limit posts the message, once, on the next delivery.</summary>
    [Fact]
    public async Task Deliver_RetryAfterRateLimit_PostsOnceOnTheNextDelivery()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.TooManyRequests, string.Empty, retryAfterSeconds: 30);
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.OK, SlackSamples.WebhookOk);
        var plugin = harness.Plugin();

        var first = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var second = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var third = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, first.Outcome);
        Assert.Equal(NotificationDeliveryOutcome.Delivered, second.Outcome);
        Assert.Equal(NotificationDeliveryOutcome.Delivered, third.Outcome);
        Assert.Equal(2, harness.Server.Count(HttpMethod.Post, SlackSamples.WebhookPath));
    }

    /// <summary>A webhook refusal fails the message with Slack's code and is never posted again.</summary>
    [Fact]
    public async Task Deliver_WebhookRefused_FailsWithTheCodeAndIsNotRetried()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.NotFound, SlackSamples.WebhookChannelNotFound);
        var plugin = harness.Plugin();

        var result = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var again = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal("slack_channel_not_found", result.Reason);
        Assert.Equal(NotificationDeliveryOutcome.Failed, again.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, SlackSamples.WebhookPath));
    }

    /// <summary>A Web API error answered with HTTP 200 fails the message with Slack's code.</summary>
    [Fact]
    public async Task Deliver_WebApiError_FailsWithTheCode()
    {
        var harness = new PluginHarness().WithBot();
        harness.Server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.OK, SlackSamples.ChannelNotFound);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal("slack_channel_not_found", result.Reason);
    }

    /// <summary>A 500 leaves the outcome unknown: the message fails and is never posted again.</summary>
    [Fact]
    public async Task Deliver_ServerError_FailsAsUnknownAndIsNotRetried()
    {
        var harness = new PluginHarness();
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.InternalServerError, SlackSamples.WebhookRollupError);
        var plugin = harness.Plugin();

        var result = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal(FailureReasons.OutcomeUnknown, result.Reason);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, SlackSamples.WebhookPath));
    }

    /// <summary>A dropped connection leaves the outcome unknown, so a redelivery never posts a duplicate.</summary>
    [Fact]
    public async Task Deliver_DroppedConnection_IsNeverPostedTwice()
    {
        var harness = new PluginHarness();
        harness.Server.Drop(HttpMethod.Post, SlackSamples.WebhookPath);
        var plugin = harness.Plugin();

        var result = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var again = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal(FailureReasons.OutcomeUnknown, result.Reason);
        Assert.Equal(NotificationDeliveryOutcome.Failed, again.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, SlackSamples.WebhookPath));
    }

    /// <summary>A client message is skipped: a Slack channel is a staff channel.</summary>
    [Fact]
    public async Task Deliver_ClientMessage_IsSkippedWithoutACall()
    {
        var harness = new PluginHarness();
        var message = NotificationMessage.Create(
            "evt-client-1", NotificationEventKinds.InvoicePaid, NotificationAudience.Client, "en", "Your invoice was paid.", "INV-1042", null, null, null, DateTimeOffset.UnixEpoch);

        var result = await harness.Plugin().DeliverAsync(message, CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Skipped, result.Outcome);
        Assert.Equal(DeliveryPlan.AudienceNotSupported, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>An unconfigured plugin answers a retry and calls nothing.</summary>
    [Fact]
    public async Task Deliver_NotConfigured_AnswersARetry()
    {
        var harness = new PluginHarness().With("webhook_url", null);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, result.Outcome);
        Assert.Equal(FailureReasons.NotConfigured, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A template holding the webhook address, its secret or the token posts none of them, and no log line holds a
    /// secret, the message text or Slack's answer.
    /// </summary>
    [Fact]
    public async Task Deliver_SecretsInTheTemplate_AreNeverPostedOrLogged()
    {
        var harness = new PluginHarness().With("message_template", "{text} " + SlackSamples.WebhookUrl + " " + SlackSamples.WebhookSecret);
        harness.Server.ReplyText(HttpMethod.Post, SlackSamples.WebhookPath, HttpStatusCode.NotFound, SlackSamples.WebhookNoService);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        var posted = Member(Assert.Single(harness.Server.Requests), "text");
        Assert.DoesNotContain(SlackSamples.WebhookSecret, posted, StringComparison.Ordinal);
        Assert.Contains(MessageSafety.Redacted, posted, StringComparison.Ordinal);
        Assert.DoesNotContain(SlackSamples.WebhookSecret, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(PaidText, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(SlackSamples.WebhookSecret, result.Reason ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>The bot token is never posted or logged, even when the operator writes it into the template.</summary>
    [Fact]
    public async Task Deliver_BotTokenInTheTemplate_IsNeverPostedOrLogged()
    {
        var harness = new PluginHarness().WithBot().With("message_template", "{text} " + SlackSamples.BotToken);
        harness.Server.Reply(HttpMethod.Post, SlackSamples.PostMessagePath, HttpStatusCode.OK, SlackSamples.PostMessageOk);

        await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.DoesNotContain(SlackSamples.BotToken, Member(Assert.Single(harness.Server.Requests), "text"), StringComparison.Ordinal);
        Assert.DoesNotContain(SlackSamples.BotToken, harness.Logger.AllText, StringComparison.Ordinal);
    }
}
