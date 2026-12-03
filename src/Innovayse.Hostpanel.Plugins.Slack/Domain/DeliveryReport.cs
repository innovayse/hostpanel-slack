using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// What became of one message. It never holds the destination or the text, so it can be logged and returned as it is.
/// </summary>
/// <param name="Outcome">What became of the message.</param>
/// <param name="RetryAfter">The wait Slack asked for before a retry, or <see langword="null"/> for none; only a <see cref="DeliveryOutcome.RetryLater"/> carries one.</param>
/// <param name="Reason">A short machine code of why nothing was delivered (see <see cref="FailureReasons"/>), or <see langword="null"/> when it was.</param>
public sealed record DeliveryReport(DeliveryOutcome Outcome, TimeSpan? RetryAfter = null, string? Reason = null);
