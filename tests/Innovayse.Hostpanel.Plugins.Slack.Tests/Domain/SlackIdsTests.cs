using Innovayse.Hostpanel.Plugins.Slack.Domain;
using Innovayse.Hostpanel.Plugins.Slack.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Domain;

/// <summary>The shapes of a channel id, a bot token and a message timestamp.</summary>
public sealed class SlackIdsTests
{
    /// <summary>Channel ids of the documented shape are accepted; names and other text are not.</summary>
    [Fact]
    public void IsChannelId_AcceptsIdsOnly()
    {
        Assert.True(SlackIds.IsChannelId(SlackSamples.ChannelId));
        Assert.True(SlackIds.IsChannelId("G0123456789"));
        Assert.False(SlackIds.IsChannelId("#general"));
        Assert.False(SlackIds.IsChannelId("c123abc456"));
        Assert.False(SlackIds.IsChannelId(null));
    }

    /// <summary>Only a bot token is accepted; a user token or other text is not.</summary>
    [Fact]
    public void IsBotToken_AcceptsBotTokensOnly()
    {
        Assert.True(SlackIds.IsBotToken(SlackSamples.BotToken));
        Assert.False(SlackIds.IsBotToken("xoxp-0000000000-0000000000000-user"));
        Assert.False(SlackIds.IsBotToken("xoxb-short"));
        Assert.False(SlackIds.IsBotToken(null));
    }

    /// <summary>The documented timestamp is a message timestamp.</summary>
    [Fact]
    public void IsMessageTimestamp_AcceptsTheDocumentedForm()
    {
        Assert.True(SlackIds.IsMessageTimestamp("1503435956.000247"));
        Assert.False(SlackIds.IsMessageTimestamp("abc"));
    }
}
