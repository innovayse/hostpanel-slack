using Hostpanel.Sdk.Plugins.Notifications;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// Whether a message is posted. A Slack channel is a staff channel: a staff message is posted to the configured
/// destination, and a client message is skipped, because the host gives no Slack address for a client and a client
/// message must never land in the staff channel.
/// </summary>
public static class DeliveryPlan
{
    /// <summary>The reason of a message for an audience the channel does not serve.</summary>
    public const string AudienceNotSupported = "audience_not_supported";

    /// <summary>Tells why a message is not posted.</summary>
    /// <param name="message">The message the host asked the channel to send.</param>
    /// <returns>The reason nothing is posted, or <see langword="null"/> when the message is posted.</returns>
    public static string? SkipReasonOf(NotificationMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.Audience == NotificationAudience.Staff ? null : AudienceNotSupported;
    }
}
