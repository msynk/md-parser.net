namespace Marked.Net;

/// <summary>
/// Configuration options for the Marked parser — mirrors marked.js option object.
/// </summary>
public sealed class MarkedOptions
{
    /// <summary>Default options instance (GFM on, tables on, sanitize off).</summary>
    public static readonly MarkedOptions Default = new();

    // ── Specification ──────────────────────────────────────────────────────────

    /// <summary>Enable GitHub Flavored Markdown extensions (tables, strikethrough, autolinks, task lists).</summary>
    public bool Gfm { get; set; } = true;

    /// <summary>Enable GFM tables. Requires <see cref="Gfm"/> = true.</summary>
    public bool Tables { get; set; } = true;

    /// <summary>Enable GFM task list items (- [ ] / - [x]).</summary>
    public bool TaskLists { get; set; } = true;

    /// <summary>Enable GFM ~~strikethrough~~ syntax.</summary>
    public bool Strikethrough { get; set; } = true;

    /// <summary>Enable GFM bare URL autolinks.</summary>
    public bool Autolinks { get; set; } = true;

    /// <summary>
    /// If true, add &lt;br&gt; on a single newline (GFM line-breaks).
    /// Otherwise only two trailing spaces trigger &lt;br&gt;.
    /// </summary>
    public bool Breaks { get; set; } = false;

    // ── Compat ─────────────────────────────────────────────────────────────────

    /// <summary>Conform to original Markdown.pl quirks (pedantic mode).</summary>
    public bool Pedantic { get; set; } = false;

    // ── Output ─────────────────────────────────────────────────────────────────

    /// <summary>Escape HTML in the source (prevents XSS from inline HTML).</summary>
    public bool Sanitize { get; set; } = false;

    /// <summary>Enable SmartyPants-style typographic replacements.</summary>
    public bool Smartypants { get; set; } = false;

    /// <summary>Add an id attribute to headings.</summary>
    public bool HeaderIds { get; set; } = true;

    /// <summary>Prefix applied to generated heading ids.</summary>
    public string HeaderPrefix { get; set; } = "";

    /// <summary>CSS class prefix for fenced code block language identifiers (e.g. "language-").</summary>
    public string LangPrefix { get; set; } = "language-";

    /// <summary>
    /// Optional syntax-highlighting callback invoked for fenced code blocks.
    /// Signature: (code, language) → highlighted html string.
    /// Return null to fall back to plain-text escaping.
    /// </summary>
    public Func<string, string, string?>? Highlight { get; set; }

    /// <summary>Emit XHTML-compatible self-closing tags (&lt;br /&gt;, &lt;hr /&gt;, &lt;img /&gt;).</summary>
    public bool Xhtml { get; set; } = false;

    /// <summary>Custom renderer implementation. If null, <see cref="HtmlRenderer"/> is used.</summary>
    public IRenderer? Renderer { get; set; }
}
