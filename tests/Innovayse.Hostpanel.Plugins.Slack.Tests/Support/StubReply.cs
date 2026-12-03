using System.Net;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

/// <summary>One canned answer of the stub Slack server.</summary>
/// <param name="Status">The HTTP status to answer.</param>
/// <param name="Body">The body to answer.</param>
/// <param name="Throws">An exception to throw instead of answering, standing for a broken connection; <see langword="null"/> to answer.</param>
/// <param name="RetryAfterSeconds">The <c>Retry-After</c> header in seconds, or <see langword="null"/> for none.</param>
/// <param name="ContentType">The media type of the body: JSON for the Web API, plain text for an incoming webhook.</param>
internal sealed record StubReply(
    HttpStatusCode Status,
    string Body,
    Exception? Throws = null,
    int? RetryAfterSeconds = null,
    string ContentType = "application/json");
