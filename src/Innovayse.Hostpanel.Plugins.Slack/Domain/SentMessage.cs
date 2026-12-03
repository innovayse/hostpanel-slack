namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>A message Slack accepted.</summary>
/// <param name="Timestamp">
/// The <c>ts</c> Slack gave the message through <c>chat.postMessage</c>, or <see langword="null"/> for an incoming
/// webhook, which answers only <c>ok</c>.
/// </param>
public sealed record SentMessage(string? Timestamp);
