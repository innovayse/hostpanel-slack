using Hostpanel.Sdk.Plugins.Notifications;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>Turns the report of one message into the answer the host expects.</summary>
public static class DeliveryResults
{
    /// <summary>The reason of a failure whose report carries none.</summary>
    private const string UnspecifiedFailure = "failed";

    /// <summary>Gives the answer for a report.</summary>
    /// <param name="report">What became of the message.</param>
    /// <returns>The answer for the host.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The outcome is not a defined one.</exception>
    public static NotificationDeliveryResult Of(DeliveryReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        return report.Outcome switch
        {
            DeliveryOutcome.Sent or DeliveryOutcome.AlreadyDone => NotificationDeliveryResult.Delivered(),
            DeliveryOutcome.RetryLater => NotificationDeliveryResult.RetryLater(report.RetryAfter, report.Reason),
            DeliveryOutcome.Failed => NotificationDeliveryResult.Failed(report.Reason ?? UnspecifiedFailure),
            _ => throw new ArgumentOutOfRangeException(nameof(report), report.Outcome, "Unknown delivery outcome."),
        };
    }
}
