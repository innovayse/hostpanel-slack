using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Slack.Application.Interfaces;

/// <summary>The calls the plugin makes to Slack: through an incoming webhook, or through the Web API with a bot token.</summary>
public interface ISlackApi
{
    /// <summary>Gets the configured destination.</summary>
    SlackDestination Destination { get; }

    /// <summary>Posts one message to the configured destination.</summary>
    /// <param name="text">The message text, already rendered, escaped and cleaned (see <see cref="MessageSafety"/>).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The message Slack accepted.</returns>
    /// <exception cref="SlackApiException">Slack refused the message, was too busy, or could not be reached.</exception>
    Task<SentMessage> PostMessageAsync(string text, CancellationToken ct);

    /// <summary>
    /// Checks the bot token with <c>auth.test</c>, without posting anything. An incoming webhook has no call that checks it
    /// without posting, so in that mode nothing is called.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when Slack accepted the token; <see langword="false"/> in webhook mode, where nothing was checked.</returns>
    /// <exception cref="SlackApiException">Slack refused the token or could not be reached.</exception>
    Task<bool> CheckCredentialsAsync(CancellationToken ct);
}
