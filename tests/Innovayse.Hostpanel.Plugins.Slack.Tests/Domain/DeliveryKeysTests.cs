using Innovayse.Hostpanel.Plugins.Slack.Domain;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Domain;

/// <summary>The store keys of a delivery.</summary>
public sealed class DeliveryKeysTests
{
    /// <summary>A key is stable, differs per event and destination, and never holds the destination.</summary>
    [Fact]
    public void Done_IsStableAndHidesTheDestination()
    {
        var destination = SlackDestination.Channel("C123ABC456").Identity;

        Assert.Equal(DeliveryKeys.Done("evt-1", destination), DeliveryKeys.Done("evt-1", destination));
        Assert.NotEqual(DeliveryKeys.Done("evt-1", destination), DeliveryKeys.Done("evt-2", destination));
        Assert.NotEqual(DeliveryKeys.Done("evt-1", destination), DeliveryKeys.Lock("evt-1", destination));
        Assert.DoesNotContain("C123ABC456", DeliveryKeys.Done("evt-1", destination), StringComparison.Ordinal);
    }

    /// <summary>The identity of a webhook never holds its address.</summary>
    [Fact]
    public void WebhookIdentity_HidesTheAddress()
    {
        var identity = SlackDestination.Webhook(new Uri("https://hooks.slack.com/services/T0/B0/secretpart")).Identity;

        Assert.DoesNotContain("secretpart", identity, StringComparison.Ordinal);
    }
}
