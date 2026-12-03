namespace Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

/// <summary>What became of one message for its Slack destination. Values start at 1; 0 is not an outcome.</summary>
public enum DeliveryOutcome
{
    /// <summary>Slack accepted the message now.</summary>
    Sent = 1,

    /// <summary>An earlier delivery of the same event id already sent this message, so nothing was sent again.</summary>
    AlreadyDone = 2,

    /// <summary>Nothing was sent and a later delivery may send it: Slack was busy, or another delivery holds the message.</summary>
    RetryLater = 3,

    /// <summary>The message is never sent: Slack refused it for good, or the outcome of a send is unknown and sending again could deliver it twice.</summary>
    Failed = 4,
}
