using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;

/// <summary>
/// How the plugin reaches Slack: an incoming webhook address, or a bot token and a channel id. A class and not a record,
/// so no generated <c>ToString</c> can ever print the webhook address or the token.
/// </summary>
public sealed class SlackClientOptions
{
    /// <summary>Initializes a new instance of the <see cref="SlackClientOptions"/> class.</summary>
    /// <param name="webhookUrl">The incoming webhook address, or <see langword="null"/> in bot token mode.</param>
    /// <param name="botToken">The bot token, or <see langword="null"/> in webhook mode.</param>
    /// <param name="channelId">The channel id, or <see langword="null"/> in webhook mode.</param>
    /// <param name="destination">The destination these credentials post to.</param>
    private SlackClientOptions(Uri? webhookUrl, string? botToken, string? channelId, SlackDestination destination)
    {
        WebhookUrl = webhookUrl;
        BotToken = botToken;
        ChannelId = channelId;
        Destination = destination;
    }

    /// <summary>Gets the incoming webhook address, or <see langword="null"/> in bot token mode. Never logged, never returned.</summary>
    public Uri? WebhookUrl { get; }

    /// <summary>Gets the bot token, or <see langword="null"/> in webhook mode. Never logged, never returned.</summary>
    public string? BotToken { get; }

    /// <summary>Gets the channel id, or <see langword="null"/> in webhook mode.</summary>
    public string? ChannelId { get; }

    /// <summary>Gets the destination these credentials post to.</summary>
    public SlackDestination Destination { get; }

    /// <summary>Gets how the plugin posts.</summary>
    public SlackPostingMode Mode => Destination.Mode;

    /// <summary>Gets the values that must never appear in a message: the webhook address, its secret segment and the token.</summary>
    public IReadOnlyList<string?> Secrets =>
        [WebhookUrl?.AbsoluteUri, WebhookUrl is null ? null : SlackWebhookUrls.SecretOf(WebhookUrl), BotToken];

    /// <summary>Builds the options of an incoming webhook.</summary>
    /// <param name="webhookUrl">The address, already checked by <see cref="SlackWebhookUrls.IsValid"/>.</param>
    /// <returns>The options.</returns>
    public static SlackClientOptions ForWebhook(Uri webhookUrl)
    {
        return new SlackClientOptions(webhookUrl, null, null, SlackDestination.Webhook(webhookUrl));
    }

    /// <summary>Builds the options of a bot token.</summary>
    /// <param name="botToken">The token, already checked by <see cref="SlackIds.IsBotToken"/>.</param>
    /// <param name="channelId">The channel id, already checked by <see cref="SlackIds.IsChannelId"/>.</param>
    /// <returns>The options.</returns>
    public static SlackClientOptions ForBot(string botToken, string channelId)
    {
        return new SlackClientOptions(null, botToken, channelId, SlackDestination.Channel(channelId));
    }
}
