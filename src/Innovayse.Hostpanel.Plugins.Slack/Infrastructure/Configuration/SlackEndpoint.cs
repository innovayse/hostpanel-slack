namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;

/// <summary>Where Slack's Web API lives and the limits of a call to Slack.</summary>
public static class SlackEndpoint
{
    /// <summary>The Web API method that posts a message.</summary>
    public static readonly Uri PostMessage = new("https://slack.com/api/chat.postMessage");

    /// <summary>The Web API method that checks a token without posting anything.</summary>
    public static readonly Uri AuthTest = new("https://slack.com/api/auth.test");

    /// <summary>How long one call may take.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The largest answer read, in bytes.</summary>
    public const int MaxAnswerBytes = 64 * 1024;
}
