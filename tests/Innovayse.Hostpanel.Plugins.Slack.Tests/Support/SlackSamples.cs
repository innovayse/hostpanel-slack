namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

/// <summary>
/// Synthetic credentials and the answers of Slack's documentation: the plain text answers of an incoming webhook
/// ("Sending messages using incoming webhooks", "Handling errors"), and the <c>chat.postMessage</c> and <c>auth.test</c>
/// answers of the Web API reference, with the placeholder identifiers of the documentation. No value here belongs to a
/// real workspace.
/// </summary>
internal static class SlackSamples
{
    /// <summary>The path of the synthetic incoming webhook; its last segment is the secret.</summary>
    public const string WebhookPath = "/services/T00000000/B00000000/XXXXXXXXsecretWEBHOOKpart1";

    /// <summary>The secret segment of the synthetic webhook.</summary>
    public const string WebhookSecret = "XXXXXXXXsecretWEBHOOKpart1";

    /// <summary>The synthetic incoming webhook address.</summary>
    public const string WebhookUrl = "https://hooks.slack.com" + WebhookPath;

    /// <summary>A synthetic bot token, long enough to be looked for in every message and log.</summary>
    public const string BotToken = "xoxb-0000000000-0000000000000-syntheticBOTtokenFORtests";

    /// <summary>The channel id of the documentation samples.</summary>
    public const string ChannelId = "C123ABC456";

    /// <summary>The path of <c>chat.postMessage</c>.</summary>
    public const string PostMessagePath = "/api/chat.postMessage";

    /// <summary>The path of <c>auth.test</c>.</summary>
    public const string AuthTestPath = "/api/auth.test";

    /// <summary>The admin panel address of the invoice the sample messages are about.</summary>
    public const string InvoiceAdminUrl = "https://panel.example.com/admin/invoices/1042";

    /// <summary>The answer of an incoming webhook that posted the message.</summary>
    public const string WebhookOk = "ok";

    /// <summary>The 404 answer of an incoming webhook whose app or hook was removed.</summary>
    public const string WebhookNoService = "no_service";

    /// <summary>The 404 answer of an incoming webhook whose channel no longer exists.</summary>
    public const string WebhookChannelNotFound = "channel_not_found";

    /// <summary>The 500 answer of an incoming webhook, <c>rollup_error</c>, Slack's own fault.</summary>
    public const string WebhookRollupError = "rollup_error";

    /// <summary>The answer of <c>chat.postMessage</c> that posted the message, as in the method's reference.</summary>
    public const string PostMessageOk = """
        {
          "ok": true,
          "channel": "C123ABC456",
          "ts": "1503435956.000247",
          "message": {
            "text": "Here's a message for you",
            "username": "ecto1",
            "bot_id": "B123ABC456",
            "attachments": [
              {
                "text": "This is an attachment",
                "id": 1,
                "fallback": "This is an attachment's fallback"
              }
            ],
            "type": "message",
            "subtype": "bot_message",
            "ts": "1503435956.000247"
          }
        }
        """;

    /// <summary>The error answer of <c>chat.postMessage</c> for a channel that does not exist.</summary>
    public const string ChannelNotFound = """
        {
          "ok": false,
          "error": "channel_not_found"
        }
        """;

    /// <summary>The answer of a Web API call that was rate limited (sent with HTTP 429 and <c>Retry-After</c>).</summary>
    public const string RateLimited = """
        {
          "ok": false,
          "error": "ratelimited"
        }
        """;

    /// <summary>The answer of <c>auth.test</c> for a valid token, as in the method's reference.</summary>
    public const string AuthTestOk = """
        {
          "ok": true,
          "url": "https://subarachnoid.slack.com/",
          "team": "Subarachnoid Workspace",
          "user": "grace",
          "team_id": "T12345678",
          "user_id": "W12345678"
        }
        """;

    /// <summary>The answer of <c>auth.test</c> for an invalid token.</summary>
    public const string InvalidAuth = """
        {
          "ok": false,
          "error": "invalid_auth"
        }
        """;
}
