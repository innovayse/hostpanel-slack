using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Domain;

/// <summary>Only an https incoming webhook address on hooks.slack.com is accepted.</summary>
public sealed class SlackWebhookUrlsTests
{
    /// <summary>The documented form is accepted and its secret is the last segment.</summary>
    [Fact]
    public void TryParse_DocumentedForm_IsAccepted()
    {
        Assert.True(SlackWebhookUrls.TryParse(SlackSamples.WebhookUrl, out var url));
        Assert.Equal(SlackSamples.WebhookSecret, SlackWebhookUrls.SecretOf(url!));
    }

    /// <summary>Anything that could post elsewhere, or is not the documented form, is refused.</summary>
    /// <param name="text">The address.</param>
    [Theory]
    [InlineData("http://hooks.slack.com/services/T0/B0/abc")]
    [InlineData("https://hooks.slack.com.evil.example/services/T0/B0/abc")]
    [InlineData("https://evil.example/services/T0/B0/abc")]
    [InlineData("https://user:pass@hooks.slack.com/services/T0/B0/abc")]
    [InlineData("https://hooks.slack.com:8443/services/T0/B0/abc")]
    [InlineData("https://hooks.slack.com/services/T0/B0/abc?x=1")]
    [InlineData("https://hooks.slack.com/services/T0/B0/abc#x")]
    [InlineData("https://hooks.slack.com/services/T0/B0")]
    [InlineData("https://hooks.slack.com/triggers/T0/B0/abc")]
    [InlineData("https://hooks.slack.com/services/T0/B0/../abc")]
    [InlineData("hooks.slack.com/services/T0/B0/abc")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParse_OtherAddresses_AreRefused(string? text)
    {
        Assert.False(SlackWebhookUrls.TryParse(text, out var url));
        Assert.Null(url);
    }
}
