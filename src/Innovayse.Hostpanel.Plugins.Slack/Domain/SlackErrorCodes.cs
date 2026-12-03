using System.Text.RegularExpressions;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// Slack's error codes: the <c>error</c> member of a Web API answer, or the plain text body of a failed incoming webhook
/// call (for example <c>channel_not_found</c>). Only a text shaped like a code is ever kept, so a response body never
/// reaches a log or a result.
/// </summary>
public static class SlackErrorCodes
{
    /// <summary>The Web API error of a rate limited call.</summary>
    public const string RateLimited = "ratelimited";

    /// <summary>The Web API error of a call Slack could not serve now.</summary>
    public const string ServiceUnavailable = "service_unavailable";

    /// <summary>The Web API error of a server fault after which part of the call may have succeeded.</summary>
    public const string FatalError = "fatal_error";

    /// <summary>The Web API error of an internal fault whose outcome is unknown.</summary>
    public const string InternalError = "internal_error";

    /// <summary>The longest code kept.</summary>
    private const int MaxLength = 50;

    /// <summary>The errors that mean the token itself was refused.</summary>
    private static readonly HashSet<string> AuthErrors = new(StringComparer.Ordinal)
    {
        "not_authed", "invalid_auth", "account_inactive", "token_revoked", "token_expired", "no_permission",
        "org_login_required", "ekm_access_denied", "missing_scope", "not_allowed_token_type",
    };

    /// <summary>Lower case ASCII letters, digits and underscores.</summary>
    private static readonly Regex Shape = new(
        "^[a-z0-9_]{1,50}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>Tells whether a text is shaped like a Slack error code.</summary>
    /// <param name="value">The text; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for 1 to 50 lower case ASCII letters, digits or underscores.</returns>
    public static bool IsErrorCode(string? value)
    {
        return value is { Length: > 0 and <= MaxLength } && Shape.IsMatch(value);
    }

    /// <summary>Tells whether an error means the token was refused.</summary>
    /// <param name="value">The error code; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for an authentication or permission error.</returns>
    public static bool IsAuthError(string? value)
    {
        return value is not null && AuthErrors.Contains(value);
    }

    /// <summary>Tells what kind of failure a Web API error of an HTTP 200 answer is.</summary>
    /// <param name="error">The error code; may be <see langword="null"/>.</param>
    /// <returns>The kind of failure.</returns>
    public static SlackFailureKind KindOfWebApiError(string? error)
    {
        return error switch
        {
            RateLimited => SlackFailureKind.RateLimited,
            ServiceUnavailable => SlackFailureKind.Unavailable,
            FatalError or InternalError => SlackFailureKind.Uncertain,
            _ => SlackFailureKind.Refused,
        };
    }
}
