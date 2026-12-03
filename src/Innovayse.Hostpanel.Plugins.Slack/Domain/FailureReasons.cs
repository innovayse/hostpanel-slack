using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// The short machine codes the plugin gives for a message that was not delivered. A code is lower case ASCII, at most 64
/// characters, and never holds Slack's text or a credential: a refusal names only Slack's error code.
/// </summary>
public static class FailureReasons
{
    /// <summary>Slack answered 429 or <c>ratelimited</c>.</summary>
    public const string RateLimited = "rate_limited";

    /// <summary>Slack answered 503 or <c>service_unavailable</c>.</summary>
    public const string ServiceUnavailable = "service_unavailable";

    /// <summary>Slack may have posted the message but the answer is lost or says the outcome is unknown.</summary>
    public const string OutcomeUnknown = "outcome_unknown";

    /// <summary>Slack answered success with a body that is not the expected answer.</summary>
    public const string UnreadableAnswer = "unreadable_answer";

    /// <summary>Slack refused the message and gave no error code.</summary>
    public const string Refused = "refused";

    /// <summary>Another delivery of the same message is posting it now.</summary>
    public const string DeliveryInProgress = "delivery_in_progress";

    /// <summary>A setting is missing or malformed.</summary>
    public const string NotConfigured = "not_configured";

    /// <summary>The plugin store could not be read or written before anything was sent.</summary>
    public const string StoreUnavailable = "store_unavailable";

    /// <summary>The prefix of a refusal that names Slack's error code.</summary>
    private const string RefusalPrefix = "slack_";

    /// <summary>Gives the code of a failed call to Slack.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The code, for example <c>rate_limited</c> or <c>slack_channel_not_found</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The failure kind is not a defined one.</exception>
    public static string Of(SlackApiException failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return failure.Kind switch
        {
            SlackFailureKind.RateLimited => RateLimited,
            SlackFailureKind.Unavailable => ServiceUnavailable,
            SlackFailureKind.Uncertain => OutcomeUnknown,
            SlackFailureKind.UnreadableAnswer => UnreadableAnswer,
            SlackFailureKind.Refused => failure.ErrorCode is { } code ? RefusalPrefix + code : Refused,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure.Kind, "Unknown failure kind."),
        };
    }
}
