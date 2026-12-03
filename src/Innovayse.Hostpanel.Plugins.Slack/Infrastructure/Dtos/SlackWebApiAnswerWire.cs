using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Dtos;

/// <summary>The part of a Slack Web API answer the plugin reads (<c>chat.postMessage</c> and <c>auth.test</c>).</summary>
internal sealed class SlackWebApiAnswerWire
{
    /// <summary>Gets or sets a value indicating whether the call succeeded.</summary>
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    /// <summary>Gets or sets the error code of a failed call, for example <c>channel_not_found</c>.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }

    /// <summary>Gets or sets the timestamp of a posted message.</summary>
    [JsonPropertyName("ts")]
    public string? Ts { get; set; }
}
