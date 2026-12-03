namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// What the operator chose, read from the plugin settings. It holds no credential. Which events reach the channel is
/// decided in the host's admin panel, not here.
/// </summary>
/// <param name="Template">The template of a message; blank uses <see cref="MessageTemplate.Default"/>.</param>
public sealed record NotificationOptions(string? Template);
