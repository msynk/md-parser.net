namespace Marked.Net;

/// <summary>
/// Contract for a Marked renderer.  Implement this interface to produce
/// output formats other than HTML (e.g. plain text, React elements, etc.).
/// Mirrors the <c>Renderer</c> class API in marked.js.
/// </summary>
public interface IRenderer
{
    // ── Block-level ───────────────────────────────────────────────────────────

    /// <summary>Fenced or indented code block.</summary>
    string Code(string code, string? language, bool escaped);

    /// <summary>Block quote wrapper.</summary>
    string Blockquote(string quote);

    /// <summary>Raw HTML block (pass-through).</summary>
    string Html(string html);

    /// <summary>ATX / Setext heading.</summary>
    string Heading(string text, int level, string raw);

    /// <summary>Horizontal rule.</summary>
    string Hr();

    /// <summary>Ordered or unordered list wrapper.</summary>
    string List(string body, bool ordered, int start);

    /// <summary>Single list item.</summary>
    string ListItem(string text, bool task, bool @checked);

    /// <summary>Paragraph.</summary>
    string Paragraph(string text);

    /// <summary>GFM table.</summary>
    string Table(string header, string body);

    /// <summary>GFM table row.</summary>
    string TableRow(string content);

    /// <summary>GFM table header or data cell.</summary>
    string TableCell(string content, string? align, bool isHeader);

    // ── Inline ────────────────────────────────────────────────────────────────

    /// <summary>Strong (bold) span.</summary>
    string Strong(string text);

    /// <summary>Emphasis (italic) span.</summary>
    string Em(string text);

    /// <summary>Inline code span.</summary>
    string Codespan(string code);

    /// <summary>Hard line break.</summary>
    string Br();

    /// <summary>GFM strikethrough.</summary>
    string Del(string text);

    /// <summary>Hyperlink or image link.</summary>
    string Link(string href, string? title, string text);

    /// <summary>Inline image.</summary>
    string Image(string href, string? title, string text);

    /// <summary>Plain text node (already HTML-escaped by the inline lexer).</summary>
    string Text(string text);
}
