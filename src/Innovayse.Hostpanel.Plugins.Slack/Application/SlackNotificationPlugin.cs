using System.Net;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Notifications;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Slack.Application;

/// <summary>
/// Slack notification channel. The host decides which business events reach it (staff choose them per channel in the
/// admin panel) and hands each one over as a <see cref="NotificationMessage"/> through
/// <see cref="INotificationChannelPlugin.DeliverAsync"/>. A staff message is posted to one Slack channel, through an
/// incoming webhook or through <c>chat.postMessage</c> with a bot token; a client message is skipped, because a Slack
/// channel is a staff channel. The message is the operator's template with the host's text, the record number and the
/// admin link, posted once per event id (see <see cref="SlackNotifier"/>). It answers one route, the admin's
/// <c>POST /test</c>, which posts a real test message. The admin's Test Connection button checks a bot token with
/// <c>auth.test</c> without posting (<see cref="IPluginStatus"/>). Configured from the admin Integrations page through the
/// <c>integration:slack:*</c> settings; the webhook address and the bot token are secret settings, stored encrypted by
/// the host.
/// </summary>
public sealed class SlackNotificationPlugin : IPluginEndpoints, IPluginStatus, INotificationChannelPlugin
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "slack";

    /// <summary>The admin route that posts a test message.</summary>
    public const string TestRoute = "/test";

    /// <summary>Reads the settings.</summary>
    private readonly SlackSettingsReader _settings;

    /// <summary>The plugin store the idempotency markers live in.</summary>
    private readonly IPluginStore _store;

    /// <summary>Structured logger.</summary>
    private readonly ILogger<SlackNotificationPlugin> _logger;

    /// <summary>HTTP client used for every call to Slack.</summary>
    private readonly HttpClient _http;

    /// <summary>The clock the back off and the request deadlines run on.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes the plugin; called by the plugin activator through its public constructor.</summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClientFactory">Factory for the outbound HTTP client.</param>
    /// <param name="store">
    /// The plugin-wide store; the host's activator passes it because this public constructor asks for it.
    /// </param>
    public SlackNotificationPlugin(
        IConfiguration configuration,
        ILogger<SlackNotificationPlugin> logger,
        IHttpClientFactory httpClientFactory,
        IPluginStore store)
        : this(configuration, logger, httpClientFactory.CreateClient(PluginId), TimeProvider.System, store)
    {
    }

    /// <summary>
    /// Test seam: initializes the plugin with an explicit HTTP client and clock. Internal, so the activator only ever
    /// sees the factory constructor.
    /// </summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClient">HTTP client used for Slack calls.</param>
    /// <param name="time">The clock the back off and the request deadlines run on.</param>
    /// <param name="store">The plugin store the idempotency markers live in.</param>
    internal SlackNotificationPlugin(
        IConfiguration configuration,
        ILogger<SlackNotificationPlugin> logger,
        HttpClient httpClient,
        TimeProvider time,
        IPluginStore store)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(store);

        _settings = new SlackSettingsReader(configuration);
        _logger = logger;
        _http = httpClient;
        _time = time;
        _store = store;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Never throws for a failed message or a missing setting: an unconfigured plugin answers a retry (the operator may
    /// still fix the settings), and every other outcome is an answer built by <see cref="SlackNotifier"/>.
    /// </remarks>
    public async Task<NotificationDeliveryResult> DeliverAsync(NotificationMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);

        SlackNotifier notifier;
        try
        {
            notifier = CreateNotifier(out _);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Slack posted nothing for event {EventId}: {Reason}", message.EventId, ex.Message);
            return NotificationDeliveryResult.RetryLater(reason: FailureReasons.NotConfigured);
        }

        return await notifier.DeliverAsync(message, _store, ct);
    }

    /// <inheritdoc/>
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (call.Area == PluginArea.Admin && call.Method == PluginRouteMethod.Post && call.Route == TestRoute)
        {
            SlackNotifier notifier;
            SlackPostingMode mode;
            try
            {
                notifier = CreateNotifier(out mode);
            }
            catch (InvalidOperationException ex)
            {
                return PluginReply.Problem((int)HttpStatusCode.Conflict, "not_configured", ex.Message);
            }

            return await new SlackTestMessageEndpoint(notifier, mode).HandleAsync(ct);
        }

        return PluginReply.Problem((int)HttpStatusCode.NotFound, "route_not_found");
    }

    /// <inheritdoc/>
    /// <remarks>
    /// With a bot token, calls <c>auth.test</c>, so a wrong or revoked token shows as unavailable; it posts nothing. An
    /// incoming webhook cannot be checked without posting, so a well formed address is reported healthy with a detail
    /// that points to the admin's <c>POST /test</c>. The detail never carries a credential or a Slack body.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        SlackApiClient client;
        try
        {
            client = CreateClient(_settings.ReadClient());
        }
        catch (InvalidOperationException ex)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, ex.Message);
        }

        try
        {
            return await client.CheckCredentialsAsync(ct)
                ? new PluginStatusReport(PluginHealth.Healthy, "Slack accepted the bot token.")
                : new PluginStatusReport(
                    PluginHealth.Healthy,
                    "The incoming webhook address is well formed. Slack checks it only when a message is posted: send a test message.");
        }
        catch (SlackApiException ex) when (SlackErrorCodes.IsAuthError(ex.ErrorCode))
        {
            return new PluginStatusReport(PluginHealth.Unavailable, "Slack refused the bot token.");
        }
        catch (SlackApiException ex)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, ex.Message);
        }
    }

    /// <summary>Builds the Slack client.</summary>
    /// <param name="options">The client options.</param>
    /// <returns>The client.</returns>
    private SlackApiClient CreateClient(SlackClientOptions options)
    {
        return new SlackApiClient(_http, new PluginHttp(_time), options, _time);
    }

    /// <summary>Builds the notifier from the settings.</summary>
    /// <param name="mode">How the plugin posts.</param>
    /// <returns>The notifier.</returns>
    /// <exception cref="InvalidOperationException">A setting is missing or malformed.</exception>
    private SlackNotifier CreateNotifier(out SlackPostingMode mode)
    {
        var clientOptions = _settings.ReadClient();
        mode = clientOptions.Mode;
        return new SlackNotifier(
            CreateClient(clientOptions), _settings.ReadNotifications(), clientOptions.Secrets, _time, _logger);
    }
}
