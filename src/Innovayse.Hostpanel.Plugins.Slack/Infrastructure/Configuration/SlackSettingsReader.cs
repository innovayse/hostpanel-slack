using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;

/// <summary>
/// Reads and checks the plugin settings. A setting that is missing or malformed is an
/// <see cref="InvalidOperationException"/> whose message names the setting and never its value.
/// </summary>
public sealed class SlackSettingsReader
{
    /// <summary>The plugin id, the middle segment of every key.</summary>
    private const string PluginId = "slack";

    /// <summary>The configuration the host gave the plugin.</summary>
    private readonly IConfiguration _configuration;

    /// <summary>Initializes a new instance of the <see cref="SlackSettingsReader"/> class.</summary>
    /// <param name="configuration">The configuration the host gave the plugin.</param>
    public SlackSettingsReader(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _configuration = configuration;
    }

    /// <summary>
    /// Reads how the plugin reaches Slack: exactly one of an incoming webhook address, or a bot token with a channel id.
    /// </summary>
    /// <returns>The client options.</returns>
    /// <exception cref="InvalidOperationException">The credentials are missing, malformed or both kinds are set.</exception>
    public SlackClientOptions ReadClient()
    {
        var webhook = Read(SlackConfigKeys.WebhookUrl);
        var token = Read(SlackConfigKeys.BotToken);
        var channel = Read(SlackConfigKeys.ChannelId);

        if (webhook is not null && token is not null)
        {
            throw Invalid("Set either an incoming webhook address or a bot token, not both.");
        }

        if (token is not null)
        {
            if (!SlackIds.IsBotToken(token))
            {
                throw Invalid("The bot token is not a bot token (xoxb-...).");
            }

            if (channel is null || !SlackIds.IsChannelId(channel))
            {
                throw Invalid("A bot token needs a channel id such as C0123456789.");
            }

            return SlackClientOptions.ForBot(token, channel);
        }

        if (webhook is not null)
        {
            if (!SlackWebhookUrls.TryParse(webhook, out var url) || url is null)
            {
                throw Invalid("The incoming webhook address is not an https://hooks.slack.com/services/... address.");
            }

            return SlackClientOptions.ForWebhook(url);
        }

        throw Invalid("Set an incoming webhook address, or a bot token and a channel id.");
    }

    /// <summary>Reads what the operator chose.</summary>
    /// <returns>The notification options.</returns>
    public NotificationOptions ReadNotifications()
    {
        return new NotificationOptions(Read(SlackConfigKeys.MessageTemplate));
    }

    /// <summary>Builds the failure of a setting.</summary>
    /// <param name="message">What is wrong, without the value.</param>
    /// <returns>The exception.</returns>
    private static InvalidOperationException Invalid(string message)
    {
        return new InvalidOperationException("Slack: " + message);
    }

    /// <summary>Reads a setting, trimmed.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> when it is not set or blank.</returns>
    private string? Read(string key)
    {
        var value = _configuration[$"integration:{PluginId}:{key}"];
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
