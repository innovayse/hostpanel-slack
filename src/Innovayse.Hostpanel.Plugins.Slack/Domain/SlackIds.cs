using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>The shapes of the Slack identifiers and tokens the plugin reads.</summary>
public static class SlackIds
{
    /// <summary>The prefix of a bot token.</summary>
    public const string BotTokenPrefix = "xoxb-";

    /// <summary>
    /// A conversation id: <c>C</c> (a channel), <c>G</c> (an older private channel) or <c>D</c> (a direct message), followed
    /// by upper case letters and digits.
    /// </summary>
    private static readonly Regex Channel = new(
        "^[CGD][A-Z0-9]{8,20}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>A bot token: <c>xoxb-</c> followed by letters, digits and hyphens.</summary>
    private static readonly Regex BotToken = new(
        "^xoxb-[A-Za-z0-9-]{10,250}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>A message timestamp, the id Slack gives a posted message, for example <c>1503435956.000247</c>.</summary>
    private static readonly Regex Timestamp = new(
        "^[0-9]{1,12}\\.[0-9]{1,8}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>Tells whether a text is a conversation id.</summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a conversation id.</returns>
    public static bool IsChannelId(string? value)
    {
        return value is not null && Channel.IsMatch(value);
    }

    /// <summary>Tells whether a text is shaped like a bot token.</summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a bot token.</returns>
    public static bool IsBotToken(string? value)
    {
        return value is not null && BotToken.IsMatch(value);
    }

    /// <summary>Tells whether a text is a message timestamp.</summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a message timestamp.</returns>
    public static bool IsMessageTimestamp(string? value)
    {
        return value is not null && Timestamp.IsMatch(value);
    }
}
