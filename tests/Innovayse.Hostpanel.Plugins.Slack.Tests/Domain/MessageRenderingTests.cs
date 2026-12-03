using Innovayse.Hostpanel.Plugins.Slack.Domain;

namespace Innovayse.Hostpanel.Plugins.Slack.Tests.Domain;

/// <summary>Rendering the operator's template with escaped values.</summary>
public sealed class MessageRenderingTests
{
    /// <summary>The admin address.</summary>
    private static readonly Uri Link = new("https://panel.example.com/admin/invoices/1042?tab=a&b=c");

    /// <summary>A blank template renders the text and the link, the link as a Slack link with its ampersand escaped.</summary>
    [Fact]
    public void Render_BlankTemplate_UsesTheDefault()
    {
        var text = MessageTemplate.Render(null, "Paid.", "INV-1", Link);

        Assert.Equal("Paid. <https://panel.example.com/admin/invoices/1042?tab=a&amp;b=c>", text);
    }

    /// <summary>A value holding a token is not replaced again, and every value is escaped.</summary>
    [Fact]
    public void Render_ValuesAreEscapedAndNotReplacedTwice()
    {
        var text = MessageTemplate.Render("{number} {text}", "{link} <!here>", "A&B", Link);

        Assert.Equal("A&amp;B {link} &lt;!here&gt;", text);
    }

    /// <summary>A template of tokens without value falls back to the text.</summary>
    [Fact]
    public void Render_EmptyResult_FallsBackToTheText()
    {
        Assert.Equal("Paid.", MessageTemplate.Render("{link}", "Paid.", null, null));
    }

    /// <summary>A link cannot be closed early or given another label.</summary>
    [Fact]
    public void Link_PipeAndBrackets_AreEncoded()
    {
        var link = SlackText.Link(new Uri("https://panel.example.com/a|b"));

        Assert.DoesNotContain("|", link, StringComparison.Ordinal);
        Assert.StartsWith("<https://panel.example.com/a", link, StringComparison.Ordinal);
        Assert.EndsWith(">", link, StringComparison.Ordinal);
    }

    /// <summary>A link that is not https is refused.</summary>
    [Fact]
    public void Link_Http_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => SlackText.Link(new Uri("http://panel.example.com/")));
    }
}
