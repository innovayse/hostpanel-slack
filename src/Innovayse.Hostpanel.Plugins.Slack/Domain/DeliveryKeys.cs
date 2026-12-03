using System.Security.Cryptography;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// The plugin store keys of a delivery. A key names an event and a destination by a hash, so it fits the store's key
/// rules whatever the event id, and the store never holds a webhook address or a channel id.
/// </summary>
public static class DeliveryKeys
{
    /// <summary>How many hex characters of the hash a key keeps (160 bits).</summary>
    private const int HashLength = 40;

    /// <summary>Gives the key that marks an event as settled for a destination: sent, or failed for good.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="destination">What identifies the destination (see <see cref="SlackDestination.Identity"/>).</param>
    /// <returns>The key.</returns>
    public static string Done(string eventId, string destination)
    {
        return "done:" + Hash(eventId, destination);
    }

    /// <summary>Gives the key a delivery holds while it sends an event to a destination.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="destination">What identifies the destination.</param>
    /// <returns>The key.</returns>
    public static string Lock(string eventId, string destination)
    {
        return "lock:" + Hash(eventId, destination);
    }

    /// <summary>Hashes an event id and a destination together.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="destination">What identifies the destination.</param>
    /// <returns>The first <see cref="HashLength"/> lower case hex characters of the SHA-256.</returns>
    private static string Hash(string eventId, string destination)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(eventId + "\n" + destination));
        return Convert.ToHexString(bytes).ToLowerInvariant()[..HashLength];
    }
}
