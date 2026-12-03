namespace Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

/// <summary>How the plugin posts to Slack. Values start at 1; 0 is not a mode.</summary>
public enum SlackPostingMode
{
    /// <summary>An incoming webhook address posts to the one channel it was created for.</summary>
    IncomingWebhook = 1,

    /// <summary>A bot token with the <c>chat:write</c> scope posts to a channel id through <c>chat.postMessage</c>.</summary>
    BotToken = 2,
}
