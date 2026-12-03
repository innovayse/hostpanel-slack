using System.Net;
using Hostpanel.Sdk.Plugins.Endpoints;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Slack.Application;

/// <summary>
/// The admin's connection test: posts one real test message to the configured destination. The answer names the posting
/// mode and, for a bot, the message timestamp; it never holds the webhook address, the token or a Slack response body.
/// </summary>
public sealed class SlackTestMessageEndpoint
{
    /// <summary>Posts the message.</summary>
    private readonly SlackNotifier _notifier;

    /// <summary>How the plugin posts.</summary>
    private readonly SlackPostingMode _mode;

    /// <summary>Initializes a new instance of the <see cref="SlackTestMessageEndpoint"/> class.</summary>
    /// <param name="notifier">Posts the message.</param>
    /// <param name="mode">How the plugin posts.</param>
    public SlackTestMessageEndpoint(SlackNotifier notifier, SlackPostingMode mode)
    {
        ArgumentNullException.ThrowIfNull(notifier);
        _notifier = notifier;
        _mode = mode;
    }

    /// <summary>Handles one test request; the body is ignored.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A JSON reply when Slack accepted the message; otherwise a problem: <c>slack_busy</c> (503) or <c>slack_refused</c> (502).
    /// </returns>
    public async Task<PluginReply> HandleAsync(CancellationToken ct)
    {
        try
        {
            var sent = await _notifier.SendTestAsync(ct);
            var mode = _mode == SlackPostingMode.BotToken ? "bot" : "webhook";
            return PluginReply.Json(new { sent = true, mode, ts = sent.Timestamp });
        }
        catch (SlackApiException ex) when (ex.Kind is SlackFailureKind.RateLimited or SlackFailureKind.Unavailable)
        {
            return PluginReply.Problem((int)HttpStatusCode.ServiceUnavailable, "slack_busy", ex.Message);
        }
        catch (SlackApiException ex)
        {
            return PluginReply.Problem((int)HttpStatusCode.BadGateway, "slack_refused", ex.Message);
        }
    }
}
