using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Slack.Domain;

/// <summary>
/// Renders a message from the template the operator wrote. Only three tokens exist: <c>{text}</c> (the message the host
/// wrote in its own language), <c>{number}</c> (the order, invoice or ticket number) and <c>{link}</c> (the admin panel
/// link). Every value is escaped for Slack (see <see cref="SlackText"/>); the template itself is the operator's and may use
/// Slack formatting such as <c>*bold*</c> or <c>&lt;!here&gt;</c>. Every token is replaced in one pass, so a value that
/// itself holds a token is never replaced again.
/// </summary>
public static class MessageTemplate
{
    /// <summary>The token of the host's message text.</summary>
    public const string TextToken = "{text}";

    /// <summary>The token of the record number.</summary>
    public const string NumberToken = "{number}";

    /// <summary>The token of the admin panel link.</summary>
    public const string LinkToken = "{link}";

    /// <summary>The template when the setting is blank.</summary>
    public const string Default = "{text} {link}";

    /// <summary>Any of the three tokens.</summary>
    private static readonly Regex Token = new(
        @"\{(?:text|number|link)\}", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>Renders a template.</summary>
    /// <param name="template">The template; blank renders <see cref="Default"/>.</param>
    /// <param name="text">The value of <c>{text}</c>; also the whole message when the template renders to nothing.</param>
    /// <param name="number">The value of <c>{number}</c>, or <see langword="null"/> for none.</param>
    /// <param name="link">The value of <c>{link}</c>, an https address, or <see langword="null"/> for none.</param>
    /// <returns>The rendered text, trimmed.</returns>
    public static string Render(string? template, string text, string? number, Uri? link)
    {
        ArgumentNullException.ThrowIfNull(text);

        var escapedText = SlackText.Escape(text);
        var escapedNumber = number is null ? string.Empty : SlackText.Escape(number);
        var renderedLink = link is null ? string.Empty : SlackText.Link(link);

        var source = string.IsNullOrWhiteSpace(template) ? Default : template;
        var rendered = Token.Replace(source, match => match.Value switch
        {
            TextToken => escapedText,
            NumberToken => escapedNumber,
            LinkToken => renderedLink,
            _ => throw new InvalidOperationException("The pattern matched a token the template does not define."),
        }).Trim();

        // A template made only of tokens that have no value would post an empty message, which Slack refuses.
        return rendered.Length == 0 ? escapedText : rendered;
    }
}
