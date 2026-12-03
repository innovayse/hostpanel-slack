using Innovayse.Hostpanel.Plugins.Slack.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Slack.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Infrastructure;

/// <summary>Reading the settings: exactly one way to post, every value checked, no value in an error.</summary>
public sealed class SlackSettingsReaderTests
{
    /// <summary>Builds a reader over settings.</summary>
    /// <param name="settings">The settings by key.</param>
    /// <returns>The reader.</returns>
    private static SlackSettingsReader Reader(params (string Key, string? Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>("integration:slack:" + s.Key, s.Value)))
            .Build();
        return new SlackSettingsReader(configuration);
    }

    /// <summary>A webhook address alone posts through the webhook.</summary>
    [Fact]
    public void ReadClient_Webhook_IsWebhookMode()
    {
        var options = Reader(("webhook_url", SlackSamples.WebhookUrl)).ReadClient();

        Assert.Equal(SlackPostingMode.IncomingWebhook, options.Mode);
        Assert.Contains(SlackSamples.WebhookSecret, options.Secrets);
    }

    /// <summary>A bot token with a channel id posts through the bot.</summary>
    [Fact]
    public void ReadClient_Bot_IsBotMode()
    {
        var options = Reader(("bot_token", SlackSamples.BotToken), ("channel_id", SlackSamples.ChannelId)).ReadClient();

        Assert.Equal(SlackPostingMode.BotToken, options.Mode);
        Assert.Equal(SlackSamples.ChannelId, options.ChannelId);
    }

    /// <summary>Every invalid combination is refused, and the error never holds a value.</summary>
    /// <param name="webhook">The webhook address.</param>
    /// <param name="token">The bot token.</param>
    /// <param name="channel">The channel id.</param>
    [Theory]
    [InlineData(null, null, null)]
    [InlineData(SlackSamples.WebhookUrl, SlackSamples.BotToken, SlackSamples.ChannelId)]
    [InlineData(null, SlackSamples.BotToken, null)]
    [InlineData(null, SlackSamples.BotToken, "#general")]
    [InlineData(null, "xoxp-0000000000-0000000000000-user", SlackSamples.ChannelId)]
    [InlineData("https://hooks.example.com/services/T00000000/B00000000/XXXXXXXXsecretWEBHOOKpart1", null, null)]
    public void ReadClient_Invalid_IsRefusedWithoutTheValue(string? webhook, string? token, string? channel)
    {
        var failure = Assert.Throws<InvalidOperationException>(
            () => Reader(("webhook_url", webhook), ("bot_token", token), ("channel_id", channel)).ReadClient());

        Assert.DoesNotContain(SlackSamples.WebhookSecret, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(SlackSamples.BotToken, failure.Message, StringComparison.Ordinal);
    }
}
