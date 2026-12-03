using Hostpanel.Sdk.Plugins.Notifications;
using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Domain;

/// <summary>The short codes given to the host, and what a failure keeps of Slack's answer.</summary>
public sealed class FailureReasonsTests
{
    /// <summary>Every kind gives a valid code; a refusal names Slack's error code.</summary>
    /// <param name="kind">The failure kind.</param>
    /// <param name="code">Slack's error code.</param>
    /// <param name="expected">The expected reason.</param>
    [Theory]
    [InlineData(SlackFailureKind.RateLimited, null, "rate_limited")]
    [InlineData(SlackFailureKind.Unavailable, null, "service_unavailable")]
    [InlineData(SlackFailureKind.Uncertain, null, "outcome_unknown")]
    [InlineData(SlackFailureKind.UnreadableAnswer, null, "unreadable_answer")]
    [InlineData(SlackFailureKind.Refused, "channel_not_found", "slack_channel_not_found")]
    [InlineData(SlackFailureKind.Refused, null, "refused")]
    public void Of_GivesAValidCode(SlackFailureKind kind, string? code, string expected)
    {
        var reason = FailureReasons.Of(new SlackApiException("post message", kind, 400, code));

        Assert.Equal(expected, reason);
        Assert.True(NotificationDeliveryResult.IsValidReason(reason));
    }

    /// <summary>A body that is not shaped like an error code is dropped, so it never reaches a message or a log.</summary>
    [Fact]
    public void Exception_BodyThatIsNotACode_IsDropped()
    {
        var failure = new SlackApiException("post message", SlackFailureKind.Refused, 400, "<html>secret page</html>");

        Assert.Null(failure.ErrorCode);
        Assert.DoesNotContain("secret", failure.Message, StringComparison.Ordinal);
    }

    /// <summary>The Web API errors that mean busy or unknown are not taken for a refusal.</summary>
    [Fact]
    public void KindOfWebApiError_MapsBusyAndUnknown()
    {
        Assert.Equal(SlackFailureKind.RateLimited, SlackErrorCodes.KindOfWebApiError("ratelimited"));
        Assert.Equal(SlackFailureKind.Unavailable, SlackErrorCodes.KindOfWebApiError("service_unavailable"));
        Assert.Equal(SlackFailureKind.Uncertain, SlackErrorCodes.KindOfWebApiError("fatal_error"));
        Assert.Equal(SlackFailureKind.Refused, SlackErrorCodes.KindOfWebApiError("not_in_channel"));
    }
}
