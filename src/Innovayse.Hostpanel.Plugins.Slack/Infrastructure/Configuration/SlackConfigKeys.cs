namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;

/// <summary>The keys of the settings declared in <c>plugin.json</c>, read as <c>integration:slack:{key}</c>.</summary>
public static class SlackConfigKeys
{
    /// <summary>The incoming webhook address, a secret setting; used when no bot token is set.</summary>
    public const string WebhookUrl = "webhook_url";

    /// <summary>The bot token with the <c>chat:write</c> scope, a secret setting.</summary>
    public const string BotToken = "bot_token";

    /// <summary>The id of the channel the bot posts to; required with a bot token.</summary>
    public const string ChannelId = "channel_id";

    /// <summary>The template of a message.</summary>
    public const string MessageTemplate = "message_template";

    /// <summary>Gets every key the code reads.</summary>
    public static IReadOnlyList<string> All { get; } = [WebhookUrl, BotToken, ChannelId, MessageTemplate];
}
