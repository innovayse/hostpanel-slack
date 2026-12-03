using System.Security.Cryptography;
using System.Text;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// Where the messages go: an incoming webhook, or a channel the bot posts to. A class and not a record, so no generated
/// <c>ToString</c> can ever print the webhook address.
/// </summary>
public sealed class SlackDestination
{
    /// <summary>Initializes a new instance of the <see cref="SlackDestination"/> class.</summary>
    /// <param name="mode">How the plugin posts.</param>
    /// <param name="identity">A stable text that names the destination, never logged.</param>
    private SlackDestination(SlackPostingMode mode, string identity)
    {
        Mode = mode;
        Identity = identity;
    }

    /// <summary>Gets how the plugin posts.</summary>
    public SlackPostingMode Mode { get; }

    /// <summary>
    /// Gets a stable text that names the destination, the part of the idempotency key that is not the event id. For a
    /// webhook it is a hash of the address, so the address itself is never kept in memory twice or written to the store.
    /// </summary>
    public string Identity { get; }

    /// <summary>Builds the destination of an incoming webhook.</summary>
    /// <param name="webhookUrl">The webhook address, already checked by <see cref="SlackWebhookUrls.IsValid"/>.</param>
    /// <returns>The destination.</returns>
    public static SlackDestination Webhook(Uri webhookUrl)
    {
        ArgumentNullException.ThrowIfNull(webhookUrl);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(webhookUrl.AbsoluteUri))).ToLowerInvariant();
        return new SlackDestination(SlackPostingMode.IncomingWebhook, "webhook:" + hash);
    }

    /// <summary>Builds the destination of a channel the bot posts to.</summary>
    /// <param name="channelId">The channel id, already checked by <see cref="SlackIds.IsChannelId"/>.</param>
    /// <returns>The destination.</returns>
    public static SlackDestination Channel(string channelId)
    {
        ArgumentException.ThrowIfNullOrEmpty(channelId);
        return new SlackDestination(SlackPostingMode.BotToken, "channel:" + channelId);
    }
}
