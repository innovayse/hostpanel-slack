namespace Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

/// <summary>Why a call to Slack failed. Values start at 1; 0 is not a failure.</summary>
public enum SlackFailureKind
{
    /// <summary>Slack answered 429, or the Web API answered <c>ratelimited</c>. Nothing was posted; it may be sent again later.</summary>
    RateLimited = 1,

    /// <summary>Slack refused the request for good, for example a revoked webhook, a wrong token or an archived channel.</summary>
    Refused = 2,

    /// <summary>Slack answered 503 or <c>service_unavailable</c>: it did not process the request.</summary>
    Unavailable = 3,

    /// <summary>
    /// The outcome is unknown: a 5xx other than 503, <c>fatal_error</c>, <c>internal_error</c>, a timeout or a dropped
    /// connection. Slack may have posted the message, so sending again could post it twice.
    /// </summary>
    Uncertain = 4,

    /// <summary>Slack answered success, but the body could not be read as the expected answer.</summary>
    UnreadableAnswer = 5,
}
