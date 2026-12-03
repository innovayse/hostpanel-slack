using Hostpanel.Sdk.Plugins.Notifications;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Slack.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Slack.Application;

/// <summary>
/// Posts one message of the host, once. Neither an incoming webhook nor <c>chat.postMessage</c> takes an idempotency key,
/// so each message is settled at most once, keyed by its event id and the destination in the plugin store: a delivery
/// claims the message, posts it, and marks it done, so a message the host delivers again is not posted again. A post
/// Slack answers as too busy (429, 503, <c>ratelimited</c>, <c>service_unavailable</c>) is retried with a short back off
/// inside the delivery, and when that does not help, or Slack asks for a long wait, the answer is a retry for the host to
/// schedule. A post whose outcome is unknown (a timeout, a dropped connection, any other 5xx, <c>fatal_error</c>) is never
/// posted again, because Slack may already have posted it. Nothing here throws for a failed message, only a cancellation
/// is raised. No log line holds the destination, a credential or the message text.
/// </summary>
public sealed class SlackNotifier
{
    /// <summary>The text of the test message.</summary>
    public const string TestMessage = "Hostpanel test message: Slack notifications are set up.";

    /// <summary>The name of the post operation in a failure.</summary>
    private const string PostOperation = "post message";

    /// <summary>The marker value of a message that was posted.</summary>
    private const string SentMarker = "sent";

    /// <summary>The start of the marker value of a message that failed for good, followed by the reason code.</summary>
    private const string FailedMarker = "failed:";

    /// <summary>How long a delivery may hold a message before another delivery may try it.</summary>
    private static readonly TimeSpan LockLifetime = TimeSpan.FromMinutes(5);

    /// <summary>How long a settled message is remembered; longer than any retry schedule of the host.</summary>
    private static readonly TimeSpan MarkerLifetime = TimeSpan.FromDays(7);

    /// <summary>The Slack API.</summary>
    private readonly ISlackApi _api;

    /// <summary>What the operator chose.</summary>
    private readonly NotificationOptions _options;

    /// <summary>The credentials that must never appear in a message.</summary>
    private readonly IReadOnlyList<string?> _secrets;

    /// <summary>The clock the back off waits on.</summary>
    private readonly TimeProvider _time;

    /// <summary>Structured logger; it never sees a destination, a credential or a text.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="SlackNotifier"/> class.</summary>
    /// <param name="api">The Slack API.</param>
    /// <param name="options">What the operator chose.</param>
    /// <param name="secrets">The credentials that must never appear in a message.</param>
    /// <param name="time">The clock the back off waits on.</param>
    /// <param name="logger">Structured logger.</param>
    public SlackNotifier(
        ISlackApi api, NotificationOptions options, IReadOnlyList<string?> secrets, TimeProvider time, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(secrets);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);

        _api = api;
        _options = options;
        _secrets = secrets;
        _time = time;
        _logger = logger;
    }

    /// <summary>Posts a staff message of the host to the configured destination; any other audience is skipped.</summary>
    /// <param name="message">The message.</param>
    /// <param name="store">The plugin store the idempotency markers live in.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer for the host; never an exception for a failed message.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
    public async Task<NotificationDeliveryResult> DeliverAsync(
        NotificationMessage message, IPluginStore store, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(store);

        if (DeliveryPlan.SkipReasonOf(message) is { } skipReason)
        {
            return NotificationDeliveryResult.Skipped(skipReason);
        }

        var text = MessageSafety.Clean(
            MessageTemplate.Render(_options.Template, message.Text, message.Reference, message.AdminUrl),
            _secrets);

        return DeliveryResults.Of(await DeliverSafelyAsync(message.EventId, text, store, ct));
    }

    /// <summary>Posts the test message, with the same back off as a delivery, and without idempotency.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The message Slack accepted.</returns>
    /// <exception cref="SlackApiException">Slack refused the message, stayed too busy, or could not be reached.</exception>
    public Task<SentMessage> SendTestAsync(CancellationToken ct)
    {
        return PostWithBackoffAsync(MessageSafety.Clean(TestMessage, _secrets), ct);
    }

    /// <summary>Delivers a message and turns a fault of the plugin store, before anything was posted, into a retry.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="text">The cleaned message text.</param>
    /// <param name="store">The plugin store.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The report.</returns>
    private async Task<DeliveryReport> DeliverSafelyAsync(string eventId, string text, IPluginStore store, CancellationToken ct)
    {
        try
        {
            return await DeliverOnceAsync(eventId, text, store, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The exception text of a store may name a key; only the type is logged. Everything that can throw here runs
            // before the post or settles a post already recorded, so a retry cannot post a second message.
            _logger.LogWarning(
                "Slack: event {EventId} could not be delivered ({Failure}); the host delivers it again",
                eventId,
                ex.GetType().Name);
            return new DeliveryReport(DeliveryOutcome.RetryLater, null, FailureReasons.StoreUnavailable);
        }
    }

    /// <summary>Delivers a message once: reports a settled one, claims it, posts it, and settles it.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="text">The cleaned message text.</param>
    /// <param name="store">The plugin store.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The report.</returns>
    private async Task<DeliveryReport> DeliverOnceAsync(string eventId, string text, IPluginStore store, CancellationToken ct)
    {
        var destination = _api.Destination.Identity;
        var doneKey = DeliveryKeys.Done(eventId, destination);
        if (await store.GetAsync(doneKey, ct) is { } settled)
        {
            return ReportOf(settled);
        }

        var lockKey = DeliveryKeys.Lock(eventId, destination);
        if (!await ClaimAsync(store, lockKey, ct))
        {
            return new DeliveryReport(DeliveryOutcome.RetryLater, null, FailureReasons.DeliveryInProgress);
        }

        try
        {
            // Another delivery may have settled the message between the first read and the claim.
            if (await store.GetAsync(doneKey, ct) is { } settledMeanwhile)
            {
                return ReportOf(settledMeanwhile);
            }

            return await PostAndSettleAsync(eventId, text, store, doneKey, ct);
        }
        finally
        {
            // Released even when the caller cancelled, so the next delivery is not held for the lock lifetime.
            await store.RemoveAsync(lockKey, CancellationToken.None);
        }
    }

    /// <summary>Posts a message and records what became of it.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="text">The cleaned message text.</param>
    /// <param name="store">The plugin store.</param>
    /// <param name="doneKey">The key that marks the message as settled.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The report.</returns>
    private async Task<DeliveryReport> PostAndSettleAsync(
        string eventId, string text, IPluginStore store, string doneKey, CancellationToken ct)
    {
        try
        {
            await PostWithBackoffAsync(text, ct);
            await RememberQuietlyAsync(store, doneKey, SentMarker);
            _logger.LogInformation("Slack accepted the message of event {EventId}", eventId);
            return new DeliveryReport(DeliveryOutcome.Sent);
        }
        catch (SlackApiException ex) when (ex.IsRetryable)
        {
            _logger.LogWarning(
                "Slack is busy ({Failure}); event {EventId} is left to the host's next delivery", ex.Kind, eventId);
            return new DeliveryReport(DeliveryOutcome.RetryLater, ex.RetryAfter, FailureReasons.Of(ex));
        }
        catch (SlackApiException ex)
        {
            // Refused for good, or the outcome is unknown: posting again could only fail again or post twice.
            var reason = FailureReasons.Of(ex);
            await RememberQuietlyAsync(store, doneKey, FailedMarker + reason);
            _logger.LogError("Slack: event {EventId} failed and is not retried: {Failure}", eventId, ex.Message);
            return new DeliveryReport(DeliveryOutcome.Failed, null, reason);
        }
    }

    /// <summary>Reads what an earlier delivery recorded.</summary>
    /// <param name="marker">The stored marker value.</param>
    /// <returns>A failure when the earlier delivery recorded one, otherwise the message is already done.</returns>
    private static DeliveryReport ReportOf(string marker)
    {
        if (marker.StartsWith(FailedMarker, StringComparison.Ordinal))
        {
            var reason = marker[FailedMarker.Length..];
            return new DeliveryReport(
                DeliveryOutcome.Failed, null, NotificationDeliveryResult.IsValidReason(reason) ? reason : "failed");
        }

        return new DeliveryReport(DeliveryOutcome.AlreadyDone);
    }

    /// <summary>Posts one message, waiting briefly and trying again while Slack answers that it is too busy.</summary>
    /// <param name="text">The cleaned message text.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The message Slack accepted.</returns>
    /// <exception cref="SlackApiException">The last attempt failed, or Slack asked for a wait above the short cap.</exception>
    private async Task<SentMessage> PostWithBackoffAsync(string text, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await PostOnceAsync(text, ct);
            }
            catch (SlackApiException ex) when (ex.IsRetryable && attempt < RetryDelays.MaxSendAttempts)
            {
                if (RetryDelays.Before(attempt, ex.RetryAfter) is not { } delay)
                {
                    throw;
                }

                _logger.LogInformation("Slack is busy ({Failure}); attempt {Attempt} waits {Delay}", ex.Kind, attempt + 1, delay);
                await Task.Delay(delay, _time, ct);
            }
        }
    }

    /// <summary>Posts one message once; a cancellation while the request is out leaves the outcome unknown.</summary>
    /// <param name="text">The cleaned message text.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The message Slack accepted.</returns>
    /// <exception cref="SlackApiException">Slack refused the message, was busy, or the outcome is unknown.</exception>
    private async Task<SentMessage> PostOnceAsync(string text, CancellationToken ct)
    {
        try
        {
            return await _api.PostMessageAsync(text, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The host stopped waiting while the request may have reached Slack: record it as unknown, never repost it.
            throw new SlackApiException(PostOperation, SlackFailureKind.Uncertain);
        }
    }

    /// <summary>Claims a key, atomically when the store supports it.</summary>
    /// <param name="store">The plugin store.</param>
    /// <param name="key">The key to claim.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when this delivery holds the key now.</returns>
    private static async Task<bool> ClaimAsync(IPluginStore store, string key, CancellationToken ct)
    {
        if (store is IPluginStoreAdvanced advanced)
        {
            return await advanced.SetIfAbsentAsync(key, "1", LockLifetime, ct);
        }

        // A store without a conditional write: the claim narrows the window between two deliveries but cannot close it.
        if (await store.GetAsync(key, ct) is not null)
        {
            return false;
        }

        await store.SetAsync(key, "1", ct);
        return true;
    }

    /// <summary>
    /// Writes a marker after the outcome of a post is known, and never lets a store fault undo that outcome: the answer
    /// is still the truth, and the host must not be told to retry a message that was posted. The marker expires when the
    /// store supports it, so markers never fill the store's quota.
    /// </summary>
    /// <param name="store">The plugin store.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <returns>A task that completes when the marker is written or the write failed.</returns>
    private async Task RememberQuietlyAsync(IPluginStore store, string key, string value)
    {
        try
        {
            // Not cancellable: the host may have stopped waiting, and the marker is what stops a duplicate.
            if (store is IPluginStoreAdvanced advanced)
            {
                await advanced.SetAsync(key, value, MarkerLifetime, CancellationToken.None);
            }
            else
            {
                await store.SetAsync(key, value, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            // Only the type is logged: the text of a store fault may name a key.
            _logger.LogError("Slack could not record a posted message ({Failure}); a redelivery may post it again", ex.GetType().Name);
        }
    }
}
