using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Dtos;

/// <summary>The JSON body of a message, posted to an incoming webhook or to <c>chat.postMessage</c>.</summary>
internal sealed class SlackMessageWire
{
    /// <summary>Gets or sets the channel id; only <c>chat.postMessage</c> takes one, an incoming webhook has its own.</summary>
    [JsonPropertyName("channel")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Channel { get; set; }

    /// <summary>Gets or sets the message text, in Slack's formatting.</summary>
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether Slack unfurls links; off, the admin links are private.</summary>
    [JsonPropertyName("unfurl_links")]
    public bool UnfurlLinks { get; set; }

    /// <summary>Gets or sets a value indicating whether Slack unfurls media; off.</summary>
    [JsonPropertyName("unfurl_media")]
    public bool UnfurlMedia { get; set; }
}
