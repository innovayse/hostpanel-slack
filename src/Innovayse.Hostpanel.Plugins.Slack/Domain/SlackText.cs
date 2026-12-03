using System.Text;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// Slack's text escaping. Slack reads <c>&lt;</c>, <c>&gt;</c> and <c>&amp;</c> as control characters: <c>&lt;!channel&gt;</c>
/// notifies a whole channel and <c>&lt;https://a|b&gt;</c> shows a link under another label. Every value the host gives is
/// escaped, so it is shown as written and can never ping or disguise a link.
/// </summary>
public static class SlackText
{
    /// <summary>Escapes a value: <c>&amp;</c>, <c>&lt;</c> and <c>&gt;</c> become HTML entities, as Slack documents.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The escaped value.</returns>
    public static string Escape(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var escaped = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            escaped.Append(character switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                _ => character.ToString(),
            });
        }

        return escaped.ToString();
    }

    /// <summary>
    /// Writes an https address as a Slack link, <c>&lt;address&gt;</c>. A <c>|</c>, <c>&lt;</c> or <c>&gt;</c> is percent
    /// encoded and <c>&amp;</c> escaped, so the address can neither end the link early nor give it another label.
    /// </summary>
    /// <param name="address">An absolute https address.</param>
    /// <returns>The link.</returns>
    /// <exception cref="ArgumentException">The address is not an absolute https address.</exception>
    public static string Link(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!address.IsAbsoluteUri || address.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("A link is an absolute https address.", nameof(address));
        }

        var text = address.AbsoluteUri
            .Replace("|", "%7C", StringComparison.Ordinal)
            .Replace("<", "%3C", StringComparison.Ordinal)
            .Replace(">", "%3E", StringComparison.Ordinal)
            .Replace("&", "&amp;", StringComparison.Ordinal);
        return "<" + text + ">";
    }
}
