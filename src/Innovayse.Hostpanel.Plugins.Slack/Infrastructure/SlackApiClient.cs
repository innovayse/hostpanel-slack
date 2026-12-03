using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Slack.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Slack.Infrastructure;

/// <summary>
/// Calls Slack. In webhook mode it posts the JSON message to the incoming webhook address
/// (<c>https://hooks.slack.com/services/...</c>), which answers <c>ok</c> as plain text, or an error code as plain text with
/// a 4xx or 5xx status. In bot token mode it calls the Web API (<c>https://slack.com/api/</c>) with
/// <c>Authorization: Bearer</c>, which answers a JSON document with <c>ok</c> and, on failure, <c>error</c>, usually with
/// HTTP 200. Every call goes only to the configured Slack host, is bounded in time and size through
/// <see cref="PluginHttp"/>, and fails with a <see cref="SlackApiException"/> whose message holds no token, address,
/// message text or response body.
/// </summary>
internal sealed class SlackApiClient : ISlackApi
{
    /// <summary>The name of the post operation in a failure.</summary>
    private const string PostOperation = "post message";

    /// <summary>The name of the token check in a failure.</summary>
    private const string AuthOperation = "auth test";

    /// <summary>The plain text answer of an incoming webhook that posted the message.</summary>
    private const string WebhookOk = "ok";

    /// <summary>The media type of every request body.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>HTTP client every call is sent on.</summary>
    private readonly HttpClient _http;

    /// <summary>The SDK helper every call is sent and read through.</summary>
    private readonly PluginHttp _pluginHttp;

    /// <summary>The credentials and the destination.</summary>
    private readonly SlackClientOptions _options;

    /// <summary>The clock a <c>Retry-After</c> date is compared with.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="SlackApiClient"/> class.</summary>
    /// <param name="http">HTTP client every call is sent on.</param>
    /// <param name="pluginHttp">The SDK helper every call is sent and read through.</param>
    /// <param name="options">The credentials and the destination.</param>
    /// <param name="time">The clock a <c>Retry-After</c> date is compared with.</param>
    public SlackApiClient(HttpClient http, PluginHttp pluginHttp, SlackClientOptions options, TimeProvider time)
    {
        _http = http;
        _pluginHttp = pluginHttp;
        _options = options;
        _time = time;
    }

    /// <inheritdoc/>
    public SlackDestination Destination => _options.Destination;

    /// <inheritdoc/>
    public Task<SentMessage> PostMessageAsync(string text, CancellationToken ct)
    {
        return _options.Mode switch
        {
            SlackPostingMode.IncomingWebhook when _options.WebhookUrl is { } url => PostToWebhookAsync(url, text, ct),
            SlackPostingMode.BotToken when _options.BotToken is { } token && _options.ChannelId is { } channel =>
                PostWithBotAsync(token, channel, text, ct),
            _ => throw new InvalidOperationException("The Slack options do not match their posting mode."),
        };
    }

    /// <inheritdoc/>
    public async Task<bool> CheckCredentialsAsync(CancellationToken ct)
    {
        if (_options.Mode != SlackPostingMode.BotToken || _options.BotToken is not { } token)
        {
            return false;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, SlackEndpoint.AuthTest);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var (status, answer, response) = await SendAsync(request, SlackEndpoint.AuthTest, AuthOperation, ct);
        using (response)
        {
            ReadWebApiAnswer(status, answer, response, AuthOperation);
        }

        return true;
    }

    /// <summary>Posts a message to an incoming webhook.</summary>
    /// <param name="url">The webhook address.</param>
    /// <param name="text">The message text.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The accepted message, without a timestamp: a webhook gives none.</returns>
    /// <exception cref="SlackApiException">The call failed.</exception>
    private async Task<SentMessage> PostToWebhookAsync(Uri url, string text, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonBody(new SlackMessageWire { Text = text }),
        };
        var (status, answer, response) = await SendAsync(request, url, PostOperation, ct);
        using (response)
        {
            var body = PlainTextOf(answer);
            if (status == HttpStatusCode.OK)
            {
                return string.Equals(body, WebhookOk, StringComparison.Ordinal)
                    ? new SentMessage(null)
                    : throw new SlackApiException(PostOperation, SlackFailureKind.UnreadableAnswer, (int)status);
            }

            throw new SlackApiException(PostOperation, KindOf(status), (int)status, body, RetryAfterOf(response));
        }
    }

    /// <summary>Posts a message to a channel through <c>chat.postMessage</c>.</summary>
    /// <param name="token">The bot token.</param>
    /// <param name="channel">The channel id.</param>
    /// <param name="text">The message text.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The accepted message with its timestamp.</returns>
    /// <exception cref="SlackApiException">The call failed.</exception>
    private async Task<SentMessage> PostWithBotAsync(string token, string channel, string text, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, SlackEndpoint.PostMessage)
        {
            Content = JsonBody(new SlackMessageWire { Channel = channel, Text = text }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var (status, answer, response) = await SendAsync(request, SlackEndpoint.PostMessage, PostOperation, ct);
        using (response)
        {
            var document = ReadWebApiAnswer(status, answer, response, PostOperation);
            return SlackIds.IsMessageTimestamp(document.Ts)
                ? new SentMessage(document.Ts)
                : throw new SlackApiException(PostOperation, SlackFailureKind.UnreadableAnswer, (int)status);
        }
    }

    /// <summary>Reads a Web API answer and turns a failure into an exception.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="answer">The answer body.</param>
    /// <param name="response">The answer, for its <c>Retry-After</c>.</param>
    /// <param name="operation">The operation, for a failure.</param>
    /// <returns>The successful answer.</returns>
    /// <exception cref="SlackApiException">The call failed or the answer is unreadable.</exception>
    private SlackWebApiAnswerWire ReadWebApiAnswer(
        HttpStatusCode status, byte[] answer, HttpResponseMessage response, string operation)
    {
        if (status != HttpStatusCode.OK)
        {
            throw new SlackApiException(operation, KindOf(status), (int)status, ErrorOf(answer), RetryAfterOf(response));
        }

        SlackWebApiAnswerWire? document;
        try
        {
            document = JsonSerializer.Deserialize<SlackWebApiAnswerWire>(answer);
        }
        catch (JsonException)
        {
            throw new SlackApiException(operation, SlackFailureKind.UnreadableAnswer, (int)status);
        }

        if (document is null)
        {
            throw new SlackApiException(operation, SlackFailureKind.UnreadableAnswer, (int)status);
        }

        if (!document.Ok)
        {
            throw new SlackApiException(
                operation, SlackErrorCodes.KindOfWebApiError(document.Error), (int)status, document.Error, RetryAfterOf(response));
        }

        return document;
    }

    /// <summary>Sends a request and reads the answer, whatever its status.</summary>
    /// <param name="request">The request.</param>
    /// <param name="address">The address the request was built for.</param>
    /// <param name="operation">The operation, for a failure.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The status, the bounded body and the response, which the caller disposes.</returns>
    /// <exception cref="SlackApiException">No answer came back in time, or it came from another host.</exception>
    private async Task<(HttpStatusCode Status, byte[] Answer, HttpResponseMessage Response)> SendAsync(
        HttpRequestMessage request, Uri address, string operation, CancellationToken ct)
    {
        HttpResponseMessage? response = null;
        try
        {
            response = await _pluginHttp.SendAsync(_http, request, SlackEndpoint.Timeout, ct);
            PluginHttp.EnsureFinalHost(response, address);
            var answer = await _pluginHttp.ReadBoundedAsync(response, SlackEndpoint.MaxAnswerBytes, SlackEndpoint.Timeout, ct);
            return (response.StatusCode, answer, response);
        }
        catch (PluginHttpException)
        {
            // A timeout, a dropped connection, a redirect to another host or an answer too large: Slack may have posted.
            response?.Dispose();
            throw new SlackApiException(operation, SlackFailureKind.Uncertain);
        }
        catch
        {
            response?.Dispose();
            throw;
        }
    }

    /// <summary>Builds a JSON request body.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The content, <c>application/json; charset=utf-8</c>.</returns>
    private static StringContent JsonBody(SlackMessageWire message)
    {
        return new StringContent(JsonSerializer.Serialize(message), Encoding.UTF8, JsonMediaType);
    }

    /// <summary>Reads a plain text answer of an incoming webhook, trimmed.</summary>
    /// <param name="answer">The answer body.</param>
    /// <returns>The text; only ever compared with <c>ok</c> or kept when it is shaped like an error code.</returns>
    private static string PlainTextOf(byte[] answer)
    {
        return Encoding.UTF8.GetString(answer).Trim();
    }

    /// <summary>Reads the error code of a Web API answer with a failure status.</summary>
    /// <param name="answer">The answer body.</param>
    /// <returns>The code, or <see langword="null"/> when the body holds none.</returns>
    private static string? ErrorOf(byte[] answer)
    {
        try
        {
            return JsonSerializer.Deserialize<SlackWebApiAnswerWire>(answer)?.Error;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Tells why a failure status failed.</summary>
    /// <param name="status">The HTTP status, not a success.</param>
    /// <returns>The kind of failure.</returns>
    private static SlackFailureKind KindOf(HttpStatusCode status)
    {
        return status switch
        {
            HttpStatusCode.TooManyRequests => SlackFailureKind.RateLimited,
            HttpStatusCode.ServiceUnavailable => SlackFailureKind.Unavailable,
            >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => SlackFailureKind.Refused,
            _ => SlackFailureKind.Uncertain,
        };
    }

    /// <summary>Reads the wait Slack asked for in <c>Retry-After</c>.</summary>
    /// <param name="response">The answer.</param>
    /// <returns>The wait, or <see langword="null"/> when the header is missing.</returns>
    private TimeSpan? RetryAfterOf(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        if (header?.Delta is { } delta)
        {
            return delta;
        }

        if (header?.Date is { } date)
        {
            var wait = date - _time.GetUtcNow();
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        return null;
    }
}
