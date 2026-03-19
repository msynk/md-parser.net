using System.Text;
using System.Text.RegularExpressions;

namespace Marked.Net;

/// <summary>
/// Default HTML renderer.  Generates HTML5-compatible markup.
/// Mirrors the default <c>Renderer</c> class in marked.js.
/// </summary>
public sealed class HtmlRenderer : IRenderer
{
    private readonly MarkedOptions _options;

    // Tracks used heading ids to handle duplicates (appended with -2, -3, …)
    private readonly Dictionary<string, int> _headingIds = new(StringComparer.OrdinalIgnoreCase);

    public HtmlRenderer(MarkedOptions? options = null)
    {
        _options = options ?? MarkedOptions.Default;
    }

    // ── Block methods ─────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public string Code(string code, string? language, bool escaped)
    {
        // Optionally apply a user-supplied highlighter.
        if (_options.Highlight is { } hl)
        {
            var highlighted = hl(code, language ?? "");
            if (highlighted != null)
            {
                code    = highlighted;
                escaped = true;
            }
        }

        if (!escaped)
            code = TextHelpers.EscapeHtml(code);

        if (string.IsNullOrEmpty(language))
            return $"<pre><code>{code}\n</code></pre>\n";

        var cls = TextHelpers.EscapeHtml(_options.LangPrefix + language);
        return $"<pre><code class=\"{cls}\">{code}\n</code></pre>\n";
    }

    /// <inheritdoc/>
    public string Blockquote(string quote)
        => $"<blockquote>\n{quote}</blockquote>\n";

    /// <inheritdoc/>
    public string Html(string html)
        => html;

    /// <inheritdoc/>
    public string Heading(string text, int level, string raw)
    {
        if (_options.HeaderIds)
        {
            var slug = TextHelpers.Slugify(_options.HeaderPrefix + raw);
            _headingIds.TryGetValue(slug, out int count);
            var id = count == 0 ? slug : $"{slug}-{count + 1}";
            _headingIds[slug] = count + 1;
            return $"<h{level} id=\"{id}\">{text}</h{level}>\n";
        }
        return $"<h{level}>{text}</h{level}>\n";
    }

    /// <inheritdoc/>
    public string Hr()
        => "<hr>\n";

    /// <inheritdoc/>
    public string List(string body, bool ordered, int start)
    {
        var tag      = ordered ? "ol" : "ul";
        var startAttr = (ordered && start != 1) ? $" start=\"{start}\"" : "";
        return $"<{tag}{startAttr}>\n{body}</{tag}>\n";
    }

    /// <inheritdoc/>
    public string ListItem(string text, bool task, bool @checked)
    {
        if (task)
        {
            var chkAttr = @checked ? " checked" : "";
            text = $"<input{chkAttr} disabled type=\"checkbox\"> {text}";
        }
        return $"<li>{text}</li>\n";
    }

    /// <inheritdoc/>
    public string Paragraph(string text)
        => $"<p>{text}</p>\n";

    /// <inheritdoc/>
    public string Table(string header, string body)
        => $"<table>\n<thead>\n{header}</thead>\n<tbody>\n{body}</tbody>\n</table>\n";

    /// <inheritdoc/>
    public string TableRow(string content)
        => $"<tr>\n{content}</tr>\n";

    /// <inheritdoc/>
    public string TableCell(string content, string? align, bool isHeader)
    {
        var tag       = isHeader ? "th" : "td";
        var alignAttr = align != null ? $" align=\"{align}\"" : "";
        return $"<{tag}{alignAttr}>{content}</{tag}>\n";
    }

    // ── Inline methods ────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public string Strong(string text)
        => $"<strong>{text}</strong>";

    /// <inheritdoc/>
    public string Em(string text)
        => $"<em>{text}</em>";

    /// <inheritdoc/>
    public string Codespan(string code)
        => $"<code>{code}</code>";

    /// <inheritdoc/>
    public string Br()
        => _options.Xhtml ? "<br />" : "<br>";

    /// <inheritdoc/>
    public string Del(string text)
        => $"<del>{text}</del>";

    /// <inheritdoc/>
    public string Link(string href, string? title, string text)
    {
        href = TextHelpers.CleanUrl(_options.Sanitize, null, href);
        if (href == "") return text;

        var titleAttr = title != null ? $" title=\"{TextHelpers.EscapeHtml(title)}\"" : "";
        return $"<a href=\"{TextHelpers.EscapeHtml(href)}\"{titleAttr}>{text}</a>";
    }

    /// <inheritdoc/>
    public string Image(string href, string? title, string text)
    {
        href = TextHelpers.CleanUrl(_options.Sanitize, null, href);
        if (href == "") return text;

        var titleAttr = title != null ? $" title=\"{TextHelpers.EscapeHtml(title)}\"" : "";
        var alt       = TextHelpers.EscapeHtml(text);
        return _options.Xhtml
            ? $"<img src=\"{TextHelpers.EscapeHtml(href)}\" alt=\"{alt}\"{titleAttr} />"
            : $"<img src=\"{TextHelpers.EscapeHtml(href)}\" alt=\"{alt}\"{titleAttr}>";
    }

    /// <inheritdoc/>
    public string Text(string text)
        => text;

    // ── Extra option ──────────────────────────────────────────────────────────

    /// <summary>Emit XHTML-compatible self-closing tags (e.g. &lt;br /&gt;, &lt;hr /&gt;).</summary>
    public bool Xhtml
    {
        get => _options.Xhtml;
        set => _options.Xhtml = value;
    }
}
