using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// The rules of an incoming webhook address. Slack gives one in the form
/// <c>https://hooks.slack.com/services/T00000000/B00000000/XXXXXXXXXXXXXXXXXXXXXXXX</c>; the last segment is the secret.
/// Only that form is accepted: https, the host <c>hooks.slack.com</c> on the default port, no user info, query or
/// fragment, and three alphanumeric path segments under <c>/services/</c>. Anything else is refused, so a mistyped or
/// planted address can never make the plugin post the message, or the secret in it, to another host.
/// </summary>
public static class SlackWebhookUrls
{
    /// <summary>The only host an incoming webhook is posted to.</summary>
    public const string Host = "hooks.slack.com";

    /// <summary>The path of an incoming webhook: <c>/services/</c> and three alphanumeric segments.</summary>
    private static readonly Regex Path = new(
        "^/services/[A-Za-z0-9]{1,64}/[A-Za-z0-9]{1,64}/[A-Za-z0-9]{1,128}$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    /// <summary>Reads a text as an incoming webhook address.</summary>
    /// <param name="text">The text; may be <see langword="null"/>.</param>
    /// <param name="url">The address when the text is one; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the text is an incoming webhook address of the accepted form.</returns>
    public static bool TryParse(string? text, out Uri? url)
    {
        url = null;
        if (string.IsNullOrWhiteSpace(text) || !Uri.TryCreate(text.Trim(), UriKind.Absolute, out var candidate))
        {
            return false;
        }

        if (!IsValid(candidate))
        {
            return false;
        }

        url = candidate;
        return true;
    }

    /// <summary>Tells whether an address is an incoming webhook address of the accepted form.</summary>
    /// <param name="url">The address.</param>
    /// <returns><see langword="true"/> for an accepted address.</returns>
    public static bool IsValid(Uri url)
    {
        ArgumentNullException.ThrowIfNull(url);

        return url.IsAbsoluteUri
            && url.Scheme == Uri.UriSchemeHttps
            && string.Equals(url.Host, Host, StringComparison.OrdinalIgnoreCase)
            && url.IsDefaultPort
            && url.UserInfo.Length == 0
            && url.Query.Length == 0
            && url.Fragment.Length == 0
            && Path.IsMatch(url.AbsolutePath);
    }

    /// <summary>Gives the secret part of an address, the last path segment, so it can be kept out of every message.</summary>
    /// <param name="url">An accepted address.</param>
    /// <returns>The last path segment.</returns>
    public static string SecretOf(Uri url)
    {
        ArgumentNullException.ThrowIfNull(url);
        var path = url.AbsolutePath;
        return path[(path.LastIndexOf('/') + 1)..];
    }
}
