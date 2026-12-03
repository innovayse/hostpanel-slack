using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;

/// <summary>
/// A call to Slack that did not succeed. The message is built from fixed words, the HTTP status and Slack's short error
/// code only (checked by <see cref="SlackErrorCodes.IsErrorCode"/>): it never holds a token, a webhook address, a
/// message text or a Slack response body.
/// </summary>
public sealed class SlackApiException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="SlackApiException"/> class.</summary>
    /// <param name="operation">The operation that failed, a fixed word such as <c>post message</c>.</param>
    /// <param name="kind">Why it failed.</param>
    /// <param name="httpStatus">The HTTP status Slack answered, or <see langword="null"/> when there was no answer.</param>
    /// <param name="errorCode">Slack's error code, for example <c>channel_not_found</c>; anything not shaped like one is dropped.</param>
    /// <param name="retryAfter">How long Slack asked to wait before the next request, or <see langword="null"/>.</param>
    public SlackApiException(
        string operation, SlackFailureKind kind, int? httpStatus = null, string? errorCode = null, TimeSpan? retryAfter = null)
        : base(Describe(operation, kind, httpStatus, SlackErrorCodes.IsErrorCode(errorCode) ? errorCode : null))
    {
        Operation = operation;
        Kind = kind;
        HttpStatus = httpStatus;
        ErrorCode = SlackErrorCodes.IsErrorCode(errorCode) ? errorCode : null;
        RetryAfter = retryAfter;
    }

    /// <summary>Gets the operation that failed.</summary>
    public string Operation { get; }

    /// <summary>Gets why the call failed.</summary>
    public SlackFailureKind Kind { get; }

    /// <summary>Gets the HTTP status Slack answered, or <see langword="null"/> when there was no answer.</summary>
    public int? HttpStatus { get; }

    /// <summary>Gets Slack's error code, or <see langword="null"/> when it gave none.</summary>
    public string? ErrorCode { get; }

    /// <summary>Gets how long Slack asked to wait before the next request, or <see langword="null"/>.</summary>
    public TimeSpan? RetryAfter { get; }

    /// <summary>Gets a value indicating whether sending the same request again later cannot post a message twice.</summary>
    public bool IsRetryable => Kind is SlackFailureKind.RateLimited or SlackFailureKind.Unavailable;

    /// <summary>Builds the fixed message of a failure.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="kind">Why it failed.</param>
    /// <param name="httpStatus">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="errorCode">Slack's checked error code, or <see langword="null"/>.</param>
    /// <returns>The message.</returns>
    private static string Describe(string operation, SlackFailureKind kind, int? httpStatus, string? errorCode)
    {
        var status = httpStatus is null ? "no answer" : $"HTTP {httpStatus}";
        var code = errorCode is null ? string.Empty : $", Slack error {errorCode}";
        return $"Slack {operation} failed ({kind}, {status}{code}).";
    }
}
